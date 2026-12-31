# The setup wizard, the in-game guide and every setting, audited (31 Dec 2026)

**Status (31 Dec 2026):** audited; the wizard (wz-s1) is built in D'thorga Framework 0.1037.0 and ten other mods, and the settings' words and faults (wz-s2) and the guide's pages (wz-s5) in 0.1038.0 and seven others, and the doctor presets (wz-s4) in D'thorga Medical 0.62.0; the rest is not. The owner answered twelve cards the same day (below); the slices are `config/designs/wz.json`.
**Waits on:** nothing: wz-s3, wz-s6, wz-s7 and wz-s8 can be built.

## Read this first

- **Why** [O, 31 Dec 2026]: "It appears that there's quite a bit missing from the in-game wizard of ours for Rimworld ... the in-game guide might need to be
  looked at for similar reasons too ... I think all of our settings should be looked at for anything old that needs to be updated, removed, refined, added,
  replaced".
- **The books were kept, and the content still fell behind.** Every saved setting is asked by the wizard or listed with a reason (`tests/test_setup_coverage.py`), and not
  one setting is dead in the code. What nothing checked is whether a reason is still true, whether the words still match the code, and whether a guide page opens.
- **How it was read**: every setting's label, tooltip and wizard reason against the code that reads it (467 rows in `settings-reference.md`), the changelogs from 10 Dec 2026
  against the guide, and the wizard's cards, tie-in lines, first steps and topics. Seven readers, their claims that lead to a code change checked again by hand. **Not seen in the running game.**
- **Older plans it meets**: [the welcome kit](../archive/welcome-kit.md) (the wizard's design and the owner's answers), [the in-game guide](in-game-guide.md) (IG10, IG11, IG12 and
  IG14 are built here), and `fwc-s2`, "just the small mod, or the whole D'thorga world". That question is about what runs at all and is put only to a player with small mods; it goes
  before WZ1's step, and neither replaces the other.
- Marks: **[O]** the owner's words or choice, **[A]** the agent's, for the owner to revise.

## The owner's answers (31 Dec 2026, by card)

Every answer was the agent's lean. The other options offered are beside it.

| Card | Chosen [O] | Also offered |
| --- | --- | --- |
| How long the wizard should be (124 questions) | **Short or full**: the 15 or so that change a colony most, or every one; the play style answers the rest and the last page says how many | Every question, better sorted. Short only. All, the small ones folded |
| The topics | **Two new topics**, Raids and war, and Towns and the wider world, and aircraft on their own page | One new topic. Keep them |
| The guide | **All four**: a check for things with no page, a report of out-of-date pages, lessons in the Learning Helper, "Different from vanilla" sections | Any of the four alone |
| How far doctors decide | **Four presets**, in the wizard and the settings window | In the wizard only. Keep the questions, add the grade |
| Wars | **Yes, four answers** | Client states asked too. Not yet |
| The missile submarine | **One question, three answers**, and a card for the mod | A card only. A question for each |
| Losses to a missile where no map is open | **Always count**; the setting is for raids and battles | The setting covers both |
| Where gases come from | **Replaced with one tick**, "Fires give off carbon monoxide" | Removed whole. Kept and reworded |
| "Figures only" | **Change the words**; nothing in play changes; an answer "Only show me" in the wizard | Change what it does |
| Long settings pages | **Split and grey** | Only grey. A search box as well |
| Play styles | **Rain soaks fields on for everyone; bare coal, fires heating the open air and radio terminals' noise off on Gentle** | Each was its own tick |

## The rows

### The wizard (wz-s1)

| # | Row |
| --- | --- |
| WZ1 | **Short or full.** After the play style, "How much do you want to choose?": **The main questions** (first, recommended) or **Every question**. A question is on the short way when its Def says `main`. On the short way the style still answers the rest, exactly as today; Review says how many were answered so, with a button that opens them. A player who opens the wizard from the settings gets every question [A]. What is new after an update is always asked, main or not [A]. |
| WZ2 | **Ten topics** [A for the split; the owner's two and aircraft among them]: Before you start; Vehicles on land and water; Aircraft; Raids and war; Radio; Towns and the wider world; Trade and industry; Doctors and care; Fire, gas and radiation; Fields and machines. The six old Def names stay, since other modders may use them. |
| WZ3 | **Conditions mended.** Crop insurance, supply contracts and world industry wait for good and hard times. The smoke letter needs Biotech; the telescope's radar and gravships, Vanilla Gravship Expanded - Chapter 2; homes in orbit, Odyssey; nuclear and antimatter radiation, D'thorga Medical; bombs of several tonnes, D'thorga Vehicles; mail promises, Signals and Society. |
| WZ4 | **New questions**: wars (without RimPacts); the submarine (Lighter, Standard, Harsher); "Only show me" in How much should vehicles ask of you; cluster bomblets; Dead Man's Switch air defences against aircraft (high risk, on and never asked while ours is asked); parts of machines and vehicles wearing, asked by the Framework and not Chemistry alone; things in orbit hidden until found (Odyssey); which machines make radio noise; carbon monoxide, with smoke. How far doctors decide comes with WZ20. |
| WZ5 | **No longer asked**: where gases come from; the game's log; marks for what changed; how long an aircraft circles; whose searchlight; the nearest helper; fallout dust; a file closed for going quiet; the two separate raid warnings (part of Warnings now); fires in large rooms (joined to fires in the open); nuclear and antimatter doses are one question, and so are a huge telescope's four. Each keeps its setting. |
| WZ6 | **Words**: "As built" becomes Standard; the height question's helicopters; the gale; "chemfuel thickens"; power, fuel and water lines; the hay question; air zones and neutrals; painkillers and the other medicines. |
| WZ7 | **Cards**: Submarines gets one; Industry, Chemistry, Signals and Society, Vehicles, Framework and Vehicle Systems are rewritten for what they do now. |
| WZ8 | **Tie-in lines** for what came since 10 Dec: Combat Extended with vehicles, Hard Burn, RimPacts, Vanilla Gravship Expanded - Chapter 2, Atmosphere Overhaul, Celsius and others ([the list](#tie-in-lines-to-add)). |
| WZ9 | **First steps** mended: lime said sour soil grows poorly, which is untrue by default; the radio station needs research first; Industry, Vehicle Systems and the ditch gain a step. |
| WZ10 | **The guide is named** on the last page: its button on the bottom bar and its key. |
| WZ11 | **A card's list of features had bare numbers** ("9: working machines"), taken from the Workshop page's counters. To be mended in the kit with wz-s6, which works there anyway. |

### The settings' words and faults (wz-s2)

| # | Row |
| --- | --- |
| WZ12 | **"Nuclear winter only" laid radioactive fallout** with D'thorga Medical (`StrikeLauncher.cs`): mended. |
| WZ13 | **A missile's dead always count** (`TownLosses.Struck`), whatever the setting says. |
| WZ14 | **Tensions and Your colony's wars** open from the Diplomacy page too, so switching client states off no longer takes away the only way to ask for peace. |
| WZ15 | **"Fires give off carbon monoxide"**, on, replaces the gas source; a player who had chosen Never gets it off. |
| WZ16 | **Words that were wrong**, setting by setting ([the list](#words-to-change)). |
| WZ17 | **Shown where they work**: missile radiation with D'thorga Medical as well as Dubs Rimatomics; close-in guns against aircraft without Combat Extended; the sortie setting only with RimPacts; tox gas only with Biotech; drone rows only with a mod that has such drones; the mail promise row only with Signals and Society. |
| WZ18 | **Removed**: the larger power point socket (a picture swap only; `Phobos_PowerPointLarge` stays for those standing in a save) and the Harrier page's leftover note. |
| WZ19 | **Reasons in `config/setup-coverage.json` that were untrue** are rewritten. |

### Doctors, pages and greying (wz-s3, wz-s4)

| # | Row |
| --- | --- |
| WZ20 | **Four presets for doctors** [O]: Only on my orders; To save a life (today's defaults); Keep people whole (any repair for colonists and slaves, life or limb for prisoners, life for guests, failing parts replaced, up to bionic); Take care of everything (upgrades too, up to archotech for colonists, long-term care, five at once). Buttons above the triage page, every setting kept beneath, grouped by whose doctors they are. One Def holds both (`PhobosSetupQ_MedicalDoctors`), drawn in the page by `SetupPresets`. [A] beyond the card: a healer serum for the dying in the fourth, no parts for prisoners and guests in any, long-term medicines off in the first three. |
| WZ21 | **Pages split by subject** ([the pages](#pages)), built. No saved key changes. |
| WZ22 | **A setting that needs another is greyed**, its tooltip saying which ([the list](#settings-greyed-under-another)): `SettingsList.Needs`, built. What had been hidden beneath another is greyed too; what needs another mod stays hidden. |
| WZ23 | **Round values** on loose sliders: metres per cell, people at the door, death risk, the missile's time budget, the sound volume. The slider stays and snaps, with round figures as buttons beneath (`SettingsList.Figures`), built. |

### The guide (wz-s5 to wz-s8)

| # | Row |
| --- | --- |
| WZ24 | **Every thing a player selects opens a page.** Of 105 names in covers lines, none was for a farming machine, the weather instruments, the water tap, camping gear, the parts bench, the inspection pit, the dyno bay, the depot bay or any of D'thorga Vehicles' 38 research projects. |
| WZ25 | **What the pages said wrongly** is mended, and what they never told is written ([the lists](#the-guide-what-is-missing-and-what-is-wrong)). |
| WZ26 | **`guide coverage`** in the kit (IG11, phobos-modkit 1.380.0): every building, item, plant, vehicle, research project, work type, floor and named window of ours that no page covers. The first run found 174 of 731; each now has its page, or a reason in `config/guide.json` (radios inside something else, test fittings), and the gate's "in-game guide coverage" fails on a new one. **A project had no way in**: the research window gives no card, so a ? stands beside its name, in the game's window (`GuideDoors.cs`) and in Nice Research Tab (`ResearchGuideMark.cs`). |
| WZ27 | **`guide stale`** in the kit (IG12, phobos-modkit 1.380.0): pages with commits, since they last changed, to the files of what they cover and to the code `config/guide.json` names for them; a report. A page read again and still true is marked there with its day. |
| WZ28 | **Twelve Learning Helper lessons** (IG14) [A: which machines, their words, a quarter of an hour between two]: any vehicle, generator halls, the first radio station, radar, HF, satellites, computers, power lines, big aircraft, the great submarine, a chemical works and the fabrication bay. Each is a ConceptDef with `PhobosLessonExtension` in the mod that owns the machine; `GuideLessons.cs` offers one at a time once the thing stands on a home map. Opening its page marks it learnt. The game's Learning helper option switches them off, so they have no setting. **Never in a save**: the game cannot load one whose lesson has gone with its mod. |
| WZ29 | **"Different from vanilla"** (IG10) at the foot of fourteen main pages [A: which, and every line]: a table of what RimWorld or Vehicle Framework alone does, and what is true here. Pages about additions to another author's mod have none. |

## Tie-in lines to add

| Other mod (our card) | Line [A] |
| --- | --- |
| Combat Extended with Vehicle Framework (Vehicle Systems) | Aircraft in the air are out of reach of short guns, theirs and yours, and an EMP stalls vehicles again. |
| Hard Burn (Signals and Society), steps back | Homes in orbit stay over their place, as it needs. Our radars and jammers aboard count in its ship fights, and our anti-satellite missiles can strike its stations and wrecks. |
| Hard Burn (Vehicle Systems) | Its burns and collisions slide a vehicle nobody chained down, and its bulkheads never close on one. |
| RimPacts (Signals and Society), steps back | While it keeps the world's wars and territory, ours step back, until you move them over on the Client states page. |
| Vanilla Gravship Expanded - Chapter 2 (Signals and Society) | A huge telescope's radar makes your gravship easier to find, and our anti-satellite missiles can strike the enemies that follow it. |
| Supplemental Framework for VTOL Vehicle (Patches) | Its loading jobs count as Rearm and refuel, and aircraft we build from parts keep our cost, not both. |
| Atmosphere Overhaul; Celsius (Medical, one each), steps back | It works out the air's heat itself, so our heat round fires steps back. |
| Silence the Witnesses (Signals and Society) | Client states that still obey you are no witnesses to what you did to others. |

Lines to widen: InterRim (our interceptor silos stop its warheads), the four helicopter mods (with Combat Extended their guns reach the ground), VehicleRaid (a raid brings only the
vehicles its town has). Altered Carbon's waits for the last step of `sv-s2`.

## Words to change

| Mod | Settings |
| --- | --- |
| Framework | A beaten raid weakens its town; power lines wear, are cut, start fires; keep machines topped up (gun ammunition and the load screen); when a home's store is full (intercept logs); promises by mail |
| Industry | Halls and places pollute (a pit's works and a pit on fire); places on the world map (none with RimPacts) |
| Vehicle Systems | Figures only; fuel follows the load (needs the full drivetrain), the same for aircraft; vehicles follow a leader (crewless rounds, supply runs); cook-off (very large bombs); Dead Man's Switch air defence; walk-in cabins (deck tents); raiders by aircraft; contracts (cargo by sea); remote control kit; the wizard's sling and running-wear answers |
| Submarines | Build work: it scales the dock's work and her overhauls, not the benches; Half is about one and a half quadrums for ten builders, Double about three |
| Farming | Soil rules off: mulch still helps |
| Signals and Society | Follow towns that change hands; world wars may begin; radio terminals' noise (computers and server racks too); hostile satellites aim raids; carried radars heard; almanac years (the newspaper); others launch satellites; how much of the maths; strangers write; the README's old mod name |
| Medical | Doctors give medication on their own (everything, not painkillers alone); slaves and guests may take medicine; tox gas lungs and throat (what they need); triage's own switch; operation messages; rare tools (300 silver) |
| Patches | The missile pages also govern D'thorga's own nuclear missile; the radiation note without Rimatomics |

## Settings greyed under another

| Needs | Settings |
| --- | --- |
| A living economy | World industry, crop insurance, supply contracts, every town's figures known, people at the door |
| World industry | How far its deals reach, price span; all of D'thorga Industry's town settings |
| Credit unions | Loans, debt collectors |
| Joint research; jamming; trader calls; town goods; hostile calls; contests; towns' radio mix | Going quiet; allies resent jamming; help on the road; ambushed couriers; dare hostiles; crowding; every town's radios known |
| Engine faults; bay trips; the dyno bay; remote control; contracts; landing risk; the full drivetrain | Relight; trigger, towing and pushing; too big for the bay; radio cover; enemies at sites; packers' skill; load fuel, aircraft fuel, cruising height, heavy aircraft |
| The radiation model; eye injuries; triage; medication | Its parts; scarring; everything beneath each |

## Pages

| Mod | Pages |
| --- | --- |
| Framework | Start, windows and sound; Machines and power; The world map; Fire, gas and launches (radiation too); Fields and weather; Speed and logs; Detailed logs; Testing |
| Vehicle Systems | Aircraft: flying; Aircraft: engines; Aircraft: weapons, dangers; Airdrops and sling loads; Remote control, contracts. Depots, hulls and lost convoys to Cabs, camps and caravans; exhaust to Dangers and raids |
| Signals and Society | General; Colonists on the air (contests and expeditions too); Stations and noise (jamming, data links); Calling other people (towns' radios); Warnings of raids; Towns and trade; Wars and client states; Mail, papers and research (computers' one setting too, which had been planned as a page); Radar and air defence; Space; World map pictures |
| Medical | Triage by whose doctors; the two shelter settings together (Patches) |

## The guide: what is missing and what is wrong

| Subject | Where it goes |
| --- | --- |
| Places that rest, and a place left open | A new page |
| The missile boat's air, comforts and crew; what else her tubes take | `strategic-submarine.md` |
| Depths, speed and ice; the Fathom no longer first | `submarines.md` |
| Standby power, radioisotope generators, breakdowns by use, building effects | A new page, home power and machines |
| A raid being planned, and raiders who get home | `help-from-other-factions.md` |
| Generator hall stores; truck hydraulics; vehicle lamps; tall towers | `generator-hall.md`, `ore-trucks.md`, `vehicle-systems.md`, `aircraft-and-sling-loads.md` |
| Territory and crossing it | `journeys.md` (told only in a page of another mod) |
| Wrong: sonar on the world map, being spotted and enemy pings (`submarines.md`), Ask the people here (`journeys.md`), two links in `supply-network.md`, the radio mod's old name in `identity.md`, eleven mods (`README.md`) | Each page |

### Found by the last reader

| Subject | Where it goes |
| --- | --- |
| **The newspaper** stands on `farming.md`, which is D'thorga Farming's page; it is Signals and Society's | A new page, `gazette.md` |
| **The long-wave stations** (since 0.496.0) are on no page | A new page, `radio-long-wave.md` |
| Vitamin D; the field laptop; meteor scatter and showers; a missile strike's cost in trust; radio trade with a travelling guild; the station battery's Machine tab; the gas alarm's flashes; painkillers for guests and slaves setting out | `medical-doses.md`, `radio-mail.md`, `radio-log.md`, `radar.md`, `radio-people.md`, `radio.md`, `medical.md`, `medical-doses.md` |
| Wrong: fronts by distance and "only designed" (`client-states.md`), the care buttons (`medical.md`), the old name and version history (`radio-satellites.md`), one line in `factory.md` | Each page |
| **A covers line works only for a thing that can be selected**: the guide's key reads the selection, and an information card gives a thing or a Def. Lines for conditions, events and world objects open nothing (`GuideDoors.cs`); research has a door since WZ26 | wz-s5 covers things only; its page's text still tells the rest |

## What a next game would need

The short way (WZ1), the topics and both guide checks are game-free data and code. A next game needs its own window, its own settings by ID and its own idea of a thing a player selects.

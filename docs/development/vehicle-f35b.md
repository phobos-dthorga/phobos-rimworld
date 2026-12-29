# The F-35B Lightning II: our multirole jet (23 Dec 2026)

**Status (28 Dec 2026):** the flight gaps and the engine's three ways of running (`f35-s1`, rows JT1 to JT10) are built in D'thorga Framework 0.918.0, for any aircraft; of `f35-s2`, what a jet's lift system, a heavy way home and hot exhaust do (JT11, JT13, JT14) in 0.921.0, buying an aircraft whole (JK19, JK23) in 0.925.0, and a research helped by one to study (JK21) in 0.927.0; of `f35-s3`, a reach that follows what an aircraft weighs, in 0.928.0, stations and stores in 0.929.0 and 0.930.0; her signature (`f35-s4`) in 0.931.0; her sensors, data links and helmet display (`f35-s5`) in 0.939.0 to 0.942.0; and jamming and silence (`f35-s6`) in 0.943.0. What hangs outside any aircraft is drawn since 0.1003.0. Nothing of her own is in the game yet: her Defs are written and **her body is picked** (30 Dec 2026: try 2), and **she waits for her own engine sounds** [O, card `f35-sound-first`] (piece `f35-s10.3`), in [`mods-in-progress`](../../mods-in-progress/README.md). Designed 23 Dec 2026, rows JT1 to JT32. **Her load screen exists as a private page** (slice `f35-s13`):
[the page](https://claude.ai/artifact/VWSVYCQXh7xuvAqrzU9LCy), and [what it showed](vehicle-f35b-stores.md#what-the-page-showed). **The owner answered her 17 cards the same day**
([the answers](#open-questions-as-cards)); and then the seven questions those answers raised (six here, one in attack runs). This is the hub; four part records hold her weapons, her signature and
sensors, air to air, and keeping her. Her slices are in `config/designs/f35.json`, and what is still open is on the Decisions page
(`f35-` ids). She stands on [attack runs and sorties](aircraft-attack-runs.md), which any aircraft of ours may use.

**Where it came from** [O]: tracker row MV11, "Both, jet first" (19 Nov 2026) and "Jet first, ask again after" (22 Dec 2026, card
`mv-own-attack-helicopter`). On 23 Dec 2026 the owner opened the design: "I want to get to work on researching and designing that F35 multirole
jet we've been discussing for so long".

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[P]** the
maker's or a government's own page; **[S]** another named source, linked; **[C]** general knowledge, unsourced; **[code]** read in our code, the
game's or another mod's, in our own words. A figure marked **unverified** was not read on its own page.

## Read this first

- **She is four aircraft in one, and strike comes first** [O]. Strike, air to air, scouting with her sensors and electronic warfare are all
  designed; the build order puts strike first. Each of the other three can be set aside without breaking her.
- **Her stealth is a trade the player makes each flight** [O]: little inside and hard to see, or a lot outside and plain to every radar.
- **At real proportions she crosses a home map in about 18 seconds** [O: real proportion]. Runs start and end off the map, and most of her
  life is on the world map. The design is built for that, not round it.
- **She is not a helicopter.** She takes off with a short roll and lands straight down, light. She cannot hover with a full load, and the game
  says so before the flight, not at the end of it.
- **One seat.** Losing her can mean losing a pilot. Every such risk is graded and has its setting, and
  **by the owner's word those settings start on** ([risk and settings](#risk-and-settings)).
- **Our flight has gaps a jet falls through**, found in the code read of 23 Dec 2026 and listed [below](#what-our-flight-needs-first). They are
  built before her first Def, in the shared code, so every later jet has them.
- **Nothing here copies another author.** The owner asked that attack runs and sorties take their inspiration from potemkinvillager's
  aircraft, in our own code and pictures; that is in the [attack runs record](aircraft-attack-runs.md).

## The part records

| Part | Rows | What it holds |
| --- | --- | --- |
| [Weapons and stores](vehicle-f35b-stores.md) | JW | Stations, bays, stores as things, loading by many hands, dropping stores, the first weapons |
| [Signature and sensors](vehicle-f35b-signature-sensors.md) | JS | Radar cross-section by load, heat, her radar, camera, all-round warning, listening gear, shared tracks, jamming |
| [Air to air](vehicle-f35b-air-to-air.md) | JA | Who she fights, meeting a raid in the air, guarding home, missiles against aircraft |
| [Keeping her](vehicle-f35b-keeping.md) | JK | Pad, ramp and shelter, upkeep, her skin, her pilot, a lost jet as a prize, fuel in the air, how one is got |

## The owner's choices

By question card, 23 Dec 2026. Every option offered is listed; the answer is in bold.

| Question | Options | Answer [O] |
| --- | --- | --- |
| **Which roles this round** | All four, strike built first · Strike and sensors now · Strike only | **All four, strike built first** |
| **How deep her stealth goes** | Changes with her load · One fixed small figure · Load, plus angle and radar band | **Changes with her load** |
| **Where attack runs are designed** | Their own shared record · Inside her record | **Their own shared record** |
| **The wait for the Osprey's first test** | Lift it for the jet · Keep the wait | "I've been using the Osprey so, so much. It works fine": the wait is met |
| **Ordering an attack run** | Pick the target, she plans it · Draw the line yourself · Both, by a toggle | Her own answer: "take inspiration from the author, potemkinvillager ... but instead, use our own graphics and if possible, unique code. He does his attack runs in such a lovely manner"; and, the same day, "Potemkinvillager does it differently whether you are using like cannons or say, cluster bombs" |
| **A strike where no map is open** | Settled by sums on the town's record · Open maps only · Open the map for the strike | Her own answer: "Adapt the Sortie feature from the previously mentioned author but in our own style and code" |
| **Speed over a map** | Real proportion · Slowed on maps only · A setting, real by default | **Real proportion** |
| **Footprint** | 3 by 7 · 5 by 7 · 5 by 9 | **3 by 7** |

**And by the Decisions page, the same day**: 17 answers, then eight more (a nuclear bomb under a wing only, its keys turned at home or by radio, its setting on; a close
ally or an arms dealer sells her; learning to build one goes faster with one to study; the crest's colours; smaller radar sizes outside; a 2,000 lb bomb in the
first batch). All are listed with every option under [open questions](#open-questions-as-cards). Nine differ from
or add to the agent's lean: a nuclear bomb designed, "Radar cross-section" in every mode, air fights on, her skin's wear behind a setting, her helmet as
a vehicle fitting, bought before built, capture on, a wreck's secrets on, and a House D'thorga paint template.

Earlier choices she stands on: our own flight over the map, real names, armed as the real machine, Combat Extended first with Vehicle Framework
as the fallback, real proportions among our own aircraft (all 18 Nov 2026, [modern military vehicles](modern-military-vehicles.md)).

## The four questions

| Question | Answer |
| --- | --- |
| **What does she let the player do?** | Hit a place far away and be home the same day; meet a raid in the air before it lands; look at a town without being seen; blind a radar for the minutes a strike needs |
| **What does she stop?** | Distance being safety, for the player and for their enemies. She also stops a colony treating air power as free: she eats fuel, weapons, upkeep hours and a trained pilot |
| **What does she change?** | How a war is planned: what is carried, seen or unseen, and how much is brought back. Home needs a pad, a strip, stores and people to arm her |
| **Who outside her notices?** | Every radar and radio listener in reach; the town she strikes and its neighbours; the faction whose raid she thins; whoever finds her wreck; the people under her noise; the gazette |

## The real machine

Figures came through web search summaries of the pages named on 23 Dec 2026. **Check each on its page before it is shown to players.**

| Figure | Value | Source |
| --- | --- | --- |
| Length, span, height | 15.6 m, 10.7 m, 4.36 m | Lockheed Martin's [F-35B product card](https://www.f35.com/content/dam/lockheed-martin/aero/f35/documents/F-35B%20Product%20Card.pdf) [P] |
| Empty weight | 14,729 kg (32,472 lb) in two reference sites; 14,651 kg (32,300 lb) in Lockheed Martin's fast facts | [Seaforces](https://www.seaforces.org/marint/Royal-Navy/AIRCRAFT/F-35B-Lightning-II.htm) [S]; [fast facts](https://www.lockheedmartin.com/content/dam/lockheed-martin/aero/documents/F-35/F35FastFacts8_2020.pdf) [P]. **Not settled**: the design uses 14,700 kg [A] |
| Most weight at take-off | 27,200 kg (60,000 lb class) | the same two [S] |
| Fuel inside | 6,125 kg (13,500 lb) | the product card [P] |
| Weapons | 6,800 kg (15,000 lb) | the product card; [BAE Systems](https://www.baesystems.com/dam/jcr:47fbc276-ac6f-43f9-92c2-3652530d4dd4) [P] |
| Radius on inside fuel | more than 833 km (450 nautical miles), on the US Marine Corps' mission | the product card [P] |
| Engine | Pratt & Whitney F135-PW-600 with Rolls-Royce's LiftSystem: a shaft-driven fan behind the cockpit, a swivelling rear nozzle and two roll posts | [Rolls-Royce](https://www.rolls-royce.com/products-and-services/defence/aerospace/combat-jets/rolls-royce-liftsystem.aspx) [P] |
| Thrust | 169 kN with afterburner (38,000 lb), 116 kN without (26,000 lb), 180 kN straight down (40,500 lb) | the product card [P] |
| What the lift system costs | About a third of the F-35A's fuel volume | Wikipedia's F135 article [S] |
| Speed, ceiling, g | Mach 1.6, 15,000 m, 7 g | the product card; reference sites [S] |
| Cruise | about 960 km/h in one listing | **unverified** |
| Short take-off | a deck run of 550 ft, later 600 ft (about 170 to 180 m), as the requirement | a compilation of briefings, **unverified** |
| Brought back to a vertical landing | about 2,270 kg (5,000 lb) of weapons and fuel, as the requirement | the same, **unverified** |
| Exhaust on a deck | above 920 °C; ships got a heat-proof deck coating where she lands | [Breaking Defense](https://breakingdefense.com/2013/08/7646/) [S]; the temperature from a UK commentary, **unverified** |
| Upkeep | 7.48 maintenance hours per flying hour (the F-35A: 4.79), against a requirement of nine | the programme office, reported by [Defense Daily](https://www.defensedaily.com/u-s-f-35-maintenance-man-hours-per-flight-hour-rate-improves-since-2018-but-mission-capable-rates-lag/air-force/) [S] |
| Ready to fly | under 60 % of the fleet at the time of the same report | the same [S]; US GAO, [GAO-24-106703](https://www.gao.gov/assets/d24106703.pdf) [P] for the trend |
| A lost one | The UK's ZM152 fell off HMS Queen Elizabeth on 17 Nov 2021 and was raised from about 2,000 m three weeks later, so nobody else reached it first | [The Aviationist](https://theaviationist.com/2021/12/09/f-35b-wreckage-recovered/) [S] |

**What the figures say** [I]. Straight down she can hold about 18,300 kg (180 kN). She weighs about 14,700 kg empty. So a vertical landing has
room for about 3,600 kg of fuel, weapons and pilot together, and a full jet at 27,200 kg cannot hover at all. That one sum is the design: **she
leaves heavy along a strip and comes back light, straight down.**

## The aircraft in game

| Figure | Value | Mark |
| --- | --- | --- |
| Def | `Phobos_F35B`, label "F-35B Lightning II", in D'thorga Vehicles | [A]; the real name by the owner's rule of 18 Nov 2026 |
| Footprint | 3 by 7 | [O] |
| Picture | about 13 by 18 cells, at the Osprey's 1.175 cells a metre | [A], by the owner's scale for the C-27J |
| Speed between places | 900 km/h, written as `cruiseKmh` in the fleet's `AircraftCruise.xml` (12 points of flight speed at 75 km/h a point). **Corrected 23 Dec 2026**: this said 33 at 27 km/h a point, a scale the Framework has since corrected, which would have flown her at about 2,500 km/h | [A]; the scale [code: `WorldFlightSpeedRule`] |
| Speed over a map | 14 cells a second (the C-27J: 9); 10 when circling | [O: real proportion]; the figures [A] |
| Turn, circles | 20 degrees a second, easing in and out over 0.8 seconds; circles of 34, 50 and 75 cells ([aeroplane flight](aeroplane-flight.md), 29 Dec 2026: 30 was tighter than she can fly a laid way). Along a strip she lands off a straight approach of 60 cells (28 at the least) at 9 a second, down over 100 | [A] |
| Flight height over a map | 60 m in transit, as the fleet's; a run's own height is the run's | [A] |
| Crew | One pilot, needed | [A], as the real one |
| Cargo | 150 kg, the pilot's kit; weapons are stores, not cargo | [A] |
| Weights | Real kilograms: 14,700 empty, 27,200 most at take-off, 18,300 most in a hover | [A] from the table above |
| Fuel | Jet fuel, 6,125 kg real; the tank and burn set in the fleet's proportion when the Def is written | [A] |
| Armour | Skin class (2 mm, 4 MPa under Combat Extended), as the Osprey's body | [A] |
| Hit width | Her real 13 cells, through our width rule for Combat Extended | [code] |
| Research | Two projects [O, card `f35-get`]: `PhobosResearch_F35B`, 5,000, after the C-27J's and the radar's, to keep one; `PhobosResearch_F35BBuild`, 12,000, after it, to build one ([keeping her](vehicle-f35b-keeping.md), JK21) | The split [O]; figures and names [A] |
| Shell and work, once she may be built | Plasteel-heavy; 90,000 work; her parts by role, with the `Turbine` tag | [A] |

## What our flight needs first

Read in our code on 23 Dec 2026 [code]. Each is a shared change in D'thorga Framework, built in her first slices, with tests in the rules project.

| Row | The gap | What is built |
| --- | --- | --- |
| JT1 | A hovering aircraft is judged as a rotor everywhere: `RollRule.RollingShareThrust` has no caller, and the "shed this much" sum always uses the rotor's curve | The loadout says how it lifts (rotor, thrust). Thrust lift uses the thrust rule for the roll and the shedding sum. **Built (Framework 0.918.0).** The engine's own thrust ratings say it, so no loadout has to |
| JT2 | An aircraft that can hover ignores its most weight at take-off | The limit holds for every aircraft that states one. **Built (Framework 0.918.0).** |
| JT3 | An aircraft that can hover falls out of the sky in forward flight once its hover margin is under 0.6. A loaded jet's is about 0.43 | A loadout may say it is **wing-borne**: in forward flight it is judged as an aeroplane (engines running, weight under the limit), and the hover margin matters only when it slows to a hover. **Built (Framework 0.918.0).** It circles where it would hold, unless told to hold |
| JT4 | Every thrust rating counts towards the hover, and the best is always used | A rating may say **forward only** (afterburner) or **lift only** (the lift system). The hover check reads lift ratings; forward flight never reads them. **Built (Framework 0.918.0).** |
| JT5 | Nobody can choose a rating, and there is no afterburner | Afterburner is a rating a flight state or the pilot's switch allows ([below](#engine-and-lift)). **Built (Framework 0.918.0).** |
| JT6 | Vertical is always chosen when allowed; the player cannot ask for a short take-off | The take-off button shows both, each with its answer: roll length, fuel it costs, or why not. **Built (Framework 0.918.0).** Pressed, it takes the usual way; a right-click lists all of them [A] |
| JT7 | A state not listed for fuel burns as a hover | Every new state names its fuel phase, and a test refuses a state without one. **Built (Framework 0.918.0).** |
| JT8 | Loaded weight is worked out at most every 250 ticks | A release or a drop asks for the weight again at once. **Built (Framework 0.918.0).** The airdrops ask; the runs' releases do in `ar-s2` |

## Engine and lift

- **JT9. One engine, three ways of running** [A]. A new drivetrain on the turbine model, as the Harrier tie-in's Pegasus is built [code]:
  military power (116 kN, any time), afterburner (169 kN, forward only), and lift (180 kN, lift only, held for minutes as the real lift system
  is). Thrust figures are the maker's [P]; time limits and fuel shares are authored [A]. **The engine model reads all three since Framework 0.918.0**; her drivetrain Def
  comes with her (`f35-s2`). Her hover limit is worked out from the thrust, 18,349 kg in standard air, and is written nowhere else.
- **JT10. Afterburner** [A]. Used by itself for the take-off roll when the roll would otherwise be too long, for the climb out of a run under
  fire, and for a dash on the world map when the player asks. It burns about three times the fuel for about half as much thrust again [C], so
  the destination picker shows the fuel a dash costs before it is chosen. It makes her hot: heat seekers find her from further
  ([signature and sensors](vehicle-f35b-signature-sensors.md)). A switch on her bar reads **Afterburner: as needed / never**.
  **Built (Framework 0.918.0)**: the switch, the take-off roll and the dash, which the range circle and every fuel figure of the picker count. **The climb out of a run
  under fire** follows since Framework 0.923.0 (`ar-s4`): past its last shot, with something aiming at her (`RunWantsAfterburner`). On the roll it is opened only on a runway roll (lift system out, or chosen):
  her short roll already uses the lift system's full thrust [A].
- **JT11. The lift system is its own system and its own parts** [A]: the lift fan, its shaft and clutch, the swivelling nozzle, the roll posts,
  the doors. Each is a part by role, wears by use (the machine model's slice `ms-s10`, breakdowns from use and never dice), and shows on the
  Systems tab and its schematic page. With the lift system out she is an aeroplane: she needs a strip to land, and says so.
  **Built (Framework 0.921.0)** as shared parts any jet's loadout takes: the roles `LiftFan`, `LiftShaft`, `LiftNozzle`, `RollPost` and `LiftDoor`,
  worn only in a hover (the shaft fastest, about 250 straight landings from new to its worst; authored), the worst of them deciding the thrust [A].
- **JT12. Leaving** [A]. Short take-off is the usual way: the roll grows with her weight, from the thrust rule. Vertical take-off is offered
  only under the hover weight, and shows what it costs in load. The game's "refuse the pad, use the runway" setting still applies [code].
- **JT13. Coming back** [A]. Before a vertical landing she checks her weight against the hover limit. Too heavy, and the player is told the
  choice while she is still on her way home, with each answer's figure: **land rolling** (a strip is needed), **burn or dump fuel** down to
  the weight, or **drop stores** (they are lost, and a dropped bomb is not armed). Nothing is chosen for the player, and nothing is decided at
  the last second.
  **Built (Framework 0.921.0) for every aircraft of ours that hovers**: a letter as it turns for home, with the figures of each answer; no
  answer means it rolls onto a clear strip, or circles, as before [A]. **Dropping stores joins it in `f35-s3`.** Fuel is dumped only by one
  whose Def gives a rate: the Osprey does (Vehicles 0.178.0), since the Air Force's CV-22 dumps fuel and the Navy's CMV-22B took that system
  over ([the Pentagon's test office, 2020](https://www.dote.osd.mil/Portals/97/pub/reports/FY2020/navy/2020cmv22b.pdf) [P]). No rate was found
  for either aircraft, so 15 units a second is authored. Fuel is never dumped below what the way home needs [A].
- **JT14. Hot exhaust** [A]. A vertical landing or take-off heats the ground beneath her. Bare soil and stone take it; dry growth may catch, as
  a landing already may [code: `LandingSurface`]; wood and carpet burn; ordinary floors are worn. A heat-proof pad takes none
  ([keeping her](vehicle-f35b-keeping.md)). Leaks and fire need no setting in this game (the owner, 16 Dec 2026); the wear to floors is graded
  **low** (seen coming, mended with materials), so it starts on with the rest of her.
  **Built (Framework 0.921.0)**, for an aircraft whose Def says where its exhaust falls: wood and carpet catch fire, any other laid floor is worn
  by each straight landing or lift-off and breaks up after about 25 in its middle, and both are said before the order is given [A]. No aircraft
  has it yet. **The Osprey gets it with the pad of `f35-s8`, behind a setting** [O, card `f35-osprey-exhaust`, 28 Dec 2026: "Gate this behind a setting."]:
  JK24 of [keeping her](vehicle-f35b-keeping.md). A TerrainDef may say it is heat-proof, for that pad.
- **JT15. Fuel in the air** [A]: her probe takes fuel from the Osprey's tanker kit. Both nodes already have fixed names in the Osprey's tree and
  wait in its second batch; she is their first taker.

## Weapons, signature, air to air, keeping her

Each in its part record. In one line each:

- **JT16. Stores** [A]: weapons are things loaded onto stations by hand, inside her two bays or under her wings; what is carried sets her
  weight, her reach and how she is seen ([stores](vehicle-f35b-stores.md)).
- **JT17. Signature** [O, A]: her radar cross-section is worked out from what she carries and whether her doors are open, each time it is asked
  ([signature and sensors](vehicle-f35b-signature-sensors.md)).
- **JT18. Sensors** [A]: a radar, a camera, an all-round heat warning and listening gear, joined into one list of contacts she can pass home
  and to other aircraft.
- **JT19. Air to air** [A]: she meets what really flies: an air raid on its way, a look-see flight, an aircraft over the map
  ([air to air](vehicle-f35b-air-to-air.md)).
- **JT20. Keeping her** [A]: bought first and built later, a pad, a strip, upkeep by flying hours, a skin that wears, a pilot who can be lost and fetched
  ([keeping her](vehicle-f35b-keeping.md)).

## Flying her

- **JT21. Orders** [A]. She takes the fleet's orders and no private ones: Fly a mission, Taxi to the start, Come home dry, Turn on the spot
  and her stand ([aircraft orders](archive/aircraft-orders.md), AO1 to AO5), attack runs and the sortie ([attack runs](aircraft-attack-runs.md)), hold
  station, escort, scout round, bingo fuel and routes round threats [code].
- **JT22. One screen before a flight** [A]: the load screen, where stations are filled and the flight's answers are shown as they change:
  weight, take-off (roll or vertical), reach, weight on return, and how far off each kind of radar would see her. Its design, and how it meets
  the seven lines every screen is held to, is in [stores](vehicle-f35b-stores.md#the-load-screen). A mock-up page comes
  first (JT31).
- **JT31. The load screen as a page first** [O, card `f35-mockup`, 23 Dec 2026: "Yes, a page first"]. A private, dark page on which stations are
  filled and weight, roll, reach, weight on return and radar distances change at once. **It runs the real sums** [A: how]: those the Framework
  has already (the roll, the radar's reach) are carried over as they are; those not written yet (stores, signature) are worked out there from
  this record's figures, and the cases tried on the page become the tests of `StoresRule` and `SignatureRule`. The page says which figures
  are authored. It has the keys the screen will have. Slice `f35-s13`, made 23 Dec 2026: [the page](https://claude.ai/artifact/VWSVYCQXh7xuvAqrzU9LCy)
  (private to the owner), its [findings and test cases](vehicle-f35b-stores.md#what-the-page-showed).
- **JT23. What the pilot is told** [A]: in the words of the display mode (Plain, Operator, Engineer), one name for one thing on every screen
  and letter. Every warning tone has a sign to see, as every sound that warns does (slice `fx-s1`, built).

## The upgrade tree

Planned whole before her first picture, as every vehicle's is. Most of her upgrades are inside her skin and need no overlay; those that show
are listed under [art](#art). Stores, pylons and the gun pod are **not** nodes: they are stores, fitted and removed by hand. Nor is her helmet
display: it is a vehicle fitting ([keeping her](vehicle-f35b-keeping.md), JK15). Node keys are
saved once built and never renamed.

| Node | What it changes | Link | Real basis |
| --- | --- | --- | --- |
| `MissionComputer` | More contacts held and shared at once; a wider list of stores she can guide | Free-standing | The TR-3 computer refresh [C] |
| `EnginePowerAndCooling` | More electrical power and cooling: stronger jamming, the sensors run together without shedding | Free-standing | The engine core upgrade programme [C] |
| `SkinRenewal` | Her skin wears more slowly and is mended in fewer hours | Free-standing | Later coatings cure in 8 hours, not 24 ([Aviation Today](https://www.aviationtoday.com/2022/09/02/lockheed-martin-notes-high-mission-capable-rates-forward-f-35s-training-aircraft-lag/) [S]) |
| `GroundCollisionGuard` | A run's pull-out is flown for a pilot who has blacked out or is hurt | Free-standing | Automatic ground collision avoidance [C] |
| `RefuellingProbe` | Takes fuel in flight | Free-standing; the Osprey's node of the same name | The real probe |
| `ReflectorMounts` | Radar reflectors may be fitted, so friends and our own batteries see her on purpose | Free-standing | Real F-35s fly with reflectors in peacetime [C] |

**Written on 30 Dec 2026, waiting with her Def: one node, `EngineGrowthCore`**, the engine half of the row `EnginePowerAndCooling`. It cuts her fuel by 5.5%, 21.3 of 387 units a day: Pratt & Whitney's Growth Option 1.0
for the F135 burned 5 to 6% less on a test engine in 2017 [P, [the maker's release](https://www.rtx.com/prattwhitney/newsroom/news/2017/06/19/faster-and-farther-with-growth-option-1-0)]. The same release gives 6 to 10%
more thrust, which is not modelled: no node changes a drivetrain's thrust yet. **The others would do nothing today**, so none is written: the skin needs `f35-s8`, the probe `f35-s11`; no pilot blacks out in our
flight, and nothing reads a mission computer. `ReflectorMounts` could work now (0.931.0) but needs a picture on her. **She comes with the engine core alone** [O, card `f35-first-upgrades`, 30 Dec 2026]; the reflectors follow with her doors' pictures.

Its Mermaid diagram is drawn by `python scripts/check-upgrade-trees.py --write` when the tree's Def ships (piece `f35-s2.4`).

## Other factions' F-35Bs

| Where | What happens |
| --- | --- |
| **Who may have one** | Factions of spacer technology or better, and industrial ones only where a town's kept motor pool holds one [A]. Never from nowhere ([faction attacks](faction-attacks.md), FA37, FA46) |
| **A raid on us** | Only with "Enemy air strikes" on (FA49, off by default): she flies the same attack runs ours does, from a kept aircraft, in the time the flight takes. She is never a raid's transport |
| **Parked at a base we attack** | On her stand or pad, on the lite tier: hits are counted, nothing else runs. A jet destroyed there is lost from that town's pool |
| **One we capture** | Claimed with the claim order; she flies for us with whatever is loaded. Her skin is as worn as it was |
| **Their signature and sensors** | The same Defs, so the same on anyone's: theirs is as hard for our radars to see as ours is for theirs |
| **Cost with several on a map** | Nothing while parked. In the air: the flight step, and one sensor look every 30 ticks each ([signature and sensors](vehicle-f35b-signature-sensors.md#its-cost)) |

## Risk and settings

Each riskier behaviour is graded in its part record, with its setting. In brief (grades [A], for the owner to confirm; defaults marked [O] are the
owner's answers of 23 Dec 2026, four of them against the shared rule that a high risk starts off):

| Behaviour | What can be lost | Grade | Setting, default |
| --- | --- | --- | --- |
| Hot exhaust wears floors (JT14) | Floors, slowly, seen coming | Low | None of its own |
| Shot down over a map (attack runs, AR rows) | The jet and her pilot at once | High | "Aircraft can be shot down over a map", **on** [O, card `ar-shot-down`] |
| A fight in the air between places (JA) | The same, far from home | High | "Aircraft may fight in the air", **on** [O, card `f35-air-fight-default`] |
| The pilot ejects and may be taken (JK) | A person | High | "Downed pilots may be captured", **on** [O, card `f35-pilot-loss`] |
| A wreck teaches whoever reaches it (JK) | Her stealth against that faction, for good | High | "A lost jet's secrets can be learned", **on** [O, card `f35-wreck-prize`] |
| Her skin wears (JK) | Her stealth, slowly, shown as a figure | Low | "The F-35B's skin wears", **on** [O, card `f35-skin`] |
| A nuclear bomb of ours (JW18, JW23 to JW28) | The jet and pilot in their own burst; our own ground, if dropped there | High | "The F-35B may carry a nuclear bomb"; **on** [O, card `f35-nuclear-default`] |
| Our own batteries may fire on a silent jet (air zones) | The jet | High | The air zones' existing settings |

**What the four together mean** [A, said plainly]: from the start, with nothing switched, one bad flight can cost the jet, her pilot to a prison, and
her stealth against the faction that holds the wreck. Each switches off by itself. So the warnings carry the weight: the load screen and the
flight's order say which of these can happen on this flight, and players are told before any of it reaches a save (attack runs, AR45).

**No setting is added, removed or given a new default by this record**: it is a design. Each build slice reports its own.

## Art

Every picture is listed before the first is made. Paid pictures, two tries and a pick card each, the owner's spending cap first; never a
stand-in body. The body is bare: no stores, no pylons, no pilot, no damage, doors shut, lift fan door shut, nozzle straight.

| Set | Pictures |
| --- | --- |
| Body | North, east, south, with paint masks; an icon |
| Moving parts | Weapon bay doors open (both sides); the lift fan's upper door and its small doors open; the nozzle swivelled down; the canopy open; the probe out |
| Stores | One picture per store per place it can be seen (under a wing, on a rail); the pylons; the gun pod. Stores inside the bays are seen only with the doors open |
| Damage looks | One per part and facing, and the canopy glass, as the fleet's |
| Effects | Afterburner flame; heat shimmer under a hover; scorch on the ground |
| Upgrade overlays | The reflector mounts. The rest are inside her skin |
| Icons | One per button, per store and per upgrade node, drawn locally |
| Colours | Her greys as drawn, with paint masks for any colour, and a House D'thorga template on those masks ([keeping her](vehicle-f35b-keeping.md), JK20) [O]. No second picture set |

**Her body is made and waits for the pick** (30 Dec 2026): two tries, US$0.60 of US$5.00, both exported; the plan, the spending and what is left are in
[her picture record](../../assets/phobos-vehicles/requests/f35b-paid-record.md).

**Canvas** [A]: 14.9 by 19.2 cells at 120 px a cell, as the C-27J, so that it falls on whole blocks of 256 px (128 was planned). **The pictures agree both ways**: a store is drawn when carried and gone when released; nothing is drawn that is not aboard.

## Sound

Her own full set, as each vehicle has: start, idle, military power, afterburner, the lift fan, the hover, the nozzle and doors, the canopy, a
pass overhead. A real, named machine may use public-domain, CC0 or CC BY recordings (US government footage is the usual source). Her set may
use the aircraft sound model (card `sl-next`, answered 23 Dec 2026: use it, and train again with more Osprey). **A supersonic pass and the afterburner are heard by people and animals beneath** [A]: a mood
note and startled animals, with a sign to see for each, in the [keeping her](vehicle-f35b-keeping.md) record's noise row.

## Build slices

In `config/designs/f35.json`; each is its own session. Order and waits:

| Slice | What it builds | After |
| --- | --- | --- |
| `f35-s1` | The flight gaps (JT1 to JT8) and the engine's three ways of running (JT9, JT10), in the Framework, with rules tests | `ms-s10` |
| `f35-s2` | The aircraft: Def, lift system, parts bill, two researches, buying one, tree, short take-off and vertical landing (JT11 to JT14, JK19, JK21, JK23), the standard's lines | `f35-s1`; the body's pictures |
| `f35-s3` | Stores: stations, loading, the load screen, the first strike weapons (JW) | `f35-s2`, `ar-s2`, `f35-s13` |
| `f35-s4` | Signature by load, heat, and the Dead Man's Switch tie-in told the truth (JS1 to JS6) | `f35-s3` |
| `f35-s5` | Sensors and shared tracks, and the helmet display that shows them (JS7 to JS16, JK15) | `f35-s2` |
| `f35-s6` | Jamming and quiet running (JS17 to JS19) | `f35-s5` |
| `f35-s7` | Air to air (JA) | `f35-s3`, `f35-s5` |
| `f35-s8` | Keeping her: pad, ramp, shelter, upkeep, skin (JK1 to JK9) | `f35-s2` |
| `f35-s9` | Her pilot and her wreck, their settings on (JK10 to JK14, JK16, JK17) | `f35-s2`, `ar-s4` |
| `f35-s10` | Art and sound | Its spending cap |
| `f35-s11` | Fuel in the air, with the Osprey's tanker kit (JT15) | `f35-s2` |
| `f35-s12` | Sketch: what comes after her | `f35-s3` |
| `f35-s13` | The load screen as a private page that runs the real sums (JT31). **Numbered late, built early**: before `f35-s3`. **Made** 23 Dec 2026 | - |
| `f35-s14` | A nuclear bomb, behind its setting and keys (JW18, JW23 to JW29) | `f35-s3`, `ar-s2` |
| `f35-s15` | Sketch: satellite guidance reads a real navigation signal (JS13) | `f35-s5`; the navigation constellation's own record |
| `f35-s16` | Sketch: the people behind the keys, for her, silos and the submarine (JW30) | `f35-s14` |

## Generations ahead

**After her** (sketch `f35-s12`, each its own plan when opened) [A]:

- **JT24. A stores contract for every aircraft**: stations, stores, signature by load and runs are XML Defs in the Framework from the start,
  so the Osprey, the C-27J, a later helicopter, the F-35A and F-35C, and other authors' jets take them up without new code (tracker row MV12).
  A modders' page and the stability promises go with the first release.
- **JT25. The A and the C** are Defs on the same contract: the A an aeroplane with an inside gun and more fuel, the C with a bigger wing and a
  hook. Neither needs new mechanics beyond a ship's wires for the C.
- **JT26. Decks and forward bases**: a ship she flies from, with a ramp ([working boats](working-boats.md)); a forward arming and fuelling
  point the Osprey supplies; a client's landing field (CS9); a stretch of road as a strip.
- **JT27. Wingmen and helpers**: crewless wingmen (UA19), the tanker, an early-warning aircraft (its radar dome exists).
- **JT28. Air power in the world**: holding the sky over a region; air defences beaten down before a strike; airspace in
  [territories](territories.md); overflight in diplomacy; treaties that count aircraft, as the submarine's count tubes (`sub-wm-s6`);
  campaigns that mix silos and aircraft ([launch control](launch-control.md), `lc-s8`).
- **JT32. Marks on launch control** [O, card `f35-launch-control`, 23 Dec 2026: "As marks only"]. A planned sortie shows on
  [launch control](launch-control.md)'s maps and timeline as a mark: her target, and the time she is due over it, so silos and aircraft can be
  timed together. She is never ordered, armed or changed from there; a click opens her own orders. Its letter and shape follow `lc-s11`.
- **JT29. Tools**: an air replay (what the defences would have made of a save's past flights, and what a changed figure would); a Companion
  page; gate checks so faults cannot return (a store with no trade row, a station with no picture, a state with no fuel phase).

**Left room for, not designed** [A]: a spacer-age successor; flying from a gravship's deck; strikes guided from orbit.

**JT30. What a next game would need** [A]: the stores, signature and engagement sums are game-free rules in the Framework's `Rules/`, with
tests. A next game supplies data (its aircraft, stores and radars as rows) and an adapter for its own flight and damage.

## Candid notes

- **This is the largest vehicle design we have.** Strike alone is a whole aircraft. If a part's worth looks thin once its first slice is in
  play, the agent will say so and recommend setting the rest of that part aside.
- **Air to air is the part most at risk of being hollow.** It is designed round what really flies today (air raids from kept airfields, look-see
  flights, raiders' aircraft over the map), which is enough for a first slice; a rival air force waits on faction attacks' slice `fa-s7`.
- **Her whole worth rests on runs that feel good.** That is why the owner pointed at potemkinvillager's, and why the shared record is first.

## Open questions, as cards

Every option offered is listed, the agent's lean in bold [A]; the last column is the owner's answer. Those marked waiting are on the Decisions page.

| Card | Question | Options | Answer [O], 23 Dec 2026 |
| --- | --- | --- | --- |
| `f35-first-upgrades` (30 Dec 2026) | Which upgrades does she have when she first comes into the game? | **The engine core alone** · The engine core and the reflectors · Wait until all six do something | The engine core alone (30 Dec 2026) |
| `f35-sound-first` (30 Dec 2026) | Should she wait for her own engine sounds? | Bring her in, silent until they are made · **Wait for her sounds** · Borrow the Osprey's turbines for now | Wait for her sounds (30 Dec 2026): sounds to pick from are the next piece of work |
| `f35-first-stores` | Which weapons does the F-35B carry first? | Her real loads only · Real loads, plus rockets, incendiaries and cluster bombs · **Real loads on her; every kind built in the kit** | Real loads on her; every kind built in the kit |
| `f35-munitions-tag` | Should munitions get a trade tag of their own, beside your eight? | **Yes, their own tag** · Use an existing tag · Never sold | Yes, their own tag |
| `f35-nuclear` | Should she be able to carry a nuclear bomb? | **No** · Left room for, not designed · Yes, design it | Yes, design it |
| `f35-antiship` | Should she get a weapon against ships and boats? | **Later, with other factions' boats** · Design it now · No | Later, with other factions' boats |
| `f35-mockup` | Should the load screen be made first as a private page that runs the real sums? | **Yes, a page first** · No, straight to the game | Yes, a page first |
| `f35-signature-figures` | Are the authored radar sizes about right? | **As proposed** · Less stealthy clean · More stealthy | As proposed |
| `f35-signature-words` | What is her radar size called on screen? | Radar size · **How far she is seen** · Radar cross-section | Radar cross-section |
| `f35-navigation` | What do satellite-guided bombs need? | The signal is always there · **Design a navigation constellation** · Any of our satellites overhead will do | Design a navigation constellation |
| `f35-air-to-air-depth` | How much of air to air is built before a rival air force exists? | **The first part, then see** · All of it · Hold it all | The first part, then see |
| `f35-air-fight-default` | Should 'Aircraft may fight in the air' start on or off? | **Off, by the rule** · On | On |
| `f35-skin` | Is her radar-absorbing skin modelled as a part that wears? | **Yes, it wears** · No, a fixed figure · Yes, behind a setting, on | Yes, behind a setting, on |
| `f35-helmet` | Is her helmet an item of its own? | **No** · Yes | Their own answer: "Make it part of the vehicle fittings though, because I feel being apparel instead is something too messy for the player to manage, even for myself who loves these kinds of systems." |
| `f35-get` | How is an F-35B got? | Built at home only · **Built, or bought from a close ally** · Bought first, built later | Bought first, built later |
| `f35-pilot-loss` | A pilot who ejects away from home: what may happen to them? | **Rescue; capture behind a setting, off** · Rescue; capture behind a setting, on · No site | Rescue; capture behind a setting, on |
| `f35-wreck-prize` | May a faction learn from her wreck? | **Yes, behind a setting, off** · Yes, behind a setting, on · No | Yes, behind a setting, on |
| `f35-colours` | Which paint does she come in? | Her real greys, and a House D'thorga scheme · Her real greys only · **Her greys, with paint masks for any colour** | Her greys, with paint masks for any colour: "Still include House D'thorga as a template, if possible ^ ^" |
| `f35-launch-control` | Should an aircraft's planned strike show on launch control? | **As marks only** · In full · No | As marks only |
| `f35-nuclear-place` | Where does she carry her nuclear bomb? | **Under a wing only** · Inside a bay · Either | Under a wing only |
| `f35-nuclear-keys` | When are the two keys turned for it? | **At home, before she leaves** · By radio, over the target · As the two-keys setting says | Their own answer: "We could do either at home or by radio, with inherent risks for each that we could later design with more in-depth systems ^ ^ Maybe something to do with mental breaks even, I'm not sure." |
| `f35-nuclear-default` | Should 'The F-35B may carry a nuclear bomb' start on or off? | **Off, by the rule** · On · No setting of its own | On |
| `f35-seller` | Who sells an F-35B? | **A close ally only** · Any friendly town with an arsenal · An arms dealer | Their own answer: "A close-ally for cheaper or an arms dealer for a premium." |
| `f35-build-unlock` | What does learning to build one need? | **Research; faster with one to study** · Research alone · One of our own first | Research; faster with one to study |
| `f35-house-scheme` | Which colours is the House D'thorga template? | **The crest's** · The Dragonself's · Greys with house trim | The crest's |
| `f35-outside-sizes` | Should what hangs outside add less to her radar cross-section? | **Smaller figures, so each store counts** · Keep them as they are | Smaller figures, so each store counts |
| `f35-heavy-bomb` | Should she carry a 2,000 lb bomb under her wings? | **Yes, in the first batch** · Later · No | Yes, in the first batch |
| `f35-picture-cap` | What is the most her pictures may cost, and may they be made? | **Up to US$5: her body and doors first** · Up to US$15: everything in one go · Not yet | **Up to US$5: her body and doors first** (28 Dec 2026). Her weapons' pictures are asked about once her body is picked |
| `f35-osprey-exhaust` | Should the Osprey's exhaust burn and wear floors too? | **Yes, once the heat-proof pad can be built** · Yes, now · No, only jets | Yes, once the heat-proof pad can be built: "Gate this behind a setting." (28 Dec 2026) |
| `f35-osprey-for-sale` | May the Osprey and the C-27J be bought whole too? | **Yes, both, after the research that builds them** · Yes, before any research · No, only the F-35B | Yes, both, after the research that builds them (28 Dec 2026): in Vehicles 0.184.0 |

## Who chose what

- **The owner**: the jet and its place in the order; real names; armed as the real machine; our own flight; real proportions; all eight
  answers in [the owner's choices](#the-owners-choices); the 25 answers of 23 Dec 2026 under [open questions](#open-questions-as-cards).
- **Agent proposals, for the owner to accept or change**: every row marked [A]; every figure in "the aircraft in game"; the tree; the build
  order; the risk grades. Open ones are cards.
- **Agent defaults**: the row letters, the file layout, the hub and its parts.

## Sources

Named beside each figure above. **Unverified** (not read on its own page, or from a page whose authorship could not be checked): the empty
weight to the kilogram; cruise speed; the short take-off and bring-back requirements; the exhaust temperature; every public claim about her
radar size ([signature and sensors](vehicle-f35b-signature-sensors.md)). No endorsement by any maker or service is implied. "F-35" and
"Lightning II" are Lockheed Martin's names for the real aircraft; ours is a fan-made likeness in a free mod.

**Checked on the Workshop** (23 Dec 2026, `scripts/workshop-research.py collection`): neither community list of Vehicle Framework mods
(3497770083, 3419713592; 363 items) holds an F-35 or any stealth jet. The jets there are potemkinvillager's Harrier, A-10 and Su-25, and
EA-6B Prowler, all tied into our systems already.

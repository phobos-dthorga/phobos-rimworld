# Radar, air defence and countermeasures: what a radar adds beyond missiles (28 Nov 2026)

**Status (30 Dec 2026):** mostly built. **Built:** the radar sum, warnings, contacts, weather and jamming, batteries, radar-aimed
guns, enemy sites, being hunted, passive radar, guard calls and bluffs, things in orbit. **Not built:** shoulder-launched missiles
(RD12, part of RD14), Fortified's network (RD15), an enemy's missiles at our radars (RD18), RD20 to RD29, RD31. **Waits on:** the
owner's word; RD24 on `si-s16`.

**A research record.** The owner, 28 November 2026, asked "what would things like RADAR, ECM, etc. add to the game outside of that than
just missiles? And perhaps disabling turrets, mechs, etc. as well?", then asked for "a strict research and record purview for this
RADAR, ECM, etc. design", and, on reading the plan: "I want to implement everything eventually from the suggestions you came up with".
Earlier the same day: "introducing a more realistic type of aerial warfare into the game with SAM sites, a properly simulated RADAR,
etc. is something I kind of want to undertake myself anyway".

It grows out of the radar sketch in [electronic warfare](electronic-warfare.md#a-detailed-radar-simulation-a-sketch-several-slices-away),
which it replaces as the place radar is designed, and builds on [air-defence tie-ins](air-defence-tie-ins.md), the radio's physics
(`src/PhobosRadio/Physics`) and [radio world coverage](../archive/radio-world-coverage.md).

How to read it: **[C]** read from code on 28 Nov 2026, **[D]** from a Def as patched, **[S]** a source named beside it and listed under
[Sources](#sources), **[inferred]** the agent's reading, **[authored]** a figure we would make up and label, **[unverified]** a real-world
claim with no source opened for this record. **Kind** is **XML** (Defs and patches only), **C#** (our own code) or **hook** (a Harmony
patch into the game's or another mod's code, in a tie-in assembly loaded only with that mod). **Risk** is graded by the shared rule
(`external/phobos-modkit/rules/designs.md`): what the player can lose, how much at once, and whether they can see it coming. Every grade,
lean and figure is the agent's proposal until the owner confirms it.

## Read this first

- **No radar of ours detects anything today.** "Radar" is an aircraft capability that gives back half the aim lost in bad weather
  (`AvionicsAimRule.Factor`, `AirCombatRule.cs:219` [C]) and that a hostile jam field switches off (`AirCombat.Works`,
  `AirCombat.cs:52` [C]). There is no two-way radar sum, and every antenna is one flat gain with no direction [C].
- **On a RimWorld map, range barely matters.** At the radio's default 1 m a cell (`RadioMod.metresPerCell` [C]) a map is a few hundred
  metres across, and the worked example below sees a fighter at about 50 km. On a map a radar is decided by walls, roofs, ground clutter
  and telling friend from foe, not by range. **Range, the horizon and rain matter on the world map**, where the radio counts a tile as
  1 km on VHF and UHF and 30 km on HF (`RadioRulesDef.metresPerWorldTile`, `hfMetresPerWorldTile` [C], both authored). **Radar uses
  30 km a tile** (the owner's card 1): a search radar covers a few tiles, its horizon about eight.
- **A raid does not exist before it lands.** The game decides it, places it and drops it in one tick (`IncidentWorker_Raid.
  TryGenerateRaidInfo` [C]); no hostile raid is ever a world-map object. **Early warning can only mean holding the raid back and
  announcing it**, as our radio's allied warning already does (`RadioNews.TryHold`, a prefix on `Storyteller.TryFire` [C]).
- **Three mods on the owner's list already hold raids for a warning.** Ours (an ally on the radio, 3 hours); Dubs Rimatomics (its radar
  with the ATOM upgrade defers a raid by 6 to 40 ticks per raid point, a quarter of that for drop pods); and Fortified Features Framework
  (any radar of a faction hostile to a falling pod's crew takes the pod out of the sky for a warning window) [C]. **Ours and Rimatomics'
  can both delay the same raid** today [inferred from both codes]: the raid we hold fires again as "queued", passes our prefix, and can be
  held a second time by Rimatomics; and a drop raid can then be held a third time by Fortified as it falls. Row RD7 proposes one hold per
  raid.
- **It was worse than a double hold, and it is fixed** (28 Nov 2026, read in both codes while building the fix [C]). Rimatomics fires a
  raid it held as a fresh one (`Storyteller.TryFire(fi, false)`), so our radio held it again. And when Rimatomics held a raid our radio had
  queued, the game's queue tried it again within about 833 ticks, past Rimatomics' own check, so the raid arrived then, and again when
  Rimatomics let its copy go: **the same raid over and over**, while an ally was in reach and an ATOM radar ran. The owner's PG2 had no
  ATOM upgrade, so it never struck there [D]. **The fix (Framework 0.383.0):** `RaidHolds` in D'thorga Framework records each raid our mods
  hold (saved), and while a held raid is let go (ours from the game's queue, Rimatomics' from its own) nothing holds it again: our radio
  stands down, Rimatomics' ATOM check is skipped, and Fortified's radars catch no pods. The first hold counts.
- **Another mod can plug its own radars and interceptors into Fortified's air-defence network**, in C#, but a world-map fire-control radar
  with locks and channels can only be Fortified's own ([what Fortified's network allows](#what-fortifieds-network-allows)). Fortified's
  detection ignores terrain and weather; ours would not.
- **The game has no "degraded" state.** EMP stuns a turret or a mechanoid completely, or not at all (`StunHandler` [C]). "Worse, not
  frozen" (rows RD25 to RD27) is new behaviour each time: a longer aim, a shorter reach, a weaker hold on a target.
- **Combat Extended's turrets are another class** (`Building_TurretGunCE : Building_Turret` [C]). Every turret hook is written twice.
- **The jamming that switches turrets off and stuns mechanoids in the owner's game today is the EA-6B Prowler author's**, not ours. Inside
  its 44 cells: a turret with no crew seat shuts down one time in four and otherwise cannot fire at aircraft; shields go down; powered
  buildings flicker off; mechanoids aim at half, move and work at three quarters, and take a small EMP hit 5 % of the time; its own
  faction is spared, everyone else is not [C]. This record does not change it.
- **The detection figure most often quoted is for the wrong target.** "About 13 dB above the noise" is a steady target; a real,
  fluctuating aircraft needs about 21 dB for the same odds on one look (MathWorks [S]). The worked example shows both.

## What exists today

| Piece | What it does | Where |
| --- | --- | --- |
| The radio's physics | Free space, the radio horizon, plane earth, ridges between tiles, the noise floor, barrage jamming as noise, the HF tables. All one-way | `src/PhobosRadio/Physics/Propagation.cs`, `TerrainRule.cs`, `NoiseFloor.cs`, `Jamming.cs`, `HfTable.cs` [C] |
| World coverage picture | A budgeted world-map picture (1.5 ms a frame, 200 tiles at most), built only while shown | `src/PhobosRadio/Services/WorldCover.cs` [C] |
| Aircraft as radar targets | Each loadout has a radar "size", on The Dead Man's Switch's scale (a range multiplier, 1.4 to 4.0), not square metres | `AirTrackSpec.size`, 13 loadouts [C], [D] |
| Warning receiver | Hears DMS Expedition's air defence track, lock and launch, and fires a salvo at a launch | `AirCombat.Heard` [C] |
| Jam fields | Blind a hostile vehicle's radar and warning receiver inside a flat radius | `JamFields.cs`, `Rules_VehicleSystems.xml:400-403` [C] |
| Self-protection pod | Automated turrets miss the carrier 30 % of the time | `EcmPod.cs` [C] |
| Sonar | An active ping finds things in water, and is heard at twice its range: the same one-way against two-way idea as a warning receiver | `CompPhobosSonar.cs`, `SonarRules.cs` [C] |
| Allied raid warning | Holds a fresh storyteller raid for 3 hours when an ally is in radio reach, and sends a letter | `RadioNews.cs` [C] |
| Rough landings | A landing in poor visibility without instruments, or in the dark without lights, may go wrong | `RoughLandings.cs:54-99` [C] |
| Air targets over a map | Hostile aircraft over a map are exposed to another mod's air defence | `SkyfallerInterception.cs:62-71` (`AirTargets`) [C] |

**Other mods on the owner's list that already do some of this** [C]:

| Mod | What it does |
| --- | --- |
| Fortified Features Framework (since 28 Nov 2026 the home of DMS Expedition's air defence) | Search radar, fire-control radar, close-in weapons, missile launchers, jammers; holds a falling drop pod for a warning, shown as an alert; a public plug-in interface our aircraft already use |
| Dubs Rimatomics (active) | Its radar dish, with the ATOM upgrade, holds raids for a warning; can turn a centre drop into an edge drop for stored power; works only unroofed |
| Combat Extended (active) | A close-in weapon that shoots skyfallers; an artillery marker that needs a worn radio pack; shells that cross the world map |
| Vanilla Gravship Expanded (active) | Signal jammers that delay a gravship threat, or block landings and launches within 55.9 cells |
| Atmosphere Overhaul (installed, **not active**) | Its own Doppler weather radar and a store of future weather that can be read ahead |

## The main idea: one physics, read two ways

A radar is a radio whose signal goes out and comes back. The radio already sums one path; a radar sums two, with the target in between.
Everything else in this record follows from that, or from holding something back long enough to be seen.

```mermaid
flowchart LR
  TX["Radar sends<br/>(power, antenna)"] -->|"one path:<br/>falls as distance squared"| T["Target<br/>(its radar size)"]
  T -->|"echo back:<br/>falls again"| RX["Radar hears<br/>(antenna, noise floor)"]
  TX -->|"one path only"| RWR["Warning receiver<br/>on the target"]
  J["Jammer"] -->|"one path"| RX
  RX --> D{"Echo stands<br/>above noise and jamming<br/>by enough?"}
  D -->|"yes"| C["Contact"]
  D -->|"no"| N["Nothing seen"]
```

- **The echo falls with the fourth power of distance**; doubling the range costs 12 dB, where a radio link loses 6 (NAWCWD TP 8347,
  sections 4-3 and 4-4 [S]).
- **A warning receiver hears the radar one way**, so it hears it from much farther than the radar sees it; in practice the horizon is
  its limit (USAF Academy ECE-495, lesson 11 [S]).
- **Jamming travels one way too**, so a jammed radar sees nothing far off and sees again close in: the burn-through range
  (NAWCWD TP 8347, section 4-8 [S]). Jamming hides; it does not break anything.

### A worked example

A search radar of our own, every figure **[authored]** except where a source is named. The sums are the handbook's, done with the
radio's constants (the same sum reproduces the handbook's own example, −77.52 dBm, to 0.01 dB).

| Step | Figure |
| --- | --- |
| Radar | 3 GHz (S band), 100 kW peak (80 dBm), 33 dBi antenna, 1 MHz receiver, 5 dB noise figure **[authored]** |
| Noise floor | −174 + 60 + 5 = **−109 dBm** |
| Needed above it | 13.1 dB for a steady target, **21.1 dB for a fluctuating one** (Swerling 1, 90 % chance, one false alarm in a million; MathWorks [S]) |
| Sees a fighter (5 m² [S]) | **50 km** (79 km if the target were steady) |
| Sees a cargo aircraft (100 m² [S]) | **106 km** |
| Sees a helicopter (about 3 m², [unverified], from slides not opened) | 44 km |
| Sees a person (1 m² [S]) | 33 km, if nothing were in the way |
| Sees a mortar bomb (0.01 m², [S], marked "citation needed" at the source) | 10 km |
| Horizon, 10 m mast to an aircraft at 150 m | 63.5 km; at 3,000 m, 239 km (4/3 Earth, the radio's own rule) |
| A 100 W jammer on the fighter, all in the radar's band | Burn-through at **0.9 km**: the jammer wins almost everywhere |
| The same 100 W spread over 200 MHz (barrage) | 23 dB weaker in the radar's 1 MHz: burn-through at **12.6 km** |
| The fighter's warning receiver (−60 dBm, **[authored]**) | Hears the radar to 3,550 km by the sum; **the 239 km horizon is the real limit** |
| Heavy rain (25 mm/h), 20 km out and back | 0.3 dB at 3 GHz; **28 dB at 10 GHz** (ITU-R P.838-3 [S], our arithmetic) |

What it teaches the design: a self-protection jammer aimed at one radar nearly blinds it; a barrage jammer still hides a fighter beyond
about a dozen kilometres; a warning receiver always hears first; and a high-frequency radar is blinded by heavy rain where a low one
barely notices. Each of these falls out of the sums with no rule of its own.

## Part 1: the radar sum

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| RD1 | **The two-way sum** | The radio's one-way terms, twice, with a target's radar size between → a margin above noise and jamming, as for a link | **Lets** every later row ask "is it seen?". **Stops** nothing. **Changes** nothing by itself. **Noticed by** nothing yet: a foundation, stated | C#, game-free, in the radio's physics library, with rule tests. Arithmetic only | None. **Take first** |
| RD2 | **Radar size in square metres** | A size for each vehicle Def, pawn body size, drop pod, shell and aircraft → the target term of RD1. DMS's own scale stays for its tie-in | **Lets** a large transport show far off and a small drone late. **Stops** nothing. **Changes** which aircraft escorts. **Noticed by** every radar of ours and, through the tie-in, DMS's | XML: one figure per Def, defaults by body size and mass **[authored]**, real figures where a source gives them (the table under [Sources](#sources)) | None. **Take first** |
| RD3 | **Horizon and terrain shadow** | Radar height, target height, the ridges between tiles (`TerrainRule.Worst`) and, on a map, mountain and thick roof → seen or hidden | **Lets** a mountain base hide, and a low flyer slip under. **Stops** a valley radar seeing out, and a buried base seeing in. **Changes** where a radar is built: on a hill, a tower or a mast. **Noticed by** raiders' aircraft (they fly low where they can), the player's siting | C# over the radio's existing terrain walk. Once per contact per radar, when a contact appears or moves a tile | None. **Take first** |
| RD4 | **Rain and clutter** | The weather's rain rate, the band, and a target's height above ground → a loss in rain; a clutter floor for low targets | **Lets** a low-band radar see through a storm. **Stops** a high-band radar in heavy rain, and any radar seeing a man in the grass. **Changes** which radar a player builds for which job. **Noticed by** the weather, the player's choice of band | C#: one ITU-R P.838 term per band, refreshed when the weather changes; clutter a fixed floor by height **[authored]** | None. **Take** |
| RD5 | **Jamming by the sum: burn-through** | Our jam fields and radio jammers as noise in a radar's band → replaces today's flat "inside the radius, radar does not work" | **Lets** a radar see again close in. **Stops** a jammer blinding a radar at its doorstep. **Changes** built behaviour: fields now fade with distance. **Noticed by** the Prowler player, every jammed radar, aircraft escorts | C#: `Jamming.AtAntennaDbm` already exists; the sum moves into `AirCombat.Works` for `radar`. Read when the field set changes (the noise snapshot's signature) | **Low**: changes when a radar works; nothing is lost at once. **Chosen by the owner (card 5)**: it replaces the flat radius, with no setting to bring it back; a change to built behaviour, said so in the changelog when built |

**How it reaches the world map.** A contact on the world map is checked tile by tile, the way [radio world coverage](../archive/radio-world-coverage.md)
checks a link: distance in tiles at 30 km a tile (the owner's card 1), the ridges between, and the
rain at the radar's tile. A contact on a map is checked in cells, where only walls, roofs, mountains and clutter decide.

## Part 2: what a radar tells the colony

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| RD6 | **A radar station and its scope** | A building (search radar: mast, antenna, power, a crew seat for its full range) → contacts, and a scope window: a sweeping picture with blips, range rings and bearings | **Lets** the player see the sky. **Stops** nothing. **Changes** where power and staff go. **Noticed by** the colony (a work type to man it), every later row | C# and XML, with its own art. The scope draws only while open; contacts refresh every 30 ticks while the radar runs **[authored]** | None. **Take first**: the output must be seen, or the sums are wasted |
| RD7 | **Early warning, and one hold per raid** | A fresh storyteller raid arriving by air (drop pods, aircraft, shuttle; walk-in raids are not held, the owner's card 2) while a radar on that map runs → held, then announced as contacts: "6 to 10 contacts, north-east, about 2 hours" | **Lets** the player prepare. **Stops** surprise centre drops on a watched colony. **Changes** how a base is defended: time, not walls. **Noticed by** the raid (it arrives as announced), the storyteller (the raid is the same raid), letters, other mods' holds | Hook: our existing `Storyteller.TryFire` prefix gains a second reason to hold. **One hold per raid** (the owner's card 3), **built** in Framework 0.383.0 (`RaidHolds`): a raid we hold is marked, and while any held raid is let go, our radio, Rimatomics and Fortified all let it through. The radar's hold calls `RaidHolds.MarkHeld` as the radio's does | **Low**: it helps the player; the raid is the same. **Chosen by the owner (cards 2 and 3)**: drop and air raids only. The count and bearing are given honestly blurred: a range, not a number **[authored]** |
| RD8 | **Contacts on the world map, letters and alerts** | Our aircraft in flight, other factions' aircraft, shells crossing the map (Combat Extended), held raids as approaching contacts → world-map icons with a ring for each radar's reach; letters for new threats; an alert while one is inbound | **Lets** the player follow the sky beyond the map. **Stops** nothing. **Changes** planning of flights and convoys. **Noticed by** the world map, the letter stack | C#: an ordinary world object per contact (we already ship one: `WorldObject_PhobosRelayMast`), a drawing layer like the radio's coverage, budgeted per frame | None. **Take** |
| RD9 | **Friend or foe** | A contact is "unknown" until identified: by a transponder answering (our vehicles, allies who carry one), by its owner being known, or by being seen → unknown, friend or hostile | **Lets** a trader's shuttle and an ally's drop be told from a raid. **Stops** certainty: an unknown contact may be either. **Changes** what a warning means. **Noticed by** allies (a transponder fitting for them), friendly fire rules of our own air defence | C# and a fitting. A falling pod has no side of its own; friend and foe are told by contents in the game, CE and Fortified alike [C], so the honest picture is "unknown" until our rules say otherwise | **Moderate** if our own air defence (Part 3) may fire at unknowns: an ally's shuttle could be lost. That choice has its own setting, **off** (fire only at identified hostiles). **Take** |

**Other factions' ordinary flights and their missiles at each other**, for RD8 and RD9 to show, are built (Radio 0.213.0, [the sky](../world/living-region.md#slice-4-the-sky-as-built-radio-02130)), with trails and a past ([how things changed](../archive/history-views.md)). Our own air defence must then leave the ones that mean no harm alone.

**Helpers on their way to you** can be shot down by enemies of theirs, with a setting that is off to start: the sites on the world map are built in D'thorga Framework 0.458.0 ([the way there](../archive/faction-dispatches.md#the-way-there-and-what-is-on-it), FD20 and FD24). **RD14's batteries on the world map are these same sites**; **they fire at your own aircraft too from 0.460.0** with Radio Framework 0.212.0, with a setting of their own, off to start ([as built](../archive/faction-dispatches.md#your-own-aircraft-and-your-own-batteries), rows 1769 to 1777). Of RD14 a battery on an attacked base's map and raiders' shoulder-launched missiles (RD12) remain.

## Part 3: our own air defence

The owner's wish of 28 Nov 2026: SAM sites and a properly simulated radar of our own. Real batteries split the work between a search
radar that finds, a fire-control radar that tracks and guides, and launchers (NAWCWD TP 8347 glossary [S]; the Hawk battery's PAR,
CWAR, HPIR and ROR radars, Wikipedia [S]).

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| RD10 | **A battery: search, fire control, launcher** | RD6's search radar hands a contact to a fire-control radar, which locks and guides a launcher's missile → a hit chance from the guidance kind, the target's speed and evasion, countermeasures and the jamming margin | **Lets** the colony shoot down raiders' aircraft and, on the world map, aircraft crossing its reach. **Stops** an air raid going unanswered. **Changes** base layout (three linked buildings), power and research. **Noticed by** raiders' aircraft (they evade, flare, jam), the warning receivers of whoever is targeted | C#, XML, art. One lock per fire-control radar at a time **[authored]**, guidance kinds as Defs: command, semi-active, active, infrared, beam riding, track-via-missile (each described under [Sources](#sources)) | **Moderate**: missiles are spent and a missile can miss. **Take** |
| RD11 | **Engagement envelopes** | Each launcher Def gives a minimum and maximum range and height → a contact outside it cannot be engaged, however well it is seen | **Lets** low flyers slip under a long-range system, and short-range ones cover the gap. **Stops** one launcher doing everything. **Changes** which systems are built together. **Noticed by** raiders' aircraft choosing heights | XML; real envelopes for reference (S-75, Hawk, Rapier, Stinger, Strela-2; sources disagree on some and the record lists both) | None. **Take** |
| RD12 | **Shoulder-launched missiles** | An infrared missile a colonist carries → aimed at a hot engine within a few kilometres, no radar needed, fire and forget | **Lets** a colonist defend a caravan or a camp. **Stops** helicopters hovering at leisure. **Changes** a raid on a camp. **Noticed by** engines' heat (row AD5 of the air-defence record), flares | XML weapon with a C# verb. Heat from our engine figures: `AircraftSignature.Heat`, which heat suppressors lower ([GP1](../aircraft/aircraft-protection.md#what-gp-s6-built)); built, their upgrade no longer needs the defensive aids | **Moderate**: a missile can miss and is spent. **Take** |
| RD13 | **Radar-aimed guns** | A gun turret linked to a fire-control radar → aims better at aircraft and falling things; without the radar it aims as now | **Lets** a gun defend against aircraft and pods. **Stops** nothing. **Changes** a gun's place in a base. **Noticed by** the radar (it must run, and can be found: RD17) | C# on both turret classes (the game's and Combat Extended's). No public figure separates radar from optical aiming with the proximity fuze set aside, so the bonus is **[authored]** | None. **Take** |
| RD14 | **Enemy batteries, and raiders' air defence** | Settlements of industrial factions and later have abstract air defence on the world map; a base the player attacks may have a battery on its map; raiders may bring shoulder-launched missiles | **Lets** a strike on a defended base be a real risk. **Stops** flying over enemies without a thought. **Changes** routes, heights, escorts and jammers. **Noticed by** the player's aircraft (lost or damaged), other factions | C#. On the world map, one check per flight leg, not per tick | **High**: an aircraft and its crew can be lost at once. **Its own setting, off** by the shared rule. **Take** |
| RD15 | **Working with Fortified's network** | Our radars as sensors, our launchers as effectors and our aircraft as tracks in Fortified Features Framework's air-defence network, where it is installed → one sky, not two | **Lets** DMS Expedition's defences and ours cover each other. **Stops** two systems shooting at the same thing twice. **Changes** the tie-in of [air-defence tie-ins](air-defence-tie-ins.md) (AD8, AD12) and its [watch](air-defence-tie-ins.md#watch-when-the-tie-in-should-wait-for-fortified-features-framework-instead-28-nov-2026). **Noticed by** DMS Expedition's air defence | Hook, in the tie-in assembly loaded only with Fortified. How far its interface lets another mod add a sensor or an effector is read in [What Fortified's network allows](#what-fortifieds-network-allows) | None of its own. **Chosen by the owner (card 4)**: join Fortified's network where it is installed, run alone where not |

### What Fortified's network allows

Read in Fortified Features Framework's build of 28 Nov 2026 [C]; the owner's log of that morning confirms its missile feature (which holds
all of this) is on, switched on by DMS Expedition's own Defs.

**Another mod can add its own radar and its own interceptors, in C#, without FFF's comps.** A comp that implements `IAirSensor` (a
radar), `IAirEffector` (an interceptor on the world map) or `IMapAirEffector` (an interceptor on a colony map) registers itself with
`MapComponent_AirEffectors.RegisterAll` when it spawns and `DeregisterAll` when it goes; nothing in FFF or DMS Expedition uses this
registry itself, so it exists for mods like ours. Three limits:

- **A locking, channelled fire-control radar on the world map can only be FFF's own** (`CompProperties_FireControlRadar` in XML). A
  plug-in interceptor that needs no fire control fires on its own, with no lock and no channel. On a colony map, a plug-in interceptor
  needs no fire control at all.
- **Registrations are not saved**: the comp registers again after every load.
- **The registry exists only while FFF's missile feature is on.** Using FFF's own comp types in our XML would switch that feature on by
  itself, even without DMS Expedition, so any such XML of ours sits in a load folder that waits for DMS Expedition (or for FFF, if [the
  watch](air-defence-tie-ins.md#watch-when-the-tie-in-should-wait-for-fortified-features-framework-instead-28-nov-2026) moves).

**How FFF decides a track is seen, on the world map:** a node sees a track when the distance in tiles is within its range, where range =
the radar's range × the track's size level × a stealth factor × an altitude factor (the square root of height over 1,000 m, held between
0.6 and 1.3) × a resolution factor; then × a jamming factor and the defending faction's alert stage. **Terrain, weather and line of sight
do not enter at all**, and speed changes only the lock time and the hit chance. Lock time and hit chance then follow the fire-control
radar's figures, the target's speed and stealth, and jamming. Our own sum (RD1 to RD5) is the more physical of the two; RD15 is how the
two agree.

**FFF's jamming is not burn-through.** A hostile jammer weakens a radar node by the distance from the jammer to the node, whatever the
target's position: detection range falls to as little as 15 %, lock time grows by up to 80 %. It does not shorten the drop-pod warning.
**Any running FFF jammer on a map, the player's own included, switches off that map's comms consoles.**

**FFF holds drop pods for a warning.** When a sensor of a faction hostile to a falling pod's crew runs on that map, the pod is taken out
of the sky and held for a window summed over that faction's radars (DMS Expedition's search radar about 2,400 ticks, its long-range
warning radar about 2,700, its phased array about 6,400 [inferred from their figures]; they add together), then dropped where it was
bound. The player sees an alert with the time left, and no letter. So with DMS Expedition, a radar of the player's already gives some
warning of a drop raid today; RD7 must not hold the same raid a second time.

**What FFF asks of a track provider like ours.** It calls our provider at least every 2,000 ticks, every 15 ticks while a scan runs, and
**every frame while the world map is open**. Ours keeps one list a tick (`AircraftTrack.cs`), so a paused world map costs one walk of the
world objects per game tick, not per frame [C].

**A gotcha for RD8:** the first time a player's FFF radar sees any track, FFF sends a "Incoming missile detected" letter; a hostile
aircraft of ours handed in as a track gets that letter too, and its wording would be wrong for an aircraft.

**Its figures for reference** (DMS Expedition's Defs, 28 Nov 2026 [D]): search radar 12 tiles, 2,500 W; fire-control radar 4 targets,
50 m to 40 km, best hit 0.85, 1,500 W; phased array 12 tiles, 24 targets, 9,000 W; long-range warning radar 40 tiles, 12,000 W; jammer
station 8 tiles, 6,000 W; a man-portable SAM, 2 charges, 40 cells.

## Part 4: listening and being found

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| RD16 | **The warning receiver by the sum** | Any radar in reach, ours or another's, by the one-way sum → a warning with a bearing and the radar's kind, heard before that radar sees you | **Lets** an aircraft turn away or drop low before it is seen. **Stops** nothing. **Changes** today's warning receiver from DMS's events alone to every radar. **Noticed by** the crew, the radar (it never knows it was heard) | C# over RD1's one-way half. Only for aircraft in flight, once a leg | None. **Take**. **Built** for the player's aircraft (slice 23 of the 6 Dec 2026 round, Framework 0.485.0): [FDP3 as built](../archive/vehicle-fittings-depth.md#fdp3-as-built-slice-23-6-dec-2026) |
| RD17 | **Being found, and switching off** | Every radar, jammer and station of ours is an emitter (row EW15 of electronic warfare); a radar gains on, off and short-burst modes → a radar that transmits can be located; one that is off sees nothing | **Lets** silence and short bursts be tactics. **Stops** a radar running forever for free. **Changes** a radar into a choice. **Noticed by** enemy direction finding, anti-radiation missiles (RD18), raids that seek it out | C# beside EW12's direction finding. Real doctrine: weapon-locating radars should not radiate for more than two minutes where the enemy can listen (ATP 3-09.12 [S]) | **High** where it leads to losing the radar building to a strike. **Its own setting, off**. **Take** |
| RD18 | **Anti-radiation missiles** | A missile that homes on a running emitter → ours seek enemy radars and jammers; enemy ones seek ours | **Lets** a strike kill a radar first. **Stops** a radar staying on while one is in the air. **Changes** the Prowler's missile into what its name says (row EW13). **Ours at theirs is built** (28 Dec 2026). **Noticed by** every emitter's owner | C#. Real answers: switch off (Falklands, 1982; Kosovo, 1999), short bursts of about 20 seconds (Air & Space Forces Magazine [S]) | **High** for enemy missiles at our radars: shares RD17's setting. **Take** |
| RD19 | **Passive radar** | A receiver that listens for echoes of other people's transmitters (our own stations, allies', broadcast) → contacts with no emission of its own | **Lets** a colony watch without being found. **Stops** nothing. **Changes** the worth of having transmitters nearby. **Noticed by** nobody: that is the point | C#: RD1 with the transmitter and receiver at different places (bistatic). Coarser than an active radar **[authored]**. Real systems: FM-based up to about 150 km (Wikipedia [S]); Hensoldt TwInvis [S] | None. **Take** |

## Part 5: countermeasures beyond missiles

**RD20 to RD23 wait on NPC radios** (the owner, 8 Dec 2026: "I only want you to document #4 in the sense that we are going to be giving NPCs/Raiders
radios themselves (handhelds, manpacks, etc.), perhaps in relation to our living towns system [...] before we do anything about #4, it's only
prudent [...] that we flesh this out more before thinking about jamming more in this sense"). Jamming a raid's drop, a siege's spotting, its calls
for help or its beacons and drones all depend on how raiders talk, which [NPC radios](npc-radios.md) designs (NR rows, from the raiders' own
hand-helds, manpacks and vehicle sets drawn from their home town's kit). **Build none of RD20 to RD23 until that record has settled how raiders'
radios work**, then read each row again against it.

**The owner's question, and the answer this record takes.** The owner asked whether jamming should also disable turrets and mechanoids.
The adopted design is **degrade and cut off, not switch off**, because jamming hides and confuses but does not break machines (NAWCWD
TP 8347, sections 4-2 and 4-8 [S]); because EMP already owns "switch off" in the game, with its own counters; and because an
autonomous machine has no link to cut. The test for each row is "what does this thing need to hear?". The owner may revise it.

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| RD20 | **Navigation jamming scatters drop pods** | A jammer of ours running when a drop raid arrives → the drop spot moves away from the base and the pods spread wider | **Lets** the colony break up a centre drop. **Stops** a drop raid landing as one block in the base. **Changes** the defence against drops. **Noticed by** the raid (scattered), the storyteller (the same points) | Hook on the drop spot (the game's arrival modes resolve a spawn centre [C]), and the scatter radius of `DropPodUtility.DropThingsNear` [C]. Real effect: jamming takes guided weapons from about 5 m to about 30 m (RUSI [S]) | None for the player. **Take** |
| RD21 | **Jamming a siege's spotting** | A jammer of ours running while a siege fires mortars → each shell's miss radius grows | **Lets** jamming blunt a siege. **Stops** nothing. **Changes** a siege into something a jammer answers. **Noticed by** the siege (more shells wasted) | Hook: the game's `VerbProperties.GetForceMissFactorFor` and Combat Extended's `Verb_ShootMortarCE.ShiftVecReportFor`, both unpatched [C]. Combat Extended's own artillery marker already needs a worn radio pack [C], so jamming can drown the spotter's radio too | None for the player. **Take** |
| RD22 | **Jamming coordination** | A jammer of ours over a raid → its calls for a second wave or fire support do not go out (as EW18 already does for DMS's uplinks) | **Lets** a jammer cut a raid off from help. **Stops** reinforcements arriving while it runs. **Changes** an assault on a defended base. **Noticed by** the raiding faction | Hook on each calling mechanism; EW18's join is the pattern. Real basis: wide-area jamming means "the enemy is not postured to conduct accurate fire missions" (RUSI, 2022 [S]); a direct source for jammed reinforcement calls was not found | None for the player. **Take** |
| RD23 | **Beacons and drones** | A mech drop beacon or an ammunition beacon inside our jamming → its countdown pauses; a remotely flown drone loses its link → idles or falls (rows EW19, EW22) | **Lets** a jammer buy time against a cluster or a swarm. **Stops** our own drones under enemy jamming, the same way. **Changes** how a cluster is assaulted. **Noticed by** the cluster, drone owners | Hook: the wake path is two public methods and a public countdown [C] | **Moderate** for our own drones under enemy jamming. A setting, **on**. **Take** |
| RD24 | **Decoys** | A decoy emitter that looks like a radar or a station → enemy anti-radiation missiles and raids seeking emitters go to it | **Lets** a cheap decoy save a real radar. **Stops** nothing. **Changes** a base's layout. **Noticed by** raids and missiles | C#, XML. Real decoys of this kind were **not found** in an opened source; towed and expendable radar decoys were (AN/ALE-50 [S]). Labelled as a gameplay choice | None. **Take** |
| RD25 | **Radar-aimed turrets degrade under jamming** | A turret that aims by radar (ours from RD13, Fortified's close-in weapons, CE's) inside hostile jamming → reaches less far and takes longer to lock, by the jamming margin; a gun with its own sights barely notices | **Lets** a jammer open a gap in an air defence. **Stops** a jammed radar gun aiming as if nothing were wrong. **Changes** escorts on a strike. **Noticed by** the player's own turrets when an enemy jams | Hook on both turret classes' warm-up and target check (the Prowler author does the same, on `IsValidTarget` [C]). Which turrets aim by radar is a mark of ours on Defs | **Moderate** for the player's turrets under enemy jamming: they still fire. A setting, **on**. **Take** |
| RD26 | **The player's mechanoids lose command at distance** | Hostile jamming over the mechanitor or the order's target → command range falls from 24.9 cells (row EW20) | **Lets** an enemy jammer make a mechanitor stay close. **Stops** orders across a jammed field. **Changes** where a mechanitor stands. **Noticed by** the mechanitor | Hook on the command-range check, which eight other mods already patch [C]: a postfix that only lowers the figure | **Moderate**: mechs keep working, only new orders are refused. A setting, **on**. **Take** |
| RD27 | **Hostile mechanoids lose coordination** | Our jamming over hostile mechanoids → slower to pick a target, and they lose the bonus for staying on their last target | **Lets** a jammer make a mechanoid assault ragged. **Stops** nothing of the player's. **Changes** a fight with a cluster. **Noticed by** the mechanoids | A condition on them that raises the game's aiming-delay stat (no patch), and a postfix on the target score, which has no focus-fire term of its own; "no focused fire" means weakening the +40 kept for the last target [C] | None for the player. **Take** |

## Part 6: radar in peacetime

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| RD28 | **Weather radar** (one of the instruments of the [weather station](../world/weather-station.md), 3 Dec 2026) | A weather radar station → the next weather, flashstorms and fallout fronts announced some hours ahead | **Lets** the player bring in the harvest, park aircraft, ground flights. **Stops** nothing. **Changes** farming and flying. **Noticed by** the weather, farms, flights | Hook: the game chooses the next weather only at the moment of change [C], so a forecast means choosing early and holding it, as raids are held. With Atmosphere Overhaul on, read its own future weather instead [C]. Real basis: nowcasting covers minutes to a couple of hours (Met Office [S]); a weather radar "shows you where the rain has been" (Bureau of Meteorology [S]) | None. **Take** |
| RD29 | **Bad-weather landings** | A ground radar at a landing site, manned → an aircraft landing there in poor visibility counts as having instruments | **Lets** aircraft come home in fog and at night. **Stops** nothing. **Changes** where aircraft are based. **Noticed by** rough landings, the crew | C#: the landing rule already takes "instruments" as a yes or no (`RoughLandings.cs:59-63` [C]). Real basis: precision approach radar talks a pilot down to 100 to 400 ft (Wikipedia [S]) | None. **Take** |
| RD30 | **Marine radar** | A boat's radar → it navigates in fog and at night without slowing, and finds other vessels and wrecks within its horizon | **Lets** boats work in all weather and search for wrecks. **Stops** nothing. **Changes** a boat's worth. **Noticed by** other vessels. Surface boats only; submarines stay out of view | XML fitting and C#. Real basis: marine radars are X band (sharper) or S band (better in rain and sea clutter) (Wikipedia, citing Bole [S]) | None. **Take** |
| RD31 | **Counter-battery radar** | A weapon-locating radar running → each enemy shell's flight is traced back to where it was fired, and the fog lifts there | **Lets** the player find and strike a siege's mortars. **Stops** a hidden mortar staying hidden. **Changes** how a siege is fought. **Noticed by** the siege, the fog | C#: a shell's launcher and origin are readable fields in the game and in Combat Extended [C]; no patch, a scan of the map's shells while the radar runs. Real basis: AN/TPQ-36 locates mortars to about 18 km, AN/TPQ-37 to about 30 km (ATP 3-09.12 [S]). Unfogging is permanent and can wake sleeping things [C], so it lifts only a small circle **[authored]** | None. **Take** |

## Part 7: over the horizon

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| RD32 | **Over-the-horizon radar** ([its own record](../archive/radio-over-the-horizon.md), 4 Dec 2026: two sites away from home; slices 1 and 2 built in Radio 0.200.0, its noise in 0.202.0, the HF bands in 0.205.0) | A large HF array → contacts across a great part of the world map, poorly placed, by the HF tables (time of day, season, sunspots); and its signal as HF noise for every radio in reach, ours included | **Lets** a colony see far beyond its horizon. **Stops** quiet HF while it runs. **Changes** HF for everyone, as JORN and the Soviet Duga did for radio amateurs. **Noticed by** every HF radio, the colony's own included | C#: the radio's HF tables already exist (`HfService`, `HfTable` [C]); one look per hour of game time. Real basis: 1,000 to 3,000 km, placed to about 20 to 40 km; fails at sunrise, sunset and in solar storms (Wikipedia, on OTH radar and JORN [S]). The Duga's "10 Hz tapping" crossed the amateur bands for 13 years (Wikipedia; IARU [S]) | **Low**: its noise is a nuisance, not a loss. A setting for the noise, **on** (the owner's own choice in conversation, 28 Nov 2026). **Take** |

**What one sounds like.** The owner has a recording of an over-the-horizon radar on the 20 m amateur band: a continuous buzz at 12.0 sweeps
a second, wider than the receiver's whole passband. Its sweep rate matches no catalogued radar exactly (IARU Region 1 Monitoring System
[S]); it is a fair model for what RD32's noise should sound like, and the owner chose a made sound modelled on it ([answered](../archive/radio-over-the-horizon.md#still-open), 4 Dec 2026; in since Radio 0.202.0).

## Other factions

| Row | In a raid on us | At a base we attack | Captured |
| --- | --- | --- | --- |
| RD3, RD4 | Raiders' aircraft use terrain and weather too | Their radars are sited and weathered by the same rules | Works as ours |
| RD5, RD25 | An enemy jammer degrades our radars and radar guns by the same sums | Our jammer degrades theirs | Works as ours |
| RD9 | Their transponders answer only their side | The same | Ours once captured, answering for us |
| RD10 to RD14 | Raiders may carry shoulder-launched missiles; they bring no battery | A battery may stand on the map, behind RD14's setting | A captured launcher works; its missiles are scarce |
| RD16 | Their aircraft hear our radars and react (turn, go low) | The same | Works as ours |
| RD17, RD18 | Their anti-radiation missiles seek our running radars, behind RD17's setting | Ours seek theirs | Works as ours |
| RD20 to RD23, RD27 | Our jamming acts on them | The same | Not applicable |
| RD26 | Not applicable (only the player has a mechanitor in this sense) | Not applicable | Not applicable |

## The four questions, for the rows that add a behaviour

| Row | Lets | Stops | Changes | Who else notices |
| --- | --- | --- | --- | --- |
| RD6 | See the sky | Nothing | Power and staff for a radar | The colony, every later row |
| RD7 | Prepare for a drop raid | Surprise centre drops | Defence by time | The raid, other mods' holds |
| RD10 | Shoot down aircraft | Unanswered air raids | Base layout and research | Raiders' aircraft and their receivers |
| RD14 | Real risk over enemies | Careless flying | Routes, heights, escorts | The player's aircraft, other factions |
| RD17 | Silence as a tactic | Free, endless radar | Radar as a choice | Enemy listening, anti-radiation missiles |
| RD20 | Break up a centre drop | Drops landing in one block | Drop defence | The raid |
| RD21 | Blunt a siege | Nothing | Sieges answered by a jammer | The siege |
| RD25 | Open a gap in air defence | Jammed guns aiming as if clear | Strike escorts | The player's turrets under enemy jamming |
| RD26 | Make a mechanitor stay close | Orders across a field | Where a mechanitor stands | The mechanitor |
| RD27 | Make an assault ragged | Nothing | Cluster fights | The mechanoids |
| RD28 | Plan around the weather | Nothing | Farming and flying | Farms, flights |
| RD31 | Find a siege's mortars | Hidden mortars | Siege fighting | The siege, the fog |
| RD32 | See far off | Quiet HF | HF for everyone | Every HF radio |

The other rows are foundations (RD1 to RD5), pictures (RD8), fittings for existing behaviour (RD9, RD11 to RD13, RD15, RD16, RD18,
RD19, RD22 to RD24, RD29, RD30), each stated in its own row.

## Risks, and their settings

All grades are the agent's, for the owner to confirm.

| Behaviour | What the player can lose | Grade | Its setting |
| --- | --- | --- | --- |
| RD9: our air defence fires at unknown contacts | An ally's or a trader's shuttle, at once | Moderate | "Air defence fires at unidentified contacts", **off** |
| RD14: enemy batteries and raiders' air defence | An aircraft and its crew, at once | **High** | "Enemy air defence", **off** |
| RD17, RD18: our emitters can be found and struck | A radar or jammer building, at once | **High** | "Enemies hunt running radars", **off** |
| RD23: our own drones under enemy jamming | A drone idles or falls | Moderate | "Jamming cuts drone links", on |
| RD25: our radar guns under enemy jamming | Worse aim; nothing lost at once | Moderate | "Jamming degrades radar-aimed turrets", on |
| RD26: our mechanitor's range under enemy jamming | New orders refused at range | Moderate | "Jamming shortens mechanitor command", on |
| RD32: over-the-horizon radar noise on HF | Worse HF links while it runs | Low | "Over-the-horizon radar fills HF with noise", on |
| The rest | Nothing | None | None needed |

Each setting, when built, is reported to the owner in the reply that delivers it, as the repository's rule asks.

## Its cost (the radio's performance rule)

Estimates, not measurements: nothing is built.

- **The sum is arithmetic.** RD1 is a dozen additions in decibels. Its cost is how often it is asked.
- **On a map: per radar, per contact, every 30 ticks while the radar runs** **[authored]**. Contacts are few: aircraft over the map,
  falling things, shells. A map with no radar running costs nothing.
- **Counter-battery (RD31)** scans the map's shells only while its radar runs, on the same interval; no patch on `Projectile.Launch`, which
  a dozen mods already patch [C].
- **On the world map: per radar, per contact, when the contact enters a new tile**, not per tick. Terrain between tiles reuses the radio's
  walk; nothing is cached across tiles, as the radio's own coverage does not.
- **Pictures (RD6's scope, RD8's world contacts)** draw only while open or selected, within a frame budget like the radio's coverage
  picture (1.5 ms a frame [C]).
- **Holds (RD7, RD28)** cost nothing until a raid or a weather change: one check at that moment.
- **Over the horizon (RD32)**: one look in the HF tables per radar per game hour; its noise joins the radio's noise snapshot, which already
  refreshes about once a second.
- **Jamming by the sum (RD5, RD25)** follows the noise snapshot's signature: recomputed when a jammer starts, stops or moves, not per tick.
- **Measured, never assumed:** each built slice is recorded with `python scripts/perf.py` on the owner's colony, asking first, before and
  after, and its figures are kept here.

## Where the code would go (agent's default)

| What | Where |
| --- | --- |
| The two-way sum, radar size terms, rain attenuation, burn-through (RD1, RD4, RD5) | The radio's physics library, `src/PhobosRadio/Physics`, game-free, with rule tests. **The sum is plain arithmetic, so a next game could take it as it stands**: it would need only its own targets' sizes and its own scale |
| Radar stations, the scope, contacts, holds, weather radar, OTH radar (RD6 to RD9, RD19, RD28, RD32) | The radio, `src/PhobosRadio`, as a radar part with its own settings section, beside the stations it shares power and masts with |
| Aircraft, boats, fittings, receivers, landings (RD2, RD16, RD29, RD30) | D'thorga Framework's vehicles, `src/PhobosFramework.Vehicles` |
| Batteries, guns, missiles (RD10 to RD14) | D'thorga Framework's vehicles part for what vehicles carry; buildings in the radio's radar part |
| Fortified's network (RD15) | The existing tie-in, `src/PhobosFramework.Vehicles.Dmse`, or a new one loaded with Fortified alone if [the watch](air-defence-tie-ins.md#watch-when-the-tie-in-should-wait-for-fortified-features-framework-instead-28-nov-2026) says so |
| Jamming effects on raids, turrets, mechanoids (RD20 to RD27) | The radio's jamming join (`RadioJamming`), with tie-in folders for Combat Extended, Royalty and each mod touched, each with its row in [the tie-in register](../tie-in-register.md) |

## An order of slices (agent's default)

**The owner chose slices 1 and 2 first, together** (card 6), when building opens. **Every row has a slice.** Each stands on the one before; each opens only on the owner's word, and its cost is stated before it is built.

| Slice | Rows | Why here |
| --- | --- | --- |
| 1 | RD1, RD2, RD3, RD6 | The sum and a radar the player can see working: nothing else means anything without them |
| 2 | RD7, RD8, RD9 | What the radar tells the colony: warnings, contacts, friend or foe |
| 3 | RD4, RD5 | Weather and jamming by the sum, replacing today's flat rule |
| 4 | RD10, RD11, RD13, RD15 | Our own battery and radar guns, and one sky with Fortified's network |
| 5 | RD12, RD14 | Shoulder-launched missiles, and enemy air defence behind its setting |
| 6 | RD16, RD17, RD18 | Listening and being found |
| 7 | RD19, RD24 | Passive radar and decoys: the answers to being found |
| 8 | RD20, RD21, RD22, RD23 | Jamming against raids, sieges, calls, beacons and drones |
| 9 | RD25, RD26, RD27 | Turrets and mechanoids, degraded and cut off |
| 10 | RD28, RD29, RD30, RD31 | Radar in peacetime: weather, landings, boats, counter-battery |
| 11 | RD32 | Over the horizon, on the HF tables: slices of its own in [its record](../archive/radio-over-the-horizon.md#an-order-of-slices), the first two built in 0.200.0, its noise in 0.202.0, the HF bands in 0.205.0 |

The electronic-warfare record's own slices (4 to 7) stay in its order; rows that appear in both (EW12, EW13, EW15, EW19, EW20, EW22) are
built once, in whichever slice the owner opens first.

## Slices 1 and 2 as built (28 Nov 2026)

Built the same day the owner opened them ("Let's do Radar Slices #1 and #2"), while the owner slept ("save any questions for when I wake
up"). **Not yet tested in game, and not yet playable: the buildings wait for their pictures.**

**The owner's cards of this round** (put while planning, all answered; recorded as put):

| # | Question | Options, as put | Answer |
| --- | --- | --- | --- |
| 7 | How long a radar holds a drop or air raid | By the sum, at play speed (recommended) · Fixed, like the ally's call (3 h) · By the sum, real speeds (minutes) | **By the sum, at play speed** |
| 8 | Does the station need a colonist at its scope? | Power alone; crew helps (recommended) · Needs an operator · Never needs crew | **Power alone; crew helps**, "perhaps introduce upgrades to automate things, involving the rest of the colony's radio network (plus relays/repeaters too?)" |
| 9 | Friend or foe for an incoming raid | Unknown, then identified (recommended) · Hostile from the start · Unknown until it lands | **Unknown, then identified** |
| 10 | How the station looks | Turning antenna on a mast (recommended) · Radome, nothing turns · Big dish on a plinth | **Turning antenna on a mast**, "and involve a few designs at that, from 3x3 to much larger" |
| 11 | Which third-party tie-ins in slices 1 and 2 | IRBM missiles (recommended) · CE shells in flight (recommended) · Fortified/DMS tracks now · Rimatomics dish on console | **All four** |

And by word on the plan: "involve a console for the scope itself that operators will work from, custom paid art and all".

**What it is, in play:**

- **Three stations and a console** (`mods/PhobosRadioFramework/Radar/Defs/Radar.xml`; the comp `CompRadar`). Each works on power under
  open sky, its antenna drawn turning:

  | Station | Size | Figures [authored] | Sees a ten-pod drop | Power |
  | --- | --- | --- | --- | --- |
  | Gap-filler radar | 3 x 3 | X band 9.4 GHz, 25 kW, 28 dBi, 8 m | about 14 km (about 20 game minutes) | 600 W |
  | Air-search radar | 5 x 5 | S band 3 GHz, 100 kW, 33 dBi, 15 m | about 71 km (about 1.5 game hours) | 2,000 W |
  | Long-range warning radar | 9 x 9 | L band 1.3 GHz, 1 MW, 38 dBi, 30 m | the horizon, about 314 km (held at most 4 h) | 6,000 W |

  The power figures are gameplay figures, far below a real radar's. The radar console (3 x 2, turned as placed) is where the scope opens
  and where colonists keep watch.
- **The sum** (`RadarRule`, RD1): the handbook's form, `Pr = Pt + 2G − 2α + Gσ`, with the radio's own free-space loss; a fluctuating
  target needs 21.1 dB; the range is cut at the radio horizon. Its tests reproduce the handbook's example (−77.52 dBm) and the worked
  example above (within 1 km: the worked example used exact constants).
- **Radar sizes** (RD2): an aircraft's is its loadout's `airTrack.radarSquareMetres`, or, by default, **worked out from The Dead Man's
  Switch's `size`**: that figure multiplies the range a radar sees it at, and range goes as the fourth root of size, so `5 m² × (size /
  1.5)⁴` (a C-17 about 250 m², a Hind about 16, a Harrier about 4) [inferred from authored figures]. A drop raid is a pod a raider at
  2 m² [authored], a raider for every 90 raid points [authored].
- **Terrain shadow** (RD3): the radar's height is its mast (a tower if fitted) plus its tile's hills (`RelayNode.SiteOf`); along a
  raid's bearing the colony's own radar sees out as far as its sum allows, short of the first tile whose high ground stands over the line
  (`WorldTerrain.Between`). A radar under any roof sees nothing, and an alert names it.
- **The scope** (RD6, `Dialog_RadarScope`): north up, a sweep every four real seconds, range rings that fit what is seen, a diamond per
  contact in its identity's colour (unknown yellow, friend blue, neutral white, hostile red), brightest as the sweep passes; a second
  scale shows aircraft and falling things over the colony itself; a list of contacts with bearing, range and height; other mods' radars
  listed. The symbols are drawn in code (`RadarSymbols`): a radar contact is a symbol, so these are not stand-ins.
- **Early warning** (RD7, `RadarWarning`): for a fresh storyteller raid on a home map with a radar watching, the raid's faction, strategy
  and arrival mode are chosen now by the game's own methods (the game keeps them; `TryGenerateRaidInfo` read the same day). A drop or air
  raid (not a walk-in, not from water) is held for the warning the sum gives, ÷ 45 km a game hour [authored], at least a quarter of an
  hour, at most four. It comes from the bearing of its faction's nearest settlement [A]. One hold per raid: the radar's reason is asked
  first, then the ally's, and `RaidHolds.MarkHeld` marks it. Setting: **"Radar warns of drop and air raids", on**.
- **The world map** (RD8): a held raid is a moving diamond (`WorldObject_PhobosRadarContact`) closing on the colony; an "Inbound" alert
  counts down; with a radar colony selected, a ring for how far its best radar sees a fighter and a line to each contact.
- **Friend or foe** (RD9): an aircraft of ours or an ally's answers by transponder at once (the factory radios the vehicle standard gave
  aircraft [agent default]); anything else is unknown until identified, at 60 % of the warning with nobody on watch, 4 % sooner a level
  of Intellectual skill on watch, 15 % at the soonest [authored]; then a letter names the faction.
- **Crew and automation** (the owner's card 8): the "Radar watch" work type sits a colonist at a console only while something is unknown;
  the **automatic plot extractor** upgrade identifies as a skill-8 watch would; the **lattice tower** (30 m) and **tall tower** (60 m)
  raise the antenna; the **radar data link** shares a radar's picture with another colony whose base stations its own stations reach by
  radio, relays and repeaters included (`RelayNodes.BestChain`, holding a place at each relay as any call does): that colony's scope shows
  what it sees, and its raids are held by it ([relays](../radio/radio-advice-and-relays.md#relays)).

**Tie-ins** (the owner's card 11; each only while its mod is active; [tie-in register](../tie-in-register.md)):

| Mod | As built |
| --- | --- |
| InterRim Ballistic Missile | Its missiles in flight are targets (0.1 m², 50 km up [authored]); one inbound warns by letter; IRBM counts a missile our radars see as detected (level 1 while unknown, 2 once identified), a postfix that only adds. `src/PhobosRadio.Irbm` |
| Combat Extended | Its long-range shells in flight (`TravelingShell`) are targets (0.05 m², 10 km up [authored]); one aimed at a player's map warns by letter. `src/PhobosRadio.CombatExtended` |
| Fortified Features Framework / DMS Expedition | Its world tracks (missiles, drop-pod tracks, interceptors) are targets, sized from its signature as our aircraft are; its radars are listed on our console. Reading only: joining its network stays slice 4. `src/PhobosRadio.Fortified`, loaded with `AOBA.Framework` alone, as [the watch](air-defence-tie-ins.md#watch-when-the-tie-in-should-wait-for-fortified-features-framework-instead-28-nov-2026) advised |
| Dubs Rimatomics | Its radar dish is listed on our console, working or not, with whether its threat detection is fitted. By name in the radio core |

**What differs from the design above:**

- **Contacts are worked out only while someone looks** (the scope, the world map with a radar colony selected), at most every 30 ticks,
  not every 30 ticks while a radar runs; and once every 250 ticks while a missile or shell is in flight towards the player, so its letter
  is never missed. Cheaper than the design's cost line, with the same behaviour.
- **The bearing comes from the faction's nearest settlement**, not from the raid's spawn spot: the spot is left to the game, so nothing of
  the raid's own placement is chosen early (safer than resolving it, as the plan first proposed). **Since Radio Framework 0.232.0 it comes
  from the raid's home town** ([Location Matters: what we learn](../archive/location-matters-lessons.md), LM2), the town the raid letter names; the
  nearest settlement stays for a raid with none.
- **A radar of another colony** sees the part of a raid's way in that passes within its reach over flat ground [A]: the high ground is
  walked only from the colony's own radars.
- **Our raiders' air assault** counts as an air raid (`PhobosAirAssault`), flying in at 300 m [authored], low under the horizon.

**Cost, as built** (estimates; the `perf.py` recordings wait for the owner's game and the owner's word): nothing while no radar exists or
nobody looks; one look when a raid fires on a colony with a radar; the held raids, a few, every 250 ticks; while a scope is open, one
pass over the world's objects at most once a tick for all colonies together, and a radar sum and a terrain walk a contact a radar every
30 ticks; the antenna one mesh a frame on screen; the scope a few hundred line segments a frame while open.

**Waiting for the owner:**

- **The pictures** (done 29 Nov 2026: shipped in Radio 0.84.0; the console is one plan view the game turns, as the base station's is,
  so its two further views were not needed): the paid pilot (the gap-filler station and the console's south view, two tries each, at most US$0.40 by the dry
  run of 28 Nov 2026; `assets/phobos-radio/requests/radar-pilot-paid.json`), then the family (the other two stations, three antennas,
  two console views), each picked on the Picks page. Then `LoadFolders.xml` lists `Radar`, and the buildings appear.
- **The `perf.py` recordings**, before and after, on the owner's colony (asking first).

## Slice 3 as built (29 Nov 2026)

The owner opened it on 29 Nov 2026 beside the art pilot, and answered two cards:

| # | Question | Options, as put | Answer |
| --- | --- | --- | --- |
| 12 | How each jammer's power is set for the sum | Worked out from its radius (recommended) · Real power figures per jammer | **Worked out from its radius** |
| 13 | How hard rain hits radar | Realistic, by band (recommended) · Realistic, plus a gentler setting | **Realistic, by band**, "and maybe we can learn a few things from the Atmosphere Overhaul for this?" |

- **Rain (RD4, `RadarRule.RainDbPerKm`, `RangeInRainMetres`)**: ITU-R P.838-3's Table 5 (horizontal polarisation), log-interpolated as
  the Recommendation does; the radar's map's rain, out and back over the first 20 km [authored]. **From Atmosphere Overhaul** (Acutus,
  read 29 Nov 2026, not active in the owner's game): its fallback of **6 mm/h for each unit of the game's rain rate**, and **no rain in
  snow or below freezing** (dry snow barely touches radar). So in the game's rain (6 mm/h) the gap-filler (X band) loses a good part of
  its short reach in a storm and the long-range radar (L band) almost nothing. Its tests reproduce the worked example's 0.3 dB and 28 dB.
- **Clutter (RD4)**: a target under 100 m needs 10 dB more echo [authored]: low flyers hide among the ground's echoes.
- **Jamming by the sum (RD5, `BurnThroughRule` in D'thorga Framework's core, shared by both)**: a radar still sees a target within
  `radius × factor × √(jammer distance / radius)`: the echo falls as the fourth power, jamming as the square (NAWCWD TP 8347, 4-8). Each
  jammer's radius is calibrated on a reference radar, an aircraft's fire-control set of 10 kW and 30 dBi [authored], so a reference radar
  at the field's edge sees as far as the field is wide (card 12: no jammer is retuned). The factor is the fourth root of a radar's power and
  gain over the reference's: the air-search radar resists about 2.1 times, the long-range radar about 5 times.
  - **Our radar stations**: the shortest burn-through range from hostile jammers within three of their radii [authored], looked at once a
    rare tick, caps how far they see, on the world map and over their own map.
  - **The vehicles' radar**: an aircraft's radar-aided aim (Framework's A10/A11) keeps the radar's help against a target within its
    burn-through range inside a hostile field, where before the field blinded it whatever the range (**a change to built behaviour**,
    card 5). Outside a field, and for the warning receiver, nothing changes.
- **Not done, said plainly**: jammers in flight over a tile (electronic warfare slice 4's world seam) do not yet jam our radars between
  tiles; a jammer outside a field's three radii is left out; rain is the radar's own map's only.
- **A follow-up for Atmosphere Overhaul** [A]: with it active, rain could be read tile by tile along a radar's whole path from its world
  precipitation field (`GlobalAtmosphereInterface`, a sample per tile), instead of the radar's own map's weather. A tie-in by name, offered
  for when the owner switches it on.

## Slice 4 as built (30 Nov 2026)

The owner opened slices 4 and 10 on 30 Nov 2026, "step-wise if necessary". Slice 4 is built in parts; slice 10 is planned after it.

### The owner's cards (30 Nov 2026)

| # | Question | Options, as put | Answer |
| --- | --- | --- | --- |
| 14 | What the battery engages | Raiders' aircraft over the map · Falling drop pods · Inbound held raids on the world map · Fortified's missiles and pods (any of them) | **The first three.** Fortified: "Document Fortified as a possible inclusion in the future" (RD15 stays a record) |
| 15 | How many systems | One system (recommended) · Two · Three systems with real envelopes | **Three, with real envelopes** |
| 16 | The missile | Decided at launch, a streak drawn (recommended) · A missile you can see fly | **A missile you can see fly** |
| 17 | Ammunition | Missiles as items (recommended) · A stock refilled with parts · None | **Missiles as items** |
| 18 | Fire control | One radar a system, one target (recommended) · Shared between systems | In the owner's words: "Can't Fire Control Systems/RADARs in the real world engage multiple threats at a time? We could have primitive versions handling a single threat but with upgrades, come more benefits". **Read as: each system its own fire-control radar, one target at first, upgrades add more** [agent's reading, for the owner to revise] |
| 19 | Radar-aimed guns | Aircraft and falling pods only (recommended) · Everything in the radar's reach | **Aircraft and falling pods only** |
| 20 | Enemy gravships (the owner's addition: "I would like the ability to attack enemy Gravships too, perhaps after some upgrades/research") | Warn of one inbound · A ground-to-orbit strike behind research · Shoot down salvager dropships | **All three** (row RD34) |
| 21 | Orbital surveillance (the owner's addition: "you can only DISCOVER orbital objects with the help of RADAR! Maybe even SEE them too! Both of these will be gated behind a setting") | Settings start off · Settings start on | **Off**: "because of how much of the game it changes for players" (row RD33) |
| 22 | Quest and scanner sites under "radar only" | Quests and scanners reveal theirs (recommended) · Everything waits for a radar | **Quests and scanners reveal theirs** |
| 23 | Flying to an undiscovered place | Allowed, and landing discovers it · Refused | **Allowed**: "if you fly somewhere random and discover something, congrats XD The first astronauts would probably applaud you!" |
| 24 | Which radar reaches orbit | A "space surveillance" upgrade on the long-range radar (recommended) · A new building | **The upgrade** |

### Two rows added by the owner

| # | Row | What it is | Lets · Stops · Changes · Who else notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| RD33 | **Orbital surveillance** | Two settings, both off. "Orbital objects are found only by radar": an object in orbit is hidden until a long-range radar with the space-surveillance upgrade sees it, a quest or the player's own orbital scanner points to it, or the player lands there. "Orbital objects show only while a radar covers them": a known object is drawn only while covered | **Lets** the orbit be explored, not handed over. **Stops** knowing every asteroid and station from the start. **Changes** what the long-range radar is for, and where gravships go. **Noticed by** Odyssey's orbit, Vanilla Gravship Expanded's sites, quests | C#: a saved set of discovered objects, three small patches on how the world map shows and selects objects, one look a rare tick a surveillance radar. Off, nothing runs | Game-changing by the owner's word: both **off** |
| RD34 | **Enemy gravships** (with Vanilla Gravship Expanded chapter 2). **Planned anew in [Things in orbit](../archive/things-in-orbit.md)**, TO9 to TO16, **and built** (Signals and Society 0.605.0 and 0.606.0); its last part, the dropships, waits for test row 3525 | A surveillance radar warns of an enemy gravship or war platform while it is still a countdown; a ground-to-orbit missile, behind research, strikes one in orbit within reach; the short-range system fires at salvager dropships as at pods | **Lets** the colony answer a ship that bombards it from orbit. **Stops** nothing of VGE's own rules: defeat stays its rule. **Changes** how a siege from orbit is met. **Noticed by** VGE's gravship combat | C#, a tie-in assembly loaded only with VGE chapter 2. One look a rare tick while a threat is counting down | Missiles spent; none of the player's lost |

**RD15 (Fortified's network) is not built** (card 14). How it would join, for a later word: our radars as its `IAirSensor`, our launchers
as its `IMapAirEffector` for pods and missiles, registered through its `MapComponent_AirEffectors.RegisterAll` [read 30 Nov 2026].

### Part 1: the batteries (Radio Framework 0.85.0, D'thorga Framework 0.388.0)

| What | How it is built | Where |
| --- | --- | --- |
| The arithmetic | Game-free: inside an envelope (least and greatest range, lowest and highest height); how much of the way in lies inside it; shots in a window by channels, cycle and missiles; a hit chance clamped to 2 to 98 %; a raid's points after hits. 5 tests | `src/PhobosRadio/Physics/AirDefenceRule.cs` |
| A launcher | `CompSamLauncher`: its envelope, kill chance, raiders a hit, cycle and reload from its Def; its missiles are the game's own refuelling, one item a unit; rails that train, and one drawn missile a missile held | `src/PhobosRadio/Comps/CompAirDefence.cs` |
| A fire-control radar | `CompFireControlRadar`: serves launchers of its system within its link range; channels (1; the upgrades' figure `fireChannels` makes 2 or 4), each busy until its missile arrives; burn-through against jammers as a search radar's (the shared `RadarJamming`); a Hold fire switch | The same file |
| Over the map | `MapComponent_PhobosAirDefence`: every 15 ticks, and only while a launcher that may fire over the map is ready, it reads the radar picture over the map (aircraft and falling things, RD6) and sends one missile at each hostile, identified target a free channel can take | `src/PhobosRadio/Services/AirDefence.cs` |
| The missile | `PhobosSamMissile`, a thing that flies at 1.2 cells a tick [authored, for looks], steering at its target; the hit is rolled as it arrives. Saved | `src/PhobosRadio/Things/PhobosSamMissile.cs` |
| A hit | An aircraft takes the launcher's damage through its parts (D'thorga Framework's `AirTargets.Hit`; enough brings it down as before). A pod still lands, everyone inside downed [authored, the softer outcome our parachute interception has] | `AirDefence.WreckFalling` |
| On the world map | Each look of the held raids (250 ticks), a battery whose envelope the raid is inside sends a missile off the map along its bearing, a channel busy for the launcher's cycle. As it leaves the map the hit is rolled: a hit lowers the queued raid's points by the raiders it accounts for at the rules' 90 points a raider, with `RaidHolds.SetPoints` so the one-hold record still knows its raid | `AirDefence.EngageInbound`, `RadarWarning.ShotAtInbound` |
| Turned back | A raid left under the least its faction can send (or half a raider) is taken out of the game's queue, its record dropped, with a letter | The same |
| Friend or foe (RD9) | A battery fires only at a hostile faction's thing the radar has identified, or whose raid it identified on the way in; the setting fires at once. Never at anything not hostile | `AirDefence.MayFireAt` |
| Every aircraft | D'thorga Framework's `AirTargets.Over` now names hostile aircraft on any flight mod's flight, not only ours | `src/PhobosFramework.Vehicles/Airdrop/AirdropHooks.cs` |

**The figures, and where each is from** (Defs: `mods/PhobosRadioFramework/AirDefence/Defs/AirDefence.xml`):

| | Short-range (Rapier) | Medium-range (basic Hawk) | Long-range (S-75 Dvina) |
| --- | --- | --- | --- |
| Range | 400 m to 6.8 km [armyrecognition] | 1.5 km [the improved model's, designation-systems: approximate] to 25 km [designation-systems] | 7 to 35 km [FAS] |
| Height | 0 [authored; missilery.info gives 150 m] to 3,000 m [missilery.info, FAS] | 60 m [the improved model's: approximate] to 13,700 m [designation-systems] | 450 m [Vestnik PVO via Wikipedia] to 27 km [FAS] |
| Single-shot kill | 0.7 [missilery.info only: approximate; the Falklands record was far lower] | 0.56 [Jane's 1996-97 via Wikipedia] | 0.3 [authored: none published; the Soviet rule was 3 to 4 missiles a target, FAS; in Vietnam about 6.5 fired a claimed kill] |
| Missiles on a launcher | 4 [missilery.info] | 3 [designation-systems] | 1 [FAS] |
| Targets at once | 1 [inferred] | 1 [16va.be: "one lock, one kill"] | 1, tracking 6 [FAS] |
| Raiders a hit | 1 [authored: 1.4 kg warhead, contact fuze] | 2 [authored: 54 kg] | 3 [authored: 200 kg, 65 m lethal radius, FAS] |
| Fires at | Aircraft and pods over the map; air raids close in | Drop and air raids on their way in | A drop's carrier on its way in |

**The map-scale rule** [simplification, the agent's, for the owner to revise]. The radio's scale is 1 m a cell by default, so a
250-cell map is 250 m across: inside every one of these missiles' real minimum range. Applied as written, nothing could ever fire over
a map. The rules take the map to stand for the last half-kilometre of the way in (`samMapMinimumRangeMetres`, 500): a system that arms
within it fires over the map, with no minimum range there; the others never do. That gives the owner's card ("on a map only the short
one can fire") from the figures, not from a switch.

**What the envelopes do by themselves.** A drop's carrier comes in at 5,000 m and an air raid at 300 m (the rules, slices 1 and 2). So
the short-range system cannot reach a drop's carrier (above its 3 km), the long-range one cannot reach an air raid (below its 450 m),
and the medium one reaches both: the reason the three were built, and none of it is written as a special case.

**Cost.** With no battery: two list counts a tick a map. With one: a look every 15 ticks that first asks whether any launcher is ready
(a few), and only then reads the radar picture over the map (itself worked out at most every 30 ticks). A missile is one thing for a
few seconds. The world-map firing rides the held raids' own 250-tick look. **Not yet measured in play** (perf.py, asking first).

**Read before building RD34 or changing RD33 (added 29 Dec 2026).** The owner means to play with Hard Burn, which puts 23 kinds of place and ship on the
orbit layer and fights its battles beside a ship in space, never over a ground colony. RD33 is built and already watches whatever stands on the
orbit layer, whoever made it; RD34 was designed for Vanilla Gravship Expanded's threats alone. **The owner chose "Both, through one seam"** (card
`hb-orbit-targets`, 29 Dec 2026): both rows read "things in orbit" from whichever mod made them, and a friendly station is never struck without a
warning first. [The Hard Burn review](../archive/hard-burn-review-2026-12-29.md) (HB11) has the reading. **The plan for both rows is [Things in orbit](../archive/things-in-orbit.md)** (slice `hb-s5`, rows
TO1 to TO18; all four pieces are built, Signals and Society 0.603.0 to 0.606.0): the missile and launcher are the anti-satellite ones already built, chapter 2 gives its own warning by letter, and the
dropships may need no code.

**Not built in part 1, said plainly:** enemy gravships (RD34, built since in [Things in orbit](../archive/things-in-orbit.md)); other mods'
countermeasures lowering a missile's chance; jammers escorting a raid on the world map; nothing else: the batteries' pictures shipped on 30 Nov 2026 (a pilot of four, then eleven; the owner's picks; the
service refused the second try of each missile, so those three had one try each), and the folder loads from Radio 0.91.0.

### Parts 2 and 3: radar-aimed guns and orbital surveillance (Radio Framework 0.96.0)

| What | How it is built | Where |
| --- | --- | --- |
| Radar-aimed guns (RD13) | `RadarGuns.Laying(gun, target)`: a colony turret, a target that is an aircraft in the air (`AirTargets.IsHostileInAir`) or a falling thing, and a working fire-control radar within its link range whose burn-through reaches the target. A postfix on the game's `ShotReport.HitReportFor` multiplies the weapon's factor by 1.5 [authored] | `src/PhobosRadio/Services/RadarGuns.cs` |
| The same under Combat Extended | A postfix on `Verb_LaunchProjectileCE.ShiftVecReportFor`: aiming accuracy at least 0.9, no lighting or weather shift [authored] | `src/PhobosRadio.CombatExtended/RadarGunsCombatExtended.cs` |
| Seeing into orbit (RD33) | Game-free `SpaceSightRule` (the Radio's `OrbitRule` until Framework 0.593.0): the straight-line distance by the law of cosines on the planet's radius, the orbit's height and the angle between radar and object at the planet's centre; above the horizon while the angle is under acos(R / (R + h)); seen when within the radar sum's range for the object's size. 3 tests | `src/PhobosRadio/Physics/OrbitRule.cs` |
| Discovery | `GameComponent_PhobosOrbitWatch`: a saved set of discovered objects; a look every 250 ticks, only with a setting on, over the orbit's objects for each long-range radar with the upgrade (`spaceSurveillance`). Quest objects, places with a map of the player's and the player's own things are always known | `src/PhobosRadio/Space/OrbitWatch.cs` |
| Hiding | One postfix, on `WorldObjectSelectionUtility.HiddenBehindTerrainNow`: the game's icons, click and box selection all ask it, and the game draws nothing else for an object in space (`WorldObject.Draw`, read 30 Nov 2026). The plan named three patches; one is enough | The same |
| The upgrade | A research project and an upgrade for the long-range radar, loaded only with Odyssey | `mods/PhobosRadioFramework/Mods/Odyssey/Defs/SpaceSurveillance.xml` |

**Figures.** The planet's radius is Earth's, 6,371 km. The orbit's height, 400 km, and an orbital object's radar size, 1,000 m², are
authored. With them the long-range radar (1 MW, 38 dBi, L band) sees about 1,000 km, so about 8 degrees round straight overhead: some
30 world tiles each way. At 400 km the horizon itself is 19.8 degrees away; the radar sum, not the horizon, is the limit.

**Cost.** Guns: asked once a shot; with no fire-control radar on the map, one list count. Orbit: with both settings off, one flag read
wherever the game asks whether a world object is hidden; with one on, a look every 250 ticks and two set lookups an object a frame while
the world map is open. **Not yet measured in play.**

**Said plainly.** Turning the first setting on hides what an existing colony has not yet found. An object another mod draws by its own
means would still show. Each kind of object has its own radar size since Signals and Society 0.603.0
([things in orbit](../archive/things-in-orbit.md#piece-1-as-built)); the game's own keep the one above.

## RD17 as built (Radio 0.336, 8 Dec 2026)

On the owner's word of 8 Dec 2026 [O] ("let's get started on #1"). Every figure is authored [A], for the owner to revise.

- **One hunt for every emitter of ours**: slice 21's jammer hunt (`JammerHunters`, `JammerHuntRule`) now walks our radars
  (`MapComponent_PhobosRadar.Radars`) and our stations (`RadioNet.Stations`) on home maps as well. Each keeps its trail in an `EmitterHunt`
  saved on its comp (`PhobosRadarHunt*`, `PhobosRadioHunt*`; a jammer keeps its old keys). A raid sent by the faction that fixed one makes for
  it first, with the same lord (`LordJob_PhobosForJammer`), so VehicleRaid's vehicles stay with it. The storyteller's raid is never changed.
- **Loudness** [A]: a radar's peak watts times its duty, 0.2% (a 100 kW air search averages 200 W: found in about a day); a station's
  transmitter watts times the share of the hour it talks, 15% (a 100 W station adds about a fifth of an hour an hour, so days). Radars and stations
  have a floor of a tenth, against a jammer's half. A radar sends while powered and standing, roofed or not: a roof blinds it, it does not silence it.
  Reach: the allies' reach, near for VHF, UHF and the radars' microwave bands, HF further.
- **Short bursts** (`CompRadar.Bursts`, a switch on each radar): it sends for the first 250 ticks of every 2,500, and only then is it `Working`, so its
  picture and warnings come only in bursts and its antenna stands still between them. Found at a tenth of the rate. Real basis: weapon-locating radars
  radiate no more than two minutes where an enemy listens (ATP 3-09.12 [S]). Off is the radar's own power switch, as before.
- **Setting**: **Enemies hunt our running radars and stations**, off, as the risk table leans (a building lost at once). Jammers keep their own,
  on. Seen notes: `radio.emitter-hunted` (bearing, fixed, raid, goes-for), `radio.radar-bursts`.
- **Cost**, stated before building: once a game hour, while either setting is on, one walk of the jammers and of each home map's radars and stations
  (a few); for each one sending, one walk of the world's towns; again once when a raid's letter is written. Nothing per tick; `Working` adds one
  modulo while in bursts.
- **Not built**: an enemy's anti-radiation missiles (RD18's other half), which would strike what is found. Enemy radars hunted by ours is EW12's direction finding.

## RD18, our half, as built (28 Dec 2026)

Framework 0.944.0 and Signals and Society 0.572.0. The missile itself is [attack runs' AR25](../archive/aircraft-attack-runs.md#radar-buildings-found-by-the-missile-framework-09440),
where the whole of it is written; this says what the radars gained. Test rows 3273 and 3274.

- **Every radar building of ours is an emitter while it sends**, whoever owns it: `CompRadar` and `CompFireControlRadar` each say what they send, through the
  Framework's `SendingBuildings`. `Transmitting` is the one question for "is it sending now". `Working` is the same with open sky over it.
- **Switching off is an answer, as RD18 wants**: the building tells the list as its power goes, so a missile in the air loses it at once.
- **Ours are marked as spared while "Enemies hunt our running radars and stations" is off**, so an enemy's missile, when one is built, shares RD17's setting as
  the risk table asks. Jammers carry no such mark yet: they have a setting of their own, which that slice must ask.
- **No setting was added.** Cost: nothing each tick; a building's change lets go of one map's kept list, and a read asks each radar of the game once.

## RD14 on the map as built (Radio 0.453.0, Framework 0.662.0, 13 Dec 2026)

**The owner, 13 Dec 2026**: "We will be introducing enemy SAMs, soon", then, picking what to build next by card: "Enemy SAM sites". RD14's
world-map half was built in Framework 0.458.0 (towns' and stations' missiles, [the way there](../archive/faction-dispatches.md)); this is its other
half, **a battery on the map of a base the player attacks**. Test rows 2455 to 2457.

**What was built:**

- **A town's batteries stand on its map** (`GenStep_PhobosTownBatteries`, Radio, run between the game's town step and its power step, so
  the game's own `GenStep_Power` wires them to the town's generators [code]). What stands is the town's world-map site, read from
  `SkyTowns.Of`: the map shows what the world map says the town has, no dice of its own. A `PhobosTownBatteryDef` per site names the
  batteries [A]: short-range, a radar and 2 launchers; medium-range, a radar and 2 launchers guarded by a short-range radar and 1;
  long-range, a radar and 2 launchers guarded by a short-range radar and 2. **Only short-range missiles arm within a map's distances**
  (`samMapMinimumRangeMetres`, 500 m, against minimum ranges of 400, 1,500 and 7,000 m [D]), so the bigger ones are targets, not
  shooters, on their own map, guarded the way real long-range batteries are by point defence [C].
- **Another side's batteries fire at aircraft hostile to them in the air over the map** (`MapComponent_PhobosAirDefence.LookForeign`).
  These are the player's batteries' sums with the side turned round: the same envelope, chance, channels and jamming (the player's
  jammers are hostile to theirs, so `RadarJamming.ThroughMetres` already counts them [code]). No watch officer's skill and no
  friend-or-foe wait are counted for them [A]: they know their enemies. **An aircraft landing from the world map is not shot at again
  on the map**: the town's missiles already had their chance on its way in.
- **The player's warning receiver tells of them** (`AirTargets.Warns`, filled by the vehicles' part): once per radar while it keeps
  tracking an aircraft, with the compass direction, and at each launch. Without a working receiver nothing is said until a hit, and a
  hit on one of the player's aircraft is now always a message. The flares and chaff were already fired at a launch (ACM14).
- **Destroying the town's own radar** (the first battery's) takes the town's missiles off the world map for the site's `rebuildDays`
  (60), saved in `WorldComponent_PhobosSkies.townsDown`, with a letter. Only a destroyed or deconstructed radar counts.
- **Our launches already registered every radar-guided missile in flight on the emitter list** (Radio 0.443.0), so the player's
  direction finding hears theirs too.

**The four questions.** **Lets** a raid on a defended town be planned around its batteries: their power, their radar, jamming and
flares. **Stops** flying over an enemy town's map without a thought. **Changes** how a raid goes: knock out the radar or the
generators first, keep aircraft low or away, carry a jammer. **Noticed by** the town's faction (its battery fires, and losing its
radar costs it its world-map missiles, with a letter), the player's aircraft (warnings, salvo, damage), the player's direction finding
(the missiles' guidance links) and the world map (the town's site goes quiet).

**Risk: high** (an aircraft and its crew can be lost at once), so it follows RD14's own setting, D'thorga Framework's **"Enemy air
defences fire at your aircraft"**, which is off by default; its description now names the towns' maps too. With it off no battery is
placed. The grade is the agent's proposal, as RD14's was.

**Cost.** Placing: once, as a town's map is made. Firing: nothing on a map with no other side's working radar or with none of the
player's pawns on it; otherwise one pass over what is in the air over the map each `samLookTicks` (15 ticks), and a distance for each
radar [code]. The warning receiver's "told" pairs are a small set, not saved: after a load a receiver tells of a radar once more.

**Agent defaults [A], for the owner to revise:** the batteries per site above; only the game's `Base_Faction` map generator gets the
step (another mod's town generator does not, until it is added); a radar claimed rather than destroyed does not take the town's
missiles off the world map; nobody reloads a town's launchers.

**What a next game would need:** the placement is RimWorld's map generation and stays here; the rule that a map shows what the world map
says a place has, and that knocking it out on the map clears it on the world map for a rebuild time, is game-free and could be one
line in phobos-modkit's rules.

**Not built, and owed:** raiders bringing shoulder-launched missiles (RD14's third part); enemy batteries at a watch station's map
(it has a radar, no launchers); a town putting up its radar again on the map itself after the rebuild time.

## RD35: a call on guard before a site fires (15 Dec 2026)

**Why.** The owner's report of 15 Dec 2026: Ryūmon Protectorate's missiles at Orange Bringa fired at the owner's Osprey, though Ryūmon is
the owner's own client state (Ally, goodwill 100). The log showed it was the friendly-fire setting's flat 5% roll
(`aircraft.enemy-sky [missed]`, 1%). The owner asked instead for **identification as in real life**: "contact over agreed, open frequencies,
is made in an attempt and if that fails, only then are combat maneuvers attempted"; and "someone with (a) radio (access), handheld or
otherwise, will need to do the challenge", with **our persona upgrades** able to do it otherwise. It also replaces a roll of the dice,
which the shared rule "Honest data, not dice" asks for when the code is next touched.

**As built** (Framework 0.691.0, Signals and Society 0.478.0, test rows 2524 to 2528):

- **The order real air defence works in**: the transponder first (a transponder answering everyone names the aircraft to anybody, as
  before), then **a call on guard**, then what the aircraft is doing. A site calls when it first sees the aircraft, and again as it decides
  whether to fire.
- **Guard is data**: `BandDef.guardMHz`, 121.5 MHz on the air band (ICAO Annex 10 Volume V) and 243.0 MHz on military UHF (secondary:
  Wikipedia, "Guard frequency"). The call goes from the town's own radio kit to the aircraft's sets on those bands only, by **the one link
  sum** each way (`LinkBudgetService.EvaluateGuard`), so distance, high ground and jamming decide it as they decide every contact.
- **Somebody must answer.** A colonist aboard able to talk, on the aircraft's aviation set or a hand-held that works a guard band. With
  **nobody aboard**, whoever keeps radio watch at home, or **the station's subpersona operator** (RU22), answers through the aircraft's
  radio while its link home carries orders, as a remote pilot's voice is relayed through the aircraft in real life. When nobody at home
  can, **the best colonist is called to a radio desk** (`RadioDeskCall`, the radio's rule), so the site's second call finds them there.
  The answer from home rides the way home, relays and all ([Relays](../radio/radio-advice-and-relays.md#relays)); the call itself goes straight.
- **An enemy's call is never answered**: the crew keeps radio silence. An enemy names the aircraft only by a transponder answering
  everyone, or by its own radar, which the enemy heard lately and knows.
- **What it cannot name, it judges by what it sees** (`IffRule`, game-free, with tests): **jamming** (a radar-deceiving pod, or the radio
  jamming pod sending) and **coming in close** (inside the share of its reach where it fires at once) look hostile to anyone; **guns**
  only to an enemy. Hostile: it fires, and its message says why. Not hostile: it holds its fire and says it let the aircraft pass.
- **Your own batteries** name a friend flying in when a station with the aviation transceiver has somebody, or a subpersona, on radio
  watch. Without one they keep the old chance: the game holds no state for another faction's flight (its radios, its crew), so nothing
  there can be judged from data. That is the strong reason for keeping the dice, and it is the one place they stay.
- **No dice for the player's aircraft**: the 5% `mistakeShare` no longer decides anything for them. It still weighs other factions'
  helpers in the dispatches' forecast, for the same reason as above.
- **Without D'thorga Signals and Society, no friend fires at the player's aircraft at all** (the owner's card of 16 Dec 2026,
  `friendly-fire-no-radio`: "Hold fire when no radio is installed"; fault-read G8) [O]. With no guard source registered nobody can call,
  so every aircraft went unnamed and a friend's town fired at one coming in to land at every reload, two hours apart: a fault, not the
  mistake the setting models. `EnemySkies.MistakesPossible` is the setting and a registered source together; the setting's description
  says so. Enemies' sites are unchanged, and the dispatches' forecast keeps its `mistakeShare` (agent's default: they take no call
  either way).

**The four questions.** *What it lets the player do*: keep friends from firing by flying with a crew, a working aviation radio, someone
on watch at home or a subpersona; slip an unarmed, quiet aircraft past an enemy. *What it stops*: jamming near friends, or flying crewless
with nobody at home, now draws friendly fire. *How it changes play*: radio discipline matters: answer friends, keep silent to enemies,
and leave your radar off when sneaking. *Who notices*: the site's faction (its call, its shot or its letting you pass), your home's radio
desk (a colonist called to it), and the messages.

**Risk and setting.** It keeps the setting **Air defences sometimes fire at friends by mistake** (off by default; its description now says
how the call works). Against today, the risk from friends **falls** for an aircraft that answers, and **rises** for one that jams near them
or flies crewless with nobody at home: graded **moderate** (agent's grade), a loss the player can see coming in the messages. Against
enemies it **falls** a little: a quiet, unarmed aircraft out of a site's close reach may pass. The setting's default is unchanged.

**Cost (the radio's performance rule).** Nothing until a site sees one of the player's aircraft (the look already runs once a second for
each). Then one link sum per aircraft radio that works a guard band, twice a contact; nothing is kept or saved. Our batteries' check is the
radio watch's kept look and one walk over the map's stations, only when a friend's way is weighed. No recording yet: none is needed for a
sum this rare, and one will be made if the owner sees a hitch.

**The owner's cards (15 Dec 2026)**, each as put, the chosen option first:

| # | Question | Chosen | The other options, as put |
| --- | --- | --- | --- |
| 1 | When a friendly site can't identify the aircraft, what decides whether it fires? | **Unknown + threatening** (recommended): fires only when it can't identify you and its own sums say you look hostile (jamming it, flying low straight at it, a fighting loadout heading its way); no dice | Unknown always fires: any aircraft it can't identify is engaged · Unknown, small dice: keep a small chance roll, the reason written beside it |
| 2 | Who makes the guard challenge before firing? | **Everyone, even enemies**: enemies challenge too, which opens a later chance to bluff | Friends and neutrals (recommended): enemies don't ask · Friends only: neutrals keep today's rule |
| 3 | Should your own batteries challenge friends flying in, by the same rule? | **Yes, same rule** (recommended) | No, theirs only |
| 4 | Build now, or record first? | **Design and build now** (recommended) | Design record only |

The owner's message during the build, "Don't forget our persona upgrades which can perhaps automate this", is the subpersona operator above.

**Agent's defaults, for the owner to revise**: a radar station standing on its own (not a town) keeps no voice set and makes no call; any
turret counts as armed, smoke dischargers too, as a site sees a mount and not what is in it; "coming in close" is the share of reach where
a site already fired at once (0.6); for an enemy, guns are a threat and its heard radar names you; the crew always keeps silent to an
enemy. **Not built**: a bluff to an enemy's call (card 2 left it for later); a friendly flight's flight plan, which would let our batteries
name friends with nobody on watch; an aircraft subpersona fitting (the station's covers crewless aircraft, so none was needed). The bluff is built as RD36, below.

**Fixes of 15 Dec 2026** (Framework 0.704.0, Signals and Society 0.487.0). Seen in play: Crockett, the owner's client town, fired at their
Osprey just after it took off from there, with the friendly-fire setting on. Nobody answered the call, and an aircraft just off the runway
is inside the share of reach that counted as "coming in close", whichever way it flew. **The owner's yes to all three fixes**, 15 Dec 2026:

- **Coming in close means getting nearer** (`IffRule.ComesClose`): inside the close share, and nearer than at the last look by more than
  0.01 tile [A]. It decides only what a site makes of an aircraft it cannot name. When a site fires at once, the old share still decides.
- **The town an aircraft took off from knows it** for the rest of that flight, until it lands again. **Agent's default: every site of that
  town's side knows it, not only that town**, as a country's air defence knows a departure from one of its airfields. A friendly side lets
  it go without a call, and an enemy side names it hostile, as by its heard radar. Without the enemy half, fix A would have let an unarmed
  aircraft leave an enemy town it had just raided without being fired on.
- **Allies and client states keep the colony's flights on their lists** (`FlightLists`, in the Framework core): an ally by the game's own
  relation, and a client state through the Radio mod's registration, even with its goodwill below an ally's. Their sites never call or
  fire at the colony's aircraft by mistake, and the route warning leaves them out. **This stands in for the colony filing flight plans of
  its own** [agent's simplification]: that is still only a design (the owner, 15 Dec 2026). A neutral side still calls, and still judges.

**Cost.** A relation read and one walk over the client list, only for a site in reach that is no enemy, once a second for each aircraft,
with the setting on. One more saved reference on each flight.

**What follows a mistaken shot** (the owner asked for it, 15 Dec 2026, after the shot at the Osprey missed; **owner's choice, card
`ff-diplomatic-incident`, 15 Dec 2026: "A letter that asks you"**). Both ways, as the friendly-fire setting already works:
- **Their shot at the colony's aircraft**: a letter lets the player accept the apology (their goodwill rises a little), ask for
  compensation (silver scaled to the damage done, none for a miss; goodwill falls a little) or protest (goodwill falls more; a client
  state's loyalty falls too).
- **The colony's shot at a friend's aircraft**: a letter lets the player apologise, pay, or say nothing, and that side's goodwill moves
  the same way.
- No dice: the outcome is the player's pick. The goodwill steps and the silver scale are authored values [A], labelled as such when built.
- **Not built yet**: the next radar slice that takes up friendly fire builds it on the game's own goodwill and our offer letters.

## RD36: a bluff when an enemy calls on guard (15 Dec 2026)

**Why.** RD35 had enemies call on guard too (the owner's card 2, "Everyone, even enemies", which "opens a later chance to bluff"), and the
crew always kept silent. The owner's next ask was "Build the bluff for enemy guard calls next". In real life a crew that is challenged
can claim another identity on the radio. Here, a switch lets a crew answer an enemy's call as another faction's aircraft, and the
enemy's air defence weighs the claim.

**As built** (Framework 0.693.0, Signals and Society 0.479.0):

- **The switch.** **Bluff when enemies call** sits beside the transponder's button, on the map and in flight on the world map. It is
  off as it comes, saved as `PhobosVehicleSystems_BluffEnemies`, and it borrows the systems switch's picture until its own icon is
  drawn, in a later art batch. It shows only with D'thorga Signals and Society installed, as nothing calls on guard without it: the
  strong reason the radio's rules ask for hiding a button.
- **Who can bluff.** Only an answer that would have kept silent to an enemy can be a bluff: somebody in touch on a guard band, aboard,
  or keeping radio watch at home for a crewless aircraft. A subpersona answers friends but never lies (agent's default).
- **Whom it claims** (the owner's card 2). One faction is picked once for each contact and saved with it (`claim`). The faction must
  be another faction than the site's, not the player's, not hidden, defeated or temporary, industrial or above, and not hostile to
  the site's faction. It ranks first a faction with a flight of the living sky aloft within 10 tiles (authored), then the one whose
  nearest town is closest, then the oldest. With none, the crew keeps silent and the message says why. A claimed faction that later
  turns hostile to the site, or is defeated, is dropped and another is picked.
- **Believed or not** (the owner's card 1; `IffRule.Believes`, no dice). The Social level of whoever answers must reach a bar: 6
  against an industrial or lower faction's air defence, 10 against a spacer one, 14 against an ultra-tech or archotech one. Guns or
  missiles add 3, and coming in close adds 4 (the same 0.6 of reach as RD35). Every figure is authored, for the owner to revise. A
  wholly disabled Social skill never convinces. Nothing convinces once the aircraft has given itself away: the site's faction heard
  its radar lately, its transponder answers everyone, or it is jamming. The button's tooltip gives every bar, from the rule's own
  figures.
- **Believed**: the site holds its fire, with a message naming the claimed faction.
- **Seen through** (the owner's card 3): the site fires as at an enemy it has named, even where silence might have let a quiet,
  unarmed aircraft pass (`UnknownHarmless` in RD35). This is the bluff's risk. The claimed faction loses 10 goodwill with the player
  (authored), once a contact (`caught`), through the game's own `TryAffectGoodwillWith`, with its hostility letter if that turns it
  hostile. The message says why the bluff failed (the Social level against the bar, or what gave the aircraft away) and the amount.

**The four questions.** *What it adds*: a choice of what to say on the radio, weighed by a colonist's skill, with a cost to a third
faction. *What it changes*: an enemy's call no longer means silence for an aircraft with the switch on. *What it takes away*:
nothing, with the switch off. *Who it affects*: the player's aircraft only; other factions' aircraft never bluff (they hold no
crew state for it).

**Risk.** Graded **moderate** (agent's grade). A failed bluff can draw fire that silence would have avoided, and it costs goodwill
with a faction that did nothing. Both are said in the tooltip and in the messages. Nothing changes with the switch off.

**Cost (the radio's performance rule).** Nothing with the switch off. With it on, a pass over the factions and the world's towns
once a contact to pick the claim, then saved; the living-sky check walks the sky's flight list once for each faction in that pass.
The decision itself reads figures RD35 already worked out. No recording: none is needed for a sum this rare.

**The owner's cards (15 Dec 2026)**, each as put, the chosen option first:

| # | Question | Chosen | The other options, as put |
| --- | --- | --- | --- |
| 1 | What decides whether an enemy believes the bluff? | **Social level vs a bar** (recommended): the answerer's Social must be at or above a readable bar, higher for a more advanced enemy, raised by guns or coming in close; always fails if they heard your radar, the transponder answers everyone, or you're jamming; no dice | Social and a dice roll, the reason written beside it · Always believed unless given away |
| 2 | Which faction does the crew claim? | **Best plausible faction** (recommended): picked automatically, a faction not hostile to the enemy, industrial or above, preferring one whose flights are in the sky nearby; if none fits, no bluff and the crew keeps silent | The player picks one per flight · Any faction, believed or not |
| 3 | What happens when the bluff is seen through? | **Fires, and word spreads** (recommended): the site fires as at an identified enemy, and the claimed faction loses goodwill with the player (amount shown in the message) | Fires, nothing more · Fires, and the enemy hates you more |
| 4 | How does the player choose to bluff? | **Toggle, borrowed icon** (recommended): a switch beside the transponder, on the map and in flight, "Bluff when enemies call" (off = keep radio silence); borrows an existing picture, a proper icon in a later art batch | Always bluff, no switch · A setting for all aircraft |

**Agent's defaults, for the owner to revise**: the bars and their additions above; 10 goodwill, once a contact; 10 tiles for a flight
"nearby"; a subpersona never bluffs; a faction picked once a contact and kept while it stays plausible; an industrial bar for a
faction below industrial. **Not built**: the bluff's own icon (the next art batch); a bluff by another faction's aircraft; a
claimed faction's own air defence knowing the aircraft is none of theirs.


## RD37: a battery laid out freely (23 Dec 2026)

**Built in Signals and Society 0.551.0** (test rows 3074 and 3075). The owner's colony had five medium-range launchers with no illuminator radar, a new
one planned 50 cells from them, and two short-range launchers beside a medium-range radar. Nothing in the game said why none could fire. The owner, 23 Dec 2026: document
it "in the appropriate places", "with the necessary upgrades to allow players the freedom to place buildings wherever they wish".

| Part | How |
| --- | --- |
| **Buried launch cables** | An upgrade for the three fire-control radars (figure `launchCables`). The radar serves launchers of its own system, and lays guns (RD13), anywhere on its map: 150 steel, 4 components, 5,000 work, skill 6, after surface-to-air missiles |
| **Placing preview** | `PlaceWorker_Battery`: the rings, a green line to each partner in reach, a red line from a launcher to the nearest radar of its kind too far off. Planned and half-built ones count. It never blocks placement |
| **Alert** | `Alert_PhobosLauncherUnguided`: "Missile launcher unguided", naming each launcher and what to build or move |
| **Inspect lines** | A launcher names the radar it needs as the build menu does, how far off the nearest is, or that its radar is not working. A radar names the launcher it waits for |

- **What it lets, stops and changes**: it lets launchers stand anywhere; it stops nothing; it changes base layout, since a battery no longer has to stand in one block.
  **Noticed by** nothing beyond the battery, by choice. **Risk**: none, so no setting.
- **Agent's choices, for the owner to revise**: the whole map rather than a longer ring; the cost; guns included, so that a radar has one reach and not two; cables rather than a radio link. Cables
  are under the ground, so nothing of them has to be drawn, and no jammer reaches them. That one upgrade covers any distance at one price is a simplification.
- **Left as it is**: a battery serves its own map only, and each system needs its own radar. Towns' batteries take no upgrades, so theirs are unchanged.
- **Cost** [not measured]: the upgrade is read when fitted or taken off and once a rare tick, then kept, so a battery's look asks one stored value where it measured a distance. The
  alert is a list count a map with no launcher, else launchers by radars, a few of each. The preview runs only while placing.

## Questions for the owner

Put as cards on 28 Nov 2026, and all six answered that day. Each is recorded as it was put: every option, the agent's recommendation
marked, then the owner's answer. **None asked whether a suggestion is built: that is settled.** An answer sets the design; it starts no
work.

| # | Question | Options, as put | Answer |
| --- | --- | --- | --- |
| 1 | How far is a world tile for radar? | 30 km, the planet's own scale, as HF uses (recommended) · 1 km, as VHF and UHF links use · A setting | **30 km**: radar uses the planet's own scale, as HF does; VHF and UHF links keep their 1 km |
| 2 | May early warning hold a raid back, as the radio's allied warning does? | Yes, for drop and air raids only (recommended) · Yes, for every raid · No: warn only of what is already falling | **Drop and air raids only**. For [the over-the-horizon radar](../archive/radio-over-the-horizon.md) the owner chose a warning of **up to a day** (4 Dec 2026); every other radar keeps its four hours |
| 3 | A raid can be held by our radio, Rimatomics and Fortified in turn. Should only one hold count? | One hold per raid: ours, if we held it (recommended) · Let each mod hold as it does now · Ours stands down when Rimatomics' or Fortified's radar runs | **One hold per raid** |
| 4 | Our radar and Fortified's network | Join it where installed, and run alone where not (recommended) · Always run our own beside it · Leave air defence to Fortified when installed | **Join where installed**, alone where not |
| 5 | Does jamming by the sum (RD5) replace today's flat jam radius for radar? | Yes (recommended) · Keep the flat radius as a setting | **Replace it**: burn-through by the sum, no setting for the flat radius |
| 6 | Which slice first, when building opens? | Slice 1 (recommended) · Slices 1 and 2 together · Decide later | **Slices 1 and 2 together**, when building opens |

## Who chose what

- **Owner (28 Nov 2026):** a research and record purview; build every suggestion of the agent's two replies of that day, in time; our own
  SAM sites and a properly simulated radar; the over-the-horizon radar's HF noise, on, as a setting.
- **Owner (28 Nov 2026), by adopting the list:** turrets and mechanoids are degraded and cut off, not switched off.
- **Owner (28 Nov 2026, by card):** radar at 30 km a tile; holds for drop and air raids only; one hold per raid; join Fortified's network
  where installed; burn-through replaces the flat jam radius; slices 1 and 2 first, together.
- **Agent:** every row, its grouping, lean, risk grade, figure, setting name, the order of slices, the worked example and the questions,
  for the owner to revise.

## Commands to run again

```text
python scripts/query-code.py show IncidentWorker_Raid.TryGenerateRaidInfo --in full
python scripts/query-code.py show Storyteller.TryFire --in full
python scripts/query-code.py show DropPodUtility.DropThingsNear --in full
python scripts/query-code.py show Verb_LaunchProjectile.TryCastShot --in full
python scripts/query-code.py show Verb_ShootMortarCE.ShiftVecReportFor --in CombatExtended
python scripts/query-code.py outline Building_TurretGunCE --in CombatExtended
python scripts/query-code.py show AttackTargetFinder.GetShootingTargetScore --in full
python scripts/query-code.py show WeatherDecider.StartNextWeather --in full
python scripts/query-code.py show StunHandler.Notify_DamageApplied --in full
python scripts/query-code.py show CompSearchRadar.MapWarningTicks --in Fortified-1.7-2026-11-28
python scripts/query-patches.py who "IncidentWorker_RaidEnemy.*"
python scripts/query-patches.py who "MechanitorUtility.InMechanitorCommandRange"
python scripts/query-defs.py patched Turret_Mortar
python scripts/query-code.py show MissileWorldMotion.DetectionRange --in Fortified-1.7-2026-11-28
python scripts/query-code.py show MapComponent_AirDefense.ComputeWarningWindow --in Fortified-1.7-2026-11-28
python scripts/query-code.py refs MapComponent_AirEffectors --in Fortified-1.7-2026-11-28
python scripts/query-code.py show CompFireControlRadar.ComputeHitChance --in Fortified-1.7-2026-11-28
python scripts/query-code.py show RimatomicsResearch.DonkeyRubarb --in Rimatomics-1.7
python scripts/query-code.py show MapComponent_ProwlerJammer --in EA6BProwler-1.7-2026-11-26
```

The Fortified and DMS Expedition decompiles of 28 Nov 2026 were made with the kit's ilspycmd into the ignored `.local/decompiled/`; after
the next update of either, `python scripts/assembly-archive.py compare Fortified.dll` shows whether the plug-in interface changed.

The game's full decompile is the corpus `full`; `RimWorld-1.7` holds only a selection. Always pass `--in`.

## Sources

Every sum in this record is ours, from the radio's own rules (`src/PhobosRadio/Physics`) and the handbook's equations. Read 28 Nov 2026
unless marked.

- **Naval Air Warfare Center Weapons Division, *Electronic Warfare and Radar Systems Engineering Handbook*, NAWCWD TP 8347, 4th edition,
  2013** (primary): the two-way and one-way radar equations (sections 4-3, 4-4), jamming-to-signal and burn-through (4-7, 4-8),
  stand-off jamming (4-9), radar horizon (2-9), radar cross-section (4-11), IFF (5-6), chaff, noise jamming and guidance kinds (glossary).
  everyspec.com/USN/NAVY-General/NAWCWD_TP_8347_4TH-ED_2013_55921/ (the DTIC copy refused an automated read). Transcribed in part by RF
  Cafe, rfcafe.com/references/electrical/ew-radar-handbook/.
- **US Air Force Academy, ECE-495 Electronic Warfare, lessons 11 and 17** (course texts): the warning receiver's one-way advantage, with
  the horizon as its practical limit; jamming-to-signal rising with range squared. usafa-ece.github.io/ece-495-ew/.
- **The MathWorks, "Modeling Radar Detectability Factors"** (vendor documentation): 13.12 dB for a steady target and 21.14 dB for Swerling 1,
  at a 90 % chance and one false alarm in a million. mathworks.com/help/radar/ug/modeling-radar-detectability-factors.html.
- **ITU-R Recommendation P.838-3 (2005), "Specific attenuation model for rain"** (primary): the coefficients at 3, 10 and 35 GHz; the
  attenuation figures in the worked example are our arithmetic from them. itu.int.
- **Radar cross-sections** (secondary): Wikipedia, "Radar cross section" (bird, person, missile, aircraft, ships; mortar and artillery
  figures there are marked "citation needed"); NAWCWD TP 8347 section 4-11; Ezuma, Funderburk and Guvenc, small drones measured at 15 and
  25 GHz (arXiv 1911.05926, primary research). Helicopter, truck and small-boat figures are from slides that were not opened:
  **[unverified]**.
- **US Army, ATP 3-09.12 *Field Artillery Target Acquisition*, 2015** (primary): how a weapon-locating radar extrapolates a shell to its
  origin; AN/TPQ-36, -37, -50 and -53 planning ranges; the two-minute radiation limit. govinfo.gov.
- **Guidance kinds and envelopes** (secondary): Wikipedia on missile guidance, S-75, MIM-23 Hawk, 2K12 Kub, Rapier, FIM-92 Stinger,
  9K32 Strela-2, ZSU-23-4 Shilka, track-via-missile and active radar homing; FAS on the Stinger (its range figures disagree with
  Wikipedia's; both are kept).
- **Anti-radiation missiles and emission control**: Wikipedia on anti-radiation missiles, AGM-88 HARM and AGM-45 Shrike (secondary);
  J. A. Tirpak, "Dealing With Air Defenses", *Air & Space Forces Magazine*, November 1999 (secondary). Decoy emitters against such
  missiles: **not found**.
- **Navigation and communications jamming**: RUSI, "Jamming JDAM" (2023) and *Preliminary Lessons in Conventional Warfighting from
  Russia's Invasion of Ukraine* (2022) (think-tank reports); Congressional Research Service, "Defense Primer: Electronic Warfare" (IF11118,
  primary, through a mirror) and "Directed-Energy Weapons" (IF11882).
- **Weather radar**: NOAA JetStream, "Reflectivity" (primary); Bureau of Meteorology, "How does a weather radar work?", 2017 (primary);
  Met Office, "Nowcasting" (primary). The Bureau's current radar pages refused an automated read.
- **Landings, boats, identification**: Wikipedia on ground-controlled approach, precision approach radar, marine radar and IFF
  (secondary); Government of Canada, *Navigation Safety Regulations, 2020* (primary national law, giving effect to SOLAS V/19).
- **Over-the-horizon and passive radar**: Wikipedia on over-the-horizon radar, JORN, the Duga radar and passive radar (secondary); IARU
  Region 1, "History of the IARU Region 1 Monitoring System" (primary for the amateur record); IARU Region 1 Monitoring System radar
  catalogue; Hensoldt, TwInvis product page (manufacturer). The RAAF's and DSTG's JORN pages refused an automated read.
- **Chain Home**: RAF Benevolent Fund, "The Dowding System and the role of radar in the Battle of Britain"; Wikipedia, "Dowding system"
  (secondary, citing the Ministry of Information, 1941: interception rates rising from 30 to 50 % before the war to about 90 % in the
  battle).
- **Radar-aimed guns**: Wikipedia, "SCR-584 radar" (secondary, citing War Department technical manuals); FAS on Phalanx. A figure for
  radar against optical aiming with the proximity fuze set aside: **not found**.

### Sources: the three systems (read 30 Nov 2026)

- Rapier: [missilery.info](https://en.missilery.info/node/12977) (range, ceiling, speed, warhead, kill chance, missiles on the launcher);
  [armyrecognition.com](https://armyrecognition.com/military-products/army/air-defense-systems/air-defense-vehicles/rapier-missile-united-kngdom-uk)
  (0.4 to 6.8 km); [FAS](https://man.fas.org/dod-101/sys/land/row/rapier.htm); [army-technology.com, Jernas](https://www.army-technology.com/projects/jernas/)
  (the later model: two targets at once); [Wikipedia](https://en.wikipedia.org/wiki/Rapier_(missile)) (the Falklands record).
- Hawk: [designation-systems.net](https://designation-systems.net/dusrm/m-23.html) (ranges, heights, warheads, three missiles a launcher);
  [Wikipedia](https://en.wikipedia.org/wiki/MIM-23_Hawk) for Jane's kill chances (0.56 basic, 0.85 improved);
  [16va.be](https://16va.be/hawk_eng_part2.html) (one target an illuminator; a veterans' site, not a manual).
- S-75: [FAS](https://nuke.fas.org/guide/russia/airdef/v-75.htm) (ranges, ceiling, warhead and lethal radius, the Fan Song's six tracks and
  one engagement, three to four missiles a target); [Wikipedia](https://en.wikipedia.org/wiki/S-75_Dvina) (the 450 m floor, Vietnam's totals).
- Ground to orbit, for RD34's label: the SC-19's test at 865 km ([Secure World Foundation](https://swfound.org/media/208001/fs24-09_chinese-direct-ascent-anti-satellite-testing.pdf));
  the SM-3's at about 247 km ([Wikipedia, USA-193](https://en.wikipedia.org/wiki/USA_193)).
- Not reached: the makers' own pages and Jane's itself. Missile masses in the Defs (45, 590 and 2,300 kg) are approximate, from each
  missile's Wikipedia page as remembered, not read that day.

**Linked from [the F-35B's signature and sensors](../aircraft/vehicle-f35b-signature-sensors.md)** (23 Dec 2026, design only): JS1 to JS6: radar size becomes a sum the existing readers ask for; RD12 and AD5 read her heat, which afterburner raises. **Linked from [attack runs and sorties](../archive/aircraft-attack-runs.md)** (23 Dec 2026, design only): AR25: the anti-radiation missile of RD18 gets its run.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (28 Nov 2026):** **slices 1 and 2 are built** (RD1, RD2, RD3, RD6, RD7, RD8, RD9; Radio Framework 0.74.0, D'thorga Framework
0.384.0, test rows 808 to 813), with tie-ins for InterRim Ballistic Missile, Combat Extended, Fortified Features
Framework and Dubs Rimatomics ([as built](#slices-1-and-2-as-built-28-nov-2026)); **slice 3 is built** (RD4 rain and clutter, RD5 jamming by
the sum; Radio Framework 0.79.0, D'thorga Framework 0.386.0, test rows 829 to 831;
[as built](#slice-3-as-built-29-nov-2026)). **The radar's buildings load from Radio Framework 0.84.0**, with the owner's
picked pictures (paid art, about US$1.13 in all, 29 Nov 2026). One rule was built before them,
as a fix to code already built: RD7's one hold per raid (Framework 0.383.0, test row 796). **Slice 4, part 1 is built** (RD10 and RD11: three missile batteries; Radio Framework 0.85.0,
D'thorga Framework 0.388.0, test rows 845 to 849, **buildable from Radio Framework 0.91.0**, with the owner's picked pictures (paid art, about US$1.66 in all, 30 Nov 2026);
[as built](#slice-4-as-built-30-nov-2026)). **The data link between colonies has a speed since Radio Framework 0.173.0** ([as built](../archive/radio-data-links.md#slice-7-part-1-as-built-radio-framework-01730-3-dec-2026)). **Parts 2 and 3 are built** (RD13 radar-aimed guns, RD33 orbital surveillance; Radio Framework 0.96.0, test rows 881 and 882). **RD14's batteries on the world map are built** (Framework 0.460.0, [with the dispatches](../archive/faction-dispatches.md#your-own-aircraft-and-your-own-batteries)). **RD14's batteries on a town's own map are built** (Radio 0.453.0, [as built](#rd14-on-the-map-as-built-radio-04530-framework-06620-13-dec-2026)). **RD35, a call on guard before a site fires, is built** (Framework 0.691.0, Signals and Society 0.478.0, [as built](#rd35-a-call-on-guard-before-a-site-fires-15-dec-2026)). **RD36, a bluff when an enemy calls on guard, is built** (Framework 0.693.0, Signals and Society 0.479.0, [as built](#rd36-a-bluff-when-an-enemy-calls-on-guard-15-dec-2026)). **RD37, a battery laid out freely, is built** (Signals and Society 0.551.0, [as built](#rd37-a-battery-laid-out-freely-23-dec-2026)). **RD18's first half is built**: our missiles home on their radars (Framework 0.944.0, Signals and Society 0.572.0, [as built](#rd18-our-half-as-built-28-dec-2026)); theirs at ours are not. Of slice 4 only RD34 (enemy gravships) remains; it and slices 5 to 11 are proposals, each on the
owner's word ([order of slices](#an-order-of-slices-agents-default)). **Amended 6 Dec 2026** ([radar on the move](../archive/radar-on-the-move.md)):
RD8's contacts on the world map become clickable, labelled marks with one selected object (the owner's card), not a world object each;
radars carried by vehicles, aircraft and boats (with RD30's marine radar) are designed there.

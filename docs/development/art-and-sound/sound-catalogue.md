# Sound catalogue: every sound we need, now and planned (10 Nov 2026)

**Status (2 Jan 2027):** kept current: the register of every sound's number (S1 onwards), what it is for and where it came from.
**Built:** 289 sounds in the export list, among them every vehicle's voice, the medical machines, the radio, the silos and the
strategic submarine. **Not built:** sounds of features not made yet, and the plan below from sfx-s3 on. **Waits on:** those
features, a go for each slice, and the owner's picks of night 25's sixteen subjects.

## Read this first (gotchas)

- **Owner's direction (10 Nov 2026):** our vehicles get a full set of sounds, as rich as GTek's Oshkosh L-ATV (doors, engine start,
  running and stop), **a unique sound for every vehicle of ours**, and a sample shared only where it is truly generic. The quiet rule
  still applies: nothing alarming, and the one volume setting ("D'thorga sounds volume") covers every sound.
- **What "truly generic" means here (agent's test):** the same physical thing makes the sound wherever it happens, so a player would
  expect it to sound the same: the same switch, the same fuel nozzle, the same jump-start kit, the same oxygen regulator, the
  same dashboard. **Engines, doors, brakes and working machinery are never shared**: each vehicle's are its own.
- **About 130 sounds** in all: roughly 60 for our seven vehicles, 15 generic vehicle-systems sounds, 25 medical, 10 for other parts,
  and about 25 for designed things not yet built. At the pilot's pace (distilled model, 4 to 9 s a sound on the processor, beside the
  game), generating candidates is the cheap part; the owner's listening and picking is the real work, so batches stay small.
- **Three kinds of hook,** marked in every table: **XML** needs only Defs (Vehicle Framework's events, the game's own sound fields);
  **Code** needs a small C# hook (a sound field on one of our comps or jobs); **Feature** waits for the thing itself to be built.
- **Engines follow rpm and load** (Framework 0.76.0): our systems play our vehicles' engine loops and steer their pitch and blend, so
  Vehicle Framework's own event loops (which nothing can change while they play) are not used for them.
- **Vehicles are levelled to the game's mix, not below it** (owner's listening report, 13 Nov 2026, on reference speakers): an engine
  plays above the game's parked chemfuel generator and reaches as far as the game's own sounds (25 to 70). `export_sound.py --check`
  refuses an engine loop that doesn't, and a SoundDef whose volume differs from the one its sound was levelled through. See
  "Vehicles re-levelled" below.

## Sounds everywhere they fit (the plan of 1 Jan 2027)

**The owner, 1 Jan 2027: "I want SFX to be incorporated into everything where appropriate ^ ^".** This section is the plan. The audit tool and
the sounds already made (sfx-s2) are built; **every other sound below waits for the owner's go**, and each pick is made on D'thorga Companion's Picks page. Slices: `config/designs/sfx.json`.

- **See it for yourself:** `python scripts/sound-audit.py` counts everything of ours by mod and kind. `list --state silent` or `--state borrowed` names them,
  `waiting` lists sounds made and not put in, and `screens` counts buttons, letters and notices. **Trust the tool over the figures here**, which are 1 Jan 2027's.
- **The audit reads files, never the game:** it says a thing names a sound, not that the sound is heard, or is right.
- **A sound is never the only sign of something** (the owner is hearing impaired). Each has a partner on screen: a letter, a moving part, a lamp, a line in the inspect pane.

### What it does for play

| Question | Answer |
| --- | --- |
| What it lets the player do | Know a room by ear: which machines run, that one has stopped, that somebody is at the bench |
| What it stops | Nothing. With the volume at nothing, no information is lost |
| How it changes the way they play | A little: a machine that falls quiet is noticed sooner, and a works feels alive |
| What outside the thing notices | Only the player. Whether a machine disturbs sleepers is its loudness in the rules, kept apart from its sound. The two generator halls already disturb sleepers and make no sound: that is the worst mismatch |

### What the audit found

Of 931 things, **107 are silent, 28 borrow another machine's sound**, 269 use the game's, 114 have their own, and 413 are silent on purpose with a reason in
`config/sound-audit.json`. No sound in a mod is unused. **44 picked tries, of 36 subjects, are in no mod**, and 96 more subjects were asked for and have no pick.

| Mod | Silent or borrowing |
| --- | --- |
| Chemistry | 24 machines and the bone works borrow; five machines and a valve are silent |
| Signals and Society | 32 machines: radars, jammers, dishes, very low frequency stations, server rack, desktop, transformer |
| Framework | Both generator halls, the pumps, the depot bay, the dyno bay, the sleep inducer, the camp heater; 12 jobs |
| Submarines | Engines and diving of all three hulls (LB96); eight machines and eleven fittings aboard |
| Farming | The combine has no engine sound; five trailed implements. The tractors lack doors, brakes and fuel (LB133) |
| The rest | Industry's conveyor, Vehicles' tent heater, loading chute and mooring post, the water tap, Weather's barometer and screen |

Three sounds of this catalogue were wanted from the start and never made: S81 (dyno bay), S82 (depot bay) and S101 (bottles filling).

### The owner's answers (by card, 1 Jan 2027)

| Question | Answer | Also offered |
| --- | --- | --- |
| What comes first? | **"Made ones, then Chemistry"**: the made sounds with a home today, then a voice for each of Chemistry's furnaces, kilns, halls and boilers, and the generator halls | Submarine and farm first; radio and computers first |
| Is D'thorga Companion meant too? | **"Yes, a few, off at first"**: a handful, each beside something seen; one volume setting, off until switched on, silent while a game runs; after the mods, in the Companion's own record | Mods only; yes, and on from the start |
| Letters? | **"Three soft ones"**: word by radio, word by post, and warning of a planned attack. All others keep the game's chime | Keep the game's chime; more kinds than three |

### Rules for every new sound

The first three are the owner's and older than this plan; the rest are the agent's choices, for the owner to revise.

1. **Quiet and never alarming**, all under the one setting, "D'thorga sounds volume".
2. **Each machine its own voice.** A sound is shared only where the same physical thing makes it. Sizes of one machine share: the three rotary kilns, the two
   generator halls, the cell room and the cell hall, the two boilers.
3. **Every sound has a visible partner**, named in its row here before it is made.
4. **A machine is heard only while it works**, and its hum fades out within 10 to 20 cells, as the game's machines do; vehicles reach 25 to 70.
5. **A row of ten is not ten times as loud:** `maxSimultaneous` is 2 for a hum, so a big works stays calm.
6. **Low and steady wins.** No whine, and nothing that matters only above 4 kHz, where the owner may not hear it.
7. **A new machine, vehicle or job plans its sound, or a reason for silence, in its own design**, so this list does not grow again.

### What stays silent, and why

| What | Why |
| --- | --- |
| Buttons (361 of our 362 plain ones) | The game's own plain buttons are silent too. Switches, windows and letters have the game's sounds already |
| Pipes, cables, rails, aerials | What runs through them is heard at the machine |
| Radioisotope generators, sealed sources | Nothing moves: silence is the truth |
| Furniture, racks, shelves, tanks, signs, walls | Nothing happens in them |
| Items | Picking up and setting down have the game's sounds |
| Carrying, visiting, talking, reading, writing | The person is seen doing it, or the game speaks for them |
| Ways out and ladders | One click and gone, unless a hatch has a wheel to turn |
| Notices at the top of the screen | The game gives each kind its sound |
| Sound-deadening tiles (LB100) | About how quiet the submarine is to sonar, not about what the player hears |

### Where the game's own sounds serve (sfx-s3; nothing to make)

These are the agent's suggestions, to be heard in play before they stay.

| Ours | The game's sound |
| --- | --- |
| Chipping wood | `Recipe_MakeWoodPlanks_Hand` |
| Lampblack | `Recipe_Smelt` |
| Paraffin wax | `Recipe_CookMeal` |
| Printing ink, ground by hand | `Recipe_MakeStoneBlocks` |
| Waxing stencil sheets | `Recipe_Tailor` |
| Resetting a machine or a radio, turning a launch key | `FlickSwitch` |
| Coupling a trailer, making a dud safe, setting a fuze | `Interact_Repair` |
| Topping up, loading service supplies | `Metal_Drop`, once, as it goes in |

### What needs our own

69 new sounds, **asked for on 2 Jan 2027 as S282 to S346** in `assets/phobos-sounds/requests/sounds-everywhere.json`, three tries each. Each entry names its
slice and the SoundDef it is for; the depot bay, dyno bay, bottle filling and tractor door keep S82, S81, S101 and S141. The wording is the agent's.

| Slice | What | New sounds |
| --- | --- | --- |
| **sfx-s2**, first | Sounds already made (below): **built 2 Jan 2027**, but for night 25's, which wait for picks | none |
| **sfx-s4**, second | One each for Chemistry's furnaces, kilns, boilers, mills and halls, its steam, chlorine and heavy water plant, hoist, stacker and let-down valve; one for both generator halls | 26 |
| sfx-s5 | Fuel, water and line pumps, depot bay (S82), dyno bay (S81), conveyor, loading chute, sleep inducer | 7 |
| sfx-s6 | Radar turning, a jammer's hiss, a dish moving, a very low frequency transmitter's hum, the computers | 11 |
| sfx-s7 | The submarine: engines, diving, surfacing, and the electrolyser, scrubber, still, burner, sauna and rowing machine (LB96) | 11 |
| sfx-s8 | The combine, the trailed implements, and the tractors' doors, brakes and fuel (LB133, S141) | 9 |
| sfx-s9 | Bottles filling (S101), one small heater | 2 |
| sfx-s10 | The three letters | 3 |

Four more were written on 31 Dec 2026 and wait for the same run (`requests/heavy-yard-sounds.json`): the arc furnace's arc, the bone works turning, a forging press's strokes
and a heavy part rolling, which is also the sound of that job. Listen first to night 41's steam turbine, foundry pour, jaw crusher, conveyor and grain auger: they
were never offered for picking, and may serve in sfx-s4, sfx-s5 and sfx-s8.

### Made already, with a home today (sfx-s2)

**Built on 2 Jan 2027**, on the owner's go of that day: Framework 0.1071.0, Signals and Society 0.637.0, Submarines 0.51.0. The owner picked every sound;
where each plays, how loud, and what shows it on screen are the agent's choices, for the owner to revise. No setting was added.

| ID | Sound | SoundDef | When it plays, and what shows it |
| --- | --- | --- | --- |
| S347 | A silo's doors | `PhobosRadio_SiloDoor` | They open, in place of the game's hiss; the doors are seen moving. **Not as they shut**: the game's part for a hatch has no moment for it |
| S348 | A silo's hum (loop) | `PhobosRadio_SiloHum` | While it has power; its inspect pane says so |
| S349 | A launch, from below | `PhobosFramework_LaunchFromBelow` | You are looking at a cave or a room under the launch, or inside the submarine; the launch's own message |
| S350 | A launch, far off (four, at random) | `PhobosFramework_LaunchFarOff` | You are looking at another of your places within 5 tiles; the same message |
| S351 | Her plant room (loop) | `PhobosSubmarines_PlantHum` | While anything in that room gives power; the plant control panel says so. **The pick was made as a reactor; none of ours is one** |
| S352 | Running quietly (two, in turn) | `PhobosSubmarines_QuietRunning` | While she is under and rigged for quiet; the switch outside, the helm aboard |
| S353 | A missile hatch | `PhobosSubmarines_MissileHatch` | 1.5 seconds before her launch is seen; the missile itself |
| S354 | Ballast, from the sea (three, at random) | `PhobosSubmarines_BallastFromTheSea` | As she starts down; she is seen going under |
| S355 | Ballast, aboard | `PhobosSubmarines_BallastAboard` | The same moment, seen from inside; the ballast panel says so |
| S356 | Listening (loop) | `PhobosSubmarines_SonarWatch` | While somebody stands the watch at her sonar station and she is under; they are seen there. **The pick was made for a towed sonar, which is not built** |
| S357 | Slow scan | `PhobosRadio_SlowScan` | A picture comes in; its message |
| S358 | Shortwave (loop) | `PhobosRadio_ShortwaveTuning` | Somebody goes through the bands for fun; they are seen at it |
| S359 | Server room (loop) | `PhobosRadio_ServerRoom` | While a rack runs, not merely while it has power; its inspect pane |
| S360 | Data chirp | `PhobosRadio_DataChirp` | Mail that came as data, at the station that took it; the mail's message |
| S361 | Modem (five, at random) | `PhobosRadio_ModemConnects` | Somebody starts sending a picture as data, or starts on the mail; they are seen at the desk |
| S362 | Fire pump (loop) | `PhobosVehicleSystems_FirePump` | While a fire tank is pumped full; the person and the tank's gauge |

- **For sfx-s7:** venting on the way down has its own key, "Ballast", apart from "Dive", so a diving sound can be added beside it. The plant hum, quiet running
  and the hatch are done.
- **For sfx-s6:** `CompProperties_PhobosRunningHum` gives any machine of ours a hum while it runs, so the desktop needs only its own sound.
- **Cost (read from the code, not measured):** four pieces aboard an open submarine and each server rack are looked at every 250 ticks; everything else plays on an event.

**Night 25's subjects with a home now: offered on the Picks page on 2 Jan 2027**, three tries each. They go in once picked (sfx-s2.2): the weather screen and
barometer (S220, S221), the transformer (S223), the great dish turning and its tape (S224, S225), the tape recorder (S210 to S214), the wallet, camera and dial
(S215, S216, S219), the laptop (S231, S232) and a mooring rope (S238). Of the other picked sounds, 18 subjects wait for features not built, and keep their rows
further down.

### After these (sketches, nothing promised)

- **sfx-s11:** the gate asks each new machine, vehicle and job for a sound or a reason. Only once the list above is short, or it would stop everybody's work.
- **sfx-s12:** the Companion's few sounds, planned in its own record.

## What the L-ATV does, and what we can do

GTek's L-ATV (read 10 Nov 2026 with `query-defs`) has nine SoundDefs: five weapon shots, and four on Vehicle Framework events:

| Event | L-ATV sound |
| --- | --- |
| A pawn gets in | an armoured door |
| A pawn gets out | the same door |
| Ignition on | engine start |
| Ignition off | engine shut-down |
| Ignition on until off (a loop) | heavy engine running |

Vehicle Framework offers 36 events (`Vehicles.VehicleEventDefOf`). The ones worth a sound: ignition on and off, braking, moving off
and stopping, a pawn getting in or out, cargo added or removed, refuelled, out of fuel, deployed and undeployed, damage taken,
repaired, upgrade completed, and the aircraft events. **Every one of these is XML only** (`soundOneShotsOnEvent`,
`soundSustainersOnEvent`). Our set-up, pumping, tipping, drilling, diving and surveying are our own comps, so those need a code hook.

**Today our vehicles inherit only the game's draft blip** on ignition (`DraftOn`, `DraftOff`, from Vehicle Framework's
`BaseVehiclePawn`). The tanker borrows an engine note from Vanilla Vehicles Expanded when that mod is active
(`Mods/VanillaVehiclesExpanded/Patches/Tanker_Sound.xml`), and the drill rig's work borrows the game's own drill (`Interact_Drill`).

## Generic library (shared by design)

| ID | Sound | Used by | Hook | Status |
| --- | --- | --- | --- | --- |
| S1 | Switch click, on and a lower off | Every physical switch on our vehicles | Code | **Shipped** (Framework 0.71.0; the dashboard's switches click too since 0.75.0) |
| S2 | Sonar ping | A submerged hull spotted (Crawler, and the test hull since Vehicles 0.34.0); later the active sonar set (the listening-array session plans to reuse it) | Code | **Shipped** (Vehicles 0.31.0) |
| S3 | Fuel nozzle and glug | Refuelled, on all seven vehicles; the depot bay filling a vehicle | XML (Refueled) | **Shipped** (Framework 0.75.0). One chemfuel nozzle, so one sound |
| S4 | Jump-start kit: clamps on, a short crank | The jump-start job, wherever it is used | Code (job) | **Shipped** (Framework 0.75.0) |
| S5 | Booster pack: clamps on, a soft relay click, a crank | The booster pack | Code (job) | **Shipped** (Framework 0.75.0) |
| S6 | Dashboard warning chime, one soft tone | A red telltale lighting on a vehicle the player owns | Code | **Shipped** (Framework 0.75.0). **Never alarming**: one tone, no repeat |
| S7 | Tyre bursting, then flapping | Tyre breakdown, any vehicle with our systems | Code (schema effect) | **Shipped** (Framework 0.75.0) |
| S8 | Coolant boiling over, steam hiss (loop) | Coolant boiling, any vehicle | Code | **Shipped** (Framework 0.75.0) |
| S9 | Failed start, flat battery: solenoid clicks | Start refused for a flat battery or a dead starter | Code | **Shipped** (Framework 0.75.0); heard only when a start is tried from our dashboard key, not when another mod (Vehicles at Work) starts the engine (found 20 Nov 2026) |
| S10 | Failed start, slow crank that dies: diesel, petrol (two sounds) | Start refused cold or weak, by engine class | Code | **Shipped** (Framework 0.75.0); heard only when a start is tried from our dashboard key, not when another mod (Vehicles at Work) starts the engine (found 20 Nov 2026). Shared because it covers other mods' vehicles too |
| S11 | Engine knocking (loop): diesel, petrol (two sounds) | Oil pressure gone or a worn engine, over the vehicle's own engine | Code | **Shipped** (Framework 0.75.0) |
| S12 | Worn brakes squealing | Stopping with brakes worn | Code | **Shipped** (Framework 0.75.0) |
| S13 | Air compressor charging, governor purge | Vehicles with air brakes, after stops | Code | **Shipped** (Framework 0.75.0) |
| S14 | Oxygen flowing from a regulator (loop) | Bedside oxygen stand, cylinder trolley, field oxygen kit | Code | **Shipped** (Medical 0.13.0). The same regulator and mask in all three |
| S15 | Steam safety valve lifting | Boiler blowing off (Trains of the Rim loadouts) | Code | **Shipped** (Framework 0.75.0) |
| S16 | Battery thermal runaway, venting hiss | Electric vehicles' traction packs | Code | **Shipped** (Framework 0.75.0) |
| S17 | Cargo set down and taken off (soft) | Cargo added or removed, all vehicles | XML | **Owner to decide**: it fires per stack, so it may chatter |

## Our vehicles (each set unique)

Every vehicle replaces the inherited draft blips with its own sounds (`Inherit="False"`, as the L-ATV does). "Door" means one
clip for getting in and out, with two or three takes so a crew boarding does not repeat one sound.

### Bulk tanker (`Phobos_Tanker`; heavy diesel, air brakes)

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| S20 | Engine start: big diesel | XML | Replaces the borrowed Vanilla Vehicles Expanded note; that patch is removed |
| S21 | Engine running (loop): big diesel, laden | XML | |
| S22 | Engine stop | XML | |
| S23 | Cab door | XML | |
| S24 | Air brakes hiss | XML (Braking) | |
| S25 | Out of fuel: sputter and stall | XML | |
| S26 | Hoses coupled and uncoupled | Code (set up, pack up) | |
| S27 | Pump and power take-off running (loop) | Code (Load and Unload modes) | Engine at idle under it |
| S28 | Relief valve venting | Code (tank event) | |
| S29 | Tank leaking (hiss or trickle, by contents) | Code | |
| S30 | Purge: air blowing through the tank (loop) | Code (purge job) | |

### Tipper truck (`Phobos_Tipper`; heavy diesel)

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| S31 | Engine start | XML | Its own diesel, not the tanker's |
| S32 | Engine running (loop) | XML | |
| S33 | Engine stop | XML | |
| S34 | Cab door | XML | |
| S35 | Air brakes hiss | XML (Braking) | |
| S36 | Out of fuel | XML | |
| S37 | Power take-off engaging, then hydraulic rams lifting (loop) | Code (tip) | |
| S38 | Load sliding out: rock body (clatter) | Code | By body upgrade |
| S39 | Load sliding out: bulk body (pour) and the standard body (thuds) | Code | Two sounds |
| S40 | Tailgate swinging and banging shut, body seating | Code (tip done) | |

### Drill rig (`Phobos_DrillRig`; heavy diesel, hydraulic mast)

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| S41 | Engine start | XML | |
| S42 | Engine running (loop) | XML | |
| S43 | Engine stop | XML | |
| S44 | Cab door | XML | |
| S45 | Air brakes hiss | XML (Braking) | |
| S46 | Out of fuel | XML | |
| S47 | Outriggers down, mast raising (hydraulics) | Code (set up) | Packing up plays it lowering, or its own take |
| S48 | Drilling (loop): rotary head, compressor, flushing | Code | Replaces the game's drill |
| S49 | Drilling with the hammer bit (percussive) | Code | By upgrade |
| S50 | Drilling on shore power (electric pack, no engine under it) | Code | By upgrade; the record calls it quieter |
| S51 | A portion dropping down the cuttings chute | Code | |
| S52 | Winding down when the ground is spent | Code | |

### Fossor excavator (`Phobos_Fossor`; tracked diesel, hydraulic arm)

All **shipped** in Vehicles 0.176.0 ([how they are played](../vehicles/vehicle-excavator.md#its-sounds-as-built-24-dec-2026)): the owner's picks of 24 Dec 2026, the coupler's of
23 Dec 2026. The hydraulic pump under its work is S110.

| ID | Sound | Hook | The pick |
| --- | --- | --- | --- |
| S260 | Engine start | XML | `fossor-start` 473 |
| S261 | Engine idling (loop) | XML | `fossor-idle` 471 |
| S262 | Engine working (loop) | XML | `fossor-load` 471 |
| S263 | Engine stop | XML | `fossor-stop` 474 |
| S264 | Cab door | XML | `fossor-door` 471 |
| S265 | Out of fuel | XML | `fossor-sputter` 471 |
| S266 | Bucket digging (loop) | Code (dig) | `fossor-dig` 473 |
| S267 | House turning (loop) | Code (dig) | `fossor-slew` 472 |
| S268 | Ripper (loop) | Code (dig) | `fossor-ripper` 472 |
| S269 | Demolition shear (loop) | Code (dig) | `fossor-shear` 471 |
| S270 | Bucket lifting something loose | Code (gather) | `fossor-bucket-grab` 473 |
| S271 | Rock breaker (loop), three takes | Code (dig) | `n41-breaker` 412, 414 and 411 |
| S272 | Grapple closing | Code (gather) | `n41-grapple` 411 |
| S273 | Quick coupler locking | Code (tool change) | `n41-quick-coupler` 411 |

### Survey truck (`Phobos_SurveyTruck`; light 4x4 diesel)

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| S53 | Engine start | XML | A lighter diesel; it also starts by itself to recharge |
| S54 | Engine running (loop) | XML | |
| S55 | Engine stop | XML | |
| S56 | Door | XML | |
| S57 | Out of fuel | XML | |
| S58 | Sensor boom swinging out and back (hydraulics) | Code (set up) | Matches the boom's 2 s motion |
| S59 | Surveying (loop): console and recorder | Code | The survey job is silent now |
| S60 | Powered array humming (loop) | Code (array load on) | |
| S61 | Long-range dish turning | Code | |
| S62 | A find: one soft tone | Code (find letter) | Never alarming |

### Generator truck (`Phobos_GeneratorSet`; diesel-electric)

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| — | Generator running (loop) | Code | **Shipped** (Vehicles 0.31.0) |
| S63 | Engine start | XML | |
| S64 | Driving (loop): diesel with traction-motor whine | XML | Different from the set-up loop |
| S65 | Engine stop | XML | |
| S66 | Door | XML | |
| S67 | Out of fuel | XML | |
| S68 | Outriggers down, cable reel paying out | Code (set up) | Reeling in on pack up |

### Seabed Crawler (`Phobos_SeabedCrawler`; electric drive under water)

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| — | Spotted ping | Code | **Shipped** (S2) |
| S69 | Power up: contactors closing, motors spinning up | XML | |
| S70 | Underway (loop): motors and propeller | XML | |
| S71 | Power down | XML | |
| S72 | Hatch, with its wheel | XML | |
| S73 | Diving: tanks flooding, vents (15 s) | Code | |
| S74 | Surfacing: blowing tanks (10 s) | Code | Also a forced surfacing |
| S75 | Settling on the bottom: a soft bump, then creaks | Code | Lifting off too |
| S76 | Hull creaking while submerged (very quiet loop) | Code | |
| S77 | Air scrubber fan (loop) | Code | By upgrade |
| S78 | Laboratory at work (quiet loop) | Code | By upgrade, while research runs |
| S79 | Listening array: a contact heard | Code | A soft cue, never a ping (the array gives nothing away) |

### Submarine test hull (`Phobos_SubmarineTestHull`)

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| S80 | Power up, underway, power down, hatch, dive, surface | XML and Code | **Owner to decide:** agent recommends sharing the Crawler's set and the ping, as a test hull of the same technology. Otherwise six unique sounds |

### V-22 Osprey (`Phobos_Osprey`; two turboshafts, proprotors)

**Shipped in D'thorga Vehicles 0.85.0 with Framework 0.169.0** (19 Nov 2026): the owner's picks by question card
(`assets/phobos-vehicles/requests/osprey-night7-picks-record.md`). The idle, working-hard loop and landing are **real recordings** of the
Osprey from public-domain DVIDS videos, each crediting its maker (the owner's rule of 19 Nov 2026 for real machines); the rest are
generated. The engine loops keep one pitch: the recordings carry the proprotors' real rotor beat (20.55 Hz, 411 rpm), which a real
Osprey holds nearly steady.

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| S130 | Engines and proprotors idling (loop) | XML | Four real recordings, fading from one to the next every 24 to 40 seconds (Vehicles 0.212.0: the owner's picks of 1 Jan 2027, in place of USNS Mercy's) |
| S131 | Working hard (loop) | XML | Five real recordings, in the same way: the air show pass and four picked with the idle |
| S132 | Coming in to land (22 and 24 s) | Code | One of two real recordings, in snow and in dust (Vehicles 0.212.0); played as a descent or rolling landing begins on our own flight |
| S133 | Engine start | XML | Generated |
| S134 | Engine shutdown | XML | Generated |
| S135 | Cargo ramp | XML | Generated; as cargo goes in or out |
| S136 | Crew door | XML | Generated; as people board or leave |
| S137 | Fast rope | Code | Generated; at the foot of the lines as each person starts down |
| — | Rescue hoist, forward flight | | None, by the owner's choice: "Not needed amongst all the other sounds" |

### C-27J Spartan (`Phobos_C27J`; two Rolls-Royce AE2100 turboprops, six-bladed propellers)

Candidates only (26 Nov 2026; the owner's card the same day: "Real recordings first"): real recordings of the C-27J from public-domain
DVIDS videos (`assets/phobos-sounds/recordings/c27j.json`), the rest generated (`assets/phobos-sounds/requests/night-17-c27j.json`).
The propellers' blade-pass comb, measured by the agent on those recordings: about 72 Hz at ground idle, about 102 Hz in flight
(roughly 720 and 1,020 rpm for six blades; our inference, not a published figure). **Made and offered (26 Nov 2026)**: the twelve generated
candidates on the processor beside the game, and both sets on D'thorga Companion's Picks page. The measured flags: both crew door tries
clip; both ramp tries carry a 9.5 kHz whine; both flyovers turn at about 77 to 80 Hz against the real 102 Hz; the start and stop are
clean but for one try's strong highs. The export refuses a clip or a whine, so a flagged pick is fixed or made again.

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| S153 | Engines idling (loop) | XML | **Shipped** (Vehicles 0.127.0): the owner's pick, a real recording (DVIDS 130803), a 9.5 kHz tone notched out |
| S154 | Engines under take-off power (loop) | XML | **Shipped** (Vehicles 0.127.0; a new pick in 0.175.1): the owner's pick of 23 Dec 2026, generated (`lora1-c27j-load`, try 1), made with the aircraft sound LoRA ([its record](sound-lora-pilot.md)); the recordings' take-off cuts were rejected ("too much empty space") |
| S155 | In the air, heard from the ground | Code | **Shipped** (Vehicles 0.129.0, Framework 0.331.0's aloftSound): the owner's picks played in turn, each whole with a crossfade: a real Doppler pass (DVIDS 140398) and, since Vehicles 0.175.1, three generated ones (`lora1-c27j-flyover`, tries 1 to 3) made with the aircraft sound LoRA ([its record](sound-lora-pilot.md)) |
| S156 | Landing: roll-out and reverse pitch | Code | **Shipped** (Vehicles 0.127.0): the owner's pick, a real recording (DVIDS 130803) |
| S157 | Engine start | XML | **Shipped** (Vehicles 0.127.0; a new pick in 0.175.1): generated (`lora1-c27j-start`, try 3), made with the aircraft sound LoRA ([its record](sound-lora-pilot.md)) |
| S158 | Engine stop | XML | **Shipped** (Vehicles 0.127.0): generated, try 172 |
| S159 | Cargo ramp | XML | **Shipped** (Vehicles 0.127.0): generated, try 172, as cargo goes in or out |
| S160 | Crew door | XML | **Shipped** (Vehicles 0.127.0): generated, try 171, as people board or leave |
| S161 | Taxiing (loop) | Code | **Shipped** (Vehicles 0.129.0, Framework 0.331.0's taxiSound): the owner's pick, a real recording (DVIDS 130803), in place of the engine loops while it moves on the ground |
| S162 | Inside the cabin in flight (loop) | Code | **Shipped** (Vehicles 0.129.0, Framework 0.331.0's cabinSound): the owner's pick, a real recording (DVIDS 140398), on the camera while the player follows it on the world map |

### AC-130U Spooky II (`Phobos_AC130U`; four T56 turboprops, four-bladed propellers)

**Shipped in D'thorga Vehicles 0.212.0**: the owner's picks of 1 Jan 2027, all real recordings (`assets/phobos-sounds/recordings/ac130u.json`:
a real AC-130U, and a C-130H with the same engines and propellers). The propellers beat at 66 to 68 Hz in them, so no pitch is mapped. Where
several were picked, each loops for 24 to 40 seconds and fades into another over two, which the game does at equal power. Engine stop, ramp
and doors are the C-27J's.

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| S274 | Engines idling (loop) | XML | Four recordings |
| S275 | Engines at take-off power (loop) | XML | Her own take-off run, heard from the flight deck |
| S276 | Taxiing (loop) | XML | A C-130H taxiing past |
| S277 | In flight (loop) | XML | Three recordings made aboard; heard from the ground, and in the cabin from the world map (agent's choice) |
| S278 | Engine start | XML | One propeller turning from standstill |
| S279 | 105 mm side gun | XML | Two recordings of an M119 howitzer, one at random; dry. 3 dB over the game's mortar (agent's choice) |
| S280 | 40 mm side gun | XML | **Not built**: the first cuts were refused as too short; five new ones, 1.5 to 3.7 s, wait on the Picks page |
| S281 | 25 mm side gun | XML | **Not built**: as S280; six whole bursts built from real single shots, 2.9 to 5.5 s. The four without a long echo can play shot by shot (`maxVoices` 12, so a shot rings for 0.4 s before the game cuts it); the two with one need one sound for the whole burst, a small Framework change |

### Thane tractors (`Phobos_TractorT60Standard` and `T60F`, `T130Standard` and `T130RC`, the T400 to come; D'thorga Farming)

**In D'thorga Farming's batch two** (20 Nov 2026): the owner's picks by question card from the
listening page (`assets/phobos-sounds/recordings/tractors.json`, its `picked`). **Real recordings** of farm tractors (CC0 and plain CC BY,
the owner's choice), the T400's **built** from the medium ones, lowered and layered (a simplification, the owner's choice), and
**generated** starts for the T130 and T400, as no medium recording had one. Both models of a size share a set: the same engine.
Records: `docs/development/archive/farming-tractor-recordings.md`.

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| S138 | T60: engine start, idling, working, stop | XML (extension and ignition events) | Real: a Massey start (repaired: declipped), a close idle, a Valmet working a harrow (Yle archive, CC BY 4.0), the Massey stop |
| S139 | T130: engine start, idling, working, stop | XML | Start generated; real: a modern tractor's idle, a Renault working, a Case IH CX90's stop (Soundholder, CC BY 3.0) |
| S140 | T400: engine start, idling, working, stop | XML (when its Defs are built) | Start generated; the rest built from the medium recordings, lowered and layered |
| S141 | Tractor doors, brakes, out of fuel; the linkage lifting; implements working the ground | Not yet | Two ploughing recordings and a hydraulic lift were found (CC BY 4.0, CC0) |

## Vehicle stations (D'thorga Framework)

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| S81 | Tuning rig at work (loop): analyser, air tools | Code | The parts bench keeps the game's machining |
| S82 | Depot bay pump running (loop) | Code | Its nozzle is S3 |

## Medical (D'thorga Medical; each machine and device its own)

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| — | Oxygen concentrator hum | XML | **Shipped** (Medical 0.12.0) |
| S83 | Ventilator: bellows breathing (loop) | Code (while ventilating) | Not merely powered: only with a patient |
| S84 | Nebuliser: compressor and mist (loop) | Code (while treating) | |
| S85 | Anaesthesia machine: soft bellows (loop) | Code (during surgery) | |
| S86 | Burn unit bed: air-cell blower (loop) | XML (powered) | |
| S87 | Hyperbaric chamber: door sealing, pressurising, then a hum | Code | |
| S88 | Oxygen electrolyser: bubbling and a transformer hum (loop) | XML (powered) | |
| S89 | Liquid oxygen store: cooler cycling (loop) | XML (powered) | |
| S90 | Liquid oxygen boiling off, venting | Code (unpowered) | |
| S91 | Safety shower drenching (loop) | Code (rinse) | |
| S92 | Rinsing a patient: a bucket poured | Code | |
| S93 | Steriliser: burner and steam | Skipped for now (owner, 11 Nov 2026) | It never ticks, so it has no working moment yet |
| S94 | Manual resuscitator: bag squeezed, steady rhythm (loop) | Code (device job) | |
| S95 | Intubation: laryngoscope click, tube | Code (device job) | |
| S96 | Fluids kit: bag hung, line primed | Code (device job) | |
| S97 | Needle decompression: a short hiss of air | Code (device job) | |
| S98 | Field oxygen kit: cylinder valve cracked | Code (device job) | Then S14 |
| S99 | Gas alarm | Code (once as a warning starts) | **A soft tone** (owner, 11 Nov 2026) |
| S100 | Coughing and wheezing (smoke, airway burns, airways stung by caustic gas) | Code (a condition's comp) | **Wanted, never doubled with another mod's** (owner, 11 Nov 2026): a setting, and it stands down by itself |

The device sounds share one small hook: a sound field on the device's Def that `JobDriver_PhobosUseDevice` plays, so each device
stays its own sound with no new code per device.

## Other mods of ours

| ID | Sound | Mod | Hook | Note |
| --- | --- | --- | --- | --- |
| S101 | Water running into bottles (short) | Water Tap | Code (a fill) | |
| S102 | Base station: squelch and static (loop) | Radio | Code (while a station is in use) | **Built: Radio 0.16.0** (the owner's pick, 25 Nov 2026, try 131), while a station is in use |
| S103 | Hand-held: squelch tail and key-up | Radio | Code | **Built: Radio 0.16.0** (try 131), as the Radio button is pressed (agent's choice of when); the recording library with VK3PKT could still replace it |
| S147 | Linear amplifier: its relay clacking in and out | Radio (0.5.0) | Code (as its station starts and stops sending) | **Built: Radio 0.16.0** (try 131; 132 was clipped), as the amplifier starts and stops sending |
| S148 | Linear amplifier: its cooling fan under load (loop) | Radio (0.5.0) | Code (while sending) | **Built: Radio 0.16.0** (try 132, its loop joined where the dip was least), while sending |
| S149 | Radio terminal: its computer running (loop) | Radio (0.5.0) | Code (while powered) | **Built: Radio 0.16.0** (try 131 by the owner's card: their pick, 132, looped at only 2.8 s), the power comp's own powered sound |
| S163 | Hand-held: a gentle squelch as a pawn engages the radio | Radio | Code | **Built: Radio 0.30.0** (try 201, the owner's pick of 27 Nov 2026), as a hand-held comes into touch with a station (the owner's card: "Coming into touch"), at most once in about two in-game hours per radio; the hand-held Defs' engageSound. May stand beside S103, which stays on the Radio button |
| S164 | Vehicle radio: a gentle squelch from the cab speaker as it engages | Radio | Code | **Built: Radio 0.34.1** (`n16-squelch-mobile` try 204, the owner's pick of 27 Nov 2026), the vehicle control radio's engageSound, as the vehicle comes into touch |
| S165 | Base station: a gentle squelch from the desk speaker as a call starts | Radio | Code | **Built: Radio 0.34.1** (`n16-squelch-station-low` try 203d12, an octave down, the owner's pick of 27 Nov 2026), the base station's engageSound, once as it comes into use; the radio terminal has none (agent's choice) |
| S166 | Repeater or relay post: courtesy tone and squelch tail | Radio | Code (as a call is passed on) | **Built: Radio 0.30.0** (try 202), at a repeater station on its map as a call starts passing through it (the owner's card) |
| S167 | Control link locking on: a short data burble | Radio | Code (remote vehicle or turret takes its link) | **Built: Framework 0.338.0** (try 201), as a vehicle driven from afar takes its link |
| S168 | Control link lost: data tones stuttering into static | Radio | Code (a remote vehicle loses its link) | **Built: Framework 0.338.0** (try 202, a 7 kHz whine notched out), as it loses its link |
| S169 | Channel knob: detented clicks | Radio | Code (a radio or relay changes channel) | **Built: Radio 0.30.0** (try 202), when a station moves one of its radios to another channel (the owner's card) |
| S170 | Coax connector screwed home | Radio | Code (fitting a radio kit, running coax) | **Built: Radio 0.30.0** (try 201, a 12 kHz whine notched out), as each coax run is finished and as a radio kit is fitted (the owner's card: both) |
| S171 | Remote turret traversing (loop) | Radio | Code (while it turns under radio control) | **Not wanted** (owner, 27 Nov 2026: "Turrets in the game don't make sound when rotating anyway"); both tries turned down |

D'thorga Factory Additions' fabrication bay and processes already use Vanilla Furniture Expanded - Factory's own sounds, which suit
them, and D'thorga Patches adds nothing of its own to hear.

## Vehicle systems on other mods' vehicles

Our loadouts give other mods' vehicles our systems, so the **generic** sounds (S6 to S16) reach them. Their engines, doors and
weapons stay their authors' own: we never replace another mod's vehicle sounds.

## Sling loads

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| S128 | A cargo hook latching onto a sling load | Code (the hook-up, CompPhobosSling) | **In, Framework 0.101.0 (12 Nov 2026)**: made on the processor at the owner's word, the **agent's provisional pick** (take 51 of four; 53 and 54 clipped; cut to its first clack). **Owner, 16 Nov 2026: make a fresh set** (`requests/sling-latch-2.json`, two new wordings): eight takes at full steps were all clipped roars and are rejected (r2a, r2b; sound-generation.md); eight on the distilled model are clean (r2c 81 to 84, r2d 91 to 94). **The owner picked r2d-94** (16 Nov 2026), shipped whole in Framework 0.114.4 (trimmed only at the silence after 2.36 s), replacing take 51. `PhobosVehicleSystems_HookLatch` |

## The fertiliser works (D'thorga Chemistry)

Picked by the owner on the Picks page, 4 Dec 2026, from `assets/phobos-sounds/requests/night-22-chemistry-sounds.json` (three tries each).
**All are exported and wired** (Framework 0.435.0; [when each is heard](../archive/building-systems.md#what-a-machine-sounds-like)), not yet heard in the game. Each is the try the owner picked; the last column says
what was done about what had been measured on it.

| ID | Sound | Picked | Measured on the pick, and what was done |
| --- | --- | --- | --- |
| S172 | Lime kiln burning (loop) | Try 223 | The loop's level changes 8.5 dB and dips 3.9 dB at its repeat; the export's own span joins cleanly |
| S173 | Hydrogen cell splitting water (loop) | Try 221 | |
| S174 | Air separator filling its beds (loop) | Try 223 | |
| S175 | Air separator's towers changing over | Try 223 | A narrow tone near 4 kHz, 13 dB above the sound round it; left in |
| S176 | Ammonia converter sending its gas round (loop) | Try 223 | The loop's level changes 6.4 dB and dips 5.2 dB at its repeat. The recording swells by a decibel a second: levelled, and cut to 0.5 to 9.4 s |
| S177 | Urea works at work (loop) | Try 222 | Sharp attacks, 23 dB above its loudness |
| S178 | Finished urea falling into its bin | Try 223 | Sharp attacks, 23 dB above its loudness |
| S179 | Limestone fed into the kiln by hand | Try 223 | Sharp attacks, 24 dB above its loudness |
| S180 | Quicklime drawn from the kiln by hand | Try 221 | Strong highs |
| S181 | Somebody lighting the kiln's fire | Try 221 | |
| S182 | Gas valve opened or closed | Try 223 | |
| S183 | Gas let out on purpose, or by a relief valve | Try 222 | Strong highs and a narrow tone near 12.5 kHz, 14 dB above the sound round it; taken out with a low pass |
| S184 | Machine leaking gas from a worn part (loop) | Try 222 | Strong highs; the loop is 3.9 s |
| S185 | Gas holder's bell moving, now and then | Try 223 | A narrow tone near 10.5 kHz, 15 dB above the sound round it, taken out with a low pass; sharp attacks |
| S186 | Works machine breaking down or cutting out | Try 223 | |

## The over-the-horizon radar (D'thorga Radio Framework)

| ID | Sound | Hook | Note |
| --- | --- | --- | --- |
| S247 | The warning receiver's tone: a guided missile launched at the player's own aircraft | Code (`LaunchWarning`, D'thorga Framework 0.502.0), on the camera | **In, not yet heard in the game.** Made by arithmetic with `assets/phobos-sounds/make_missile_warning.py` (soft pulses of a 1,150 Hz tone, ten a second for 1.5 s; the agent's shape, for the owner to revise), level with the game's TinyBell. Listed here beside the radar's own made sound; it is D'thorga Framework's (aircraft-countermeasures.md ACM7) |
| S187 | The radar heard on HF: twelve falling sweeps a second, as a receiver has them | Code (`RadarNoise.Calling`, as a spoilt HF call begins) and the HF bands tab's **Listen** button | **In, Radio 0.202.0, not yet heard in the game.** The owner chose a made sound modelled on their own recording (4 Dec 2026); the shape is the agent's. Made by arithmetic with `assets/phobos-sounds/make_radar_sweeps.py`; nothing of the recording is in it. Words stand over the caller, and the tab draws it |

## Planned, not built (sounds wait for the feature)

| ID | Sound | For | Source |
| --- | --- | --- | --- |
| S110 | Hydraulic pump, and a line leaking | **Shipped** (5 Dec 2026): all three of night 24's tries (241 to 243, the owner's "a mix of all three"), played in turn as `PhobosVehicles_HydraulicPump`, quietly under every hydraulic job (the owner's answer on the Decisions page): the tipper's rams, the drill rig's drilling and mast, the survey truck's boom. A leaking line has no sound yet. Night 12's two whines were turned down (23 Nov 2026) | vehicle-crosslinks-round-two.md T1 |
| S111 | Drive belt squeal, then a snap | **Shipped, Framework 0.270.0**: try 122, the owner's pick of 23 Nov 2026, as `BeltSnap.ogg`, played when a turning belt snaps | round two T2 |
| S112 | Clutch slipping | **Shipped, Framework 0.270.0**: try 121, the owner's pick of 23 Nov 2026, as `ClutchSlip.ogg`, exported with the owner's override of the exporter's whine flag (the squeal is the clutch's own); played as a vehicle with a clutch worn to slipping pulls away | round two |
| S113 | Exhaust brake | **Shipped, Framework 0.270.0**: try 121, the owner's pick of 23 Nov 2026, as `ExhaustBrake.ogg`, played as a running engine with the fitting stops | round two |
| S114 | Turbo rush (loop over the engine) | **Shipped, the next Framework release**: try 243 of night 24, the owner's pick of 5 Dec 2026, a soft rush of air while the turbo is on boost (`PhobosVehicleSystems_TurboRush`). Night 12's two whistles (both with a seam dip) were turned down (23 Nov 2026) | vehicle-tuning-and-upgrades.md |
| S115 | Inspection pit and hoist | **Shipped, Framework 0.270.0**: try 122, the owner's pick of 23 Nov 2026, as `VehicleHoist.ogg`, played as work starts on a vehicle at a dyno bay | round two S1 to S4 |
| S116 | Active sonar ping | Sonar set | vehicle-seabed-crawler.md; may reuse S2 |
| S117 | Manipulator arm servo, a grab | Manipulator arm | vehicle-seabed-crawler.md |
| S118 | Oxygen candle lit, chemical hiss | Oxygen candles | vehicle-seabed-crawler.md |
| S119 | Radar mast raising, radar turning | Radar mast | vehicle-seabed-crawler.md |
| S120 | Seabed drill | Seabed drill | vehicle-seabed-crawler.md |
| S121 | Compact reactor hum | Compact reactor | vehicle-seabed-crawler.md |
| S122 | Torpedo launched; a hostile boat heard | Torpedoes, enemy submarines | submarine-framework.md |
| S123 | Gas turbine hung start and hot start | **Shipped for the hot start, Framework 0.270.0**: try 121, the owner's pick of 23 Nov 2026, as `TurbineHotStart.ogg`, played when a weak battery lights a turbine hot. A hung start (refused, nothing lights) stays silent | vehicle-turbine-design.md |
| S124 | Extractor fan, fume hood | Ventilation (deferred) | ventilation-and-hydrogen.md |
| S125 | Hydrogen detector | Deferred by the owner | ventilation-and-hydrogen.md; same question as S99 |
| S126 | Each new utility vehicle (excavator, bulldozer, crane, recovery truck, flatbed winch, ambulance without a siren, and more) | Sketched in the catalogue | utility-vehicles-design.md: a unique set each, as above, when built |
| S129 | The bowsers' pump (numbered S128 until 16 Nov 2026, which the hook latch already held; a small trailer pump, its own, not the Ullage's power take-off), and legs going down on a trailer | **In, Vehicles 0.59.0 (17 Nov 2026)**: the owner's picks, bowser-pump-41 (the Pintle trailers' pump, `PhobosVehicles_BowserPump`) and trailer-legs-43 (`PhobosVehicles_TrailerLegs`, every trailer of ours). With them, the field kitchen's and shower trailer's own: range burner 42 (low, under the game's frying: the owner's note), kettle lid 42, tent pitch 42, water heater 41; the cold box silent (owner's choice). `assets/phobos-sounds/exports.json` | vehicle-trailers.md, Q3 and Q4; their hoses, relief valve, leak and purge share the tanker's, being the same things |
| S142 | Vehicle extinguisher in use (it plays the game's `Interact_BeatFire` now) | Fire fighting (Framework 0.241.0) | **Shipped, Framework 0.253.0**: try 82, the owner's pick of 23 Nov 2026 on the Companion's Picks page, as `Extinguisher.ogg` |
| S143 | Automatic suppression going off in the engine bay | Fire fighting (Framework 0.241.0) | **Shipped, Framework 0.253.0**: try 83, the owner's pick of 23 Nov 2026 on the Companion's Picks page, as `SuppressionDischarge.ogg` |
| S144 | Purge the tank: a hose into a hollow tank, then a gurgling drain | Purge the tank (Framework 0.242.0) | **Shipped, Framework 0.253.0**: try 81, the owner's pick of 23 Nov 2026 on the Companion's Picks page, as `TankPurge.ogg` |
| S145 | Windows down: a hand-crank winder | Hotboxing's windows switch (Framework 0.233.0) | **Shipped, Framework 0.253.0**: try 83, the owner's pick of 23 Nov 2026 on the Companion's Picks page, as `WindowsDown.ogg` |
| S146 | Vehicle glass cracking: a stone chip on a windscreen | Vehicle glass (Vehicles 0.106.0) | **Shipped, Framework 0.253.0**: try 82, the owner's pick of 23 Nov 2026 on the Companion's Picks page, as `GlassCrack.ogg` |
| S150 | A parachute canopy opening overhead | Airdrops (Framework 0.306.0) | Shipped: the owner's pick, try 151 of `night-15-airdrop.json`, beside Metal_Drop -6 dB |
| S151 | A cargo bundle landing | Airdrops (Framework 0.306.0) | Shipped: the owner's pick, try 152, beside Metal_Drop -3 dB |
| S152 | A vehicle's drop platform landing | Airdrops (Framework 0.306.0) | Shipped: the owner's pick, try 152, level with Metal_Drop |
| S127 | Radio phases 2 to 4 (HF static crashes, dish rotator, direction finding, moonbounce) | Back burner | radio-framework-design.md |
| S248 | Wood chipper running (loop) | The colony gazette's chipper, GZ22 (D'thorga Farming 0.14.0) | **Shipped, Farming 0.14.0**: try 248, the owner's pick of 12 Dec 2026 on the Companion's Picks page, as `WoodChipper/Running.ogg`, 4 dB over the chemfuel generator as the tractors' working engines; played while it works, by hand or by its feed rollers. colony-gazette.md |
| S249 | Wood chipper taking a log: the bite and the chips thrown out | GZ22 (Farming 0.14.0) | **Shipped, Farming 0.14.0**: try 250, the owner's pick of 12 Dec 2026 on the Companion's Picks page, as `WoodChipper/Bite.ogg`, 2 dB over the chemfuel generator; every second and a half of work, its pitch varied a little. colony-gazette.md |
| S250 | Pulp vat grinding wet chips | GZ23 (D'thorga Farming 0.15.0) | **Shipped, Farming 0.15.1**: the owner's pick, try 251 of three (Picks page, 12 Dec 2026), as `PulpVat/Beating.ogg`, at the game's smithing level; it has a quiet gap, so it plays whole and again while the vat is worked rather than as a loop. colony-gazette.md |
| S251 | Pulp beaten by hand at a crafting spot | GZ22a (D'thorga Framework 0.619.0) | **Shipped, Framework 0.619.1**: the owner's pick, try 253 of three (Picks page, 12 Dec 2026), as `Paper/PulpByHand.ogg`, 2 dB under the game's smithing; played whole and again while the bill is worked. colony-gazette.md |
| S252 | Paper press screwed down, water running out | GZ24 (Radio Framework 0.404.0) | **Shipped, Radio Framework 0.404.0**: the owner's pick, try 252 of three (Picks page, 12 Dec 2026), as `Paper/PressScrew.ogg`, 3 dB under the game's smithing; played whole and again while the bill is worked. colony-gazette.md |
| S253 | Typewriter: keys, bell and carriage return | GZ18 (Radio Framework 0.405.0) | **Shipped, the owner's pick, Radio Framework 0.405.1**: try 263 of three (the Picks page, 12 Dec 2026), in place of the stand-in 262 of 0.405.0, as `Gazette/Typewriter.ogg`, 4 dB under the game's smithing; played whole and again while an issue is typed |
| S254 | Stencil duplicator cranked by hand | GZ19 (Radio Framework 0.406.0) | **Shipped, the owner's pick, Radio Framework 0.406.1**: try 272 of three (the Picks page, 12 Dec 2026), in place of the stand-in 271 of 0.406.0, as `Gazette/Duplicator.ogg`, 3 dB under the game's smithing; played whole and again while a batch prints, by hand or by its motor. colony-gazette.md |
| S255 | Rotary press running | GZ20 (Radio Framework 0.406.0) | **Shipped, the owner's pick, Radio Framework 0.406.1**: try 273 of three (the Picks page, 12 Dec 2026), in place of the stand-in 271 of 0.406.0, as `Gazette/Press.ogg`, at the game's smithing level; played whole and again while a run prints. colony-gazette.md |
| S256 | A newspaper's pages turned | GZ7 (Radio Framework 0.405.0) | **Shipped, the owner's pick, Radio Framework 0.405.0**: try 263 of three (the Picks page, 12 Dec 2026), the agent's stand-in already, as `Gazette/PagesTurned.ogg`, 8 dB under the game's smithing; played once as a colonist opens a copy |
| S257 | A kerosene still boiling chemfuel | FD1 (Chemistry 0.3.0) | **Shipped, the agent's stand-in, Chemistry 0.3.0**: try 281 of three, picked overnight by its measurements (the only one with no gap or sharp attack at its loop), as `Chemistry/KeroseneStill.ogg`, 6 dB under the game's chemfuel generator; offered on the Picks page for the owner's pick. fractional-distillation.md |
| S258 | A cryogenic air plant's compressor and turbine | FD2 (Chemistry 0.3.0) | **Shipped, the agent's stand-in, Chemistry 0.3.0**: try 283 of three, picked overnight (no flags, the closest loop), as `Chemistry/CryogenicAirPlant.ogg`, 3 dB under the game's chemfuel generator; offered on the Picks page for the owner's pick. fractional-distillation.md |
| S259 | A crude column's furnace and boiling column | FD4 (Chemistry 0.4.0) | **Shipped, the agent's stand-in, Chemistry 0.4.0**: try 292 of three (no flags, the closest loop; 293 flagged for its loop's bump), as `Chemistry/CrudeColumn.ogg`, 3 dB under the game's chemfuel generator; offered on the Picks page for the owner's pick. fractional-distillation.md |

## Made ahead of their features (night 25, 5 Dec 2026)

Three tries each, asked for in `assets/phobos-sounds/requests/night-25-sounds-ahead.json` on the owner's word: "look into the design notes for a few slices ahead on
everything". **Candidates only.** Nothing is wired. Sixteen whose feature is built were offered on the Picks page on 2 Jan 2027 (slice sfx-s2); for the rest, a session that
builds a feature offers its sounds then, with `sound_review.py --offer`, and not before.

| ID | Sound | Request | For |
| --- | --- | --- | --- |
| S210 | a tape put into the recorder | `n25-tape-put-in` | radio-care-mail.md CL18 |
| S211 | play or record pressed | `n25-tape-play` | radio-care-mail.md CL18 |
| S212 | the recorder running (loop) | `n25-tape-running` | radio-care-mail.md CL18 |
| S213 | the tape runs out | `n25-tape-ends` | radio-care-mail.md CL18 |
| S214 | winding back | `n25-tape-rewind` | radio-care-mail.md CL18 |
| S215 | the wallet opened | `n25-tape-wallet` | radio-care-mail.md CL12 |
| S216 | the camera filming (loop) | `n25-camera-running` | radio-care-mail.md CL19 |
| S217 | the studio closed for a show | `n25-studio-door` | radio-broadcast-station.md BR2 |
| S218 | a record put on | `n25-record-needle` | radio-broadcast-station.md BR13 |
| S219 | turning the dial of a receiver | `n25-dial-tuning` | radio-everyday-and-radar.md RE1, RE2 |
| S220 | the weather screen read (built, silent today) | `n25-screen-door` | weather-station.md WX3, WX4 |
| S221 | the glass tapped (built, silent today) | `n25-barometer-tap` | weather-station.md WX2 |
| S222 | a balloon filled | `n25-balloon-filling` | weather-station.md WX5 |
| S223 | the line transformer at work (loop; built, silent today) | `n25-transformer-hum` | power-lines |
| S224 | the great dish turning (loop; built, silent today) | `n25-dish-turning` | radio-huge-telescopes.md |
| S225 | a tape worked out at a bench (loop; built, silent today) | `n25-telescope-tape` | radio-huge-telescopes.md |
| S226 | the recorder (loop) | `n25-drum-pens` | ground-listening.md GL2 |
| S227 | something is heard | `n25-pens-jump` | ground-listening.md GL2 |
| S228 | insects digging, as a geophone hears them (loop) | `n25-digging-below` | ground-listening.md GL5 |
| S229 | a charge goes off underground | `n25-charge-below` | ground-listening.md GL8 |
| S230 | the hammer on its plate | `n25-hammer-plate` | ground-listening.md GL13 |
| S231 | writing on the laptop (loop) | `n25-laptop-keys` | radio-pocket-computers.md PT1, PT2 |
| S232 | opened | `n25-laptop-lid` | radio-pocket-computers.md PT1 |
| S233 | a message comes | `n25-terminal-buzz` | radio-pocket-computers.md PT6 |
| S234 | the large workboat idling (loop) | `n25-workboat-idle` | working-boats.md WB34 |
| S235 | the large workboat working hard (loop) | `n25-workboat-load` | working-boats.md WB34 |
| S236 | a ship announces herself | `n25-workboat-horn` | working-boats.md WB34, WB33 |
| S237 | a boat moored (loop) | `n25-boat-moored` | working-boats.md WB16 |
| S238 | made fast | `n25-mooring-rope` | working-boats.md WB16 |
| S239 | the anchor let go | `n25-anchor-chain` | working-boats.md WB39 |
| S240 | the pumps holding (loop) | `n25-bilge-pump` | working-boats.md WB40 |
| S241 | the lighthouse in fog | `n25-foghorn` | working-boats.md WB20 |
| S242 | a buoy (loop) | `n25-bell-buoy` | working-boats.md WB21 |
| S243 | the grain mill (loop) | `n25-millstones` | farming-production.md FP5 |
| S244 | the oil press (loop) | `n25-oil-press` | farming-production.md FP6 |
| S245 | the windmill (loop) | `n25-windmill-sails` | farming-production.md FP11 |
| S246 | the soap kettle (loop) | `n25-soap-kettle` | farming-production.md FP10 |

## Speculative sounds (night 41, 21 Dec 2026)

88 subjects, four tries each, asked for in `assets/phobos-sounds/requests/night-41-speculative-sounds.json` on the owner's word: "feel free to make a bunch of
sounds for things that can be considered spurious but might end up working well". **Candidates only, for no planned feature**: the ideas are the agent's.
Each request is named `n41-` and the name below. A session that finds a use for one gives it an S-number then, and offers it with `sound_review.py --offer`.
All 352 were made in 25 minutes. **212 have none of the faults the export refuses** (a clip, a whine, a gap, a seam dip, near silence), and 71 of the 88
subjects have at least one such try. Most of the other 17 are loops that fade or dip, which the export can often mend. Nobody has listened yet.

**Offered on the Picks page (22 Dec 2026; owner: "Offer the best speculative sounds on the Picks page")**: 34 subjects, 83 tries. The agent's rule for
"best": 31 subjects with a try that carries no flag at all, those tries only, and three dragon sounds (`glide-hop`, `claws-on-stone`, `hoard-shift`) whose flags
are advisory. **A pick here ships nothing by itself**: record it in `assets/phobos-sounds/picks.json`, settle it, and export it only when something uses it.

**The owner's picks (23 Dec 2026):** 31 of the 34 have a pick, in `assets/phobos-sounds/picks.json`, each with the owner's words where they left any. Thirteen of
the picked tries went in on 2 Jan 2027 (S347 to S362).

| Sound | What the owner asked | What follows |
| --- | --- | --- |
| `quiet-running` | Both tries as alternates | 411 and 414 are both picked |
| `infusion-pump` | "Just heavily soften the volume" | Levelled far quieter at export |
| `steam-whistle` | "It might need a volume boost?" | Levelled louder at export |
| `ballast-vent` | None: too metallic, "like they're in a bathtub" | Asked for again |
| `launch-far` | None: "DEEPER reverb? More thunderous?" | Asked for again |
| `modem` | None: too harsh in the high frequencies | Asked for again |

The three asked for again have two wordings each, four tries a wording: `assets/phobos-sounds/requests/night-44-sounds-again.json`, made on
24 Dec 2026. Night 41's words asked every sound to be "dry and clean", which forbids the very reverb the launch needed.

**The owner's picks of night 44 (24 Dec 2026)**: all six wordings have a pick, in `assets/phobos-sounds/picks.json`. Where several tries are named, every one ships,
in that order. **All of them went in on 2 Jan 2027** (S350, S354, S355, S361).

| Sound | Picked | Mind at export |
| --- | --- | --- |
| `n44-ballast-vent-sea` | 441, 442, 443 | |
| `n44-ballast-vent-low` | 441 (443 liked next, not shipped) | Both are clipped, which the export refuses: mend the peaks or make it again |
| `n44-launch-far-thunder` | 442, 441 | 442's peaks stand 21 dB above its loudness, which can startle |
| `n44-launch-far-valley` | 443, 442 | |
| `n44-modem-muffled` | 441, 443 | |
| `n44-modem-warm` | 443, 444, 442 | 443 has a narrow tone near 16 kHz, which the export refuses: low-pass it |

| Group | Sounds |
| --- | --- |
| submarine | `ballast-vent`, `ballast-blow`, `reactor-hum` (loop), `steam-turbine` (loop), `quiet-running` (loop), `hatch-wheel`, `periscope`, `torpedo-door`, `missile-hatch`, `towed-array` (loop), `dry-dock-flood` (loop), `ice-scrape` |
| launch | `silo-door`, `silo-hum` (loop), `key-turn`, `guard-cover`, `gyros-spin-up`, `umbilical-drop`, `launch-far`, `launch-below`, `booster-return`, `fuel-loading` (loop) |
| fossor | `quick-coupler`, `demolition-shear`, `grapple`, `ripper` (loop), `bucket-scrape`, `breaker` (loop), `tracks-on-gravel` (loop), `slew` |
| low-loader | `ramps-down`, `chain-ratchet`, `winch-load` (loop) |
| industry | `sawmill` (loop), `foundry-pour`, `loom` (loop), `bottling` (loop), `jaw-crusher` (loop), `mine-lift` (loop), `steam-hammer`, `paper-machine` (loop), `glass-furnace` (loop), `conveyor` (loop) |
| pipes | `valve-wheel`, `pipe-flow` (loop), `water-hammer`, `tank-filling` (loop), `tank-burning` (loop), `foam-cannon` (loop), `fire-pump` (loop) |
| radio | `morse-straight`, `morse-bug`, `teleprinter` (loop), `sstv`, `meteor-ping`, `shortwave-drift` (loop), `hydrogen-line` (loop), `antenna-wind` (loop), `rotator` (loop) |
| computers | `server-room` (loop), `disk-seek`, `tape-library`, `dot-matrix` (loop), `modem`, `data-chirp` |
| medical | `centrifuge`, `defibrillator-charge`, `infusion-pump` (loop), `scanner` (loop) |
| farming | `grain-auger` (loop), `baler` (loop), `irrigation-gun` (loop), `polytunnel-rain` (loop), `milking` (loop) |
| boats | `sail-luff` (loop), `hull-slap` (loop), `ships-bell`, `steam-whistle` |
| weather | `rain-tin-roof` (loop), `hail`, `dust-storm` (loop), `far-thunder` |
| dragon | `wing-beats` (loop), `glide-hop`, `contented-rumble` (loop), `claws-on-stone`, `hoard-shift`, `settling-down` |

## Order of work (agent's proposal)

1. **XML only, our vehicles' voices:** engines, doors, brakes, out of fuel and the shared nozzle for all seven (S3, S20 to S25,
   S31 to S36, S41 to S46, S53 to S57, S63 to S67, S69 to S72), plus the dashboard click gap and the test hull's ping. About 35
   sounds, no new code. The biggest change a player hears.
2. **Our vehicles at work:** set-up, pumping, tipping, drilling, surveying, diving (S26 to S30, S37 to S40, S47 to S52, S58 to S62,
   S68, S73 to S79). One shared hook design (a set-up sound and a work loop on our comps), coordinated with the session working on
   the rig, tipper and survey truck. Since Framework 0.73.0 their work runs at a hydraulic pace (`CompPhobosRigWork.WorkPace`; the
   tipper's rate times `CompPhobosVehicleSystems.HydraulicSupply`) and stops on `HydraulicRefusal()`: a work loop starts and ends with
   that, and S110's pump runs under that work (the owner's answer of 5 Dec 2026, rather than on a stalled lift). The tuning rig's S81 goes on the new Diagnose job
   (`JobDriver_PhobosDiagnose`), and S115 on the inspection pit, both also new in 0.73.0.
3. **Medical machines and devices** (S83 to S98), with the one device hook.
4. **Generic vehicle systems** (S4 to S16), and the stations (S81, S82).
5. **Planned features** take their sounds as they are built (S110 onwards).

## Shipped from the generic library (10 Nov 2026; Framework 0.75.0, Medical 0.13.0, Vehicles 0.34.0)

S3 to S17 are in, except the field oxygen kit's part of S14, which waits for the device hook (S98). How each is hooked: stage sounds
through `Effect_Sound` and `Effect_SoundLoop` in the system XML (tyre burst on the tyre breakdown, boiling, the knock while oil pressure
is gone and the engine runs, the squeal on a stop with brake wear above 0.7, the compressor on each stop with air brakes, the safety
valve on blowing off, battery venting in a runaway); the nozzle and cargo on the fuel and running-gear systems' events; failed starts
on `Effect_RefuseDraft` (played from the dashboard's key only, as Vehicle Framework greys its own button); the chime from the stage
rule `StageSpec.Severe`; the jump-start sounds in its job. One-shots and the chime wait ten seconds after a vehicle spawns or loads.
The setting "Vehicle system sounds on other mods' vehicles too" (on) sits under "D'thorga sounds volume". The game's own references
for very short clips are matched by true peak (`scripts/art/game_sounds.py`), since a loudness meter reads them as silence.

## Phase 1 shipped (11 Nov 2026; Framework 0.76.0, Vehicles 0.35.0)

Engines, doors, air brakes and sputter for all seven vehicles (S20 to S25, S31 to S36, S41 to S46, S53 to S57, S63 to S67, S69 to S72;
the test hull shares the Crawler's). **Engines follow the drive** (owner's choice: two loops blended): `PhobosEngineSoundExtension` on a
vehicle's Def names an idling and a labouring loop, D'thorga Framework plays them in place of a Vehicle Framework event loop and sets
`PhobosEnginePitch` (0.9 at idle to 1.35 at rated, from `CompPhobosVehicleSystems.EngineRpm`) and `PhobosEngineLoad` (from `EngineLoad`,
which covers rigs working while parked and accessories), and each loop's SoundDef maps them onto pitch and volume every frame, as the
game's wind turbine does. Doors are one clip with two or three takes (owner's choice). The borrowed Vanilla Vehicles Expanded tanker
engine is gone. The export now tries four crossfade lengths and both curves and keeps the join with the least dip: a rough, pulsing
engine (the tipper) joined cleanly at one length and dipped at others.

## Owner's answers (10 Nov 2026)

- **The generic library comes first**, generated with the distilled model, 3 seeds a sound
  (`assets/phobos-sounds/requests/generic-library.json`).
- **Cargo sounds (S17): included**, soft, one at a time.
- **Dashboard chime (S6): red lamps only**, once, never repeating.
- **Our system sounds on other mods' vehicles: yes, with a setting to turn them off** there (the owner: "a main menu setting to
  disable"). It goes in D'thorga Framework's settings beside "D'thorga sounds volume".
- **The test hull (S80) shares the Crawler's sounds**, and gets the spotted ping.

## Owner's answers (11 Nov 2026, going to bed: "You may proceed with Phase #2 ... feel free to proceed with medical after Phase #2")

- **Gas alarm (S99): a soft tone**, once as it starts to warn. The hydrogen detector (S125) is still deferred with ventilation.
- **Coughing (S100): yes**, but it must never double up with another audio mod, the owner's or any other player's. So it has a setting
  (Coughing, on, under D'thorga Medical's burns and smoke settings), and it **stands down by itself** while another active mod has a
  SoundDef whose name holds "cough" or "wheez", or while a mod named in the burns rules Def's `coughSoundMods` is active; the load line
  and the settings window say which mod. None of the owner's mods had a cough when checked (11 Nov 2026: the game, its DLCs and every
  indexed mod's SoundDefs; Realistic Human Sounds (Continued) has only wounded and death cries).
- **Steriliser (S93): skipped** for now.
- Doors were answered on 10 Nov 2026 (one clip, a few takes), and the generic list was taken as proposed.

## Phase 2 and medical shipped (11 Nov 2026; Framework 0.82.0, Vehicles 0.39.0, Medical 0.14.0)

**The owner took every one of the agent's shortlist leans** (11 Nov 2026, by question card) and accepted the mild clipping in the
Crawler surfacing (seed 45) and the generator truck setting up (seed 44). S26 to S30, S37 to S40, S47 to S52, S58 to S62, S68, S73
to S79 and S83 to S100 (S93 skipped) are in. Choices the agent made at export, for the owner's ears: the survey console ships take 42
in place of 43 (no steady stretch to loop), the hull creaks and the liquid oxygen boil-off are evened with `dynaudnorm` before
looping, and the rig setting up has a faint 11 kHz whine filtered out (`docs/development/art-and-sound/sound-generation.md`). The test hull shares
the Crawler's set. Dubs Bad Hygiene's showers used for rinsing take the safety shower's sounds. The sonar ping (Framework 0.81.0)
reuses S2, and the game never plays it twice in the same moment. Coughs go on our smoke inhalation, airway burn and irritable
airways, and on Combat Extended's smoke inhalation.

### How it was built (night of 10 to 11 Nov 2026)

The hooks went in first, silent until a Def named a sound, so the morning's picks needed only exporting and wiring.

- **One hook for every vehicle at work** (D'thorga Framework): `PhobosVehicleSoundsExtension` on a VehicleDef names sounds by key, with
  an optional upgrade `node` for a take that plays only while that upgrade is fitted (listed first: the first that applies plays). The
  comps ask `VehicleWorkSounds` for a key at the moment: SetUp and PackUp (packing up falls back to the set-up sound), Work and
  WorkElectric on the rig (the hammer bit is a Work take with node RcHammer), Portion and Spent; Console, Array, Dish and Find on the
  survey truck; Hoses, Pump, Relief, Leak and Purge on the tanker; Rams, Slide (rock and bulk bodies by node) and Tailgate on the tipper;
  SetUp on the generator truck; Dive, Surface, Settle, LiftOff, Creak, Scrubber (node Scrubber), Lab and Contact on the Crawler. A rig
  with its own drilling sound keeps the game's drill dust without the game's drill sound. **Under the water, sounds play only for the
  player's own boat**: settling, lifting off, the creaks, the scrubber and the lab would give a hidden enemy boat away (submarine
  framework rule). Diving and surfacing are seen anyway, so they play for any boat.
- **Medical** (D'thorga Medical): a sound field on each machine's comp: `workingSound` on the ventilator and the nebuliser (while they
  treat someone), `startSound` on an oxygen supply (the pressure chamber's door sealing when treatment starts; its hum is its
  `flowingSound`), `boilingSound` on the liquid oxygen store (while it boils off), `sound` on the gas alarm, `showerSound` and `pourSound`
  on the rinse station, `useSound` on a patient device (once for a kit, looping while a hand pump is worked), and a new
  `CompPhobosSurgerySound` for the anaesthesia machine (while a doctor works a bill on a patient in a linked bed). The burn bed, the
  electrolyser and the liquid oxygen store's cooler will take the game's own powered ambient sound in XML. Coughs are
  `HediffCompProperties_PhobosCough`, to go on the smoke inhalation, airway burn and irritable airways conditions, and on Combat Extended's
  smoke inhalation through a patch, once their sounds are picked (mean time between coughs 2 game hours at full severity, less often when milder, one pawn at most every
  ten seconds; authored).
- **Candidates:** 3 seeds each of 29 phase 2 sounds and 19 medical sounds (`assets/phobos-sounds/requests/phase2-vehicles-at-work.json`,
  `medical.json`), on the GPU while the owner slept, with re-runs where every seed failed (`night-reruns.json`: fresh seeds for three
  one-shots that clipped on every seed, and steadier rewordings of three loops that had gaps on every seed: the ventilator, the hull's
  creaks and the lab).

## Vehicles re-levelled (13 Nov 2026; Framework 0.108.1, Vehicles 0.51.1)

**The owner's report (evidence):** "the sounds seem to be rather quiet with the vehicles", with the D'thorga sounds volume at its default
(100%), and "I have reference speakers by the way so this is in regard to the rest of the game." So the judgement is against the game's own
mix, and the levels below are anchored to the game's sounds first, other authors' vehicles second.

**What was wrong: mostly reach, partly level.** All figures are effective loudness: the file's integrated loudness (ffmpeg's EBU R128
meter) plus 20 log10(volume / 100), the SoundDef's playback gain.

- **Reach (the larger fault).** A sound fades linearly from full at its distRange minimum to silent at its maximum (the game's
  `AudioSourceMaker` sets Unity's linear roll-off). The camera sits 15 cells above the map at the closest zoom and 65 at the farthest
  (`CameraDriver`: 15 + 50 times the zoom fraction; an ordinary playing zoom is about 28). The listener is set in the game's scene, not its
  code; that it rides with the camera is our inference, and fits how every sound in the game fades as you zoom out. Our engines reached
  10 to 30 cells: about 2.5 dB down at the closest zoom, about 20 dB down at an ordinary zoom and silent past 30. Our doors reached 5 to
  20: 9.5 dB down at the closest zoom and silent beyond it. The game's default (`SubSoundDef.distRange`) is 25 to 70, which its doors,
  Vanilla Vehicles Expanded's engines and GTek's L-ATV all use. Only the game's ambient machine hums are shorter (the chemfuel generator
  10 to 20, the geothermal plant 0 to 30), so they are heard only close up.
- **Level.** Our engines had been levelled exactly to the game's parked generator, which put a moving truck no louder than a generator.

**Measured (13 Nov 2026; the game's sounds with `scripts/art/game_sounds.py`, others' read-only from their Workshop folders, nothing
copied):**

| Sound | Effective loudness | Reach |
| --- | --- | --- |
| The game's chemfuel generator, running | -36.5 LUFS | 10 to 20 |
| The game's geothermal plant, running | -35.6 LUFS | 0 to 30 |
| The game's doors opening (manual, powered) | -45.5 to -48.1 LUFS | 25 to 70 (default) |
| Vanilla Vehicles Expanded: car, heavy, big truck engines | -37.1, -34.8, -31.6 LUFS | 25 to 70 (default) |
| Vanilla Vehicles Expanded: vehicle start | -27.6 LUFS | 25 to 70 (default) |
| GTek's L-ATV: heavy engine loop, start | -20.2, -26.8 LUFS | 25 to 70 (default) |
| Ours before: engine idling, labouring | -36.5, -33.6 LUFS | 10 to 30 |
| Ours before: doors | -42.4 to -47.8 LUFS | 5 to 20 |
| **Ours now: engine idling, labouring** | **-32.6, -29.5 LUFS** | **25 to 70** |
| **Ours now: doors** | **-38.8 to -44.8 LUFS** | **25 to 70** |

Vanilla Vehicles Expanded - Tier 3 and Vehicle Framework had no engine or door SoundDefs of their own to measure (Tier 3 uses Vanilla
Vehicles Expanded's).

**What changed (agent's choices, for the owner's ears):**

- **Engines** (start, idling, labouring, stop, out of fuel; the failed starts and the knocks): 4 dB up, through the SoundDef volume
  (13 to 21) with the files at the level they had, so no peak moved. An engine now idles 4 dB above the game's parked generator, and our
  generator truck's running set stays at the game generator's own level and reach (it is a parked generator). Level with Vanilla Vehicles
  Expanded's big truck when idling, above it when labouring; GTek's L-ATV is louder still (its loop plays at full volume). The Crawler
  stays 3 dB under the others when idling (a hull under water).
- **Doors:** 3 dB up (volume 25 to 35), which puts them a little above the game's own doors, as a vehicle's heavier door should be.
- **Reach:** every vehicle sound in D'thorga Vehicles and the vehicle systems now reaches the game's default 25 to 70, except small
  ones (a console, a chime, a kit, a nozzle, a latch, cargo set down), which reach 15 to 50 (agent's choice: heard at an ordinary zoom,
  about 4 dB down, but not across the map). The generator truck's running set keeps 10 to 20.
- **The setting:** "D'thorga sounds volume" now goes up to 200% (was 150%), for a player who wants them plainer still.
- **The check:** `python scripts/art/export_sound.py assets/phobos-sounds/exports.json --check` (and the sound test that runs it) now
  refuses a vehicle engine loop not levelled above the game's chemfuel generator, an engine loop whose reach ends short of the game's
  70, and any SoundDef of ours that plays a sound at a volume other than the one it was levelled through.

## Open questions for the owner

1. ~~**Sparse loops:**~~ answered 11 Nov 2026: the owner took the steady rewordings for the ventilator, the hull's creaks and the lab.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (17 Nov 2026):** 117 sounds ship (`assets/phobos-sounds/exports.json`): the pilot's four (10 Nov; Framework 0.71.0,
Medical 0.12.0, Vehicles 0.31.0), the generic library (10 Nov; Framework 0.75.0), phase 1, our vehicles' voices (11 Nov; Framework
0.76.0), phase 2 and medical (11 Nov; Framework 0.82.0, Medical 0.14.0) and the hook latch (Framework 0.101.0, the owner's pick in
0.114.4); every vehicle sound was re-levelled on 13 Nov (Framework 0.108.1). Not built: the steriliser (S93,
skipped) and every sound under "Planned, not built", such as the bowsers' pump (S129).

**Status when written (10 Nov 2026):** an audit and a plan. Four sounds were shipped ([sound generation](sound-generation.md));
everything else here was a proposal. Each row has an ID (S-numbers) so request files, commits and the
owner's picks can name it.

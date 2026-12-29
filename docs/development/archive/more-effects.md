# More effects: buildings, boats, aircraft and vehicles (20 Dec 2026)

**Status (20 Dec 2026):** all six slices are built (below): `fx-s2` last (Framework 0.811.0, Signals and Society 0.527.0), by session D,
after [the look at Directional Lights Framework](#what-the-look-found-20-dec-2026). Six slices (`fx-s1` to `fx-s6`) in `config/designs/fx.json`, firm since the owner answered
all ten `fx-` cards the same day ([their choices](#the-owners-choices)). Slice 1 goes first, with slice 6. **The go for slices 6 and 1**
is the owner's proposal of 20 Dec 2026 ("What slices can be run in unison? If you can propose them as new sessions"), which started
session A. **Slice `fx-s6` is built** (Framework 0.806.0): the **Building effects** setting takes the place of 0.785.0's **Fault signs on
buildings** (a player who had that off starts at Off), and the emitter makes each pass's flecks at its end, warnings first [A, the
agent's choice of how: a list a rank, each kept to the cap]. **Slice `fx-s3` is built** (Framework 0.807.0), on the same proposal,
which started session B: [what it became](#what-fx-s3-became). **Slices `fx-s4` and `fx-s5` are built** (Framework 0.808.0 and 0.809.0), on the same proposal, which
started session C: see "As built" under each. **Slice `fx-s1` is built** (Framework 0.810.0, Medical 0.54.0, Farming 0.22.0, Chemistry 0.25.0, Factory Additions
0.23.0), by session A after slice 6: see "As built" under it.

**Where it came from:** the owner, 20 Dec 2026 [O]: "Can we get some more FX across our mods? For our buildings, vehicles, aircraft,
etc.?" The last round, [vehicles' visual effects](vehicle-effects.md) (26 Nov 2026, Framework 0.321.0 and 0.326.0), gave vehicles the
signs of their faults, what they throw up as they move, lamps, heat shimmer and flares. This record takes the same tools to what that
round left out.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]**
general knowledge, unsourced; **[code]** read in our code on 20 Dec 2026.

## The owner's choices

By card, 20 Dec 2026, on the Decisions page. Every card's answer was the agent's lean. Every option offered is listed.

| Card | Options | Answer [O] | What it changes |
| --- | --- | --- | --- |
| `fx-s1-scope` | All of it, FX1 to FX11 · Warnings only, FX1 to FX5 · Later | **All of it, FX1 to FX11** | Slice 1 as written |
| `fx-vent-look` | Honest, and always something · Honest only · A coloured puff for each gas | **Honest, and always something** | FX3 and FX4 as written |
| `fx-s2-scope` | All of it, FX12 to FX15 · Beacons and the shed lamp only · Later | **All of it, FX12 to FX15**, with a note: "We could perhaps use the Directional Lights Framework too." | Slice 2 as written; [the note](#directional-lights-framework-the-owners-note) |
| `fx-mast-height` | 30 m and taller · 15 m and taller · Every mast | **30 m and taller** | FX12 as written |
| `fx-s3-scope` | All of it, FX16 to FX23 · Every boat's wake and bow wave first · The submarine's looks first · Later | **All of it, FX16 to FX23** | Slice 3 as written |
| `fx-feather-seen` | Yes, the feather is what watchers see · Looks only · Decide when SF9 is built | **Yes, the feather is what watchers see** | FX21 and FX23 tie to SF9's seen sum; the risk grade is low (below) |
| `fx-s4-scope` | All of it, FX24 to FX27 · Landing lights and engine smoke only · Later | **All of it, FX24 to FX27** | Slice 4 as written |
| `fx-s5-scope` | All of it, FX28 to FX31 · Hazard lamps only · Later | **All of it, FX28 to FX31** | Slice 5 as written |
| `fx-setting` | A Building effects setting of its own · One Effects setting for everything · No new setting | **A Building effects setting of its own** | Slice 6 as written |
| `fx-order` | Slice 1, warnings you can see · Slice 3, boats and submarines · Slice 5, vehicles | **Slice 1, warnings you can see** | Slice 1 first, with slice 6 |

### Directional Lights Framework: the owner's note

The owner's note on `fx-s2-scope` [O] names **Directional Lights Framework** (`sugarcube.directionallights.framework`), which is in the
owner's mod list with its **Directional Lights - Lamps** [code: the mod index, 20 Dec 2026]. Before slice 2 is built, the agent will
[A]:

- read its published source, or its XML if there is none, and its latest player comments and update date (`workshop-research.py`),
  to see whether it casts light other mods can use;
- if it does, use it as an **optional tie-in** (our own rule: only when it is active), so slice 2's lamps cast real light in its
  direction where it is loaded, and fall back to our own glows (`PhobosGlow`) where it is not;
- write what it found here, with a card if it changes a slice.

It may suit FX24's landing lights (slice 4) and FX28's hazard lamps (slice 5) as well, and the vehicles' headlamps of the last round.

#### What the look found (20 Dec 2026)

**In short: it casts real light other mods can use, but not the kind slice 2 needs, so slice 2 stays on our own glows, with no tie-in and
no card** [A]. Read on 20 Dec 2026: its About, its authoring guide (`Docs/Authoring-Guide.md`, shipped with it), its Defs, and its
assembly, decompiled for research into `.local/` since `source-repos.py` found no public source [code: version 1.1.1].

| What | Found |
| --- | --- |
| **Kept up?** | Yes: Workshop item 3856055888, updated 19 Dec 2026, 1.7 only, about 7,600 subscribers; the author answered players on 18 and 19 Dec, and added Celestial Lighting and Raycast Lighting support in 1.1.1 on request. Of nine comments in 90 days, one names a problem (a translation); the Lamps mod's one is a missing download link for its dependency (`workshop-research.py report`) |
| **What it does** | Turns a lamp's **real game light** (the light the game uses for cells, for looks and gameplay alike) into a cone that stops at walls: width, softness, brightness, range, an aim the player can set, and a pool and haze on the floor. It also darkens the picture at night and under roofs so beams stand out (its own setting) |
| **How another mod uses it** | Three ways: an XML patch guarded by `MayRequire` (the lamp stays ordinary without it); its own `CompProperties_ConeGlower` in place of a lamp's glower; or `CompProperties_DirectionalLight` beside the lamp's `CompGlower`. A small C# API aims a beam (`DirectionalCommands.TryAimAt`) or holds it on a bearing for a while (`DirectionalControl.Hold`, `Release`) |
| **What it needs** | A **building** with exactly one `CompGlower` (`DirectionalSources.Compute` refuses two, or none) |

**Why slice 2 does not use it** [A]:

- **Our lamps are signs, not lighting.** An obstruction light, a beacon and a shed lamp are small points seen from afar; the slice says
  they light nothing and draw nothing (above). The framework's whole value is a cone of real light on the ground, which none of these
  should cast. Giving a silo or a mast a `CompGlower` would light the cells round it for the game too (plants, mood, the dark), a change
  in play the slice never asked for.
- **A turning beacon through it would be costly.** The one way to sweep a beam is to hold it on a new bearing step by step, and each
  step re-registers the lamp's light in the map's glow grid (`DirectionalCommands.Reaim`, through its own patch of the game's glow
  update) [code]. Every few ticks for every beacon is the opposite of our "cheap to run" rule, for a look `PhobosGlow` gives for a few
  draw calls.
- **It lights buildings only.** Our aircraft's landing lights (FX24), hazard lamps (FX28) and headlamps are on vehicles, which are pawns
  and move every tick: a glower on them would re-light the glow grid as they move. Not a fit either, as it stands.

**Where it could earn a place later** [A]: a floodlit apron or a lit dock wall, if we ever build a lamp meant to light ground (a floodlight
for the airfield or the harbour), would be a good first tie-in, by the guarded XML patch, with our own lamp's ordinary glower where the
framework is absent. No such lamp exists yet; nothing is planned.

### Which slices run side by side

The owner asked, 20 Dec 2026 [O]: "What slices can be run in unison?" The agent's plan [A]:

| Session | Slices | Its files | Waits on |
| --- | --- | --- | --- |
| A | `fx-s6`, then `fx-s1` | `Effects/PhobosFx.cs` (the ranks), the setting, `Plants/`, Medical's gas alarm, Farming's chipper | Nothing |
| B | `fx-s3` | A new file beside `VehicleMotionFx.cs` for wakes; the submarine's dive and rungs, read only where another session works | Nothing |
| C | `fx-s4`, then `fx-s5` | `VehicleMotionFx.Lights.cs` and the flight's engine state | Nothing |
| D | The look at Directional Lights Framework, then `fx-s2` | The record first; then building lamps on A's building sources | A pushed, for `fx-s2` |

Slices 3 to 5 do not wait on slice 1: until A's ranks are in, their emissions take the lowest rank, motion. Each session takes a
claim on its version: all four raise D'thorga Framework's number, one after another.

## Read this first

- **Looks only, no new art.** Every effect here is the game's own flecks, tinted, or the glows we already draw (`PhobosGlow`), as in
  the last round [code]. Two small pictures of our own may earn their place (a wake's line and a lamp's beam, FX20 and FX27); each is
  drawn in code, as `PhobosGlow`'s core and halo already are, or waits for a picture pick.
- **The rule behind slice 1: a sound that tells you something gets a sign you can see** [A]. The owner is hearing impaired, which is
  why the last round began with faults [O, 26 Nov 2026]. Today several of our buildings tell of trouble **by sound alone** [code]:
  - the gas alarm: a tone and a message, nothing on the map (`GasAlarmService`);
  - a chemistry works tripping into trouble: a sound only (`PlantSoundKind.Trips`);
  - a gas holder letting its gas out: a sound only (`LetGasOut`);
  - the ammonia converter's leak: a hiss only (`PhobosChemistry_GasLeak`).
- **What is built already is kept as it is.** Chemistry's works already show gauges, heaps, frost, fire glow, turning fans, smoke and
  steam on the map (`PlantMapLooks`, BS11) [code]. Machines on the shared model already show their faults' signs through the core
  (`MachineSignals`, Framework 0.784.0): the wood chipper, the generator halls, the radioisotope generators, the dry dock, and the radio's
  stations and computers [code]. The radio already lights a transmit lamp (`CompRadioMarks`) [code].
- **One emitter does it all** (`MapComponent_PhobosFx`, the core): every 15 ticks, on the map being looked at, over things on screen.
  Nothing here is saved, so every slice is safe to add and remove.
- **Honest data, not dice** (the shared rule). Every effect follows a state the game holds: a reading's stage, the plant's moles and heat,
  the boat's speed, the weather's wind and wetness. A lamp's flash keeps time; a flame's flicker comes from noise, never from the game's
  random numbers.

## Slice fx-s1: every sound that warns gets a sign you can see

Buildings first. The wording of each sign follows what is really seen [C], with the gameplay simplification labelled.

| # | Row | What is seen | Reads | Lets · Stops · Changes · Who notices |
| --- | --- | --- | --- | --- |
| FX1 | **The gas alarm flashes** | A red strobe on the alarm while it sounds, twice a second; white for smoke, red for carbon monoxide [A, colours]. Alarms made for deaf people flash as well as sound [C] | `CompPhobosGasAlarm`'s `sounding` | **Lets** a player see which room is bad without the message log. **Changes** nothing else. **Noticed by** the eye; nothing in the rules, by choice |
| FX2 | **A tripped works shows an amber lamp** | A steady amber lamp on the building while a reading stays in a Trouble stage, flashing for its first ten seconds [A] | `CompPhobosPlant`'s stages, the same moment as the trip sound | **Lets** a stopped works be found across the map. **Noticed by** the eye |
| FX3 | **Gas let out is seen as gas really is** | Most gases we hold (hydrogen, nitrogen, oxygen, carbon dioxide) cannot be seen [C]. What is seen is **the air's own water**: a gas let out colder than the air makes a white fog that falls and drifts downwind; a hotter one rises as shimmer [C]. A gas let out at the air's heat shows a short jet of shimmer only, so there is always something to see [A, a simplification] | The holder's vessel heat against the weather's, and its moles | **Lets** a player see a holder vented. **Noticed by** the eye, and by the room's air as now (our gas rules) |
| FX4 | **A leak is seen where it hisses** | A thin jet of shimmer at the leaking device, and a wisp of white where ammonia meets damp air, more in wet weather [C: ammonia makes a visible cloud in moist air when let out cold; a warm gas leak hardly shows] | The converter's `leak` device | **Lets** a leak be found before it fouls the room. **Noticed by** the eye |
| FX5 | **Liquid oxygen boils off as cold fog** | A low white fog that rolls off the store and drifts downwind, more as it boils faster; beside the frost it already shows [C] | `CompPhobosBoilOff`'s loss | **Lets** a player see the store losing what it holds. **Noticed by** the eye |
| FX6 | **The hyperbaric chamber vents** | A puff of white at its valve as it seals or lets down [A] | Its start and end, beside `PhobosMedical_HyperbaricSeal` | Looks only |
| FX7 | **The wood chipper throws chips** | Chips and sawdust from its chute at each bite, more with harder wood; a brown haze while it runs [A] | `biteSound`'s moment, and the machine's work | **Lets** the player see it is working, and its chute's side. **Noticed by** the eye |
| FX8 | **A generator hall's stack works by load** | The vehicles' exhaust rule, read from the hall's load: nothing at idle, a haze cruising, dark puffs hard at work; a cold start's black puff [A: the vehicles' figures reused] | The hall's power drawn and its engine | **Lets** a player see how hard the power net works. **Noticed by** the eye |
| FX9 | **Radioisotope generators shimmer** | Heat shimmer over the fins, by the heat given off: the 1,200 W generators more than the 150 W ones [C: they shed most of their heat through the fins] | Its rated heat, scaled by what decay has left | Looks only |
| FX10 | **The automated fabrication bay sparks** | Welding sparks and a white arc flash at its working end while a bill is under way [A] | Its working state | **Lets** a player see it is working. Looks only |
| FX11 | **The camp warms and cooks** | Shimmer over the camp heater while it burns; steam from the kitchen box while a meal cooks [A] | Their working states | Looks only |

**Who outside notices, slice 1:** the eye, and nothing in the game's rules, by choice [A]. A sign never changes what happens; the
gas, the room and the message do that already.


**As built (20 Dec 2026, Framework 0.810.0, Medical 0.54.0, Farming 0.22.0, Chemistry 0.25.0, Factory Additions 0.23.0)** [A, how each is
done]. Every figure is in `PhobosBuildingFxRulesDef` (`MachineEffects.xml`), a look to tune by eye; test rows 2809 to 2819.

- **Lamps** are held on the building by the emitter (`HoldLamp`), drawn each frame apart from the cap. FX1 flashes 30 ticks a period, 30%
  lit (twice a second at normal speed); red when carbon monoxide is among what it sounds for. FX2 is lit while any reading is in a Trouble
  stage and the works has power, flashing 600 ticks from the stage's start.
- **FX3** is `VentLookRule`: fog below the air's heat by 5 K or more, shimmer above it by 5 K, the jet between; 4 to 24 puffs by the
  logarithm of the moles. The fog cannot fall in a top-down view: it drifts slowly downwind (a simplification).
- **FX4** is named on the sound's line in the plant's XML (`<sign>LeakInDampAir</sign>`), so any plant's leak can show it; the wisp reads
  only the weather's rain, not fog or damp ground (a simplification).
- **FX7**: the same handful of chips at every bite, whatever the wood: the game holds no hardness for a log (a simplification).
- **FX8** is `FxRule.ExhaustRate` on the hall's share of its net's load, with the vehicles' cruise and hard rates; a generator takes it with
  `<stack>true</stack>`, so a fuel cell shows none.
- **FX9, FX10 and FX11** are one XML comp, `CompProperties_PhobosWorkLooks`, which any mod can use: the radioisotope generators say how much
  heat decay has left, the fabrication bay reads its Vanilla Expanded process, the kitchen box its cooking, and the camp heater its heat
  pusher.

## Slice fx-s2: building lamps and beacons at night

| # | Row | What is seen | Reads | Lets · Stops · Changes · Who notices |
| --- | --- | --- | --- | --- |
| FX12 | **Obstruction lights on tall masts** | A red light at the top of a tall mast, steady at night and in fog; on the tallest, more than one, part way up as well [C: tall structures are lit red at night so aircraft see them; the exact rules vary by country] | The height our data gives: radio masts (3 to 10 m as built, more with a tower upgrade) and the long-range radar's 30 m mast. **Only from 30 m** [A, a threshold to revise], so most antennas show none | **Lets** a tall station stand out at night. **Noticed by** the eye. Our aircraft do not steer by it, by choice |
| FX13 | **Silo doors give warning** | Amber beacons turning while a missile or launch silo's doors open or close [A] | The silo's door state | Looks only |
| FX14 | **The dry dock gives warning** | Amber beacons while the dock floods or drains, as recovery beacons already flash on a winching truck [A] | The dock's water state | Looks only |
| FX15 | **A machine that sheds load says so** | A small amber lamp on a machine switched off to keep charge (the shared rule on stored charge), beside its line in the tab [A] | `ChargeReserveRule`'s decision | **Lets** the player see what was switched off without opening each tab |

The lamps are drawn each frame, as vehicles' lamps are (`IFxDrawn`), so they are not thinned at the Light setting: a lamp is a sign.
**They draw nothing extra from the power net** [A, a simplification]: a lamp's few watts are part of what the building already draws.

**As built (20 Dec 2026, Framework 0.811.0, Signals and Society 0.527.0)** [A, how each is done], on the owner's go of 20 Dec 2026 ("What
slices can be run in unison? If you can propose them as new sessions"), which started session D, after the look at Directional Lights
Framework above. Every figure is in `PhobosBuildingFxRulesDef` (`MachineEffects.xml`); the rule is `BuildingLampRule`, with tests; test rows
2851 to 2854.

- **FX12** is `BuildingFx.ObstructionLights`, which any building can call with its mast's height and where its top is drawn. **Only the
  radars reach 30 m** [code]: the long-range radar (30 m, 60 m on its tall tower) and the air search and gap filler radars on their
  lattice tower (30 m). No radio antenna does (the tallest tower upgrade gives 27 m), so none shows lights; the microwave dish's tower is
  20 m. Levels: one to 45 m, then one more for each 45 m [C, a simplification], so the tall tower shows two, the lower halfway down the
  drawn mast. Lit while the sky's light is below dusk's (0.5) or the weather cuts sight below 0.75 (the forecast's own fog limit), whether
  the radar works or not, as a mast's lights do. The height read is the mast's own, never the hills under it.
- **FX13**: the silo's hatch has no tick, so `CompPhobosHatch.OpenForLaunch` holds the beacons once, from the doors' first move until 300
  ticks after they shut [A]; a later launch holds them again. Two beacons at opposite corners, flashing in turn every 45 ticks [A].
- **FX14**: the dock's gate holds the same beacons from each rare tick while its pumps flood or drain, including while they are held
  for a reason (the order stands), and drops them the moment the pumps stop or finish.
- **FX15** is renewed from the machine's rare look before it may rest, so a resting machine keeps its lamp, and lit and put out at the
  moment it is shed or comes back. Not for the quiet order, which the player gave; not while ordered to stay on (then it is not shed).
  Every machine on the shared model shows it, another faction's too.
- **Cost** [code]: per radar, one sky and weather read and one upgrade look a rare tick; per silo, nothing a tick; per dock and machine,
  one held lamp a rare tick while it applies. Drawing is the emitter's lamps, a few draw calls each a frame on screen. Not measured.

## Slice fx-s3: boats and submarines on the water

Today no boat of ours leaves a wake [code: no wake in `VehicleMotionFx`]. This slice is the biggest look of the round, and the
strategic submarine is open for building toward feature-complete [O, 16 Dec 2026].

| # | Row | What is seen | Reads | Lets · Stops · Changes · Who notices |
| --- | --- | --- | --- | --- |
| FX16 | **A wake behind every boat** | Two lines of white water spreading back from the stern at the Kelvin wake's half-angle, about 19.5 degrees, whatever the speed [C: the angle of a deep-water wake does not change with speed], fading behind her, longer the faster she goes [A, the fade] | The boat's speed on water cells | **Lets** the player see where boats go and how fast. **Noticed by** watchers, if the owner chooses FX21's tie |
| FX17 | **A bow wave** | White water at the bow, more with speed [A] | Speed | Looks only |
| FX18 | **Churn at the stern** | Foam at the screws when she starts, stops or turns hard [A] | Change of speed and heading | Looks only |
| FX19 | **Spray in a rough sea** | Spray over the bow, by the sea's state where our sea model gives one [A], and by the wind otherwise | The sea's look (`sea-replay`'s model), the wind | **Lets** a rough sea be seen from the boat |
| FX20 | **A submarine dives** | Spray at her ballast vents as the air is let out, then foam closing over her deck [C: the vents' spouts are how boats dive] | The dive between rungs (SF1) | **Lets** the player see her go down. **Noticed by** the eye |
| FX21 | **At periscope depth, a feather** | A thin white wake from each mast she has up: periscope, snorkel [C: a mast's "feather" is how a boat at periscope depth is seen] | The rung (SF2) and her speed | **Lets** the player see her masts are up. **Noticed by** watchers on the map, **if the owner chooses** (card `fx-feather-seen`): SF9 already plans for eyes to find a hull "by closeness, light and her wake", and the feather would be that wake, drawn |
| FX22 | **A submarine surfaces** | Water streaming off her deck and casing for a few seconds [C] | The rise to 0 m | Looks only |
| FX23 | **Her snorkel's exhaust** | A faint grey haze at the snorkel mast while her plant charges at periscope depth [C: diesel boats snorkelling make exhaust] | Charging at periscope depth (SF5) | **Noticed by** watchers with FX21's tie: snorkelling is the indiscretion |

**The wake's picture** [A]: a soft line drawn in code, as `PhobosGlow`'s core is, laid along the two arms of the wake; or the game's
own water ripple flecks in a row, if they read well enough. Tried on screen before choosing.

### What fx-s3 became

Built in Framework 0.807.0 [code], every row as written, with these choices and differences:

- **The wake is a rigid V laid again at each look** (four a second) along her heading, its point at her bow and drawn from where each arm
  clears her side, at `WakeRule.KelvinHalfAngleDegrees` (asin 1/3, 19.47 degrees). A real wake stays in the water where it was made, so on
  a turn it bends, and this one turns with her [A, a simplification]. The emitter's thrown flecks carry a random spread of about 25
  degrees, which would blur the angle, so the arms are laid flat at exact places instead (`VehicleMotionFx.Wakes.cs`).
- **Both looks are built**, lines (the game's dust puff stretched thin, white, as ruts are) and the game's own water ripples, in
  `PhobosWakeFxRules`' `look` (Line to start). **The choice is the owner's, on screen**: the dev action **Effects: boats' wakes as lines or
  ripples** switches it for a session. Test row 2830 asks for the pick.
- **FX19's sea** is `TileSea`'s waves on the map's tile, read once a game hour; a map with no sea beside it takes the wind's waves by the
  same rule as a lake's. No spray to 1.25 m, all of it from 4 m [A].
- **FX20 to FX23 read the submersible comp**: the dive's first half spouts at the vents (three a side [A]), the second half foams; the
  surfacing streams for 6 s [A]; the masts stand at `mastsForwardShare` (0, amidships [A]: her picture may want another).
- **FX21 and FX23 tie to SF9** ([its record](submarine-finding-and-depth.md#what-is-built)): for a hull with a ladder, the moving factor
  in the sight sum is her feather, so it counts only with her masts up; snorkelling multiplies a look by `snorkelSpotFactor` (2 [A]).
  **Snorkelling needs a host that reads her batteries** (`DiveReserves`), and none does yet: until her rooms' host does, no haze shows
  and nothing is seen by it. `DiveReserveReading.BurnsAir` says whether her charging burns air.
- **Every boat with our systems, any faction's**, shows all of it on screen; a raider's boat or a hostile submarine too. Nothing is saved.

## Slice fx-s4: aircraft, round two

| # | Row | What is seen | Reads | Lets · Stops · Changes · Who notices |
| --- | --- | --- | --- | --- |
| FX24 | **Landing lights** | Bright white lamps ahead of an aircraft taking off or landing at night, below a height [A: 150 m], with a soft pool of light where they meet the ground [A] | The flight's height and phase | **Lets** the player see an aircraft coming in at night. **Noticed by** the eye |
| FX25 | **A smoking engine in the air** | A trail of black smoke behind an engine that is failed or burning in flight, thicker as it burns [C] | The flight's engine state, where our flight model holds one [A: to check while building] | **Lets** a hit aircraft be seen as hit. **Noticed by** the eye |
| FX26 | **Every turbine start lights up** | A puff of grey and a short shimmer at each start, not only the hot start the last round gave [C] | Engine start | Looks only |
| FX27 | **Vortices in damp air** | A faint white curl from each wingtip on a humid approach, low and slow [C: the air in a wingtip's vortex cools and its water shows] | Wetness and the flight's phase | Looks only |

**As built** (Framework 0.808.0; the go was the owner's proposal of 20 Dec 2026, "What slices can be run in unison? If you can propose
them as new sessions", which started session C). The figures are in `PhobosVehicleFxRules` (`VehicleEffects.xml`), the rules in
`VehicleSignalRule` with tests, the drawing in `VehicleMotionFx.Aircraft.cs`. What differs from the table:

- **FX24 uses the landing lights the aircraft already had** (the `landingLights` load, its switch and its 43 A): while they are lit and
  the flight is near the ground (taking off, lifting off, settling, rolling out, coming down), the lamps burn brighter and a pool of light
  lies ahead on the ground, fading out by 150 m [A]. On-map flight stays below 150 m, so near the ground the pool always shows. The pool
  draws no extra amps [A].
- **FX25: our flight model holds both states** [code, checked]: an engine is failed when its part works at no more than the share
  below which a turbine is out (0.2), and burning when the engine bay is on fire. A fire is drawn at the engine with the most work to
  do, since the bay is one place for all of them [A]. Smoke only in the air; on the ground the fire's own smoke shows.
- **FX26**: a puff and a shimmer at each engine of a turbine aircraft as it lights in turn (the start sequence).
- **FX27**: our fixed-wing aircraft only (no rotors), near the ground, below 60 m [A], when the air's dampness reaches 0.7 [A] (the
  launch rules' measure of rain, rain rate and wet ground).
- A smoking engine is ranked a warning, drawn first when the screen is busy, as a machine's fault sign is (session A's suggestion) [A]; the rest are motion, the default.

## Slice fx-s5: vehicles, round two

| # | Row | What is seen | Reads | Lets · Stops · Changes · Who notices |
| --- | --- | --- | --- | --- |
| FX28 | **Hazard lamps on a breakdown** | All four indicators flashing amber, about one and a half times a second [C], on a land vehicle stopped by a fault, or out of fuel or charge [A] | The vehicle's systems | **Lets** a broken-down vehicle be found at a glance. **Noticed by** the eye. They draw 2 A, as the recovery beacons do; **never shed** while it stands broken down (a safety light), and the player is warned of the battery as the shared rule says [A] |
| FX29 | **Indicators on a turn** | The amber lamp on the side it turns to, on a turn of 45 degrees or more at a crossing [A] | Its heading | Looks only |
| FX30 | **A lit cab** | A dim warm glow in the cab at night while someone is aboard [A] | Its crew | **Lets** a player see which parked vehicles are crewed |
| FX31 | **Sparks at the mechanic's work** | Sparks and an arc flash while a mechanic welds a vehicle's body or frame; none for bolting on a part [A] | The repair job's work | **Lets** the player see the work is happening. Looks only |

Reversing lamps stay out: nothing in Vehicle Framework ever drives a vehicle backwards [code, as in the last round].

**As built** (Framework 0.809.0; the same go as slice 4). The drawing is in `VehicleMotionFx.Vehicles.cs`, the rules in
`VehicleSignalRule`. What differs from the table:

- **FX28 is a load of its own**, `hazardLamps`, on every land loadout (the Light, Medium, Heavy, Tracked and Electric bases): 2 A,
  shed order 0 (never shed), four amber lamps flashing at 0.67 s, half the time lit. Its condition, `When_BrokenDown`, holds when a
  fault stops the vehicle moving, its tank is dry, or it will not start with crew aboard or drafted [A]; never on a trailer, and
  never under a roof [A], so a vehicle parked in the garage for repair stays dark. A new mark on a load, `safetyLight`, lets the
  charge reserve say so: when the battery runs low while the lamps flash, the player hears once that they keep flashing, and to
  get it going or tow it home (the shared rule on stored charges). Another faction's vehicle shows them where its electrics run
  that load.
- **FX29**: the amber lamps on the side it turns to, when its path within the next 6 cells turns 45 degrees or more, and off again
  below 15 [A]. Any turn, not only at a crossing [A]: the map has no crossings to know of. The same lamps as FX28, so no extra amps.
- **FX30**: a warm glow at the cab (forward on a land vehicle, about the middle of a boat, near the nose of an aircraft) at night while
  anyone is aboard and the electrics have power [A]. It draws no amps [A].
- **FX31**: sparks and a flickering arc where a colonist repairs a vehicle (Vehicle Framework's repair job), while the part next to
  be mended is its body (an outside part); none for a part inside it [A].
- **Lamps stay on our own glows** (`PhobosGlow`), so a Directional Lights tie-in may take them later.

## Slice fx-s6: the setting, and the cap

- **A Building effects setting** [A]: Full, Light and Off, beside Vehicle effects, in D'thorga Framework's Effects section. Full by
  default, as the vehicles' is. Boats, submarines and aircraft stay under Vehicle effects. The owner may prefer one setting for both
  (card `fx-setting`).
- **Signs come first at the cap** [A]. One pass makes at most 120 flecks [code]. With buildings, boats and vehicles all on screen, the
  cap could starve a fault's sign in favour of dust. So each emission takes a rank: **warnings** (an alarm, a trip, a leak, a fault)
  first, then **work** (a stack, chips, shimmer), then **motion** (dust, spray, wakes). Lamps are drawn apart from the cap.

## The four questions, for the whole round

- **What it lets the player do**: see without sound what a building, boat or aircraft is doing and whether it is in trouble; find a
  bad room, a stopped works, a broken-down truck, a diving boat at a glance.
- **What it stops them doing**: nothing; looks only, and the settings switch it off.
- **How it changes the way they play**: the colony tells its state by sight. A red flash is a room to clear, an amber lamp a works to
  open, hazard lamps a truck to send someone to.
- **What outside the thing notices**: the eye, by choice, in every row but one: FX21's feather, which can let watchers find a boat at
  periscope depth if the owner chooses (card `fx-feather-seen`).

## Risk

**None for the looks** [A]: nothing a player owns is touched. **Low, if the feather is seen** [A]: a boat at periscope depth may be
found sooner, which she can see coming (she chose the rung, and her window would say so). Low risk needs no setting of its own (the
shared rule). The owner chose the feather to be seen (`fx-feather-seen`); the grade stays the agent's until the owner says otherwise.

## Performance

The emitter runs only on the map being looked at, only over things on screen [code]. **A building is a source only while it can show
something** [A]: the alarm while it sounds, a works while in trouble or working, so a quiet colony costs a comparison a building, as a
machine at rest already does (U1, U2 in the machine model). The lamps are a few draw calls each a frame. **Not measured**: the newest
recording of 20 Dec 2026 is from before this round (the machine model record, [machine-systems.md](../machines-and-chemistry/machine-systems.md)).
A recording with a busy harbour and works on screen is the case to take, with the owner's go.

## Saves

Nothing is saved; safe to add and to remove. **What a next game would need**: the emitter's arithmetic (`FxRule`), the ranks and
the Kelvin angle are game-free; the emitter itself, the flecks and the glows are RimWorld's.

# One launch kit for missiles and rockets (12 Dec 2026)

**Status (13 Dec 2026):** LK1 to LK8 are built (Framework 0.634.0), with the recon satellites' anti-satellite missile as the first user
(Radio Framework 0.421.0; RS23 part two, [recon satellites](../space/recon-satellites.md#how-others-satellites-were-built)); see
[what was built](#what-was-built-13-dec-2026). LK10 and the satellite rocket's half of LK9 are built (Framework 0.636.0, Radio Framework
0.423.0; [the rocket](#the-satellite-rocket-on-the-kit-13-dec-2026)), and the SAM's half of LK9 (Framework 0.639.0, Radio Framework 0.426.0;
[the SAM](#the-sam-on-the-kit-13-dec-2026)). All of LK1 to LK10 is built. Launch smoke drifts with the map's wind (Framework 0.642.0; [wind](#smoke-in-the-wind-13-dec-2026)), and a SAM bursts at its end (Framework
0.644.0, Radio Framework 0.430.0; [the burst](#a-burst-at-a-hit-13-dec-2026)), with side jets as it turns (Framework 0.645.0, Radio Framework
0.431.0; [side jets](#side-jets-13-dec-2026)). Rows LK1 to LK10.

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise; [C] read in code or Defs; [authored] a
gameplay figure of ours.

## Read this first

- **The owner, 12 Dec 2026** [O]: "We should learn/borrow from DMS too because I FUCKING LOVE how their missiles launch", and then:
  "Given that we are using missiles, rockets, etc. in quite a few parts of our mods, we should perhaps unify the code-base here too just
  like the UI, vehicle and machines, etc."
- **DMS's launches are Fortified Features Framework's** (`AobaKuma/Fortified-Framework` on GitHub, read 12 Dec 2026 [C]). Its source is
  public and **has no licence**, so, as with IRBM: **ideas and behaviour only, in our own words; never its code, structure, Def names,
  textures or sounds.** Nothing of it is copied here or into our code.
- **Our own launch only** [O, by card, 12 Dec 2026: "Our own only"]: no tie-in borrows Fortified's effects when it is loaded. Every
  player sees the same launch, with DMS or without it.
- **Hot and cold launch, by upgrade** [O, by card: "Both, by launcher upgrade"]: a launcher starts with a hot launch (the motor lights in
  the tube, with a backblast); a silo upgrade gives the cold launch (thrown out by gas, lit above the ground), which spares colonists nearby.
- **Performance first** (`src/PhobosRadio/AGENTS.md`): a launch is a few seconds of drawing on one map, while on screen. Every puff
  counts against a budget for the map (LK3), and nothing of the effect is saved.

## What we have now [C]

Six places launch or fly something, each drawing its own effects with the game's plain flecks:

| Where | What | Its effects now |
| --- | --- | --- |
| `src/PhobosRadio/Things/PhobosRocketLeaving.cs` | The satellite rocket leaving its silo (Radio 0.107.2) | A fire glow under the nozzle each tick, smoke every 2 ticks, sparks now and then |
| `src/PhobosRadio/Things/PhobosSamMissile.cs` | A surface-to-air missile flying over a map (Radio 0.85.0, RD10) | A puff of smoke every 3 ticks, one at launch |
| `src/PhobosFramework/Space/SpaceLaunch.cs` | The satellite kit's launcher (`CompPhobosLauncher`, SK8), open to other mods | Whatever rises from it (the rocket above) |
| `src/PhobosRadio/Comps/CompAirDefence.cs` | The SAM launcher (`CompSamLauncher`) | Launches the missile above |
| `src/PhobosPatches.Irbm/Strike/StrikeLauncher.cs` | IRBM's warheads landing, with our strike | IRBM's own; the launch stays theirs |
| `src/PhobosFramework.Vehicles/Service/AirCombat.cs` | Missiles at aircraft on the world map (ACM13) | None: worked out, not drawn |

## What Fortified's launch does, in our own words [C]

The launch is a short staged play, set by one data Def a kind of launch, with all lengths in cells and all times in ticks:

- **A flame in three layers**: a white-hot core, an outer flame about twice as long, and a glow round the nozzle. A launch straight up
  clips the flame and smoke at the ground, so nothing is drawn under the pad.
- **Thrust on a timeline**: it climbs from nothing to full in a few ticks; a booster burns for a set time, then drops to a sustain
  thrust and falls away as debris, and the picture changes to the body without it.
- **A smoke column, not separate puffs**: puffs laid along the path at a quarter of their size apart, so they overlap into one
  column. Each starts lit by the flame and fades to grey, rises a little (hot smoke), drifts with the wind, slows, and grows with the
  square root of its age. About 8 seconds of life.
- **One-off bursts**: a flat ground cloud spreading out at a hot launch, an ignition flash, and a glow on the ground that lights the
  pad for a second or so at night.
- **The cold launch from a silo** (modelled on how real silos throw a missile out with a gas generator): the hatch swings open on its
  hinge; a column and a ground-hugging ring of gas burst from the mouth; the missile rises in the gas; the plate that sealed its base
  falls back beside the silo; the motor lights in the air with a flash and a thin shock ring; its flame, low over the ground, kicks up
  dust; then the column climbs. The camera shakes at the throw and at ignition, and each has its sound.
- **Steering jets**: short side pulses at nose and tail while it turns over, each leaving a white puff, then a pod thrown off and the
  main motor coming up to full with a bigger, whiter flame.
- **A backblast** for an open launcher: a radius around it that burns and stuns pawns and may light plants and floors, but by default
  never harms buildings.
- **One launch at a time**: missiles of one map leave at least a few ticks apart, so a salvo ripples rather than all appearing at once.
- **A budget**: each missile lays at most 3, 6 or 10 puffs a tick (by a density setting); over 70 % of the map's cap new puffs live
  half as long and lie twice as far apart; at the cap, one a tick. Bursts shrink the same way.

## The kit we would build

Engine work, so it lives in the D'thorga Framework (`src/PhobosFramework/Launch/`), open to every mod of ours and to other modders [A].

| Row | What | Notes |
| --- | --- | --- |
| LK1 | **A launch look Def** (`PhobosLaunchLookDef` [A]): flame, thrust timeline, smoke column, bursts, glow, sounds and shakes, in our own fields | Data only; our mods ship a few: the satellite rocket, the SAM, the anti-satellite missile hot and cold |
| LK2 | **One drawer a map** (`MapComponent_PhobosLaunchFx` [A]) that runs the plays under way: our own smoke puffs, drawn in one batch | Nothing saved; a save loads with no smoke in the air |
| LK3 | **The map's budget**, and a setting **Launch smoke** (low, normal, high [O: normal]) | The owner is told of the setting when it is added |
| LK4 | **Hot launch**: the motor lights in the tube, the ground cloud, the backblast (LK6) | The anti-satellite launcher's base kind |
| LK5 | **Cold launch**: the hatch (LK7), the gas throw, the falling plate, the air ignition and its dust | By the launcher's silo upgrade [O] |
| LK6 | **Backblast**: burns and stuns pawns, may light plants, never harms buildings [A] | Off for the cold launch: that is its point |
| LK7 | **A hatch that opens on its hinge** (a comp with closed and open pictures) | A launch waits until it is open |
| LK8 | **Launches ripple**: one map's launches at least a few ticks apart [A: 15] | For salvos of SAMs |
| LK9 | **Our launches move onto it**: the satellite rocket and the SAM keep their behaviour and gain the new look | Their Defs name a look; the old flecks go |
| LK10 | **The satellite kit's launcher names a look** (`CompProperties_PhobosLauncher.look`), so other mods' rockets use it too | |

**Cost**: nothing while no launch is under way. During one, on the map it is on and only while on screen: up to the budget's puffs a
tick (6 a missile at normal, 3,000 on a map at most), each a few sums a tick and one batched draw. A play lasts a few seconds. It is to
be measured with `python scripts/perf.py` on the owner's colony (asked first) before it ships, and the figures kept here.

**What a next game would need**: the look's figures are game-free data and could move to phobos-modkit's rules as a table; the drawer is
RimWorld's and would be written again for another engine.

## What was built (13 Dec 2026)

Framework 0.634.0 and Radio Framework 0.421.0. Where the build differs from the rows above, it says so.

- **LK1, the look** [C]: `PhobosLaunchLookDef` (`src/PhobosFramework/Launch/PhobosLaunchLookDef.cs`), with its flame, thrust timeline
  (ramp, booster, sustain), smoke, bursts, the cold launch's throw and plate, shakes and sounds. Two ship
  (`mods/PhobosFramework/Common/Defs/Phobos/Framework/Launch.xml`): `PhobosLaunch_HotTube` and `PhobosLaunch_ColdSilo`. Every sound is
  one of the game's own; every figure is [authored]. Its five flecks use the game's smoke and glow textures.
- **LK2, the drawer** [C]: `MapComponent_PhobosLaunches` (named so in place of `MapComponent_PhobosLaunchFx`, [A]) runs each map's plays
  (`LaunchPlay`) and draws their flame, body and plate meshes in its update. The smoke is the game's own fleck system, laid only where
  `GenView.ShouldSpawnMotesAt` says the camera sees it, rather than a drawer of our own [A: the game already batches flecks].
- **LK3, the budget** [C]: `LaunchRule` (game-free, with tests) counts the map's live launch puffs against a cap (1,500, 3,000 or 5,000 by
  the setting) and lays fewer from 70 % of it, none at it. The setting **Launch smoke** [O: Normal] is on the Framework's General page,
  under Missile and rocket launches.
- **LK4 and LK6, the hot launch and its backblast** [C]: `CompPhobosBackblast` burns and stuns pawns within its radius, less further out,
  lights plants and filth in its inner half (no roll: a cell is in or out), and never harms buildings. A second setting, **Launch
  backblasts hurt people** (on) [A: a risky behaviour has its own setting], turns the harm off. Ordering a launch warns of anyone inside.
- **LK5, the cold launch** [C]: the missile is thrown up at a set speed, slows to a third of it, then lights and climbs (`LaunchRule.Height`),
  with a gas puff, a shock ring and a falling plate.
- **LK7, the hatch** [C]: **two leaves that slide apart**, in place of a hinged hatch with open and closed pictures [A: a slide needs one
  picture and reads clearly from above]. `CompPhobosHatch` has no tick: how open it is follows from the saved ticks it began to open and
  to shut. The launch waits until it is open. Its leaves are fitted to the silo's picture: 0.8 by 1.6 cells each, shut 0.4 cells either
  side of the middle, sliding 0.7 out.
- **LK8, the ripple** [C]: a map's launches start at least 15 ticks apart [A].
- **Not saved**: a play in flight is lost on a save and load; the missile's hit still comes, as it is kept by the watchers' game component.
- **Not measured yet**: the cost with `perf.py` on the owner's colony, to be asked for before the Workshop upload.

## The satellite rocket on the kit (13 Dec 2026)

Framework 0.636.0 and Radio Framework 0.423.0: LK10, and the satellite rocket's half of LK9.

- **LK10** [C]: `CompProperties_PhobosLauncher` gains `look` and `bodyTexPath`. A launcher that names a look launches through the kit, in place
  of its `rocket` skyfaller and the 12 plain puffs and glow; one that names none launches as before, so no other mod's launcher changes [A].
- **One place for the launcher's parts** [C]: `LaunchKit.PlayFrom(launcher, look, body)` opens a hatch for a cold look and waits for it, and
  sets off a backblast for a hot one. The anti-satellite missile and the satellite kit's launcher both call it, so the rule is written once.
- **The rocket's look** [authored]: `PhobosRadio_LaunchRocket` in Radio's Defs, a heavier hot launch than the Framework's two: a flame 2.4 cells
  at the core (the missile's 1.6), a ground cloud of 24 puffs (14), a slower climb (0.0035 cells a tick a tick, 0.006), 300 ticks of play
  (240), a shake of 1.2 (0.8). The picture is the rocket's own, 2 by 3 cells and pointing up; its nozzle 1.35 cells below the centre, measured
  from the picture (the nozzle's foot at 95 % of its height) and the same as the skyfaller drew it.
- **The satellite silo has no backblast** [A]: adding one would hurt colonists near a silo that never hurt them, a gameplay change for the
  owner's word, not this slice's.
- **The old rocket stays, unspawned** [C]: `PhobosRocketLeaving` and its Def `PhobosRadio_RocketLeaving` are kept. A skyfaller is saved like
  any thing on a map, so a save made during its 60-tick climb holds one; the newest save holds none (`query-save.py search RocketLeaving`).
- **The budget's longest puff is a named figure** [C]: `LaunchRule.LongestPuffTicks` (600), which the map's budget counts every puff as
  living. A look asking for longer-lived smoke is refused at start-up, so it can never be under-counted. **Lifted again in Framework 0.639.0**:
  the budget now counts each play's puffs by its own look's longest life, so no limit is needed (see [the SAM](#the-sam-on-the-kit-13-dec-2026)).
- **Cost, stated before it was built**: nothing between launches. During one, on the map it is on and while on screen: at most 6 puffs a tick
  at Normal while the column is in view (about 150 ticks at a usual zoom before the rocket leaves the screen, so under 1,000 puffs) and one
  burst of 24, against the map's cap of 3,000; three meshes a frame. The skyfaller it replaces laid about 45 flecks in all. A satellite
  launch is rare (one a satellite), so the larger figure is spent seldom. Still to be measured with the rest of the kit.

## The SAM on the kit (13 Dec 2026)

Framework 0.639.0 and Radio Framework 0.426.0: the SAM's half of LK9.

- **The owner's cards of 13 Dec 2026** [O]: the SAM joins the kit by **"A moving play"** (the play learns to follow a flying thing, rather than
  the kit playing only the launch moment, which was the agent's lean), "and we could perhaps learn quite a bit from DMS (or its parent mod) in
  terms of how this should play out realistically"; and SAM launchers get a backblast: **"Yes, a backblast"**.
- **What Fortified's missiles do in flight, in our own words** (read 13 Dec 2026 [C]; no licence, so ideas only): its missiles mostly climb,
  turn onto a compass bearing and fly off the map, their hit decided as they leave; none chases a target across the map. The flame is turned
  to the nose, smoothed between ticks, grows a little with speed and flickers by about a tenth. The trail is laid evenly along the path from
  the nozzle's last place to its new one; each puff is pushed back by the flame, carries about a tenth of the missile's own speed, slows fast,
  rises a little, drifts with a wind made up for effects, is lit orange for its first few ticks and then turns grey, and stays after the
  missile is gone. The trail thins as thrust falls and stops at burnout. Turns build up to a limited rate, the nose overshooting a little;
  a "pop-up" kind climbs straight while its nose turns and then breaks onto its bearing; side jets puff while it turns.
- **Taken into the kit** [A]: the flame turned to the heading; the trail laid along the path (the column, generalised from a climb to any
  path); each puff carrying a tenth of the nozzle's speed (`CarriedShare`, [authored]); the flame wavering by about a tenth on two waves of the
  game's ticks (`Flicker`, [authored], so it stands still when the game is paused). The climb of the satellite rocket and the
  anti-satellite missile gains the last two as well.
- **Left for the owner's card** (`config/decisions.json`, `launch-looks-next`): side jets while turning, smoke drifting with a wind, a bigger
  burst at a hit, and the booster falling away. **Not offered**: a pop-up climb or a limited turn rate, since each would change the SAM's own
  flight, which raids and radar warnings are timed by.
- **How it is built** [C]: `IPhobosLaunchCarrier` (where a flying thing is, which way it points, whether it still flies) and
  `LaunchKit.Follow(map, carrier, look, launcher, flown)`. The play lights at the launcher as a hot launch does (flash, ground cloud, glow, and
  the launcher's backblast), then draws the flame behind the thing and lays the trail until the motor burns out (`playTicks`) or the thing
  stops flying. It has no body of its own: the missile draws itself. **It is never held back by the ripple** (LK8) [A]: the missile flies at
  once, and a launcher's own reload already spaces its shots. A cold look is lit hot when followed, and a SAM launcher naming one is refused at
  start-up.
- **The SAM** [C]: `CompProperties_SamLauncher.look` names its look; `PhobosSamMissile` is a carrier and saves the look it flies with. Its
  flight, speed (1.2 cells a tick), aim and hit are unchanged. The trail is not saved: after a load the missile takes it up again, lit and part
  burnt, with no second ignition. A launcher naming no look keeps the old puffs.
- **Three looks** [authored], one a missile size, in `AirDefence.xml`: a booster for 40, 50 or 60 ticks, then a sustain at 0.55 to 0.65 of
  full thrust, burning out after 300, 360 or 420 ticks (most missiles reach their target first). The nozzle lies 0.69, 1.21 and 1.67 cells
  behind the centre, measured from the pictures (its foot at 96 % of the height). The launcher's own launch sound plays, so the looks name none.
- **The backblast** [authored]: 3, 4 and 5 cells, 8, 10 and 12 damage at the edge, 90, 120 and 150 ticks' stun, by size. SAMs fire by
  themselves in a raid, so unlike the anti-satellite launcher no order warns first: the ring drawn while a launcher is selected, and the
  inspect pane, say where it reaches, and the setting **Launch backblasts hurt people** turns the harm off.
- **The budget counts each play by its own look** [C]: the map's puffs alive end when that play's longest-lived puff would, not all at 600
  ticks. A SAM's short-lived trail is no longer counted as a rocket's, so SAM trails thin later in a raid, and the 600-tick limit on a look is
  lifted.
- **Cost, stated before it was built**: nothing while no missile flies. A short-range missile's trail lays about 3 puffs a tick at full thrust
  (size 0.7 at 0.6 of its size apart, at 1.2 cells a tick) living 200 ticks, so about 600 alive; the medium and long about 2 and 1.5 a tick,
  living 280 and 320. At Normal, four to six missiles in the air are drawn in full; past 2,100 puffs (70 % of 3,000) new ones live half as long
  at twice the spacing, and at 3,000 each missile lays one a tick. **The worst case**: four short-range launchers with ready racks fire a
  missile every 45 ticks each, so about seven missiles fly at once; they ask for about 4,000 puffs alive and are held at the cap of 3,000. Each
  missile adds three meshes a frame while on screen, and nothing is laid off screen. Still to be measured with the rest of the kit.

## Smoke in the wind (13 Dec 2026)

Framework 0.642.0. **The owner's card of 13 Dec 2026** [O], answering `launch-looks-next`: "Go with wind drift for the next look", then "You can
proceed with another slice or two after that too, as far as you can proceed".

- **Honest wind, not a made-up one** [C]: Fortified drifts its smoke with a wind made up for effects. Ours reads the map's own wind through
  `PhobosWind`, as the flares and machine smoke already do: the game's wind speed, as knots by Combat Extended's mapping, and Combat
  Extended's wind direction when it is loaded (so smoke leans the same way as its bullets and fires), or the Framework's own wandering one
  without it (the shared rule "Honest data, not dice": the speed is the game's, and the direction is Combat Extended's or kept by its rule).
- **How fast** [authored]: `WindRule.SmokeDriftPerKnot`, 0.05 cells a second for each knot. A real knot is half a metre a second, which on the
  map would sweep smoke off before it could be seen; this is a picture's figure. An ordinary breeze (8.5 knots) leans smoke about 0.4 cells a
  second, so a column's 8 seconds of smoke lean about 3 cells downwind; a gale (44 knots) about 2.2 cells a second.
- **Every puff of every launch drifts**: the column, the ground cloud and the cold launch's gas, on top of their own push. The rising missile
  and the flame do not.
- **Cost, stated before it was built**: one read of the map's wind a tick while a launch plays (a look at the map's components, and Combat
  Extended's direction by name), and one sum a puff. Nothing between launches, and no more puffs than before.

## A burst at a hit (13 Dec 2026)

Framework 0.644.0 and Radio Framework 0.430.0. **The owner's card of 13 Dec 2026** [O], asked which looks next: "A bigger burst at a hit", "Side
jets while turning" and "Booster falls away", all three, in that order.

- **What it is** [C]: a look's "at its end" block (`burstSize`, `burstFireballs`, `burstSmoke`, `burstSparks`, `burstLifeTicks` and two
  colours), played by `LaunchKit.Burst(map, at, look, scale, carry)`: the game's explosion flash at twice the size, the kit's glow, fireballs
  (the kit's lit fleck, 40 ticks) going on with half the missile's motion, dark smoke balls going on with a quarter of it and drifting with
  the wind, and the game's sparks. A look with no `burstSize` has none.
- **Learnt from Fortified, in our own words**: its intercepts are a white flash about ten cells across, a few fireballs, a glow, several smoke
  balls and sparks, and the debris carries the incoming missile's momentum. **Not taken**: debris, which would want pictures.
- **The SAM** [C]: a hit plays its look's burst in full with its hit sound; a miss or a lure (it bursts beside the aircraft, self-destructing)
  plays it at half, with no sound. A launcher naming no look keeps the old glow and puff. Sizes [authored]: 2.5, 3.5 and 4.5 cells, with 3 to
  5 fireballs and 5 to 8 smoke balls by missile size.
- **Cost, stated before it was built**: once a missile, at its end, on screen only: a flash, a glow, up to 5 fireballs (not counted: they last
  40 ticks) and up to 8 smoke balls counted against the map's budget and shrunk by it like any burst (`LaunchRule.BurstCount`). A raid's few
  dozen missiles add a few hundred puffs at most, spread over the raid.

## Side jets (13 Dec 2026)

Framework 0.645.0 and Radio Framework 0.431.0, the second of the owner's three picks of 13 Dec 2026 ("Side jets while turning"; asked, the agent
said our SAMs steer smoothly, so they would show only now and then).

- **What it is** [C]: in a moving play, while the thing's heading swings by more than `sideJetTurnDegrees` a tick (2) [authored], a small white
  puff pulses every `sideJetEveryTicks` (3) at its nose and one at its tail, on opposite sides, as attitude jets push a nose round: turning
  right, the nose's jet fires to the left and the tail's to the right. The puffs drift with the wind like the rest. A look has them with a
  `sideJetSize`; the SAMs' are 0.35, 0.5 and 0.65 cells [authored].
- **Learnt from Fortified, in our own words**: paired jets at nose and tail firing opposite ways, pulsing small white puffs, while it turns.
  **Not taken**: their braking burst and the pod thrown off after the turn, since our missiles neither brake nor tip over from a climb.
- **When it shows**: a SAM steers at its target each tick, so its heading swings sharply mostly near a moving target, or as it turns after a
  target that crossed its path. Off screen and at the budget's heaviest pressure it lays none.
- **Cost, stated before it was built**: one angle a tick a moving play, and at most two puffs every 3 ticks while it turns sharply, counted
  against the map's budget.

## The booster falls away (13 Dec 2026)

Framework 0.647.0 and Radio Framework 0.433.0, the last of the owner's three picks of 13 Dec 2026 ("Booster falls away").

- **What it is** [C]: a look can name a stage picture and a booster picture (`stageTexPath`, `boosterTexPath`). When the booster's burn
  ends (`boosterTicks` after ignition), the body's picture becomes the upper stage, the nozzle and its flame move up to the joint
  (`stageNozzleBelow`), and a small ring of gas marks the parting. The booster coasts on with the speed it had, slows, falls back, drifts
  aside and tumbles as it fades, over `boosterFallTicks` (90) [authored]. A look with a stage picture and no booster burn is refused at
  load.
- **The satellite rocket** is the one look with it: its booster burns 90 ticks [authored], about 15 cells up, and the stage then flies on
  at 0.7 of its thrust [authored]. Its two pictures are cut by script (`assets/phobos-radio/cut_rocket_stages.py`) from the rocket's own
  picture, at the middle of the dark band at its stage joint: **agent choice**, made overnight instead of the two paid pictures the agent
  first described, since a cut costs nothing and matches the rocket exactly. A paid redraw of either stays open if the cut looks wrong.
- **Not taken**: the booster lying on the ground afterwards, or doing damage where it lands. It is a picture only, and is gone before it
  would land.
- **Cost, stated before it was built**: one check a tick a play until it stages; then one more picture drawn a frame for 90 ticks, and six
  puffs once, counted against the map's budget. The two pictures are made once and kept.

## Propellants (13 Dec 2026)

Framework 0.651.0 and Radio Framework 0.439.0. **The owner's card of 13 Dec 2026** [O], asked what next: all four of "Propellant chemistry",
"Hear launches on radio", "Night glow lights ground" and "Cold, humid air: longer trails", taken in that order; and for the satellite rocket,
"Kerosene + oxygen".

- **What it is** [C]: a `PhobosPropellantDef` holds a motor's flame, smoke and lit-glow colours, an ignition colour fading into the smoke
  over its first ticks, an igniter's flash colour, and how much humid air thickens its smoke (`humidThickens`). A look that names one
  (`propellant`) takes its colours from it, whatever the look sets itself.
- **The four**, colours from how each is seen to burn, every figure authored [authored]:

| Propellant | Flame | Smoke | At ignition | Humid air |
| --- | --- | --- | --- | --- |
| Aluminised solid (ammonium perchlorate, aluminium) | white-yellow | thick white | nothing of its own | thickens it most but one (0.5) |
| Kerosene and liquid oxygen | orange | thin grey | a dark, sooty puff and a green igniter flash | a little (0.2) |
| Liquid hydrogen and oxygen | faint blue, almost unseen | steam, thin | nothing of its own | the most (0.7) |
| Hypergolic (hydrazine, nitrogen tetroxide) | pale orange | thin, warm grey | a reddish-brown puff | hardly (0.1) |

- **The chemistry** [textbook]: an aluminised solid's exhaust carries aluminium oxide dust and hydrogen chloride, which draws water from
  the air into a white acid mist; kerosene's flame is orange from glowing soot, and a kerosene engine is lit by a pyrophoric igniter (a
  mix of triethylaluminium and triethylborane) that burns green; hydrogen leaves only water, whose steam condenses in wet air; nitrogen
  tetroxide is in balance with reddish-brown nitrogen dioxide.
- **Humid air is an approximation** [authored]: the game has no humidity, so `LaunchRule.Humidity` takes the wettest of the climate (the
  tile's yearly rainfall against 2,500 mm), rain falling now (0.7, up to 1 in a downpour), and the open ground's wetness (up to 0.8). It is
  read once, as the motor lights. A puff then grows by up to `humidThickens` and grows denser by half of that.
- **Who burns what** [A, the satellite rocket O]: the kit's two own looks, the hot tube and the cold silo, and the three surface-to-air
  missiles burn the aluminised solid; the satellite rocket burns kerosene and liquid oxygen. Hydrogen and the hypergolic pair are there for
  any later rocket or another mod.
- **Not taken**: the burst at a hit keeps its own colours, since a warhead's fire is not its motor's; side jets stay white gas.
- **Cost, stated before it was built**: one humidity reading as a motor lights, and a colour blend for each tick's puffs; nothing is laid
  that was not laid before.
- **Where the fuel itself would come from** is designed in [fractional-distillation.md](../machines-and-chemistry/chemistry.md#fractional-distillation-crude-oil-split-into-its-cuts-in-dthorga-chemistry-13-dec-2026) (13 Dec 2026): rocket
  kerosene from a still or a crude column, and liquid oxygen from a cryogenic air plant, when D'thorga Chemistry is active; without it, the
  rocket needs no fuel, as now [O].

## Launch telemetry (13 Dec 2026)

Radio Framework 0.442.0, the second of the owner's four picks ("Hear launches on radio"). **The owner's cards of 13 Dec 2026** [O]: which kit hears
it, "S/X Dual Feed with the option for UHF Telemetry for those with lesser technology"; how the colony is told, "Notice layer, quiet"; and the
missiles' part, "Own missiles on scope", a slice of its own after this one. **The agent's reading** [A, for the owner to revise]: the rocket sends
on both bands at once, so a colony with the X-band kit hears the strong S-band telemetry and one with only base stations hears the UHF beacon.

- **What it is** [C]: a satellite launch starts `LaunchTelemetry`. Every 250 ticks (about 4 seconds at normal speed) its home's powered
  stations listen for the rocket's telemetry set (`PhobosRadio_RocketTelemetryRadio`: S-band and UHF, 5 W into 0 dBi each [authored]), each by
  the one link budget, as a satellite overhead at the rocket's distance. The best downlink margin decides who hears it.
- **S-band is new** (`PhobosRadio_SBand`, 2,200 to 2,290 MHz, the space research and operation services' space-to-Earth allocation [to the
  agent's knowledge, unverified]). It takes the X-band's upgrade figure, so the X-band receiver and the dish's X-band feed cover both, as a
  ground station's dual S/X feed does. No new kit.
- **The flight** (`TelemetryRule`) [authored, a labelled simplification]: it climbs towards 200 km as 1 − e^(−t/180 s) and flies downrange at
  12 m/s², over a round planet, so it sinks below the pad's horizon after about eight and a half minutes, near what a launch site sees of a
  real one. That flight runs four seconds a tick, so it lasts about two minutes at normal speed.
- **What the colony hears**: by the figures, a dish's S-band telemetry stays strong to the horizon, and a base station's UHF beacon fades
  sooner. Both are worked out by the link budget, not set.
- **How it is told** [O]: one notice kind, `PhobosRadio_LaunchTelemetry` ("launch telemetry", under radio on the mailbox's Senders page),
  quiet by default (kept in the reports folder), and a radio log line under Watch: once when it is first heard (the station, band, dBm and
  distance), once when it is lost (after how long, how far, how high, and whether below the horizon or too faint), or once that nobody heard it,
  saying which kit would.
- **Simplifications, labelled**: only the launching home listens; its antennas are weighed as if the rocket stood overhead, whatever its angle;
  only the downlink is weighed; nothing is saved, so a game loaded mid-flight hears no more of it. The anti-satellite missile sends none.
- **Cost, stated before it was built**: nothing while no rocket flies (one empty-list check every 250 ticks). In a flight, about 30 looks,
  each one link budget for each of the home's powered stations, which are read once a flight.

## Our missiles on the scope (13 Dec 2026)

Radio Framework 0.443.0, the missiles' half of "Hear launches on radio". **The owner's card of 13 Dec 2026** [O]: "Own missiles on scope", since
enemies field no surface-to-air missiles yet; and the owner's word the same day, **"We will be introducing enemy SAMs, soon"**.

- **What it is** [C]: `MissilesInFlight` holds every surface-to-air missile flying over a map, of any side: each joins as it spawns and leaves
  as it despawns, so nothing scans a map for them. On the radar scope's colony view, each of the colony's own shows as a small diamond with a
  stroke along its heading, and a thin line to what it flies at. The battery guides them, so they show whether a radar sees them or not.
- **For the enemy's, when they come** [A]: a radar-guided missile in flight is on D'thorga Framework's one list of emitters, as its guidance
  link (the radar's commands up and its transponder's answer down, counted at the missile, 2,900 to 3,100 MHz and 1,000 W [authored]; the
  guiding radar itself is not placed [simplification]). Every reader of that list today takes only jammers or leaves the colony's own side out,
  so ours change nothing; an enemy's would be heard by the colony's direction finding. **What enemy SAMs will still need**: an aircraft's
  warning receiver reads emitters over the world map, not a map's, so a warning while one of our aircraft flies over an enemy's map is a
  small follow-up there. **Built in Radio 0.453.0** ([enemy batteries on a town's map](../signals-and-defence/radar-and-air-defence.md#rd14-on-the-map-as-built-radio-04530-framework-06620-13-dec-2026)): over a map, the warning receiver now hears a battery's radar and its launches.
- **Cost, stated before it was built**: a set add and remove a missile; the emitter list reads the set at most once a second a map; the scope
  draws a few lines a missile, only while it is open on the colony view.

## Night glow on the ground (13 Dec 2026)

Framework 0.655.0 and Radio Framework 0.445.0, the third of the owner's four picks of 13 Dec 2026 ("Night glow lights ground").

- **What it is** [C]: a look with a `groundLight` (cells) lights the ground round its launcher as it ignites, through the game's own light
  grid, so colonists, plants and the dark all see it, not only the screen. It lights only when the sky is dark (the sky's light under 0.5,
  dusk and darker [authored]) and the pad is under an open sky. It burns at its full radius for the first half of `groundLightTicks`, at 0.6
  of it for the second half, then goes out [authored].
- **Its colour is the flame's**, as bright as the flame is solid, so it follows the propellant: kerosene lights the pad orange, an aluminised
  solid white-yellow, and hydrogen's faint flame lights little.
- **The figures** [authored]: the satellite rocket 14 cells for 180 ticks; the surface-to-air missiles 7, 8 and 10 cells for 90 ticks; the
  kit's hot tube 9 cells for 90 ticks and its cold silo 6 cells for 60.
- **Not taken**: a light that climbs with the rocket. Each move relights the ground, and a climb leaves the pad's area in a second or two.
- **Cost, stated before it was built**: at most three changes to the light grid a launch (lit, dimmed, out), each relighting about the
  light's radius round the pad, and none by day or under a roof. Nothing is saved: a game loaded mid-launch starts with no light.

## Trails in cold, wet air (13 Dec 2026)

Framework 0.657.0, the last of the owner's four picks of 13 Dec 2026 ("Cold, humid air: longer trails").

- **What it is** [C]: a launch's smoke column and ground cloud last longer in cold, wet air, read once as the motor lights. A motor's exhaust
  is full of water vapour, which condenses into cloud the colder and wetter the air, as breath does on a winter morning
  (`LaunchRule.TrailPersistence`). Nothing longer at 10 °C or warmer, or in dry air; the full effect at -20 °C or colder in saturated air
  [authored].
- **By propellant**: the longest is up to 1 + 1.5 times the propellant's `humidThickens` [authored], so hydrogen's trail, nearly all water,
  can last about twice as long; an aluminised solid's 1.75 times; kerosene's 1.3; a hypergolic's 1.15. Humidity is the same approximation as
  the thicker smoke's (rainfall, rain, wet ground).
- **A labelled simplification**: high above, a contrail forms by the same rule (the Schmidt-Appleman criterion), but a launch's trail on the
  map is drawn near the ground, so the ground's air is read.
- **The budget counts it**: a play's puffs are booked for their longer life, so the map's smoke budget still presses when it should.
- **Cost, stated before it was built**: one temperature reading as a motor lights; then a multiplication a tick.

## Launch weather (13 Dec 2026)

Framework 0.663.0 and Radio Framework 0.454.0, test row 2460. **The owner's card of 13 Dec 2026** [O], picking what to build next: "Launch
weather rules", offered as "real launch rules, applied honestly with no dice: no launch in high wind, a storm with lightning, or air too cold
for the seals".

- **Three holds, by danger** (`LaunchRule.Hold`, game-free, with its tests): **lightning**, while the weather has lightning in it and for 30
  game minutes after the weather that had it ended, as the US Eastern Range's lightning launch commit criteria hold a launch for 30 minutes
  after lightning within 10 nautical miles [S: 45th Weather Squadron]; a map is well inside that, so any lightning over it counts. **Wind**:
  the pad's wind in knots (`WindRule.KnotsForGameWind`, the game's wind on the Beaufort scale) over the launcher's limit, 30 knots for the
  satellite rocket [authored, near the ground-wind limits real launchers publish]. **Cold**: below its look's propellant's `coldestCelsius`.
- **The propellants' cold limits**: aluminised solid 2 °C [S: the Space Shuttle's launch commit criteria after the Rogers Commission, 36 °F
  for the solid boosters' joints]; kerosene and oxygen, and hydrogen and oxygen, -10 °C [authored]; hypergolic -9 °C, a margin over nitrogen
  tetroxide's freezing point of -11.2 °C [textbook].
- **Where it is**: `CompPhobosLauncher` gains `LaunchBlock.Weather`, read only for a launcher whose properties name `weather` limits; the
  satellite silo does. Missiles and SAMs never hold. The button stays in view, greyed with its reason and figures (the shared rule).
  The planner already waits a day for a launch's window when it is refused (`SpacePlans`), which is what a scrubbed launch does.
- **What a weather with lightning is**: one whose event makers include the game's lightning flashes or strikes (`LaunchWeather`), read once
  for each weather.

**The four questions.** **Lets** a launch be planned around the weather. **Stops** launching through a thunderstorm, a gale or a hard frost.
**Changes** when a colony launches: it watches the sky and waits for a window. **Noticed by** the planner (a held launch's message, its window
a day on) and the Launch button. **Risk**: none; nothing is lost, only time, so no setting [A].

**Cost**: a few reads (the weather's two kinds, the wind, the temperature) when the button is drawn or a launch is asked; one look at a
weather's event makers the first time it is seen.

**Not built, and why**: winds aloft and wind shear, which real rules also hold for, because the game holds no figure for the air above a map
(the shared rule, honest data: leave it out rather than invent it); thick cloud and rain, which the game's weather does not separate well
enough from lightning.

**What a next game would need**: `LaunchRule.Hold` is game-free; a game gives its own lightning, wind and temperature readings.

**Flashstorms count too** (28 Dec 2026, Framework 0.914.3, test row 3188). A flashstorm is a game condition beside the weather, with strikes of its own
every 8 to 20 game minutes for about two hours [C: `GameCondition_Flashstorm`], so the first build, which read only the weather, let a launch go up
through one. The owner's cards of 28 Dec 2026 [O]: launches, "Hold, and 30 min after" (offered beside: only while it lasts; leave it); the sling, "Ground
lifts too" (offered beside: leave it), which does what a thunderstorm does there: a warning, and strain on the hook's mount if the lift goes ahead. **Its end** is
worked back from the half day without rain that the game sets as one ends, so nothing is saved. **A water drop is not held for a flashstorm** [A, for the
owner to revise], though a thunderstorm holds it: a flashstorm lights fires, and the drop is what fights them. **A psycast's flashstorm** holds launches as well.

## The owner's cards of 12 Dec 2026

- **The order** [O: "Kit with the ASAT first"]: the kit is built with the anti-satellite missile as its first user; the satellite rocket
  and the SAM move onto it in the next slice (LK9).
- **The smoke setting's default** [O: "Normal"]: up to 6 puffs a tick a missile, 3,000 on a map, smoke about 8 seconds. Its label is the
  agent's (**Launch smoke**), for the owner to revise.

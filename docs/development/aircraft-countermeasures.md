# Aircraft countermeasures: flares and chaff worth seeing, and worth having (6 Dec 2026)

**Status (6 Dec 2026):** what exists is built by earlier records (the magazine in Framework 0.180.0, today's flares and chaff in
Framework 0.326.0, untested). **ACM1 to ACM8 are built** (Framework 0.479.0, on the owner's go of 6 Dec 2026 for the whole research
round): not yet tested in game, test row 1952; **a `perf.py` recording before and after is owed** (the owner was asleep). Two parts of them
waited for later slices: chaff on the colony's radar scope (ACM6) and the missile-warning tone (ACM7); both are now built (below).
**ACM16 and ACM17 are built** (Framework 0.480.0, test row 1953; Vehicles 0.141.0 and Patches 0.59.0, test row 1954). **ACM9 to ACM13,
ACM15 and ACM18 are built** (Framework 0.482.0, slice 12, test row 1957; a `perf.py` recording before and after is owed). **ACM14 is built**
(Framework 0.483.0 and Radio 0.237.0, slice 13, test row 1958). **The missile-warning tone and a lured missile chasing its flare are built**
(Framework 0.502.0, on the owner's card of 6 Dec 2026 "Now"): not yet tested in game, test row 2005. **Chaff on the colony's radar scope (ACM6) is
built** (Framework 0.502.0 and Radio 0.259.0, the same card): not yet tested in game, test row 2007. Nothing from slice 12 is owed now. The other rows are not built, and their slices come in the round's order.

The owner, 6 Dec 2026 [O]: **"The countermeasures on aircraft are way too dim. Perhaps we can garner inspiration from the modder,
potemkinvillager? I don't know what his countermeasures are like but I know anything military-styled by him is top-notch,
regardless."** Asked which they meant, looks or play: **"Both: looks and what they do. It's like these really, REALLY, dim LED lights
that are shoved out behind the aircraft, no trail, no smoke, nothing XD"**.

Potemkin Villager's mods ship their C# source in their folders, so his flares were read from that and his XML, never run or copied; what
follows describes them in our own words. **Everything we build is our own art and code, never his assets.**

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise; [authored] a gameplay figure of ours.

## Before you start

- **Our flares today** (`src/PhobosFramework.Vehicles/Service/VehicleMotionFx.Lights.cs:131-210`, figures in `VehicleEffects.xml:71-82`):
  6 a salvo, each one soft layer of the game's fire glow (1.3 cells), moving flat for 4 seconds, **no light on the ground**, a smoke
  puff at most every 15 ticks, 14 chaff sparks, **no sound**. They move only while the aircraft is on screen, so they freeze or vanish
  when it leaves the view. **They are drawn only for a button salvo on the Harrier, Prowler, A-10 and Su-25**, and nothing is drawn on
  the world map.
- **What ours do today** (`src/PhobosFramework.Vehicles/Service/AirCombat.cs`): on the world map, automatic on a launch by The Dead Man's
  Switch – Expedition's air defence or our own enemy skies, the hit chance ×0.6 (×0.85 without the warning receiver) and lock time ×1.5
  **for as long as cartridges last**. On a map, a button only: +0.25 dodge for 10 seconds. **No automatic salvo on a map, no missile
  ever lured, flares and chaff not told apart.** The Hind, UH-60, C-17, C-27J, Chinook and Caracal never fire ours on a map.
- **Our own SAM batteries ignore countermeasures**: they pass a fixed 0.8 for any aircraft and a fixed 1.0 for jamming
  (`src/PhobosRadio/Services/AirDefence.cs:343`; `samAircraftTargetFactor`, `RadioDefs.cs:1133`). A raider's flares never lower their
  chance; jamming only shortens how far their fire-control radar sees.
- **Two flare systems on some aircraft today**: Potemkin Villager's own flares are fitted on his Prowler, Hind, Mongoose, Chinook,
  Caracal and Griffon (a "Self-Protection Suite" or flare dispenser upgrade). The Prowler has two flare buttons and the two dodge bonuses
  stack; the Hind, Chinook and Caracal carry two stocks; **the Griffon is outside our tie-in altogether**. (As of 6 Dec 2026. Since then his is
  the one stock on each of his aircraft we tie into, the Griffon, C-130, C-295, Apache and Alligator among them.)
- **No record of ours planned better looks, luring on a map, chaff on radar or a sound.** Earlier records: `vehicle-effects.md` slice 3
  (built in Framework 0.326.0; test row 604, not yet passed), `archive/vehicle-avionics.md` A16 (the magazine), `air-defence-tie-ins.md`
  AD3 (The Dead Man's Switch's air defence), and RD12 and RD24 in [radar and air defence](radar-and-air-defence.md) (not built).

## His flares, and ours, side by side

| | Ours today | Potemkin Villager's |
| --- | --- | --- |
| When | World map: automatic on a launch. Map: a button, on four aircraft | Map: a button, and an "Automatic flares" switch (off for the player by default, always on for other factions): a guided missile within 40 cells, or a shot launched at the aircraft |
| What a salvo does | Flat factors (above); nothing is lured | A guided missile coming for the aircraft is lured to a flare at 0.8 a salvo; an unguided rocket is pulled to a flare at 0.5; dodge at least 0.5 while flares are out |
| Flares and chaff | One cartridge for both; chaff only matters to world-map lock time | Flares only |
| Stock | 60 to 240 cartridges by aircraft, 2 a salvo, made at the parts bench, topped up by haulers | 72 (Griffon 48), loaded with chemfuel by colonists; 12 a salvo; a cooldown of 150 ticks |
| Look | One soft glow, 1.3 cells, moving flat | A small pure-white core on a larger warm halo, both glowing; fanned out like wings |
| Light on the ground | None | A moving light on each side (radius 7) that really lights the ground at night |
| Motion | Flat, 4 seconds | Keeps most of the aircraft's speed, thrown sideways, then falls from the aircraft's drawn height towards the ground, shrinking, over about 5 seconds |
| Trail | A broken puff | Thick, continuous smoke trails |
| Sound | None | A launch sound |
| World map | Simulated, nothing drawn | Nothing |
| Off screen | Flares freeze or vanish | They keep going on their own |

**Other countermeasures installed, for comparison**: The Dead Man's Switch – Expedition gives its *attacking* missiles chaff and decoys
(breaking a lock on the world map; messages only, nothing drawn). Combat Extended and Fortified Features Framework have *illumination*
flares (Fortified's shell lights a radius of 14), a useful yardstick for light. Vehicle Framework, Vanilla Vehicles Expanded, RimThunder
and IRBM have none.

## The owner's cards (6 Dec 2026)

| Card | Chosen | Not chosen |
| --- | --- | --- |
| **"Too dim": which** | **Both: looks and what they do**, with the owner's words above | How they look (glow, light, smoke, fall; play unchanged); what they do (the looks secondary) |
| **Two flare systems on one aircraft** | **One stock: his.** Where his suite is fitted, our dispensers are not offered; our world-map side (he has none) spends from his flare count through the tie-in, so one magazine, one button, no stacking. Our new look and sums cover the aircraft that have only ours: Harrier, A-10, Su-25, UH-60, C-17, C-27J | **Both, ours off the map**: two stocks; ours works only on the world map. **Ours replaces his**: overrides another author's working feature, which our rules avoid |
| **An effects kit in the Framework** (in [three frameworks to gather](frameworks-to-gather-2026-12-06.md)) | Not chosen: these looks are built within today's effects code (`VehicleMotionFx`, `PhobosFx`) | |
| **Automatic dispensing on the player's own aircraft** | **Off by default**, as his: the player presses the button or switches automatic on, per aircraft | On by default (the agent's lean: missiles come fast, cartridges are cheap; the switch turns it off per aircraft) |
| **Flares starting fires where they land** | **A setting, off by default**: flares that reach dry ground can start a fire, only for players who switch it on | Not at all (the agent's lean): flares burn out before the ground, as his do |

## The looks (ACM1 to ACM8)

All under the existing "Vehicle effects" setting, which already thins or switches them off. Every figure [authored].

| Row | What | Notes |
| --- | --- | --- |
| ACM1 | **A white-hot core on a halo** | Two glow textures of our own, drawn by a script as soft radial gradients (no paid art): a small saturated white core (about 0.4 cells) over a warm halo (about 1.6 to 2 cells), with a flicker **Built (Framework 0.479.0): `PhobosGlow.DrawCore` (0.45 cells) on `DrawHalo` (2 cells), radial gradients drawn in code, a flicker from noise.** |
| ACM2 | **Light on the ground** | An invisible light per dispenser side, moved to the middle of that side's flares at most every 15 ticks, cleared on load, never under a roof, never spawned from `PostSpawnSetup` (our rule). Radius about 7, as his; Fortified's illumination shell (14) is the upper yardstick **Built: one custom light a side (`GlowGrid.RegisterCustomGlower`), radius 7, moved every 15 ticks, none under a roof; the game saves none, so a load starts dark.** |
| ACM3 | **They fall away** | A flare keeps most of the aircraft's speed, is thrown out to the side, fans away from the others, then falls from the aircraft's **drawn** height (raised and scaled for a flying aircraft) towards the ground, shrinking as it burns, about 5 seconds **Built: thrown at 3 cells a second, 0.7 of the aircraft's speed kept, falling over 5 seconds from the drop our shadow uses (`FlightPathRule.ShadowOffset`; another flight mod's by its climb and 6 cells), shrinking to 0.4.** |
| ACM4 | **A continuous trail** | A smoke puff every 2 to 3 ticks per flare, curving with the fall and drifting on the wind **Built: a puff every 2 or 3 ticks per flare on screen, thinned by the effects level, drifting downwind.** |
| ACM5 | **They live on their own** | Once out, flares move every tick from a list on the map and are drawn by their own place, not the aircraft's, so they keep going when the aircraft leaves the view **Built: `MapComponent_PhobosFlares`, which does nothing while none are out.** |
| ACM6 | **Chaff that hangs** | A glinting cloud that blooms, hangs and drifts on the wind for some seconds, spreading thinner; and **on the radar**: a chaff cloud shows on the colony's scope (over the map) as a short-lived cluttered patch, which is what it is for **Built in part: the cloud (blooms over 1 second to 3 cells, hangs 8, drifts 0.4 cells a second, 12 glints). The radar scope's clutter waits for luring (ACM9 to ACM13).** **Built (Framework 0.502.0, Radio 0.259.0): the flares' map component lists each
cloud as a radar sees it (`ChaffClouds`: where, how wide, how dense, as drawn), and a colony's radars place them as they place what flies
(`ChaffOverMap`: while a radar of the map works, within its burn-through range where it is jammed). The scope's colony scale draws each as
16 speckles [authored] spread over the cloud's width (never under 4 pixels), flickering, as bright as it is dense. Read only while the scope
is open on that scale; nothing while no chaff hangs. It hides nothing on the scope: what flies behind it still shows [A].** |
| ACM7 | **Sound** | A launch pop for each cartridge; for the player's own aircraft, **a missile-warning tone** when a guided missile is launched at it. Made by script as the over-the-horizon radar's sweep was, or a game sound where one fits [A]; no paid sound **Built in part: each cartridge's pop, the game's `Shot_IncendiaryLauncher` at 0.6 [A]. The missile-warning tone waits for luring, where a missile launched at the aircraft is known.** **Built (Framework 0.502.0): the tone (S247),
made by arithmetic with ffmpeg as the over-the-horizon radar's sweeps were (`assets/phobos-sounds/make_missile_warning.py`): soft pulses of a
1,150 Hz tone, ten a second for 1.5 seconds [A], level with the game's letter bell. Played on the camera for the player's own aircraft: over a
map being looked at, when a guided shot is launched at it in the air and its receiver hears the launcher (a jammed one stays quiet); on the
world map, at each launch its receiver warns of. One tone in two seconds for one aircraft (`LaunchWarning`).** |
| ACM8 | **On the world map** | A brief flash on an aircraft's world icon when it dispenses, so a fight seen from the world map shows **Built: `KitGlobe.Flash` on the aircraft's world object when it dispenses in flight.** |

**One cartridge, one flare or one chaff bundle** [A]: today 2 cartridges draw 6 flares, which does not square with the magazines (the
A-10's 240 are meant as real cartridges). A salvo becomes a **programme**: a short one (a few cartridges over about a second) and a
long one (more, over about two seconds), chosen per aircraft [authored counts].

## What they do (ACM9 to ACM15)

| Row | What | Notes |
| --- | --- | --- |
| ACM9 | **Automatic dispensing on a map** | A shot or missile launched at an aircraft starts a salvo, behind a switch on each aircraft, **off by default on the player's own** [O]. Other factions' aircraft always dispense automatically, from their own stock (they are stocked with 25 to 75% of a magazine today, `CompPhobosDispensers.cs:118-131`) **Built (Framework 0.482.0): a switch on each aircraft, "Automatic chaff and flares", off on the player's; any shot at an aircraft in the air starts a salvo unless one is in the air. Under Combat Extended the shot is first seen as it reaches the aircraft, so the salvo goes then [A].** |
| ACM10 | **Each guided threat has a seeker kind** | Heat-seeking, radar-guided, or neither (command-guided, laser). **Flares lure heat seekers; chaff lures radar-guided ones.** Our SAM batteries' missiles are given their kind in their Defs; The Dead Man's Switch's, Fortified's and IRBM's are mapped in their tie-ins; another author's guided projectile whose kind is unknown is treated by its class (a name with "Guided" or "Homing" counts as guided, as his do) and as heat-seeking [A] **Built (Framework 0.482.0): `PhobosSeekerExtension` on a projectile's Def, else "Guided" or "Homing" in its name or class counts as heat [A]. DMSE's Stinger is heat and DMS's 9M311 radar (command-guided by its tracking radar, the nearest lure [A]), in `Patches/Seekers.xml`. Our own batteries' missiles are not projectiles (`PhobosSamMissile`), so their kinds come with ACM14. Fortified and IRBM have no anti-aircraft projectile in the owner's list today.** |
| ACM11 | **Luring** | A guided projectile coming for the aircraft gets one roll per salvo, by its seeker kind against what was dispensed, better with the warning receiver's cue than "by eye" late. A lured one re-aims at the flare or chaff point and is drawn chasing it. One rule in the Framework core's `Rules/`, with tests, for map and world map alike **Built (Framework 0.482.0): `LureRule` in the core's `Rules/`, seven tests; one roll per shot, 1 - (1 - each)^bundles, each bundle 0.35 for a flare and 0.3 for chaff [authored], halved without the warning receiver's cue. A lured shot is sent to a miss cell beside the aircraft (vanilla) or passes through (Combat Extended); it is not drawn chasing a flare yet [A].**
**Built (Framework 0.502.0): over a map a lured shot flies at the flare (a heat seeker or a rocket) or chaff bundle (radar) of the salvo nearest
the aircraft, within 14 cells [authored], where it will be when the shot arrives, by the shot's speed and the flare's drift in a straight line
with no drag [A] (`MapComponent_PhobosFlares.TryLurePoint`); a cell beside the aircraft where none is out yet. A straight flight at a led point,
not a homing turn [A]. Combat Extended's shots still pass through; our own batteries' missiles still burst beside the aircraft.** |
| ACM12 | **Unguided fire** | Rockets aimed at the aircraft may go for a flare instead; the dodge bonus lasts while flares are in the air, not a fixed 10 seconds **Built (Framework 0.482.0): a rocket ("Rocket" in its defName) may go for a flare at 0.15 a bundle [authored]; the dodge bonus lasts the programme's seconds plus the flares' burn.** |
| ACM13 | **The world map by the same rule** | Each missile launched at an aircraft in flight is a roll by ACM11's rule, replacing the standing ×0.6, which today holds for as long as cartridges last whether or not a salvo was spent **Built (Framework 0.482.0): each launch on the world map rolls by `LureRule` against the salvo just spent; the standing x0.6 is gone. A lured missile sends a message and does nothing.** |
| ACM14 | **Our own SAMs honour countermeasures** | Our battery's missile is a guided projectile on the map, so ACM11 applies to it directly; the fixed 0.8 and 1.0 (`AirDefence.cs:343`) give way to the seeker roll and jamming by the one emitter model (GAT5). Raiders' aircraft dispense against our batteries **Built (Framework 0.483.0, Radio 0.237.0): the launcher's Def names its missile's seeker (`CompProperties_SamLauncher.seeker`): medium and long range Radar (the Hawk's semi-active homing; the S-75's command guidance by a radar chaff blinds [A]), short range Heat (the Rapier's tracker follows the missile's own flare, which decoy flares confuse [A]; it is the only one that fires over the map). At a launch at an aircraft, `AirTargets.ShotAt` lets it dispense by itself (any raider's); on arrival, `AirTargets.Lure` gives the LureRule chance while its salvo is in the air, one roll, and a lured missile bursts beside it with a message. Behind the Radio setting "Chaff and flares can draw your missiles off", on. The 0.8 target factor stays as the aircraft's own evasion [A]. Jamming already reaches the batteries through the emitter list (slices 8 and 9): a jammed fire-control radar does not launch beyond its burn-through range unless its camera holds the track.** |
| ACM15 | **Every aircraft with our dispensers fires them on a map** | The Harrier, A-10, Su-25, UH-60, C-17 and C-27J: button and automatic, drawn by ACM1 to ACM8 **Built (Framework 0.482.0): any aircraft that carries our dispensers has the map buttons.** |
| ACM18 | **Flares can start fires** [O] | A flare that reaches dry ground before it burns out may start a fire there (none in rain or snow, none on bare rock or water) [authored chance]. **Behind its own setting, off by default** **Built (Framework 0.482.0): setting "Flares can start fires", off; 0.1 a flare [authored], on unroofed ground that grows something, never in rain or snow or on water.** |

## One stock where his suite is fitted (ACM16, ACM17)

| Row | What | Notes |
| --- | --- | --- |
| ACM16 | **His stock, our world map** [O] | On the Prowler, Hind, Mongoose, Chinook, Caracal and Griffon, once his suite is fitted: our dispensers are not offered (or come out, back to cargo, as removed parts do), our map button is hidden, his map flares stay his, and our world-map side reads and spends his flare count by name in the tie-in (guarded by `python scripts/check-targets.py`). Without his suite, our dispensers are offered as now **Built (Framework 0.480.0): `AuthorFlares` reads his four dispensers by name (`flares`, `Installed`, `flaresPerSalvo`); with his suite fitted our magazine's size is nought and its cartridges go back to the cargo, `HasMapSalvo` is false, and `SpendSalvo` spends his salvo. From 8 Dec 2026 it also reads Supplemental Framework for VTOL Vehicle's dispenser, which that mod swaps in for his on all six and on the C-130 (NF1 in new-mods-review-2026-12-07.md), so the C-130 has one stock too. Our dispensers stay "offered" by the loadouts as before, so on the Chinook, Caracal and Griffon, whose ours come only with his node, ours never load: his are the stock. From Framework 0.736.1 (17 Dec 2026) it also reads the Harrier's and the A-10 and Su-25's dispensers, new in his builds of 9 Dec 2026 and of the same shape; Supplemental Framework swaps the A-10's for its own while its flare takeover is on and leaves the Harrier's alone (its `TypeSwap` list of 9 Dec 2026).** |
| ACM17 | **The Griffon into the tie-in** | It is in his Transport Helicopters mod and has none of our loadout today. The Prowler record (`archive/ea6b-prowler.md`) and `transport-helicopters.md` are amended in the same change **Built (Vehicles 0.141.0, Patches 0.59.0): loadout, drivetrain, dispensers on his node, parts bill and shell cost; the two records amended. Its hook and searchlight stay his [A], a decision card for the owner.** |

**A correction found on the way**: `docs/development/systems/flight.md:452` calls Close Air Support and the Prowler "z3nt3's"; their
About.xml files name potemkinvillager. Corrected when that page is next touched (the C-17 and UH-60 authors were not checked).

## Risk and settings

- **Countermeasures fool our air defence** (ACM14): what can be lost is a colony's protection from raiders' aircraft; it is gradual and
  seen (the scope and the battery's messages show missiles lured). Moderate [A]: **a setting, on by default**.
- **Flares can start fires where they land** (ACM18): real flares burning on dry ground start grass fires. What can be lost is buildings
  and crops, at once and partly unseen. High: **a setting, off by default** (the owner's card).

## The four questions

- **Lets the player** see a salvo as it is (bright, falling, smoking, lighting the ground), hear a missile coming, and have it fooled.
- **Stops them** shrugging off missiles: a salvo is only as good as its kind against the seeker, and a missile without a cue may come
  through; a magazine runs out.
- **Changes** how aircraft are flown and fitted: chaff for radar-guided threats, flares for heat seekers, a warning receiver to fire in
  time; and how air defence is planned, since raiders' aircraft now fight back the same way.
- **What outside notices**: raiders' aircraft (they dispense against our batteries); the colony's radar scope (chaff clouds); the ground
  at night (the light); the world map (the flash); the colonists below (the light, and fires where that setting is on).

## Cost

- **Flares and chaff**: a list on the map, moved every tick only while any are alive (a salvo's few seconds); drawn only where they are
  in view. Smoke puffs through the game's fleck system, thinned by the Vehicle effects setting's density.
- **Lights**: one moving light per dispenser side, moved at most every 15 ticks while flares burn; each move updates the game's light
  over a radius of about 7 cells, the costliest part, and switched off with the effects.
- **Luring**: only projectiles launched at an aircraft are looked at (at launch); only a lured one is re-aimed, each tick until it
  hits or its flare burns out.
- **World map**: one roll per missile launched, as today's events.
- **Owed**: a `python scripts/perf.py` recording during a busy air fight, before and after (ask the owner first): the looks were built
  without one, on the owner's go of 6 Dec 2026, so the recording is owed after the fact.

## An order of slices [A]

1. **The looks** (ACM1 to ACM8) with the programmes, on today's play: the quickest change the owner will see.
2. **One stock** (ACM16, ACM17), before anything new reads the stocks.
3. **Seekers and luring** (ACM9 to ACM13, ACM15, ACM18), with the rule and its tests.
4. **Our SAMs** (ACM14), with the emitter model (GAT5, GAT7) from [three frameworks to gather](frameworks-to-gather-2026-12-06.md).

# Patches

**D'thorga Patches fixes and adjusts other authors' mods.** Each part switches on only while that mod is active and copies nothing
from it; without the mods it patches, it does nothing. [Back to the guide](README.md).

![A pilot walking towards a Harrier jet parked by a hangar at dusk](../../mods/PhobosPatches/About/Preview.png)

| Pages | What they cover |
| --- | --- |
| [Jets, bombs and rockets](patches-aircraft.md) | The Harrier, other aircraft built from real parts, bombs and missiles under Combat Extended, bombs at the ammunition fabricator |
| [Nuclear strikes and radiation](patches-nuclear.md) | InterRim Ballistic Missile's blast, the extinction-class warhead, radiation from other weapons, RimPacts |
| [Colony work](patches-colony.md) | Rearm and refuel, soldiers who keep their guns, drone platforms, mech rechargers, autoclaves, drippers, turret hulls, heavy castings |

## The five-minute version

**What it is**: fixes and adjustments to other authors' mods, each switched on only while that mod is active.

1. **Switch it on yourself**: nothing else requires it. It needs Harmony and D'thorga Framework.
2. **Load it after the mods it patches**; RimSort does this from its About file.
3. Find each mod you play with in the table **What it changes, mod by mod**, and do what its last column says.
4. Open **Mod settings, D'thorga Patches**: a page for each patched mod, shown only while that mod is active.

**What bites**: **after a missile strike, wait for the message that the blast has spent itself before saving**: a blast still running
is forgotten on load. **Before removing it**, delete the bomb, rocket and heavy-casting bills it added.

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#patches), for this chapter.
- **Needs Harmony and D'thorga Framework. Load it after the mods it patches**; RimSort does this from its About file. **Switch it on
  yourself**: nothing else requires it.
- **Switching from D'thorga Vehicle Patches or D'thorga Missile Patches**: both off, this one on, in the same change.
- **After a missile strike, wait for the message that the blast has spent itself before saving**: a blast still running is forgotten
  on load.
- **Before removing it**: delete the bomb, rocket and heavy-casting bills it added; with Combat Extended, use up or sell bomb cases,
  bomb fills and missile seeker heads, and deconstruct turret hulls built under it.
- **Settings**: **Mod settings, D'thorga Patches**, a page for each patched mod, shown only while that mod is active. The search box
  finds a setting on any page.

## What it changes, mod by mod

| Mod (author) | What changes | What you do |
| --- | --- | --- |
| **Harrier VTOL Attack Aircraft** (potemkinvillager) | Built from real parts; fourteen parts with flight controls; loads beside RimPacts; a sortie's map stays open; rearming keeps to one ammunition | **Avionics, hydraulics or wiring below about 35% ground the jet** ([the Harrier](patches-aircraft.md#the-harrier)) |
| **UH-60M Black Hawk**, **C-17 Globemaster III** (z3nt3), **Chinook, Caracal & Griffon**, **Hind**, **Mongoose**, **Apache, Alligator & SuperCobra**, **C-130 & C-295**, **Close Air Support** (potemkinvillager) | Built from real parts by role | Make or buy the turbines and other parts; **finish or cancel a frame before installing** ([other aircraft](patches-aircraft.md#other-aircraft-built-from-real-parts)) |
| Their bombs, missiles and pods, with **Combat Extended** | Cost what they weigh, each bomb on a steel **bomb case**; bombs and rockets at The Dead Man's Switch's ammunition fabricator too | Make bomb cases and seeker heads first ([bombs](patches-aircraft.md#bombs-under-combat-extended)) |
| **InterRim Ballistic Missile** (Psionic Zephyr; its 1.7 fork by 49C-10) | A strategic blast spread over moments instead of freezing the game; the extinction-class warhead's fireball, blast and heat; radiation from its other warheads | **Wait for the blast's message before saving** ([nuclear strikes](patches-nuclear.md)) |
| **The Dead Man's Switch - Legion**, antigrain things, the **nuclear boiler**, **Dubs Rimatomics' nuke** | A radiation dose by distance and cover, instead of killing everyone on the map | **Shelter deep in rock** ([radiation](patches-nuclear.md#radiation-from-other-nuclear-and-antimatter-weapons)) |
| **RimPacts** | Allies' assaults leave empty vehicles alone, and face a struck town's garrison from before the strike | **Strike and attack early** ([RimPacts](patches-nuclear.md#rimpacts)) |
| **Rearm and refuel** (any game) | A work type of its own, above hauling | Pick a few armourers ([rearm and refuel](patches-colony.md#rearm-and-refuel)) |
| **Combat Extended**, with or without **Simple Sidearms** | Downed colonists go back to their own gun | **Hand a gun once to anyone who has none** ([soldiers keep their guns](patches-colony.md#soldiers-keep-their-guns)) |
| **The Dead Man's Switch** drone platforms | Refilled with steel by colonists, drones called home in time, wrecks carried back | Keep steel in reach ([drone platforms](patches-colony.md#drone-platforms)) |
| **Biotech**, a setting off to start | Mech rechargers draw power by the mech's size | Turn it on, and check your grid ([mech rechargers](patches-colony.md#mech-rechargers-with-real-power)) |
| **Rimefeller** with Biotech | Crafting mechanoids load and empty autoclaves | Nothing ([autoclaves](patches-colony.md#autoclaves-and-drippers)) |
| **Vanilla Nutrient Paste Expanded** with **Dubs Bad Hygiene** | Drippers and feeding tubes give water too | **Lay plumbing up to each one** ([drippers](patches-colony.md#autoclaves-and-drippers)) |
| **Spaceship Turret Hull** (MK) with Combat Extended | The armed hulls load CE ammunition, and do not explode | **Rebuild hulls built before**, while landed ([turret hulls](patches-colony.md#turret-hulls-under-combat-extended)) |
| **RimThunder** with The Dead Man's Switch - Expedition | Heavy castings 12 at a time at the rotary forger | Keep the forger's floor clear ([heavy castings](patches-colony.md#heavy-castings-at-the-rotary-forger)) |

The smaller fixes are below.

![The Mk. 82 and Mk. 84 bomb cases and the missile seeker head](images/patches-items.png)

## Small fixes

Most are **temporary**, until the other mod's author fixes the cause. They load only while that mod is active and save nothing, so
they are safe to add or remove.

- **Visit Settlements**: a visited settlement's map stays open while a colonist of yours there is conscious (on foot or in a vehicle,
  shuttle or pod), a mechanoid of yours stands, or a RimPacts battle is fought there. Before, people inside a vehicle were lost with
  the map. **Pawns already lost this way stay lost**: load a save from before. Its food drops no longer fail every tick when a
  settlement holds someone who does not eat.
- **Vanilla Factions Expanded - Classical**: a save made during a **scorpion raid** loads with the raid carrying on, instead of
  raiders who cannot act and thousands of errors a minute. The log still shows one error while loading. **A game saved again after it
  loaded broken is not repaired**: load the save before that.
- **Nice Research Tab**: a blank entry in a project's unlock list can no longer stop the research tab opening until a restart. **If
  the log shows a D'thorga Patches warning naming a research project, tell us which.**
- **Apex Mechanoids**: its search for a mech's repair station looks at the repair stations, not every building, so a big base with
  many mechs runs a little faster.
- **Altered Carbon 2: ReSleeved**: a **needlecast** under way when you save carries on when you load. Before, loading could end it, and
  the caster woke up at home with needlecasting sickness. **A cast an earlier load already ended stays ended**: load a save from
  while it was under way.
- **Implants Ripper** with Altered Carbon 2: the **necro-ripper** lays a dead person's **neural stack** beside itself, whole, before it
  uses the body. Before, it destroyed the person. If it did that to your own people, a letter says so: select the necro-ripper and press
  **Search the scrap**. **A stack it gave you earlier may hold a made-up stranger.** The ripper for the living leaves stacks alone.
- **Vehicle Framework**: fires a vehicle could never put out are put out within seconds; a vehicle leaving a map takes no fire with
  it; repairs and upgrades show the game's progress bar; a vehicle saved mid-burst keeps itself, its crew and its cargo; an
  aircraft flying to a caravan keeps its place on the world map when a save is loaded.
- **Vanilla Expanded Framework outposts with Vehicle Framework**: "create outpost" refuses a caravan holding a vehicle, which could
  lose them. **Leave the vehicles and come on foot.** **Refuse to found an outpost from a caravan with vehicles** turns this off.
- **RimMarket with Vehicle Framework**: **an aircraft in flight can help an ambushed trade convoy**. Send it to the convoy and pick
  **Help the convoy (land beside it)**; it lands as a caravan and joins the fight.
- **Combat Extended ammo sets**: one bad entry (The Dead Man's Switch - Synthriada adds such) no longer stops the whole ammo setup;
  the log says how many were dropped.
- **Prison Labor**: keep it up to date. Its 1.7.1 fixed the crash our old guard covered.

The settings and the links for modders are in [D'thorga Patches' README](../../mods/PhobosPatches/README.md).

# Colony work

**D'thorga Patches gives rearming its own work type, keeps soldiers with their guns, keeps drone platforms and mech rechargers working
the way they should, and fits other mods' machines to the work around them.** [Back to Patches](patches.md).

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#patches), for Patches.
- **Someone set to Rearm and refuel at a high priority leaves other work for it**, as a firefighter does: pick a few armourers.
- **A colonist with no gun at all needs one handed to them once.**
- **Mech rechargers by size is off to start.** On, a big mech plugging in at night can ask more than your batteries give.
- **Lay plumbing with a water tower up to each dripper** for it to give water.
- **Turret hulls built before this mod was on must be rebuilt** to take ammunition, **while the ship is landed**.

## Rearm and refuel

**A Rearm and refuel column in the work tab**: rearming and reloading turrets, vehicles and aircraft, loading bomb and missile parts, and
refuelling vehicles and buildings, ranked **just above basic work**. Before, all of it was hauling, so in a busy colony guns and tanks
stayed empty.

- **Haulers still do it too.** The game's jobs, and Combat Extended's, Vehicle Framework's, Vanilla Expanded Framework's and the jets'
  and helicopters', join while each mod is on.
- **Your colony starts with it on** the first time you load: each colonist at their Hauling priority, and **The Dead Man's Switch's
  ucas** at their Construction priority.

## Soldiers keep their guns

**With Combat Extended, a colonist downed in a fight drops their gun**, and used to get up with a grenade in their hands and never look
for a gun again. Now:

- **They take their own gun up again**: a working gun in their pack first, then the one they dropped, **even if forbidden**.
- **If it is gone**, they take the nearest gun **of the same kind** lying unforbidden with rounds in it. Never a different kind.
- **Drafted colonists are left to your orders**, and so is anyone holding a melee weapon.
- **With Simple Sidearms**, the gun becomes the weapon it keeps handing back. **A colonist never fetches a sidearm their loadout would
  only put down again**: you are told once who and which; **take the extra copy off their sidearms**.
- **To hand someone a gun**: select them, right-click a gun, **Equip**. They keep it from then on.
- **Colonists go back to their own guns** (Combat Extended page) turns it off.

## Drone platforms

**The Dead Man's Switch's drone platforms** (the engineering drone bay, the trashpan and hound stations, the FPV nest) hold the steel
each drone uses.

- **Colonists doing hauling refill them by themselves**, once a platform is short by a drone's worth, just after refuelling, even while a
  drone walks home. **Keep steel in reach and the platform unforbidden.**
- **How full to fill them** (D'thorga Framework): the platform's own level (the default), at least half, three-quarters, or full. An
  engineering drone bay holds 360 steel; its own level is 60.
- **The Hermit Crab and the Cluster Weaver** are refilled by a **mechanitor**, as Smithing work: give your mechanitor Smithing.
- **Drones come home in time**: called home as soon as their power would barely cover the walk back, with half as much again to spare.
  A drone that runs flat on the way dies and gives nothing back. Drafted drones are left to you.
- **Wrecks go home**: haulers carry a drone's wreck to its platform, or the nearest one with room, which keeps its steel (25 for a
  trashpan, 30 for a uca).
- Settings (D'thorga Framework): **Keep machines and mechanoids topped up**, **Call drones home while they can still get there**,
  **Carry drone wrecks home**.

## Mech rechargers with real power

**Biotech; off to start.** Turn on **Mech rechargers draw power by the size of the mech** (D'thorga Patches, **Mechanoids**), and a
recharger draws for the mech on it, from its body size, for every recharger and every mod's mechs.

| Mech | Draw while charging (Standard) |
| --- | --- |
| Cleansweeper | About 85 W |
| Most light mechs (lifter, militor, agrihand) | 200 W |
| Tunneler | About 1,000 W |
| War queen, diabolus | About 1,150 W |

- **Charging slows over the last fifth**: a full charge takes about 2.3 days in place of 2. Set a control group to stop at 80% for quick
  turnarounds.
- **About a sixth of the power becomes heat** in the room: a tunneler's recharger warms like a heater. A busy mech bay may want a cooler.
- **An empty recharger draws a twentieth.** Its inspect text names the mech, the watts and the time left.
- **A mech's information card shows its recharger draw.** **Mech battery size**: Standard, Large (three times) or Huge (ten times).
- **Watch your grid**: short of power, the game switches things off at random. Turning it off puts every recharger back at once.

## Autoclaves and drippers

- **Rimefeller with Biotech**: mechanoids that craft (a fabricor, a uca, a Legion engineer) **load and empty autoclaves** before their
  ordinary bills, in work mode, with the uncured stock in reach and unforbidden. Colonists still do it as Hauling.
- **Vanilla Nutrient Paste Expanded with Dubs Bad Hygiene's thirst**: drippers, and **Reimagined Progression**'s feeding tubes, give
  water to whoever they feed, back to full when thirst falls below 75%, asleep or awake, even with the paste run out. **Lay plumbing
  with a water tower up to each one, and keep it powered**; a pipe against any side joins. Its pane says whether water reaches it.
  Contaminated water goes only to someone parched.

## Turret hulls under Combat Extended

**With Spaceship Turret Hull, the seven armed hulls load like Combat Extended's own turrets**: colonists haul the ammo over, with the usual
reload buttons. **Keep a cell clear on the inside of the ship** for them to reach it.

| Hull | Fires | Magazine | Range |
| --- | --- | --- | --- |
| Spaceship turret hull | 5.56x45mm NATO | 100 | 48 |
| Autocannon and heavy autocannon hulls | 20x102mm NATO | 100 | 78 |
| 40mm flak hull | 40x311mmR | 20 | 86 |
| Shotgun hull | 12 gauge | 20 | 19 |
| Sniper hull | .50 BMG | 10 | 84 |
| Incendiary hull | 30x64mm fuel cells | 10 | 45 |

- **They no longer explode when destroyed.** Aim and cooldown follow Combat Extended's nearest turret.
- **Their cost and hit points are the hull mod's own**, so they are far cheaper than CE's turrets: a known gap.
- **Before removing this mod with Combat Extended active, deconstruct them.**

## Heavy castings at the rotary forger

**With RimThunder and The Dead Man's Switch - Expedition, the rotary forger makes 12 heavy castings at a time**: 1,200 steel makes 12
castings and 12 lumps of slag. No research, no skill.

- **A colonist with Crafting loads it** ("Operate Machine"), about 16 trips. **The bill waits until 1,200 steel can be fetched**; below
  that, use the smelter.
- It then runs just over an hour on its own, drawing 800 W.
- **24 things drop beside it**: **keep the floor around the forger clear.**

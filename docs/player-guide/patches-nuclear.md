# Nuclear strikes and radiation

**With InterRim Ballistic Missile, a strategic blast no longer freezes the game, the extinction-class warhead strikes with a fireball,
blast and heat zone, and every nuclear and antimatter weapon gives a radiation dose by distance and cover.** Part of D'thorga Patches,
with D'thorga Medical's radiation model for the doses. [Back to Patches](patches.md).

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#patches), for Patches.
- **Wait for the message that a blast has spent itself before saving**: a blast in progress is not saved, and what it had not reached
  survives a reload.
- **A vehicle is no shelter from a strike.** Move people and vehicles under overhead mountain, or out of range.
- **Shelter decides who lives**: deep rock above all. A gas mask does nothing against radiation.
- **Fallout fades for years**, very low after the first weeks. Look before you walk in: the fallout overlay shows it.
- **Dev mode's "strike current map" destroys everything there**: use a throwaway save.

## A strategic blast

**The blast is spread over moments**, from the centre outward, and a strike ends in seconds instead of freezing a big modded map for
minutes.

- **What the warhead would destroy simply vanishes**: no rubble, filth or fragments (each a setting). People still take the damage.
- **Built roofs are torn off first, and overhead mountain shelters what is under it**, thin or thick.
- **A container's contents go with it**; someone asleep in a casket dies first.
- **With Combat Extended, wall fragments are off during a blast** (they made blasts crawl); CE's settings file is never touched.
- **No flood of "Area revealed" letters.**
- **A blast running over two seconds says so**, and says when it has spent itself.
- **With Combat Extended, the missile mod's close-in weapon systems shoot down CE's mortar and artillery shells** headed for your
  things, unroofed and powered. **Close-in weapon systems shoot down Combat Extended shells** turns it off.

## The extinction-class warhead

**The missile mod's one true blast warhead strikes with a shape.** Ground zero is the centre of the struck map:

| Zone | Distance from the centre | What happens |
| --- | --- | --- |
| Fireball | Within 25 cells | Everything is gone, overhead mountain too; the ground is scoured to bare, ashen, polluted earth |
| Blast | 25 to 110 cells | Buildings, items and plants are gone; people take blast and burns, worse nearer the centre |
| Heat | 110 cells to the edge | Walls may stand; plants wilt; people burn and, with Rimatomics, may be flash-blinded and irradiated; fires start |
| Other settlements in range | | Heat, fires and fallout only, unless you choose a full strike everywhere |

- **Shelter counts, as it would.** The flash, heat and radiation come before the blast: **anyone under a roof is spared the burns and
  flash blindness**, even if the blast then takes the roof. The dose is cut by what stood over them: almost none in a wooden or steel
  building, to about a sixth behind **stone walls**, a twentieth under thin rock, almost nothing **deep in a mountain**. A letter lists
  each of your people's dose.
- **Flash blindness** is likelier at night and lasts up to half an hour; by day, a couple of minutes.
- **The pulse** stops powered buildings and mechanoids in the open for a few hours.
- **Vehicles**: in the fireball, gone with everyone aboard. Further out, **weight decides**: a car or bus is wrecked, a tank battered.
  Heat burns tyres, belts and hoses; a running engine takes the pulse. People aboard are bruised and, with Rimatomics, irradiated
  through the hull: nearly all of it in a car, about a third in a tank.
- **Everyone is struck at once**, first in the moments after the flash. **Armour does not stop the blast**, and burns go through
  clothing. A base's reserve kept off the map is brought out first.
- **Burns are spread over the skin**, so D'thorga Medical sees a burned body.

### Fallout

**With D'thorga Medical's radiation model, fallout comes down round ground zero and drifts downwind in a plume**; a message says which
way.

- **On the plume near ground zero, about 5 Gy over the first day in the open**, falling fast after (7 over two weeks). **Upwind there is
  little.** A neighbouring map gets less, from the side facing the strike.
- **Shelter**: a wooden building halves it, stone walls cut it to a tenth, deep rock to almost nothing. People who arrive later take it
  too.
- **The fallout overlay** (bottom right, on a map with fallout; with Dubs Rimatomics once **Portable radiation detectors** is
  researched): hover over a cell for its reading in the open.
- **With Dubs Rimatomics**, its sky, dying plants and up to six drifting clouds come with it. Without, the missile mod's nuclear winter.
  No fallout in space.

The zone sizes and damage are gameplay choices; every option is in [the settings](../../mods/PhobosPatches/README.md#settings).

## Radiation from other nuclear and antimatter weapons

**With D'thorga Medical's radiation model on, the missile mod's other warheads, Legion's nuclear strike, antigrain blasts and a loaded
nuclear boiler and Dubs Rimatomics' nuke give everyone nearby a dose at the flash. Their radiation reaches further than their blast.** Distance and cover decide
it, as for the strike; a vehicle's hull cuts a little. One letter names your people dosed.

| Weapon | What it does |
| --- | --- |
| **Mini-Nuke** | About 7 Gy (a grave dose) at 50 cells in the open, about 1 Gy at 100. A small fallout plume for about five days |
| **Surgical and Clean warheads** | Strike as the extinction-class does, smaller. The Clean one is a neutron bomb: a small blast, four times the dose, no fallout |
| **Antimatter warhead, antigrain things** (the game, Combat Extended, VFE Deserters, Vanilla Gravship Expanded 2) | A dose, no fallout |
| **Gamma-Ray Burst** | One heavy dose to everyone on the struck maps. **Buildings do not stop it; only rock does** |
| **The Dead Man's Switch - Legion's nuclear strike** | A dose by distance and cover, instead of killing everyone in seconds. **People deep in a mountain live** |
| **A nuclear boiler** (长征工业合作社's power system) wrecked with a payload in it | A dose and fallout |
| **Dubs Rimatomics' nuke** on an open map (its silo, or an armed loose warhead) | **A town's hidden reserve comes out first**, so the blast reaches them. On the low yield (55) a dose and fallout as the Mini-Nuke's; on the high yield (250) about four and a half times both. Its blast stays its own |

**With D'thorga Signals and Society, the two biggest also darken the sky for HF for some hours**: Rimatomics' high yield and the
extinction-class warhead. See [the HF chapter](radio-hf.md).

Settings: **Radiation from nuclear blasts** and **from antimatter blasts** (D'thorga Framework), and one on D'thorga Patches' DMS Legion
page, all on. Every figure is a gameplay choice.

## RimPacts

- **An ally's assault leaves empty vehicles alone** (temporary): it goes for the people and turrets, and the empty vehicle is left for you
  to claim. A crewed vehicle is still attacked.
- **After your missile strike, an ally's assault faces the town's garrison from before it**, so your ally arrives with the squad it would
  have had.
- **A world war attack must win before its deadline**: RimPacts gives it 3 days from accepting. Lose, and **about a dozen border towns
  pass to the enemy**. The quest shows the countdown. **Strike and attack early.**
- **The Harrier loads fully beside RimPacts.**

## Dev actions

In dev mode, D'thorga category: **strike current map** (destroys everything: use a throwaway save), **strike current map with D'thorga's
blast model**, **log blast queue**, **drop queued blasts**, **dismiss every "Area revealed" letter** and **count Combat Extended
fragments on map**. Each finished blast logs one line with its counts and time.

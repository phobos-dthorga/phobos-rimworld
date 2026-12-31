# The Ullage bulk tanker

**A truck that carries fluids and gases, pumps them to and from pipes, stacks, buildings and other vehicles, and buys and sells them
in bulk at settlements.** Part of D'thorga Vehicles. [Back to working vehicles](working-vehicles.md).

![The bulk tanker as built with a bare deck, with a liquid tank fitted and its hose out, and with a pressure vessel](images/tanker-fitted.png)

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#working-vehicles), for working vehicles.
- **It comes with a bare deck. Fit a tank first** in its Upgrades tab.
- **An empty tank must be purged before it carries something else.**
- **Taking a tank off with a load in it puts the load out beside the truck**, and so does taking the truck apart or losing it. A load
  that is also an item, such as chemfuel, is set down as that item; one with no item spills. A destroyed tank of something flammable
  explodes, more violently the fuller it is, and a leak or a hit still spills.
- **A full tank is heavy**: the truck is slower and burns more.
- **Food can't share a tank with anything else.**

## How to use it

1. **Research bulk tanker** (after Electricity) and build it.
2. **Fit a tank**: a general, insulated or high-volume liquid tank, or a **pressure vessel** with Vanilla Gravship Expanded or Combat Extended. One at a
   time. The compartments need a liquid tank; the electric pump and second hose reel need any tank. Pictures of them all are in [the catalogue](vehicle-upgrades.md#ullage-bulk-tanker).
3. **Choose contents.**
4. **Park it on or beside** the pipes, stacks or vehicle you want, with someone aboard and the engine running, and press **Set up**.
5. Press **Load** or **Unload**. The inspect pane says what the pump is waiting for. **Hold** stops the pump.

- **Stacks pumped out go into storage first**: a storage building under or beside the tanker (a hopper at the start of a belt, say)
  takes what its settings allow, and the rest is set down beside it.
- **Electric pump** (an upgrade): the tanker sets up and pumps with the engine off, on its battery, until the battery is flat.
- **Compartments**: two upgrades split a liquid tank into two, then three, sharing the room equally. **Compartment** chooses which one
  the pump and contents work on. **Compartments must come off before their tank can**; the pump and hose reel stay when you swap
  tanks. Turn off **A tank needs upgrades for compartments** to have them free.
- **Purge the tank** sends the nearest free colonist (or right-click the truck with a colonist): four hours, and water with Dubs Bad
  Hygiene.
- **Turn off Flammable tank loads explode** and a destroyed tank only spills.

## What it carries

| It carries | Pumped to and from | Watch out for |
| --- | --- | --- |
| Chemfuel | Vehicles, generators and other buildings that burn it, within reach of the hose (each filled to its own level); stacks; Vanilla Chemfuel Expanded's pipes; Rimefeller's pipeline | Thickens in deep cold, with **Fuel thickens in deep cold** on |
| Deepchem (Vanilla Chemfuel Expanded) | The [drill rig's](ore-trucks.md#kelly-drill-rig) deepchem buffer; Vanilla Chemfuel Expanded's pipes | As chemfuel |
| Crude oil (Rimefeller) | Stacks and barrels; Rimefeller's pipeline | |
| Water | Dubs Bad Hygiene's plumbing; with no plumbing, straight from a river, lake or the sea it is parked against (untreated) | Freezes below 0 °C |
| Nutrient paste (Vanilla Nutrient Paste Expanded) | Its pipes, then paste meals beside it | Spoils after **4 days** above 0 °C (8 in the insulated tank). **It keeps its ingredients**, so cannibal and vegetarian rules still see them. A caravan eats it on the road once nothing else is left |
| Hemogen | Its pipes | Spoils after about 18 hours above 0 °C (twice that insulated) |
| Astrofuel, oxygen | Vanilla Gravship Expanded's pipes | Oxygen vents in a fire or great heat |
| Beer, insect jelly, wort | Stacks | Wort spoils after 5 days above 0 °C |
| FSX, prometheum (Combat Extended) | Stacks | A hit may set off FSX; prometheum needs the pressure vessel, and any spill burns |
| Toxic sludge (Biotech) | **Load** empties toxic waste containers and mech rechargers' wastepacks in reach; **Unload** fills containers, then atomizers, then sets wastepacks down | Dissolves after 8 days above 0 °C and pollutes the ground: carry it, don't keep it |
| Fecal sludge (Dubs Bad Hygiene) | Septic tanks and barrels; the [shower trailer](trailers.md#pintle-shower-trailer)'s waste tank | |
| Napalm (Rimefeller) | Stacks and barrels | |

**Toxic sludge, fecal sludge, FSX and prometheum are counted in whole items**: the tank reads "104 of 1,000 wastepacks", not
units of liquid. A full high-volume tank of any in the table weighs 6 tonnes:

| Load | High-volume tank (3,300) | General tank (3,000) | Insulated tank (2,700) |
| --- | --- | --- | --- |
| Wastepacks (6 kg each) | 1,000 | 909 | 818 |
| Fecal sludge barrels (20 kg each) | 300 | 272 | 245 |
| FSX (0.5 kg each) | 12,000 | 10,909 | 9,818 |

**Prometheum** (0.5 kg each) goes only in a pressure vessel: 4,363 in the standard one, 3,636 heavy-wall, 2,909 light.

**With Rimefeller**, park it against a pipeline, a compartment set to crude oil or chemfuel: it lays hidden pipeline beneath
itself while it stands still, and once set up it pumps to and from Rimefeller's tanks.

**Tank to tank**: one tank on **Unload**, another within reach of its hose on **Load**, both holding the same fluid. The tanker fills
a [bowser](trailers.md#pintle-bowsers) this way, and a bowser fills the tanker.

## Buying and selling in bulk

- **Bulk order**: take the tanker in a caravan to a settlement, pick the compartment and press **Bulk order**. You pay the game's
  price in the caravan's silver. What is on offer depends on what the settlement trades, and the same fluid can't be bought there
  again for 15 days. Visiting traders don't sell by the tanker-load.
- **Bulk sale**: the town pays the game's price by your negotiator's skill, **from its own silver**, so it buys no more than it can
  pay for. **Untreated water fetches 75% and contaminated water 40%** (Dubs Bad Hygiene). A fluid traded is dealt in again after 15
  days.
- **With nobody aboard**, the colonist on the radio to that town deals instead: press **Call** on the convoy, or let its supply run
  ask ([trading by radio](radio-people.md#trading-by-radio), with D'thorga Signals and Society).
- **At a friendly town, its people pump from one tanker to another** with no one of yours there
  ([help from a friendly town](journeys.md#help-from-a-friendly-town)).

## Reverse-osmosis kit

**Dubs Bad Hygiene only; an upgrade that needs a liquid tank** (a cabinet behind the cab). **Treat water** passes the tank's
untreated water through its membrane, **about 470 litres an hour**, and it comes out **clean to drink**.

- **A quarter of what passes runs off as reject**, so you end with less than you started with.
- **It draws 1,500 W from the truck's electrics**, about 62 A, on top of the electric pump's 40 A. With the engine off it runs the battery down, then switches itself off in time to keep enough to start the engine.
- **The membrane wears.** A mechanic fits a new **membrane cartridge** (made at the vehicle parts bench). The button says how much is
  left to treat and how much membrane is left.

<!-- guide covers: Phobos_Tanker, PhobosResearch_Tanker -->

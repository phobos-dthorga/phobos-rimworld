# The Busbar generator set

**A medium diesel-electric truck: its engine turns a generator, electric motors drive the back axle, and parked it feeds your grid.**
Part of D'thorga Vehicles. [Back to working vehicles](working-vehicles.md).

![The generator set driving with its stock fan, and set up with every upgrade fitted](images/generator-set-fitted.png)

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#working-vehicles), for working vehicles.
- **Set up needs someone aboard and the engine running.** It cannot move until you press **Pack up**.
- **Put the cable end inside the room you want warm** if you fit the heat exchanger; outdoors the heat is wasted.
- **Pack it up before removing the mod**, or a cable end is left behind that does nothing.
- **The jammer mast drowns your own radios too**, when set to radios.

## How to use it

1. **Research generator truck** (after vehicle electrics) and build it.
2. **Press Set up** and choose how it joins the grid:
   - **Run the cable out**: a **cable end** appears where you choose; wire things to it, or touch a conduit to it.
   - **Join through conduits beneath it**: hidden conduits are laid under the truck, so any conduit touching it is on its power.

<!-- generated: table generator-set-figures -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: cells in the rows Output at full health. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Fact | Figure |
| --- | --- |
| Output at full health | 2,000 W; 2,650 W with the uprated alternator |
| Fuel | Follows what the grid draws: 2 chemfuel a day doing nothing, 15 a day flat out or while the grid's batteries have room |
| Economy | 60% of the game's chemfuel generator: you pay for being able to drive it away |
| Stops when | The tank runs dry, the engine or traction generator is destroyed, or damage takes it under 400 W. The inspect pane says which |
<!-- end generated -->

**A vehicle of ours parked beside the cable end, or beside a conduit on its grid, counts as plugged in.** Vehicle Framework's own
electric vehicles need a battery on the grid to charge.

## Upgrades

**With pictures** in [the catalogue](vehicle-upgrades.md#busbar-generator-set).

| Upgrade | What it does |
| --- | --- |
| **Uprated alternator** | 2,650 W |
| **Cable reel** | The cable end up to 12 cells away |
| **Battery buffer** | Keeps the grid alive for a time when the engine cannot, and makes the set a [hybrid](#on-the-battery) |
| **Heavy-duty fan** | Cools a parked engine as well as driving does, for hard work in hot weather |
| **Exhaust heat exchanger** | Warms the room its cable end stands in, up to 21 °C, for 25 W of output |
| **Exhaust turbo-generator** (after Turbines) | 150 W back from the exhaust at full output, for no more fuel |
| **Jammer mast** (after microelectronics) | [Jams radar or radios](#the-jammer-mast) |

### On the battery

With the battery buffer fitted:

- **Battery drive** moves it with the engine off: about a third of its speed, quietly, no fuel, about 300 cells on a full buffer.
- **Out of fuel, it creeps on the battery by itself**, so you can limp it to a tanker or a fuel dump. Flat, it stops and says so.
- **The engine fills the battery while it runs.** The inspect pane says how far the charge will carry it.

### The service lead

**Charges another vehicle's battery in the field.** With the set set up and running, press **Run the service lead** and pick a
vehicle of yours within 6 cells.

- It charges while the lead is in, and **starts the vehicle at once if its battery is too flat to start**.
- It takes 300 W before your grid does.
- It comes out by itself if the set packs up or either vehicle moves away.

### The jammer mast

**Floods the air with noise while the set is set up and running.** Press **Jammer** to choose:

| Setting | What it does |
| --- | --- |
| **Radar** | For 18 cells around, other factions' aircraft and vehicles lose their radar and their warning of attack |
| **Radios** (with D'thorga Signals and Society) | 400 W of noise, half of what jamming takes, drowns every radio for a long way around, **your own as well**. Remote-driven trucks and radio-linked turrets lose their link, video first; a radio close to its station still gets through, and Morse lasts longest. Turrets on a cable are untouched ([jamming](radar.md#jamming)) |
| **Radar and radios** | Each at half strength (radar for about 13 cells) |
| **Off** | Takes nothing |

Jamming takes **800 W** of the set's output, so less reaches the grid.

<!-- guide covers: Phobos_GeneratorSet, PhobosResearch_GeneratorSet -->
<!-- guide covers: Phobos_GeneratorStub at the-service-lead -->

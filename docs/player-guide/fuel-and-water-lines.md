# Fuel and water lines across the world map

**D'thorga Framework lets you pump chemfuel or water from one home to another** through a buried pipe, day and night, with nobody
driving it. Water needs Dubs Bad Hygiene. A third line brings [town gas](#the-gas-line) from a pit of yours. [Back to the guide](README.md).

## Read this first (gotchas)

- **Each end needs a pump, and each pump needs power.** One is set to **Pump: sends**, the other to **Pump: takes in**. Both start switched off.
- **The longer the pipe, the less it brings in a day.** The window that plans it says how much. Look before you lay.
- **Nothing arrives at first.** The pipe itself is filled before anything comes out at the far end.
- **The steel is heavy.** 80 for each tile, so 800 for 10 tiles: 400 kg. Bring a truck.
- **A broken fuel line leaks, and may burn.** Near a home it leaves puddles of fuel. Near somebody's town it costs you goodwill.

## Your first line

1. **Build a pump at each home** (Architect, **D'thorga**; 120 steel, 3 components, Construction 5). The **fuel line pump** wants Biofuel refining, the **water line pump** Electricity.
2. Select one and press **Plan new fuel line** or **Plan new water line**. On the world map, click your other home.
3. **Read the window**: the steel, the days of work, and what each kind of pipe brings in a day. Choose one.
4. **Send a caravan with the steel and somebody who can build.** Select it on the world map and press **Lay the planned fuel line**.
5. **Set the pumps**: one sends, one takes in.

**Bring something that digs.** Half the work is the trench, so an excavator or a drill rig helps here more than a helicopter does.

## Which pipe

| Pipe | For each tile | Chemfuel a day, 5 / 10 / 20 tiles | Water a day, 5 / 10 / 20 tiles |
| --- | --- | --- | --- |
| **Steel pipe** | 80 steel | 629 / 433 / 298 | 2,516 / 1,730 / 1,190 L |
| **With pumps on the way** | 80 steel, and at every fifth tile 60 steel and 2 components more | 629 at any length | 2,516 L at any length |

- **The sending pump powers the ones on the way**: 200 W each, on top of its own 450 W. It draws 50 W when nothing flows.
- A tile of pipe holds 8 chemfuel, or 40 L of water.

## The pumps at home

**The fuel line pump:**

- **Sending:** haulers fill it with chemfuel. If it stands on a pipe that carries chemfuel, from Rimefeller or D'thorga Chemistry, it draws on that by itself. Vanilla Chemfuel Expanded's pipes fill it too.
- **Taking in:** it gives what arrives to Rimefeller's or D'thorga Chemistry's pipes. **Without either, it stacks chemfuel on the cells round it**, and stops when they are full. It cannot give to Vanilla Chemfuel Expanded's pipes.

**The water line pump** needs plumbing with a water tower under it or against its side, at both ends. **It never sends contaminated water**, and says so.

**Leaves ... at home** sets how much a sending pump leaves in the tanks it draws on, so that the other home does not drink you dry.

**When nothing flows**, select the pump. It says why: no power, nothing to send, nobody taking any in, or a pipe that is not whole.

## The gas line

**With D'thorga Industry and D'thorga Chemistry**, a gas line brings town gas home from the [gas works beside a pit](pits.md#a-gas-works).

1. Build a **gas line end** at home (Architect, **D'thorga**; 120 steel, 3 components, Construction 5) and set it to **takes in**. The pit needs none: its gas works sends by itself.
2. **Plan new gas line** from the end or from the pit, and send a caravan to lay it: 80 steel for each tile.
3. Lay a **town gas pipe** from the end to a [works boiler](chemistry.md#the-works-boiler), a boiler house or a gas holder, and choose **town gas** in the boiler's window.

- **5, 10 and 20 tiles bring 294, 202 and 139 kg a day.** One works boiler at full fire burns about 64 kg.
- **Until something at home takes the gas, the end fills up and the gas works stands still.** That is how it is meant to be.
- **A broken gas line may burn**, more readily than fuel. It leaves no puddles.

## When it breaks

- **Pipes seldom break by themselves**: they rust slowly, and no storm reaches them. **Go over this fuel line** with a caravan makes them as good as new.
- **Enemies near it may cut it**, if you have switched on **Enemies cut your lines and cables** in D'thorga Framework's settings. Their fires are the ones to fear.
- **What was in the broken tile runs out**, with some from either side. Clean the puddles at home before anything lights them.
- **Mend it** with a caravan: 20 steel for a tile.

<!-- guide covers: PhobosFramework_FuelLinePump at the-pumps-at-home -->
<!-- guide covers: PhobosFramework_WaterLinePump at the-pumps-at-home -->
<!-- guide covers: PhobosChemistry_GasLineEnd, PhobosChemistry_TownGas*, PhobosChemistry_PipeTownGas*, PhobosChemistry_ValveTownGas at the-gas-line -->

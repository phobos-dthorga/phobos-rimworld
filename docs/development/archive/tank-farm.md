# The tank farm: bulk storage for D'thorga Chemistry's fuels, cold liquids, asphalt and dry goods (16 Dec 2026)

**Status (17 Dec 2026):** the pictures (TF1) are done: the owner picked try 1 of each on the Picks page, and they ship in
D'thorga Chemistry at 512 px, cut by `scripts/art/painted_cutaway.py` with each gauge window clear. **TF2 is built** (Framework
0.741.0, Chemistry 0.10.0): the fuel tank and the cold sphere, with the hatch both ways ([below](#tf2-as-built)). **TF4 is built**
(Framework 0.742.0, Chemistry 0.11.0): leaks, fire and bursting for those two ([below](#tf4-as-built)). **TF3 is built** (Framework 0.743.0, Chemistry 0.12.0):
the liquid pipe, from the kerosene still, the crude column and the air plant into the tanks ([below](#tf3-as-built)). **TF5 is built**
(Framework 0.744.0, Chemistry 0.13.0): the heated asphalt tank and the dry bulk silo, the silo feeding the lime kiln
([below](#tf5-as-built)). **TF6 is built** (Framework 0.745.0, Chemistry 0.14.0): the fuel tank on Rimefeller's chemfuel
pipeline, sharing with Rimefeller's own tanks the way each tank's window says ([below](#tf6-as-built)). The owner answered the
asphalt tank's heater card (`tf-asphalt-heater`) with **"A setting"**, built in Framework 0.748.0 and Chemistry 0.15.0
([below](#the-heater-setting-as-built)).
**TF7 is built** (Framework 0.750.0, Chemistry 0.17.0): the fuel tank and the cold sphere feed the launch silo by liquid pipe
([below](#tf7-as-built)); every tank on the run gives at once, by what it can spare (the owner's card `tf-feed-order`, 17 Dec 2026).
**TF8 is built** (Framework 0.758.0, Chemistry 0.18.0): the heated asphalt pipe from the crude column to the asphalt tank, which sets
solid without power and clears once warmed again (the owner's card `asphalt-tank-piped`, 17 Dec 2026; [below](#tf8-as-built)). A heat ledger for a whole works would take this line in as its first user (a sketch: HM20 in [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md)); it stays as built until then.
**Each tank's good by its switches, pipes too, and Empty out are built** (Framework 0.746.0), the owner's asks of 17 Dec 2026
([below](#what-a-tank-takes-and-emptying-it)).
The owner's three cards are answered ([below](#the-owners-cards-of-17-dec-2026)). **Every plant now joins its pipes at any edge** (Framework 0.760.0, Chemistry 0.19.0, the owner's direction of 17 Dec 2026), with no ports, marks or flange legs ([below](#any-edge-as-built)); the sides and flanges TF3, TF7 and TF8 record are gone.
**TF9 is built** (the owner's go, 18 Dec 2026: "Go ahead and build TF9"), from the owner's four answers of 17 Dec 2026 ([options](#tf9-options)): **room heat is built** (Framework 0.771.0), and **a line that holds its asphalt** and **the generator hall on piped asphalt** and **the lime kiln's oil burner**, with the pictures the owner picked (Framework 0.774.0, Chemistry 0.21.0; [below](#tf9-as-built)). The hall counts asphalt at its real heat [O, 18 Dec 2026, card `tf9-asphalt-energy`: "Keep it: its real heat, about 40 MJ"]. Paving has a record of its own, [the road paver](../vehicles/vehicle-excavator.md#the-road-paver-and-roller-vehicles-that-lay-asphalt-roads-on-the-world-map-17-dec-2026).

Each gauge window, as the cut printed it (left, top, width, height, in shares of the picture from its top left), for the view in XML:

| Picture | Gauge window |
| --- | --- |
| `FuelTank.png` | 0.2979, 0.6504, 0.4033, 0.0342 |
| `ColdSphere.png` | 0.2998, 0.6465, 0.3848, 0.0312 |
| `AsphaltTank.png` | 0.3027, 0.6416, 0.3887, 0.0332 |
| `BulkSilo.png` | 0.3564, 0.6631, 0.2783, 0.0254 |

**Where it came from:** the owner, 16 Dec 2026: "we require silos for the storage of our various petrochemicals ^ ^", knowing it
needs paid art.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]**
general knowledge, unsourced; **[code]** read in our code or Defs.

## Read this first

- **Four buildings** [O, card of 16 Dec 2026: "Full tank farm"]: a **fuel tank**, a **cold sphere**, a **heated asphalt tank** and a
  **dry bulk silo**. A true silo holds dry bulk; liquids stand in tanks and very cold liquids in insulated spheres [C], so the names
  say which is which.
- **Each holds one thing at a time**, as the gas holder does [code]: it takes the first substance that comes, and is then for that one
  until it is empty.
- **Flasks and pipes both** [O, card: "Flasks and pipes"]: haulers empty flasks (or blocks, or sacks) in at its hatch and fill them
  from it, and the plants can pipe straight in, so the kerosene still, the crude column and the air plant fill a tank without hauling.
- **Tanks leak and burn, always** [O, card: "Leak and burn, no need for a setting ^ ^ This is a given in the game", and "things leaking
  and burning are an exception in the game"]. **This differs from the shared rule** that a high-risk behaviour has its own setting,
  off by default (`external/phobos-modkit/rules/designs.md`): in RimWorld, fuel that leaks and burns is part of the game, as a
  chemfuel stockpile burns today. The exception is written beside the rule in this repository's `AGENTS.md`.
- **The art cap is US$2.50** [O, card], two tries each, one pick each on the Picks page.

## What we have today [code]

| Good | How it comes out | Where it is kept |
| --- | --- | --- |
| Rocket kerosene | 1 kg flasks from the kerosene still and the crude column | Stockpiles, 25 to a stack |
| Liquid oxygen | 1 kg flasks from the cryogenic air plant, losing 1.5 % a day | Stockpiles |
| Asphalt | 1 kg blocks from the crude column (Rimefeller only) | Stockpiles |
| Bottled gas | Piped from the crude column | The gas holder (3 by 3, 1,500 mol) |
| Chemfuel and crude | Rimefeller's pipes | Rimefeller's own tanks |
| Quicklime, urea | From the lime kiln and the urea works | Stockpiles |

## The four buildings [A unless marked]

| Building | Size | Holds | Takes | Keeps | Research |
| --- | --- | --- | --- | --- | --- |
| **Fuel tank** | 4 by 4, bunded | about 8,000 kg | rocket kerosene, chemfuel, the heavy cut | warm liquids; no loss | Rocket propellants |
| **Cold sphere** | 4 by 4, on legs | about 8,000 kg of liquid oxygen (7,000 L) | liquid oxygen, liquid nitrogen | boils off 0.2 % a day, far less than a flask's 1.5 %: a big sphere has little surface for its volume [C] | Rocket propellants |
| **Heated asphalt tank** | 4 by 4, bunded | about 8,000 kg | asphalt | kept hot by a heater of about 2 kW; without power it cools, and below about 100 °C it will not run, so nothing can be drawn off until it is warmed again [C, figure A] | The crude column's, with Rimefeller only |
| **Dry bulk silo** | 3 by 3, tall | about 8,000 kg | quicklime, urea, and the kiln's feed: limestone and marble, as blocks or chunks [O] | dry; no loss | Lime kiln's |

- **Sizes are gameplay figures** [O, card of 17 Dec 2026: "Bigger from the start"; the figures A]: 8,000 kg of kerosene is 320 stacks
  of flasks off the floor, about eighty days of the crude column at triple firing. The silo was not named on the card; it grows from
  2 by 2 to 3 by 3 with the tanks (agent's choice). A real refinery tank holds thousands of tonnes [C].
- **Every tank shows how full it is**, in the colour of what it holds, through a gauge window in its roof, as the gas holder does [code].
- **Its window** shows the store, its contents and its temperature, with the plant window every machine already has [code].

## How they fill

- **Hatch both ways**: one hatch takes goods in (a hauler brings flasks) and gives them out (a hauler takes flasks away), with a
  "keep at least" and "fill to" level, so a launch silo or a generator hall can be fed by haulers from it [A]. The Framework's hatches
  take or give today, not both [code]; this is the Framework change TF2 needs.
- **Pipes**: the plants' product drums pipe into a tank. Gas goes along the gas pipe today [code]; whether liquids get a pipe of their
  own [O, card of 17 Dec 2026: "A liquid pipe of its own"]: a **liquid pipe**, drawn thicker and darker than the gas pipe, for kerosene,
  chemfuel, the heavy cut and liquid oxygen. The two never join, so a gas network and a liquid network can cross. Its tiles are drawn
  by script, as the gas pipe's are (`scripts/art/draw_gas_pipe.py`, no AI), so it costs nothing of the art cap [A]. Asphalt is not piped:
  the crude column's residue goes to the asphalt tank by hatch [A], as a hot heavy line needs its own heating. **Since TF8** it is, by a
  heated pipe of its own ([below](#tf8-as-built)).
- **With Rimefeller**, the fuel tank may join Rimefeller's chemfuel network through the plant links the crude column already uses
  (`Rimefeller:chemfuel`) [code], so either mod's tanks serve the other [A].

## Leaks, fire and bursting [O: always on]

Every figure here is the agent's proposal [A], from what the tank holds, never from dice:

- **A holed tank leaks.** Each hit takes a share of the hit points; below about half, it spills a little of what it holds each hour as
  fuel puddles (the game's own `Filth_Fuel`), which can catch.
- **A tank in a fire heats**, and a fuel tank that is destroyed while holding fuel bursts into flame, its radius set by how much it holds,
  as a stack of flasks' blast grows with its count today [code].
- **The cold sphere vents** when holed: its liquid boils away fast, and oxygen-rich air makes fires near it fiercer [C]. It never burns
  by itself.
- **The asphalt tank leaks slowly** and its spill sets hard; it burns only in a fire already going.
- **The silo** spills dust when holed; quicklime spilt is a hazard to skin [C] (a later tie-in with D'thorga Medical, not this design).
- **A warning comes first**: the tank's line says it is leaking and how fast, and an alert names it, so the player can see a loss coming
  and mend it, as every plant is mended today [code].

## The owner's cards of 17 Dec 2026

| Asked | The owner's answer |
| --- | --- |
| How liquids reach the tanks by pipe | **A liquid pipe of its own** |
| How big the tanks are | **Bigger from the start**: 4 by 4, about 8,000 kg each; the pictures were rewritten for it before running |
| What the silo takes | **Ours, plus the kiln's feed**: quicklime, urea, and limestone and marble blocks and chunks |

## The four questions

- **Lets** a colony keep its fuels and cold liquids in bulk, off the stockpile floor, pipe them straight from the plants, and keep liquid
  oxygen for weeks rather than days.
- **Stops** nothing a player has today: flasks and stockpiles still work.
- **Changes** how a colony plans its works: a tank farm is a place to guard, a bund and spacing matter, and a fire there is a disaster.
- **Noticed by** raiders' fire and explosives, the colony's fire-fighters, the launch silo and the generator halls (fed from it by
  haulers, or later by pipe), and Rimefeller's chemfuel network where both are active.

## Trade

The four buildings are built in place and never packed up, so they need no row in `config/trade-stock.json` (the shared trade rule
covers items and machines that pack up). Nothing new is sold [A].

## Cost to run [A]

A tank that nothing fills or empties is idle: the plant model works it out with the other plants, once a few hundred ticks [code]. The
asphalt tank's heater is the only steady sum; leaks are worked out only while a tank is damaged.

## An order of slices (agent's default)

| # | Slice | Needs first |
| --- | --- | --- |
| TF1 | **The four pictures**, paid, two tries each (US$2.50 cap). **Done** 17 Dec 2026 | The owner's run in Companion |
| TF2 | **The fuel tank and the cold sphere**, with the hatch both ways. **Built** 17 Dec 2026 | TF1 |
| TF3 | **The liquid pipe**, and pipes into the tanks from the kerosene still, the column and the air plant. **Built** 17 Dec 2026 | TF2 |
| TF4 | **Leaks, fire and bursting** for the fuel tank and the cold sphere. **Built** 17 Dec 2026. A ramming can bring a full store aboard a ship below half: [SA13](../space/secured-aboard.md#piece-3-as-built) | TF2 |
| TF5 | **The heated asphalt tank and the bulk silo**, the silo feeding the lime kiln by hauler. **Built** 17 Dec 2026 | TF1 |
| TF6 | **Rimefeller's chemfuel network** joined to the fuel tank. **Built** 17 Dec 2026 | TF2 |
| TF7 | **The launch silo fed by pipe** from the fuel tank and the cold sphere. **Built** 17 Dec 2026 | TF3 |
| TF8 | **The heated asphalt pipe**, from the crude column to the asphalt tank, set solid without power (the owner's card `asphalt-tank-piped`). **Built** 17 Dec 2026 | TF3, TF5 |
| TF9 | **Chosen 17 Dec 2026**: the generator hall and a lime kiln burner on piped asphalt, a line that holds its asphalt and spills, heat into the room, no flow rate ([options](#tf9-options)). **Built** 18 Dec 2026: room heat, a line that holds its asphalt, the generator hall and the kiln's oil burner ([as built](#tf9-as-built)) | TF5, TF8 |

## TF2 as built

Every figure here is the agent's [A], for the owner to revise, unless marked.

- **The hatch both ways** [code, Framework 0.741.0]: a `PlantHatch` with `both`. Haulers bring its goods in while the store is below
  **Fill to** (25, 50, 75 or 100 %; 100 % to start) and more of the good lie about the colony than **Leave out** (0, 25, 75 or 150; 25
  to start, the hatch's `keepOut`); they take goods out while it holds more than **Keep at least** (0, 10, 25 or 50 %; 0 to start) and
  fewer than Leave out lie about. The two never hold at once, so nothing is carried in and straight back out (`TwoWayHatchRule`,
  tested over every level). An order by hand ignores the levels. **Keep by levels** off leaves it alone. The levels are per store and
  saved on the building.
- **One good at a time** [code]: a store is for the good that covers all it holds, the narrowest where several do (`OneGoodRule`), so a
  tank of rocket kerosene is not for chemfuel, whose middle cut is kerosene too. While it is empty, a good already on its way claims it,
  so two haulers never bring two goods at once. A store holding something none of its goods is made of (the heavy cut, once pipes bring
  it) neither takes nor gives by hand.
- **"Lie about the colony"** counts every stack of the good on the map that is not forbidden, in stockpiles or on the floor [code].
- **Fuel tank**: 47,000 mol, which is 8,005 kg of rocket kerosene (dodecane) or about 6,970 kg of chemfuel, since room is counted in
  moles and chemfuel's light cut is lighter molecules [code]. 400 steel, 2 components, 600 hit points, 12,000 work, construction 6.
- **Cold sphere**: 250,000 mol, 7,999.5 kg of liquid oxygen, boiling off 0.2 % a day (a store's `lossPerDay`, compounding, vented to the
  open air and not to any room: a simplification). 450 steel, 4 components, 500 hit points, 14,000 work, construction 7.
- **Neither takes power**, and neither is heard: they have nothing at work. Each has one reading, what it holds, and its window.
- **Not yet**: the heavy cut and liquid nitrogen are known to the stores for TF3's pipes, but no flask of either exists, so no hatch
  takes them. Leaks, fire and bursting came with TF4 ([below](#tf4-as-built)).
- **Test rows** 2640 and 2641 in `docs/development/in-game-test-pass.md`.

## TF3 as built

The owner's card of 17 Dec 2026: "A liquid pipe of its own", thicker and darker than the gas pipe, its tiles drawn by script, never
joining a gas network, carrying kerosene, chemfuel, the heavy cut and liquid oxygen, and not asphalt. Every figure below is [A]
unless marked.

- **The pipe** is `PhobosChemistry_LiquidPipe` and `PhobosChemistry_LiquidPipeUnderFloor` (3 and 4 steel; 120 hit points; rocket
  propellants), class `Building_PhobosLiquidPipe`, a subclass of the gas pipe's so the gas pipe's class name, held in saves, stays.
  Its tiles come from `scripts/art/draw_gas_pipe.py --only liquid`: a 14-pixel half-width against the gas pipe's 10, in darker greys
  (the gas tiles were drawn again and are byte for byte as before). On a machine its legs are 38/96 of a cell wide against 28/96.
- **Two networks** [code]: `MapComponent_PhobosPipes` is the gas pipe's old map component made abstract, with
  `MapComponent_PhobosGasPipes` and `MapComponent_PhobosLiquidPipes` under it. Each finds runs among its own kind of pipe and its own
  kind of port only, so the two never join and may cross on one cell. The rules beneath (`PipeNetRule`, `PipeRunRule`) are the same
  game-free ones.
- **The goods**: `PhobosLiquidDef`, beside `PhobosGasDef`, both under `PhobosPipedDef`: rocket kerosene (kerosene), chemfuel (naphtha,
  kerosene and gas oil), the heavy cut (gas oil) and liquid oxygen. A store's good is the **narrowest** def that covers all it holds,
  so a drum of kerosene alone is kerosene and not chemfuel. The colours are authored.
- **Ports** [A, flanges measured on the pictures]: the still's blue kerosene drum and red chemfuel drum, the crude column's kerosene
  drum (with Rimefeller) and the air plant's oxygen flask **give**; each tank **holds** at all four painted nozzles, so a pipe may come
  from any side. A holder's port names no liquid (`<pipe>Liquid</pipe>`): it takes the run's good, as the gas holder takes its gas,
  and only one its plant **knows**. Placing a tank on a run of a good it cannot keep is refused ("The fuel tank cannot keep liquid
  oxygen"); a holder on such a run is left off it, never filled.
- **A liquid giver sends only its own good**: a still's kerosene drum keeps any naphtha off-cut in it, as its hatch already did. Gas
  givers send all they hold, as before.
- **Fixed on the way**: a plant's gauge took its colour from a gas only, so the tanks and the stills' drums drew no bar.
- **Not done**: the heavy cut is defined but nothing pipes it out yet (no machine makes it apart); liquid nitrogen is known to the
  sphere but not piped, as the air plant sends its nitrogen out as gas; asphalt is not piped, by the card; the crude column's
  chemfuel stays on Rimefeller's pipeline (TF6).
- **Test rows** 2644 and 2645 in `docs/development/in-game-test-pass.md`.

## TF4 as built

The owner's card of 17 Dec 2026 [O]: tanks always leak and burn, with no setting (the exception beside the rule in `AGENTS.md`);
below about half its hit points a fuel tank spills a little each hour as `Filth_Fuel`, which can catch; destroyed while holding fuel
it bursts into flame, its radius by what it holds; the cold sphere vents fast when holed, makes nearby fire fiercer and never burns
itself; a warning first, in its inspect line and an alert; figures from what it holds, never dice; the rule game-free in the plant
model. Every figure below is the agent's [A], for the owner to revise.

- **The rule** [code, `Rules/StoreBreachRule.cs`, tested in `TankFarmTests`]: a store vessel may carry a `breach`. How holed it is runs
  from 0 at its `below` share of hit points (0.5 for both tanks) to 1 at none. It loses `fullPerHour` of a full store an hour times how
  holed, times the square root of how full: a hole lets out what stands above it as fast as the square root of its height (Torricelli's
  law [C]). A simplification: the hole is taken to be low on the wall, and the tank's shape is not counted.
- **Fuel tank** (`Spills`): 1 % of a full tank an hour at no hit points, so about 40 kg an hour full at a quarter of its hit points,
  20 kg an hour a quarter full. Each 10 kg spilt makes one `Filth_Fuel` puddle, laid round the tank's foot one cell after the next, so a
  long leak spreads along its side; what is under 10 kg is carried to the next (saved on the tank).
- **Its burst**: destroyed (killed, not taken down) with fuel in it, a flame explosion at its middle of 9 cells when full, as the cube
  root of what it held (4.5 cells at 1,000 kg), at most 9, with a fuel puddle laid on every cell it reaches (the game's own
  `preExplosionSpawnThingDef`, at a chance of 1, so no dice). Kilogram for kilogram that is far less than a stack of flasks bursts (25
  kg to 2.35 cells): a tank that splits burns as a pool, not as a cloud of vapour [A, C].
- **Cold sphere** (`Vents`): 25 % of a full sphere an hour at no hit points, so about 1,000 kg an hour full at a quarter of its hit
  points. Nothing is laid on the ground. Every fire within 4 cells at a tonne an hour (as the cube root of the rate, 8 at most) grows
  by half a fire size an hour for each tonne an hour, to the game's biggest fire (1.75). Destroyed, it lets all it held go as one hour's
  venting: 8,000 kg reaches 8 cells and grows every fire there to its biggest. It starts no fire of its own [O]. **A simplification**:
  the air is not made richer in oxygen as a gas of its own; the fires near it are fed directly.
- **The warning** [code]: the tank's inspect text says "Leaking about 40 kg of rocket kerosene an hour until it is repaired" (the sphere:
  "Venting ..."), and the **Tank leaking** alert, high priority, names each tank with that line. Both read the rate the last look found.
- **How it runs** [code]: a comp beside the plant, `CompPhobosPlantBreaches` on each tank's ThingDef, looked at with the plants every
  250 ticks; while the tank is above half its hit points a look is one comparison. Repair is the game's own, by colonists in the home
  area.
- **Risk** [A]: high by the shared rule's grade (a whole tank and what stands near it can go at once), and on by the owner's exception,
  with no setting. The player can see it coming: a tank leaks, says so and is named in an alert before it is destroyed.
- **The four questions**: it **lets** a player see and stop a loss before it becomes a fire; it **stops** a tank farm being safe to
  leave unguarded or crowded; it **changes** where tanks are built (apart, in the home area, away from the colony) and makes repairing
  them urgent in a raid; it is **noticed by** raiders' fire and explosives, the colony's fire-fighters and repairers, the map's fires,
  and the player through the alert and the messages.
- **Not done**: a tank in a fire is not heated by it beyond the hit points fire takes from any building (Flammability 0.2); the asphalt
  tank and the silo come with TF5; a tank taken down loses what it holds without a spill, as before.
- **Test rows** 2642 and 2643 in `docs/development/in-game-test-pass.md`.

## TF5 as built

The owner's words of 17 Dec 2026 [O]: the asphalt tank 4 by 4, about 8,000 kg by hatch and never piped, held hot by a heater of
about 2 kW, cooling without power and drawing nothing off below about 100 °C until warmed; a slow leak whose spill sets hard and
burns only in a fire already going; the crude column's research, with Rimefeller only. The silo 3 by 3, about 8,000 kg of quicklime,
urea, limestone and marble as blocks or chunks, dry, no loss, feeding the lime kiln by hauler and spilling dust when holed; the lime
kiln's research. Every figure below is the agent's [A] unless marked.

- **The heat** [code, `Rules/HeatedStoreRule.cs`, tested in `AsphaltAndSiloTests`]: a store vessel may carry `heating` (kilowatts,
  the thermostat's `setCelsius`, the `flowsCelsius` it runs from, and the lagging's `lossWattsPerKelvin`). A store in the plant
  model keeps the weather's heat, so this one's heat lives beside it, in `CompPhobosHeatedStore`, and follows Newton's law of
  cooling [C], worked out exactly over each look. What it holds is what is in it (its substances' own heat capacity) and its walls'
  `wallKj`. What comes in is taken to come at the air's heat and is mixed in. The heater's draw goes through the building's power
  comp, beside the works' own (`SideKilowatts`).
- **The asphalt tank** (`PhobosChemistry_AsphaltTank`, in Chemistry's Rimefeller folder): 18,900 mol of residue, 7,991 kg; 2 kW
  [O], held at 150 °C, runs from 100 °C [O]; 12 W a kelvin, which holds it on about 1.6 kW at 20 °C outside and above 146 °C at
  -20 °C; walls of 1,000 kJ a kelvin. Full, it cools from 150 to 100 °C in about nine days, and the heater warms it from cold to
  100 °C in about twelve. 420 steel, 3 components, 550 hit points, 13,000 work, construction 6. Its gauge is drawn a warm dark
  brown, as asphalt's own black would not show.
- **Too cold to run** [code]: below `flowsCelsius` its hatch gives nothing, an order by hand is refused with the reason, and a hole
  lets nothing out (`IPlantStoreFlow`, asked by the hatches and the breaches). Its inspect text gives its heat, and how long until
  it runs again or sets.
- **Its leak**: `Spills`, 0.2 % of a full tank an hour at no hit points (about 8 kg an hour full at a quarter of them), as
  `PhobosFilth_Asphalt`: the game's puddle picture tinted near black, flammability 0.5, slow to clean (400 work against fuel's 70),
  never washed by rain. It never bursts. **A simplification**: asphalt goes soft over a range, and the blocks are taken to melt
  into it with no heat of melting.
- **The silo** (`PhobosChemistry_BulkSilo`): 80,000 mol, which is 8,007 kg of limestone, 4,486 kg of quicklime or 4,805 kg of
  urea; room in moles happens to land near what their bulk weights fill alike [C]. 250 steel, 450 hit points, 8,000 work,
  construction 5, no power. Its gauge takes the colour of what it holds (a gauge's colour now falls back to the substance's).
- **One good, remembered** [code]: blocks, chunks and marble are all chalk, so a store remembers the good it was filled with
  (`OneGoodRule.For`'s `remembered`, saved as `PhobosPlant_filledWith`). Without that, the store would have given back the first
  of them, and twenty blocks could have come out as a chunk: free stonecutting.
- **Feeding the kiln** [code]: what a hatch both ways takes out (when the colony has fewer than **Leave out**) is carried by the
  same hauler straight to another plant whose inlet wants it, before a stockpile (`PlantHands.FeedJob`). The kiln's own haulers
  still fetch whatever lies about.
- **Its spill**: `Spills` with `dry`, 0.5 % of a full silo an hour at no hit points, as fast however full it is, since a heap's
  weight bears on the walls and not on the hole (Beverloo's law [C]): about 20 kg an hour at a quarter of its hit points, as
  `PhobosFilth_BulkDust`, which never catches and the rain washes.
- **Risk** [A]: low to moderate by the shared rule's grade: slow losses, said in the inspect text and the **Tank leaking** alert,
  and a cold tank loses its use, not its goods. On, with no setting, by the owner's exception for leaks.
- **The four questions**: it **lets** a colony keep asphalt and dry goods in bulk, off the floor, and feed the kiln from a store;
  it **stops** asphalt being drawn off from a tank left without power; it **changes** how power is planned (a steady 1.6 kW) and
  how fast a tank is filled; it is **noticed by** the power grid, haulers, the lime kiln, raiders' fire and the alert.
- **Not done**: a destroyed asphalt tank or silo loses what it holds, with no pool or heap; quicklime dust is not yet a hazard to
  skin (a later tie-in with D'thorga Medical). The heat a tank loses warms its room since Framework 0.771.0 ([TF9](#tf9-as-built)).
- **Test rows** 2646, 2647 and 2648 in `docs/development/in-game-test-pass.md`.

## TF6 as built

The ask [O, 17 Dec 2026]: the fuel tank joined to Rimefeller's chemfuel network, with Rimefeller only, so either mod's tanks serve
the other; a tank of rocket kerosene must never take chemfuel nor give its kerosene as chemfuel. Which way it flows was asked on
card `tf-pipeline-flow` (17 Dec 2026), and the owner answered **"A switch per tank"** [O]: each tank chooses in its window to even
out, keep the overflow, or only give. Every figure below is [A] unless marked.

- **Why it must move chemfuel at all** [code, Rimefeller's `PipelineNet`]: Rimefeller's machines draw only on its own tanks
  (`FuelStorage`, through `PullFuel`), and its refinery pushes only into them. Our tank is not one of them, so it serves them by
  moving chemfuel into and out of them, through the plant link the crude column already uses (`Rimefeller:chemfuel`, one unit a
  chemfuel, 0.8 kg). A pipeline with no Rimefeller tank on it has nothing to serve, and the link moves nothing.
- **A switch per tank** [O] (`PlantLinkRule.Share`, tested in `PlantLinkRuleTests`): the tank's window shows a fourth level row,
  **Pipeline**, only while it has a link both ways and Rimefeller is loaded, saved on the tank (`PhobosHatch_pipeline`). Each way
  moves at most 200 units an hour (160 kg), and only the pipeline's tanks not set to drain count:
  - **Even out** (to start, the agent's pick): the tank and the pipeline's tanks are held at one share of full between them. It takes
    while they are fuller and gives while they are emptier; nothing moves while the two shares are within 2 points of each other,
    so a busy pipeline does not send a little back and forth at every look.
  - **Overflow**: it takes only what leaves the pipeline's tanks fuller than 95 %, and gives back only to keep them at 10 %; between
    the two, nothing moves.
  - **Only give**: it never takes, and fills the pipeline's tanks while they have room.
  - **The tank's own levels bound every way**: it never takes above **Fill to** nor gives below **Keep at least**, and a tank already
    past a level moves nothing that way.
- **One good** [code]: the link is both ways (`PlantLink.both`) and for one of the hatch both ways' goods (`good`: Chemfuel). It
  asks the hatch which good the store is for now (`OneGoodRule`, and a hauler already on the way with rocket kerosene claims an
  empty tank as before). A tank of rocket kerosene stays apart, and its line says **Holds rocket kerosene: kept apart from
  Rimefeller's oil pipeline**. What comes in is split 30/45/25 into the light, middle and heavy cuts, as the hatch splits a can;
  what goes out is the three cuts together, as the crude column's chemfuel drum gives them.
- **The player's switches** [code]: **Keep by levels** off leaves the tank alone by pipeline as well as by hand, and **Chemfuel**
  unticked in its window keeps the pipeline from filling it, so an empty tank on the pipeline can be kept for rocket kerosene. The
  two tips in the window say so now. A tank off the pipeline says nothing: joining it is the player's choice.
- **The tie-in** [code]: `mods/PhobosChemistry/Mods/Rimefeller/Patches/FuelTank_Pipeline.xml`, loaded only with Rimefeller, gives
  the fuel tank Rimefeller's own pipe part (as the crude column has), its plant the link, and its description a sentence about it.
  The Framework's core holds the rule and the link; it references no Rimefeller code, which stays in `PhobosFramework.Plants.Rimefeller`.
- **Risk**: none new. Chemfuel moves between tanks the player owns; nothing is lost or made. No setting.
- **The four questions**: it **lets** a Rimefeller colony keep its chemfuel in our bigger tank and still run its generators from the
  pipeline, as a shared store, an overflow or a supply, tank by tank; it **stops** an empty tank on the pipeline staying empty for rocket
  kerosene unless chemfuel is unticked; it **changes** where the fuel tank is built (on the pipeline, beside a Rimefeller tank); it is
  **noticed by** Rimefeller's tanks, refinery and machines on the pipeline, the tank's inspect line and its gauge.
- **Not done**: Rimefeller's tanks see our tank only through what it moves, so its overlay and totals do not count our chemfuel; the
  cold sphere and the asphalt tank join nothing of Rimefeller's (it has no liquid oxygen or asphalt network).
- **Test rows** 2649 and 2650 in `docs/development/in-game-test-pass.md`.

## What a tank takes, and emptying it

The owner's words of 17 Dec 2026 [O]: the fuel tank should be told whether it takes kerosene, chemfuel or both, "because right now,
due to the randomness of it, it is really hard to plan things throughout one's plant design"; and there should be a way to dump all a
tank holds as goods onto the ground nearby, "applicable too for any of our other silos where this would be fitting", since "it's
really hard to trade these kinds of goods otherwise". Every choice below is the agent's [A] unless marked.

- **What it takes was already a switch at its hatch** [code, since TF2]: the tank's window has a switch for each good beside **Keep
  by levels** (Rocket kerosene, Chemfuel), and haulers bring a good only while it is lit. Both lit is the old "first that comes". The
  owner's save of 17 Dec 2026 held no switch changed on any of its three tanks, so they were easy to miss. What was missing was the
  **liquid pipe**: it filled a tank with whatever its run carried. **Now a pipe brings only what is lit too**, so a tank with chemfuel
  switched off stays off the still's chemfuel drum and takes from its kerosene drum alone.
- **How a pipe's good is matched to the switch** [code, `OneGoodRule.Match`]: a piped good is the hatch good made of just the same
  substances, so the still's chemfuel is the tank's chemfuel and its kerosene the tank's rocket kerosene. A good no hatch good is made
  as (the heavy cut) has no switch and is never kept off.
- **A tank that will not take a pipe's good stands apart from that run** [code, `MapComponent_PhobosPipes`]: it names nothing at that
  nozzle, so taking another good at its other nozzles never makes the first run a clash, and the still's chemfuel goes on to any other
  tank on it. A tank kept off a run neither takes from it nor gives to it. Its inspect text says "Takes no chemfuel from its pipe: it is
  switched off in its window".
- **Empty out** [code, `CompPhobosPlant.EmptyCommand`]: a button on every store with a hatch both ways: the fuel tank, the cold
  sphere, the heated asphalt tank and the bulk silo. Haulers carry every whole good out, whatever **Keep at least** and **Leave out**
  say, one stack at a time, to a stockpile, or set it down beside the tank where no stockpile will take it. Nothing comes in meanwhile,
  by hand, by pipe or by Rimefeller's pipeline. A cold asphalt tank waits until it is warm again, as its hatch does. Once less than one
  good is left, the rest drains away, the button switches itself off, a message says so, and the tank is free to take any of its goods.
  The button is greyed while there is nothing a hauler could carry out, with the reason.
- **Not a building of its own**: the owner offered "some kind of additional furniture item" as another way; a button on the tank
  itself needs no room, no art and no second store [A]. A drum-filling stand would be a building to draw (the paid route), and could
  come later if the button proves too slow.
- **One hauler at a time**: the hatch is one place to stand, as the many-hands rule allows; emptying a full fuel tank is 320 stacks
  of flasks.
- **Saved** [code]: the order is `PhobosPlant_emptying` on the building, so a save keeps a tank half emptied.
- **The four questions**: it **lets** a player choose which fuel a tank keeps, by hand and by pipe alike, and turn a tank's contents
  back into goods to trade, carry by caravan or move to another tank; it **stops** a tank silently filling with the wrong fuel from a
  pipe; it **changes** how a tank farm is planned (one tank per fuel, each fed from its own drum) and how fuel is sold; it is **noticed
  by** haulers, stockpiles, traders (the goods are now on the floor to sell), Rimefeller's pipeline and the pipes themselves.
- **Risk**: none to the player's things beyond what they order; no setting.
- **Test rows** 2651 and 2652 in `docs/development/in-game-test-pass.md`.

## The heater setting as built

The owner's card `tf-asphalt-heater` of 17 Dec 2026 [O]: **"A setting"**, 2 kW by default and the player's choice up to 10 kW.

- **D'thorga Framework's setting Heaters in heated tanks** (Heaters in heated tanks and pipes since Framework 0.764.0, TF8; under Machines with working parts, shown only where some plant has a heated store): **As
  built** to start, then **2 times**, **3 times** and **5 times** its rating (`HeatedStoreRule.HeaterSteps`, the steps between [A]).
  It is game-wide, as the other machine settings are, and every heated store takes it (`CompPhobosHeatedStore`): its warming, its
  draw and the hours its inspect text gives.
- **For the asphalt tank** [code, tested in `AsphaltAndSiloTests`]: 2, 4, 6 or 10 kW. A full cold tank runs again in about twelve
  days as built and about two at five times. **Once hot, any heater draws what the lagging loses**, about 1.6 kW at 20 °C outside;
  a stronger one only draws more while it warms. At -20 °C a 2 kW heater holds it above 146 °C; a bigger one holds it at 150 °C.
- **The four questions**: it **lets** a player who suffers power cuts or fills the tank fast get it running again in days, not weeks;
  it **stops** nothing; it **changes** how much power a warming tank asks of the grid (up to 10 kW for a while); it is **noticed by**
  the power grid and the tank's inspect text.
- **Test row** 2657 in `docs/development/in-game-test-pass.md`.

## TF7 as built

The ask [O, 17 Dec 2026]: the fuel tank and the cold sphere feed the launch silo's propellant tanks by liquid pipe, so a launch draws
rocket kerosene and liquid oxygen from the farm, not hauled flasks; a tank must give to a taker on its run, and kerosene never feeds
as chemfuel. Every choice below is the agent's [A] unless marked.

- **Why a new step** [code, `PipeRunRule`]: a run already levelled its holders with its takers, "as full as each other". That suits a
  gas holder and a converter's intake, but a fuel tank a tenth full would have left the silo's 44 kg tank a tenth full, never enough
  for a launch. So on the **liquid pipe only**, the third step is now a **feed** (`PipeRunRule.Share` with `holdersFill`): the holders
  fill every taker to full. Gas pipes are as before, so the ammonia converter and the urea works draw exactly as they did.
- **Keep at least bounds the pipe** [A] (`PipeRunRule.Spare`, `CompPhobosPlant.PipeFloor`): a tank never gives a taker what would take it
  below its own **Keep at least**, as haulers never do; with **Keep by levels** off it keeps nothing back. A share of its room in moles
  stands for the same share of its weight, as a tank holds one good. The level's tip now says so.
- **Which tank gives first** [owner's choice, card `tf-feed-order`, 17 Dec 2026: "All at once, by what each can spare"]:
  none; every tank on the run gives at once, each in proportion to what it can spare above its level. No tank is drawn dry
  while another stands full, and no rule about nearness or order needs a pipe's length.
- **The silo's inlets** [A]: `PhobosPlant_SiloTanks` gains two `Takes` ports, rocket kerosene at the middle of the west side and liquid
  oxygen at the middle of the east, where the Radio's picture has a seam; no flange is painted, so the pipe comes straight in. The
  patch gives the silo `PlaceWorker_PhobosPlantPorts`, so it shows its inlets while placed and refuses a spot where one would meet a
  pipe of the other liquid. Flasks still come to its hatches by hand: the two ways are not exclusive.
- **Kerosene never feeds as chemfuel** [code]: the silo's inlet names rocket kerosene, so its run is rocket kerosene. A liquid holder
  now gives only the run's good (its `only` is the run's substances), and a holder whose store holds anything else (a fuel tank of
  chemfuel, `CompPhobosPlant.HoldsOtherThan`) **stands apart from the run**, as a tank with a good switched off does since 0.746.0.
  Before, such a tank made the run a clash, and the tanks of rocket kerosene on it stopped too; now they go on giving, and the
  chemfuel tank's line says "Gives nothing to its pipe of rocket kerosene: what it holds is not rocket kerosene". The pipe still
  refuses to be laid from a chemfuel tank to the silo; the case arises when a tank on the pipe is filled with chemfuel by hand, its
  rocket kerosene switched off for a while.
- **Cost** [code]: nothing new is worked out except at the pipes' look every 250 ticks, one sum per run; a floor is one lookup.
- **Risk**: none new. Fuel moves only between the player's own tanks and the silo; nothing is lost or made. No setting.
- **The four questions**: it **lets** a colony launch again and again from the farm with no flasks carried, and keep a reserve in each
  tank by its level; it **stops** a tank of chemfuel ever fuelling a launch, and a tank being drawn below its level by the silo; it
  **changes** where the silo and the farm are built (within a pipe's run of each other) and makes **Keep at least** a launch reserve;
  it is **noticed by** the silo's inspect text and its launches, the tanks' gauges and lines, and the pipes.
- **Not done**: the pipe has no rate, as before, so the silo fills at the next look; the tanks feed only the silo, as no other machine
  takes a liquid yet (a generator hall fed by pipe would need its own `Takes` port); **Fill to** does not bound what a pipe brings into a
  tank, as before; the silo's inlets are not painted on its picture (a Radio picture, not this mod's).
- **Test rows** 2660 and 2661 in `docs/development/in-game-test-pass.md`.

## TF8 as built

The owner's answer to card `asphalt-tank-piped` [O, 17 Dec 2026; `docs/development/buildings-turn-2026-12-17.md`]: "a pipe that draws a
little power per cell to keep asphalt runny, ports on the tank and the crude column, flanges painted on the tank, and a line that sets
solid if its power fails, cleared by warming it again". Every figure and choice below is the agent's [A] unless marked.

- **A third pipe** [code]: `PipeKind.Heated`, with `MapComponent_PhobosHeatedPipes` beside the gas and liquid ones, under the same
  `MapComponent_PhobosPipes` and the same game-free `PipeNetRule` and `PipeRunRule`, so it never joins a gas or a plain liquid pipe and
  may cross either. Its good is `PhobosLiquid_Asphalt`, a `PhobosLiquidDef` with `heated`: a port naming it joins the heated pipe, and
  the plain liquid pipe will not carry it. The pipe is `PhobosChemistry_HeatedPipe` and `PhobosChemistry_HeatedPipeUnderFloor` (4 and
  5 steel, 120 hit points, crude distillation), class `Building_PhobosHeatedPipe`, in Chemistry's Rimefeller folder, as asphalt is.
- **Its pictures** are drawn by `scripts/art/draw_gas_pipe.py --only heated`, no AI and no cost: the liquid pipe's width, in pale
  lagging so the asphalt's brown tints it plainly, with dark straps every quarter tile and the heating cable along its lower side, as
  the tank's own lagged nozzles are painted. A line that has set solid is drawn at 55 % of its colour, near black.
- **The heat** [code, `Rules/HeatedLineRule.cs`, tested in `HeatedLineTests`]: each cell keeps its own heat, saved on the pipe
  (`PhobosHeatedPipe_kelvin`), and follows `HeatedStoreRule`'s Newton cooling with a cell's figures (`PhobosHeatedPipeExtension`): a
  60 W cable, held at 150 °C, runs from 100 °C, 0.35 W a kelvin through its lagging, 20 kJ a kelvin held. So it holds 150 °C on about
  45 W at 20 °C outside; without power it sets in about eight hours; its cable warms it from 20 °C to running in about ten; at
  -80 °C it could never warm it to run. **A line runs only while every one of its cells is warm enough**, so a length laid new, which
  starts at the air's heat, holds the line up until it warms [A, honest: it really is cold]. A line of no cells (two ports face to face)
  always runs.
- **"A little power per cell"** [O] **through the machines it joins** [A; card `tf8-line-power`]: each look, the cells' wants are
  summed and shared evenly among the machines on the line that have a power connection of their own (`CompPhobosPlant.LineKilowatts`,
  beside `SideKilowatts`), as a real trace is fed from a panel at one end [C]. The line is warmed while any of them has power. With
  none it asks on, so the grid sees a line that wants warming, as the tank's heater does. A line that no machine with power joins
  is never warmed, and its inspect text says so.
- **Spare heat first, then power** (Framework 0.764.0, Chemistry 0.20.0; the owner's answer to card `tf8-line-power`, 17 Dec 2026:
  [O] "Through the machines it joins and then only consume electricity if that is not sufficient"). Each look, the line takes up
  **30 %** [A] of the heat each machine it joins loses through its walls (`CompPhobosPlant.LostWatts`, from the plant's own losses),
  spread evenly over its cells [S: the hot asphalt carries it along], never more a cell than its cable could give. Its cables draw
  only what that leaves, and the room round the machine gets that much less heat (`LineSpareWatts`). Without power the spare heat
  alone warms it. **The shipped crude column at work loses about 5 kW**, so a line joined to it takes about 1.5 kW, enough to hold
  about 32 lengths at 15 °C (`HeatedLineTests`): a line from a working column draws no power, and its cable takes over while the
  column stands idle. A heated tank gives none: its heat is its heater's, already drawn from the grid. Its inspect text says what
  spare heat it takes.
- **"Sets solid if its power fails, cleared by warming it again"** [O]: a line below its running heat moves nothing at all
  (`MapComponent_PhobosPipes.Moves`). A **message** says when a line with a machine on it sets ("A line of asphalt has set solid
  without power") and when it runs ("... is warm enough to run"), pointing at it. Nothing more is needed to clear it: power and time.
- **Ports** [O: "ports on the tank and the crude column, flanges painted on the tank"]: **the picked tank picture already has three
  lagged nozzles with flanges** (north, east and south; the west side is its heater box), so the ports were measured on it and no paid
  run was needed: holders at (0,2) North, (2,1) East and (0,-1) South, flanges (-0.01,2.17), (2.13,0.07) and (-0.01,-2.22). The crude
  column gives at the foot of its black asphalt drum, (3,-1) South, flange (2.62,-1.48), measured as its blue drum's was. Its hatch
  still gives blocks.
- **A cold tank gives nothing to its pipe** [code]: a store whose `NotFlowing` says why gives no substance to a run, as its hatch gives
  nothing, but still takes. This holds for every pipe, and only a heated store ever says it.
- **Piped asphalt comes in at the line's heat** [code]: what a heated store takes from a heated line is told to it
  (`MapComponent_PhobosPipes.Arrived`, `CompPhobosHeatedStore.Piped`) and mixed in at the line's mean heat, not the air's. Without
  this, a tank fed all day by pipe would be cooled as if by cold blocks.
- **Cost** [code]: at the heated pipes' look every 250 ticks, one cooling sum per cell and one share per line; nothing for a map
  without them.
- **Risk**: low, by the shared rule's grade. A line that sets loses no asphalt, only time, and says so in a message and its line; no
  setting. **The setting Heaters in heated tanks and pipes** (relabelled from Heaters in heated tanks) makes the line's cable as much
  stronger as a tank's heater, up to five times (Framework 0.764.0; the owner's answer to card `tf8-heater-setting`, "Pipes too").
- **The four questions**: it **lets** a colony feed its asphalt tank straight from the column with no hauling; it **stops** asphalt
  moving along a line whose power has failed, until it is warmed again; it **changes** how a works is powered (a line is a steady draw
  that must not be cut) and where the tank stands (within a line's reach); it is **noticed by** the power grid, the column and the tank,
  the messages, and the pipes' colour.
- **Not done**: a pipe held nothing, so a set line kept no asphalt in it and breaking one spilt nothing, until Framework 0.774.0
  ([TF9](#a-line-that-holds-its-asphalt-framework-07740-chemistry-0210)); a line has no rate, as
  before; no machine but the tank takes asphalt by pipe. The cable's heat warms the room since Framework 0.771.0 ([TF9](#tf9-as-built)).
- **Test rows** 2681, 2682 and 2693 in `docs/development/in-game-test-pass.md`.

## Any edge, as built

The owner's direction (17 Dec 2026, of the storage silos first): "When a storage silo of ours is constructed, whether it takes gas or
fluid, the entire underside of it is laid out with the appropriate piping of what you would expect. There's no need for printing arrows
on each side instructing the player where to connect, nada, absolutely nothing like that. You build a gas and/or liquid pipe next to the
silo, it connects to the ones underneath, end of story. The same also applies to our refinery buildings and the like just as equally."
It brings our own pipes under the rule the vehicles and other mods' pipes already kept (`src/AGENTS.md`, "Anything that takes water or
piping has its own pipes beneath it", 9 Nov 2026). It replaces the sides and flanges of TF3, TF7 and TF8, and the owner's TF8 wording
"flanges painted on the tank". Framework 0.760.0, Chemistry 0.19.0.

- **A port says which store joins which pipe, never where** [O]: `PlantPort` has no `cell`, `side` or `flange`, and a store has one
  port on a pipe (a config error says so where it has more). The tanks' and the gas holder's four ports and the asphalt tank's three
  became one each.
- **Every edge cell joins** [O]: `PipeNetRule.Edges` gives each edge cell of the footprint and the cell outside it, a corner twice. A
  machine with one store on a pipe is joined at all of them, so its store links the runs on its different sides, as the four nozzles did.
- **A machine with several goods on one pipe** [A]: the launch silo (kerosene and oxygen), the kerosene still (kerosene and chemfuel), the
  ammonia converter and the urea works. At each edge it joins the store whose good is already on the pipe it faces, found once the
  machines with one store are placed (`PipeNetRule.PortForEdge`). A pipe with no good yet joins the machine's first store that gives,
  or else its first listed: the converter's ammonia, the silo's kerosene. An edge facing a good none of its stores is for stands apart.
  Such a machine is never refused a place for a pipe beside it, and does not let a run through from one side to another, so two goods
  never meet in it. Two such machines touching with no pipe between them do not join each other (agent's choice; none ships that way).
- **What it changes in counting** [A]: two machines side by side meet at every pair of touching edges, which the map's pipes count as
  one join, so a store is not shared twice; a pipe's inspect line counts the machines its run joins ("joining 3 machines"), not their
  edge places. Sharing already took each store once a run.
- **What went** [O]: the port arrows while placing and on a selected machine, the flange legs and their seven pictures (`Port`, and
  the gas, liquid and heated `PipeLeg` and `PipeJoint`), and the measured flanges in the plants' XML.
- **The underside is drawn** [O, A] (Framework 0.763.0): the owner saw Rimefeller's chemfuel pipe drawn under our buildings while
  our own pipes seemed to stop at the edge. Each plant's footprint is now drawn in the pipe's own picture, joined to its own cells and to
  each pipe or touching machine it meets, while a pipe or machine of that kind is placed and while the plant is selected
  (`PipeMarks.DrawUnderside`, worked out with the runs). A plant with one store on the pipe is drawn in its good; one with several has
  each edge in the good it joins there and the rest bare (agent's choice). No pipe thing is laid under a plant: on the launch silo, the
  kerosene still, the ammonia converter and the urea works the goods would merge into one run.
- **Save effects**: nothing about a run is saved, so a save loads with every plant joined at any edge. A pipe that met a machine's
  side before still meets it; a pipe laid beside a side that had no port now joins too.

## TF9 options

On 17 Dec 2026 the four things TF8 left out were put to the owner as cards (`config/decisions.json`), and **the owner answered all four the
same day** [O]. Their answers are carried into the table below and the cards are gone from the file. Every figure is the agent's [A] unless marked.

| Card | Asks | The owner's answer | Saves | Work while playing | The pipes' shared base (`MapComponent_PhobosPipes`) |
| --- | --- | --- | --- | --- | --- |
| `tf9-asphalt-user` | What uses piped asphalt besides the tank | [O] **"Generator Hall burns it" and "An oil burner for the lime kiln"**, with paving worked out apart: "I'm working on a paving solution with another session" ([the road paver](../vehicles/vehicle-excavator.md#the-road-paver-and-roller-vehicles-that-lay-asphalt-roads-on-the-world-map-17-dec-2026)) | A small asphalt tank in each hall, and the kiln's burner store | Each machine's own look | None: a `Takes` port on the heated pipe works today [code] |
| `tf9-line-holds` | Whether a line holds asphalt, and spills | [O] **It holds asphalt, and spills** (not the warming by hand) | One number a pipe, beside its heat; older saves start empty | One sum a line at each look | One new step, unused by the gas and liquid pipes |
| `tf9-room-heat` | Whether lines and tanks warm their room | [O] **Lines and the tank both** | None | One room lookup a length at each look | None: it stays in the heated pipe and the heated store |
| `tf9-line-rate` | Whether a line has a flow rate | [O] **Keep it: no rate** | None | Little | A limit in `PipeRunRule.Share`, which every pipe uses |

**Still to settle when it is built** [A]: how the hall counts asphalt's energy (the figures below show it can run nearly four large halls
from one column; built at its real heat, which the owner kept [O, card `tf9-asphalt-energy`]), and the kiln burner's picture, as an upgrade drawn on the kiln. Warming a set line by hand was not chosen: power and
time clear it, as TF8's words say.

### What uses piped asphalt

- **The road paver** [O, 17 Dec 2026: "a vehicle that did everything necessary to lay asphalt road in as few passes as possible ... on
  the world atlas"]: it replaces the paving plant this card first offered. It is filled from the heated tank by heated pipe and joins
  Rails and Roads of the Rim's road crews, its asphalt standing in for the road's chemfuel. Its design and seven `rp-` cards are in
  [the road paver](../vehicles/vehicle-excavator.md#the-road-paver-and-roller-vehicles-that-lay-asphalt-roads-on-the-world-map-17-dec-2026).
- **The floors are already the owner's choice** [O, 13 Dec 2026: "All four offered", asphalt floors and roads among them]: the crude
  column's slice FD5 ([fractional distillation](../machines-and-chemistry/chemistry.md#fractional-distillation-crude-oil-split-into-its-cuts-in-dthorga-chemistry-13-dec-2026)), never built. Real paving is about 5 % asphalt by weight, the
  rest stone [C]. At about 6 kg a tile [A], a column at full firing (139 kg a day) would pave about 23 tiles a day.
- **The generator hall** burns any fuel by its energy [code] and needs no new picture. It is no plant of the pipes' kind, so it would carry
  a small day tank, as the launch silo does. At about 40 MJ a kilogram [C], a full column's 139 kg would run nearly four large halls (42
  chemfuel of 34.2 MJ a day for 12 kW each [code]), about 46 kW for the column's own 5. As a log, as a block burns today, it is about 6 kW.
  **Against it**: the owner has "an extreme over-abundance of electricity" [O, 14 Dec 2026]. Asphalt stands in for heavy fuel oil, which
  is thinner: a simplification.
- **A burner for the lime kiln** would be an upgrade with its part drawn on the kiln (the shared rule on upgrades and pictures), and a
  small use.

### A line that holds its asphalt

- **2 kg a length** [A]: a metre of pipe of 50 mm bore holds about 2 litres. 30 lengths hold 60 kg, about ten hours of the column at full
  firing, and the line fills before anything reaches the tank. The heat sums stay as they are, since a cell's 20 kJ a kelvin already
  counts the asphalt standing in it [code].
- **Kept on each pipe, not on the line**: lines are found again whenever a pipe is built or goes, and are never saved [code].
- **A break spills only its own length** [A, a simplification]: one puddle of `PhobosFilth_Asphalt`, whose description names a holed tank
  today. A real open end would drain the line and the tank behind it, but the game cannot tell a break from a line being built. A set
  length, or one dismantled, gives its asphalt back as blocks. Attacks cannot damage a pipe under the floor [code], so it would spill only
  if something else destroyed it.
- **Warming by hand, not chosen** [O: the owner answered "It holds asphalt, and spills"], kept for the record: at 2 kW of torch [A], a length goes from 20 to 100 °C in about 13 minutes of game time, so 30 lengths are about
  seven hours for one colonist and under two for four, against about ten for the cable. Several may work at once (the many-hands rule).
  It is never needed: "cleared by warming it again" [O] stays true. The card's last option, by hand only, would change those words.
- **Risk** [A]: low. A few kilograms, and a set line is already announced by a message. No setting.

### Heat into the room

- A length loses about 45 W and the tank about 1.6 kW at 20 °C outside. By the plants' own measure (9 to the game for each 700 W [code])
  that is 0.6 and 20 a second, against 21 for the game's heater [code]: about 36 lengths, or one tank, to a heater.
- **A gap it closes**: since Framework 0.764.0 the spare heat a line takes from the crude column is kept from the column's room [code]
  and reaches no other. This lean is firmer than the last session's, which put room heat low: it is small, and makes the sum whole.
- **Risk** [A]: low; a line through a freezer warms it.

### A flow rate

- The column makes about 6 kg an hour at full firing and 17 at triple, so a believable rate, 300 kg an hour [A], would show only when two
  tanks even out. A rate on every pipe would be felt, and would change the gas pipes and the launch silo's feed (TF7), which work now.

**The four questions, for the leans together**: they **let** a colony pave its ground from its own crude, and hurry a set line; they
**stop** a hot line being broken without a mess, or run through a freezer without warming it; they **change** where a line is laid (under
the floor, away from fighting and cold rooms) and what asphalt is kept for; they are **noticed by** haulers and builders, the cleaners, the
rooms' heat and the power grid. Each is answered again in its own record when it is built.

## TF9 as built

The owner's go, 18 Dec 2026: "Go ahead and build TF9", on the four answers above [O]. Every figure and choice below is the agent's [A]
unless marked. Card `tf9-line-rate`, "Keep it: no rate" [O], needs no build: a line still moves all there is at its next look.

### Heat into the room (Framework 0.771.0)

- **What is lost is what the room gets** [code, `HeatedStoreRule.Lost`, `HeatedLineRule.Lost`; tested in `HeatedLineTests`]: at each look a
  heated store or a length of heated pipe gives its room the heat its heater or cable put in, less the heat it kept. That is the same
  Newton cooling the heat was worked out by, so it agrees with the lagging's loss added up second by second. Negative where the air is
  hotter, which takes heat from the room.
- **Into the game's own room heat** [code]: `GenTemperature.PushHeat`, at the plants' own measure (9 of the game's heat units for each
  700 W, `CompProperties_PhobosPlant.RoomHeatPerWattSecond`, now one figure for the plants and the pipes). A tank pushes at its own place;
  a length at its own cell, under the floor too [O: the card's words, "under the floor too"]. Outdoors the game takes it nowhere.
- **The sum is whole** [code]: since Framework 0.764.0 a line takes up some of the crude column's spare heat, which the column's room no
  longer gets; it now reaches the rooms the line runs through.
- **The figures**: the full tank held hot gives about 1.6 kW (about 20 of the game's units a second, against 21 for its heater); a length
  held hot about 45 W, so about 36 lengths give what one heater does.
- **Cost** [code]: one room lookup for each length at the heated pipes' look every 250 ticks, and one for each heated tank at its own.
- **Risk**: low, as the card said: a line through a freezer warms it. No setting.
- **The four questions**: it **lets** the heat a colony pays for keep a room warm; it **stops** a hot tank or line standing in a freezer
  for free; it **changes** where tanks and lines go (in a workshop that wants the warmth, round a cold room); it is **noticed by** the
  rooms' heat, and so by colonists, crops and food in them.
- **Test row** 2701 in `docs/development/in-game-test-pass.md`.

### A line that holds its asphalt (Framework 0.774.0, Chemistry 0.21.0)

- **2 kg a length** (`HeatedLineSpec.kilogramsPerCell`), saved on each pipe (`PhobosHeatedPipe_held`), as the record proposed: lines are found
  again whenever a pipe is built or goes, and are never saved [code]. A length saved before this holds nothing, so an older line fills once.
- **It fills first** [code, `MapComponent_PhobosHeatedPipes.Fill`, `HeatedLineRule.Spread`]: at each look a running line with empty lengths
  takes asphalt from the stores on it, the machines that give first (the crude column's drum), then the tanks, each only above its **Keep
  at least**, and never from a store too cold to run. The lengths fill one after another in the line's order. **Nothing moves along the
  line until every length is full** (`Moves`): 30 lengths take 60 kg, about ten hours of a column at full firing. With no rate (card
  `tf9-line-rate` [O]) a line fills from the tank at once, if the tank is hot and above its level.
- **When it sets, the asphalt stays in it** [code]; the heat sums are unchanged, as a cell's 20 kJ a kelvin already counted the asphalt in it.
- **When a length goes** [code, `Building_PhobosHeatedPipe.Destroy`, `HeatedLineRule.GivesBack`]: broken (its hit points gone) while the line
  runs, one patch of `PhobosFilth_Asphalt` on its cell; broken once set, or taken up by a builder for any reason, its asphalt as whole 1 kg
  blocks of `PhobosAsphalt`, two from a full length (agent's choice: set asphalt comes out in lumps, and a builder drains a length into
  blocks). **A simplification**, as the record said: a real open end would drain the line and the tank behind it, but the game cannot tell
  a break from a line being rebuilt. A pipe under the floor cannot be hit by attacks [code], so it spills only if something else destroys it.
- **Its inspect text** says what the line holds, and while it fills, how many kilograms more before any reaches the far end.
- **Cost** [code]: at the heated pipes' look, one sum over a line's lengths; a full line, the usual case, takes nothing more.
- **Risk**: low. A few kilograms, a patch of spilt asphalt that sets and burns only once a fire reaches it. No setting.
- **The four questions**: it **lets** a set line keep its asphalt rather than lose it; it **stops** a new line delivering at once, and a hot
  line being broken without a mess; it **changes** how much asphalt a long line ties up, and makes builders' blocks out of a taken-up line;
  it is **noticed by** cleaners (the spill), haulers (the blocks), the tank's gauge and the line's inspect text.
- **Test row** 2702 in `docs/development/in-game-test-pass.md`.

### The generator hall on piped asphalt (Framework 0.774.0, Chemistry 0.21.0)

- **A day tank in each hall** [code, `PhobosPlant_HallDayTank`, patched onto both halls with Rimefeller only, as asphalt is]: 40 kg (95 mol of
  residue), about a day of the large hall at full load and two of the small. A heated asphalt pipe laid against any side joins it, as the
  plants' pipes all do; it is a taker, so a heated tank on the line fills it, above the tank's **Keep at least**.
- **Into the hall's fuel tank by its energy** [code, `CompPhobosPipedFuel`, `PipedFuelRule`; tested in `PipedFuelRuleTests`]: at each look what the
  day tank holds goes into the hall's own fuel tank, as far as that has room, each kilogram counted as asphalt blocks are by hand: by the halls'
  energy rule, 40 MJ a kilogram [C, heavy fuel oil's heat; kept by the owner, 18 Dec 2026, card `tf9-asphalt-energy`: "Keep it: its real heat, about 40 MJ" [O]] against 34.2 for a unit of chemfuel. So the large hall at full
  load burns about 36 kg a day, and a column at full firing (139 kg a day) keeps nearly four running. The day tank holds only what the fuel tank has
  no room for yet. Asphalt blocks still go in by hand.
- **A simplification**, said in the Def: a real heavy fuel day tank is warmed by the engine's cooling water [C]; ours never sets.
- **A plant never sets a generator's output** [code, `CompPhobosPlant`]: a plant comp on a building whose power part makes power leaves that part
  alone, so the hall's output stays the hall's own.
- **Cost** [code]: one look of the day tank's plant and one sum each 250 ticks a hall. **Risk**: balance only, the card's subject. No setting.
- **The four questions**: it **lets** a column's asphalt run the colony's halls with no one carrying it; it **stops** nothing; it **changes** what a
  column is worth (power, as well as blocks to sell); it is **noticed by** the hall's fuel gauge, the tank's gauge and the power grid.
- **Test row** 2703 in `docs/development/in-game-test-pass.md`.

### The lime kiln's oil burner (Framework 0.774.0, Chemistry 0.21.0)

- **An upgrade, as the record said** [code, `PhobosChemistry_UpgradeOilBurner`, with Rimefeller only, as asphalt is]: 50 steel and 2 components,
  1,800 work, Construction 6, lime burning research. Its pictures are the owner's picks of 18 Dec 2026 [O], paid, one try each
  (`assets/phobos-chemistry/requests/oil-burner-paid.json`): on the map along the fire door, in the window on the fire box's wall with its
  nozzle into the fire.
- **A second burner in the kiln's works** [code, `Patches/LimeKiln_OilBurner.xml`]: from its own 30-litre store (24 kg) into the fire box,
  burning residue by a reaction of its own, so its heat is the residue's own figures: about 43.7 MJ a kilogram, near heavy fuel oil's 40 to 41
  [C]. At the wood fire's 5.5 kW it burns at most about 11 kg a day (tested in `PlantRunTests`), a small use of a column's 139 kg, as the record
  said. Air to spare 1.2, against wood's 1.5 [A, within heavy oil's usual 1.1 to 1.3]. It burns beside the wood fire when there is wood, each held
  back by the fire box's own watch.
- **Not there until fitted** [code]: the burner's size is 0 until the upgrade sets it (a device's `needs` lets the check pass a size of 0 only
  then), and a burner of size 0 is never waiting to be lit. Its pipe joins only once fitted (a port's `needs`): before, the kiln takes no asphalt.
- **The fire control works it** [code]: out puts it out; banked keeps it at the wood fire's banked share, 3 of 5.5 kW.
- **A simplification**: its store sits on the hot fire box, so the asphalt in it never sets.
- **The tests read the kiln as it ships with Rimefeller** [code, `ShippedPlants`]: our own patches that add to a plant's Def are laid on before
  the plants are read, so every plant test now checks the patched kiln.
- **Cost**: one more device in the kiln's sums. **Risk**: low. No setting.
- **The four questions**: it **lets** a colony burn lime with no wood, on a column's asphalt; it **stops** nothing; it **changes** where a kiln
  goes (on the asphalt line); it is **noticed by** colonists who light it, the tank's gauge and the kiln's window.
- **Test row** 2704 in `docs/development/in-game-test-pass.md`.

### The cold sphere for ammonia (Framework 0.858.0, Chemistry 0.26.0)

- **The owner's proposal** [O, 22 Dec 2026]: ammonia had no bulk store, only the gas holder's 25 kg, so "the Cold Sphere be an option for this while it
  does double-duty for LOX as well, given a player choice".
- **The choice is a control** [code, `ControlOption.keeps`]: **Keep for**, oxygen or ammonia. It starts at oxygen [A], so spheres in older saves are
  as they were. A sphere holding the other good only gives (`CompPhobosPlant.OnlyGives`) until it is empty; nothing is thrown away by the choice.
- **The size needed no change** [C, worked out]: 250,000 mol is 4,258 kg of ammonia, 6,980 L at the 0.61 kg/L the pipes carry it at, in a 7,011 L sphere.
- **Ammonia is on the gas pipe**, pressed to a liquid, so the sphere has a port on each kind of pipe. A gas holder is levelled with the machines on its
  pipe by how full each is; a sphere under 1 % full would have left the urea works' 800 mol inlet as empty, so a port may be **bulk**: it fills them, as
  tanks do on the liquid pipe (TF7), and keeps to **Keep at least**.
- **It loses 0.014 % a day** [C, worked out]: ammonia boils at -33 °C, so on a 15 °C day 48 degrees drive the heat in against oxygen's 198, and a mole takes
  23.3 kJ to boil against 6.8: 0.07 of oxygen's 0.2 %. Real ammonia spheres have a refrigerator to win that back; ours has none, a simplification.
- **Holed, it vents as fast as oxygen and feeds no fire** (`BreachSpec.feeds`). It harmed nobody in 0.858.0; since 0.859.0 it does ([below](#ammonia-poisons-the-air-framework-08590-chemistry-0270)).
- **Research is as it was**: rocket propellants, which itself needs nitrogen fixing.
- **The four questions**: it **lets** a colony make ammonia ahead and run the urea works through a power cut or a repair at the converter; it **stops** the
  same sphere keeping oxygen; it **changes** where the sphere stands (between converter and urea works); it is **noticed by** haulers and the gauge.
- **Test row** 2983 in `docs/development/in-game-test-pass.md`.

### Ammonia poisons the air (Framework 0.859.0, Chemistry 0.27.0)

- **Always, with no setting** [O, card `ch-ammonia-leak`, 22 Dec 2026: "Yes, always"], over the agent's lean of a setting that starts on.
- **The game's own tox gas** [code, `ToxicRelease`], by the rule of existing effects first: it spreads, fades, stops at walls and shut doors, and masks
  keep it out. D'thorga Medical already reads it as a caustic gas (eyes, throat, lungs, skin, wilting plants), which is what ammonia is [C].
- **Without Biotech there is no tox gas**, so those near and in sight are given the game's toxic build-up directly.
- **5 kg fills a cell** [A]. The game takes 3 of a cell's 255 units every 64 ticks in the open, so a sphere near full at a quarter of its hit points, about
  530 kg an hour, holds a cloud of some 230 cells. One that splits full lets out 850 cells at once.
- **The button poisons too** [A]: four tonnes let go harmlessly by hand would have made nonsense of the leak. The question before it says so.
- **The warning first**: the leak starts only below half its hit points, with the **Tank leaking** alert and its own line in the inspect text.
- **Not covered**: the converter's own small leak is still only seen and heard; that, and leaks from pipes, stay with CH17.
- **Test row** 2984.

## A next game

The tanks are plant blueprints of the Framework's kind, with one store each [code]. A next game's mod would need only its own
blueprints and pictures; the hatch both ways and the leak rule are written game-free in the plant model. The liquid pipe's
networks are the same rules as the gas pipe's; a next game needs its own pipe thing and its map's hook to find its ports. The heated
line's sums are game-free (`HeatedLineRule`); a next game needs a place to keep each cell's heat and a way to draw its power.

**Linked from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): tanks for solvent and waste liquor. That record's cards were answered on 24 Dec 2026; rows here change with the slice that builds them.

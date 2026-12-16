# The tank farm: bulk storage for D'thorga Chemistry's fuels, cold liquids, asphalt and dry goods (16 Dec 2026)

**Status (17 Dec 2026):** the pictures (TF1) are done: the owner picked try 1 of each on the Picks page, and they ship in
D'thorga Chemistry at 512 px, cut by `scripts/art/painted_cutaway.py` with each gauge window clear. **TF2 is built** (Framework
0.741.0, Chemistry 0.10.0): the fuel tank and the cold sphere, with the hatch both ways ([below](#tf2-as-built)). TF3 to TF6 wait.
The owner's three cards are answered ([below](#the-owners-cards-of-17-dec-2026)).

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
  the crude column's residue goes to the asphalt tank by hatch [A], as a hot heavy line needs its own heating.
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
| TF3 | **The liquid pipe**, and pipes into the tanks from the kerosene still, the column and the air plant | TF2 |
| TF4 | **Leaks, fire and bursting** | TF2 |
| TF5 | **The heated asphalt tank and the bulk silo**, the silo feeding the lime kiln by hauler | TF1 |
| TF6 | **Rimefeller's chemfuel network** joined to the fuel tank | TF2 |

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
  takes them. Leaks, fire and bursting are TF4: a tank today burns as any steel building does, and loses nothing when it is destroyed.
- **Test rows** 2640 and 2641 in `docs/development/in-game-test-pass.md`.

## A next game

The tanks are plant blueprints of the Framework's kind, with one store each [code]. A next game's mod would need only its own
blueprints and pictures; the hatch both ways and the leak rule are written game-free in the plant model.

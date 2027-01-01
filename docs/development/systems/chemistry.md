# Chemistry

**Status (1 Jan 2027):** living; written from the code at D'thorga Chemistry 0.53.0 and D'thorga Framework 0.1069.0. Built: borate ore to mine, the four machines of the boron line, and the neutroamine kettle with its neutron sources; the
chain from limestone, wood, water and air to quicklime and urea; the kerosene still, the cryogenic air plant and the crude
column; the tanks, the sphere and the silo; a pipe for each good and the heated asphalt pipe; the heat mains and the works boiler; fouling and turnarounds; leaks, fires and bursts of tanks;
the launch silo's own fuel tanks. **Passed in game by the owner:** no row.
**Accepted, seen often:** fourteen rows, listed under [Tests](#tests); the rest have no verdict yet. Leaks from pipes, acids,
plumes in the ground, asphalt floors, hydrogen from naphtha, a deep column and the works' medicines are designs only.

This page says how D'thorga Chemistry works now: machines whose insides are worked out from the chemistry, and the pipes and
tanks between them. **The mod is data; its code is D'thorga Framework's plants part.** Pages beside this one: the machine tab,
building upgrades and motor-pool power are on [power, top-up and machines](power-and-machines.md); lime and urea in a field's soil
are on [farming](farming.md#field-care). The player's words are in the [player guide's chapter](../../player-guide/chemistry.md),
and how to add a machine of your own is in [D'thorga Chemistry for modders](../../modding/chemistry.md).

## Read this first (gotchas)

- **The plants part loads only while D'thorga Chemistry is active.** It is an assembly of its own, switched on by the Framework's
  `LoadFolders.xml` (`IfModActive`). Another mod that makes a machine of this kind needs Chemistry active, or its package ID added
  to that list. The Framework's core asks the part things through one door, `PlantNetworks.Part`, which answers nothing when the
  part is away.
- **No yield, heat or ceiling is written down.** Heats of reaction and balance points are worked out from each substance's own
  figures. If a machine gives a wrong answer, a substance's figure is wrong, not the machine's.
- **The start-up check is strict.** A reaction whose atoms do not balance, a figure with no source, a port on no vessel or a part
  that nobody can mend is a red config error with the Def's name.
- **A machine is looked at once every 250 ticks**, whatever its Def's `tickerType`. One switched off, cold and still costs a
  comparison.
- **A shipped name never changes.** Saves hold substances' defNames and the keys of vessels, parts, controls and readings.
- **Each good has its own pipe, and pieces join only their own good.** Runs of different goods cross on one cell. A machine
  joins at any edge; no edge is marked for a good any more.
- **A pipe holds nothing**, a heat main's too, so it saves nothing, and breaking one spills nothing. The one exception is the heated asphalt pipe,
  which holds asphalt and can set solid.
- **Tanks always leak, burn and burst when badly damaged.** There is no setting for it, here or in the Framework.
- **A gravship's floor and the ground never join**, so a ship's pipes never tie it to the base below.
- **The crude column, the asphalt tank, the asphalt pipe and the kiln's oil burner exist only with Rimefeller.**
- **A machine draws what its insides use, watt for watt** (`PowerUnits`), on top of 10 to 40 W for its gauges. Its draw therefore
  changes with its work; the figure on the building's Def is only the gauges.

## What it does

### The first chain: limestone and air to urea

| Machine | In | Out | Power |
| --- | --- | --- | --- |
| Lime kiln (3×3) | About 20 logs and 1¼ chunks of limestone a day | About 15 kg of quicklime a day; carbon dioxide | None (10 W for its gauges) |
| Hydrogen cell (3×2) | Water, from a well of its own | About 1.1 kg of hydrogen a day; oxygen to the air | 2.4 kW |
| Air separator (3×2) | Air | Nitrogen, with 1.2 % argon | About 2.9 kW with the two below |
| Ammonia converter (3×3) | Hydrogen and nitrogen | Ammonia | Counted above |
| Urea works (3×3) | Ammonia and carbon dioxide | About 10 kg of urea a day, for the whole works | Counted above |
| Gas holder (3×3) | Any one gas | The same gas | None |
| Leaching tank (3×3) | 15 kg of borate ore a batch, carbon dioxide, a little water | About 13.5 kg of boric acid and 7.3 kg of limestone a batch, each about 9.5 hours; one kiln's gas makes about two a day | About 3 kW while it warms, 0.3 kW after |
| Roasting furnace (3×2) | 18 kg of boric acid a batch | About 10 kg of boron glass, in 4.6 hours cold and 3.2 hot | Up to 5 kW; 14 to 21 kWh a batch |
| Hydride line (3×3) | 6 kg of boron glass, 18.4 kg of chlorine, charcoal, hydrogen and water a batch | About 2.1 kg of decaborane and 59 kg of hydrochloric acid, in about 23 hours | 72 to 78 kWh a batch |
| Cage reactor (3×2) | 2 kg of decaborane and 1.2 kg of calcium carbide a batch | About 2.35 kg of carborane, in about 8 hours | Under 1 kWh a batch |
| Neutroamine kettle (3×3) | 1.5 kg of carborane, 5 kg of liquid oxygen, 3 kg of ammonia (6 with its bed) and neutrons a batch | 75 neutroamine at most (100 with its bed), in about 23 hours on a fusor | Under 2 kW |
| Fusor (3×3) | 4 kg of heavy water a batch | Neutrons for one kettle within 8 cells | 8 kW while it is called |
| Heavy water plant (3×3) | Water | About 8 kg of heavy water a day | About 5 kW |
| Arc furnace (5×5), set to carbide | 26 kg of quicklime and about 23 kg of charcoal a batch | About 30 kg of calcium carbide, in 5.8 hours | 108 kWh a batch |

Behind each is a small set of vessels, with devices between them and parts that wear:

- **The leaching tank** works in five steps (charge, leach, filter, cool, draw off), each a change to its own pumps, heater and valves
  ([batches](../../modding/chemistry.md#work-done-in-batches)). The limestone goes before the gas is let down: without its pressure the change would run back.
- **The other three boron machines** work in batches too, and say what they wait for. A hot vessel is charged from a measuring box, or it would take more as it turned it.
  The hydride line and the cage reactor breach as tanks do, and their decaborane bins feed a fire.
- **The kettle's batches are begun and emptied by hand** (`CompPhobosBatches`, `HandBatchRule`): skill sets the yield, and a batch that stands for over six hours loses some (a setting).
- **A neutron source is a building of its own** (`CompPhobosNeutronSource`), and a works that takes neutrons finds the strongest free one in reach (`CompPhobosNeutronUser`). Its dose goes through the one
  door, `RadiationDoses.Give`, from a map component that looks every 625 ticks and does nothing on a map with no source (a setting).
- **The arc furnace has two kinds of batch**, steel and calcium carbide, chosen by a control. Carbide spares its lining.
- **The kiln** burns lime where its shaft is hotter than 800 °C, and keeps burning through a power cut: the gas then leaves by a
  relief valve. Its fire is lit by hand and can be banked. Marble is a second good for the same hatch, switched off to start with.
- **The cell** uses 51 to 55 kWh for a kilogram of hydrogen. Half current makes each kilogram a little cheaper.
- **The separator** is a charcoal sieve. A worn sieve lets oxygen past, and **oxygen covers the converter's iron**, so a fault in
  one machine shows in another.
- **The converter** runs a loop at 150 bar over 2 kg of iron. The bed's heat is the player's choice: cooler gives a better balance
  and a slower reaction. A purge lets out the argon that builds up, and some hydrogen with it. Iron ages quickly above 500 °C.
- **The works** joins ammonia and carbon dioxide at 185 °C, strips what did not turn at 140 °C, and dries urea in a pan at 135 °C.

### Rocket propellants and crude oil

| Machine | In | Out | Power |
| --- | --- | --- | --- |
| Kerosene still (3×2) | About 140 kg of chemfuel a day | About 21 kg of rocket kerosene; some 116 kg back as chemfuel | About 1.9 kW |
| Cryogenic air plant (3×3) | Air | About 31 kg of liquid oxygen a day; nitrogen | About 4.2 kW |
| Crude column (6×4, Rimefeller) | About 405 units of crude a day | 188 units of chemfuel, 28 kg of kerosene, 139 asphalt, 6.5 kg of bottled gas | About 5 kW |

- **The still splits chemfuel** into three cuts, 30, 45 and 25 % (authored). Only the kerosene is kept; the lighter and heavier
  cuts go back as chemfuel.
- **The air plant takes hours to get cold.** Its argon leaves with the nitrogen, which a real plant would draw off apart.
- **The column splits crude** 2, 20, 12, 23 and 43 % from gas to residue (authored), at 0.8 kg for a unit. Firing at double makes
  more for more power; triple needs the taller column. At half fire it makes only a quarter of the kerosene. It burns its bottled
  gas off at 1.5 bar when nobody takes it.

**The launch silo burns what is made here.** With this mod, Signals and Society's launch silo has tanks of its own, and a launch
takes 40 kg of rocket kerosene and 100 kg of liquid oxygen (`CompPhobosLaunchPropellant`). They arrive by pipe or by hand.

### Tanks, the sphere and the silo

| Store | Size | Holds |
| --- | --- | --- |
| Fuel tank | 4×4 | 8,005 kg of rocket kerosene, or 6,970 kg of chemfuel |
| Cold sphere | 4×4 | 8,000 kg of liquid oxygen (loses 0.2 % a day), or 4,258 kg of ammonia (0.014 %) |
| Bulk silo | 3×3 | 8,007 kg of limestone, 4,486 kg of quicklime or 4,805 kg of urea; six goods in all |
| Heated asphalt tank (Rimefeller) | 4×4 | 7,991 kg, kept at 150 °C by a 2 kW heater; sets below 100 °C |

- **A store keeps to one good** (`OneGoodRule`) and remembers which. The sphere is told what to be kept for. A silo beside a lime
  kiln feeds it straight.
- **Hatches carry between the store and the stockpile**, both ways where the store allows it. Each good has a level to fill to, a
  level to keep, and a switch to leave it out.
- **The asphalt tank loses 12 W for each degree** it is above its surroundings: about 1.6 kW at 20 °C. Full, it takes about nine
  days without power to set, and about twelve to warm again.
- **A generator hall gets a 45-litre day tank** with Rimefeller, so an asphalt pipe feeds it by the energy in the fuel
  (`CompPhobosPipedFuel`).

### Heat mains and the works boiler

Three grades of heat ([the design](../machines-and-chemistry/works-heat.md)), each a `PhobosHeatGradeDef` with a pipe, a pipe under the floor and a valve. A main
is a sum of kilowatts: no pressure, no rate, nothing in the pipe.

| Grade | Heat | A cell loses, at 20 °C | Gives | Takes |
| --- | --- | --- | --- | --- |
| High steam | 250 °C | 18 W | Works boiler, about 20 kW; ammonia converter, 40% of what it loses, about 0.6 kW | Nothing built but a let-down valve |
| Low steam | 130 °C | 7 W | Crude column, 30% of what it loses, about 1.5 kW, less what the asphalt line takes first | Asphalt tank and line, held at 110 °C |
| Warm water | 60 °C | 2 W | A let-down valve | Radiators, 0.544 kW each at most |

- **The works boiler** burns wood or chemfuel (with D'thorga Industry, coal; with Rimefeller, asphalt or bottled gas) at 24 kW, and its drum gives high steam above 270 °C, about three hours
  from cold. It burns only what is asked. With nobody asking, a banked fire lets the drum fall to 200 °C and burns about 4 kg of wood a day; steam up holds
  300 °C, never burns under three tenths, and takes about 39 kg. It has no pressure and cannot burst.
- **A radiator gives its room the heat of the game's own heater**, about three times what it takes from the main: the owner's choice, authored.
- **The asphalt line is a taker where a main's pipe shares a cell with it**; the tank, where a pipe lies beside it. Cable and heater draw what is left short.

### Low batteries

**Five machines go down their own setting as their power line's batteries run low** (`PlantEaseRule`, `CompPhobosPlant.LookAtBatteries`): at four tenths of the
charge to half (the urea works to idle), at a quarter to off, and back a twentieth higher while the batteries gain. It never goes down while they gain. They are the hydrogen
cell, the air plant, the still, the urea works and the crude column. `ControlSpec.easesTo` names the steps; `PlantRun.Chosen` stays the player's, and
`PlantRun.Option` is what it works at. Each has a switch, on at first and saved.

### Fouling and the turnaround

[The design](../machines-and-chemistry/running-a-works.md#fouling-and-the-turnaround-hm-s41-hm-s42-hm345-to-hm353). A plant that names its dirt fouls by what one device passes. Two do.

| | Crude column | Works boiler |
| --- | --- | --- |
| Dirt, and what brings it | Coke, by the crude pump's work | Scale, by the heat its main gives |
| A run: half fouled, its turnaround due | 120 days at full firing, half that at double | 120 days at 20 kW |
| Two runs: fouled full, about 30% less and 20% more heat for each | The furnace tubes fail | The fire tubes fail |
| Turnaround, beside the mending | Four builder-days, up to 6 at once; 25 steel, a component | Six builder-days, up to 4 at once; 20 steel |

- **Its stages**: shut, cooled below 60 °C, opened, cleaned, made good, closed. Parts take 60% of what mending each alone would.
- **Mended alone, the tubes fail again each half run more.**

### Leaks, fires and bursts

Below half its hit points a store starts to lose what is in it, faster the worse the damage and the fuller the tank
(`StoreBreachRule`; real relations by Torricelli and by Beverloo, named beside the sums, with authored openings):

| Store | What it does |
| --- | --- |
| Fuel tank | Loses up to 1 % of a full tank an hour into chemfuel puddles; destroyed, it bursts in flame, out to 9 cells when full |
| Cold sphere, oxygen | Vents up to 25 % an hour; fires within four cells grow |
| Cold sphere, ammonia | Vents the same, as a toxic gas |
| Bulk silo | Spills up to 0.5 % an hour as dust, however full it is |
| Asphalt tank | Loses up to 0.2 % an hour, and only while hot |

**A closed bund holds the pool**, burning or not (`Earthworks.Held`). The gas is the game's tox gas with Biotech; without it,
those in sight of the leak are harmed directly. A ramming ship jolts full tanks aboard (`TankJolts`), an alert names each
leaking tank, and damage marks show below half.

### Upgrades

| Upgrade | On | What it does | Research |
| --- | --- | --- | --- |
| Firebrick coat | Lime kiln | Halves the linings' loss; about a third less wood | Lime burning |
| Flue heater | Lime kiln | Gives 40 % of the flue's heat back; half the wood | Lime burning |
| Oil burner (Rimefeller) | Lime kiln | 5.5 kW on about 11 kg of asphalt a day, and no wood | Lime burning |
| Second cell stack | Hydrogen cell | Twice the hydrogen | Works refinement |
| Refrigerator | Ammonia converter | Chills the loop to −25 °C; about a third more ammonia | Works refinement |
| Longer iron bed | Ammonia converter | 4 kg of iron; about a seventh more ammonia | Works refinement |
| Gas recovery pack | Ammonia converter | Keeps nine tenths of the purge's hydrogen | Works refinement |
| Taller column (Rimefeller) | Crude column | Twice the column's volume; allows triple firing | Crude distillation |

An upgrade changes a device's or a vessel's figure (`PhobosPlantChangesExtension`), so what it gives is worked out, not promised.

### Upkeep

- **Parts wear** by the day, twice as fast above a temperature of their own; firebrick also cracks a little at each cold start.
  A worn part changes its device's figure: a blower moves less, a lining loses more.
- **Mending costs the share that is worn**, by a Construction job. Each part has a level to mend at (never, 25, 50 or 75 %), and
  one inside a hot vessel waits until it is cool. Iron and the sieve are changed whole.
- **Adjustment is a chemist's job**: Research work, 1,500 ticks and no materials, asked for below 70 %. How well it is set
  follows the Intellectual skill, and is perfect at 10.
- **A blow lands on a part**, as on a vehicle.

### Pipes

- **Four kinds, fourteen goods.** Gases: hydrogen, nitrogen, carbon dioxide, ammonia and bottled gas. Liquids: rocket kerosene,
  chemfuel, heavy cut and liquid oxygen. Heated: asphalt. Heat: high steam, low steam and warm water. Each good has a pipe, a pipe under the floor and a valve, in its own
  colour, under one Architect button; the asphalt pipe has no valve.
- **A run is worked out every 250 ticks**: what givers have spare goes to takers, then into holders, then holders feed takers. Gas
  holders level with each other; a liquid tank fills a taker to the top, as long as it stands above its own "keep" level.
- **Length and pressure cost nothing.** A long run costs steel, not speed. That is a simplification.
- **A holder that takes anything joins one good**: the narrowest that covers what it holds or, while empty, the first beside it
  that has something to give.
- **A machine built over its good's pipe takes that pipe up** and does its job; a run passes through the machine (not the heated
  kind). Valves are turned by hand.
- **The heated line** warms itself at 60 W for each cell, uses the column's spare heat first, and carries nothing while any cell
  of it is below 100 °C. At 20 °C it takes about ten hours to warm and about eight to set.

## How it works

```mermaid
flowchart TD
  S[Substances: formation heat, entropy, heat capacity] --> R[Reactions: rate, balance point, heat]
  R --> P[Plant Def: vessels, devices, controls, parts]
  P --> L[CompPhobosPlant, every 250 ticks]
  U[Upgrades, wear, power, controls] --> L
  L --> E[ProcessPlant: matter and energy in small steps]
  E --> V[(Vessels: moles and heat)]
  V <--> G[Pipe runs: givers, takers, holders]
  V <--> W[Heat mains: one sum a map]
  V <--> H[Hatches: hauled goods]
  V --> M[Machine tab, graphs, log, porthole]
  V --> B[Breaches: leaks, fire, gas]
```

- **The look.** `CompPhobosPlant` is an `ISteadyLook`: the Framework's list calls it once every 250 ticks. It works out the time
  since the last look (at most an hour, so a long gap is not caught up), sets each device's figure from the controls, upgrades,
  worn parts and power, and hands the plant to the sums.
- **The sums** (`Rules/ProcessPlant`, no game types) step by 0.025 hours. Each vessel has moles of each substance and a heat;
  each device is a heater, wall, mover, valve, cell, chiller, burner or neutron source. Matter and energy are conserved, and tests
  hold them to it; what a nuclear step turns and gives is kept in a book of its own.
- **Reactions** (`Rules/Reaction`, `ReactionRule`) run toward a balance point worked out from entropy and formation heat with
  temperature, by a rate from a published law where one is used. The heat they take or give is the difference of the substances'.
- **A nuclear step** (`Rules/NuclearStep`) turns one atom into another. It has no rate and no balance point: a neutron source drives
  it (`ProcessPlant.Irradiate`) until its share is turned. Its heat comes from the Ame2026 atomic masses (`Rules/Nuclide`), and a
  source must draw more than all its neutrons give (`NeutronSourceRule`), so no plant can be a reactor.
- **Rest.** A plant with nothing hot, moving or due rests, and only its power switch or a change wakes it. A store keeps the
  temperature outside.
- **Power.** The insides work in real watts, and the draw at the plug is the same number (`PowerUnits.RealWattsPerGameWatt` is 1).
  What leaves through the walls warms the room, on the scale of the game's own heater: about 1.6 kW does what one heater does. A plant's hour is the clock's,
  3,600 seconds in 2,500 ticks, while the game's heater counts a second for each 60 ticks (`CompProperties_PhobosPlant.GameSecond`, 86.4). Before Framework
  0.1027.0 that was left out, and a plant indoors warmed its room about 86 times too much.
- **Pipes.** `MapComponent_PhobosPipes` keeps the runs of each kind and builds them again only after a piece or machine changes.
  `PipeRunRule.Share` does the sharing in moles. A liquid port gives only its own good, so a cut that does not belong stays put.
- **Heat mains.** `MapComponent_PhobosHeatMains` asks every giver what it can give and every taker what it wants, once a look, and `HeatLedgerRule.Settle` does one
  sum for the whole map. Waste heat goes before fires; each net's own before what a let-down valve brings from a hotter one; the pipes' loss first, then
  takers by the player's rank, those of one rank alike. What nobody asks for stays where it was.
  - **A port says how heat goes**: through a `Main` device (`HeatMainRule`: kilowatts a kelvin, and a giver must be 20 K hotter than the grade); as a share of the
    whole plant's losses (`ofLosses`), which only warms the room less; or, for a store with `heating`, in place of its heater.
  - **A burner that `follows` a main** is told whether anybody asked, and rests at `restBelow` until somebody does (`PlantRun.SettleHeat`).
  - **What pipes lose warms the rooms they cross.** The sum is checked for balance at each look (`framework.heat-balance`).
- **Fouling.** `PlantRun.Foul` counts runs, not days: the named device's work against its blueprint's rating (a `Main`'s against `fullKilowatts`), times the wear setting. `FoulingRule` turns runs into
  dirt, the figures it changes, and the day of the next failure. Nothing is drawn by lot.
- **The turnaround.** `PlantTurnaround` is a `MendWork`, so the builders' own mending jobs do it, with many hands at once. While it is shut (`PlantRun.Stop`) only
  walls and reliefs work, and it cools by a time constant of four hours beside its walls. Goods are fixed as it is shut, and used at the very end. `MakeGood` then renews every part and clears the dirt.
- **What the player sees.** Readings are quantities of the [shared machine model](../machines-and-chemistry/machine-systems.md),
  so a works has a Machine tab, stage effects, 48 hours of graphs, one log and a trouble alert after an hour. The porthole and
  cutaway windows draw the same vessels.
- **Where the numbers come from.** Every substance names a source for each figure, as Measured, Estimated or Authored
  (`SubstanceSourceRule`). Heat capacities are the NIST Chemistry WebBook's (Chase, NIST-JANAF tables, 1998); entropies are CODATA
  key values (1989); the air's shares are the US Standard Atmosphere's (1976). Lime burning follows Silcox's law as Stanmore and
  Gilot give it (Fuel Processing Technology 86, 2005); ammonia's rate is from Nadiri and others (ChemCatChem, 2024, e202400890) in
  Dyson and Simon's form; urea's from US patent 6,632,967 (DSM). The links are beside the figures in `Reactions.xml` and
  `Substances.xml`. Machine sizes, crude and chemfuel splits, wear, costs and leak openings are ours.

### Invented substances

`PhobosMatter_Carborane`, `PhobosMatter_CarboraneAmine` and `PhobosMatter_LithiumAmine` are the boron-cage molecules the fine
chemicals works will need for neutroamine. **Nothing makes, uses or sells them yet**, so they do nothing in play. The step from the second to the
third is written (`PhobosReaction_BoronSplitting`), and waits for a kettle and a neutron source. What they
brought is a rule: a substance marked `<invented>` must give every figure a source of its own, and an estimate must name its
method and library, so the kit's `substance-estimate` can work it out again (the gate's "substances" step,
`config/substances.json`). All of these three molecules' figures are authored, because no method the kit has can read a boron
cage. The cage is a real compound; the last of the three is ours outright.

## Code

The part is in `src/PhobosFramework.Plants/`, about 17,000 lines in an assembly of its own.

| File | What it holds |
| --- | --- |
| `PlantsPartMod.cs` | The part's start; what the core asks of it (`IPhobosPlantsPart`) |
| `PlantDefs.cs` | The Defs' classes and their start-up checks |
| `CompPhobosPlant.cs` | The building's component: the look, power, controls, saving, buttons |
| `PlantMachines.cs`, `PlantWords.cs` | Its readings in the shared machine model; the sentences it says |
| `PlantHands.cs`, `PlantHatches.cs`, `PlantJobs.cs` | Hauling in, emptying, lighting; hatches and their levels |
| `PlantMending.cs`, `PlantTending.cs` | Worn parts mended, and the chemist's adjustment |
| `PlantTurnaround.cs`, `PlantTurnarounds.cs` | The turnaround's order, stages, goods and scaffold; its part of the window |
| `CompPhobosPlantHeat.cs` | What a plant gives heat mains and takes from them, and its rank |
| `CompPhobosPlantBreaches.cs`, `ToxicRelease.cs`, `TankJolts.cs`, `Alert_PhobosTankLeaking.cs` | Leaks, bursts, toxic gas, jolts and the alert |
| `CompPhobosHeatedStore.cs`, `CompPhobosLaunchPropellant.cs`, `CompPhobosPipedFuel.cs` | The asphalt tank; the launch silo's tanks; the hall's fuel by pipe |
| `PlantLink.cs` | A two-way link with another mod's pipe network |
| `Window_PhobosPlant.cs`, `Window_PhobosPorthole.cs`, `PlantPictures.cs`, `PlantSounds.cs`, `PlantMapLooks.cs` | What is seen and heard |
| `Pipes/` | The pieces, valves, heated pipes, the map's runs, placing, machines over pipes; `HeatMains.cs`: the heat mains, let-down valve and radiator |
| `Rules/` | All sums, without game types: `ProcessPlant`, `ProcessVessel`, `Reaction`, `NuclearStep`, `PipeRunRule`, `HeatLedgerRule`, `FoulingRule`, `StoreBreachRule` and others |

Elsewhere: `src/PhobosFramework/Plants/PlantLinks.cs` (the core's door to the part), `Plants/Pipes/LaidPieces.cs` (hidden pipes
shown while building), `Machines/MachineTrips.cs` (a running works aboard a ship trips on a hard hit),
`src/PhobosFramework.Plants.Rimefeller/RimefellerNetworks.cs`, `src/PhobosFramework.Hygiene/PlantWater.cs` and
`src/PhobosFramework.Vehicles/Tanks/Port_PhobosPipe.cs` (a parked tanker on a run).

**Harmony:** one postfix, on `GenSpawn.SpawningWipes` (`PipeUndersideWipePatch`), which only ever turns "no" into "yes", for a
machine of ours built over a pipe of ours.

## Defs and XML

All in `mods/PhobosChemistry/Common/Defs/Phobos/Chemistry/`, or `Mods/Rimefeller/` for what needs Rimefeller:

- 30 substances
  ([`PhobosSubstanceDef`](https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Plants.PhobosSubstanceDef.html))
  in `Substances.xml`.
- 18 reactions
  ([`PhobosReactionDef`](https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Plants.PhobosReactionDef.html)).
- 17 plants
  ([`PhobosPlantDef`](https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Plants.PhobosPlantDef.html)): a
  machine's vessels, devices, controls, parts, ports and hatches, in `Plant_*.xml`. A building takes one with
  [`CompProperties_PhobosPlant`](https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Plants.CompProperties_PhobosPlant.html).
- 5 gases and 5 liquids
  ([`PhobosGasDef`](https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Plants.PhobosGasDef.html),
  [`PhobosLiquidDef`](https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Plants.PhobosLiquidDef.html)): what a
  pipe can be for. A pipe names its good with
  [`PhobosPipeCarries`](https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Plants.PhobosPipeCarries.html), so
  another mod adds a good's pipe in XML alone.
- 3 grades of heat
  ([`PhobosHeatGradeDef`](https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Plants.PhobosHeatGradeDef.html)), in `HeatMains.xml` with their pipes, the
  let-down valve (`CompProperties_PhobosLetDownValve`) and the radiator (`CompProperties_PhobosRadiator`).
- 8 upgrades (`PhobosBuildingUpgradeDef` with
  [`PhobosPlantChangesExtension`](https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Plants.PhobosPlantChangesExtension.html)).
- The works boiler and its four parts, in `WorksBoiler.xml` and `Plant_WorksBoiler.xml`; a `PhobosBillDef` asks for the parts by role.
- Goods: `PhobosRocketKerosene`, `PhobosLiquidOxygen` (loses 1.5 % a day in its flask) and `PhobosAsphalt`, for traders by the
  tag `DThorga_LabChemicals`. **Quicklime and urea are the Framework's**, in its `Soil.xml`, so they outlive this mod.
- Research, on the D'thorga tab: lime burning (500), heat mains (1,200), boron refining (1,600), boron cages (2,600), neutron sources (2,800), neutroamine synthesis (3,600), nitrogen fixing (3,200), works refinement (2,400), rocket propellants (2,400)
  and, with Rimefeller, crude distillation (3,000).
- The work givers and jobs are the part's own, in `mods/PhobosFramework/Mods/Plants/Common/Defs/`.
- **Old pipe Defs stay, and cannot be built**, because saves name them; each old piece turns into its good's pipe at the first
  look after loading.

## Settings

The mod has none of its own. In D'thorga Framework's settings, General, "Machines with working parts":

| Setting | Default | What it does |
| --- | --- | --- |
| Parts of working machines wear | On | Off, nothing wears or fouls, and blows land on no part |
| How fast they wear | 1 | Multiplies the wear, and how fast a plant fouls |
| Heaters in heated tanks and pipes | 1 | Multiplies the heaters' strength, and their draw while warming (1, 2, 3 or 5) |
| Hard hits trip machines aboard a ship | On | With Odyssey: a hard blow or a ramming stops a running works until it is reset |

The [settings reference](../settings-reference.md) has each one in full. The first setup asks about wear
(`PhobosSetupQ_PlantPartsWear`).

## Saved data and removal

- **A plant:** each vessel's moles and heat, each part's health, controls and the graphs (`PhobosPlant_state`,
  `PhobosPlant_history_…`), which good a store is for (`PhobosPlant_filledWith`), and its log (`PhobosMachine_Log`).
- **Its hands:** mending and adjusting under way (`PhobosPlant_mending…`, `PhobosPlant_careLeft`), and the hatches' levels
  (`PhobosHatch_…`).
- **Fouling and the turnaround:** its runs, failures and pace in the plant's own record; the turnaround's day, stage, goods and work (`PhobosTurnaround_…`). One
  with none under way writes only what its last warning was for.
- **Heat mains:** who is served first (`PhobosPlant_heatRank`, `PhobosRadiator_rank`). The sum is worked out again.
- **Leaks and heat:** `PhobosPlant_spillOwed`, `PhobosPlant_puddles`; the asphalt tank's `PhobosHeated_kelvins`; each heated
  pipe's own temperature and load.
- **The map** saves only that old pipes have been taken up. Runs are worked out again on loading.
- **Safe to add to a running colony.** Removing the mod takes its machines, pipes, holders and tanks and all that is in them;
  quicklime and urea stay. The steps are in [Removing a mod](../../player-guide/getting-started.md#removing-a-mod).

## Tie-ins

| With | What it does |
| --- | --- |
| Rimefeller | Crude column, asphalt tank and pipe, oil burner; asphalt and bottled gas for the works boiler. The fuel tank shares its chemfuel pipeline: Even out, overflow or only give |
| Dubs Bad Hygiene | The leaching tank, the hydride line, the cage reactor, the heavy water plant and the works boiler (about 75 litres a day at full fire) take their water from the plumbing. So does the hydrogen cell, about 10 litres a day; in the lite mode it keeps its well |
| D'thorga Industry | Brown coal and briquettes in the works boiler, by a patch |
| D'thorga Signals and Society | The launch silo's kerosene and liquid oxygen tanks; the world line pump draws from our pipes |
| D'thorga Vehicles | A parked tanker fills from a run and pumps into one, without joining two runs into one |
| D'thorga Farming | Lime and urea for the soil |
| D'thorga Medical | An ammonia leak's gas burns as tox gas does there |
| Odyssey and Hard Burn | Works aboard a ship trip on a hard hit; a ramming damages full tanks |

The full list is in the [tie-in register](../tie-in-register.md#dthorga-chemistry).

## Performance

- **By how it is built:** one look every 250 ticks for each plant and run, nothing in `Tick`, and nothing for a plant at rest
  but a comparison. The windows cost only while open.
- **Measured outside the game** (a rule test on the owner's PC, 5 Dec 2026): 158 µs for one look at a loop of five vessels and
  ten devices, the busiest of the first chain's kind ([where it is recorded](../archive/building-systems.md#cost-to-run)). The
  rule test `A_step_costs_little` prints the figure for every shipped plant.
- **In the running game** no figure is recorded yet. `python scripts/perf.py sections` reads each kind of plant from any
  recording.

## Limits and known gaps

- **Pipes do not leak.** Only the heated pipe spills, since only it holds anything.
- **Simplified on purpose:** no pressure drop or flow along a pipe; the cold sphere has no refrigerator of its own; argon leaves
  the air plant with the nitrogen; crude and chemfuel are a few average cuts.
- **Heavy cut has a pipe but no machine that gives it.** Bottled gas comes only from the column; its flare and the works boiler burn it.
- **Heat mains are simplified**: no pressure, no way back for the water, no freezing. Nothing takes high steam but a let-down valve.
- **Only the crude column and the works boiler foul.** The turbine, the cooling tower and the boiler house are designs.
- **The invented molecules have no plant.** The first kettle waits for the neutron sources, the ore and the boron
  buildings.
- **Not built:** acids, plumes and their cures, asphalt floors, hydrogen from naphtha and the deep column.

## Tests

- **Rule tests** (`tests/PhobosFramework.Rules.Tests/`): `PlantRunTests`, which runs all 17 shipped plants from their own Defs;
  `ProcessPlantTests`, `RocketFuelPlantTests`, `PlantUpkeepTests`, `PlantSceneTests`, `PlantSoundTests`, `PlantLinkRuleTests`;
  `PipeNetRuleTests`, `PipeLayerRuleTests`, `PipeDrawRuleTests`, `PipedFuelRuleTests`, `LiquidPipeTests`, `HeatedLineTests`, `HeatLedgerRuleTests`, `WorksBoilerTests`, `FoulingRuleTests`;
  `TankFarmTests`, `TankFeedTests`, `TankFilterTests` and `LaunchPropellantRuleTests`.
- **The gate** also checks each figure's source and works the estimates out again ("substances"), and that every
  upgrade's effect is read by something ("declared effects").
- **[Test list](../in-game-test-pass.md) rows accepted, seen often:** 1238, 1242, 1249, 2475, 2476, 2478, 2484, 2641, 2645, 2650,
  2660, 2691, 2692 and 2701.
- **No verdict given yet:** 1239 to 1241, 1243 to 1248, 1250, 1254, 2458, 2477, 2483, 2485, 2496, 2508, 2591, 2640, 2642 to 2644,
  2646 to 2649, 2651, 2652, 2657, 2658, 2661, 2666, 2681, 2682, 2693, 2702 to 2704, 2712, 2805 to 2807, 2811, 2812, 2850, 2856,
  2902, 2947, 2983, 2984 and 3190.

## Why it is this way

- [Buildings with systems inside](../archive/building-systems.md): the sums, the parts, and
  [where the figures come from](../archive/building-systems.md#where-the-figures-come-from).
- [The tank farm](../archive/tank-farm.md): stores, their leaks, and why neither has a setting.
- [Pipes under machines](../archive/pipe-undersides.md) and [damage marks](../archive/damage-marks.md).

**Records kept in place:** [D'thorga Chemistry](../machines-and-chemistry/chemistry.md) (the chain, a pipe for each good, the oil
stills, and what is still to come), [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md), and [one
systems model](../machines-and-chemistry/machine-systems.md).

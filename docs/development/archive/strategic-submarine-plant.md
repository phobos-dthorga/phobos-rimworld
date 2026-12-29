# Her plant, air, water and food: Parts C and D of the strategic submarine (16 Dec 2026)

**Status (20 Dec 2026):** **built in Framework 0.734.0 and D'thorga Submarines 0.2.0:** a power net's sums over hours (SP1 to SP4),
her air plant's machines and sums (SP5 to SP9), water (SP10, SP11), days left by whichever runs out first (SP12), and Part F's waiting
rows: the reserve from real batteries, shedding, rig for quiet and the vehicle standard's line (SP13 to SP18, which are SF5 to SF7 and
SF24 of [the finding record](submarine-finding-and-depth.md)). Two answered cards of [places that sleep](../world/places-that-sleep.md) are acted
on with it (SP19, SP20). **What a plant can do to her is built** (20 Dec 2026, Framework 0.832.0, Submarines 0.16.0, piece `sub-s12.3`;
[SP22 to SP29](#what-a-plant-can-do-to-her-hydrogen-chlorine-a-fire-in-a-sealed-hull-sp22-to-sp29-the-hubs-sb27-20-dec-2026)):
hydrogen from batteries on charge, the burner, the warning and what sets it off, a sealed room keeping its air, and her air plant on the
build menu aboard only; **chlorine is sourced but not built**, as nothing lets the sea in yet. **Her speed, fuel and time under from her
plant and batteries are built** (Framework 0.837.0, Submarines 0.22.0, piece `sub-s12.4`;
[SP30 to SP36](#her-speed-fuel-and-time-under-from-her-plant-and-batteries-sp30-to-sp36-the-hulls-sh22-20-dec-2026)), and on the
owner's two answers **her own fuel tank is gone and a closed plant room is summed when it opens** (Framework 0.840.0, Submarines 0.23.0;
[SP37, SP38](#her-tank-and-a-closed-plant-room-sp37-sp38-20-dec-2026)). **Not built:** chlorine. It is Parts C and D (SB21 to SB31) of [the strategic submarine](../boats-and-submarines/strategic-submarine.md); the
owner opened her for building toward feature-complete on 16 Dec 2026 ("I really wish to get my Typhoon-like submarine mod as
feature-complete as soon as possible"). Rows SP1 to SP38.

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today (the
game's 1.7 build from the decompile in `.local/`, or our own `src/`), **[S]** a source says so ([sources](#sources)), **[I]** the agent's
inference.

**The owner's brief, 16 Dec 2026 [O]:** "No reactor of ours: her plant room holds whatever the player builds." Write Parts C and D's own
record (her plant's sums across rooms; her air: electrolyser, scrubber, candles, lithium hydroxide; water; food) with cards, build it
with the generic pieces in the Framework core and her own in D'thorga Submarines, include SF5 to SF7 and SF24, and act on two answered
cards: `settle-hunger-kills` ("Count foraging too") and `settle-indoor-air` ("Air holds now; fuel and charge settle once her sums can
say how long a machine ran").

## Read this first

- **Her plant is any mod's.** Nothing here asks what a generator is: a power net is read as watts made, watts drawn, fuel held and
  burnt an hour, sun and charge, from the game's own comps [C: `CompPowerTrader`, `CompPowerBattery`, `CompRefuelable`,
  `CompPowerPlantSolar`]. Rimatomics, Vanilla Power Expanded or a row of chemfuel generators all count the same way.
- **The same sums settle a resting place.** Hours a place slept are run through them, so fuel burns, batteries drain and the cold room
  holds only while its power did (SP19). This is the "how long a machine ran" the owner's answer waited for.
- **Air is made per person, and the lesser of oxygen and carbon dioxide is what counts.** An electrolyser with no scrubber still poisons
  the crew; a scrubber with no oxygen still suffocates them.
- **A bad day is candles and canisters.** They need no power and burn by the person-hour; the monitor says how many days they hold.
- **Nothing breathes sealed on land.** Her rooms are sealed maps of their own (Part B); her air plant is built only there (SP27). The dev actions try the sums on any map.
- **Batteries charging in her closed rooms give off hydrogen** (SP23 to SP26): run a burner beside them, or a spark sets it off. No setting: leaking and burning are part of the game.
- **Hunger still stops short of death** in a resting place, but people now forage and hunt first (SP20).

## Part C: her plant (SP1 to SP4)

| Row | What | How | Built |
| --- | --- | --- | --- |
| SP1 | **A net's sums over hours** [A] | `PlantSumsRule.Run(net, hours)`: each hour, burners burn whatever the load (a generator burns to its rating, as the game's do) [C: `CompRefuelable` burns by `fuelConsumptionRate`, not by load]; our own generators burn by load, as they do on land [C: `CompPhobosMachine.Generator`]; sun follows the day; spare watts charge the batteries at the game's 50% [C: `CompPowerBattery`, efficiency 0.5]; an hour the supply and charge cannot cover is unpowered, and a net can come back at dawn. No dice | Framework 0.734.0 |
| SP2 | **The census is the cable** (SB22) [A] | `PlantSumsRule.Join` adds several nets into one figure, the lowest charge efficiency standing for all; `SealedAir.PlantOf(map)` reads a map's nets through the power-net ledger [C: `PowerNetLedger.Read`]. Her switchboard will give out this figure when her rooms close | Framework 0.734.0 |
| SP3 | **A cold room holds while its power does** [A] | `PlantSumsRule.RoomSpell`: hours powered at the held temperature, then drifting as `RoomSpoilRule` already drifts an unheld room [C: `DriftedTemperature`, 8 hours]. Rooms are matched to the climate machines in and beside them | Framework 0.734.0 |
| SP4 | **Days by charge and by fuel** [A] | `PlantSumsRule.ChargeHours`, `FuelHours`, `DaysLeft`: what is held over what is used, the soonest standing | Framework 0.734.0 |

SB21 (electric drive), SB23 (her reserve) and SB24 (fire needs air) become SP13 to SP16 below. SB25 stays dropped [O]. SB26 (another
mod's plant as it was left) is how SP1 already reads it: fuel and output are counted, inner state (a reactor's heat, its rods) is not
touched. SB27 is [built below](#what-a-plant-can-do-to-her-hydrogen-chlorine-a-fire-in-a-sealed-hull-sp22-to-sp29-the-hubs-sb27-20-dec-2026) as SP22 to SP29, all but chlorine.

## Part D: air, water and food (SP5 to SP12)

| Row | What | Figures | Built |
| --- | --- | --- | --- |
| SP5 | **The electrolyser** (SB28) | 0.84 kg of oxygen a person-day [S: NASA]; 7 kWh a kg [I: 4.97 kWh thermoneutral, at about 70%], so **245 W a person**; 36/32 kg of water a kg of oxygen. Hers serves 12 people at 2,940 W [A] | Submarines 0.2.0 |
| SP6 | **The scrubber** (SB28) | 1.0 kg of carbon dioxide a person-day [S: NASA]; an amine bed at 1.1 kWh a kg [I], so **about 46 W a person**. Hers serves 12 at 550 W [A] | Submarines 0.2.0 |
| SP7 | **The burner** (SB28) | Takes out hydrogen, carbon monoxide and the rest. Without one, the plant serves **a fifth fewer** people [A; the owner kept it, 16 Dec 2026: card `sp-burner`]. 100 W [A] | Submarines 0.2.0 |
| SP8 | **Chlorate candles** (SB29) | **6.5 person-hours of oxygen a kg** [S: Wikipedia, a secondary source; pure sodium chlorate would give 12.9 by stoichiometry, so a real candle's iron fuel and casing are counted]. Burnt only when the plant is short. A candle that meets oil is a fire [S: HMS Tireless, 2007]: written down for SB27, not built | Submarines 0.2.0 |
| SP9 | **Lithium hydroxide** (SB29) | 44/47.9 kg of carbon dioxide a kg in theory, **0.8 of that in use** [A], so **about 17.6 person-hours a kg**; a canister holds 2 kg [A] | Submarines 0.2.0 |
| SP10 | **The still** (SB30) | **15 Wh a litre** [I: vapour compression]; hers makes 400 litres a day at 250 W [A]. People drink and wash first, **25 litres a person-day** [A]; the electrolyser takes what is left | Submarines 0.2.0 |
| SP11 | **Water from the tanks** | **Dubs Bad Hygiene's water towers and its bottled water (which D'thorga Water Tap fills) are read** (the owner's answer to `sp-water-limits`, 16 Dec 2026: "Read the tanks now"): their litres make up what the stills do not, the electrolysers run in full while they hold water, and the days left count down to the fresh water running out. Contaminated towers are left out [A]. Read only: drawing them down waits for her deck to breathe. With no still and no tank, the place is taken as fed from outside, as before | Framework 0.734.0; tanks 0.735.0 |
| SP12 | **Days left, and what ends a patrol** (SB31) | `SealedAir.Read(map)` gives food, oxygen, carbon dioxide, fuel, charge and water in days, and the monitor names the one that ends first. Food comes from the census [C: `Census`] | Framework 0.734.0 |

**Breathing sealed** (`SealedAir.Breathe(map, hours)`): each hour the plant serves who it can, candles and canisters cover the rest,
and any person-hour still short raises the stale air the hull already gives (`Phobos_StaleAir`), at 0.3 an hour when nothing at all is
made [A].

## Part F's waiting rows (SP13 to SP18)

| Row | Finding row | What | Built |
| --- | --- | --- | --- |
| SP13 | SF5 | **The reserve is her real batteries**: `DiveReserves.Register` lets a host read a hull's rooms; with a reading, the hull's capacity and reserve are hours of charge, not the endurance stat. **No host registers yet**: her rooms' host comes with her deck | Framework 0.734.0 (the hook) |
| SP14 | SF5 | **Propulsion by the cube of speed** [I]: `BoatReserveRule.PropulsionWatts`, `HoursLeft` | Framework 0.734.0 (the rule; read once a host registers) |
| SP15 | SF6 | **Shedding before flat**: ranks 1 comforts, 2 work, 3 speed above creep, with a tenth kept back as on land [C: `ChargeReserveRule`]; speed is capped at creep when rank 3 is out; at the floor she **rises to charge** unless told to stay down [O, 10 Nov 2026]. Her air plant is never shed: it is not a ranked load | Framework 0.734.0 |
| SP16 | SB24 | **Fire needs air** [O]: `BoatReserveRule.PlantRuns`, and the **indiscretion ratio** [S] for the hours charging | Framework 0.734.0 (the rule; read once a host registers) |
| SP17 | SF7 | **Rig for quiet**: a button on any hull with a depth ladder (our existing quiet-switch icon), saved. It holds her to creep speed, lowers her source level through the finding sums, and tells every host. On a map, `QuietOrders` switches off every machine of ours with a `quietRank` above 0, saying why on its inspect text. Since Framework 0.906.0 it also stops her generators and other loud machines, unless her charge is low ([as built](strategic-submarine-hull.md#as-built-rig-for-quiet-stops-her-plant-27-dec-2026)) | Framework 0.734.0, 0.906.0 |
| SP18 | SF24 | **The vehicle standard's line** VS22: a hull with a ladder and a battery reserve shows hours left, charge and the quiet order. Planned, with no hull named until a host registers | Framework 0.734.0 (the line) |

## The two answered cards (SP19, SP20)

| Row | Card and answer | What changed |
| --- | --- | --- |
| SP19 | `settle-indoor-air`: "Air holds now; fuel and charge settle once her sums can say how long a machine ran" [O] | A new settling line, **fuel and charge**: a resting place's nets run through SP1 for the hours it slept, fuel is taken from the tanks, charge shared back among the batteries, and rooms held by climate machines drift once their power failed. A room no machine holds keeps its air, as before. A message says when power ran out |
| SP20 | `settle-hunger-kills`: "Count foraging too" [O] | When the stores are gone, people gather wild plants (not trees, not blighted, not in growing zones, ready now) and those with a gun hunt wild animals, a third of their working hours [A] and one hunt a day each [A]. Yields have no dice. Hunger then still stops short of death [A, kept]. A message says what the land gave |

## Candles and canisters from traders and D'thorga Chemistry (SP21, 16 Dec 2026)

**Linked from [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md#checked-against-the-other-designs)** (30 Dec 2026, design only): HM50 to HM61: a cell hall that makes the chlorine and caustic soda a chlorate cell starts from.

**The owner's answer to `sp-candle-source`: "Traders and D'thorga Chemistry".** **The traders half is built** (Submarines 0.3.0): both
goods carry D'thorga Framework's lab chemicals trade tag, so the game's bulk goods and outlander traders, the orbital bulk goods ships
and our medical and parts merchants can stock them (`config/trade-stock.json`), as real boats buy them as stores.

**The Chemistry half: the owner's answer to `sp-candle-chemistry` (16 Dec 2026), "The first two choices? The Chemistry mod could offer a
bulk solution to the manufacture of these goods".** So both routes, each for its own scale:

- **Small batches at the game's drug lab** (the first option): a candle from steel and bought sodium chlorate, a canister from
  Chemistry's quicklime and bought lithium carbonate. Two new goods for the same traders to sell (rows in `config/trade-stock.json`).
- **Bulk in two plants of D'thorga Chemistry's own** (the second option): a **chlorate cell**, an undivided electrolytic cell on the
  hydrogen cell's pattern, taking brine (bought salt, or sea water on a coastal map) and power, giving sodium chlorate and hydrogen to
  the gas net; and a **causticiser**, which slakes the lime kiln's quicklime with water and turns bought lithium carbonate into lithium
  hydroxide, giving back chalk (calcium carbonate, which is limestone, for the kiln again). Each is written as Chemistry's substances,
  reactions and a plant, as the lime kiln and the urea works are, so their sums come from the reactions rather than from authored rates.
- **Not built yet.** It needs new substances (brine or salt, sodium chlorate, slaked lime, lithium carbonate, lithium hydroxide), three
  reactions (chlorate electrolysis, slaking, causticising), the two recipes and the two plants, and **real art before its first test**:
  pictures for both plants and icons for the new goods, asked for in a night request under `assets/AGENTS.md`'s rules. The build is its
  own slice, in a session of its own.

The chemistry behind both, and the options the card offered:

- **A chlorate candle** is about 80 to 85% sodium chlorate with a few percent iron powder as fuel [S: NASA and Molecular Products'
  descriptions of oxygen candles; checked only in outline]. Sodium chlorate is made by electrolysing hot brine in an undivided cell,
  NaCl + 3 H2O to NaClO3 + 3 H2, about 5 to 6 kWh a kg [S: the chlor-alkali literature, in outline]. Burning gives 2 NaClO3 to
  2 NaCl + 3 O2.
- **Lithium hydroxide** is made by causticising lithium carbonate with slaked lime, Li2CO3 + Ca(OH)2 to 2 LiOH + CaCO3 [S, textbook],
  and D'thorga Chemistry's lime kiln already makes the quicklime.

| Option | What it means | Agent's view |
| --- | --- | --- |
| **Recipes at the game's drug lab, from goods that exist** (lean) | A candle from steel (the iron) and a bought chemical, sodium chlorate, sold by the same traders; a canister from Chemistry's quicklime and bought lithium carbonate. Two small new goods to sell, two recipes, no new buildings | Honest about what the colony can and cannot make; the cheapest; no art beyond two goods' icons |
| Two small plants of Chemistry's own model | A chlorate cell (brine from bought salt, or sea water on a coastal map) on the hydrogen cell's pattern, and a causticiser fed by the lime kiln | The truest chemistry; paid art for two buildings and their sums; much more work |
| Recipes from the game's materials only | Steel and chemfuel for a candle, quicklime and neutroamine for a canister | Simplest, but neither recipe is chemistry |

## What a plant can do to her: hydrogen, chlorine, a fire in a sealed hull (SP22 to SP29, the hub's SB27; 20 Dec 2026)

**Built in Framework 0.832.0 and D'thorga Submarines 0.16.0** (piece `sub-s12.3`): hydrogen from her batteries on charge, the burner that
takes it out, the warning, what sets it off, and what a fire in a sealed room now does. **Chlorine is designed and sourced, not built**: it
needs the sea to reach her batteries, and nothing lets the sea into her yet (card `sb27-chlorine-flooding`). **No setting** [O]: leaking
and burning need none in RimWorld (the owner, 16 Dec 2026, of the tank farm, "this is a given in the game"); `AGENTS.md` records the
exception.

**The four questions.** **Lets** the player run damage control on a plant they built: a battery room with no burner is a risk they can see
growing for hours, and put right. **Stops** them charging a bank in a closed room and forgetting it, and running a fire's smoke "away" in a
hull with no gaps. **Changes** how they fit her out: a burner beside the batteries, and charging with the monitor in view. **Noticed by**
the air monitor and an alert while it grows, a letter when it catches, the fire and the burns it leaves (the game's own), and D'thorga
Medical's smoke and carbon monoxide conditions through the air that no longer clears.

**The risk** [A, for the owner to confirm]: **moderate**. It can burn people and things in one room at once, but is seen coming hours
ahead by an alert and the monitor, and has three ways out. By the leak-and-burn exception it has no switch.

| Row | What | How | Built |
| --- | --- | --- | --- |
| SP22 | **A sealed room keeps its air** [A] | A gas fading on its own stands for what leaks through doors, vents and gaps in the roof. A room laid out from a hull plan has none, so **there a gas stays until something takes it out**: smoke's carbon monoxide after a fire, and hydrogen. `HullMaps.Sealed(map)`; the room-gas engine skips its fading there | Framework 0.832.0 |
| SP23 | **Batteries on charge give off hydrogen** [A; S in outline] | In a sealed room only. Batteries gas mostly near the end of a charge [S, in outline]: from **80% full**, a share of the charge going in goes to gas, rising to **30% at full** [A]; **0.1 g of hydrogen a watt-hour** of it [A: a gameplay figure, chosen so a bank charging at a kilowatt near full in a room of about 100 cells reaches the warning in some hours and the point where it catches in about a day]. Read from each battery's own charge, pass by pass (`MapComponent_PhobosSealedHazards`), never a roll. A full room is the point where it can catch: about **4% by volume** [S: hydrogen's commonly published lower flammable limit], through `GasMassRule` (2.016 g a mole) | Framework 0.832.0 |
| SP24 | **The burner takes it out** [A] | A running air burner takes **60 g of hydrogen an hour** (twice the bank above at its worst, so one keeps up) and **30 g of carbon monoxide** (a small fire's worth, so it clears a fire's air slowly) from its own room. It burns without a flame, so it is no spark [A] | Framework 0.832.0 |
| SP25 | **The warning** [A] | At **a quarter** of the point where it catches (as battery-room alarms are commonly set [A: not checked]): the critical alert **Hydrogen gathering**, and a line on the air monitor from 5%. The alert says what to do: run a burner, or stop the charging | Framework 0.832.0 |
| SP26 | **What sets it off** [A] | **At the point where it catches, a spark in the room**: any machine there switched on and drawing power, or a fire. No dice: with no spark it waits, and the alert stays. It bursts as flame from the room's middle, reaching **1.9 to 5.9 cells** by how much the room held [A, as the flare-up's reach], the gas is gone, and a letter says why | Framework 0.832.0 |
| SP27 | **Her air plant on the build menu, aboard only** [O: card `sp-on-land`, "Only with her deck"] | Her deck exists now (Part B), so her seven machines are on the Misc menu after Electricity [A], and `PlaceWorker_PhobosSealedRoomOnly` refuses them anywhere but a sealed room, with the reason. The dev spawn still sets them anywhere | Submarines 0.16.0 |
| SP28 | **A fire in a sealed hull** | Nothing new is rolled: the game's fire, our carbon monoxide and starving fires ([fire, smoke and bad air](fire-smoke-and-bad-air.md)) already run in her rooms. What SP22 changes is that **its carbon monoxide stays** until a burner takes it out, and SP26 makes a fire a spark for any hydrogen. **A candle that meets oil** (HMS Tireless, 2007 [S]) waits: her candles burn only when her rooms breathe (`SealedAir.Breathe`), which nothing calls for her yet | Framework 0.832.0 (SP22, SP26) |
| SP29 | **Chlorine when the sea reaches her batteries** [S for the event; the mechanism disputed] | **Sourced now**: sea water flooding a battery compartment and gassing the crew with chlorine is recorded for USS S-5 (1925), USS S-4 (1927) and the Soviet K-56 (1973) [S]. How it forms is argued (the sea water carrying the bank's own current is the best supported; salt meeting the acid is disputed) [S: discussion only], so the design rests on the event, not the reaction. **Designed**: written to the game's tox gas, which the game and D'thorga Medical's caustic gas already read (existing effects first), in the flooded room. **Not built**: nothing lets the sea into her (hull damage lowers her depth limit only). Card `sb27-chlorine-flooding` | Not built |

**What a next game would need** (the shared rule): the rule is game-free; a game needs a "sealed room" flag, a battery's charge read pass by
pass, a room gas and an ignition call. Land rooms do not gas: a land battery room is not sealed (card `sb27-land-battery-hydrogen`).

**Other factions' boats.** A boat nobody opens is a ledger and sums, never a map, so nothing here runs on it: an enemy's batteries never
catch. That is a choice, not an accident: her hazards need someone inside to see them. A captured boat's rooms open as hers do, and then
run the same.

**Cost to run.** One dictionary look-up a rare tick on every map that is not a sealed room; on hers, one walk of the colony's buildings and
fires a rare tick. Nothing saved: each battery's last charge is read again after a load (the first pass after a load makes no hydrogen).

| Piece | Where |
| --- | --- |
| `SealedHazardRule` (game-free, with tests) | `src/PhobosFramework/Rules/` |
| `MapComponent_PhobosSealedHazards`, `Alert_PhobosHydrogen`, `PhobosGas_BatteryHydrogen` | `src/PhobosFramework/Gases/`, `Gases.xml` |
| `HullMaps.Sealed`, `PlaceWorker_PhobosSealedRoomOnly` | `src/PhobosFramework.Vehicles/Rooms/HullLayout.cs` |

| Piece | Where |
| --- | --- |
| `PlantSumsRule`, `AirPlantRule`, `BoatReserveRule` (game-free, with tests) | `src/PhobosFramework/Rules/` |
| `PlacePower` (a place's nets over hours), foraging in `SettleUp` | `src/PhobosFramework/Settling/` |
| `CompPhobosAirPlant`, `SealedAir`, `QuietOrders`, the dev actions | `src/PhobosFramework/Machines/` |
| `quietRank` on a machine Def | `BuildingMachineDefs.cs`, read by `CompPhobosMachine` |
| `DiveReserves`, the quiet button, rising to charge, the speed cap | `src/PhobosFramework.Vehicles/` |
| Her seven machines and two goods | `mods/PhobosSubmarines/Common/Defs/Phobos/Submarines/AirPlant.xml` |

**Dev actions** (D'thorga category): "Air plant: breathe this map sealed for a day" and "Air plant: rig this map for quiet, or lift it".

## Her speed, fuel and time under, from her plant and batteries (SP30 to SP36, the hull's SH22; 20 Dec 2026)

**Built in Framework 0.837.0 and D'thorga Submarines 0.22.0** (piece `sub-s12.4`; the owner's answers to `sh-her-figures`, "Keep them
until her plant", and `sh-her-tree`, "Add nodes with each system"). Her rooms are now the host SP13 waited for: with a battery aboard,
her time under is hours of real charge, her motors draw from it by the cube of her speed, her plant keeps up what speed it can, a plant
that burns fuel stops while she cannot breathe, and her cooling holds back a plant too large for it. With no battery aboard, her hull
keeps its endurance stat, as before.

**The four questions.** **Lets** her crew choose how fast to go and how long to stay down, with a plant sized against her cooling.
**Stops** sailing under on a fuel-burning plant with her masts down, and a plant larger than her exchangers carry running flat out.
**Noticed by** her time under on her inspect pane, the dive refusals and rising to charge (SP15), her speed cap, and her window's
cooling lines. **Risk**: moderate, a balance change for her alone. No setting: it is how she works, as the game's own power is [A].

| Row | What | Detail | State |
| --- | --- | --- | --- |
| SP30 | **Her reserve is her batteries** [C] | Her census, once an hour, counts every battery in her rooms, open and closed, and her generators in open rooms. `HullReserves` registers on `DiveReserves`, so her capacity, reserve, shedding (SP15) and rising to charge read real charge. The game still runs each open room's own power: its machines draw from its batteries and its generators charge them, as on land | Built |
| SP31 | **Her motors** [A; I for the cube] | **12,000 W at her best speed** [A, on the game's power scale], by the cube of speed below it (SP14): a tenth of her speed draws a thousandth. Drawn from her batteries once an hour while she is under way, each battery giving by what it holds, never more | Built |
| SP32 | **Her plant's heat** [A; S in outline] | A generator turns about a third of the heat it raises into power (a diesel's and a steam plant's are about a third to two-fifths [S, in outline]), so it gives off **twice its output** besides, on top of every watt her machines draw (SH22). One figure stands for every generator, since the game's name no kind [A] | Built |
| SP33 | **Her cooling holds her plant back** [A] | Her sea-water exchangers take **20,000 W** [A; the owner's sh-her-figures answer let her figures be set from her plant], less in warm seas (SH22). Past that, her plant gives only the share her cooling carries: what her batteries would have had from the rest is drawn back each hour. Her window says so, in words in the Plain mode. Her class sister has the same 20,000 W and her node for more (D'thorga Submarines 0.24.0, card `sub-sister-plant`); the measuring hull keeps 250,000 W | Built |
| SP34 | **The speed her plant keeps up** [A; I for the cube] | Once speed is shed for charge (SP15), she may still make what her plant's spare output holds, the cube root of its spare over her motors' best draw, if that is more than creep. Rig for quiet still holds her to creep | Built |
| SP35 | **Fire needs air, on her real generators** [O, SB24] | While she is under with her masts down, every generator in her open rooms that burns fuel is switched off, and a message says why; with her snorkel up or surfaced, she starts again only the ones she stopped, so a crew's own switch stands. Saved by thing ID (`PhobosHullRooms_StoppedForAir`). Since Framework 0.906.0 one the player switched off meanwhile stays off too | Built |
| SP36 | **Larger sea-water exchangers** [A] | Her second upgrade: **+10,000 W** of cooling (`Phobos_HullCooling`), for 300 steel and 6 industrial components, 5,000 work. The rafted machinery node followed in Submarines 0.27.0, once finding read her quiet ([as built](strategic-submarine-hull.md#as-built-her-quiet-24-dec-2026)) | Built |

**Limits.** While a room is shut, its generators give nothing and its batteries only lend their charge to her motors; since Framework
0.840.0 it is summed when it opens (SP37). Her own fuel tank went in D'thorga Submarines 0.23.0 (SP38). Her air stays the hull's stale air until her rooms breathe for her (`AirKept`, false today). A generator's output is its
rating whatever the load, as on land.

**Other factions' boats.** Another faction's boat that nobody opens has no open rooms and no batteries counted, so it keeps its endurance
stat; a captured one is read as hers once its rooms open. **Cost to run**: one walk of her open rooms' buildings and closed rooms' ledgers
an hour; reading her reserve is a few sums on the figures from that walk.

**What a next game would need** (the shared rule): the sums are game-free (`HullBudgetRule.PlantHeatWatts`, `PlantHeldShare`,
`BoatReserveRule.SustainedShare` and its `SpeedCap`); a game needs a battery's charge to read and draw, a generator's rating and whether
it burns fuel, and a switch to stop it.

| Piece | Where |
| --- | --- |
| `HullBudgetRule.PlantHeatWatts`, `PlantHeldShare`; `BoatReserveRule.SustainedShare`, `SpeedCap` (game-free, with tests) | `src/PhobosFramework/Rules/` |
| `HullReserves`, `HullCharge`; `propulsionWatts` and the saved stopped generators on her hull rooms | `src/PhobosFramework.Vehicles/Hulls/` |
| `DiveReserveReading.SustainedShare`, `AirKept` | `src/PhobosFramework.Vehicles/Service/DiveReserves.cs` |
| Her figures and the exchangers node | `mods/PhobosSubmarines/Common/Defs/Phobos/Submarines/Her.xml`, `HerUpgrades.xml` |

## Her tank and a closed plant room (SP37, SP38; 20 Dec 2026)

**Built in Framework 0.840.0 and D'thorga Submarines 0.23.0**, on the owner's answers the same day in D'thorga Companion, both as the
agent leaned: `sub-plant-room-closed`, **"Sum it when it wakes"**, and `sub-her-fuel`, **"Her tank goes"**.

**The four questions.** **Lets** her crew leave the plant room and let it close, and still find its generators' work done and its
batteries charged when they come back. **Stops** her burning fuel of her own to move: her generators' fuel and her batteries are all she
uses. **Noticed by** her plant room's fuel and charge on opening, her time under, and the chemfuel set down beside a boat built before the
change. **Risk**: low. No setting: they are how she works [A].

| Row | What | Detail | State |
| --- | --- | --- | --- |
| SP37 | **A closed plant room is summed when it opens** [O, card `sub-plant-room-closed`; the rest A] | While a room is shut, each hourly census counts the hours she could breathe (surfaced, or her snorkel up), saved by room (`PhobosHullRooms_BreathedShut`). When it opens, the generators she had stopped for want of air in it are switched on again, and once its power nets stand (30 ticks [A]) the places' own sums (`PlacePower.Settle`, SP3's) run its nets over the hours it was shut: generators burn their fuel, its machines draw and its batteries charge and drain, hour by hour. **Where anything in it burns fuel, each hour counts by the share of shut hours she could breathe** (`BoatReserveRule.WakeShare`, `WakeHours`) [A: the hours she could not breathe rest, as a shut room does; the share is spread over the spell rather than placed in the hours it fell in]. A room with nothing that burns air is summed in full. The next census stops its burners again if she still cannot breathe. A room opened and waiting for its sums is saved (`PhobosHullRooms_Waking`) | Built |
| SP38 | **Her own tank goes** [O, card `sub-her-fuel`] | Her Def has no Vehicle Framework fuel tank: she burns no fuel of her own to move. Her fuel tanks stay a part of her hull (her plan names the key). **A boat built before it**: the chemfuel her tank held is read once from the save (Vehicle Framework's `fuel`, on her own node) and set down beside her as chemfuel once she stands on a map, with a message, so nothing the player put in is lost (`PhobosHullRooms_TankToReturn` until then) [A: the owner's card said "keeps whatever is in her tank, unused"; a tank her Def no longer has cannot hold it, so it is handed back instead]. Her class sister lost hers too in D'thorga Submarines 0.24.0, a save's tank handed back the same way (card `sub-sister-plant`, "Her sister follows her") | Built |

**Limits.** Her motors drew on the room's batteries while it was shut, so a room that ran flat and then woke is charged after the fact;
her time under while it was shut did not count its generators [A]. A generator the crew switched off before it closed stays off and is
not summed.

**Other factions' boats.** The same for any faction's boat whose rooms open; one that nobody opens is never summed, as before. **Cost to
run**: one addition per shut room at each hourly census, and the places' sums once, when a room opens.

**What a next game would need** (the shared rule): `WakeShare` and `WakeHours` are game-free; a game needs the places' own power sums
(`PlacePower`) for its engine, and to read a removed tank's saved figure once.

| Piece | Where |
| --- | --- |
| `BoatReserveRule.WakeShare`, `WakeHours` (game-free, with tests) | `src/PhobosFramework.Vehicles/Rules/BoatReserveRule.cs` |
| `HullReserves.Opened`, `Wake`, `ReturnTank`; `PhobosPlantWaking`; the breathed hours, waking rooms and tank to return on her hull rooms | `src/PhobosFramework.Vehicles/Hulls/` |
| Her Def without her tank | `mods/PhobosSubmarines/Common/Defs/Phobos/Submarines/Her.xml` |

## Settings

**None added, removed or changed.** The fuel-and-charge line is part of the settling lines already listed, and follows the place's
existing choice. Her hydrogen (SP22 to SP26) has no setting either: leaking and burning need none in RimWorld [O, 16 Dec 2026]. Her
reserve, motors and cooling (SP30 to SP36) have none: they are how she works, nor do her tank and a closed plant room's sums (SP37, SP38).

## Saves and removal

New saved state: the hull's quiet order (`PhobosDiveRiggedQuiet`), and the generators she stopped for want of air
(`PhobosHullRooms_StoppedForAir`, Framework 0.837.0); the hours she could breathe while each room was shut
(`PhobosHullRooms_BreathedShut`), the rooms opened and waiting to be summed (`PhobosHullRooms_Waking`, a `PhobosPlantWaking` each) and a
removed tank's chemfuel not yet set down (`PhobosHullRooms_TankToReturn`), Framework 0.840.0. For rig for quiet (Framework 0.906.0): the machines she
holds off (`PhobosHullRooms_StoppedForQuiet`), those that run on for her charge (`PhobosHullRooms_QuietRunsOn`), those whose switch is the
crew's own (`PhobosHullRooms_QuietCrewsOwn`), all by thing ID, and whether her charge is low (`PhobosHullRooms_QuietLow`). A room closed before 0.840.0 has no breathing
hours, so its burners are not summed on its first opening [A]. `QuietOrders` saves nothing: a rigged map comes back unrigged after a
load [A]. Removing D'thorga Submarines removes her machines and goods as any mod's removal does; nothing else depends on them.

## Other factions' boats

Every rule is per hull and per net, and costs one sum at a rare tick. An enemy hull with a depth ladder may be rigged for quiet by its
own AI once that exists (the finding record's rows on hunters); its reserve stays the endurance stat until its rooms open with a
battery aboard (SP30). A hull the player captures keeps its quiet order.

## Cost to run

`SealedAir.Read` is cached at a rare tick per map; the monitor and days lines read the cache. A place's power is summed once, when it
wakes. Machines check the quiet order where they already check their batteries.

## Limits

- Tanks are read, never drawn down, until her deck breathes (SP11).
- A game generator burns at its rating whatever the load, as on land.
- Crops in growing zones are never foraged (the owner's answer to `sp-forage-crops`, 16 Dec 2026: "Never").
- Pictures: her own, the owner's pick of 19 Dec 2026 (`assets/phobos-submarines/requests/air-plant-paid.json`, one sheet cut into its nine
  pieces: seven machines and two goods; D'thorga Submarines 0.7.1).

## The cards

Asked in `config/decisions.json` with the agent's lean, every option kept here; **the owner answered all six on 16 Dec 2026**:

| Card | Options | Lean | The owner's answer |
| --- | --- | --- | --- |
| `sp-on-land` | Only with her deck (as built); on the menu now | With her deck | **Only with her deck (as built)** |
| `sp-burner` | A fifth fewer people served (as built); a warning only; nothing | A fifth | **A fifth fewer (as built)** |
| `sp-water-limits` | One figure until her rooms close (as built); read the tanks now | One figure | **Read the tanks now**: see SP11 |
| `sp-quiet-where` | On the hull and the helm (as built); also on her switchboard | The hull and the helm | **On the hull and the helm (as built)** |
| `sp-forage-crops` | Never (as built); ripe crops too | Never | **Never (as built)** |
| `sp-candle-source` | Traders and D'thorga Chemistry; traders only; D'thorga Chemistry only | Both | **Traders and D'thorga Chemistry** |

**Asked on 20 Dec 2026, with SB27; the owner answered both the same day**, in D'thorga Companion, as the agent leaned:

| Card | Options | Lean | The owner's answer |
| --- | --- | --- | --- |
| `sb27-chlorine-flooding` | Wait for flooding with damage control (being hit, slice `sub-s13`); build a small leak now (a breached pressure hull at depth lets the sea into the plant room); never build chlorine | Wait: a leak of our own now would be a second flooding model for `sub-s13` to replace | **Wait for flooding**: chlorine comes with `sub-s13`'s flooding |
| `sb27-land-battery-hydrogen` | Only in her sealed rooms (as built); also in closed rooms on land, behind a setting that starts off | Only her rooms: a land room has doors and gaps, and every colony's battery room would change at once | **Only her sealed rooms (as built)** |

**Asked on 20 Dec 2026, with SP30 to SP36; the owner answered both the same day**, in D'thorga Companion, as the agent leaned (SP37, SP38):

| Card | Options | Lean | The owner's answer |
| --- | --- | --- | --- |
| `sub-her-fuel` | Her own tank goes, her generators' fuel being her fuel; keep her tank as it is (as built) | Her tank goes: an electric boat burns no fuel of her own to move, and her generators already burn theirs | **Her tank goes**: SP38 |
| `sub-plant-room-closed` | A closed plant room rests (as built); sum it over the hours it was shut when it wakes, as a place that sleeps does; hold the plant room open while a generator in it runs | Sum it when it wakes: it keeps rooms that close cheap and still counts the plant | **Sum it when it wakes**: SP37 |

**Asked on 20 Dec 2026, with SP37 and SP38**, answered the same day as leaned and acted on in D'thorga Submarines 0.24.0:

| Card | Options | Lean | The owner's answer |
| --- | --- | --- | --- |
| `sub-sister-plant` | Her sister takes her plant figures and loses her tank too; her sister keeps her own (as built) | Her figures: she is a hull of her class, and a tank she does not move by counts her fuel twice | **Her sister follows her**: no tank, her 20,000 W of cooling with the same exchangers node, her 12,000 W of motors |

## Sources

- NASA, the requirements list for a crew's oxygen (0.84 kg a person-day) and carbon dioxide (1.0 kg a person-day):
  https://ntrs.nasa.gov/api/citations/20120015343/downloads/20120015343.pdf
- NASA, Baseline Values and Assumptions Document (2022): https://ntrs.nasa.gov/api/citations/20210024855/downloads/BVAD_2.15.22-final.pdf
- NASA, on air revitalisation: https://ntrs.nasa.gov/api/citations/20090006787/downloads/20090006787.pdf
- Chemical oxygen generators and the HMS Tireless explosion (a secondary source): https://en.wikipedia.org/wiki/Chemical_oxygen_generator
- On lithium hydroxide and submarine air: https://apps.dtic.mil/sti/tr/pdf/AD0272580.pdf
- Chlorine from sea water in a flooded battery compartment, the event (SP29): USS S-5, 1925, in the US Naval Institute's *Naval History*,
  [“To Hell, By Compass”: The Remarkable Wreck and Rescue of the USS S-5](https://www.usni.org/naval-history/wreck-of-the-S-5); USS S-4,
  1927, the Submarine Force Library and Museum Association, [The Loss of USS S-4](https://ussnautilus.org/the-loss-of-uss-s-4-ss-109/);
  the Soviet K-56, [Wikipedia (a secondary source)](https://en.wikipedia.org/wiki/Soviet_submarine_K-56_(1965)). How it forms is argued
  in discussion only ([Physics Forums](https://www.physicsforums.com/threads/can-lead-acid-batteries-and-sea-water-create-chlorine-gas-in-submarines.875215/));
  no navy manual was found.

**Linked from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): the causticiser as one of the works' general vessels. That record's cards were answered on 24 Dec 2026; rows here change with the slice that builds them.

# Fractional distillation: crude oil split into its cuts, in D'thorga Chemistry (13 Dec 2026)

**Status (14 Dec 2026):** **FD1 to FD3 built** in D'thorga Chemistry 0.3.0 and Framework 0.669.0 ([as built](#fd1-to-fd3-as-built)); **FD4 built** in Chemistry 0.4.0 and Framework 0.670.0 ([as built](#fd4-as-built)); FD5 to FD7 designed only. **The owner's cards of 13 Dec 2026 are answered** ([below](#the-owners-cards-of-13-dec-2026)).

**Where it came from:** the owner, 13 Dec 2026, asked where rocket kerosene should come from (for [rocket fuel from your
chemistry](archive/launch-kit.md)): "I've sort of been wanting to add petrochemical fractional distillation for a while. But if we do this, what
other uses/functionality could this possibly have and also, we can't have it be too over-complicated for the non-chemistry players."

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]**
general knowledge of the chemistry, unsourced; **[code]** read in our code or the owner's mods.

## Read this first

- **A column splits crude by boiling point.** Heated crude goes in near the bottom; what boils low rises highest. Gas comes off the top,
  then petrol-range naphtha, kerosene, diesel, and a heavy residue stays at the bottom [C].
- **Players without D'thorga Chemistry never see any of it.** Nothing they have changes, and no recipe of theirs needs a cut.
- **For Chemistry players who want it simple, the column is one building** with a fixed split: crude in, five products out. The
  deep preset (the Chemistry mod's own three presets, CH38) opens the column's cut points, its reflux and its heat.
- **Every cut has a plain use as something the game already has**, so nothing piles up with no purpose. A player who ignores the
  special uses still gets chemfuel out of it.
- **Crude comes from Rimefeller where it is active** (its oil wells, on the owner's list [code]). Without it there is no crude in the
  game, so a question below asks what then.

## The real thing [C]

A medium crude oil, split in a column at about atmospheric pressure, by weight. These are typical shares; every crude differs.

| Cut | Boils at | Share | What it is |
| --- | --- | --- | --- |
| Gas (LPG) | below 30 °C | about 2% | Propane and butane |
| Naphtha | 30 to 180 °C | about 20% | Petrol's range; the feed for plastics and for hydrogen |
| Kerosene | 180 to 250 °C | about 12% | Jet fuel, lamp oil, and rocket kerosene once purified |
| Diesel (gas oil) | 250 to 350 °C | about 23% | Engines, heating oil |
| Residue | above 350 °C | about 43% | Heavy fuel oil, lubricating oils, bitumen |

**Rocket kerosene (RP-1)** is a narrow cut of kerosene, low in sulphur, olefins and aromatics, the molecules that leave gum and coke in
an engine's hot cooling channels [C]. It is purified from the kerosene cut, so it costs more than the cut itself.

## What else the column could do (the owner's question)

Each row is a use we could build, with what it ties to. **Bold** rows are the agent's picks for a first version [A]; the rest are later,
on the owner's word.

| Use | From | Ties to | Plain fallback |
| --- | --- | --- | --- |
| **Rocket kerosene** | Kerosene, purified | The satellite rocket's kerosene and oxygen ([propellants](archive/launch-kit.md)) | n/a |
| **Bottled gas for the gas pipes** | LPG | Chemistry's own gas pipes and holders: heating and cooking on our pipes | Chemfuel |
| **Chemfuel from the light cuts** | Naphtha, diesel | Every vanilla use: generators, vehicles, mortars | Is the fallback |
| **Asphalt** | Residue | Paved floors and roads (Rails and Roads of the Rim is on the owner's list [code]) | Burnt as fuel |
| Jet fuel | Kerosene | Our aircraft: real jets and turboprops burn kerosene. A fuel kind for aircraft is a larger change, so later | Chemfuel |
| Hydrogen from naphtha | Naphtha, by steam reforming | Chemistry's ammonia chain, much cheaper than splitting water: most of the world's hydrogen is made this way | n/a |
| Sulphur | Sour crude's hydrogen sulphide | The sulphur chain (CH11), which the chemistry record already plans from Rimefeller's oil | n/a |
| Lubricating oil | Residue, vacuum-distilled | Vehicle wear: our vehicles' parts could wear more slowly when oiled | n/a |
| Plastics feed | Naphtha | Rimefeller's own plastics, where active | n/a |
| A refinery fire | The column | Chemistry's accidents (CH17): a leak of hot oil can catch, with its own setting | n/a |

## Keeping it simple (the owner's condition)

- **No Chemistry, no change** [A]: every rocket and machine works as it does today.
- **One building in the simple preset** [A]: a crude still. Crude is hauled in as an item or piped in from Rimefeller, and the five
  cuts come out at the shares above. No settings to tune.
- **Deep preset** [A]: the still becomes a real column in the Chemistry plant's own model: a furnace heats the crude, trays and reflux set
  how sharply the cuts separate, and the player can move a cut point (more kerosene, less diesel), as refiners do.
- **Every product is usable as something the game already has** [A], so a colony never drowns in a cut it has no use for.

## The four questions, for the whole

- **Lets** a Chemistry colony with oil make its own rocket fuel and gas, and pave its floors.
- **Stops** nothing a player has today.
- **Changes** what oil is for: no longer only Rimefeller's chemfuel, but a feed for half a dozen things.
- **Noticed by** the launch kit (its kerosene), the gas pipes (their gas), traders (who buy the cuts) and, in the deep preset, the
  Chemistry mod's accidents.

## Cost to run [A]

The simple still is a crafting building: nothing runs while it is idle. The deep column is one more plant in the Chemistry model, which
already works out its plants once a few hundred ticks; one column adds one such sum.

## The owner's cards of 13 Dec 2026

The rocket-fuel cards first, then the distillation cards. Each is the owner's choice [O].

| Asked | The owner's answer |
| --- | --- |
| How liquid oxygen is made | **A cryogenic air plant**: it liquefies air and distils it, liquid oxygen and liquid nitrogen |
| A game with the Radio Framework and no D'thorga Chemistry | **No fuel needed, as now**: fuel comes only with Chemistry |
| Where rocket kerosene comes from | "I've sort of been wanting to add petrochemical fractional distillation for a while", asking what else it could do, and that it must not be "too over-complicated for the non-chemistry players": this record |
| Which uses first | **All four offered**: rocket kerosene, gas for the gas pipes, asphalt floors and roads, and hydrogen from naphtha |
| Without Rimefeller | **A small still for chemfuel**: it refines chemfuel into rocket kerosene, so every Chemistry colony can launch; the full column needs Rimefeller's crude |
| How deep | **Simple, deep in the deep preset**: one building with a fixed split in the simple and standard presets; a real column (furnace, trays, reflux, cut points) in the deep one |

## An order of slices (agent's default)

Each new building needs its picture before it ships ("whole before first test", the art rules), so each slice starts with a picture card.

| # | Slice | Needs first |
| --- | --- | --- |
| FD1 | **The kerosene still**: chemfuel in, rocket kerosene out, in every Chemistry colony | Its picture |
| FD2 | **The cryogenic air plant**: liquid oxygen and liquid nitrogen, with a cold tank that loses a little each day (boil-off) | Its picture and the tank's |
| FD3 | **Fuelling the satellite rocket** with Chemistry active: the silo takes kerosene and liquid oxygen before a launch, so a colony fuels up just before its window | FD1, FD2 |
| FD4 | **The crude column** (with Rimefeller): five cuts at the shares above; the gas goes into the gas pipes, the light cuts become chemfuel, the residue asphalt | Its picture; Rimefeller's names read from its files |
| FD5 | **Asphalt floors**, then roads where Rails and Roads of the Rim is active | FD4 |
| FD6 | **Hydrogen from naphtha** by steam reforming, for the ammonia chain | FD4 |
| FD7 | **The deep column** in the deep preset: furnace, trays, reflux, movable cut points | FD4 |

## FD1 to FD3 as built

Chemistry 0.3.0 and Framework 0.669.0, 13 and 14 Dec 2026. The figures are what the tuning test `RocketFuelPlantTests` measures on the
shipped blueprints, fed as haulers feed them [code]; every size, rating and set point behind them is authored [A].

| Machine | Makes | Purity | Power | Other |
| --- | --- | --- | --- | --- |
| **Kerosene still** (3 by 2) | 20.9 kg of rocket kerosene a day | 93.5 % kerosene | 1.93 kW (2.4 kWh/kg) | 116 kg of chemfuel a day back, of about 137 in |
| **Cryogenic air plant** (3 by 3) | 31.4 kg of liquid oxygen a day | 97.1 % oxygen | 4.15 kW (3.2 kWh/kg) | 209 kg of nitrogen a day out by pipe, with a little oxygen |

- **Chemfuel is three compounds** [O, kept 14 Dec 2026]: 30 % heptane (the light cut), 45 % dodecane (kerosene) and 25 % hexadecane (the heavy cut) by mass,
  0.8 kg to a unit. Each liquid is placed from its vapour to boil at its compound's own boiling point with its heat of boiling there
  (NIST Chemistry WebBook), and liquid oxygen and nitrogen likewise. A hatch's goods may now be such a mixture (Framework).
- **The still**: kettle (2.4 kW heater to 275 °C), column (jacket to 205 °C) with reflux, condenser's first pass (135 °C), a **side
  stripper** at 140 °C that boils the light cut back out of the kerosene (as a refinery's kerosene draw has), and a tail. The stripper
  returns its heavy cut to the kettle, and its draw **holds back 90 % of the heavy cut**: a few vessels stand for a column's many trays,
  and this share is the trays' work [O, kept 14 Dec 2026, labelled as a simplification]. Without it the drum was about 62 % kerosene.
- **The air plant**: compressor to about 6 bar, the main heat exchanger as two vessels, a high-pressure column cooled by the expansion
  turbine (0.8 kW of cold, set to -181 °C, 35 % of Carnot), a low-pressure column, its lowest trays and its sump. The sump is boiled by the
  high-pressure column (the condenser-reboiler) and its drain **holds back 97 % of the liquid nitrogen**, the same simplification [O, kept 14 Dec 2026]: with
  one well-mixed vessel for each stage, the tank was 58 % oxygen without it. **Argon is left out** of the air it takes: with no liquid of
  its own it built up in the column [A].
- **Boil-off**: 1.5 % a day in a stack of flasks, worked out exactly over time (BoilOffRule) [O, kept 14 Dec 2026]. The silo's tank keeps it: a store
  keeps the weather's heat and nothing reacts in it, a gameplay simplification.
- **FD3**: Chemistry patches two tanks (a small plant with hatches) and the Framework's new launch propellant part onto the Radio's silo:
  **40 kg of rocket kerosene and 100 kg of liquid oxygen a launch** [O, kept 14 Dec 2026], near the 2.6 to 1 kerosene engines burn them in. The silo says
  which is short and by how much (LaunchBlock.NotFuelled), and spends them as it launches. Without Chemistry the patch matches nothing.
- **A next game** would need only the propellant part's two lines in its launcher, and its own plant for the tanks: the part reads
  any plant's stores.

## FD4 as built

Chemistry 0.4.0 and Framework 0.670.0, 14 Dec 2026. The owner's words, 14 Dec 2026: "Yes, start FD4, and keep Rimefeller's refinery
untouched" [O]. Figures are what `RocketFuelPlantTests` measures on the shipped blueprint [code]; every size, rating and set point is
authored [A].

| Takes | Gives | Power |
| --- | --- | --- |
| 324 kg of crude a day (405 of Rimefeller's units at 0.8 kg) | 150 kg of chemfuel (188 units), 28.1 kg of rocket kerosene at 99.3 %, 139 kg of asphalt (all residue), 6.5 kg of gas | 5.05 kW |

- **Rimefeller is untouched** [O]: the column is a building of our own, in Chemistry's `Mods/Rimefeller` folder, loaded only when
  Rimefeller is active. It joins Rimefeller's pipeline with Rimefeller's own pipe part, so its pipes and tanks serve it, and the refinery
  and the cracker are left as they are. Rimefeller has no crude item (crude lives only in its pipes) [code], so the column draws it from
  the pipe network.
- **Plant links** (Framework): a new blueprint list that moves a substance between a store and a named network at a set rate. The
  Framework knows no Rimefeller: a tie-in (`PhobosFramework.Plants.Rimefeller`) registers "Rimefeller:crude" and "Rimefeller:chemfuel".
  **A next game** needs only its own small tie-in naming its networks.
- **Crude is five cuts** [A]: 2 % gas (propane), 20 % light (heptane), 12 % kerosene (dodecane), 23 % heavy (hexadecane) and 43 % residue
  (C30 paraffin, its heat of boiling and density authored) by mass: a medium crude, as Rimefeller's crude has no assay.
- **The column**: an electric furnace to 360 °C [A, a gameplay simplification: a real one burns its own fuel], a column jacketed at
  190 °C whose side draw takes the heavy cut to the chemfuel drum, and above it the kerosene still's train (condenser's first pass at
  135 °C, a side stripper at 150 °C, a tail). The stripper's draw holds back 97 % of the heavy and light cuts, the same simplification as
  FD1's [A]. The order of the movers matters: one that carries vapour on in the step it arrives skips its condensing.
- **Asphalt** [O, card of 14 Dec 2026: "Fuel and trade"]: a block is a kilogram, burns in the wood-fired generator as one log does (a
  gameplay simplification), never on a campfire or a stove, and sells.
- **The gas** [O, card of 14 Dec 2026: "Pipe it, else flare"]: it goes out of its port (west side) to the gas pipes as bottled gas; when
  its drum is full a valve flares it, and the column goes on.
- **Pictures and sound** [O, picked 14 Dec 2026]: cutaway try 2, asphalt try 2, sound S259 try 292; the map is try 2 (the agent's pick,
  its card gone from the Picks page). The paid pictures cost US$0.34, under the owner's cap of US$2.50 [O].
- **The owner's cards of 14 Dec 2026** [O]: a medium crude, one block of asphalt for one log, and "Electric, as built, and perhaps like the
  Rimfeller ones, we should be able to configure its production capacity because with my colony, I have an extreme over-abundance of
  electricity. This could tie-in further with upgrades too."
- **Firing** (Chemistry 0.5.0, the answer above): off, half, full, one and a half and double. Each step scales the crude pump, the furnace,
  the stripper's heater, the column's and condenser's walls and the draws together [A], as Rimefeller's cracker scales its output and power
  together [code]. Measured by `RocketFuelPlantTests` [code]:

| Firing | Kerosene a day | Asphalt a day | Power |
| --- | --- | --- | --- |
| Half | 6.6 kg | 70 kg | 3.2 kW |
| Full | 28.1 kg | 139 kg | 5.1 kW |
| One and a half | 49.8 kg | 209 kg | 7.1 kW |
| Double | 71.7 kg | 279 kg | 9.8 kW |
| Triple, with the taller column | 99.6 kg | 418 kg | 12.5 kW |

  Kerosene grows faster than the firing: worked harder, the condenser cuts it cleaner. At half the furnace keeps 0.65 of its rating, as its
  lagging loses the same heat at every step, and the walls stay as they are; even so it cuts poorly, as a real column turned down does.
  **Past double the column cannot keep up**: at triple it took in only about 2.3 times full's crude, and letting its furnace hold more stopped it boiling.
- **The taller column** [O, card of 14 Dec 2026: "A taller column upgrade unlocks triple"] (Chemistry 0.6.0, Framework 0.677.0): an upgrade
  of 220 steel and 3 components [A], with the column's own research. It doubles the column's room and gives it more trays, and more trays cut
  sharper, so its kerosene draw holds back 0.99 of the other cuts in place of 0.97 [A]. Then the firing's triple step can be chosen (a
  Framework feature: a control's option may need an upgrade, greyed until it is fitted). Measured by `RocketFuelPlantTests` [code]: triple
  makes 3.57 times full's kerosene at 91.7 %, takes 3.00 times the crude and draws 2.47 times the power; fitted at full it makes 1.04 times
  what it did. Tried and not chosen [code]: a bigger side stripper too gave triple 97 % kerosene but cost a third of full's kerosene; a
  bigger furnace kettle changed nothing.
  - **Its pictures**: on the map, the column's top redrawn with a higher platform, a handrail, a ladder and a davit (paid, try 2 of two,
    the agent's pick for the owner to change on the Picks page; US$0.37 of the cap with two tries of the stripper's top, left unused as
    both came on a dark ground). From straight above a taller column keeps its circle, so what shows is what its height adds at the top.
    In its window, one more tray plate through each tray space, cut from the cutaway itself. The paid pictures of FD4 have now cost
    US$0.71 of the owner's US$2.50 [O].
  - When it comes off, a column at triple steps back to double (agent's choice: the nearest step below, rather than full).

### Tie-ins to come (the owner, 14 Dec 2026)

- **Asphalt as ship fuel for our Shipping**: "we could use the former for things like our Shipping which we are actively working on right
  now" [O]: heavy fuel oil is what ships burn.
- **Gas carriers**: "we could perhaps create LNG ships for trading it and use our vehicle mods for trade too" [O]. Bottled gas is propane,
  so a carrier of it is an LPG ship [C]; LNG would need methane, which this crude's split leaves out [A].

## Limits and unknowns

- Rimefeller's own pipes are read only when it is active, by its pipe part and its pipe network (`PullOil`, `PushFuel`), read in its code [code].
- The shares are typical of a medium crude; Rimefeller's crude has no assay of its own, so these stand for it [A].

**Linked from [the fine chemicals works](chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): the stills reused by the works for parting and purifying. That record's cards were answered on 24 Dec 2026; rows here change with the slice that builds them.

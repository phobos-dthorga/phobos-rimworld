# Fractional distillation: crude oil split into its cuts, in D'thorga Chemistry (13 Dec 2026)

**Status (14 Dec 2026):** **FD1 to FD3 built** in D'thorga Chemistry 0.3.0 and Framework 0.669.0 ([as built](#fd1-to-fd3-as-built)); FD4 to FD7 designed only. **The owner's cards of 13 Dec 2026 are answered** ([below](#the-owners-cards-of-13-dec-2026)).

**Where it came from:** the owner, 13 Dec 2026, asked where rocket kerosene should come from (for [rocket fuel from your
chemistry](launch-kit.md)): "I've sort of been wanting to add petrochemical fractional distillation for a while. But if we do this, what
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
| **Rocket kerosene** | Kerosene, purified | The satellite rocket's kerosene and oxygen ([propellants](launch-kit.md)) | n/a |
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

## Limits and unknowns

- Rimefeller's own items and pipes are read only when it is active, and their names are read from its files before anything is built.
- The shares are typical of a medium crude; Rimefeller's crude has no assay of its own, so these stand for it [A].

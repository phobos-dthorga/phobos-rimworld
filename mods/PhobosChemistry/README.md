# D'thorga Chemistry

![A small works yard at dusk: a worker feeding logs to a red brick kiln, steel cylinders and pipes, and a round cream gas holder](About/Preview.png)

Make fertiliser from stone, wood, water and air, and a rocket's propellants from chemfuel and air, in machines worked out from the real
chemistry that you can look inside.

One of House D'thorga's mods (also spelt dthorga).

Version 0.54.0, built 2 January 2027 for House D'thorga.

## Read this first (gotchas)

- **Needs D'thorga Framework** (0.1069.0 or later), loaded before it. **RimWorld 1.7 only.**
- **The lime kiln stands alone and needs no electricity.** The other four are one chain: none of them is worth building by itself.
- **A works with no working kiln makes no urea**: the kiln's carbon dioxide is the urea works' feed, and only its blower, which
  needs electricity, draws it off.
- **A cold works takes about half a day to come to its best.** Switching it off each night wastes it: use **banked** and
  **idling**.
- **A fuel tank or cold sphere pulls its goods off the floor as soon as it is built**, leaving 25 about the colony. Set **Leave out**
  in its window before building one beside generators you refuel by hand; switch **Keep by levels** off to leave it alone. The
  bulk silo does the same with stone and lime.
- **Tanks leak and burn, always; there is no setting.** Below half its hit points a tank leaks until it is repaired, and the
  **Tank leaking** alert names it. **A fuel tank destroyed with fuel in it bursts into flame**, about 9 cells round when full:
  keep the tank farm in the home area, away from the colony, and spaced apart.

The rest are below, by part. The steps and figures for each are in the player guide's [Chemistry
chapter](../../docs/player-guide/chemistry.md).

### The works

- **The hydrogen cell sets the pace.** More of the others gains nothing until it has its second stack.
- **The hottest parts can be mended only once they are cold.** The machine's window says which.
- **Parts wear** by default. To play without it, switch off **Parts of working machines wear** (D'thorga Framework's settings,
  Machines and power).
- **Quicklime and urea are for D'thorga Farming's fields.** Without that mod they are goods to sell. Rain spoils both: store them
  under a roof.
- **With Dubs Bad Hygiene, the hydrogen cell, the boron line, the heavy water plant, the boilers and the cooling tower need plumbing** joined to a water tower. Without
  it, each has a shallow well of its own.
- **Heat mains carry steam and warm water** from what is hot to what wants heat: high steam, low steam and warm water, each with a pipe of
  its own. **Heat goes only from a hotter main to a cooler one, and only through a let-down valve.**
- **A works boiler burns only what is asked of it.** While nobody asks, choose **banked** (little fuel, up to an hour to give steam again) or
  **steam up** (far more fuel, steam at once). Its feed pump needs electricity, so a power cut stops the steam.
- **A turbine house makes electricity from high steam, and stops when nobody takes the heat it leaves.** Set to warm water, it wants a
  **cooling tower**, which drinks up to 3,000 kg of water a day. It is served after every machine, and boilers burn for it until you stop it.
- **The hydrogen cell, air plant, still, urea works and crude column turn themselves down before your batteries run flat**, and come back as
  they charge. **Turn down on low batteries**, a switch in each one's window, starts on.
- **The works boiler, the boiler house and the crude column foul as they work.** A **turnaround** is due after about two years at full work: plan it in the
  machine's window. Put off for twice as long, the machine makes about 30% less and its tubes fail. A letter comes 15 days before.
- **A radiator gives about three times the heat it takes**: a kindness, not physics.
- **Boilers, the arc furnace and the bone works smoke**: stand them 10 cells from beds, or build a stack.
- **The leaching tank takes the kiln's gas too**: with a urea works on the same kiln, each gets less.
- **Decaborane burns hard, and the hydride line can leak chlorine**: build it and the cage reactor apart. No setting stops either.
- **[Neutroamine of your own](../../docs/player-guide/neutroamine.md) wants a neutron source**, and a source gives everybody near it a radiation dose: wall it in with stone.
  **Nobody begins a batch until you set Keep at least** in the kettle's window.
- **The heavy water plant leaks a poison gas** when holed or with worn seals. No setting stops it.
- **A cell hall's worn seals always leak chlorine, a poison gas**: keep a **chlorine absorber**, with power, on its pipe.
- **A mercury hall slowly poisons whoever works beside it.** The setting **Mercury cells may be built** takes it off the build menu.
- **A [gantry crane](../../docs/player-guide/gantry-crane.md) needs open sky**, and stops above 11 m/s of wind. **A [travelling hoist](../../docs/player-guide/travelling-hoist.md) needs a roofed hall**, 3 to 9 cells wide.

### Pipes

- **Every gas and every liquid has its own pipe**, under one button each in the Chemistry tab. A pipe joins only its own good's
  pipes and machines, so **pipes of different goods may run side by side or cross**.

### Propellants, tanks and silos

- **With D'thorga Signals and Society, the launch silo needs propellant**: 40 kg of rocket kerosene and 100 kg of liquid oxygen a
  launch. Without this mod the rocket needs none. **Pipe it from the tank farm**: a pipe from a fuel tank and one from a cold
  sphere, against any side of the silo, and it fills itself again after every launch.
- **Liquid oxygen boils away**, 1.5 % a day in its flasks: make it near the time it is needed. In the silo's tank it keeps, and in a
  **cold sphere** it loses 0.2 % a day.
- **A cold sphere holds oxygen, ammonia or chlorine, one at a time**: choose under **Keep for** in its window (oxygen to start). **Ammonia and chlorine are
  poisonous if the sphere is holed, destroyed or let out**: build it away from bedrooms.
- **A tank holds one good at a time**: a fuel tank of rocket kerosene takes no chemfuel until it is empty.
- **The bulk silo holds one dry good at a time**: quicklime, urea, or limestone or marble as blocks or chunks.
- **A stockyard keeps a hundred tonnes of stone chunks and borate ore**, with D'thorga Industry coal too. **Loose stone is hauled only once marked**: press **Bring loose
  stone** in its Heap tab. Only what lies ready at its loading end counts as in store.
- **More than 10 tonnes of brown coal in a stockyard warms by itself**, and builders turn it.

### With Rimefeller only

- **The crude column needs Rimefeller**, and is not there without it. It takes crude from Rimefeller's oil pipeline and gives
  chemfuel back to it; **Rimefeller's own refinery is untouched**, and both can work on one pipeline.
- **The column's gas is flared when no bottled gas pipe takes it.** A works boiler burns it.
- **The column cokes up twice as fast at double firing**, so its turnaround (above) is due after about one year, not two.
- **The column's firing goes up to double**, for twice the crude and power, **and to triple once its taller column upgrade is fitted**.
  **Half saves power but makes little kerosene.**
- **A fuel tank on Rimefeller's pipeline evens out with Rimefeller's own tanks**: lay a Rimefeller pipe to it, and choose in the
  tank's window under **Pipeline**, all within its **Fill to** and **Keep at least** levels:
  - **Even out** (as it starts) takes while they are fuller and gives while they run low.
  - **Overflow** keeps only what they have no room for.
  - **Only give** never takes.
- **An empty tank fills with chemfuel from the pipeline**: untick chemfuel in its window, or keep the pipe away, to keep it for
  rocket kerosene.
- **Rimefeller's machines draw only on Rimefeller's tanks**, so keep at least one of them on the pipeline.
- **The heated asphalt tank needs power all the time**: about 2 kW while it warms, about 1.6 kW to hold it hot. **Without power it
  cools over days, and below 100 °C nothing can be drawn off** until it is warm again, about twelve days for a full tank.
  **D'thorga Framework's setting "Heaters in heated tanks and pipes"** makes its heater (and the heated pipe's cable) up to five
  times as strong (10 kW): a full tank then warms in about two days.
- **The heated asphalt pipe needs power too**: about 45 W a length once warm, though a line from a working column usually draws
  nothing. **A new line takes about ten hours to warm before asphalt runs, and without power it sets solid in about eight**;
  powered again, it warms and runs by itself. Keep the column's and the tank's power steady.
- **Low steam saves the tank's and the pipe's power**, but holds the asphalt at 110 °C, not 150, so it sets much sooner if both fail.
- **Generator halls burn asphalt**, as blocks by hand or from a heated asphalt pipe laid against any side: a column at full firing
  keeps nearly four large halls running.

### Adding and removing it

- **Safe to add to a running colony.**
- **Removing it** takes its machines, pipes, holders and tanks and all that is in them. **Empty every stockyard first**: all that lies on it goes too. Iron ore still in the rock leaves gaps. Quicklime and urea stay, as they are D'thorga
  Framework's. Every mod's steps are in [Removing a mod](../../docs/player-guide/getting-started.md#removing-a-mod).

## What it adds

How to build a works and what each reading means is in the player guide's [Chemistry chapter](../../docs/player-guide/chemistry.md).

In the game each machine's name begins with its maker's, **Amortis**: the Amortis LK-15 lime kiln.

| Building | What it does | Size | Costs | Research |
| --- | --- | --- | --- | --- |
| **Lime kiln** | Limestone or marble and wood to quicklime; carbon dioxide to its pipe | 3 by 3 | 200 stone blocks, 80 steel | Lime burning |
| **Hydrogen cell** | Water and electricity to hydrogen; its oxygen goes into the air | 3 by 2 | 160 steel, 5 components | Nitrogen fixing |
| **Air separator** | Nitrogen out of the air | 3 by 2 | 140 steel, 4 components | Nitrogen fixing |
| **Ammonia converter** | Hydrogen and nitrogen to ammonia, over hot iron at 150 times the air's pressure | 3 by 3 | 280 steel, 8 components | Nitrogen fixing |
| **Urea works** | Ammonia and carbon dioxide to urea | 3 by 3 | 260 steel, 7 components | Nitrogen fixing |
| **Leaching tank** | Borate ore and carbon dioxide to boric acid, a batch of about half a day at a time; limestone back for the kiln | 3 by 3 | 240 steel, 6 components, 20 cloth | Boron refining |
| **[Roasting furnace, hydride line, cage reactor](../../docs/player-guide/boron-line.md)** | Boric acid to boron glass, decaborane and carborane, a batch at a time | 3 by 2, 3 by 3, 3 by 2 | 140, 300 and 200 steel, components; cement, plastic film | Boron refining, boron cages |
| **[Neutroamine kettle](../../docs/player-guide/neutroamine.md)** | Carborane, liquid oxygen, ammonia and neutrons to 75 neutroamine a batch | 3 by 3 | 260 steel, 30 plasteel, 8 components | Neutroamine synthesis |
| **Fusor**, **heavy water plant** | Neutrons for the kettle, from heavy water and 8 kW; about 8 kg of heavy water a day | 3 by 3 each | 220 steel, 40 plasteel, 8 components, 1 advanced; 320 steel, 7 components | Neutron sources |
| **[Fermenter](../../docs/player-guide/medicines.md)** | Food, meat or bodies to about 10 amine broth a day, by a culture that must be kept alive | 3 by 3 | 180 steel, 30 cement, 4 components | Solvent extraction |
| **[Extractor](../../docs/player-guide/medicines.md)** | Broth or asphodel leaves and chemfuel to 60 neutroamine a batch, or 30 doses of penoxycyline, wake-up or go-juice | 3 by 3 | 220 steel, 20 cement, 6 components | Solvent extraction |
| **Sealed neutron source** | Fewer neutrons, with no power, and never off | 1 | Bought only | None |
| **Gas holder** | Keeps one gas for later: about three days of one hydrogen cell | 3 by 3 | 220 steel, 1 component | Nitrogen fixing |
| **Hydrogen pipe**, and one **under the floor**; the same for nitrogen, carbon dioxide, ammonia, bottled gas, town gas, furnace gas and chlorine | Joins the machines that make, keep or use that gas | 1 | 2 or 3 steel | Nitrogen fixing |
| **Hydrogen valve**, and one for each other gas | Parts a pipe in two, by a lever somebody goes and turns | 1 | 15 steel, 1 component | Nitrogen fixing |
| **Chemfuel pipe**, and one **under the floor**; the same for rocket kerosene, the heavy cut, liquid oxygen, brine and caustic liquor | That liquid from the machines into the tanks | 1 | 3 or 4 steel | Rocket propellants |
| **Chemfuel valve**, and one for each other liquid | Parts a liquid pipe in two, as a gas valve does | 1 | 20 steel, 1 component | Rocket propellants |
| **Kerosene still** | Chemfuel to rocket kerosene, about 21 kg a day; the rest back as chemfuel | 3 by 2 | 160 steel, 3 components | Rocket propellants |
| **Cryogenic air plant** | Air to liquid oxygen, about 31 kg a day; its nitrogen to its pipe | 3 by 3 | 280 steel, 8 components | Rocket propellants |
| **Fuel tank** | Keeps about 8,000 kg of rocket kerosene, or about 7,000 kg of chemfuel; haulers fill it and take it out by its levels | 4 by 4 | 400 steel, 2 components | Rocket propellants |
| **Cold sphere** | Keeps about 8,000 kg of liquid oxygen, losing 0.2 % a day, about 4,260 kg of ammonia or about 10,280 kg of chlorine, by your choice | 4 by 4 | 450 steel, 4 components | Rocket propellants |
| **Bulk silo** | Keeps about 8,000 kg of limestone or marble, as blocks or chunks, or about 4,500 kg of quicklime or 4,800 kg of urea | 3 by 3 | 250 steel | Lime burning |
| **Stockyard** | Keeps 100 tonnes of up to four goods: stone chunks, borate ore, and with D'thorga Industry coal | 8 by 16 | 200 cement, 50 steel | Stonecutting |
| **Stacker** | Feeds the machines beside a stockyard from its heap, and turns its coal; with a crusher, kilns work faster | 2 by 2, beside the yard | 280 steel, 7 components | Gantry cranes |
| **Heated asphalt tank** (with Rimefeller) | Keeps about 8,000 kg of asphalt hot, on about 2 kW | 4 by 4 | 420 steel, 3 components | Crude distillation |
| **Heated asphalt pipe**, and one **under the floor** (with Rimefeller) | Asphalt from the crude column into the heated asphalt tank, kept warm by the column's spare heat, or about 45 W a length; sets solid without power | 1 | 4 or 5 steel | Crude distillation |
| **Arc furnace** | Scrap to steel billets, ten to a heat | 5 by 5 | In stages | Electric steel |
| **Forging press**, **reheating furnace** | Billets to [better parts](../../docs/player-guide/steel-and-forgings.md) | 4 by 5, 3 by 4 | 600 steel, 110 cement, 12 components, 2 feed pumps | Press forging |
| **[Rotary kiln](../../docs/player-guide/kiln-and-charcoal.md)** | Limestone and sand to clinker, up to 300 kg a day, or to quicklime | 30, 24 or 18 by 4 | In stages | Rotary kilns |
| **Cement mill** | A kiln's clinker to cement | 3 by 6 | 380 steel, 60 cement, 6 components | Rotary kilns |
| **Charcoal retort** | Wood to charcoal, tar, acetic acid and methanol | 3 by 5 | 260 steel, 50 cement, 4 components | Wood distilling |
| **[Blast furnace](../../docs/player-guide/blast-furnace-and-steel.md)** | Iron ore or mined steel, limestone and charcoal to pig iron, about 250 kg a day, with furnace gas to spare | 16 by 12 | In stages | Iron smelting |
| **Steel converter**, **open hearth** | Pig iron and scrap to steel billets, ten to a heat: on liquid oxygen, or on furnace gas | 5 by 5, 10 by 6 | In stages | Steelmaking |
| **[Cell room, cell hall](../../docs/player-guide/salt-and-chlorine.md)** | Brine and electricity to chlorine, caustic soda and hydrogen | 6 by 4, 12 by 6 | 280 or 760 steel, cement, cell membranes, feed pumps, components | Cell halls |
| **Mercury hall** | A cell hall with mercury for membranes | 8 by 5 | 420 steel, 90 cement, 40 mercury, 1 feed pump, 7 components | Cell halls |
| **Salt pan**, **brine saturator** | Salt from the sea by the sun; salt and water to brine | 7 by 7, 3 by 3 | 60 wood; 180 steel, 30 cement, 3 components | Cell halls |
| **Chlorine absorber**, **acid burner** | Chlorine to bleach, catching leaks; chlorine and hydrogen to hydrochloric acid | 2 by 2 each | 120 steel, 3 components; 90 steel, 60 charcoal, 3 components | Cell halls |
| **Works boiler** | Wood, charcoal or chemfuel to high steam, about 20 kW; with D'thorga Industry coal or town gas, with Rimefeller asphalt or bottled gas too | 4 by 3 | 120 stone blocks, 100 steel, and a boiler drum, fire tubes, a boiler burner and a feed pump from the machining table | Heat mains |
| **High steam pipe**, and one **under the floor**; the same for low steam and warm water | Carries heat from what gives it to what takes it | 1 | 3 or 4 steel | Heat mains |
| **High steam valve**, and one for low steam and warm water | Parts a heat main in two, as a gas valve does | 1 | 20 steel, 1 component | Heat mains |
| **Let-down valve** | Lets heat down from a hotter main to a cooler one, never up | 1 | 10 steel, 1 component | Heat mains |
| **Radiator** | Warms its room from warm water, to the temperature you set | 1 | 25 steel | Heat mains |
| **Crude column** (with Rimefeller) | Rimefeller's crude to chemfuel, rocket kerosene, asphalt and bottled gas | 6 by 4 | 450 steel, 10 components | Crude distillation |

| Upgrade | For | What it is worth | Research |
| --- | --- | --- | --- |
| **Firebrick coat** | Lime kiln | A third less wood for the same lime | Lime burning |
| **Flue heater** | Lime kiln | Half the wood; little over a third with both | Lime burning |
| **Standby drive** | Rotary kiln | Keeps it turning when the power fails | Rotary kilns |
| **Standby blower** | Blast furnace | Half blast when the power fails | Iron smelting |
| **Oil and gas lances** (with Rimefeller) | Blast furnace | A fifth less charcoal, for asphalt or bottled gas | Iron smelting |
| **Evaporator** | Cell room, cell hall | Half-strength caustic soda in drums, on low steam | Heat mains |
| **Brine bore** | Brine saturator | Salt from the ground, about 34 kg a day | Cell halls |
| **Second cell stack** | Hydrogen cell | Twice the hydrogen for twice the power | Works refinement |
| **Heavy water cascade** | Hydrogen cell | About 1 kg of heavy water a day | Neutron sources |
| **Amination bed** | Neutroamine kettle | 100 neutroamine a batch, for twice the ammonia | Neutroamine synthesis |
| **Cold separator refrigerator** | Ammonia converter | A third more ammonia, where there is hydrogen to spare | Works refinement |
| **Longer iron bed** | Ammonia converter | A seventh more, under the same condition | Works refinement |
| **Gas recovery pack** | Ammonia converter | A fifth more with the purge wide open and one cell; little otherwise | Works refinement |
| **Oil burner** (with Rimefeller) | Lime kiln | Fires it on asphalt from a heated pipe, about 11 kg a day, with no wood | Lime burning |
| **Taller column** (with Rimefeller) | Crude column | Cleaner kerosene, and firing up to triple | Crude distillation |

**A whole works makes about 10 kg of urea a day on 5.3 kW**, and some 15 kg of quicklime from a kiln kept at full fire. The gains
above come out of the sums; they were not set by hand.

## Where the chemistry comes from

Heats and entropies of forming, and the pressure of carbon dioxide over hot limestone, are published figures (CODATA, NIST-JANAF,
the US Bureau of Mines), and so is the speed of making ammonia over iron. The sizes of everything, how fast parts wear, the costs
and a few speeds with no published figure are ours. Every one is named, with its source or the word "authored", in
[the design record](../../docs/development/archive/building-systems.md#where-the-figures-come-from).

**What we made simpler:**

- Each vessel has one heat all through, gases are ideal, and gas flows down a pipe at once.
- A hydrogen leak, or the small ammonia leak at a worn converter, harms nobody.
- Chemfuel is taken as three compounds, one for each cut.
- A column's many trays are a few vessels, with the trays' work on the heaviest cut and on the nitrogen given as a share held back.

## Settings

This mod has none of its own. Two in **Options > Mod settings > D'thorga Framework > Machines and power**, under **Machines with working
parts**, are for it:

| Setting | What it does | Default |
| --- | --- | --- |
| Parts of working machines wear | On: parts wear as they work, catalysts age, and a machine's adjustment drifts, so colonists mend and set them. Off: nothing wears, ages or drifts, and a blow to a machine spares its parts. What is worn already stays so until it is mended once | On |
| How fast they wear | Slow is half as fast as usual, and fast is twice. Shown while the one above is on | Normal |

## More

- [The player guide's Chemistry chapter](../../docs/player-guide/chemistry.md): building a works step by step, and what each
  machine needs.
- [The changelog](CHANGELOG.md): what changed in each version.
- [For modders](../../docs/modding/chemistry.md): substances, reactions and machines of your own, in XML.

## Credits and licence

The machines' pictures, and those of the goods, are AI-generated (OpenAI gpt-image-2) and picked by the owner. The sounds are
AI-generated too, each picked by the owner. The live parts of the window are drawn by the mod as you watch. The record of how each
was made is kept in the repository. Code under the repository's licence.

Community-created content. Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

# Chemistry

**D'thorga Chemistry** adds a works that makes lime and fertiliser from stone, wood, water and air, and a rocket's propellants from chemfuel and air. Each machine is worked out from the real chemistry, and you can
look inside and watch. [Back to the guide](README.md).

![A small works yard at dusk: a worker feeding logs to a red brick kiln, steel cylinders and pipes, and a round cream gas holder](../../mods/PhobosChemistry/About/Preview.png)

![The six buildings seen from above: lime kiln, hydrogen cell, air separator, ammonia converter, urea works and gas holder](images/chemistry-machines.png)

In the game each machine's name begins with its maker's, **Amortis**: this guide calls the **Amortis LK-15 lime kiln** the lime kiln.

## The five-minute version

**What it is**: a works that makes lime and fertiliser from stone, wood, water and air, and a rocket's propellants from chemfuel and air.

1. **Research lime burning** and build a **lime kiln** (Architect > D'thorga > Chemistry).
2. **Keep limestone and wood in a stockpile.** Somebody lights the kiln, and lime comes out.
3. **Research nitrogen fixing**, have about **5.3 kW** to spare, and build the other four machines.
4. **Join them with the pipe of each gas**: the urea works makes about 10 kg of urea a day.
5. For a launch silo, **research rocket propellants** and build a **kerosene still** and a **cryogenic air plant**.

**What bites**: a cold works takes about half a day to come to its best. For the night, set the kiln's fire to **banked** and the
urea works to **idling**: do not switch them off. Rain spoils quicklime and urea.

## Read this first (gotchas)

- **Needs D'thorga Framework.** With **D'thorga Farming** your fields use what it makes; without it, quicklime and urea are goods to sell.
- **Build the lime kiln first, and alone if you like.** It needs no electricity and little research. The other four machines only pay as a whole.
- **The urea works needs the kiln's gas**, and the kiln's blower needs electricity to draw it off. No burning kiln, no urea.
- **A cold works takes about half a day to come to its best.** For the night, set the kiln's fire to **banked** and the urea works to **idling**. Do not switch them off.
- **The hydrogen cell sets the pace.** A second kiln, separator or converter gains nothing until the cell has its **second stack**.
- **Rain spoils quicklime and urea.** Store them under a roof.

## Burning lime

1. **Research lime burning** (D'thorga tab, after stonecutting).
2. **Build a lime kiln**: Architect > D'thorga > Chemistry. 200 blocks of any stone and 80 steel.
3. **Keep wood and limestone in a stockpile.** Haulers fill the kiln by themselves, with limestone chunks or blocks. **Marble** burns as well: switch it on in the kiln's window.
4. **Somebody lights it** (Basic work) once it has wood. After some hours the shaft is hot enough, and lime comes out and is hauled away.

At full fire it burns some **20 logs and a chunk and a quarter of limestone a day, for about 15 kg of quicklime**. About 10 kg sweetens
a hundred sour squares: see [Caring for the soil](farming.md#caring-for-the-soil). **Indoors it warms its room** a little less than an electric heater does.

## Making fertiliser

**Research nitrogen fixing** (after lime burning and microelectronics), and have about **5.3 kW** to spare. Then build the other four and join them with the **pipe of each gas**:

```mermaid
flowchart LR
  W[Water] --> H[Hydrogen cell]
  A[Air] --> S[Air separator]
  L[Limestone and wood] --> K[Lime kiln]
  H -->|hydrogen| C[Ammonia converter]
  S -->|nitrogen| C
  C -->|ammonia| U[Urea works]
  K -->|carbon dioxide| U
  K --> Q[Quicklime]
  U --> P[Urea]
```

<!-- generated: table chemistry-machines -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Costs column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Machine | Takes | Gives | Costs |
| --- | --- | --- | --- |
| **Hydrogen cell** | Water, and most of the electricity | Hydrogen; its oxygen goes into the air | 160 steel, 5 components |
| **Air separator** | Air | Nitrogen, with a little argon | 140 steel, 4 components |
| **Ammonia converter** | Hydrogen and nitrogen | Ammonia | 280 steel, 8 components |
| **Urea works** | Ammonia, and the kiln's carbon dioxide | **Urea**, about 10 kg a day | 260 steel, 7 components |
<!-- end generated -->

**20 kg of urea feeds a thousand squares of rice**: one works feeds several large fields, with some to sell.

**With Dubs Bad Hygiene, the hydrogen cell must be on your plumbing**, with a water tower. Without it, the cell has a shallow well of its own.

Laying the pipes:

- **Every gas has its own pipe**: hydrogen, nitrogen, carbon dioxide, ammonia, bottled gas, town gas, furnace gas and [chlorine](salt-and-chlorine.md). Each has one button in the Chemistry tab, which opens to its
  pipe, its pipe under the floor and its valve.
- **A pipe beside a machine, on any side, joins it.** With the machine selected, its pipe is drawn under it.
- **A pipe joins only its own gas's pipes and machines**, so pipes of different gases can run side by side or cross on one cell.
- **A run passes through a machine**, from any side to any other, for each gas, liquid or heat main the machine makes, keeps or uses. Silos in a
  row fill from one pipe, with a pipe between each and the next, and machines side by side pass it on with no pipe at all.
- **To keep two runs apart, leave a gap or shut a valve that is the only way between them.** The heated asphalt pipe alone never
  passes through a machine.
- **Build a machine over a pipe it uses and it takes that pipe up**, and gives back the steel. A pipe of another kind passes under
  it untouched. You can't lay a pipe under a machine that already has its own.
- **Place a valve over a laid pipe of its gas to set it in**, or place pipe under the floor over a pipe to sink it: a builder takes the old piece up first.
- **Pipe goes under walls and doors.** **Pipe under the floor** is hidden, and shows while you are placing pipes
  or machines, or using **Deconstruct pipes** in the Chemistry tab.
- **A pipe holds nothing**, so breaking one lets nothing out.
- **Pipes laid before Chemistry 0.24.0 turn into the pipe of what they carried**, or, if that was nothing or two gases, into their steel.

### A gas holder and a valve

- **A gas holder** keeps one gas for later: about three days of one cell's hydrogen. It fills while the machine that uses the gas
  rests, so that machine can go on while the other is mended.
- **While empty it joins the first gas's pipe beside it that has something to give**, and then keeps to the gas it holds until it is
  empty or you press **Let the gas out**. Its pane names the pipes beside it that it stands apart from.
- **A valve**, one for each gas, has a lever somebody goes and turns. Shut, it parts the pipe in two, and keeps a store for later.

## Borate ore

**Dark rock with honey-coloured crystals, in the hills or deep down, about as rare as jade.** It holds boron. Mine it by hand or with the
[excavator](excavator.md), or find a deep lump with a [survey truck](ore-trucks.md#datum-survey-truck) or the ground scanner and bring it up
with a deep drill or the drill rig.

- **A map you already had when it was added has none in its hills.** New maps may, and deep ground is worth a scan anywhere.
- **Many hills have none.** A caravan's or a flight's ground survey names it when a tile has some.
- **Chemical traders buy and sell it**: bulk goods caravans and ships, and our medical and parts merchants.

### The leaching tank

**Turns borate ore into boric acid, worth about twice as much a kilogram.** Nothing takes the acid yet, so it is a good to sell.

1. **Research boron refining** (after nitrogen fixing) and build a **leaching tank**.
2. **Lay a carbon dioxide pipe** to it from a burning lime kiln, whose blower needs electricity.
3. **Keep borate ore in a stockpile.** Haulers fill its hopper, and a batch begins by itself.

**It works a batch at a time, about half a day for each**: 15 ore gives about 13 boric acid, and limestone blocks the kiln can burn again.
The window shows the steps in a row, with the one under way filled as far as it has come:

| Step | What happens |
| --- | --- |
| **Charge** | Ore and water go in and are warmed to 65 °C. It draws most of its power here, about 3 kW |
| **Leach** | Carbon dioxide is pressed in until the ore is spent |
| **Filter** | The limestone is filtered out while the tank is hot |
| **Cool** | The gas is let go, and the acid comes out of the water as crystals |
| **Draw off** | The acid goes to its bin, for haulers |

- **When it stands still, its window says what it waits for**: ore, water, carbon dioxide, or somebody to empty a bin.
- **One kiln at full fire feeds about two batches a day.** The urea works draws on the same gas, so with both, burn a second kiln or keep a gas holder.
- **Off holds a batch where it stands, and so does a power cut.** Nothing is lost. **Last batch** finishes the one under way and begins no other.
- **Its filter cloths want changing after about two weeks of batches**, whole, for 20 cloth. Clogged, they leave limestone in the tank.
- **With Dubs Bad Hygiene it must be on your plumbing.** It keeps its water from batch to batch and uses little.

## Rocket propellants

**Research rocket propellants** (after nitrogen fixing). Two machines make what the Radio's launch silo burns:

| Machine | Takes | Gives | Power | Costs |
| --- | --- | --- | --- | --- |
| **Kerosene still** | Chemfuel | **Rocket kerosene**, about 21 kg a day; the light and heavy cuts back as chemfuel, about 116 kg a day | About 1.9 kW | 160 steel, 3 components |
| **Cryogenic air plant** | Air | **Liquid oxygen**, about 31 kg a day; nitrogen to its pipe | About 4.2 kW | 280 steel, 8 components |

- **With D'thorga Signals and Society, the launch silo needs propellant**: 40 kg of rocket kerosene and 100 kg of liquid oxygen for
  each launch, as 40 flasks of kerosene and 100 of oxygen (a flask is 1 kg). Without this mod it needs none.
- **Colonists fill the silo's two tanks by themselves**, and the silo says which is short. One still and one air plant fill them in about three days. A
  liquid pipe from a fuel tank, and one from a cold sphere, refill it after every launch.
- **Haulers bring chemfuel to the still** and carry the flasks and the chemfuel away. About 140 kg a day goes in, and most comes back out.
- **The air plant takes some hours to grow cold**, and its first oxygen comes after that. Its nitrogen has a little oxygen in it.
- **Liquid oxygen boils away in its flasks**, 1.5 % a day. Make it near the time it is needed; in the silo's tank it keeps.
- **Unload fuel** on the silo has haulers carry both propellants out in flasks. While it is on, nothing fills the silo and it does not launch. The
  satellite stays inside: it has its own button.

### Keeping fuel in bulk

Two tanks, also under rocket propellants, keep the flasks off the stockpile floor. Neither takes power.

| Tank | Keeps | Size | Costs |
| --- | --- | --- | --- |
| **Fuel tank** | About 8,000 kg of rocket kerosene, or about 7,000 kg of chemfuel | 4 by 4 | 400 steel, 2 components |
| **Cold sphere** | About 8,000 kg of liquid oxygen, losing 0.2 % a day, or about 4,260 kg of ammonia, losing 0.014 %, or about 10,280 kg of chlorine, losing 0.028 % | 4 by 4 | 450 steel, 4 components |

- **A tank holds one thing at a time**, until it is empty: a fuel tank of kerosene takes no chemfuel.
- **Choose what it takes with the switches in its window**, one for each good beside **Keep by levels**. Haulers bring, and pipes send, only what is lit.
  With every switch lit, it takes whichever comes first.
- **Haulers keep it by three levels in its window.** It starts at fill to the top, keep nothing and leave out 25, so a new tank pulls
  its goods off the floor at once. Switch **Keep by levels** off to have haulers leave it alone.

| Level | What haulers do |
| --- | --- |
| **Fill to** | They bring goods in until it is this full |
| **Keep at least** | They never take it below this |
| **Leave out** | How many they leave about the colony for generators, refuelling and the silo. They bring in only what is beyond it, and take more out of the tank when fewer are left |

- **Empty out** (its button) has haulers carry everything out, whatever its levels, to a stockpile or onto the ground beside it. Nothing comes in
  meanwhile. Once empty, the button switches itself off and the tank takes any of its goods again: **this is how to switch a tank from one fuel to
  another.** One hauler works at its hatch at a time, so a full tank takes a while.

### Storing ammonia or chlorine in a cold sphere

1. **Choose under Keep for in its window**: **oxygen** (as every sphere starts), **ammonia** or **chlorine**.
2. **Lay its pipe** to the sphere: ammonia from the converter and on to the urea works, or chlorine from a
   [cell hall](salt-and-chlorine.md). Both come and go by pipe alone.

- **Ammonia keeps the urea works full**, however little is in the sphere, but never goes below its **Keep at least**. A gas holder keeps only
  25 kg of ammonia; the sphere keeps about 4,260 kg.
- **To change a sphere that is not empty**, press the other choice. It takes nothing more, and goes on giving what it holds to its pipe.
  **Empty out** has haulers carry oxygen away.
- **Let the gas out sends either to the open air at once: clear people away first.** A gas holder's ammonia is the
  same, in a smaller puff.

### The liquid pipe

- **Each liquid has its own pipe** (rocket propellants; 3 steel, or 4 under the floor): a **rocket kerosene pipe** from the kerosene
  still's blue drum and the crude column, a **chemfuel pipe** from the still's red drum, a **liquid oxygen pipe** from the cryogenic
  air plant, and a **heavy cut pipe**, which no machine fills yet, into a fuel tank or a cold sphere. [Brine and caustic liquor](salt-and-chlorine.md) have theirs. One against any side of a tank or a machine joins it.
  Each liquid has a **valve** too.
- **Pipes of different goods never join**, so they may run side by side or cross on one cell. Asphalt goes along a heated pipe of
  its own (below), and bottled gas along the bottled gas pipe.
- **A tank joins one liquid's pipe**: the liquid it holds, or, while empty, the first pipe beside it with something to give. Its pane
  names the pipes beside it that it stands apart from. A tank beside a pipe of something it cannot keep does not join it.
- **A tank takes only the liquids lit in its window from its pipes too**, and says so: "Takes no chemfuel from its pipe".
- **A drum sends only its own liquid**: any other cut in the still's kerosene drum stays there.
- **A tank feeds the launch silo by pipe.** Lay a rocket kerosene pipe and a liquid oxygen pipe against the silo, on any side. A tank
  on the pipe fills the silo's own tank to full after every launch, however little it holds, but never goes below its **Keep at
  least**. **One pipe fills a row of silos.** Several tanks on one pipe give at once, each by what it can spare above its level.
- **A tank holding chemfuel never fuels a launch**: on a rocket kerosene pipe it gives nothing, and says so.
- **A fuel truck parked against a chemfuel pipe fills from it, or empties into it** (with D'thorga Vehicles: the fuel bowser, or a
  bulk tanker set to chemfuel). Park it with its engine off at the pipe's end, beside it or over it, and set its tank to fill or
  empty. It never draws the fuel tanks below their **Keep at least**. A truck set to another load ignores the pipe; beside a pipe of another liquid it moves
  nothing and says what that pipe carries.

### Leaks, fire and bursting

Tanks always leak and burn when they are badly hit, as a chemfuel stockpile burns; there is no setting.

- **Build the tank farm in the home area, apart from the colony and spaced out**, so one burst does not reach the next tank.
  Colonists repair damaged buildings in the home area.
- **Below half its hit points a tank leaks** until it is repaired, faster the fuller it is and the worse it is holed. Its inspect text says how fast, and
  the **Tank leaking** alert names it.
- **Aboard a gravship**, a ramming damages a full tank, and a hard hit trips a running works: [what to do](generator-hall.md#aboard-a-gravship).
- **You can see a holed tank or silo**: its shell shows tears, bullet holes and soot.
- **Ammonia and chlorine poison the air. Gas masks help; walls and shut doors stop them.** Build such a sphere away from bedrooms, and clear
  people off before mending. With D'thorga Medical it also burns eyes, lungs and skin.

| Tank | Holed below half its hit points | Destroyed |
| --- | --- | --- |
| **Fuel tank** | Full and at a quarter of its hit points, it loses about 40 kg of fuel an hour. The leak lies beside it as fuel puddles, which can catch fire | It bursts into flame, wider the more it held: about 9 cells round full, 4.5 at 1,000 kg |
| **Cold sphere** of oxygen | It vents fast, about 1,000 kg an hour full and at a quarter of its hit points, and **fires near it burn fiercer** while it does. It never burns by itself | It lets all its oxygen go at once, and any fire near it flares up |
| **Cold sphere** of ammonia or chlorine | It vents as fast, and feeds no fire. It lets out tox gas until it is repaired: near full and badly holed, a cloud about 8 or 9 cells round | It lets it all go at once, and a full one fills a wide stretch of the map |

These are gameplay figures. A real tank's leak also depends on where it is holed, which is not counted.

### The bulk silo

**Research lime burning.** A tall silo, 3 by 3, of 250 steel, that keeps one dry good at a time and takes no power. It keeps the
same three levels as the tanks.

- **It takes quicklime, urea, and limestone or marble as blocks or chunks**: about 8,000 kg of stone, about 4,500 kg of quicklime or
  4,800 kg of urea.
- **What goes in as blocks comes out as blocks**, and chunks as chunks: it is for the first good that comes until it is empty.
- **Nothing in it goes off.**
- **It feeds the lime kiln**: when the colony has fewer of its good about than **Leave out**, haulers take more out, and carry them
  straight to a lime kiln that wants them.
- **Holed below half its hit points, it spills its goods as dust** round its foot, as fast however full it is, about 20 kg an hour at a
  quarter of its hit points. The dust never catches, and the rain washes it away.

### The stockyard

**Research stonecutting.** A concrete floor, 8 by 16, under open sky, for 200 cement and 50 steel. It keeps a hundred tonnes of stone chunks and
borate ore in great heaps, and with D'thorga Industry brown coal, briquettes and char.

- **Loose stone is not hauled by itself.** Press **Bring loose stone** in its **Heap** tab: it marks the nearest hundred for your haulers. Raise the yard's
  priority if another store gets them instead.
- **It starts with stone chunks only.** Tick ore or coal in its storage settings to have them brought.
- **Everything comes and goes at the loading end**, the marked strip along its back. A few stacks of each good lie ready there; the rest is on the heap. **Ready** in the
  tab says how many.
- **Only what lies ready counts as in store**, for benches, traders, caravans and the list of goods. To sell from the heap, choose a higher
  **Ready**, or **Empty out**.
- **Four bays, one for each good**, and each kind of stone is a good. To free a bay, untick its good in the storage settings: it is put out, so give it another store.
- **More than 10 tonnes of brown coal warms by itself**, over about 40 days in mild weather and sooner in heat. **Builders turn it**, and an alert says when nobody has. Left
  longer it smoulders, with smoke, dull red embers and a quiet crackle on the heap: a twentieth burns away each day until it is turned. It does not spread.
- **It cannot be taken down while anything lies on it.** Press **Empty out** first.
- **A truck can tip its load there** (with D'thorga Vehicles): it backs up to the loading end.

### The heated asphalt tank (with Rimefeller)

**Research crude distillation.** A lagged tank, 4 by 4, of 420 steel and 3 components, for the crude column's asphalt. It is filled
and emptied by haulers, by its levels, and by a heated asphalt pipe laid against any side of it.

- **It holds about 8,000 kg of asphalt, kept at 150 °C by a heater** of about 2 kW. Once hot it draws about 1.6 kW to stay hot, a
  little more in winter.
- **Asphalt runs only while it is hot.** Below 100 °C nothing can be drawn off, by its levels or by hand, until it is warm again.
- **Without power it cools over days**: about nine days from 150 to 100 °C when full, sooner when less full or in the cold. Its inspect
  text says how long until it sets.
- **Warming takes days too**: about twelve days to bring a full tank from cold to 100 °C. D'thorga Framework's setting **Heaters in
  heated tanks and pipes** makes the heater twice, three or five times as strong: at five times (10 kW) a full tank warms in about two days, and
  once hot it still draws only about 1.6 kW.
- **Blocks brought in cold take their share of its heat**, so filling it fast cools it. Fill it as the column makes asphalt, rather
  than all at once from a stockpile.
- **The heat it loses warms the room it stands in**, about as much as one of the game's heaters while it is held hot. Outdoors it
  warms nothing. Keep it out of a freezer.
- **Holed below half its hit points, it leaks slowly while it is hot**, about 8 kg an hour full at a quarter of its hit points. The
  spill sets hard, is slow to scrape up, and burns only once a fire reaches it. A cold tank does not leak.

These are gameplay figures. A real asphalt tank's heater is many times bigger, so it warms in hours rather than days.

### The heated asphalt pipe (with Rimefeller)

**Research crude distillation.** A lagged pipe with a heating cable along it (4 steel a length, or 5 under the floor). It carries
**asphalt** from the crude column's black drum into a heated asphalt tank, and between tanks.

- **Lay it from the crude column to the tank**, against any side of each.
  It never joins a pipe of anything else, so it can cross them.
- **A new line is cold.** It must warm before asphalt runs: about ten hours from 20 °C. A length added to a warm line is cold too, and
  holds up the whole line until it has warmed.
- **It takes a little power for each length**: about 60 W while it warms and about 45 W once warm, shared between the column and tanks it joins. A line of 20
  lengths draws about 0.9 kW once warm.
- **A working crude column warms it for free first.** The line takes up some of the heat the column loses (about 1.5 kW while it
  works, enough for about 30 lengths), and its cable draws only what that leaves. So a line from a working column usually draws no
  power, and after a power cut it keeps warm for a while as the column cools. A tank gives the line no spare heat.
- **Without power it sets solid**: in about eight hours from warm at 20 °C outside, sooner in the cold. A message says so, and
  nothing runs along it. **Power it again and it clears by itself** once warm.
- **The heat a line loses warms the rooms it runs through**, under the floor too: about 45 W a length once warm, so about 36 lengths
  warm a room as much as one of the game's heaters. Outdoors it warms nothing. Lay it round a freezer, not through it.
- **A line holds asphalt**, about 2 kg a length, so a long new one takes a few hours of the column's asphalt before any reaches the far end. When it sets, the
  asphalt stays in it.
- **Asphalt piped in comes at the line's heat**, so a tank fed by pipe stays hot, unlike one filled with cold blocks.
- **A cold tank gives nothing to its pipe**; it still takes what the column sends.
- **Broken while it runs, a length spills** what it holds as a patch of spilt asphalt. **Taken up by a builder, or broken once set**, it
  gives back two asphalt blocks.
- **The setting Heaters in heated tanks and pipes** makes its cable stronger too, up to five times, so a cold line warms sooner.
- **Its inspect text** says whether it runs, how long until it sets or runs again, what it draws and how much more asphalt it takes.

These are gameplay figures for a lagged line with a heating cable, as real asphalt lines have.

### The crude column (with Rimefeller)

**Research crude distillation** (after rocket propellants and Rimefeller's chemfuel refining). **The crude column needs Rimefeller**,
and stands on its oil pipeline: lay a pipe to any part of it. It leaves **Rimefeller's own refinery untouched**: build either, or
both on one pipeline.

| Takes | Gives | Power | Size | Costs |
| --- | --- | --- | --- | --- |
| At full firing, about 405 units of crude a day, from the pipeline | About 188 units of chemfuel a day back into the pipeline; 28 kg of **rocket kerosene**; 139 blocks of **asphalt**; 6.5 kg of **bottled gas** | About 5 kW | 6 by 4 | 450 steel, 10 components |

- **Chemfuel goes back into the pipeline**, to Rimefeller's tanks. With no tank to take it, haulers carry it out as chemfuel.
- **Rimefeller's own refinery makes more chemfuel from the same crude** (about 202 units from 405, at its default 2 to 1). The column
  gives a little less chemfuel and the rest as kerosene, asphalt and gas.
- **Asphalt burns in the wood-fired generator**, a block for a log, and sells. Haulers carry it out by forties.
- **A generator hall burns asphalt too**: a kilogram does about what 1.2 units of chemfuel do, so the large hall at full load takes about 36 kg a day. Carry
  blocks to it, or **lay a heated asphalt pipe against any side of it** from a hot asphalt tank. A column at full firing keeps nearly four large halls running.
- **Bottled gas goes out into a bottled gas pipe** laid against any side of it, and a gas holder keeps it. The [works boiler](#the-works-boiler)
  burns it. **With no pipe, the column flares it** and goes on working.
- **Set its firing in its window**: off, half, full, one and a half or double. Each step up works more crude through it for more
  power. **Half saves power, but makes only a quarter of the kerosene.**
- **Triple needs the taller column**, an upgrade of 220 steel and 3 components; its button stays grey until then. Taken off again, a
  column at triple steps back to double.

| Firing | Rocket kerosene a day | Asphalt a day | Power |
| --- | --- | --- | --- |
| Double | About 72 kg | 279 blocks | About 10 kW |
| Triple | About 100 kg | 418 blocks | About 12.5 kW |

## Heat mains

**Pipes that carry heat from a machine that has too much to one that wants some.** Research **heat mains** (after lime burning and machining).

| Main | Heat | What gives | What takes |
| --- | --- | --- | --- |
| **High steam** | 250 °C | The **works boiler**, up to about 20 kW, or a **boiler house**, up to 80; a hot **ammonia converter**, about 0.6 kW | Let-down valves; the **turbine house** |
| **Low steam** | 130 °C | A hot **crude column**, about 1.5 kW less what its asphalt pipe takes; a let-down valve; a **turbine house** set to low steam | The **heated asphalt tank and pipe** |
| **Warm water** | 60 °C | A let-down valve; a **turbine house** set to warm water | **Radiators**; the **cooling tower**, last of all |

- **Lay each as you lay a gas pipe** (3 steel, or 4 under the floor), against any side of a machine. Each has its own valve, and none joins another.
- **It holds nothing**, so breaking one lets nothing out. Each length loses a little heat, most from high steam: keep the runs short.
- **A let-down valve** (10 steel, 1 component) steps heat down between the mains laid up to it, with no power and nobody to turn it. **Heat never goes
  up**, and without a valve no main gives to another.
- **A radiator** (25 steel) warms its room to the temperature you set, without power, and takes only what the room needs. At its best it warms as an electric
  heater does, for about 0.54 kW. **The room gets about three times the heat it takes**: a kindness of the game, not physics.
- **The heated asphalt tank** takes low steam from a pipe against any side. **The heated asphalt pipe** takes it where a low steam pipe lies on the same
  ground, if only for one length. Their own heaters then draw only what the steam leaves short.
- **Steam holds asphalt at 110 °C, not 150, and a power cut stops the boiler and the column too.** A full tank then sets in about two days, not nine, and
  a line in about two hours, not eight.
- **What a main takes does not warm the machine's room.** The machine itself works as before.

**When there is too little for all**, choose who is served **first**, **alike** or **last**: under **Served** in a machine's window, or on a radiator.
Waste heat is used first, and the boiler makes up the rest.

### The works boiler

**4 by 3, of 120 stone blocks, 100 steel and four parts** from the machining table: a boiler drum, fire tubes, a boiler burner and a feed pump.

1. **Lay a high steam pipe** against it, and give it electricity for its pump. It has a shallow well; with Dubs Bad Hygiene it must be on your plumbing.
2. **Choose its fuel** in its window: wood, charcoal, chemfuel, tallow, wood tar or methanol, with D'thorga Industry coal, or [town gas](fuel-and-water-lines.md#the-gas-line) by pipe, or with Rimefeller asphalt or bottled gas by pipe. Haulers bring only what you chose.
3. **Somebody lights it.** In about three hours it gives high steam. It must be lit again after a change of fuel.

- **It burns only what is asked of it.** Giving all it can, that is about 87 logs, 58 chemfuel, 97 briquettes, 72 char, 290 brown coal or 64 kg of town gas
  a day.
- **While nobody asks, its fire is your choice**: **banked** burns about 3 logs a day and needs up to an hour to give steam again; **steam up** burns about
  26 and gives it at once; **out** cools it for mending.
- **Without water or electricity it gives no steam.** It cannot burst.

### Electricity from steam

Research **steam power** (after heat mains) for three buildings.

| Building | What it does | Mind |
| --- | --- | --- |
| **Boiler house**, 8 by 6 | Four works boilers under one chimney: up to 80 kW of high steam, for four of each boiler part | Flat out it burns four times as much, some 350 logs a day. Coal, or a fuel by pipe, suits it better |
| **Turbine house**, 8 by 5 | Makes electricity from high steam, and gives the rest on. It takes up to 100 kW | It runs on steam, not on what your grid wants |
| **Cooling tower**, 9 by 9 | Gives the sky what is left on the warm water pipe | Open sky above it, and up to 3,000 kg of water a day |

- **Choose the turbine's outlet in its window.** **Low steam** makes 18% of the heat electricity, and what it gives on still serves the works. **Warm water**
  makes 30%, but only radiators and a cooling tower can use it. A boiler house behind it gives about 14 kW or 24 kW.
- **Somebody must take what the turbine leaves**, or it warms up and stops. Set to warm water, it wants a cooling tower in summer.
- **It is served last**, so machines get their steam first. It keeps the boilers burning for as long as it runs: set its outlet to **stopped** to save fuel.
- **Cold, it warms through first**: an hour or two behind a boiler house, five or six behind one works boiler.
- **Its four parts** (rotor, casing, generator, governor) come from the machining table, or from traders who sell vehicle parts.
- **A cooling tower takes only what nobody else wants**, and no fire is ever burned for it. It sheds about 75 kW on a mild day, 40 at 40 °C. **Dry, it
  sheds nothing**, and the machines' alert says so. It needs no electricity. **Shut** it in winter to keep the heat in the works.
- **Its white plume is seen from far**, as smoke is.

## Fouling and the turnaround

**Five machines foul as they work**, by what passes through them and never while they stand. A **turnaround** is a planned stop that cleans one and makes every part as new.

| Machine | What builds up | Hands | Takes, beside its parts |
| --- | --- | --- | --- |
| **Crude column** | Coke in its furnace tubes, by the crude it takes in | Up to 6 builders (Construction 6), a little over a day | 25 steel, 1 component |
| **Works boiler** | Scale on its fire tubes, by the steam it gives | Up to 4 builders (Construction 5), about two days | 20 steel |
| **Boiler house** | The same, in four | Up to 8 builders (Construction 5), about three days | 80 steel |
| **[Rotary kiln](kiln-and-charcoal.md#relining)** | Worn brick, by the stone it takes | Up to 6 builders (Construction 6), about three days | 40 steel |
| **[Blast furnace](blast-furnace-and-steel.md#its-campaign)** | Worn brick, over about four years of blast | Up to 8 builders (Construction 7), about five days | 120 steel |

| Fouled | When | What it does |
| --- | --- | --- |
| **Half** | After about two years at full work, or **one with the column fired at double** | **The turnaround is due.** It makes about 15% less, and needs about 10% more heat for the same |
| **Full** | After twice as long | It makes about 30% less, and needs about 20% more heat. **Its tubes fail**, and it stands until they are mended |

1. **Plan it in the machine's window**: now, in 5 or 15 days, or **after the harvest**. It says first what that costs in goods and lost output.
2. **Haulers bring its goods beforehand.** On its day, once all is there, it is shut and cools below 60 °C.
3. **Builders open it, clean it, mend it and close it.** Its parts take about six tenths of what mending each alone would. Light the boiler again.

- **A letter comes 15 days before the tubes fail.** Mended alone, they fail again before long: only a turnaround cleans them.
- **Call it off** closes the machine as it was. With **Parts of working machines wear** switched off, nothing builds up.

## Looking inside

Select a machine and press **Look inside**.

![The ammonia converter cut open and at work: its compressor, the hot iron, the cold coil with ammonia dripping off it, and the figures beside each part](images/chemistry-converter-inside.png)

- **The picture** is worked out from the machine as it is now: what glows is hot, what drips is being made, and arrows show what flows.
- **Readings**: click one for its last two days. A coloured word beside it says when it is not as it should be.
- **Parts**: each has a **Mend** button, with what mending it takes in its tooltip.
- **Goods**: what haulers bring and take, each with a switch.
- **Book**: what came in, what went out, the power and heat, and how the time went, for this quadrum, the last one or the last year. **Read it when a
  machine makes less than you hoped**: "Full, 40%" wants a haul or a bigger tank, "No power, 40%" wants batteries. A machine you had before the book
  starts one now, and says since when.
- **Porthole**: the molecules. A few dozen stand for them all, in their true shares, and move faster the hotter it is. Each ring is
  a reaction: **orange gives heat, blue takes it**.

### The whole works on one sheet

**Press The works at the top of any machine's window.** It draws every machine and tank joined to that one, by pipe or by goods your people carry
between them. North is up, as in your yard.

- **Read the top line first.** It says what holds the works back: "The ammonia converter waits for hydrogen: the hydrogen cell has been without
  power for 6 hours."
- **Each box** says what its machine is doing, for how long, and what it gave in a day. **Click it to go there**; Open shows its own window.
- **Each line** is one good, with a day's amount in kilograms or moles. A dashed line is carried by hand. Point at one to see its two ends.
- After you load a save, the amounts are worked out from the hours since.

### A control desk

**A desktop computer can watch and run a whole works** (with Signals and Society). Give it a network card, and lay **data cable from it to any one
machine**. It then reaches every machine and tank joined to that one by pipes. Select the computer and press **Control desk**.

- **A researcher looks in every six hours** while the works runs, for half an hour. They name what is on its way to trouble, two hours ahead, and
  half an hour more for each level of Intellectual. An alert keeps those until they turn back. Nobody at the desk stops nothing.
- **Stop the works** and **Start the works** show their order first: feeds first and hot machines last, an hour apart. The kiln and the boiler are
  banked and the urea works idles, so nothing goes cold. A start puts each machine back as it was.
- **The order goes on by itself, but the computer needs its power and its cable until it is done.** Cut off, it waits.
- To let computers only watch, switch off **Computers start and stop machines** in D'thorga Framework's settings.

### The choices that matter

| Machine | Choice | What it costs you |
| --- | --- | --- |
| **Lime kiln** | Fire: out, **banked**, full | Each lighting from cold cracks the firebrick a little. Banked keeps it warm for half the wood |
| **Hydrogen cell** | Current: off, **half**, full | Half makes half, for a little less power a kilogram. Good for a night on batteries |
| **Ammonia converter** | Bed heat: 400 to 550 °C | Hotter is quicker, turns less of the gas, and kills the iron, fast above 500. **450 is a good place to stay** |
| | Purge: shut, **a little**, wide | Shut, argon gathers until it crowds out the rest. Wide, good gas is lost |
| **Urea works** | Off, **idling**, on | Idling keeps the pans hot |
| **Leaching tank** | Off, last batch, **on** | Off holds a batch half done |

**Its smoke may be seen.** Towns within about 30 km, and parties on the road, learn that a works runs here. A machine says from how far.
A banked or idling one shows less, rain and fog hide it, and it never brings a raid by itself.

**Raiders may want a great works.** If they are near enough to make out three large machines or more in the open, worth 2,000 silver
together, a raid of theirs may name it as what they come for. Roofs hide machines from them. A kiln alone draws nobody.

### What to do when it makes less

| What you see | Why | What to do |
| --- | --- | --- |
| **Argon crowding the bed** (converter) | The purge has been shut | Set it to a little. It takes days to clear |
| **Oxygen in the nitrogen** (separator), **blocking the iron** (converter) | The separator's charcoal sieve is worn | Mend the sieve, **at the separator**, not the converter. The iron then recovers |
| **Near boiling** (cell) | Its lye cooler is worn | Mend it |
| **Too cool to burn lime** (kiln) | Little wood, a banked fire, or a worn grate | Wood first |
| **Fouled** (crude column, works boiler) | Coke or scale in its tubes | Plan its [turnaround](#fouling-and-the-turnaround) |
| Less in hot weather | The converter's cold side cannot drain its ammonia so well | The refrigerator cures it |
| **Badly adjusted** | Nobody has seen to it for days | See below |

### When your batteries run low

**The hydrogen cell, air plant, still, urea works and crude column turn themselves down before your batteries are flat.** At 40% charge they go to half (the
urea works to idle), at 25% they go off, and they come back by themselves as the batteries charge.

- **Your own setting stays chosen.** An amber edge marks the one the machine works at now.
- **To keep one running to the last**, switch off **Turn down on low batteries** beside its setting. Your lights may then go out sooner.
- **Batteries that are charging never turn a machine down**, however low they are.

## Who does what

| Work | Who | When |
| --- | --- | --- |
| **Bringing and taking goods** | Haulers | By themselves |
| **Lighting the fire** | Basic work | When it is out, has wood, and is not set to out |
| **Mending parts** | Construction, at the level each part asks | By themselves below half health. Choose another level, or **when told**, in the window |
| **Seeing to the machine** | Research | By themselves once its **adjustment** has drifted to 70%, about every day and a half of work |

- **Seeing to a machine takes no materials, only a head for it.** From Intellectual 10 somebody sets it perfectly, and a beginner
  comes three quarters of the way. Left alone for days, a machine makes a tenth to a fifth less, or wants that much more wood or power.
- **Keep set**, in its window: switch it off to send people only by hand, by right-clicking the machine.
- **An alert, Machine needs seeing to**, names a machine that will not come right by itself.
- **The hottest parts are mended only once they are cold**: the kiln's grate and firebrick, the cell's plates, the converter's seals
  and iron, the urea works' let-down valve. Put the machine out, let builders do all of it in one go, and light it again.
- **Mending takes the share that is worn**, so mending early is never dearer by much. The converter's **iron**, the separator's
  **sieve** and the leaching tank's **cloths** are changed whole; the old iron gives three quarters of its steel back.
- **A blow to a machine lands on one of its parts**, so a raid can stop a works without destroying it.
- **Parts wear, and a machine's adjustment drifts.** To play without either, switch off **Parts of working machines wear** (Options >
  Mod settings > D'thorga Framework > Machines and power).

## Upgrades

**See every one, with pictures, in [the catalogue](chemistry-upgrades.md).** This table says when each is worth it.

| Upgrade | Worth it when | What it gives |
| --- | --- | --- |
| **Firebrick coat** (kiln) | Always | A third less wood for the same lime |
| **Flue heater** (kiln) | Always | Half the wood; with the coat, little over a third |
| **Oil burner** (kiln; with Rimefeller) | With a heated asphalt line to the kiln | Fires it on asphalt, about 11 kg a day, with no wood or beside it |
| **Second cell stack** (cell) | **First of the rest**, with 2.4 kW more to give | Twice the hydrogen |
| **Cold separator refrigerator** (converter) | Once there is hydrogen to spare, or in a hot country | A third more ammonia |
| **Longer iron bed** (converter) | Once there is hydrogen to spare | A seventh more |
| **Gas recovery pack** (converter) | With the purge wide and one cell | A fifth more; little otherwise |
| **Evaporator**, **brine bore** | With a [cell hall](salt-and-chlorine.md) | Drums of caustic soda; salt from the ground |

The kiln's three need lime burning; the others need **works refinement**. **The oil burner takes asphalt only once fitted**: lay a heated
asphalt pipe against any side of the kiln, and light it when asked.

## Honest exaggerations

The sums are real; what you see is helped a little.

- Iron at 450 °C does not glow to the eye, and ours does.
- One tower's turn at the separator takes a minute, and ours nine seconds.
- A hydrogen leak, and the small ammonia leak at a worn converter, harm nobody; ammonia from a holed tank does.
- The crude column's furnace is electric, and a real one burns some of its own gas and oil.
- A block of asphalt holds several logs' worth of heat, and burns as one.
- **Coal keeps in a stockyard**, though it would crumble lying in the rain. No fire from outside lights a heap, and briquettes and char never warm.

Where each figure comes from is in [the design record](../development/archive/building-systems.md#where-the-figures-come-from).

## Different from vanilla

| With RimWorld | Here |
| --- | --- |
| A machine works as soon as it has power | A cold works takes about half a day to come to its best, so bank it or idle it for the night |
| One bench makes a thing from start to end | Several machines share the work, joined by a pipe for each gas and liquid |
| Goods left in the rain spoil slowly | Rain ruins quicklime and urea quickly |

<!-- guide covers: PhobosBorateOre, PhobosMineableBorate at borate-ore -->
<!-- guide covers: PhobosChemistry_LeachingTank, PhobosBoricAcid, PhobosResearch_BoronRefining at the-leaching-tank -->
<!-- guide covers: window works at the-whole-works-on-one-sheet -->
<!-- guide covers: window works-desk at a-control-desk -->
<!-- guide covers: PhobosResearch_HeatMains, PhobosHeat_*, PhobosChemistry_Pipe*Steam*, PhobosChemistry_PipeWarmWater*, PhobosChemistry_ValveHighSteam, PhobosChemistry_ValveLowSteam, PhobosChemistry_ValveWarmWater, PhobosChemistry_LetDownValve, PhobosChemistry_Radiator at heat-mains -->
<!-- guide covers: PhobosChemistry_WorksBoiler, PhobosChemistry_BoilerDrum, PhobosChemistry_FireTubes, PhobosChemistry_BoilerBurner, PhobosChemistry_FeedPump at the-works-boiler -->
<!-- guide covers: PhobosResearch_SteamPower, PhobosChemistry_BoilerHouse, PhobosChemistry_TurbineHouse, PhobosChemistry_CoolingTower, PhobosChemistry_Turbine* at electricity-from-steam -->
<!-- guide covers: PhobosChemistry_Stockyard at the-stockyard -->
<!-- guide covers: PhobosChemistry_LimeKiln, PhobosQuicklime at burning-lime -->
<!-- guide covers: PhobosChemistry_HydrogenCell, PhobosChemistry_AirSeparator, PhobosChemistry_AmmoniaConverter, PhobosChemistry_UreaWorks, PhobosUrea, PhobosChemistry_GasPipe*, PhobosChemistry_PipeHydrogen*, PhobosChemistry_PipeNitrogen*, PhobosChemistry_PipeCarbonDioxide*, PhobosChemistry_PipeAmmonia* at making-fertiliser -->
<!-- guide covers: PhobosChemistry_GasHolder, PhobosChemistry_GasValve at a-gas-holder-and-a-valve -->
<!-- guide covers: PhobosChemistry_KeroseneStill, PhobosChemistry_CryogenicAirPlant, PhobosRocketKerosene, PhobosLiquidOxygen at rocket-propellants -->
<!-- guide covers: PhobosChemistry_FuelTank, PhobosChemistry_ColdSphere at keeping-fuel-in-bulk -->
<!-- guide covers: PhobosChemistry_LiquidPipe*, PhobosChemistry_PipeRocketKerosene*, PhobosChemistry_PipeLiquidOxygen*, PhobosChemistry_PipeChemfuel*, PhobosChemistry_PipeHeavyCut* at the-liquid-pipe -->
<!-- guide covers: PhobosChemistry_BulkSilo at the-bulk-silo -->
<!-- guide covers: PhobosChemistry_AsphaltTank at the-heated-asphalt-tank-with-rimefeller -->
<!-- guide covers: PhobosChemistry_HeatedPipe* at the-heated-asphalt-pipe-with-rimefeller -->
<!-- guide covers: PhobosChemistry_CrudeColumn, PhobosAsphalt, PhobosChemistry_PipeBottledGas* at the-crude-column-with-rimefeller -->
<!-- guide covers: PhobosChemistry_* -->
<!-- guide covers: PhobosResearch_RocketPropellants at rocket-propellants -->
<!-- guide covers: PhobosResearch_CrudeDistillation at the-crude-column-with-rimefeller -->
<!-- guide covers: PhobosResearch_LimeBurning at burning-lime -->
<!-- guide covers: PhobosResearch_NitrogenFixing at making-fertiliser -->
<!-- guide covers: PhobosResearch_WorksRefinement at upgrades -->

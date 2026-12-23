# Chemistry

**D'thorga Chemistry** adds a works that makes lime and fertiliser from stone, wood, water and air, and a rocket's propellants from chemfuel and air. Each machine is worked out from the real chemistry, and you can
look inside and watch. [Back to the guide](README.md).

![A small works yard at dusk: a worker feeding logs to a red brick kiln, steel cylinders and pipes, and a round cream gas holder](../../mods/PhobosChemistry/About/Preview.png)

![The six buildings seen from above: lime kiln, hydrogen cell, air separator, ammonia converter, urea works and gas holder](images/chemistry-machines.png)

## Read this first (gotchas)

- **Needs D'thorga Framework.** With **D'thorga Farming** your fields use what it makes; without it, quicklime and urea are goods to sell.
- **Build the lime kiln first, and alone if you like.** It needs no electricity and little research. The other four machines only pay as a whole.
- **The urea works needs the kiln's gas**, and the kiln's blower needs electricity to draw it off. No burning kiln, no urea.
- **A cold works takes about half a day to come to its best.** For the night, set the kiln's fire to **banked** and the urea works to **idling**. Do not switch them off.
- **The hydrogen cell sets the pace.** A second kiln, separator or converter gains nothing until the cell has its **second stack**.
- **Keep wood and limestone in a stockpile.** An alert, **Machine needs seeing to**, names a machine that will not come right by itself.
- **The hottest parts are mended only once they are cold**: the kiln's grate and firebrick, the cell's plates, the converter's seals and iron, the urea works' let-down valve.
  Put the machine out, let builders do all of it in one go, and light it again.
- **Parts wear, and a machine's adjustment drifts.** To play without either, switch off **Parts of working machines wear** (Options > Mod settings > D'thorga Framework >
  General).
- **With Dubs Bad Hygiene, the hydrogen cell must be on your plumbing**, with a water tower. Without it, the cell has a shallow well of its own.
- **Rain spoils quicklime and urea.** Store them under a roof.
- **With D'thorga Signals and Society, the launch silo needs propellant**: 40 kg of rocket kerosene and 100 kg of liquid oxygen for each launch. Without this mod it needs none. **A liquid pipe from a fuel tank, and one from a cold sphere, laid against any side of it, refill it after every launch.**
- **Liquid oxygen boils away in its flasks**, 1.5 % a day. Make it near the time it is needed; in the silo's tank it keeps.
- **The crude column needs Rimefeller.** It leaves **Rimefeller's own refinery untouched**: build either, or both on one pipeline.

## Burning lime

1. **Research lime burning** (D'thorga tab, after stonecutting).
2. **Build a lime kiln**: Architect > D'thorga > Chemistry. 200 blocks of any stone and 80 steel.
3. **Have limestone and wood in store.** Haulers fill the kiln by themselves, with limestone chunks or blocks. **Marble** burns as well: switch it on in the kiln's window.
4. **Somebody lights it** (Basic work) once it has wood. After some hours the shaft is hot enough, and lime comes out of the tray and is hauled away.

Kept at full fire it burns some **20 logs and a chunk and a quarter of limestone a day, for about 15 kg of quicklime**. What it is for is in
[Caring for the soil](farming.md#using-it): about 10 kg sweetens a hundred sour squares.

**Indoors it warms the room** it stands in, and at night it lights its yard.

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

- **A pipe beside a machine, on any side, joins it**, as the game's own conduits do: its whole underside is laid with the pipe it needs, so nothing marks where to connect.
  While you place a pipe or a machine, and while a machine is selected, that pipe is drawn under the machine, joined to the pipes beside it.
- **A run passes through a machine**, from any side to any other, for each gas or liquid the machine makes, keeps or uses. So silos in a
  row fill from one pipe, with a pipe between each and the next, and machines side by side pass it on with no pipe at all. **To keep two
  runs apart, leave a gap or shut a valve that is the only way between them**: the heated asphalt pipe alone never passes through a machine.
- **Build a machine over a pipe it uses and it takes that pipe up**, as a power building takes up a conduit, and gives back the steel. A
  pipe of a kind the machine doesn't use passes under it untouched. You can't lay a pipe under a machine that already has its own.
- **Every gas has its own pipe**, as the game has one conduit for power: a **hydrogen pipe**, a **nitrogen pipe**, a **carbon dioxide
  pipe**, an **ammonia pipe** and a **bottled gas pipe**, each drawn in its gas's colour. Each gas has one button in the Chemistry tab,
  which opens to its pipe, its pipe under the floor and its valve.
- **A pipe joins only its own gas's pipes and machines**, so pipes of different gases can run side by side or cross on one cell, and
  nothing is ever refused for what it would join. On the ammonia converter, the hydrogen pipe joins its hydrogen and the nitrogen pipe
  its nitrogen, on any side.
- **Place a valve over a laid pipe of its gas to set it in**, or place pipe under the floor over a pipe to sink it: a builder takes the old piece up first.
- **Pipe goes under walls and doors.** **Pipe under the floor** is hidden, and shows only while you are placing pipes or machines.
- **Pipes laid before Chemistry 0.24.0 turn into the pipe of what they carried** when the save is played, valves shut or open as they
  were; one that carried nothing, or two gases at once, is taken up and its steel left where it lay. One message says how many.
- **A pipe holds nothing**, so breaking one lets nothing out.

**20 kg of urea feeds a thousand squares of rice**: one works feeds several large fields, with some to sell.

### A gas holder and a valve

- **A gas holder** keeps one gas for later: about three days of one cell's hydrogen. While empty it joins the first gas's pipe beside it
  that has something to give, and then the gas it holds, until it is empty or you press **Let the gas
  out**. Its pane names the pipes beside it that it stands apart from. It fills while the machine that uses the gas rests. Then that machine can go on while the other is mended.
- **A valve**, one for each gas, has a lever somebody goes and turns. Shut, it parts the pipe in two, and keeps a store for later.

## Rocket propellants

**Research rocket propellants** (after nitrogen fixing). Two machines make what the Radio's launch silo burns:

| Machine | Takes | Gives | Power | Costs |
| --- | --- | --- | --- | --- |
| **Kerosene still** | Chemfuel | **Rocket kerosene**, about 21 kg a day; the light and heavy cuts back as chemfuel, about 116 kg a day | About 1.9 kW | 160 steel, 3 components |
| **Cryogenic air plant** | Air | **Liquid oxygen**, about 31 kg a day; nitrogen to its pipe | About 4.2 kW | 280 steel, 8 components |

- **Haulers bring chemfuel to the still** and carry the flasks and the chemfuel away. About 140 kg of chemfuel a day goes in, and most of it comes back out.
- **The air plant takes some hours to grow cold**, and its first oxygen comes after that. Its nitrogen goes out by its pipe, with a little oxygen in it.
- **A launch takes 40 flasks of kerosene and 100 of oxygen.** Colonists fill the silo's two tanks by themselves; the silo says which is short and by how much. One still
  and one air plant fill them in about three days.
- **The flasks of oxygen boil away**, 1.5 % a day, so a stack of 100 loses one or two a day. In the silo's tank it keeps.
- **Unload fuel** on the silo has haulers carry both propellants back out in flasks. While it is on, neither colonists nor pipes fill it, and it does not
  launch. The satellite stays inside: it has its own button.

### Keeping fuel in bulk

Two tanks, also under rocket propellants, keep the flasks off the stockpile floor. Neither takes power.

| Tank | Keeps | Size | Costs |
| --- | --- | --- | --- |
| **Fuel tank** | About 8,000 kg of rocket kerosene, or about 7,000 kg of chemfuel | 4 by 4 | 400 steel, 2 components |
| **Cold sphere** | About 8,000 kg of liquid oxygen, losing 0.2 % a day, or about 4,260 kg of ammonia, losing 0.014 % | 4 by 4 | 450 steel, 4 components |

- **A tank holds one thing at a time**, until it is empty: a fuel tank of kerosene takes no chemfuel.
- **Choose what it takes with the switches in its window**, one for each good beside **Keep by levels** (on a fuel tank, **Rocket
  kerosene** and **Chemfuel**; on a bulk silo, each of its six). Haulers bring, and pipes send, only what is lit. With every switch
  lit, it takes whichever comes first.
- **Empty out** (its button) has haulers carry everything out, whatever its levels, to a stockpile, or onto the ground beside it
  where no stockpile takes it, ready to sell or carry off. Nothing comes in meanwhile. Once it is empty the button switches itself
  off and the tank can take any of its goods again: this is how to switch a tank from one fuel to another. One hauler works at its
  hatch at a time, so a full tank takes a while.
- **Haulers keep it by three levels in its window.** **Fill to**: they bring goods in until it is this full. **Keep at least**: they never
  take it below this. **Leave out**: how many they leave about the colony for generators, refuelling and the silo; they bring in only
  what is beyond it, and take more out of the tank when fewer are left.
- **It starts at fill to the top, keep nothing and leave out 25**, so a new tank pulls its goods off the floor at once. Switch **Keep by
  levels** off to have haulers leave it alone.
- **The gauge in its picture** shows how full it is, in the colour of what it holds.

### Storing ammonia in a cold sphere

- **Choose under Keep for in the sphere's window**: **oxygen** (how every sphere starts) or **ammonia**.
- **Lay an ammonia pipe** from the ammonia converter to the sphere, and on to the urea works, against any side of each. Ammonia comes
  and goes by pipe alone: there is no flask of it to carry.
- **It keeps the urea works full**, however little is in the sphere, but never goes below its **Keep at least**. A gas holder keeps only
  25 kg of ammonia; the sphere keeps about 4,260 kg.
- **To change a sphere that is not empty**, press the other choice. It takes nothing more, and goes on giving what it holds to its pipe.
  **Empty out** has haulers carry oxygen away; **Let the gas out** sends ammonia to the open air at once, as poisonous gas: clear people away first. A gas holder's
  ammonia is the same, in a smaller puff.

### The liquid pipe

- **Each liquid has its own pipe** (rocket propellants; 3 steel, or 4 under the floor), thicker and darker than the gas pipes, in its
  colour: a **rocket kerosene pipe** from the kerosene still's blue drum and the crude column, a **chemfuel pipe** from the still's red
  drum, a **liquid oxygen pipe** from the cryogenic air plant, and a **heavy cut pipe**, into a fuel tank or a cold sphere. A pipe
  against any side of a tank or a machine joins it. Each liquid has a **valve** too.
- **A tank joins one liquid's pipe**: the liquid it holds, or, while empty, the first pipe beside it with something to give. It holds
  that liquid until it is empty, as with its hatch, and its pane names the pipes beside it that it stands apart from. A tank beside a
  pipe of something it cannot keep does not join it.
- **A tank takes only the liquids lit in its window from its pipes too.** With chemfuel switched off, a fuel tank piped to both of the
  still's drums takes kerosene alone, says "Takes no chemfuel from its pipe", and the chemfuel pipe goes on filling any other tank on it.
- **A drum sends only its own liquid**: any other cut in the still's kerosene drum stays there.
- **A tank feeds the launch silo by pipe.** Lay a pipe of rocket kerosene and a pipe of liquid oxygen against the silo, on any side:
  each joins the silo's own tank for what it carries. A tank on the pipe fills the silo's own tank to full after every launch, however little it holds, but never
  goes below its **Keep at least**. **One pipe fills a row of silos**, as each passes it on to the next. Several tanks on one pipe give at once, each by what it can spare above its level.
- **A tank holding chemfuel never fuels a launch**: on a pipe of rocket kerosene it gives nothing, and says so; the tanks of rocket
  kerosene on the same pipe go on giving.
- **A fuel truck parked against a chemfuel pipe fills from it, or empties into it** (with D'thorga Vehicles: the fuel bowser, or a
  bulk tanker set to chemfuel). Park it with its engine off against the pipe's end, beside it, or over it, and set its tank to fill or
  empty: it draws from the fuel tanks on that pipe, never below their **Keep at least**, and pumps into the ones with room. A pipe you
  built under the truck stays yours when it drives off. A truck with no tank, or set to another load, ignores the pipe, and beside a
  pipe of another liquid it moves nothing and says what that pipe carries.
- **Pipes of different goods never join**, so they may run side by side or cross on one cell. Asphalt goes along a heated pipe of
  its own (below), and bottled gas along the bottled gas pipe.

### Leaks, fire and bursting

Tanks always leak and burn when they are badly hit, as a chemfuel stockpile burns; there is no setting.

- **Below half its hit points a tank leaks** until it is repaired (colonists repair damaged buildings in the home area). The fuller it
  is and the worse it is holed, the faster it goes: a full fuel tank at a quarter of its hit points loses about 40 kg of fuel an hour.
- **A fuel tank's leak lies beside it as fuel puddles**, which can catch fire.
- **A cold sphere vents fast**, about 1,000 kg of oxygen an hour full and at a quarter of its hit points, and **fires near it burn
  fiercer** while it does. It never burns by itself. Ammonia vents as fast, and feeds no fire.
- **Ammonia poisons the air.** A holed sphere of it lets out tox gas until it is repaired: near full and badly holed, a cloud about 8 or 9
  cells round. Destroyed, it lets it all go at once, and a full one fills a wide stretch of the map. **Gas masks help; walls and shut doors
  stop it.** Build it away from bedrooms, and clear people off before mending. With D'thorga Medical it also burns eyes, lungs and skin.
- **A warning comes first**: the tank's inspect text says it is leaking and how fast, and the **Tank leaking** alert names it.
- **You can see a holed tank**: below half its hit points its shell shows tears, bullet holes and soot, and repaired past half they go.
  This holds for the fuel tank, the cold sphere, the bulk silo and the heated asphalt tank.
- **A fuel tank destroyed with fuel in it bursts into flame**, wider the more it held: about 9 cells round full, 4.5 at 1,000 kg. A
  cold sphere destroyed lets all its oxygen go at once, and any fire near it flares up.
- **Build the tank farm in the home area, apart from the colony and spaced out**, so one burst does not reach the next tank.

All of these figures are gameplay figures, worked out from what the tank holds. A leak follows how high the liquid stands over the
hole, as water runs faster from a full barrel than a nearly empty one; a real tank's leak also depends on where it is holed, which is
not counted.

### The bulk silo

**Research lime burning.** A tall silo, 3 by 3, of 250 steel, that keeps one dry good at a time and takes no power. It keeps the
same three levels as the tanks.

- **It takes quicklime, urea, and limestone or marble as blocks or chunks**: about 8,000 kg of stone, about 4,500 kg of quicklime or
  4,800 kg of urea, which take more room for their weight.
- **What goes in as blocks comes out as blocks**, and chunks as chunks: it is for the first good that comes until it is empty.
- **Nothing in it goes off.**
- **It feeds the lime kiln**: when the colony has fewer of its good about than **Leave out**, haulers take more out, and carry them
  straight to a lime kiln that wants them.
- **Holed below half its hit points, it spills its goods as dust** round its foot, as fast however full it is, about 20 kg an hour at a
  quarter of its hit points. The dust never catches, and the rain washes it away.

### The heated asphalt tank (with Rimefeller)

**Research crude distillation.** A lagged tank, 4 by 4, of 420 steel and 3 components, for the crude column's asphalt. It is filled
and emptied by haulers, by its levels, and by a heated asphalt pipe laid against any side of it.

- **It holds about 8,000 kg of asphalt, kept at 150 °C by a heater** of about 2 kW. Once hot it draws about 1.6 kW to stay hot, a
  little more in winter.
- **The heat it loses warms the room it stands in**, about as much as one of the game's heaters while it is held hot, and less as it
  cools without power. Outdoors it warms nothing. Keep it out of a freezer.
- **Asphalt runs only while it is hot.** Below 100 °C nothing can be drawn off, by its levels or by hand, until it is warm again.
- **Without power it cools over days**: about nine days from 150 to 100 °C when full, sooner when less full or in the cold. Its inspect
  text says how long until it sets.
- **Warming takes days too**: about twelve days to bring a full tank from cold to 100 °C. D'thorga Framework's setting **Heaters in
  heated tanks** makes the heater twice, three or five times as strong: at five times (10 kW) a full tank warms in about two days, and
  once hot it still draws only about 1.6 kW. Blocks brought in cold take their share of
  its heat, so filling it fast cools it. Fill it as the column makes asphalt, rather than all at once from a stockpile.
- **Holed below half its hit points, it leaks slowly while it is hot**, about 8 kg an hour full at a quarter of its hit points. The
  spill sets hard, is slow to scrape up, and burns only once a fire reaches it. A cold tank does not leak.

All of these figures are gameplay figures. The heat follows the tank's lagging and what is in it, as a real tank's does; a real
asphalt tank's heater is many times bigger, so it warms in hours rather than days.

### The heated asphalt pipe (with Rimefeller)

**Research crude distillation.** A lagged pipe with a heating cable along it (4 steel a length, or 5 under the floor), drawn pale with
straps. It carries **asphalt** from the crude column's black drum into a heated asphalt tank, and between tanks.

- **Lay it from the crude column to the tank**, against any side of each.
  It never joins a pipe of anything else, so it can cross them.
- **It takes a little power for each length**: about 60 W while it warms and about 45 W once warm, drawn through the machines it joins
  (the column and the tanks), shared between them. A line of 20 lengths draws about 0.9 kW once warm.
- **A working crude column warms it for free first.** The line takes up some of the heat the column loses (about 1.5 kW while it
  works, enough for about 30 lengths), and its cable draws only what that leaves; the room round the column gets that much less heat.
  So a line from a working column usually draws no power, and after a power cut it keeps warm for a while as the column cools. A tank
  gives it no spare heat.
- **The heat a line loses warms the rooms it runs through**, under the floor too: about 45 W a length once warm, so about 36 lengths
  warm a room as much as one of the game's heaters. Outdoors it warms nothing. Lay it round a freezer, not through it.
- **A new line is cold.** It must warm before asphalt runs: about ten hours from 20 °C. A length added to a warm line is cold too, and
  holds up the whole line until it has warmed.
- **Without power it sets solid**: in about eight hours from warm at 20 °C outside, sooner in the cold. It is then drawn darker, a
  message says so, and nothing runs along it. **Power it again and it clears by itself** once warm, and a message says it runs.
- **Its inspect text** gives its coldest length's heat, whether it runs, how long until it sets or runs again, the spare heat it
  takes and what it draws.
- **D'thorga Framework's setting Heaters in heated tanks and pipes** makes its cable stronger too, up to five times: a cold line warms
  sooner.
- **Asphalt piped in comes at the line's heat**, so a tank fed by pipe stays hot, unlike one filled with cold blocks.
- **A cold tank gives nothing to its pipe**, as it gives nothing to haulers; it still takes what the column sends.
- **A line holds asphalt**: about 2 kg a length. A new length is filled before any asphalt reaches the far end, so a long new line
  takes a few hours of the column's asphalt first; its inspect text says how much more it takes. When the line sets, the asphalt stays in
  it.
- **Broken while it runs, a length spills** what it holds as a patch of spilt asphalt. **Taken up by a builder, or broken once set**, it
  gives back two asphalt blocks.

All of these figures are gameplay figures for a lagged line traced with a heating cable, as real asphalt lines are.

### The crude column (with Rimefeller)

**Research crude distillation** (after rocket propellants and Rimefeller's chemfuel refining). The column stands on Rimefeller's oil
pipeline: lay a pipe to any part of it.

| Takes | Gives | Power | Size | Costs |
| --- | --- | --- | --- | --- |
| About 405 units of crude a day, from the pipeline | About 188 units of chemfuel a day back into the pipeline; 28 kg of **rocket kerosene**; 139 blocks of **asphalt**; 6.5 kg of **bottled gas** | About 5 kW | 6 by 4 | 450 steel, 10 components |

- **Chemfuel goes back into the pipeline**, to Rimefeller's tanks. With no tank to take it, haulers carry it out as chemfuel.
- **Asphalt burns in the wood-fired generator**, a block for a log, and sells. Haulers carry it out by forties.
- **A generator hall burns asphalt too**, by its heat: a kilogram does about what 1.2 units of chemfuel do, so the large hall at full
  load takes about 36 kg a day. Carry blocks to it, or **lay a heated asphalt pipe against any side of it** from a hot asphalt tank: its
  small day tank fills, and it feeds the hall's fuel by itself. A column at full firing keeps nearly four large halls running. The hall and
  its day tank keep **one log**: the tank's window shows the hall's log too, as its Machine tab does.
- **Bottled gas goes out into a bottled gas pipe** laid against any side of it, and a gas holder keeps it. Nothing burns it yet. **With no pipe, the
  column flares it** and goes on working.
- **Set its firing in its window**: off, half, full, one and a half or double. Each step up works more crude through it for more power;
  double makes about 72 kg of kerosene and 279 blocks of asphalt a day at about 10 kW. **Half saves power, but makes only a quarter of the kerosene.**
- **Triple needs the taller column**, an upgrade of 220 steel and 3 components; its button stays grey until then. At triple the column
  makes about 100 kg of kerosene and 418 blocks of asphalt a day at about 12.5 kW. Taken off again, a column at triple steps back to double.
- **Rimefeller's own refinery makes more chemfuel from the same crude** (about 202 units from 405, at its default 2 to 1). The column gives
  a little less chemfuel and the rest as kerosene, asphalt and gas.

## Looking inside

Select a machine and press **Look inside**.

![The ammonia converter cut open and at work: its compressor, the hot iron, the cold coil with ammonia dripping off it, and the figures beside each part](images/chemistry-converter-inside.png)

- **The picture is alive.** What glows is hot, what drips is being made, and arrows show what flows. It is worked out from the machine as it is now.
- **The controls** are round choices: how hard the fire burns, how hot the iron is kept, how much gas is let go.
- **Readings**: click one for its last two days. A coloured word beside it says when it is not as it should be.
- **Parts**: each has its health, a **Mend** button, and what mending it takes in its tooltip.
- **Goods**: what haulers bring and take, each with a switch.
- **Porthole**: the molecules. A few dozen stand for them all, in their true shares, and move faster the hotter it is. Each ring is a reaction: **orange gives heat, blue takes
  it**.

### The choices that matter

| Machine | Choice | What it costs you |
| --- | --- | --- |
| **Lime kiln** | Fire: out, **banked**, full | Each lighting from cold cracks the firebrick a little. Banked keeps it warm for half the wood |
| **Hydrogen cell** | Current: off, **half**, full | Half makes half, for a little less power a kilogram. Good for a night on batteries |
| **Ammonia converter** | Bed heat: 400 to 550 °C | Hotter is quicker, turns less of the gas, and kills the iron, fast above 500. **450 is a good place to stay** |
| | Purge: shut, **a little**, wide | Shut, argon gathers until it crowds out the rest. Wide, good gas is lost |
| **Urea works** | Off, **idling**, on | Idling keeps the pans hot |

### What to do when it makes less

| What you see | Why | What to do |
| --- | --- | --- |
| **Argon crowding the bed** (converter) | The purge has been shut | Set it to a little. It takes days to clear |
| **Oxygen in the nitrogen** (separator), **blocking the iron** (converter) | The separator's charcoal sieve is worn | Mend the sieve, **at the separator**, not the converter. The iron then recovers |
| **Near boiling** (cell) | Its lye cooler is worn | Mend it |
| **Too cool to burn lime** (kiln) | Little wood, a banked fire, or a worn grate | Wood first |
| Less in hot weather | The converter's cold side cannot drain its ammonia so well | The refrigerator cures it |
| **Badly adjusted** | Nobody has seen to it for days | See below |

## Who does what

| Work | Who | When |
| --- | --- | --- |
| **Bringing and taking goods** | Haulers | By themselves |
| **Lighting the fire** | Basic work | When it is out, has wood, and is not set to out |
| **Mending parts** | Construction, at the level each part asks | By themselves below half health. Choose another level, or **when told**, in the window |
| **Seeing to the machine** | Research | By themselves once its **adjustment** has drifted to 70%, about every day and a half of work |

**Seeing to a machine takes no materials, only a head for it.** From Intellectual 10 somebody sets it perfectly, and a beginner comes three quarters of the way. Left alone for
days, a machine makes a tenth to a fifth less, or wants that much more wood or power. Switch **Keep set** off in its window to send people only by hand: right-click the machine.

**Mending takes the share that is worn**, so mending early is never dearer by much. The converter's **iron** and the separator's **sieve** are changed whole; the old iron gives
three quarters of its steel back.

**A blow to a machine lands on one of its parts**, so a raid can stop a works without destroying it.

## Upgrades

Each is seen on the machine and cut open in its window.

| Upgrade | Worth it when | What it gives |
| --- | --- | --- |
| **Firebrick coat** (kiln) | Always | A third less wood for the same lime |
| **Flue heater** (kiln) | Always | Half the wood; with the coat, little over a third |
| **Oil burner** (kiln; with Rimefeller) | With a heated asphalt line to the kiln | Fires it on asphalt, about 11 kg a day, with no wood or beside it |
| **Second cell stack** (cell) | **First of the rest**, with 2.4 kW more to give | Twice the hydrogen |
| **Cold separator refrigerator** (converter) | Once there is hydrogen to spare, or in a hot country | A third more ammonia |
| **Longer iron bed** (converter) | Once there is hydrogen to spare | A seventh more |
| **Gas recovery pack** (converter) | With the purge wide and one cell | A fifth more; little otherwise |

The kiln's three need lime burning; the others need **works refinement**. **The oil burner takes asphalt only once fitted**: lay a heated
asphalt pipe against any side of the kiln, and light it when asked.

## Honest exaggerations

The sums are real; what you see is helped a little. Iron at 450 °C does not glow to the eye, and ours does. One tower's turn at the separator takes a minute, and ours nine
seconds. A hydrogen leak, and the small ammonia leak at a worn converter, harm nobody yet; ammonia from a holed tank does. The crude column's furnace is electric, and a real one burns some of its own gas and oil; a block of asphalt holds several logs' worth of heat, and burns as one. Where each figure comes from is in [the design record](../development/building-systems.md#where-the-figures-come-from).

<!-- guide covers: PhobosChemistry_* -->

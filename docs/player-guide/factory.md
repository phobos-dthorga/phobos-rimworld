# Factory

**D'thorga Factory Additions** adds to **Vanilla Furniture Expanded - Factory**: belts that take from any storage, a machine that
makes bionics and spacer gear by itself, a deeper hopper, fixes for machines that ate their own output, piped water for the conveyor
oven, and other mods' drug lab recipes as factory bills. [Back to the guide](README.md).

![A brick factory with a conveyor running up to it at dusk](../../mods/PhobosFactoryAdditions/About/Preview.png)

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#factory), for this chapter.
- **Needs Harmony, D'thorga Framework, Vanilla Expanded Framework and VFE - Factory**, loaded before it.
- **A machine draws only from its three input cells, and nobody stocks them for it**, unless you switch on its **Bring missing
  materials** button ([below](#bring-missing-materials)), which starts off. Otherwise a hopper at its default **Low** priority is
  never stocked from better storage. **Feed an ingredient by belt, raise the input hoppers' priority** (Critical works) so
  colonists fill them, **or switch Bring missing materials on**. A bill reads "Missing inputs" until fed.
- **Tick the ingredient in the hopper's storage filter.**
- **Machines wait when their output hopper is full**, instead of destroying the batch. They may sit idle where they used to eat
  inputs silently: **run a belt out of every output hopper.**
- **With Dubs Bad Hygiene, the conveyor oven's wet bills need water**: a pipe touching the oven, reaching a water tower. Turn it off
  under Options, Mod settings, D'thorga Factory Additions.

How belts, hoppers and machines connect:

```mermaid
flowchart LR
    Storage["Any storage building<br/>switch starts off"] -- "switched on: only a belt pointing away,<br/>only what its filter allows" --> Belt["Conveyor belt<br/>(stuck empty belts woken)"]
    Hopper["Factory hopper, deep hopper (4 stacks),<br/>chemfuel tap, bottle tap<br/>switch starts on"] -- "a belt behind or at a side" --> Belt
    Fridge["[sbz] corpse fridge<br/>switch starts on"] -- "only what its filter allows" --> Belt
    Belt -- "delivers if the filter accepts" --> Input["Input hopper, or switched-on storage,<br/>on a machine's input cell"]
    Input --> Machine["Factory machine, such as the<br/>automated fabrication bay"]
    Benches["Fabrication bench, bioferrite shaper,<br/>Rimatomics machining table, vehicle parts bench"] -- "their bills, built at load" --> Machine
    Pipes["Piped chemfuel or water<br/>(Vanilla Chemfuel Expanded,<br/>Dubs Bad Hygiene)"] --> Machine
    Machine -- "waits when full;<br/>a big batch comes out in parts" --> Output["Output factory hopper"]
    Output --> Belt2["Belt onward"]
```

## Belts that take from any storage

VFE Factory's belts normally pull only from factory hoppers. With this mod:

1. **Select a shelf, pallet, fridge or any mod's storage building** and click **Belts may take from here** (the belt icon). It
   starts **off** on every storage, including what you have already built. Select several to switch them together; a message says
   what changed, and the inspect text says "Belts may take from here."
2. **Build a belt on a cell next to it, with its arrow pointing away.** Only a belt pointing straight away takes; belts that run past
   leave it alone.
3. The belt takes **one whole stack at a time**, and **only what the storage's own filter allows**, whatever the belt's own filter
   says. If a belt ignores something, tick it in that storage's filter.

| Where switched-on storage is | What happens |
| --- | --- |
| **Directly behind a belt** (the belt points away from it) | The belt takes one whole stack at a time, the first the storage's filter allows, whenever it has room. It goes before a factory hopper at the belt's side |
| **At a belt's side** (the belt runs past it) | Nothing: belts can run along storage |
| **In front of a belt** (the belt points into it) | The belt delivers into it, if its filter accepts the item |
| **On a factory machine's input cell** | The machine takes ingredients from it. Storage holding several stacks on one cell (most Adaptive Storage shelves) works like a deep factory hopper |
| **On a factory machine's output cell** | Nothing changes: machines put finished goods only into factory hoppers |

- **Which buildings get the switch:** every storage building whose items lie on its cells, about 150 types on a large mod list:
  vanilla shelves, VFE furniture, Vanilla Gravship Expanded, The Dead Man's Switch, **Rimefeller's refinery unloading bays**, and
  every Adaptive Storage building ([sbz] mods, Warehouse Storage, Cargo Holds and others). Graves, sarcophagi, growth vats,
  biosculpter pods, outfit stands, bookcases and sealed crates keep their contents inside, where belts can't reach. The startup log
  says how many got it.
- **Don't point a belt back into storage it takes from**, or items go round for ever.
- **Rimefeller under Combat Extended:** an unloading bay can hold FSX but a new bay's filter doesn't tick it. If a belt leaves the
  FSX, tick it in the bay's filter.
- A belt beside switched-on storage looks for a stack every 10 ticks, so it runs a little slower than one fed from a hopper.
  Storage with the switch off costs nothing.

### Factory hoppers: the same switch, starting on

Hoppers, deep hoppers, the chemfuel taps, the corpse fridge and D'thorga Water Tap's bottle tap already feed belts, so their switch
**starts on**; turn it off to stop belts taking from that one. The switch is per hopper, even in a linked group.

| With the switch off on a hopper | What happens |
| --- | --- |
| A belt with it directly behind or at its side | Takes nothing, and carries on with anything else it can reach |
| A belt pointing into it | Delivers as usual, if the hopper's filter accepts the item |
| A factory machine with an input cell on it | Takes ingredients as usual |
| A factory machine with its output cell on it | Puts finished goods there as usual; nothing takes them away by belt, so **the machine waits once the hopper is full** |
| Colonists | Take from it under VFE Factory's own **Allow taking** |

Handy where a belt delivers into a machine's input hopper and another belt runs past it: switched off, the hopper keeps what it was
given. Hoppers and chemfuel taps hand belts whatever is on them, whatever their filter says.

### Stuck belts, and the corpse fridge

- **Stuck belts start again by themselves.** A VFE Factory belt could stick empty and never move again, even after a reload; now it
  wakes, and the log says where ("Woke a stuck conveyor at ...", up to 10 a session). **A belt holding an item the storage ahead
  refuses still waits**: right-click it with a colonist and pick **Haul from conveyor**.
- **With "[sbz] Fridge"**, the corpse fridge (Architect, Temperature) counts as a factory hopper: a belt behind it or at either side
  pulls one corpse at a time whenever it has room, and an automated mincer whose input cell lands on the fridge takes corpses straight
  from it. It hands out only what the fridge's filter allows, so a stray item stays for your haulers. **A belt touching the fridge
  empties it**: keep other belts away from its four cells, or switch **Belts may take from here** off on the fridge.
- **With Vanilla Chemfuel Expanded**, the chemfuel tap works as a factory hopper (a belt touching it pulls chemfuel; a machine whose
  input cell sits on it takes chemfuel directly), and the refinery's astrofuel bill runs on piped chemfuel, even with Combat Extended
  and Vanilla Factions Expanded - Deserters active, whose clash had switched both off.

## Bring missing materials

A button on every factory machine that takes from hoppers: VFE Factory's, the automated fabrication bay, and any other mod's built
the same way. **It starts off on every machine**, including those you have already built.

- **On, haulers carry the machine what its current bill still needs**, less what its input hoppers already hold and what other
  haulers are already carrying, so nobody brings what a hopper has. It is ordinary **Hauling** work.
- **Several haulers can carry to one machine at once**: up to 2 on a small machine, 3 on a medium one and 4 on a large one (the
  same counts every task of ours uses). Each gathers a full load from stacks lying close together.
- **They never take from a hopper or other storage on any factory machine's input cell**, where it waits for that machine. Output
  hoppers and ordinary stockpiles are fair game, so one machine's output can feed the next.
- **A bill set to repeat forever is never started by hand.** VFE Factory runs such a bill only while its hoppers hold some of every
  material; once they do, haulers top it up. This keeps haulers from carrying off a whole stockpile for an endless bill.
- **A machine switched off is left alone**, and so is one marked for deconstruction.
- **The machine says what is happening**: "Haulers bring missing materials", with how many are on the way. Right-click the machine
  with a colonist to see why none comes (no such material they may take, or enough haulers there already).

## Machines and their output

- **A full output hopper makes the machine wait** and say "Output factory hopper too full", instead of destroying the batch or part
  of it. **Run a belt out of each output hopper.** A different item sitting in it blocks it too.
- **Bills with no output limit drop a batch beside the machine** when it doesn't fit (VFE's stock neutroamine bill, Kimoju's drill and
  neutroamine bills): Pipe System's own fallback.
- **A batch bigger than one stack comes out in parts.** A corpse gives its meat once: 140 for a human, 301 for a grizzly, put down as
  the hopper makes room; the mincer takes the next corpse only when the last one's meat is all out. **A line that lived on endless
  meat from one corpse now needs real corpses.**

| Corpse | Meat | Stacks of 75 | Fits one hopper? | Fits a deep factory hopper (300)? |
| --- | --- | --- | --- | --- |
| Hare | 28 | 1 | Yes | Yes |
| Human | 140 | 2 | No, comes out in parts | Yes |
| Grizzly bear | 301 | 5 | No, comes out in parts | No, by 1: comes out in parts |

- **A bill whose recipe changed brings itself up to date** after an update: it is rebuilt the first time it ticks after a load (or
  when it finishes its batch), what it had counted is set down beside the machine, and a message says so.
- **A bill whose recipe no longer exists** (another mod stopped defining it) is set aside with its settings, and comes back with a
  message at the next load where the recipe exists again.
- **The machining bay fills a whole stack of anything that stacks**, such as hand-held radios (ten to a stack), before it waits.
  Vanilla Expanded stops it at two for every item; guns and other things that never stack still leave one at a time.
- The "max N units" in the too-full message is the bill's limit in Vanilla Expanded's wording, not what the hopper holds.

## The automated fabrication bay

Makes what a **fabrication bench** makes (bionics and other artificial parts, spacer weapons and armour), and with Anomaly or Dubs
Rimatomics what a **bioferrite shaper** or a **Rimatomics machining table** makes. With Vehicle Framework, it also makes what the
**vehicle parts bench** makes: kits and assemblies for services and fittings.

- **Research Complex factories and Fabrication.** It is under Architect, Factories, and must stand on factory floor. It costs **300
  steel, 150 plasteel, 12 components and 10 advanced components**, 7,000 work (the machining bay: 440 steel, 18 components, 5 advanced
  components). Everything else is the machining bay's: size, three input cells behind and beside it, output in front, power, heat,
  overclocking, piped chemfuel.
- **It looks exactly like the automated machining bay** until it has art of its own. Select it to tell them apart.
- **A bill appears only once its bench recipe is unlocked**: the bench's research plus the item's own, Ideology memes, Rimatomics' own
  research. Until then it is not in the Add process menu.
- **Each bill is the item's own recipe**: its cost as ingredients (an item made of a material takes **steel** for metal, any
  **textile** for fabric, any **leather** for leather), four times the bench's work, no skill, always **normal quality**. Chemfuel
  comes from the pipes with Vanilla Chemfuel Expanded.
- **Not automated:** anything a machine already makes, buildings, and items made of a material plus parts (Pandora's Exopack and
  helmets, Anomaly's ceremonial hood): those could come out made of components. The startup log names every item skipped and how many
  bills each bench gave.
- **Many spacer items need four to six ingredients** and the bay has three input cells. Use **deep factory hoppers** on the input
  cells.
- **Bionics, weapons and armour leave one at a time**: the bay waits while an identical item is still in the output hopper ("Output
  factory hopper too full (max 1 units)"). **Run a belt out of the output hopper.**

| Bench it takes over | Needs | Bills on a large mod list |
| --- | --- | --- |
| Fabrication bench | always | about 135: bionic and other artificial parts (vanilla, Royalty, Biotech, Odyssey, MSE2, Glittertech, Dubs Bad Hygiene), spacer guns, armour and helmets |
| Bioferrite shaper | Anomaly | about 18: ghoul parts, bioferrite guns, shard lances, ritual mask |
| Rimatomics machining table | Dubs Rimatomics | 27: reactor and weapon upgrade parts, warheads, sabot rounds, MOPP and radiation suits |
| Vehicle parts bench | Vehicle Framework | every part, kits and assemblies included |

## The deep factory hopper

A factory hopper that holds **four stacks** on its one cell, so one hopper can feed several ingredients: a belt carrying mixed
ingredients no longer jams it. **35 steel and 1 component**, 800 work, under Architect, Factories, beside the ordinary hopper (Basic
factories). **It looks exactly like the ordinary one**; select it to tell. It starts at **Low** priority like every hopper, and can
share a storage group with ordinary ones.

| Use | What to expect |
| --- | --- |
| **Input**, fed by one belt with mixed ingredients | The belt fills it until all four places hold something; the machine takes what it needs from any of them |
| **Input**, filled by haulers | Tick every ingredient in its filter and raise its priority |
| **Output** of items that don't stack (weapons, bionics, armour) | Holds up to four finished items, identical ones included; the machine waits once all four places are full |
| **Output** of items that stack | Fills all four places: up to four full stacks (300 canned soups) before the machine waits. The too-full message's "max 75 units" is per stack |

For the machining or fabrication bay (three input cells, up to four solid ingredients plus chemfuel), put deep hoppers on the input
cells; chemfuel needs no hopper with Vanilla Chemfuel Expanded.

## Belts that refuel buildings

VFE Factory's belts already do this on their own: **a belt pointing into a building that burns fuel** (a wood-fired or chemfuel
generator, a fueled stove) **feeds it directly**, only fuel it takes and only as much as it needs, with no hopper. When it is full the belt
waits. A vehicle is not a building, so a belt cannot refuel one: use the tanker's hose.

## Hoppers shared with The Dead Man's Switch

With **The Dead Man's Switch** active, each mod's hoppers feed the other's machines:

- **A factory hopper or deep factory hopper within 6 cells of its automatic benches** (auto mill, furnace, reaction chamber, machine
  printer) links to them like its own feed hopper, so **a belt can fill a hopper that such a bench draws from with no colonist**. Its
  plain benches may link too, which does nothing.
- **Its feed hopper is a factory hopper**: a belt pointing away from it takes what its storage settings allow, and a VFE Factory
  machine's input cell on it reads it, so its chunks can feed the **automated masonry saw** and **smelter**. Belts and machines take
  from it whether or not its auger has power; its own benches still need power.

**A whole chunk line**: a Talus tips chunks into a **bulk bunker** (D'thorga Vehicles, see
[the tipper](ore-trucks.md#talus-tipper-truck)); a belt pointing away from the bunker carries them one at a time to a masonry
saw's input hopper. A truckload is about **ten days' work for one saw** (6,400 ticks a chunk), so build two or three saws off the same
belt, or let the bunker hold the load while one saw works through it.

## New bills

Each appears in a machine's **Processes** tab (**Add process**) once its research is done, Complex factories (granulator,
synthesizer) or Basic factories (refinery, oven) as well. Values are each mod's lab recipe scaled the way VFE Factory scales its own:
a **batch of four**, four times the lab's work per unit, no skill.

- **Some outputs stack small** (hemogen packs to 10, vaccines and antiserums to 15, medicine to 25): empty the output hopper.
- **Glitterworld medicine needs five input hoppers**: the usual three plus the two behind the granulator's corners. If the corner
  cells don't light up as input slots, feed the fourth ingredient by belt into one of the three.
- **The infusions need both Deep Pills and Medicines+.** A reproduction pill bill makes one pill at a time, one sample per hopper cell.

### Neutroamine

<!-- generated: table neutroamine-bills -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Inputs column, the Output column, the Time column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Bill | Inputs | Output | Time | Who adds it |
| --- | --- | --- | --- | --- |
| Synthesize neutroamine | 20 raw **animal** meat, 3 chemfuel | 5 | 4,800 ticks | VFE Factory; **this mod stops it taking human meat** |
| **Synthesize neutroamine from human meat** | 3 chemfuel, 20 human meat | 6 | 4,800 ticks | **This mod** |
| Synthesize neutroamine from insect meat | 30 insect meat, 5 chemfuel | 10 | 4,800 ticks | Kimoju's "VFE Factories: Buffs and tweaks" |
| Synthesize neutroamine from fish meat | 4 fish, 3 chemfuel | 5 | 4,800 ticks | Kimoju's mod, with Odyssey |
| **Synthesize neutroamine from neutroaleaves** | 25 neutroaleaves | 5 | 5,000 ticks | **This mod**, with Farmable Neutroamine |
<!-- end generated -->

Human meat comes from VFE Factory's automated mincer ("Mince human corpses") or a butcher table. **No Ideology thought fires**:
rendering fat for chemistry is not eating. The yield of 6 is an authored nod to how much fattier a human body is than lean game meat.
Human meat already in a hopper for the stock bill stays there until you add the human-meat bill or move it. With Vanilla Chemfuel
Expanded the chemfuel can come from the pipes.

### Medicine from synthread

The granulator's **Make batch of medicine from synthread** takes **12 synthread, 4 neutroamine and 4 herbal medicine** for 4
medicine, 11,200 ticks: the stock bill with synthread in place of cloth, so medicine needs no cotton, which grows only in the warm
months. Same research (**Medicine production**, **Complex factories**). Give the granulator **one input hopper each for synthread,
neutroamine and herbal medicine**.

- **You lose value either way, more with synthread** (inputs worth 112 silver against cotton's 82, for 72 silver of medicine): it's
  for a steady supply, not for selling.
- **Synthread:** Rimefeller's synthread refiner makes 1 from 3 chemfuel, about 167 a day while a colonist mans a resource console with
  a synthread bill. One granulator at base speed uses about 64 a day. Switch the refiner's unloading bay on with **Belts may take from
  here** and run a belt to the synthread hopper.
- **Herbal medicine is seasonal too**, but healroot grows in hydroponics basins (sowing needs Plants 8).

### Soup on the conveyor oven (Vanilla Cooking Expanded)

**Cook simple soup** puts finished soup in the output hopper, with no pot and no colonist. Remove **Prepare simple soup** and add it;
needs **Soup cooking** and **Basic factories**. **Tick "simple soup" in the filter of any storage a belt carries it into**, or the
belt waits for ever, and clear any uncooked soup out of the output hopper first.

<!-- generated: table soup-bill -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: cells in the rows Cook simple soup (this bill). Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Route | Raw food | Makes | Nutrition out | Time |
| --- | --- | --- | --- | --- |
| Cook simple soup (this bill) | 20 meat, 20 plant food | 5 simple soups | 4.0 | 6,000 ticks |
| Mass-produced meals, for comparison | 20 meat, 20 plant food | 4 meals | 3.6 | 4,800 ticks |
| Bench and pot, by hand | about 80 units (4 nutrition) | 10 soups | 8.0 | 2 days in the pot |
| Stock oven bill and pot | 40 meat, 40 plant food | 10 soups | 8.0 | 4,800 ticks, then 2 days in the pot |
| Stock oven bill and cannery | 40 meat, 40 plant food, 1 steel | 10 canned soups | 9.0 | 4,800 ticks, then 15,200 ticks |
<!-- end generated -->

**The stock Prepare simple soup makes 1 uncooked soup a batch** (VFE Factory's formula gave 8, sixteen times the food in), and a pot
still turns it into 10. **A cannery needs about three ovens to stay busy**, and steel.

### Drug lab recipes on the medicine granulator

**Medicines+** (15 bills):

<!-- generated: table medicines-plus -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Inputs column, the Output column, the Time (ticks) column, the Research column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Bill | Inputs | Output | Time (ticks) | Research |
| --- | --- | --- | --- | --- |
| aniracetam | 12 neutroamine, 4 medicine | 4 | 16,000 | Advanced utility medicine, Complex factories |
| AntiTox | 12 neutroamine, 8 herbal medicine | 4 | 12,800 | Basic utility medicine, Complex factories |
| clozapine | 8 neutroamine, 20 smokeleaf leaves | 4 | 12,800 | Basic utility medicine, Complex factories |
| cyanide | 4 neutroamine | 4 | 6,400 | Medicine basics, Complex factories |
| heroin | 8 crimson bulbs, 8 morphine autoinjectors, 4 neutroamine | 4 | 28,800 | Advanced profit drugs, Complex factories |
| hydra | 4 neutroamine, 8 crimson bulbs | 4 | 19,200 | Crimson bulb refining, Complex factories |
| Joy | 4 ambrosia, 40 raw fungus, 4 neutroamine | 4 | 9,600 | Advanced profit drugs, Complex factories |
| addictol | 12 neutroamine, 20 chemfuel | 4 | 16,000 | Advanced profit drugs, Complex factories |
| morphine | 20 opium, 20 psychoid leaves | 4 | 16,000 | Basic utility medicine, Complex factories |
| penicillin | 4 neutroamine, 4 herbal medicine | 4 | 8,000 | Basic utility medicine, Complex factories |
| **penicillin from fungus** (this mod's own) | 40 raw fungus, 4 neutroamine | 4 | 8,000 | Basic utility medicine, Complex factories |
| smelling salts | 4 psychoid leaves, 4 neutroamine | 4 | 12,800 | Complex factories |
| ThornWeed serum | 20 steel, 4 neutroamine, 20 ThornWeed needles | 4 | 14,400 | Advanced utility medicine, Complex factories |
| Tyrox | 8 neutroamine, 4 penicillin, 4 crimson bulbs | 4 | 22,400 | Advanced utility medicine, Complex factories |
| Upper | 40 psychoid leaves, 12 neutroamine | 4 | 14,400 | Basic profit drugs, Complex factories |
<!-- end generated -->

**Deep Pills infusions** (with Medicines+; batch of eight, no research): peyote infusion (32 peyote fruits to 8 peyote), opium
infusion (32 opium poppies to 8 opium), thorn weed infusion (32 thorns of weed to 8 ThornWeed needles), 4,000 ticks each.

**Ushankas Biological Warfare** (16 bills, for flu, wound infection, malaria, necroa, plague, scaria and sleeping sickness):

<!-- generated: table pathogen-bills -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Inputs column, the Output column, the Time (ticks) column, the Research column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Bill | Inputs | Output | Time (ticks) | Research |
| --- | --- | --- | --- | --- |
| each vaccine | 100 pathogen, 32 neutroamine, 4 penoxycyline | 4 | 41600 | that disease's vaccine project |
| each antiserum | 100 pathogen, 24 neutroamine, 4 glitterworld medicine | 4 | 28800 | that disease's vaccine project |
| malaria pills | 6 neutroamine, 1 malaria parasite sample | 1 | 2,400 | Pathogen production, Complex factories |
| sleeping sickness pills | 6 neutroamine, 1 sleeping sickness parasite sample | 1 | 2,400 | Pathogen production, Complex factories |
<!-- end generated -->

Pathogen samples, the disease sampler and flesh-breaker stay at the drug lab.

**Singles:**

<!-- generated: table granulator-singles -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Inputs column, the Output column, the Time (ticks) column, the Research column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Bill | Mod | Inputs | Output | Time (ticks) | Research |
| --- | --- | --- | --- | --- | --- |
| psycho | Combat Extended | 64 psychoid leaves | 4 | 9,600 | Complex factories |
| potassium iodide | Dubs Rimatomics | 12 neutroamine | 4 | 8,000 | Penoxycyline production, Complex factories |
| hemogen from hemofungus | Hemofungus (Biotech) | 60 hemofungus | 4 | 6,400 | Deathrest, Complex factories |
| vacsop from steel | Complementary Odyssey | 4 vacdew, 20 steel | 4 | 9,600 | Drug production, Complex factories |
| vacsop from vacstone | Complementary Odyssey | 4 vacdew, 20 vacstone blocks | 4 | 9,600 | Drug production, Complex factories |
| glitterworld medicine | Glitterworld Medicine Production | 20 synthread, 4 components, 16 plasteel, 4 medicine | 4 | 28,800 | Glitterworld medicine production, Complex factories |
<!-- end generated -->

With Vanilla Races Expanded - Android, the granulator bills that take neutroamine can draw it from that mod's neutroamine network.

### Chemistry on the automated biofuel refinery

<!-- generated: table factory-other-mods-bills -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Inputs column, the Output column, the Time (ticks) column, the Research column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Bill | Mod | Inputs | Output | Time (ticks) | Research |
| --- | --- | --- | --- | --- | --- |
| polyamide | Passive Exoskeletons | 75 chemfuel, 8 plasteel | 25 | 24,000 | Biofuel refining, Drug production, Basic factories |
| laundry detergent | Simple Washing Machine | 100 chemfuel, 4 neutroamine | 12 | 24,000 | Sterile materials, Basic factories |
| heavy-duty laundry detergent | Simple Washing Machine | 100 chemfuel, 12 neutroamine | 12 | 32,000 | Sterile materials, Basic factories |
<!-- end generated -->

With Vanilla Chemfuel Expanded these draw their chemfuel from the pipes, as the refinery's stock bills do.

## Piped water and food poisoning (Dubs Bad Hygiene)

The conveyor oven's wet bills use water from your plumbing as they work. **The oven has its own pipes beneath it: run a pipe that
touches any side, connected to a water tower**, and a run can pass through. With no water the oven pauses, keeps its batch and still
uses power; its inspect text says what is missing. Both options are under **Options, Mod settings, D'thorga Factory Additions**.

| Bill | Water a batch | A day at base speed | A batch made with contaminated water |
| --- | --- | --- | --- |
| Cook simple soup | 20 L | 200 L | 25% chance of food poisoning |
| Make mass-produced meals | 10 L | 125 L | 25% chance of food poisoning |
| Prepare simple soup (uncooked) | 40 L | 500 L | No effect: uncooked soup can't carry it, and a pot starts fresh |
| Make baby food | 2 L | about 67 L | No effect |
| Make pumpkin spice coffee | 10 L | 150 L | No effect |

- Kibble, pemmican and survival meals need no water. For scale, a shower uses 50 L and a bath 190 L. Overclocking uses more water a
  day but the same a batch. The figures are authored.
- **Treated and untreated water are safe**, because these bills cook the food (a simplification). **Contaminated water** gives a batch
  made entirely with it a 25% chance of food poisoning; half its water, 12.5%. It is the game's own food poisoning, blended through
  the stack, times your storyteller's setting, and the game's message names contaminated water.
- **Nothing on the food warns you**: watch Dubs Bad Hygiene's contaminated tower alert and the oven's inspect text.
- Dubs Bad Hygiene's **lite mode** has no plumbing, so bills need no water there. Food already poisoned stays poisoned.

## Where to find things

- Machines are under Architect, Factories (Basic factories, Complex factories). Open a machine's **Processes** tab and click **Add
  process**; bills whose research is not done are not listed yet.
- The **deep factory hopper** sits beside the factory hopper; the **automated fabrication bay** beside the machining bay.
- The **Belts may take from here** switch is among a storage building's buttons when you select it (only on your own storage).
- The **corpse fridge** is under Architect, Temperature, after Air conditioning ("[sbz] Fridge").

## Where to read more

The settings and the links for modders are in [D'thorga Factory Additions' README](../../mods/PhobosFactoryAdditions/README.md).

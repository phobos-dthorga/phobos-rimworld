# Farming

**D'thorga Farming** adds machines that work your fields: mark a growing zone as a paddock, and tractors plough and sow it while a
combine harvester cuts it, row by row by themselves, emptying its grain into a chaser bin. Fields can be tested, limed and fed
whether or not you have a machine. [Back to the guide](README.md).

![A combine harvester and a tractor in a golden wheat field at dusk, a farmer at the fence](../../mods/PhobosFarming/About/Preview.png)

![The Reaper combine harvester with its standard grain front](../../mods/PhobosFarming/Common/Textures/Phobos/Farming/Combine/Combine_icon.png)

## The five-minute version

**What it is**: machines that plough, sow and harvest a growing zone you mark as a paddock.

1. **Research mechanised harvesting** (D'thorga tab). Build the **Reaper combine harvester** and a **Garner chaser bin** under
   **Architect > D'thorga > Farming**.
2. Open the combine's upgrades and fit the **standard grain front**.
3. Select a growing zone and press **Machine-worked**.
4. When the crop is ripe, select the combine, press **Harvest a paddock** and pick the paddock.
5. To plough and sow, **research tillage and sowing**, build a **Thane** tractor and an implement, press **Hitch a trailer**, then
   **Plough a paddock** or **Sow a paddock**.

**What bites**: a combine refuses to harvest without a front, and a tractor does nothing without an implement on its hitch. The
grain fronts cut cereals, pulses and oilseeds only: potatoes, hay and cotton stay for hands.

## Read this first (gotchas)

- **Needs Vehicle Framework and D'thorga Framework.**
- **A combine has no front until you fit one**, and refuses to harvest without it.
- **The grain fronts cut cereals, pulses and oilseeds only**: rice, and buckwheat, chickpeas, peas and canola with Vanilla Cooking
  Expanded or Vanilla Plants Expanded. **The corn header** takes corn and sunflowers. Potatoes, hay and cotton stay for hands.
- **Wheat, barley, oats, rye and sorghum stay for hands**: with Vanilla Cooking Expanded they give flour straight from the plant, which
  no combine pours out. A drill still sows them from bought seed grain.
- **Tractors carry or pull an implement; they do nothing alone**, and an implement or a cart moves only on a hitch. Hitch a plough or
  cultivator to the linkage, or a seed drill to the drawbar, and the tractor's order appears.
- **A full combine needs somewhere to empty**: a chaser bin, a field bin or a grain silo near the paddock. **Empty a bin or silo
  before taking it down**: it warns you, and saves 40 heaps at most.

## Using it

### Ploughing and sowing

1. **Research tillage and sowing** (D'thorga tab), and **articulated tractors** for the T400. Build a **Thane** tractor and an
   implement under **Architect > D'thorga > Farming**: every Thane and the cultivator come in two models, under one button.
   **The Thane T400 is built in two halves: leave room behind its blueprint** for the rear half.
2. **Hitch the implement**: select the tractor, press **Hitch a trailer** and pick the implement; a colonist couples it. To pull a cart
   too, press **Hitch behind** on the tractor and pick the cart.
3. **Plough or cultivate**: press **Plough a paddock** or **Cultivate a paddock** and pick the paddock. Weeds, stubble and wild plants
   go; a sown crop never does.
4. **Sow**: **a drill needs seed in its hopper**, some of the crop's own grain or **seed grain** bought from bulk goods traders. Haul
   the stacks next to the drill and press **Load from the ground**, or pour it in from a bin or cart. Hitch the drill and press
   **Sow a paddock**.
5. **By hand**: press **Lower** on an implement and drive the tractor where you like; **Lift** stops it.

**Hands use seed too** (a setting, off by default): on, a colonist sowing grain, peas, oilseeds or corn by hand first takes a handful
from a stockpile, and will not sow that crop without it. Keep some of each harvest back.

### Harvesting

1. **Research mechanised harvesting** (D'thorga tab), and **grain storage** for the silo. Build the **Reaper combine harvester** and a
   **Garner chaser bin** under **Architect > D'thorga > Farming**.
2. **Fit a front.** Open the combine's upgrades and fit the **standard grain front** (6 cells wide). After **wide grain fronts**
   research, the **wide grain front** (8 cells) can replace it. For corn, fit the **corn header** instead. Every upgrade is in
   [the catalogue, with pictures](farming-upgrades.md).
3. **Mark a paddock.** Select a growing zone and press **Machine-worked**. Colonists keep off it. Turn **Hands may help** on to sow it
   by hand.
4. **Harvest.** When the crop is ripe, select the combine, press **Harvest a paddock** and pick the paddock. With nobody aboard, a
   colonist with Drive work comes to take the wheel. **Its tank takes one kind of grain at a time**: pour out what is left of another
   crop first.
5. **It cuts every ripe plant its front covers**, row by row, and leaves unripe plants standing. The driver's harvesting skill sets
   the yield, as by hand.
6. **When its tank is full** it drives to the nearest chaser bin, field bin or silo with room, pours the grain in, and goes back. Tow
   the full bin with any truck, and press **Pour** to empty it onto the ground, where colonists haul it.

| Machine | What it is | Holds |
| --- | --- | --- |
| Reaper combine harvester | Self-propelled, 4 by 9 cells, a 6- or 8-cell front | 9 tonnes of one crop (12 with the tank extension) |
| Garner chaser bin | Towed by any vehicle with a hitch, 3 by 7 cells | 12 tonnes, any crops |
| Field bin | A building, 3 by 3 cells | 25 tonnes, any crops |
| Grain silo | A building, 4 by 4 cells, needs 300 W | 60 tonnes; keeps grain four times as long while powered |
| Thane T60, T130, T400 | Tractors, small to large; the T400 bends in the middle | Implements on the linkage, carts on the drawbar |
| Sillion plough, Tillman cultivators, Coulter drill | Implements, 1 to 4 cells wide, wider with wing extensions | The drill holds 1.5 tonnes of seed |

## Caring for the soil

Cared for in full, a field gives up to three tenths more from a harvest.

**Field care is on by default and never takes anything away**: a paddock nobody cares for gives what the plain game does. Each step
wants goods in a stockpile and growers with time, and **nothing happens until you press its button**.

1. **Select a paddock and open its Soil tab.** It shows what each step adds to the crop you are growing; each row's tooltip says how
   to earn it. With the setting **Every growing zone, not paddocks alone** on, every growing zone has one.
2. **Get a soil test kit**: make one at a drug lab or machining table, or buy one from a bulk goods trader. One does about twenty
   tests. Press **Test the soil**.
3. **If it is sour, press Lime the soil.** Growers spread quicklime and test again every 15 days. About 10 kg does a hundred squares.
   Burn it from limestone blocks at a fuelled smithy or an electric smelter, or a lot of it in
   [D'thorga Chemistry's lime kiln](chemistry.md#burning-lime), or buy it. Wet country is sour; dry country never needs it.
4. **Press Feed the crop.** Growers spread once half of the field is up. The ticks on the Soil tab say which goods they may use:

| Goods | What it feeds | Good to know |
| --- | --- | --- |
| **Urea** (bought, or [made from air and water](chemistry.md#making-fertiliser) with D'thorga Chemistry) | Nitrogen, at once | 20 kg feeds a thousand squares of rice. Rain washes away what is left over, and it slowly sours the soil |
| **Potash** (from wood, at a stove) | Potassium | It stays until a crop takes it, and sweetens a little |
| **Biosolids** (Dubs Bad Hygiene) | Nitrogen slowly, plenty of phosphorus, and humus | Dubs' own work spreads them, and its faster growth still counts. Humus holds on to nitrogen |

Without Dubs Bad Hygiene nothing feeds phosphorus.

5. **Plough between crops** for a little more. Ploughing also burns off some humus. **Peas and chickpeas** need no nitrogen and leave
   some for the next crop.
6. **With D'thorga Signals and Society, write about your fields by post.** [Radio mail](radio-mail.md#answer-a-letter) has the detail.

| Letter | When | What it gives |
| --- | --- | --- |
| **Send our soil readings**, answering a town's news | Once a field has been tested in the last 60 days | The town's next good harvest is likelier for 15 days |
| Ask for **its growers' advice** | A town on rich land that knows you | For 15 days your fields in care at that home give 8% more |

**Rain soaks open fields** (a D'thorga Framework setting, **on by default**, under **Fields**): rain wets the soil outdoors
within the hour, and wet soil makes crops grow faster, never slower. Any growing zone outdoors gains, paddock or not. With Dubs Bad
Hygiene it fills Dubs' own irrigation (its **Rain irrigation** option must be on too), which dries as Dubs dries it; without it, our
own figure dries over the following hours.

### Straw and hay

**Straw**, where a crop leaves any, lies in heaps where each row ends; fit the **straw chopper** to chop it into the field instead.
Only straw is chopped: a second product people can eat is always kept.

**With The Dead Man's Switch - Legion, its Agricultural Frame's extra hay comes only from crops that leave straw** (a setting, on by
default): grains, peas, chickpeas, canola, corn, sunflowers and haygrass. Cabbages, fruit, potatoes and flowers give none. Turn it off
for hay from every plant, as its author made it.

## The wood chipper and its chips

1. **Research electricity** and build a **wood chipper** under **Architect > D'thorga > Farming**. It is 3 by 2 cells, and its
   colonist stands in front of the feed tray, bottom left. It needs 1.5 kW while it works, and a little at rest.
2. **Add a bill**: **Chip wood** turns 10 logs into 10 units of **wood chips**, which weigh the same. Any colonist with Crafting work
   does it; no skill is needed.
3. **Burn the chips** in anything that burns logs, the game's and other mods': one unit burns as long as one log. **Chips rot
   outside faster than logs: keep them under a roof.**
4. **Upgrades**: the **chipper engine** (after Machining) runs it on chemfuel instead; colonists fill its tank. The **feed rollers**
   pull logs from a **hopper** beside the chipper with nobody at it, and drop the chips under the chute, top right. Fill the hopper's
   storage with logs.
5. **Its blades dull** as wood goes through them; its inspect text and **Machine** tab show how far. Dull, after about 30 hours of
   chipping, it works at three quarters of its speed, and blunt, after about 45, at half. A builder with Construction 3 sharpens them
   once they are dull, with no materials. To play without it, switch off **Parts of working machines wear** (Options > Mod settings >
   D'thorga Framework > Fields and weather).
6. **The wood chipper is very loud.** Sleepers in the rooms near it wake, and colonists working right beside it get a small bad mood.
   Another room hears much less of it.

## Mulch

**Select a growing zone and press Mulch** (on its Soil tab too, with field care on). Growers spread wood chips over the field, a
log's chips to a square, and top them up when half have rotted away. The button's tooltip says how much of the field is covered and
what a full cover adds there.

- **With the Soil rules setting off**, mulch works on every growing zone: a full cover adds a fifth to every harvest on that field.
- **With field care on**, it is one more step of care on the fields that have a soil. It keeps the ground from drying out, which
  earns most in dry country and nothing where rain is plenty. As the chips rot over a few seasons they become humus; while fresh
  they hold back a little nitrogen, which they give back as they rot.

## Pulp for paper

**A pulp vat** turns wood chips into the pulp that paper is made of. Build it under **Architect > D'thorga > Farming**: no research, no power.

- **Beat pulp** grinds 10 units of wood chips into 9 of **wood pulp**. A colonist turns its crank; the **vat motor** upgrade (after
  Electricity) turns it two and a half times as fast while it has power, and the crank takes over when the power goes.
- **With Dubs Bad Hygiene the vat needs plumbing with a water tower**, beneath it or against its side: its bills wait without water.
- **It can be heard**: build it away from bedrooms, or with a wall between.
- **Its roll wears**: after about 60 hours of work it grinds slower, and a builder fits new ribs (10 steel).
- **Pulp goes mouldy in about ten days** unless kept cold.

What the pulp is for, from paper to a newspaper of your own, is in [the colony's newspaper](gazette.md) (D'thorga Signals and Society).

## Different from vanilla

| With RimWorld | Here |
| --- | --- |
| People with Plants work sow and cut every growing zone | A zone set to **Machine-worked** is a paddock for your machines |
| Whoever cuts can cut any crop | A combine cuts only what the front it wears was made for |
| The harvest lies on the ground until it is hauled | A combine holds it, and needs a chaser bin, a field bin or a silo to empty into |

<!-- guide covers: PhobosFarming_WoodChipper, PhobosFarming_WoodChips at the-wood-chipper-and-its-chips -->
<!-- guide covers: PhobosFarming_PulpVat, PhobosFramework_WoodPulp at pulp-for-paper -->
<!-- guide covers: Phobos_Tractor*, Phobos_PloughSillion, Phobos_Cultivator*, Phobos_SeedDrillCoulter, PhobosFarming_Seed, PhobosResearch_ArticulatedTractors, PhobosResearch_TillageAndSowing at ploughing-and-sowing -->
<!-- guide covers: Phobos_Combine, Phobos_ChaserBin, PhobosFarming_FieldBin, PhobosFarming_Silo, PhobosResearch_GrainStorage, PhobosResearch_MechanisedHarvesting, PhobosResearch_WideFronts at harvesting -->
<!-- guide covers: PhobosSoilTestKit at caring-for-the-soil -->

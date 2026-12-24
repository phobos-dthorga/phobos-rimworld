# The fine chemicals works: making what does not exist (24 Dec 2026)

**Status (24 Dec 2026):** design only; nothing is built. Its slices are listed in `config/designs/fc.json` (fc-s1 to fc-s16), and three it asks of the shared machine model in `config/designs/ms.json` (ms-s11 to ms-s13). **The owner answered all sixteen cards on 24 Dec 2026** ([their answers](#the-owners-answers-24-dec-2026)): neutroamine is an amine made with neutrons, the agent proposes three molecules for the owner to pick from, and one new card waits, `fc-prisoner-exception`.

**The owner's words**, 24 Dec 2026: "it's for process chemistry buildings and machines for things that don't exist in the real world yet do
inside the game of Rimworld, with neutroamine being one particular thing I wish to target. So let's open the floodgates!" The same day, by card
and in words: penoxycyline, our own Medical's real medicines, luciferium, glitterworld medicine, go-juice and wake-up are all to be covered in
full; the high-technology medicines "need *deeply involved* systems that should perhaps play off each other in certain ways while having few,
unique, parts to each to keep each other just enough different and unique", being "extremely sought after, come from super high-tech worlds, are
super-potent with extreme risks"; the record should "play-off the grimly based and dark nature that the world of Rimworld revolves around ...
to gain an edge over your enemies and even allies as well"; it is to be worked against the other designs; it should "think several generations
ahead"; and "we can perhaps merge the partially built, 'One systems model for vehicles and buildings', into this."

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]** read
in our code on 24 Dec 2026; **[Defs]** from the Def tools on the owner's mod list, 24 Dec 2026; **[R]** said by another record of ours, named
beside it; **[C]** chemistry or history from the agent's own knowledge, **not read at a source for this record, for the owner, a chemist, to
check**, and to be read at a source before any figure of it reaches a Def.

## Read this first

- **Nothing is built, and nothing is promised.** Every row below is a proposal. The first sixteen choices are answered
  ([the owner's answers](#the-owners-answers-24-dec-2026)); one card waits.
- **Neutroamine is already made six ways in the owner's game** [Defs]. A seventh is worth having as chemistry to play.
  **Ours asks more (neutrons, from fission or fusion power) and so makes more** [O, 24 Dec 2026]. It is **a works of general vessels**,
  whose first product is neutroamine and whose later ones are the medicines.
- **Invented substance, real chemistry.** A thing that does not exist gets a declared molecule, and its figures are **estimated the way real
  engineers estimate a compound nobody has measured**. The reaction engine then runs unchanged, atoms balanced.
- **The molecule is drawn once**, before any Def: a save holds a substance by its name and by the mole. **The agent proposes three and the
  owner picks** [O]: an amine, "maybe even a semi-complex one", with neutrons in its making.
- **The works is built on [the one systems model](machine-systems.md)**, not beside it. What it needs that the model lacks is asked of the model.
- **The decent route always exists, and always costs more.** Every dark act is the player's own order, with its whole consequence.
- **Most of the dark rows wait on things not built**: sickness in towns, a person to hold, batch identity. Each row names its wait.
- **A stopping point is planned**: after the first kettle makes neutroamine, play it, and decide whether the rest earns its art and its code.
- **A player's own explicit order may start a dependency that kills when it stops** [O, card `fc-own-order`]; doctors acting by rule
  still never do. The owner added "Prisoners get the exception": what that means is card `fc-prisoner-exception`.

## What is there already

| What | Where | What it means for us |
| --- | --- | --- |
| **Six makers of neutroamine** | Rimefeller's neutroamine refiner; Vanilla Furniture Expanded - Factory's synthesizer, with our Factory Additions' bills for it (from human meat, from neutroaleaves); Farmable Neutroamine; Ushankas Glittertech Expansion's extractor; two recipes of The Dead Man's Switch [Defs] | Supply is solved. None is replaced or patched by this record |
| **Neutroamine itself** | The game's item: worth 6 silver, 0.02 kg, bought and never made in the plain game. Medicine is 1 herbal medicine, 1 neutroamine and 3 cloth at the drug lab; penoxycyline is made there too, worth 18; glitterworld medicine is worth 50 and is Ultra technology [Defs] | The product is **this item**, so every mod's bills take ours |
| **Our own medicines, all from neutroamine at the drug lab** | D'thorga Medical: four vaccines, Prussian blue (1 steel and 1 neutroamine for 2, **the owner's choice** of 22 Nov 2026), vitamin D tablets, anti-sickness tablets, marrow stimulant, a bronchodilator, a burn dressing [Defs, R: Medical's records] | A real route will sit beside these [O], for making them in mass; it is on the back bench (the owner, 24 Dec 2026) |
| **A reaction engine that wants real figures** | Each substance carries a formula of real elements, a heat of formation, an entropy and heat capacities; a reaction whose atoms do not balance is refused at start-up [code: `src/PhobosFramework/Rules/`, `Plants/PlantDefs.cs`] | The real question of this record: neutroamine has none of these |
| **No batch work in that engine** | No charge, hold or discharge; every liquid in a vessel is one mixture; every reaction on a plant's list runs in every vessel; nothing carries over as dirt; no mark for an invented substance [code] | Asked of the shared model, below |
| **Ammonia, hydrogen, carbon dioxide, and two stills** | [D'thorga Chemistry](chemistry.md) slice 1; [fractional distillation](fractional-distillation.md) [R] | The works already makes what an amine needs, and already has its still |
| **One model for every machine** | [Machine systems](machine-systems.md): quantities, flows, stages, parts, wear, one log and alert. "Any new plant arrives already on it." Breakdowns by use, not dice, have their go (slice ms-s10) [R] | No wear, log or alert of our own |
| **A causticiser and a chlorate cell, chosen, not built** | [The submarine's plant](strategic-submarine-plant.md) [R] | The causticiser is one of the works' vessels |
| **Fume hoods at drug benches, design only** | [Ventilation and hydrogen](ventilation-and-hydrogen.md) [R] | The clean room and the fume hood are one subject |
| **An analyser bench with no assay** | [Analyser bench](analyser-bench.md): design only; medicine "record it, decide later" [O] [R] | A new row there, AB8 |
| **Batch certificates waiting for a design** | [Mail and data connections](mail-and-data-connections.md), MD4: "A quality or contamination model needs its own design" [R] | **This record is that design** |
| **thermo and chemicals** | Caleb Bell's libraries, MIT, chosen on 6 Dec 2026 for real figures; "the game never loads the library" [R: [third-party libraries](third-party-libraries-2026-12-06.md)] | The likely tool for estimates too; whether they carry the methods below is **not confirmed** |
| **Towns with apothecaries, brewhouses and chemical works** | [World industry](world-industry.md)'s hall kinds; neutroamine is in its chemicals family [R, Defs] | Towns can make these goods, and one day use them on the player |

## The four questions, for the whole record

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Make the medicines the rim only ever buys, from limestone, air, water and what lives; hold a thing others badly want |
| **What it stops them doing** | Trusting a batch nobody tested; running one vessel for everything without cleaning it. Nothing a colony without the works does today |
| **How it changes the way they play** | A chemist's care shows in every batch; a key ingredient is worth a journey; what you make changes how towns deal with you |
| **Who else notices** | Patients, the doctor, the chemist; prisoners; traders and towns; raiders who have seen the works; the gazette; allies |

## Part one: things that do not exist

### Three tiers (FC1)

| Tier | What it is | Examples | How we treat it |
| --- | --- | --- | --- |
| **1. A real thing with a game name** | Ordinary chemistry | Chemfuel (other mods'); lime, urea, ammonia (ours) | Real substances, real figures |
| **2. An invented molecule of real atoms** | A structure we draw, made of ordinary groups | Neutroamine, penoxycyline, go-juice, wake-up | A declared formula; figures **estimated**; real reactions up to the last step |
| **3. Physics we do not have** | Machines too small to see, patterns from glitterworlds | Luciferium's mechanites, glitterworld medicine's active part | **A closed step, never explained**: a seed is multiplied, a pattern is followed. The vessel round it is ordinary and honest |

**In scope for tier three** [O, card `fc-tier-three`]: luciferium, glitterworld medicine **and the mech serums** (healer and resurrector). The
agent had left the serums out as archotech that no honest step reaches; the owner put them in, so each gets a closed step of its own (FC51,
not designed).

Left out, and said so: real street drugs, which are other mods' items (ours stay with invented molecules and real medicines); psychite,
smokeleaf and ambrosia, which are plants and cooking [A].

### The rows

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| FC2 | **An invented substance says so** | A mark on the substance Def, `invented`, beside its `source`. The guide, the modder pages and the tools show it; its `source` names the method that gave each figure | **Lets** a reader tell at once what is measured and what is ours. **Stops** an estimate passing for a measurement. **Noticed by** the in-game guide, the reference site | One Def field, read by the checks | None |
| FC3 | **Its figures are estimated, never typed** | Heat of formation and entropy by Benson's group additivity; heat capacity and boiling point by Joback's method [C: the usual methods for an unmeasured compound]. A tool in phobos-modkit takes the molecule's groups and prints the Def's figures | **Lets** the engine work out heat, yield and where a reaction stops, as for lime. **Stops** a figure chosen to make a recipe come out | A kit tool, run when a molecule is drawn; nothing in play | None |
| FC4 | **The gate holds the two together** | A gate step works the estimate again and refuses a Def whose figures differ | **Stops** drift between the drawing and the Def | One check | None |
| FC5 | **The molecule is drawn once** | Its formula and structure are fixed before the first Def ships. A formula of real atoms will match real compounds; **the structure is what is ours** | **Stops** a redrawn molecule changing the weight of every stored batch | A decision, not code | Low: a late change is an incompatible one |

**What the name means** [O, card `fc-name`, 24 Dec 2026]: **"amine" is an amine, and "neutro" is neutrons.** The owner's words: "we start
from an amine, maybe even a semi-complex one ^ ^ Perhaps given the 'neutro' as well, we could use that as a sign that neutrons are involved and
therefore, we could use fusion/fission power as a source of those and given the likely energy/resource demands and all the other neutroamine
mods out there and how they work, to give ours balance, we'll simply make ours produce more in the end."

What follows from that, each still to be designed with the three proposed molecules (slice fc-s1):

- **The works makes the amine by ordinary chemistry; neutrons finish it** [A, the agent's reading of the owner's words]. The neutron step is
  then the route's invented, closing step (FC17).
- **What neutrons really do** is change a nucleus, not a bond: a neutron taken up makes a heavier form of the same element, and the
  radiation with it can break and remake bonds [C]. Whichever the proposals use must be said plainly, marked as ours where it is ours.
- **Where a colony gets neutrons** is open [A]: the owner named fission and fusion power. Rimatomics, whose reactors are on the owner's
  list, would be an optional tie; D'thorga Chemistry needs D'thorga Framework alone [R], so a source of our own is wanted too. Sources of
  ours in other records: the plutonium of [the carried generator](rtg-carried.md), and the survey truck's californium-252 logging source
  ([the survey truck](vehicle-survey-truck.md)), each small. **A neutron source near people is a radiation risk**, to be graded with it.
- **Balance** [O]: the route costs more power and more to build than any other mod's maker, and so gives more neutroamine a batch.

The agent's three earlier readings, none chosen: the neutral free base of an amine; a neutral scaffold for many medicines; a carrier.

**A worked example of the atoms only**, with a stand-in formula, C4H11NO, **which is not the proposal**: the agent proposes three molecules
and the owner picks (card `fc-molecule`). From the works' own gases, before any neutron step:

4 CO2 + NH3 + 11 H2 → C4H11NO + 7 H2O. Carbon 4 and 4; nitrogen 1 and 1; hydrogen 25 and 25; oxygen 8 and 8.

At the item's 0.02 kg [Defs] and this formula's 89.1 g a mole, one vial is 0.22 mol: **about 40 g of carbon dioxide, 5 g of hydrogen and 4 g
of ammonia in, and 28 g of water out**. The gas holder's 3 kg of hydrogen [R: [chemistry](chemistry.md)] would be some 600 vials. The figures
change with the real molecule; the lesson holds: **hydrogen, not ammonia, is what a vial costs**. No heat or yield is given here, as those
come from the estimate (FC3) and are never typed.

## Part two: the works

### What it asks of the one systems model

The owner asked whether the model could be merged into this. **The owner's answer [O, card `fc-model-slices`]: build the works on the model,
and keep the two records and their lists apart.** The model serves vehicles, the computers kit and the submarine, and its slice ids are never reused. What the works
needs is mostly something the model already has words for:

| The works needs | In the model's terms | Asked as |
| --- | --- | --- |
| Batch steps: charge, hold, discharge | **Stages** that fire effects, in a set order | MS21, slice ms-s11 |
| Dirt left behind, and cleaning | A **quantity** that builds up and is drained | MS21 |
| A culture's health and its drift | A quantity with flows, that can also die | MS22, slice ms-s12 |
| What a machine made, when, and from what | A **lot**, written to the one log | MS23, slice ms-s13 |
| A kettle's jacket, the cold store | The heat system, as it is | Nothing new |
| How clean the room is | An input the room supplies | An input class |
| Wear and breakdowns | Slice ms-s10, as it stands | Nothing new |

**Two things stay on the reaction side** [code]: two liquid layers in one vessel, and a reaction kept to one vessel.

**The first works slice does not wait on the model's cost line** [O, card `fc-wait-cost`: "Build it, measure after"; the owner is making
performance recordings meanwhile]. The agent had leaned to wait: the vehicles' side ran at four times its budget on 10 Dec 2026, and no
works has ever stood in the owner's save [R: machine systems]. So the kettle is measured as soon as it stands (slice ms-s6's cost line).

**Later, because of this**: a vessel aboard a vehicle, a boat or a gravship (FC47). The model's record already says "a vehicle's boiler could
carry one later".

### The vessels (FC6 to FC16)

Every vessel is general: it serves any product whose steps fit it. That keeps the count of pictures down, since each wants a map picture and a
painted cutaway, with no stand-ins [R: [building systems](building-systems.md)]. **Nine new pictures** for the whole of parts two and three
[A], against one for every product otherwise.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| FC6 | **Stepped work** | A machine works through named steps, each with its conditions: charge, heat, hold, cool, discharge, clean. The chemist starts a batch; the steps then follow by themselves while their conditions hold | **Lets** a batch be a thing with a beginning and an end. **Stops** nothing. **Changes** a works from a river to a rhythm. **Noticed by** the Machine tab, the log | The model's (MS21); a look once a rare tick | None |
| FC7 | **The jacketed kettle** | A stirred, glass-lined vessel with a jacket for heating and cooling: the general reactor | **Lets** any liquid step be done. **Noticed by** the room (heat, fumes) | A plant on the model | Moderate: a runaway (FC24) |
| FC8 | **The amination bed** | A hot tube of catalyst: alcohol and ammonia in, amines and water out [C] | **Lets** nitrogen from our own ammonia go into a carbon skeleton. **Changes** what the converter is worth | A plant; its catalyst a part | Low |
| FC9 | **The mixer-settler** | Two liquids that will not mix, stirred and left to part. **An amine moves to the water as acid is added, and back to the oil with lime or lye** [C]. Drawn as two coloured layers | **Lets** a product be pulled out of a mess. **Stops** selling the mess. **Noticed by** the cutaway, the waste tank | A plant, and **two liquid layers in the engine** | Low: solvent that leaks and burns |
| FC10 | **Crystalliser and filter** | Cool the liquor, grow crystals, filter and dry them | **Lets** a solid, weighed product. **Changes** how pure it is, by how slowly it was cooled | A plant | Low |
| FC11 | **The fermenter** | A stirred tank of broth and a living culture, with air, kept warm and clean | **Lets** living things do the chemistry. **Stops** nothing. **Changes** what meat, grain and sugar are worth. **Noticed by** the room, the cook | A plant; its culture a quantity (MS22) | Low; a spoiled broth is lost |
| FC12 | **Campaigns and cleaning** | A vessel makes one product at a time. Changing product, or leaving it dirty, carries dirt into the next batch, where it lowers the make or spoils it. Cleaning takes a hauler, water and time | **Lets** one small works make many things. **Stops** switching for nothing. **Changes** the week's plan | The model's quantity | Low |
| FC13 | **A lot** | What one batch became: what it is, when and where it was made, from what, at what conditions, and what its assay found. **Kept only on our own high-end goods**: cultures, seeds and the potent medicines. **The game's neutroamine stays plain**, so stacks merge, pipes carry it and other mods' bills take it [O, card `fc-lots`] | **Lets** a fault be traced (MD4) and a bad batch exist. **Stops** nothing for plain goods. **Noticed by** the doctor, the buyer, the log | MS23, and a small comp on those goods; goods of different lots do not stack | Low |
| FC14 | **The assay** | A sample of the batch to the analyser bench (its new row AB8): what it is, how much, and what else is in it. Slow, exact, and harms nobody | **Lets** the player know before anyone swallows it. **Changes** what the analyser bench is for | A bill at the bench; waits on AB1 | None |
| FC15 | **Handedness** | Many molecules come in two mirror forms, and the body wants one [C]. The plain route makes both: **half the make is the wrong hand**, to throw away or send round again | **Lets** skill and equipment double a works. **Stops** nothing | A share on the reaction | None |
| FC16 | **The key** | What makes one hand only: **a catalyst** of rare metal ([CH16](chemistry.md)), or **an enzyme from a culture** [C: both are real ways]. **Research gives a poor key; a found one is better** [O, card `fc-key`: "Both"]. The better kind is **found** in an old works ([CH36](chemistry.md)), **bought** from an exotic trader, or **earned** by joint research, which may give a thing [O, card `fc-culture-result`]. How much poorer the researched key is, is not set | **Lets** the rim's one missing piece be a story. **Changes** why to travel. **Noticed by** traders, towns, raiders | An item, a part and a lot of its own | Low; worth stealing |

**The in-world answer to an old question** [A]: why does no rim colony make neutroamine well? It lacks neutrons, and it lacks a good key: its
own research gives only a poor one.

### Three routes to neutroamine (FC17 to FC19)

Each is real chemistry until its last step, where the invented molecule is closed.

```mermaid
flowchart LR
  K[Lime kiln] --> CO2[Carbon dioxide]
  H[Hydrogen cell] --> H2[Hydrogen]
  CO2 --> M[Kettle: methanol]
  H2 --> M
  M --> A[Amination bed]
  NH3[Ammonia converter] --> A
  A --> X["Kettle: closing step (invented)"]
  X --> S[Mixer-settler]
  S --> C[Crystalliser or still]
  C --> N[Neutroamine]
  S --> W[Waste liquor]
```

| # | Route | The real part [C] | The invented part [A] | Feeds | Why choose it |
| --- | --- | --- | --- | --- | --- |
| FC17 | **From the works** (built first [O, card `fc-first-route`]) | Carbon dioxide and hydrogen to methanol over a copper catalyst; methanol and ammonia to a mix of three amines, the unwanted ones sent round again | The step that builds the skeleton and closes the molecule: **the neutron step** [O: neutrons; its design is open] | Limestone, air, water, power, and neutrons | Needs no other mod and no farm: the fertiliser works grown one step |
| FC18 | **From living things** | Protein broken to amino acids; an amine split off each by taking its acid group away. The amine from the amino acid lysine is called **cadaverine**, after where it was first found | The culture that makes ours, not that one | Meat, fish, insect meat, grain | Cheap, slow, and fits the bills other mods already offer |
| FC19 | **From a plant** | Acid and base extraction, as alkaloids are won from leaves | That neutroaleaf holds it | Neutroaleaves, where Farmable Neutroamine is active | The mixer-settler's show-piece |

### The products (FC20 to FC22)

| # | Row | What it is | Needs |
| --- | --- | --- | --- |
| FC20 | **Penoxycyline** | An invented molecule. Its nearest real medicine is doxycycline [R: [Medical's round two](medical-care-round-two.md)], which is made from a fermented antibiotic by a step with hydrogen over a metal catalyst [C]. So: fermenter, then kettle, then crystalliser. Medical's rule already gives it in an outbreak [R] | FC11; our hydrogen; CH16 |
| FC21 | **Go-juice and wake-up** | Invented molecules from neutroamine, each one more kettle step. Not medical, so Medical's care rules never give them [R: [care needs](medical-care-needs.md)] | FC7 |
| FC22 | **The real ones, beside today's recipes** | **Prussian blue**: an iron salt and a ferrocyanide, 4 FeCl3 + 3 K4Fe(CN)6 → Fe4[Fe(CN)6]3 + 12 KCl; the ferrocyanide was first made from blood, potash and iron [C]. **Vitamin D**: a compound from wool grease, changed by ultraviolet light and then by gentle heat, the same atoms before and after [C]; a lamp in a vessel, as water splits only between a cell's plates. **Potassium iodide**: iodine from seaweed ash [C], only where Rimatomics, whose item it is, is active | **Beside today's recipes, as the way to make them in mass** [O, card `fc-real-routes`]; **on the back bench** by the owner's word of 24 Dec 2026. Prussian blue's recipe is the owner's choice |

### Who works it (FC23)

The working chemist already keeps a machine adjusted [R: building systems]. Here they also **start each batch and take its sample**. Loading,
cleaning and mending stay haulers' and builders' work. A batch nobody starts is not made; a batch nobody samples is not known.

### What goes wrong (FC24, FC25)

| # | Row | What it is | Four questions, short | Risk and setting |
| --- | --- | --- | --- | --- |
| FC24 | **A runaway batch** | A reaction that gives off heat, in a kettle whose cooling fails or was never enough: the heat speeds it, and it runs away. The US Chemical Safety Board's investigation of T2 Laboratories (2007) is the lesson [C: to be read before use] | **Lets** cooling, batch size and care matter. **Stops** scaling a recipe up for nothing. **Noticed by** the whole room, once | **High**: a building and people at once. Setting **Batches that can run away**, **off** [A] |
| FC25 | **Solvent, fumes and waste** | Solvent that leaks burns, as the tank farm's does: no setting (the owner, 16 Dec 2026). Amines stink and solvent fumes harm, through the gases we have. Waste liquor and spent broth start a plume in the ground, as [chemistry's part two](chemistry.md) | **Changes** where the works stands, and what is done with a drum of waste | Leak and burn: always. Fumes: as **Chemical leaks**. Plumes: as chemistry's presets |

## Part three: medicines from high-technology worlds

**One spine, one heart each** [O: "few, unique, parts to each"; the shape is A].

```mermaid
flowchart TB
  subgraph Spine [The shared spine]
    CR[Clean room] --- BK[Broth kitchen] --- AS[Assay] --- SF[Sterile filling] --- CS[Cold store]
  end
  BK --> LC["Mechanite culture (luciferium's heart)"]
  BK --> TA["Template assembler (glitterworld medicine's heart)"]
  LC -->|spent culture| TA
  TA -->|sterile carrier| LC
  LC -.->|stray mechanites| TA
  LC --> SF
  TA --> SF
```

### The spine (FC26 to FC29)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| FC26 | **The clean room** | A room judged by the game's own cleanliness and by who walks through it, with a fume hood's air [R: ventilation]. Its figure is an input to every vessel inside | **Lets** care for a room pay. **Stops** making potent things in a corridor. **Noticed by** the cleaner, the batch | An input class; read once a rare tick | None |
| FC27 | **The broth kitchen** | Makes the feed every culture and assembler eats, from sugar, protein and salts | **Lets** one feed serve several hearts. **Changes** what the farm grows | The kettle, in a campaign of its own | Low |
| FC28 | **Sterile filling** | The made thing, measured into doses, sealed | **Lets** a batch become goods with a lot. **Stops** selling from the vat | A small plant | Low |
| FC29 | **The cold store** | Keeps cultures, seeds and filled doses. **A power cut warms it, and a warmed culture dies** | **Lets** a backup seed be kept. **Changes** what a battery is for. **Noticed by** the grid, the alert | Heat, as the model has it; the stored-charge rule's warnings | **Moderate**: a slow loss the player is warned of. On |

### Two hearts (FC30 to FC35)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk and setting |
| --- | --- | --- | --- | --- |
| FC30 | **Luciferium's mechanite culture** | Mechanites are machines, not germs, and no drug chemistry touches them [R: Medical's round two]. **They copy themselves in a feed, and only from a living seed.** Starting a culture costs a dose of luciferium, which someone may need this week. What the vessel does is ordinary: warmth, feed, air, time. What the mechanites do is closed | **Lets** a colony keep one of its own alive without a trader. **Stops** nothing. **Changes** the worth of a single dose. **Noticed by** the dependent, the doctor, every raider who learns of it | The culture itself: low. What it can do: FC34, FC35 |
| FC31 | **Lineage and drift** | Each generation of a culture copies the last, not the first, so it drifts: a little weaker, or a little wrong. A culture has a name, a history and a count of generations; a seed kept cold from an early generation is the way back | **Lets** a strain become an heirloom. **Stops** running one vat for ever unwatched. **Noticed by** the assay, the patient records | A drifted dose that harms: **high**, within the setting below |
| FC32 | **Glitterworld medicine's template assembler** | Builds the medicine's active part from a **pattern** brought from a glitterworld. The pattern wears with each use, as a catalyst tires. It is found, bought or earned, as the key is | **Lets** the best medicine be made in small lots. **Changes** what a worn pattern is worth | Low |
| FC33 | **They feed each other** | Spent mechanite culture is the assembler's best raw stuff; the assembler's sterile carrier is what makes a luciferium dose keep | **Lets** two lines be worth more than twice one. **Changes** the layout: they want to be close | None |
| FC34 | **They endanger each other** | Sharing a room saves a second clean room and risks **stray mechanites in another line's batch**: a dose of medicine that begins a dependency in whoever takes it | **Stops** the cheap layout being free. **Noticed by** the assay, if it was done; the patient, if it was not | **High**: a person, and hard to see. Setting **Potent medicines can go wrong**, **off** [A] |
| FC35 | **An escape into the room** | A broken culture vessel lets its mechanites into the air of the room, where the unprotected take a dose | **Changes** who may enter, and in what | **High**, within the same setting |

| FC51 | **The mech serums** | Healer and resurrector serums, in scope by the owner's answer [O, card `fc-tier-three`]. **Not designed**: each needs a closed step and a heart of its own, kept unlike the other two ("few, unique, parts to each" [O]) | To be written with its design | To be graded with its design |

**All of part three follows from conditions the player could have read**: the room's figure, the culture's generation, the assay. Never dice
(the shared rule). Glitterworld Medicine Production already makes the medicine by a plain bill in the owner's game; ours stands beside it.

## Part four: dealings

**One rule [A]: the decent route always exists, and always costs more**: slower, dearer, or a machine not owned yet. So nobody is forced into
cruelty, and desperation does the tempting. Each act below is the player's own order, with its whole consequence, as pouring waste in the river
is ([CH34](chemistry.md)). **Each dark act has a setting of its own** [O, card `fc-dark-settings`: "One each"]: a trial on a person, a living
host, the leash, a spoiled batch sold. Whether each starts on or off was not asked; the agent's default [A] is **on**, since each only ever
happens by the player's own order, for the owner to revise when the first is built. **Cruelty wins on speed and loses on something the player
cares about** [O, card `fc-cruelty`], so that it stays a choice.

| # | Row | What it is | The edge | The cost | Waits on |
| --- | --- | --- | --- | --- | --- |
| FC36 | **The trial ladder** | Three ways to learn whether a batch is good: the assay (days, harms nobody); **an animal** (a day, tells less); **a person** (by morning, tells all). Medical's rule that animals never get anything addictive is kept [R] | Time | The animal; or the person, their mood, the colony's beliefs, and a body to explain | FC14; card `fc-own-order` for a person |
| FC37 | **A living host** | A mechanite culture grows faster and truer in a person than in a vat | Speed, and less drift | Someone kept as equipment; they are dependent from the first day | Card `fc-own-order` |
| FC38 | **Stimulants as policy** | Wake-up for a shift, go-juice for a client's levies ([CS10](client-states-wars-diplomacy.md): levies are real people) | Work done, fights won | The game's own addictions and overdoses, at scale; levies who die are gone from their towns [R] | FC21 |
| FC39 | **The cure withheld** | A town is sick and the colony holds the cure. Give it, sell it at the market's price, or name a price | Silver, goodwill, a treaty | Towns remember, and their friends hear | **A measure of sickness in towns** (living economy's slice 2, not designed); spread between people (Medical's slice 4); a stated way past the price band of 0.8 to 1.5 [R] |
| FC40 | **The leash** | A leader made dependent on luciferium, their supply rationed | A hold no treaty gives | If it comes out, or the supply fails, that faction is lost for good | **A person to hold**: no faction leader has health today; new entries in the trust ledger (DS7); card `fc-own-order` [R] |
| FC41 | **The spoiled batch** | A drifted or tainted lot, sold or given to an enemy, or to a friend grown too strong | A rival weakened | Traced to the colony by anyone who can really assay it; the player always sees what came of it (MA11: "Nothing's happening invisibly to them" [O]) | FC13; a ledger entry for it ([FA12](faction-attacks.md)) |
| FC42 | **Witnesses** | A deed is known by who really saw it: the chemist who was ordered, a prisoner later released, a visitor who stood in the room, the colony's own gazette | None: this is the price of the rest | Honest data: no deed is found out by a roll | The gazette's story kinds; patient records that travel (X12) [R] |
| FC43 | **Both ways** | Towns with an apothecary or a chemical works may do the same to the player: sell a drifted lot, withhold, even leash one of the player's people. The assay bench is then a defence | None: it is the world answering | Bought medicine can no longer be trusted unread | **High**: setting **Others deal as you do**, **off** [O, card `fc-both-ways`]; world industry's dealings slice (`wi-s6`) |
| FC44 | **The works as a prize** | Raiders who live by raiding come for a culture or a key **they have really seen** ([FA16](faction-attacks.md), FA24: "Unknown is no target") | None | Hiding the works must work | The storyteller keeps the clock; one gate for strikes (FA110) [R] |
| FC45 | **Stealing a seed** | A caravan at another town's works takes its culture | Years of work skipped | A ledger entry, if seen | **Allowed** [O, card `fc-seed-theft`: "Yes"], designed with this record's dealings. It goes past the owner's earlier answer that a caravan at a place may "see and trade" (card `wi4-visit`), by their later word; `wi-s7` |

**Medical's rule is kept**: doctors acting by rule never start a dependency that kills when it stops [R: care needs]. **The player's own
explicit order may** [O, card `fc-own-order`: "Yes, by explicit order only"], with its whole consequence and no net beneath it, so FC36's last
rung, FC37 and FC40 may be designed. The owner added "Prisoners get the exception >:D"; the agent does not know which exception is meant, and
asks (card `fc-prisoner-exception`). Until then the rows are designed for a prisoner, which every reading allows.

## Generations ahead

The owner asked for several generations of thought. Beyond what the rows already carry:

| # | Thing | Why it matters later |
| --- | --- | --- |
| FC46 | **A check of every batch's atoms** | Atoms in equal atoms out, for every lot, read from a save (`query-save.py checks`). The owner's test list can then accept works rows **by proof** |
| FC47 | **A vessel aboard** | A laboratory truck, the submarine, a gravship carrying a kettle or a cold store, once the model's host allows it. Recorded, not designed |
| FC48 | **A mock-up page first** | A page that runs the real rules, as the fertiliser works' did, before a vessel is drawn or built |
| FC49 | **Keys and patterns as world goods** | Towns known for one; a hall that names a single good ([world industry's](world-industry.md) slice 3 says none does yet) |
| FC50 | **Other games** | The estimator and the gate step are phobos-modkit's; stepped work, lots and living quantities are game-free rules in the model. The owner's Project Zomboid chemistry mods could use the same estimator |

## What each other record gains

The cards were answered on 24 Dec 2026. Each record still carries one line pointing here, and its own rows change with the slice that
builds them. Changed with the answers: [machine systems](machine-systems.md) (the model keeps its own record; the first kettle does not wait
for the cost line), [care needs](medical-care-needs.md) (what the lethal-dependency rule covers) and [joint research](radio-data-links.md) (a
result that is a thing).

| Record | What it would gain |
| --- | --- |
| [Chemistry](chemistry.md) | A slice for the works; links at CH16, CH34 and CH36; its "what is there already" row on neutroamine |
| [Machine systems](machine-systems.md) | MS21 to MS23 and slices ms-s11 to ms-s13 (written with this record) |
| [Building systems](building-systems.md) | A pointer at BS14: batch work, cleaning and lots come through the model |
| [Analyser bench](analyser-bench.md) | AB8, assaying a batch (written with this record, design only) |
| [Mail and data connections](mail-and-data-connections.md) | MD4 names this record as the batch-quality design it waits for |
| [Medical's round two](medical-care-round-two.md) | A pointer beside "Machines, not germs" |
| [Care needs](medical-care-needs.md) | A sentence on what the lethal-dependency rule covers (written 24 Dec 2026, on the owner's answer to `fc-own-order`) |
| [Mail and data from anywhere](remote-mail-and-data.md) | Cross-link rows: an unassayed dose, a culture host, a dependency on a chart that travels |
| [Third-party libraries](third-party-libraries-2026-12-06.md) | thermo and chemicals as the estimator, once confirmed |
| [Cross-links](soft-dependency-crosslinks.md) | "Luciferium stays out" narrowed to Luciferium Expansion in Factory Additions, which is what the owner decided on 28 Oct 2026 |
| [Fractional distillation](fractional-distillation.md), [tank farm](tank-farm.md), [the submarine's plant](strategic-submarine-plant.md), [ventilation](ventilation-and-hydrogen.md), [farming production](farming-production.md) | The stills reused; solvent tanks; the causticiser as a works vessel; the clean room and fume hood as one subject; wool grease, sugar and bran as feeds |
| [Living economy](living-economy.md) | The sickness measure, free of any other mod, that FC39 waits on |
| [Client states](client-states-wars-diplomacy.md) | A dependency part beside loyalty, or a stated reason it stays outside; trust ledger entries; a sickness call; stimulants for levies |
| [Faction attacks](faction-attacks.md) | Reasons "poisoned" and "cut off"; the works as a kind of target; learning by assay |
| [World industry](world-industry.md) | Halls and places that hold a key; FC43's dealings in `wi-s6`, behind their setting, off [O]; FC45, stealing a seed, in `wi-s7`, allowed [O] |
| [Living region](living-region.md), [mail answers](radio-mail-answers.md), [gazette](colony-gazette.md) | A town's sickness remembered; a plague letter with priced replies; story kinds for a cure given or withheld |
| [Joint research](radio-data-links.md) | A result that is a thing, not research points (its DL75): given at a project's end and never bought [O, card `fc-culture-result`], so "Nothing is traded" stands |

## Where it lives

- **D'thorga Chemistry** holds the substances, reactions, vessels and their pictures; it still needs D'thorga Framework alone [R]. Medical,
  Rimatomics, Farmable Neutroamine and the rest are optional ties, each in its own folder and its own row of the tie-in register.
- **D'thorga Framework** holds stepped work, living quantities and lots (the model), and the rules of dealings, which are not chemistry.
- **phobos-modkit** holds the estimator and its gate step.
- **Goods the Framework's tables must know** (cultures, seeds, keys, patterns) each need a row in `config/trade-stock.json` when made.

## Cost to run

Stated before anything is made; nothing is measured.

| Work | How often | Cost |
| --- | --- | --- |
| A vessel in a step | Once a rare tick (250 ticks), as every plant | A few sums more than today's vessel; the step is one comparison |
| A culture | The same look | Two or three quantities |
| A lot | Written when a batch ends | A few saved fields on those goods only |
| The clean room's figure | Once a rare tick for each room with a vessel | One read of the room |
| **Every tick, every cell** | **Never** | None |

**Saved:** each vessel's step and contents, each culture's generation and health, each lot. **Removing the mod** takes its vessels, cultures and
lots; goods of the game's own kind stay, plain.

## An order of slices (agent's default)

| Slice | What | Rows | Waits on |
| --- | --- | --- | --- |
| **ms-s11** | Stepped work in the model | MS21 | A go |
| **fc-s1** | Invented substances: the mark, the estimator, the gate step, neutroamine's molecule | FC2 to FC5 | **Three proposed molecules and the neutron step's design, for the owner's pick**; thermo and chemicals installed |
| **fc-s2** | **The first kettle**: neutroamine from the works' own gases, with the amination bed and the chemist's batch | FC6 to FC8, FC17, FC23 | fc-s1, ms-s11; measured after it stands, not before [O] |
| | **Stop here and play it** | | The owner's verdict |
| fc-s3 | Parting and purifying: mixer-settler, crystalliser and filter, campaigns; routes two and three | FC9, FC10, FC12, FC18, FC19 | Two liquid layers in the engine |
| fc-s4 | Lots and the assay | FC13, FC14 | ms-s13; the analyser bench's AB1 |
| fc-s5 | Handedness and the key: a poor one researched, a better one found, bought or earned | FC15, FC16 | fc-s3 |
| fc-s6 | The fermenter; penoxycyline, go-juice, wake-up | FC11, FC20, FC21 | ms-s12 |
| fc-s7 | The real medicines, made in mass | FC22 | **On the back bench** [O, 24 Dec 2026] |
| fc-s8 | The spine | FC26 to FC29 | fc-s4 |
| fc-s9 | Luciferium | FC30, FC31, FC34, FC35 | fc-s8; card `fc-prisoner-exception` |
| fc-s10 | Glitterworld medicine, and the two lines together | FC32, FC33 | fc-s9 |
| fc-s11 | Runaways, fumes and waste | FC24, FC25 | fc-s2 |
| fc-s12 | Dealings at home | FC36 to FC38, FC42 | fc-s4; card `fc-prisoner-exception` |
| fc-s13 | Dealings with the world | FC39 to FC41 | The sickness measure; a person to hold; fc-s4; card `fc-prisoner-exception` |
| fc-s14 | Both ways, the works as a prize, stealing a seed | FC43 to FC45 | `wi-s6`, `wi-s7` |
| fc-s15 | The mock-up page | FC48 | A go; best before fc-s2 |
| fc-s16 | A check of atoms; a vessel aboard; keys as world goods | FC46, FC47, FC49 | Later |
| fc-s17 | The mech serums: a closed step each for healer and resurrector serum | FC51 | Not designed; fc-s10 |

**What a next game would need:** its own vessels, rooms and pictures, and its own list of products. The estimator, the steps, the lots and
the living quantities come as they are.

## The owner's answers (24 Dec 2026)

All sixteen cards were answered by the owner on the Decisions page on 24 Dec 2026. Every option offered is listed, the agent's lean first;
where the owner wrote words, they are quoted whole.

| Card | Question | Options offered | Answer [O] |
| --- | --- | --- | --- |
| `fc-name` | What does "neutroamine" mean in the world? | The neutral free base of an amine · A neutral scaffold for many medicines · A carrier for other drugs | **None of the three, in the owner's words**: "Given that there is 'amine' within the name, I suggest we start from an amine, maybe even a semi-complex one ^ ^ Perhaps given the 'neutro' as well, we could use that as a sign that neutrons are involved and therefore, we could use fusion/fission power as a source of those and given the likely energy/resource demands and all the other neutroamine mods out there and how they work, to give ours balance, we'll simply make ours produce more in the end." |
| `fc-molecule` | Who draws neutroamine's molecule? | The owner draws it · The agent proposes three, the owner picks · The agent draws it | **The agent proposes three, the owner picks**, with the same words as above: an amine, maybe a semi-complex one, with neutrons in its making |
| `fc-estimates` | How are an invented molecule's figures found? | Estimated by named methods, through a kit tool, held by the gate · Authored by hand and marked so · No figures: a fixed recipe outside the engine | **Estimated by named methods** |
| `fc-lots` | Which goods remember their batch? | Only our own high-end goods; the game's neutroamine stays plain · Everything the works makes, neutroamine too · Nothing: no batch identity | **Only our own high-end goods** |
| `fc-real-routes` | Real routes for Prussian blue, vitamin D and potassium iodide? | Beside today's drug lab recipes · Replace the recipes when the works is active · Leave them as they are | **Beside today's recipes, and on the back bench**: "Actually, given that, we'll put these on the backbench for now. But when we do come around to these, which we eventually will, this will be the manufacturing route for producing a mass-amount instead to balance things in the end." |
| `fc-first-route` | Which route to neutroamine first? | From the works' own gases · From living things · From neutroaleaf | **From the works' own gases** |
| `fc-key` | How is the key (catalyst, culture, pattern) come by? | Found, bought or earned; never researched alone · Researched, at a high cost · Both | **Both**: research gives a poor key; a found one is better |
| `fc-own-order` | May the player's own order start a dependency that kills when it stops? | Yes, by explicit order only, with its whole consequence; doctors by rule never · Only for a prisoner, never a colonist or an ally · Never, by any route | **Yes, by explicit order only**: "Prisoners get the exception >:D". What the exception is, is asked again (card `fc-prisoner-exception`) |
| `fc-dark-settings` | Do the dark acts have settings? | One setting for the lot, on, since each is the player's own order · None, as pouring waste in the river · One each | **One each** |
| `fc-cruelty` | How should cruelty weigh against the decent route? | Faster, and worse in another way · Simply better, with its consequences · Never better in any way | **Faster, and worse in another way** |
| `fc-both-ways` | May towns deal with the player as the player may with them? | Yes, behind its own setting, off · Yes, always · No: only the player | **Yes, behind its own setting, off** |
| `fc-seed-theft` | May a caravan steal a culture from another town's works? | Not yet: recorded for the visits slice · Yes · Never | **Yes** |
| `fc-culture-result` | May joint research with a town give a thing (a culture, a pattern)? | Yes, as a new kind of result, given and not traded · Only research points, as today · Only bought | **Yes, as a new kind of result** |
| `fc-tier-three` | Which things of unknown physics are ever in scope? | Luciferium and glitterworld medicine · Those and the mech serums · None: invented molecules only | **Those and the mech serums** |
| `fc-wait-cost` | Does the first kettle wait for the model's cost line? | Yes, wait for the timing run · Build it, measure after | **Build it, measure after**: "I've been making plenty of performance recordings in the meantime already and am planning more today." |
| `fc-model-slices` | Where do the model's new needs live? | In the model's own record and list, built on by the works · Folded into this record · In the reaction engine alone, beside the model | **In the model's own record and list** |

**Where the owner chose against the agent's lean**: the name and who draws the molecule; the key (both); a setting for each dark act; seed
theft (yes, now); the mech serums (in); the first kettle (built before the cost line).

### What waits now

In `config/decisions.json`:

| Card | Question | Options |
| --- | --- | --- |
| `fc-prisoner-exception` | On `fc-own-order` the owner wrote "Prisoners get the exception". Which is meant? | **An order may start one on anyone, and on a prisoner it costs less blame** · Only a prisoner may be ordered; never a colonist, guest, ally or leader · Anyone by order, and a prisoner needs no order: Medical's rule does not protect them |

Not cards yet, and the next work on this record (slice fc-s1): **three proposed molecules with their estimated figures, for the owner to pick
from**, and with them **the neutron step**: what the neutrons do to the amine, and where a colony gets them.

## Limits and unknowns

- **Everything marked [C] is unsourced** and is the agent's own: the owner is asked to correct it, and each is read at a source before use.
- **Whether thermo and chemicals carry the estimating methods was not confirmed.** If not, the estimator is ours to write from the methods' papers.
- **Group methods are rough**: an estimated heat of formation can be out by tens of kilojoules a mole [C]. The record's claim is honesty about
  how a figure was got, not accuracy.
- **What neutrons do to an amine, and where a colony gets them, is not designed.** Neutrons change nuclei, not bonds [C]; the proposals must
  say honestly which part is real and which is ours.
- **A person to hold** (FC40) does not exist in the game as we use it: no faction leader has health. It may prove too much to build.
- **Lots on goods** are untried: how they behave in stockpiles, caravans, trade and other mods' bills is not read.
- **Not read**: how the game's cleanliness is best turned into one figure; whether Ideology's precepts can be read for a trial on a person;
  how other mods' luciferium (Ushankas Luciferium Expansion, on the owner's list and not marked for 1.7) would meet ours.
- **Whether it is fun** is unknown until the first kettle is played, which is why the order stops there.

## Sources

- **Read for this record** [code, Defs, R]: our own code and Defs; the owner's mod list through the Def tools; the records linked above.
- **Not read for this record; from the agent's memory, to be read before any use** [C]: Benson's group additivity and Joback's method;
  methanol from carbon dioxide and hydrogen, and methylamines from methanol and ammonia, as industry runs them; cadaverine from lysine;
  6-aminopenicillanic acid; doxycycline's making; Prussian blue's history (Diesbach, about 1706) and its reaction; vitamin D from wool grease
  under ultraviolet light; iodine from seaweed ash (Courtois, 1811); one-handed catalysts (the 2001 Nobel Prize in Chemistry) and enzymes
  (Savile and others, Science, 2010, for sitagliptin); the US Chemical Safety Board on T2 Laboratories (2007).
- **Other authors' mods** are named for what their Defs hold in the owner's game; none endorses this record.

# The fine chemicals works: making what does not exist (24 Dec 2026)

**Status (1 Jan 2027):** part built, and **designed game first, in the whole record** [O]: play decides a chain's shape, chemistry
names it. **Built:** invented substances and the estimator (fc-s1); nuclear steps (fc-s18); borate ore, batch work and the leaching tank
([fc-s20](#fc-s20-as-built-30-dec-2026)); the other three boron machines and carbide ([fc-s21](#fc-s21-as-built-1-jan-2027)); neutrons and the
neutroamine kettle ([fc-s19, fc-s2](#fc-s19-and-fc-s2-as-built-1-jan-2027)). **Planned, with a go:** the fermenter, the extractor and asphodel, then runaway batches ([their part](fine-chemicals-medicines.md)).
Dealings and mech serums have none. No card waits.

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

- **The whole record is designed game first** [O, 30 Dec 2026, card `fc-game-first`]: play decides a chain's shape, chemistry names it, and no
  design waits on a figure being read at a source. Read [the note](#game-first-from-30-dec-2026) before planning any slice of it; the three newest
  plans (fc-s19, fc-s20, fc-s2) are written that way, and **every sketch below is judged by what it asks of a colony when its own plan is written**.
- **`fc-s1`, `fc-s18` to `fc-s21` and `fc-s2` are built (1 Jan 2027): the whole road from borate ore to neutroamine. [The next part](fine-chemicals-medicines.md)
  (FC75 to FC99) plans runaway batches, medicines and living cultures; where it and a row below differ, it is the newer.** Every other row below is a proposal. The first sixteen choices are answered
  ([the owner's answers](#the-owners-answers-24-dec-2026)), and sixteen more since; no card waits.
- **Neutroamine is already made six ways in the owner's game** [Defs]. A seventh is worth having as chemistry to play.
  **Ours asks more (neutrons, from fission or fusion power) and so makes more** [O, 24 Dec 2026]. It is **a works of general vessels**,
  whose first product is neutroamine and whose later ones are the medicines.
- **Invented substance, real chemistry.** A thing that does not exist gets a declared molecule, and its figures are **estimated the way real
  engineers estimate a compound nobody has measured**. The reaction engine then runs unchanged, atoms balanced.
- **The molecule is drawn once**, before any Def: a save holds a substance by its name and by the mole. **The agent proposes three and the
  owner picks** [O]: an amine, "maybe even a semi-complex one", with neutrons in its making. **The owner picked the lithium amine**
  [O, 24 Dec 2026]: ../a boron cage with an amine on it, one boron atom split by a neutron into lithium and helium.
- **The works is built on [the one systems model](machine-systems.md)**, not beside it. What it needs that the model lacks is asked of the model.
- **The decent route always exists, and always costs more.** Every dark act is the player's own order, with its whole consequence.
- **Most of the dark rows wait on things not built**: sickness in towns, a person to hold, batch identity. Each row names its wait.
- **A stopping point is planned**: after the first kettle makes neutroamine, play it, and decide whether the rest earns its art and its code.
- **A player's own explicit order may start a dependency that kills when it stops** [O, card `fc-own-order`]; doctors acting by rule
  still never do, **except to prisoners**: a prisoner brings less blame and needs no separate order [O, card `fc-prisoner-exception`].

## What is there already

| What | Where | What it means for us |
| --- | --- | --- |
| **Six makers of neutroamine** | Rimefeller's neutroamine refiner; Vanilla Furniture Expanded - Factory's synthesizer, with our Factory Additions' bills for it (from human meat, from neutroaleaves); Farmable Neutroamine; Ushankas Glittertech Expansion's extractor; two recipes of The Dead Man's Switch [Defs] | Supply is solved. None is replaced or patched by this record |
| **Neutroamine itself** | The game's item: worth 6 silver, 0.02 kg, bought and never made in the plain game. Medicine is 1 herbal medicine, 1 neutroamine and 3 cloth at the drug lab; penoxycyline is made there too, worth 18; glitterworld medicine is worth 50 and is Ultra technology [Defs] | The product is **this item**, so every mod's bills take ours |
| **Our own medicines, all from neutroamine at the drug lab** | D'thorga Medical: four vaccines, Prussian blue (1 steel and 1 neutroamine for 2, **the owner's choice** of 22 Nov 2026), vitamin D tablets, anti-sickness tablets, marrow stimulant, a bronchodilator, a burn dressing [Defs, R: Medical's records] | A real route will sit beside these [O], for making them in mass; it is on the back bench (the owner, 24 Dec 2026) |
| **A reaction engine that wants real figures** | Each substance carries a formula of real elements, a heat of formation, an entropy and heat capacities; a reaction whose atoms do not balance is refused at start-up [code: `src/PhobosFramework/Rules/`, `Plants/PlantDefs.cs`] | The real question of this record: neutroamine has none of these |
| **No batch work in that engine** | No charge, hold or discharge; every liquid in a vessel is one mixture; every reaction on a plant's list runs in every vessel; nothing carries over as dirt; no mark for an invented substance [code] | Asked of the shared model, below |
| **Ammonia, hydrogen, carbon dioxide, and two stills** | [D'thorga Chemistry](chemistry.md) slice 1; [fractional distillation](chemistry.md#fractional-distillation-crude-oil-split-into-its-cuts-in-dthorga-chemistry-13-dec-2026) [R] | The works already makes what an amine needs, and already has its still |
| **One model for every machine** | [Machine systems](machine-systems.md): quantities, flows, stages, parts, wear, one log and alert. "Any new plant arrives already on it." Breakdowns by use, not dice, have their go (slice ms-s10) [R] | No wear, log or alert of our own |
| **A causticiser and a chlorate cell, chosen, not built** | [The submarine's plant](../archive/strategic-submarine-plant.md) [R] | The causticiser is one of the works' vessels |
| **Fume hoods at drug benches, design only** | [Ventilation and hydrogen](ventilation-and-hydrogen.md) [R] | The clean room and the fume hood are one subject |
| **An analyser bench with no assay** | [Analyser bench](../signals-and-defence/analyser-bench.md): design only; medicine "record it, decide later" [O] [R] | A new row there, AB8 |
| **Batch certificates waiting for a design** | [Mail and data connections](../mail-and-data/mail-and-data-connections.md), MD4: "A quality or contamination model needs its own design" [R] | **This record is that design** |
| **thermo and chemicals** | Caleb Bell's libraries, MIT, chosen on 6 Dec 2026 for real figures; "the game never loads the library" [R: [third-party libraries](../tools-and-code/third-party-libraries-2026-12-06.md)] | The likely tool for estimates too; whether they carry the methods below is **not confirmed** |
| **Towns with apothecaries, brewhouses and chemical works** | [World industry](../world/world-industry.md)'s hall kinds; neutroamine is in its chemicals family [R, Defs] | Towns can make these goods, and one day use them on the player |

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

What follows from that; **the three proposed molecules and the neutron step are [below](#the-neutron-step-three-molecules-to-pick-from-24-dec-2026)**:

- **The works makes the amine by ordinary chemistry; neutrons finish it** [A, the agent's reading of the owner's words]. The neutron step is
  then the route's invented, closing step (FC17).
- **What neutrons really do** is change a nucleus, not a bond: a neutron taken up makes a heavier form of the same element, and the
  radiation with it can break and remake bonds [C]. Whichever the proposals use must be said plainly, marked as ours where it is ours.
- **Where a colony gets neutrons** is open [A]: the owner named fission and fusion power. Rimatomics, whose reactors are on the owner's
  list, would be an optional tie; D'thorga Chemistry needs D'thorga Framework alone [R], so a source of our own is wanted too. Sources of
  ours in other records: the plutonium of [the carried generator](../archive/rtg-carried.md), and the survey truck's californium-252 logging source
  ([the survey truck](../archive/vehicle-survey-truck.md)), each small. **A neutron source near people is a radiation risk**, to be graded with it.
- **Balance** [O]: the route costs more power and more to build than any other mod's maker, and so gives more neutroamine a batch.

The agent's three earlier readings, none chosen: the neutral free base of an amine; a neutral scaffold for many medicines; a carrier.

**A worked example of the atoms only**, with a stand-in formula, C4H11NO, **which is not the proposal**: the agent proposes three molecules
and the owner picks (card `fc-molecule`). From the works' own gases, before any neutron step:

4 CO2 + NH3 + 11 H2 → C4H11NO + 7 H2O. Carbon 4 and 4; nitrogen 1 and 1; hydrogen 25 and 25; oxygen 8 and 8.

At the item's 0.02 kg [Defs] and this formula's 89.1 g a mole, one vial is 0.22 mol: **about 40 g of carbon dioxide, 5 g of hydrogen and 4 g
of ammonia in, and 28 g of water out**. The gas holder's 3 kg of hydrogen [R: [chemistry](chemistry.md)] would be some 600 vials. The figures
change with the real molecule; the lesson holds: **hydrogen, not ammonia, is what a vial costs**. No heat or yield is given here, as those
come from the estimate (FC3) and are never typed.

## The neutron step: three molecules to pick from (24 Dec 2026)

**Design only; nothing is built.** The owner's words, 24 Dec 2026: "I'm thinking that in the future, chemistry can include not only the
change of bonds, but also the change of atomic weights as you proceed through a reaction ^ ^", and "even if we have to game-ify it to an
extent, I think this would be something fun to explore". And, of the colony's coast: "My colony is near the ocean too, which has plenty of
D2O :)". The pick was card `fc-molecule-pick`; four more cards went with it.

**All five were answered by the owner on 24 Dec 2026** [O] ([the answers](#the-owners-answers-24-dec-2026)):

- **Neutroamine is molecule 3, the lithium amine.** With it the owner asked for more: "Maybe we can include our excavator and the like,
  along with its diggable layer, for some interesting ore refining chemistry? The reward for the player going through all this is greatly
  increased production/yields." That is [boron from the ground](#boron-from-the-ground-fc60-to-fc62), below.
- **A small share of a vial is turned** (FC59).
- **Neutrons come from a fusor, a sealed source and the research reactor tie** (FC58).
- **Heavy water is got all three ways**: the cell's upgrade, a building of its own, and bought (FC57).
- **The key is what steers** (FC52).

The table of three molecules is kept as it was offered, so the pick can be read against what it was chosen over.

New marks in this part: **[L]** a figure read on 24 Dec 2026 from the installed libraries (thermo 0.6.1, chemicals 1.5.2, RDKit 2026.09.3),
whose own sources are named beside it; the rest as above.

### The idea (FC52)

**Real chemistry builds an amine; a real nuclear reaction changes one atom in it; and one invented skill, steering, keeps the molecule whole
while that happens.** [A]

- **It already happens at the edges** [C]. An atom in a molecule that catches a neutron recoils and can tear out of its bond (the
  Szilard-Chalmers effect, 1934); the recoiling "hot" atom can force its way into a new bond; and a bond made with a muon can pull two nuclei
  close enough to fuse. So the record's earlier line, that neutrons change nuclei and never bonds, was too strong: the recoil changes bonds.
- **Why it is not routine**: a bond is worth a few electron-volts and a nuclear change a few million [C]. Today the event mostly destroys the
  molecule round it. **Steering that energy is the invented part**, and it is the same thing as the key (FC16): the poor key researched at
  home steers badly, the found one well [O, 24 Dec 2026, card `fc-steering-key`: "Yes, the key is what steers"].
- **A tier of its own**, between an invented molecule and physics we do not have: **real chemistry and real nuclear physics, joined by one
  invented skill.**

### What the engine needs (FC53 to FC55)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| FC53 | **An isotope in a formula, and the neutron in the step** | A formula may name a nuclide (boron-10, carbon-14, heavy hydrogen). The neutron is named only in a nuclear step's own change, given by a source, and is never a substance in a vessel [O, card `fc-neutron-held`, 30 Dec 2026] | **Lets** a reaction say which atom is changed. **Stops** nothing. **Noticed by** the guide, the modder pages | The formula reader and the table of weights (`Substance.cs`) [code] | None |
| FC54 | **A nuclear step balances protons and neutrons** | Today the gate refuses a reaction whose atoms do not balance. A step marked nuclear may change an element, and must balance two deeper counts: protons, and protons with neutrons together | **Lets** an element change mid-reaction, honestly. **Stops** a step that makes matter from nothing | One more check at start-up | None |
| FC55 | **Its heat comes from published nuclear masses** | As a chemical step's heat comes from heats of formation, a nuclear step's comes from the mass lost, read from a published table of atomic masses [C: such tables exist; which one is to be read] | **Lets** the vessel's heat be worked out, never typed. **Changes** what cooling a works needs | A small table of the nuclides we use | The heat itself: FC59 |

A nuclear step runs **only in a vessel that has neutrons**. (This line used to add "the one-vessel rule already asked of the engine". **No such rule is in the code, and no slice owns it** [code, read 30 Dec 2026]: every reaction of a plant runs in every vessel of it that is not a store. [The plan for fc-s18](#the-plan-for-fc-s18-30-dec-2026) keeps a nuclear step to its vessel another way.)

### The three molecules (FC56)

Each is a real nuclear reaction [C: from memory; each read at a source before use]. What the libraries hold is marked [L].

| | **1. The heavy amine** | **2. The turned amine** | **3. The lithium amine** |
| --- | --- | --- | --- |
| **The amine made first** | A cage amine of the adamantane kind: 1-aminoadamantane, C10H17N, 151.3 g a mole [L] | A cage with two nitrogens: 1,4-diazabicyclo[2.2.2]octane, C6H12N2, 112.2 g a mole [L] | A boron cage with an amine on it: an aminocarborane, C2B10H13N, about 159 g a mole [C] |
| **The nuclear step** | Hydrogen catches a neutron and becomes heavy hydrogen | One nitrogen-14 catches a neutron and becomes **carbon-14**, throwing off a proton, which stays as the new carbon's hydrogen | One boron-10 catches a neutron and splits into **lithium-7 and helium-4** |
| **Balanced** | 1H + n → 2H. Protons 1 and 1; all 2 and 2 | 14N + n → 14C + 1H. Protons 7 and 7; all 15 and 15 | 10B + n → 7Li + 4He. Protons 5 and 5; all 11 and 11 |
| **Neutroamine is then** | The same cage with heavy hydrogens | **Quinuclidine with one carbon-14**: C6H12N2 + n → C7H13N. The cage at the heart of quinine, the old malaria medicine [C] | The cage opened by one corner, holding lithium: C2B9LiH13N, and helium off |
| **Does an element change?** | No: the same element, heavier | **Yes, in place** | **Yes**, and a gas leaves |
| **Is the product radioactive?** | No | **Yes.** With every molecule turned, one vial would hold about 11 curies of carbon-14 [C: from 62.4 millicuries a millimole]. It works only if a small share is turned (FC59) | No: both products are stable |
| **By-product** | None | None | **Helium**, for the [weather station](../world/weather-station.md)'s balloons. **Withdrawn, 30 Dec 2026**: with a small share turned a batch gives a few thousandths of a gram, and even every molecule turned would give 37 g. It is counted in the atoms and is never a supply ([fc-s2's plan](#what-the-second-round-found)) |
| **Its figures** | Estimate only: no measured heat of formation in the library; Joback gives -8.8 kJ a mole [L] | **Measured, no estimate needed**: heats of formation of +76.1 and -4.3 kJ a mole for the gases (NIST Chemistry WebBook, through chemicals) [L] | **None**: Joback's method has no boron groups, and the library holds no figure for the cage [L]. Figures would have to come from a paper, or be authored |
| **Why it would be a medicine base** | Bonds to heavy hydrogen break more slowly, so a drug lasts longer; a medicine of this kind is approved [C] | A cage no ordinary route reaches from that feed; the antimalarial tie suits penoxycyline | Lithium is a medicine and boron with neutrons is a cancer treatment [C] |
| **Weak point** | **With heavy water from the sea it needs no neutrons**: plain chemistry swaps the hydrogens (FC57). It becomes the route without neutrons | Every vial and all its waste is radioactive | Boron is a new raw good (none in the owner's game [Defs]); and it cannot meet the owner's answer that figures are estimated by named methods |

**The owner picked molecule 3** [O, 24 Dec 2026]. **Its figures are still to be found**: the card said they "would come from a paper, or the
turned amine is taken", and no paper is read yet ([the figures](#the-lithium-amines-figures), below, where the owner's answer is).

**The agent's lean as it was offered [A]: molecule 3 if its figures can be read from published measurements of the cage; otherwise molecule 2.** Boron is the
one element here that neutrons change cleanly: stable products, a useful by-product, and a feed that catches neutrons so readily it shields
its own vessel [C]. But the tools serve molecule 2 best: both its molecules are real and measured, so nothing about it is estimated at all,
and it is the truest to "an element changes mid-reaction". Molecule 1 is the gentlest and, with the sea at hand, hardly needs the step.

**What the libraries taught on the first day** [L]:

- **thermo's Joback method works** on a molecule drawn for RDKit, and gives heat of formation, free energy, boiling and melting points and heat
  capacity. **It has no Benson method**: that one is ours to write, or to leave out.
- **Joback is poor for cage amines.** For the two cages with measured values it was out by 78 and by 44 kJ a mole (+154.2 against +76.1; +39.5
  against -4.3). So the estimator (FC3) **uses a measured value wherever the library has one, and says how far its method misses on measured
  relatives of the molecule**.
- **It cannot estimate anything with boron.**
- **Chemistry against nuclear, for molecule 2**: the bonds' share of the step is about 80 kJ a mole; the nucleus's is about 60 million [L, C].

### The lithium amine's figures

**Nothing here is a figure we may use yet.** What was found on 24 Dec 2026, by another session's one pass of searching, which the agent has
not read at the sources itself [C]:

| Thing | What was found |
| --- | --- |
| The bare cage (ortho-carborane, C2B10H12) | DECHEMA's DETHERM database lists measured heats of combustion and of formation (solid and gas); the values were not shown. The NIST Chemistry WebBook gives only its heat of sublimation, 65.4 kJ a mole, citing Pilcher and Skinner (1983) and Miroshnichenko and others (1976): two leads for a heat of formation, not read |
| The cage with its amine (C2B10H13N), and the lithium product | Nothing found |
| Boric acid and boron trioxide | **Measured and in the chemicals library**: boric acid, solid, -1094.3 kJ a mole; boron trioxide, solid, -1273.5. So the ore end of the route can have real figures |
| A warning | **chemicals 1.5.2 gives wrong formulas for some boron cages** (C2H2B10 for ortho-carborane, B10 for decaborane): never take a formula or a weight for a boron cage from it without a check |

The way to the figures was put as a choice [card `fc-boron-figures`; the agent's lean first]. **The owner's answer is the first: measured
for the cage, estimated for the rest** [O, 24 Dec 2026, by two steps]. On the Decisions page the owner first chose "Take the turned amine
after all". Then, told in the session that asked what that meant (no helium, and every vial faintly radioactive), the owner said: "Let's
go back to how it was then" [O, passed on by that session], on a way back worded as: "Its figures would be measured for the bare cage, if
the papers can be read, and estimated for the rest." **So the turned amine was chosen for a short while and set aside; the Decisions
page's saved answer to this card is not the last word.** The molecule is not switched by an agent.

**Where nothing is published, a figure may be authored** [O, 24 Dec 2026, passed on by that session, after it reported leads for the
bare cage and nothing for the amine or the lithium product]: "It's okay if you can't find anything more, I did say some gameification is
fine ^ ^". So, in order: **a measured value where a paper gives one; an estimate from measured relatives where a named method can; an
authored figure for the rest; each marked as what it is** in the Def's `source` and in the estimator's note. The owner, the same day: "The only reason I changed was the lack of published research" [O, passed on].

**Leads to the cage's figures, found later the same day by that session from search summaries; neither paper is opened, and no figure
here may be used until it is read** [C]:

- **Measured, gas**: a 1972 review by Zakharkin in Pure and Applied Chemistry (volume 29, page 513) is summarised as giving the
  ortho cage about -110 kJ a mole (-26.4 kcal).
- **Computed, gas**: a University of Toronto study of the three cages by a high-level method is summarised as giving the ortho cage
  about -134 kJ a mole (-31.97 kcal). The two differ by some 23 kJ a mole, which is itself a measure of how far a method misses.
- **Measured relatives** for a difference method: DECHEMA lists entries for the cage with a methyl, a methanol and an acid group; their
  values were not shown.
- **Formulas**: PubChem gives the same wrong formula for the cage as the chemicals library (C2H2B10); NIST and DECHEMA give C2H12B10.
- **A quantum chemistry program on the owner's PC** was raised as a named method for the amine and the lithium product. The owner did not
  take it up, and authored figures are allowed, so it is not asked for.

The choice, as offered:

| Option | What it means |
| --- | --- |
| **Measured for the cage, estimated from it for the rest** (the lean) | Read the bare cage's heat of formation at its papers. Work out the amine and the lithium product from it by a named difference method: what an amine group adds, taken from measured pairs of other compounds. The estimator says how far that method misses on measured relatives, as FC3 asks |
| **Authored, and marked so, for this one molecule** | Quicker, and against the owner's answer that figures are estimated by named methods |
| **Take the turned amine after all** | Wholly measured; every vial faintly radioactive; boron from the ground is then dropped |

### Heavy water from the sea (FC57)

**The design is now [fc-s19's plan](#the-plan-for-fc-s19-30-dec-2026)** (30 Dec 2026): heavy water is what the fusor drinks, at an authored cost,
got the three ways the owner chose. What follows is where that came from.

A tonne of seawater holds about 33 g of heavy hydrogen, nearly all of it in water with one heavy atom, not two [C]. Any water holds almost as
much; the sea's gift is that it never runs out.

**Heavy water was first made at scale as a by-product of splitting water for ammonia fertiliser** (Norsk Hydro's plant at Vemork [C]): ordinary
hydrogen leaves a cell first, so the water left behind grows richer. Our works has that cell feeding that converter. So heavy water is **an
upgrade to the hydrogen cell** [A]: a cascade that keeps the enriched water, drawn on the cell as the upgrade rule
asks. Vemork was raided in 1943 for exactly this [C], which suits the works as a prize (FC44).

| Lets | Stops | Changes | Who notices |
| --- | --- | --- | --- |
| A colony by any water make fuel for a neutron source, and molecule 1 without neutrons | Nothing | What the hydrogen cell's waste water is worth | The cell's picture; raiders who have seen it |

**The owner chose all three ways** [O, 24 Dec 2026, card `fc-heavy-water`: "All three of your suggestions ^,==,^"]:

| Way | What it is | Its place [A] |
| --- | --- | --- |
| **The cell's upgrade** | As above: a little, as a by-product of hydrogen the works makes anyway | The first and the cheapest; slow |
| **A building of its own** | A heavy water plant: tall exchange towers that pass water against a gas, hot and cold, so the heavy hydrogen gathers [C: the real large plants worked so, with hydrogen sulphide, a poison gas] | Much more, for much power and a real hazard; one more picture and cutaway |
| **Bought** | From a trader or a town that makes it | For a colony far from water, or in a hurry. **Needs a row in `config/trade-stock.json` when built**, as every new good does |

With the lithium amine picked, heavy water's one use at the works is **fuel for the fusor** (FC58); molecule 1 is not made.

### Where the neutrons come from (FC58)

**The design is now [fc-s19's plan](#the-plan-for-fc-s19-30-dec-2026)** (30 Dec 2026): the same three sources, set out as three tiers of cost
and danger, with the dose and the shielding that make them worth fearing.

| Source | Needs | Strength | Real basis [C] |
| --- | --- | --- | --- |
| **A fusor** (ours) | Much power, and heavy hydrogen from FC57 | Weak in truth; ours by the Framework alone | A real tabletop device that fuses heavy hydrogen and gives neutrons, never net power |
| **A sealed source** (ours) | Bought or salvaged: the [survey truck](../archive/vehicle-survey-truck.md)'s californium, or plutonium with beryllium ([the carried generator](../archive/rtg-carried.md) uses plutonium) | Tiny: a trickle for a first batch | Real well-logging and laboratory sources |
| **Rimatomics' Research Reactor** (a tie) | That mod active, which it is in the owner's game [Defs] | Strong | Real research reactors exist to supply neutrons |
| **A pile of our own on natural uranium** (later, recorded only) | Heavy water lets uranium work without enriching it | Strong | Treads on Rimatomics' ground: not proposed |

- **Lets** the works' strongest route exist. **Stops** running it beside the bedrooms. **Changes** what spare power, and a research reactor,
  are for. **Noticed by** whoever stands near, the doctor, the alert.
- **Risk: moderate** [A]. A neutron source gives a dose to people near it, slowly, and the player is warned. Our radiation model gives one
  dose for gamma rays and neutrons together, and already says steel is poor against neutrons [R: [nuclear strike effects](../world/nuclear-strike-effects.md)];
  so shielding is water, wax or boron, never steel. Setting **Neutron sources give a dose**, **on** [A].
- **The owner chose the first three rows** [O, 24 Dec 2026, card `fc-neutron-source`]: the fusor, the sealed source and the research
  reactor tie. The pile of our own stays recorded only.

### How much is turned, and the heat (FC59)

**This is where it must be game-ified, and the record says so plainly.**

- **The rate.** One vial with every molecule turned wants a tenth to a fifth of a mole of neutrons: about what a large power reactor makes in
  several minutes [C, rough]. A fusor makes a vanishing fraction of that. **The rate is ours, set for play.**
- **The heat.** With every molecule turned, one vial's nuclear steps give off about 3 megawatt-hours for molecule 2 and about 9 for
  molecule 3 [C, rough, from the reactions' energies].

So a choice, which the owner made: **a small share** [O, 24 Dec 2026, card `fc-turned-share`]. As it was offered:

| Option | What it means |
| --- | --- |
| **A small share is turned** (the lean) | One molecule in some thousands takes the step; the rest is the plain amine that carries it. A vial's heat is a kettle's, and molecule 2's vial is faintly radioactive, not deadly. The turned share is what an assay reads (FC14) |
| **Every molecule is turned** | The vessel is a boiler: it must be cooled hard, and could give power back. Molecule 2 is then too radioactive to be a medicine |
| **The heat is left out** | The step is a closed one, as tier three: no sums, and the honest check of FC54 still holds |

**Balance** [O]: the route costs more power and more to build than any other mod's maker, and gives more a batch. **The long way is
rewarded with yield** [O, 24 Dec 2026]: "The reward for the player going through all this is greatly increased production/yields." **A
batch gives about three times the best other maker's** [O, 24 Dec 2026, card `fc-yield-size`]. **The figure is 75, one full stack, for a
batch of about a day** [O, 30 Dec 2026, a card with [fc-s2's plan](#the-plan-for-fc-s2-30-dec-2026); authored, and set again once the first
kettle is played]. **The record's earlier "about 18 against Factory Additions' 6" was wrong by the day and is withdrawn**: that mod's bill
gives 6 in 4,800 ticks, which is about 75 a day if the machine is kept fed, so 18 a day would have made the hardest route the slowest in
the game [Defs, worked 30 Dec 2026]. Its other bills give 5 from 25 neutroaleaves in about 5,000 ticks [Defs]; Rimefeller's refiner is not
read. **What ours asks instead of meat** is the cage, the works' own gases, a day, a chemist and a neutron source.

### Boron from the ground (FC60 to FC62)

**The design is now [fc-s20's plan](#the-plan-for-fc-s20-30-dec-2026)** (30 Dec 2026): four stages, not the seven below, chosen so that each asks
the colony for something different. The chain of seven stands as the real chemistry it was drawn from.

**Design only.** The owner's words with the pick, 24 Dec 2026: "Maybe we can include our excavator and the like, along with its diggable
layer, for some interesting ore refining chemistry?" Asked which ground was meant, the owner answered the same day, in the session that
asked: **"Surface ore, with deep ore as a second source ^ ^"** [O, passed on by that session]. Boron-bearing soil was offered and not chosen.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| FC60 | **Borate ore in the hills** [O] | A mineable ore in rock, as steel and jade are: mined by hand or by [the excavator](../vehicles/vehicle-excavator.md), which already works ore through the game's own mining marks and loads its truck [R] | **Lets** a colony feed the works from its own hillside. **Stops** nothing. **Changes** which hills are worth a road. **Noticed by** the miner, the excavator's driver | One ore Def and its picture; the game's own map generation places it. No code of ours [A] | Low: one more ore on new maps. How common is authored, and open |
| FC61 | **Borate ore deep down** [O] | The same ore as a deep lump, found by [the survey truck](../archive/vehicle-survey-truck.md) or a ground scanner and drilled by [the drill rig](../archive/vehicle-drill-rig.md) or a deep drill | **Lets** a colony with no ore in its hills still make it, and a worked-out hill go on. **Stops** nothing | One entry in the game's own list of deep ores. **No second grid**: the drill rig's record warns one would be "a value loop waiting to happen and a save burden" [R] | Low |
| FC62 | **Refining: from ore to the cage** | A chain of the works' own vessels, below | **Lets** the works make the cage neutroamine is built on. **Stops** a colony with no acid, chlorine or power. **Changes** what sulphuric acid and chlorine are for. The [cell hall](cell-hall.md) makes chlorine since Chemistry 0.49.0 | Reactions in data on vessels the works has; the boranes ask a sealed line of their own | **High** in the middle: the boron hydrides burn in air and are poisons [C]. Leak and burn need no setting here (the owner, 16 Dec 2026) |

**The chain** [C, from the agent's memory; each step read at a source before use]. Each line balances.

| Step | Reaction | Notes |
| --- | --- | --- |
| 1. Leach | Ca2B6O11·5H2O + 2 H2SO4 + 6 H2O → 2 CaSO4·2H2O + 6 H3BO3 | Colemanite, a real borate ore, with sulphuric acid: boric acid in solution, **gypsum filtered off** (a by-product for plaster). The works' kettle and filter |
| 2. Dry | 2 H3BO3 → B2O3 + 3 H2O | Heat alone gives boron trioxide, a glass |
| 3. Chlorinate | B2O3 + 3 C + 3 Cl2 → 2 BCl3 + 3 CO | Hot, with carbon and chlorine: boron trichloride, a fuming gas, and carbon monoxide to burn or vent |
| 4. To the hydride | Boron trichloride and a metal hydride give diborane, B2H6 | Which hydride is to be chosen at a source. **Diborane catches fire in air** |
| 5. Build the cage's frame | 5 B2H6 → B10H14 + 8 H2 | Diborane heated with care gives decaborane; the hydrogen goes back to the works |
| 6. Close the cage | B10H14 + C2H2 → C2B10H12 + 2 H2 | With acetylene and a helper that is recovered: the carborane cage |
| 7. The amine | The cage gains its amine group: C2B10H13N | The amine neutroamine is made from, before its neutron |

- **It suits the owner's ask.** Steps 1 and 2 are ore refining as mines do it. Steps 3 to 6 are the deep and dangerous part, and have a
  history: boron hydrides were made by the tonne in the 1950s as a jet fuel, which burned with a green flame and was given up [C].
- **Only one boron atom in five is the kind that catches a neutron** (boron-10) [C]. With a small share turned, the ore need not be
  enriched; an assay reads the share that was.
- **Every step is a batch of its own** [O, 24 Dec 2026, card `fc-boron-chain`], and **the dangerous steps stay**: "I want to keep the
  dangerous boron steps XD" [O, passed on by the session that asked].
- **The first kettle** (fc-s2) needs the cage, so it waits on this chain too. That lengthens the way to the stopping point, by the
  owner's choice of the full chain.
- **Not read**: Realistic Ore Generation, on the owner's list, and how it would place a new ore; world industry's mines as places
  ([slice 4](../archive/world-industry-slice-4.md)), where a town might sell borate ore or boric acid.

### The rows, gathered

| # | Row | Slice |
| --- | --- | --- |
| FC52 | The idea: bonds by chemistry, one atom by a nuclear step, steering invented | fc-s1 |
| FC53 to FC55 | Isotopes and the neutron; the balance of protons and neutrons; heat from nuclear masses | fc-s18 |
| FC56 | The molecule, by the owner's pick | fc-s1 |
| FC57, FC58 | Heavy water; neutron sources and their dose | fc-s19 |
| FC59 | The share turned, and the heat | fc-s18 |
| FC60 to FC62 | Borate ore in the hills and deep down; refining it to the cage | fc-s20, fc-s21 |

## fc-s1 as built (30 Dec 2026)

**Built**: phobos-modkit 1.360.0 (the estimator), D'thorga Framework 0.1001.0 (the mark and the sources), D'thorga Chemistry 0.29.0 (the sources of its 24
substances, and neutroamine's three molecules). **Nothing a player can do changes**, and no setting is added. The plan below stands except where this part
corrects it. Marks as in the plan: [O] the owner, [A] the agent's choice for the owner to revise, [R] read at its source on 30 Dec 2026, [S] a search
summary only, [L] the libraries as run on the owner's PC.

### What was built

| Piece | Where | What it does |
| --- | --- | --- |
| **The mark and the sources** (FC2) | `PhobosSubstanceDef` in `src/PhobosFramework.Plants/PlantDefs.cs`; the rule in `Rules/SubstanceSources.cs` | `invented`, `structure` (SMILES) and `sources`: one for each figure, `Measured`, `Estimated` or `Authored`. A config error where a word is not backed, or an invented substance's figure has no source. The older one line still serves another mod's real compound |
| **The estimator** (FC3) | phobos-modkit, `substance-estimate` | `estimate` gives a molecule's figures by Joback (thermo) and Benson (pgradd), beside any published value and each method's miss on measured relatives, and prints the Def's two elements ready to paste. **A method answers only when its groups account for every atom** |
| **The gate step** (FC4) | `config/gate.json`, "substances"; the table is `config/substances.json` | Holds every substance of ours to the three words, and works every estimated figure out again. Without the libraries it checks the words, says so, and passes |
| **The 24 shipped substances** | `Substances.xml` | Each one line moved into a source for each figure: **29 measured, 68 authored** |
| **Neutroamine's three molecules** (FC5, FC52, FC56) | `Substances.xml` | Three Defs, marked invented, every figure authored. No plant names them yet |

### The three molecules as they shipped

| Def [A, the names] | Label | Formula | Formation, kJ a mole | Entropy, J a mole a kelvin | Heat capacity | Density |
| --- | --- | --- | --- | --- | --- | --- |
| `PhobosMatter_Carborane` | carborane | C2B10H12, solid | **-199** | 212 | 229 | 1.0 |
| `PhobosMatter_CarboraneAmine` | carborane amine | C2B10H13N, solid | **-185** | 246 | 249 | 1.0 |
| `PhobosMatter_LithiumAmine` | lithium amine | C2B9LiH13N, solid | **-250** | 250 | 255 | 1.0 |

- **The cage's -199** is the computed gas value, about -134 [S], less the **measured** heat of its subliming, **65.4 kJ a mole** (Pilcher and Skinner, 1983, on the
  NIST Chemistry WebBook's page for o-carborane [R]). The plan's -134 was the gas; the Def is the solid, so the anchor had to come down by the sublimation.
- **Its entropy and heat capacity** are near those the NIST WebBook prints for its sister, **meta-carborane**: 211.8 and 229.2 (Gorbunov and others, 1981 [R]).
  None was found for the ortho cage itself.
- **Its density** is a round figure: about 1.01 follows from the crystal's cell in Brighi and others, *Inorganic Chemistry* 61, 5813 (2022) [R], if four molecules fill it
  (an assumption); one supplier's page says 0.95 [S].
- **The amine** adds what an amine adds on a carbon with no hydrogen of its own, from one measured pair: isobutane to tert-butylamine, **+14 kJ a mole** as gases
  and **+34 J a mole a kelvin** as liquids, by the NIST WebBook's figures as the `chemicals` library holds them [L]. **The amine sits on a carbon of the cage** [A]: that is
  the one with a published way to make it (Kasar, Knudsen and Kahl, *Inorganic Chemistry* 38, 1999, abstract [R]).
- **The lithium amine is ours outright**, and says so: nothing like it is known. It is set below the amine so that it keeps once made.
- **Every figure is `Authored`**, including the anchored ones: a figure we placed from a computed value and a measured one is ours, and the source says what it rests on.

### What the building found, and what it corrects in the plan below

| The plan says | What was found on 30 Dec 2026 | What changes |
| --- | --- | --- |
| The computed cage study is "an unreviewed draft" at Toronto | **It is a published paper**: Sarrami, Yu and Karton (University of Western Australia), *Canadian Journal of Chemistry* 94 (12), 1082 to 1089 (2016), DOI 10.1139/cjc-2016-0272 [R, at Crossref]. Toronto's library only hosts the manuscript. Its W1-F12 values at 298 K: ortho about -134, meta about -201, para about -212 kJ a mole [S]. **The "-91 at 0 K" was seen nowhere** | The Def's source names the paper, and says its value is a search summary |
| "No measured heat of formation for ortho-carborane was found at all", and "a measured figure largely does not exist to be read" | **Measured values probably exist, unread.** DECHEMA's DETHERM database lists tables of the heats of combustion and formation of o-carborane, behind a login [S]; the leads are Gal'chenko, Martynovskaya and Stanko, *Doklady Akademii Nauk SSSR*, about 1969 to 1970 [S] | **"No measured value exists" is withdrawn**: say "none was read". **The owner leaves the authored figures** [O, card `fc-cage-measured`, 30 Dec 2026]; the leads stay here. If one is ever read, only the three Defs' figures change |
| The 1960 decaborane paper "is not read" | **Read in full** [R]: Johnson, Kilday and Prosen, *Journal of Research of the NBS* 64A, 521 (1960). Solid decaborane's heat of formation by decomposition is **-66.1 kJ a mole**, and burning it in a bomb did fail (detonations, unburnt products). NIST's own page still carries **-28.87** for the solid (Chase, 1998, reviewed 1964) [R] | The two disagree by 37 kJ a mole, as the plan said. `fc-s20` chooses between them and says which |
| Whether Benson's library is "any more honest than Joback ... is to be tested" | **It is** [L]: pgradd 2.9.14 **refuses** a boron cage and any group it does not know, with an error. **But it adds no correction for a ring's strain or for symmetry**: DABCO comes out at +38.5 against a measured +76.1 kJ a mole, quinuclidine at -50.6 against -4.3, and cage entropies far too low | Both methods are held to the coverage rule; the estimator prints the warning beside every Benson figure. **For a ringed molecule neither method is to be trusted alone**, which is every medicine of `fc-s6` |
| "The control behaved": 1-aminoadamantane gave -8.8, "the figure this record already carried" | **That -8.8 is Joback's own estimate** [L]: `chemicals` falls back to a method named `JOBACK` when no table holds the compound, so the "published" value and the estimate were one number met twice | The coverage finding stands (eleven groups for eleven atoms). **The agreement proved nothing.** The estimator never shows that method as published |
| "A table of atomic masses: which one is to be read" (FC55) | **The current evaluation is AME2026** (Huang, Chakma, Wang, Kondev and Naimi, *Chinese Physics C* 50, 120002 and 120003, December 2026), not AME2020 [R]. The boron step, boron-10 and a neutron to lithium-7 and helium-4, gives **2.790 MeV** from its masses; boron-10's capture of slow neutrons is **3,835 barns** (NIST Center for Neutron Research [R]) | For `fc-s18` and `fc-s19`; nothing in fc-s1 |

### Choices made at the build, for the owner to revise [A]

- **The names**: `PhobosMatter_Carborane`, `PhobosMatter_CarboraneAmine`, `PhobosMatter_LithiumAmine`, labelled "carborane", "carborane amine" and "lithium amine".
  A save holds a substance by its name once a plant uses it; none does yet. **The owner keeps all three** [O, card `fc-substance-names`, 30 Dec 2026].
- **A figure we placed or rounded is `Authored`, even when it rests on a measured one**: liquid ammonia's heat of formation is placed from the gas's and a measured
  heat of boiling, and is ours. `Measured` is kept for a figure written as its publication prints it. So 68 of the 97 figures say authored, each with what it rests on.
- **Five densities had no source written when they shipped** (water, limestone, quicklime among them): they say authored, and say that no source was written.
  Nothing was cited that was not read.
- **Our own substances need a source for every figure; another mod's real compound may keep the one line.** The tests and the gate hold ours to the stricter rule
  (`everySubstance` in `config/substances.json`); the game's config error asks it only of an invented substance.
- **No structure is written for the three molecules.** A structure line cannot write a cage's shared bonds, and a wrong one would invite an estimate.
- **The estimator's rule for these libraries is written into phobos-modkit's own rules** (its `AGENTS.md`): the kit's "standard library only" rule now names
  the chemistry libraries as an exception, loaded only by this command and never needed by any other. **The owner may wish to read that paragraph.**

### What stands between fc-s1 and the first kettle

`fc-s2` waits on three slices that are sketches: **`fc-s18`** (isotopes in a formula, the proton-and-neutron balance, heat from nuclear masses: engine only, no
art), **`fc-s19`** (neutrons of our own: heavy water, the fusor, a sealed source, the dose) and **`fc-s20`** (boron from the ground, and its refining to the cage),
and on **paid pictures** for the kettle and the amination bed. None has a plan or a go, and `fc-s19` and `fc-s20` each add buildings, goods and settings. So
this session stopped at fc-s1 and asked (card `fc-road-to-kettle`).

**The five cards it left are answered** [O, 30 Dec 2026], each by the agent's lean. The chosen option is first:

| Card | Options offered |
| --- | --- |
| `fc-road-to-kettle`: which way to the first kettle? | **Go for fc-s18 now, plan the other two** · Plan all three first, build none yet · Build the kettle on bought goods first · Hold the works for now |
| `fc-cage-measured`: does anyone go after the measured heats of formation? | **Leave the authored figures** · The owner looks them up · A session tries again |
| `fc-substance-names`: keep the three names? | **Keep all three** · Call the last one neutroamine |
| `fc-nuclear-formulas`: who says which atom changes? | **The step names the change** · The formulas name the isotope |
| `fc-neutron-held`: is a neutron held in the vessel? | **A source drives the step** · Neutrons are held in the vessel |

## The plan for fc-s1 (30 Dec 2026)

**Built on 30 Dec 2026, on the owner's go of that day** ([as built](#fc-s1-as-built-30-dec-2026), which corrects five things this plan says). **Its four cards were answered by the owner on 30 Dec 2026**
([their answers](#the-cards-and-the-owners-answers-30-dec-2026)), and what they changed is written in below.
It is the first slice of this record: the mark on a substance (FC2),
the estimator (FC3), the gate step that holds the two together (FC4), the molecule drawn once (FC5), and neutroamine's own molecule
(FC52, FC56). **It adds nothing a player can do**: no vessel, no recipe, no behaviour, no setting. What it changes is what a reader,
a modder and the gate can tell about a figure. The four questions a behaviour answers therefore belong to `fc-s2`, the first kettle,
and are already written there.

One new mark in this part: **[S]** read in a web search summary on 30 Dec 2026, **the paper itself not opened**; [L] keeps its
meaning, now also for the libraries as they were read on 30 Dec 2026 (thermo 0.6.1, chemicals 1.5.2, RDKit 2026.09.3).

### What the two waits turned out to be

fc-s1 waited on two things. **Both are now answered, and neither blocks it.**

| The wait | What 30 Dec 2026 found |
| --- | --- |
| **The bare cage's measured figures, read at their papers** | **No measured heat of formation for ortho-carborane was found at all** [S]. A search turned up only computed values; the one icosahedral-cage study found is an unreviewed draft, and its server refused to serve the file (HTTP 403), so it is still unread. Its two computed values for the ortho cage differ from each other by about 10 kcal a mole: about **-91 kJ a mole at 0 K** and about **-134 kJ a mole at 298 K** (W1-F12) [S], the second being the figure this record already carried |
| **A Benson method of our own, or the choice to leave it out** | Two published Python implementations exist: **pgradd** (the Vlachos group, University of Delaware; a Benson scheme among four, Wittreich and Vlachos, *Computer Physics Communications*, 2022) and **RMG**'s thermo groups (MIT) [S]. **Neither has boron groups either**, so neither serves the lithium amine; Benson serves the later carbon-nitrogen-oxygen molecules (penoxycyline, go-juice, wake-up: `fc-s6`). **The owner chose to install pgradd and use it from the start** [O, 30 Dec 2026, card `fc-benson-method`, against the agent's lean], so fc-s1 ships with two methods, not one |

**Why no measurement exists is itself the answer, and it is worth writing down** [S]: the only well-documented calorimetry on a
boron hydride, a 1960 National Bureau of Standards study of decaborane, **gave up on combustion** because burning the compound
left carbon or boron carbide behind and spoiled the carbon dioxide measurement, and measured its decomposition instead. The
summary of that paper gives a formation enthalpy near **-66 kJ a mole** for solid decaborane, which **disagrees by about 37 kJ a
mole with the value every database carries** (below). **The paper is not read**: the fetch returned the PDF's bytes and no text, so
the figure and the quotation are a search summary only. So the owner's allowance of 24 Dec 2026 — "It's okay if you can't find
anything more, I did say some gameification is fine" — is not a shortcut here: **for this family of compounds a measured figure
largely does not exist to be read.**

### What the libraries really hold (read 30 Dec 2026) [L]

Four findings, each from the installed libraries on the owner's PC. **Three of them change the design.**

| What was asked | What came back | What it means |
| --- | --- | --- |
| Does `chemicals` know the cage? | **Yes**: o-carborane, CAS 16872-09-6. **It holds no heat of formation, entropy or heat capacity for it** | The measured route really is empty, in the library as at its papers |
| Does `chemicals` know decaborane? | **Yes, with figures**: solid **-28.87 kJ a mole**, liquid **-7.13**, gas **+47.3**, gas entropy **350.7 J a mole a kelvin**. The same values stand on the NIST Chemistry WebBook's page for Decaborane(14), citing **Chase, NIST-JANAF Thermochemical Tables, 4th edition, 1998**, each row marked "Review" and "data last reviewed in December, 1964" | **The refining chain's step 5 product has published figures.** The ore end of the route (boric acid -1094.3, boron trioxide -1273.5) already had them |
| Are the library's boron formulas safe? | **No.** `chemicals` gives decaborane the formula **`B10`**, with **no hydrogen at all**, and a weight of **108.11** against the true 122.2; and the cage **`C2H2B10`**, 2 hydrogens instead of 12, weighing **134.15** against about 144.2 | **Never take a formula or a weight for a boron compound from the library.** Our own formula reader (`ChemicalFormula`, in `Substance.cs`) stays the authority, and the estimator checks the library's formula against ours and says when they differ |
| Does Joback refuse a molecule it cannot read? | **No, and this is the dangerous one.** Given a boron cage written with plain boron-boron bonds (one carbon and thirteen borons — **not the real molecule**, whose three-centre bonds a plain SMILES cannot write), it matched **one group out of fourteen heavy atoms** and returned a confident **+76.96 kJ a mole**. Given the same cage with an amine on it, two groups out of fifteen, and **+125.99**. **It matched only the carbon and the nitrogen and passed over every boron, and said nothing about doing so** | **An estimator that is merely run would ship a confident lie**, and the real cage would fare no better: Joback has no boron group to match, whatever shape the cage is written in. The coverage rule below exists because of this, and so does the gate step's first check |

**The control behaved**: 1-aminoadamantane matched **eleven groups, one for each of its eleven heavy atoms**, and gave -8.8 kJ a
mole, the figure this record already carried. So coverage is a thing the estimator can really check: a molecule a method reads
properly accounts for every atom, and one it cannot read does not.

### 1. The mark on a substance (FC2)

Half of this row already exists [code]: **`PhobosSubstanceDef` has a required `source` string**, a free line of text, and a Def
without one is a config error; "authored" is already a fair answer, and the modder page says so. What is missing is anything a tool
can read.

- **`invented`, a flag on the Def** [A]: true for a substance that does not exist. The gate step reads it to know which Defs to
  work out again; the modder page, the reference site's XML types page and `query-defs` show it as they show any field.
- **Where each figure came from, per figure** [A]: today one sentence covers the formation enthalpy, the entropy, the heat capacity
  and the density together, and in the shipped file it usually names a different source for each ("Formation and entropy: CODATA
  Key Values, 1989. Heat capacity: Chase, NIST-JANAF tables, 1998"). A reader can follow that; **a tool cannot**, and the gate step
  must know which figures claim to be estimated before it works them out again. **The owner chose a source per figure, carrying the
  method and the library's version** [O, 30 Dec 2026, card `fc-figure-sources`]. The lines already shipped are **moved into it, not
  rewritten**: each already names its own source in prose.
- **Three words only** [A]: **measured** (with its citation), **estimated** (with the method's name and the library's version),
  **authored** (ours, and said so). Nothing else is allowed, and every figure of an invented substance has one.
- **No behaviour changes, in play or at load.** A plant reads a substance's figures exactly as it does today.

### 2. The estimator in the kit (FC3)

**Game-free, in phobos-modkit**, by the shared rule that a tool is written for every game and what one game needs is data: the
owner's Project Zomboid chemistry mods are the next user (FC50). A new command, `substance-estimate` [A, name], run by hand when a
molecule is drawn, never by the game.

| What it does | Why |
| --- | --- |
| **Takes a molecule** as SMILES and our own declared formula | RDKit reads the structure; our formula reader stays the authority on the atoms |
| **Looks for a measured value first**, in `chemicals`, and uses it when there is one | FC3 already asks this; the libraries were chosen for it |
| **Runs both methods and prints both**: Joback (thermo) and Benson (pgradd) | **The owner's answer of 30 Dec 2026** [O]. Two methods that disagree are a warning a single one cannot give |
| **Refuses when a method does not cover every atom** [A, the new rule] | Joback silently estimated a boron cage from one group. The groups a method matched must account for every atom of the formula, or that method gives no figure and the command names the atoms left over |
| **Says how far each method misses on measured relatives** | FC3 asks it; Joback was out by 78 and 44 kJ a mole on the two cage amines that have measured values |
| **Prints the Def's figures, ready to paste**, with the method and the library version in each figure's source, and pgradd's citation beside a Benson figure | So that what shipped can be worked out again years later, and the attribution rule is met where it applies |
| **Never takes a formula or a weight from the library**, and warns when the library's differs from ours | `B10` for decaborane |

**The estimator will never estimate neutroamine itself, and that is not a failure of the estimator** [A]. A boron cage's bonds are
shared between three atoms at once, which a plain SMILES cannot write at all: the structure RDKit will accept is a cage of
ordinary two-atom bonds, which is not the molecule. **So the tool is built for the molecules that come after** — penoxycyline,
go-juice, wake-up, and any invented molecule of carbon, hydrogen, nitrogen and oxygen — while neutroamine's own three figures are
authored by hand and marked so. The coverage rule is what keeps those two cases apart honestly, instead of letting the first
quietly become the second.

### 3. The gate step that holds the two together (FC4)

A step of this repository's gate, `config/gate.json`, with the code in the kit, as the "Def check", "declared effects" and "trade
stock" steps already are. For every substance Def marked `invented`:

1. **Coverage first.** A figure that claims to be **estimated** by a named method, on a molecule that method cannot cover, **fails**
   — whatever the number is. This is the check that would have caught +76.96 kJ a mole.
2. **Then agreement.** The estimate is worked out again and compared with what the Def carries; a difference beyond a small
   tolerance fails, and the tolerance is named in the step, not hidden in code [A].
3. **Authored figures are not worked out again** — there is nothing to compare — but an authored figure **labelled as estimated
   fails**, and so does a figure of an invented substance with no word at all.
4. **The formula must parse and the mark must be there**, as the Def's own config errors already ask at game start.

**Where the libraries are not installed the step says so and passes** [A, agent's default, for the owner to revise]: a contributor
working from a fork has neither thermo nor RDKit, and a gate that fails on a missing library would stop them committing anything at
all. The gate already skips a step whose program is absent (`requires`). **A library version newer than the one a figure was
written with is reported, not failed**: a changed group table would otherwise either break every commit or, worse, quietly agree
with a new wrong number.

### 4. Neutroamine's molecule, drawn once (FC5, FC52, FC56)

The owner picked the lithium amine on 24 Dec 2026. **fc-s1 ships three substances** [A] and no reaction between them:

| Def | Formula | Its figures |
| --- | --- | --- |
| **The bare cage**, ortho-carborane | C2B10H12 | **Authored**, anchored on the published computed value of about -134 kJ a mole [S], and marked as authored. No measured value exists to read |
| **The amine**, amino-ortho-carborane | C2B10H13N | **Authored**, from the cage by what an amine group adds, taken from measured pairs of ordinary compounds, and marked as authored. Joback cannot be used: it sees two atoms of fifteen |
| **The lithium product** | C2B9LiH13N | **Authored**, and marked so |

- **Every element it needs is already in our table** [code]: hydrogen, helium, lithium and boron all have their atomic weights in
  `ChemicalFormula`, so all three formulas parse today, with their real weights, and nothing in the engine has to change for them.
- **The neutron step cannot be written in fc-s1, and should not be.** `C2B10H13N + n → C2B9LiH13N + He` does **not** balance as
  elements — ten borons on the left, nine and a lithium and a helium on the right — so the engine would rightly refuse it. It needs
  the deeper proton-and-neutron balance of FC54, which is `fc-s18`. **The list already has `fc-s2` waiting on `fc-s18`**, and this
  is why.
- **A substance Def that no plant names costs nothing in play** [code]: the engine looks only at the substances a plant lists. So
  the molecules may ship before anything makes them, and **the owner chose that they do** [O, 30 Dec 2026, card
  `fc-molecule-defs-now`], so that the gate step has something real to hold from the first day.
- **The name is fixed by shipping it.** A save holds a substance by its defName, so `PhobosMatter_` names for these three are
  chosen once, in fc-s1, and never changed.

### What fc-s1 changes in the other designs

Checked against every design list, record and handoff on 30 Dec 2026. **Most need nothing**, and that is worth saying as plainly as
the ones that do.

| Where | What changes |
| --- | --- |
| `config/designs/fc.json`, **fc-s1 and fc-s2** | **Their `touches` point where the engine no longer is.** On 28 Dec 2026 (Framework 0.958.0) the process plants became a part of their own: the substance and reaction code is now in `src/PhobosFramework.Plants/` and `src/PhobosFramework.Plants/Rules/`, while the old `src/PhobosFramework/Plants/` keeps only the pipe links. These lists were written on 24 Dec, before that move. The paths still exist, so nothing complained; but `design-progress plan` works out which slices clash from `touches`, and two slices editing the same file would not be seen to clash. **Corrected with this plan** |
| `config/designs/ms.json` | **ms-s11 to ms-s13 point the same way, for the same reason.** Left alone here: that list is another project's and is not claimed by this session, and `ms-s11` is built already. **Reported, to be corrected when that list is next claimed** |
| `config/designs/fc.json`, **fc-s1's `waits`** | Both waits above are answered, so fc-s1 now waits on **the owner's go and its four cards** alone. **Corrected with this plan** |
| [Machine systems](machine-systems.md) | **Nothing changes.** MS21 is built and says its first user is `fc-s2`, which is still true: fc-s1 needs no stepped work, no living quantity and no lot |
| [Third-party libraries](../tools-and-code/third-party-libraries-2026-12-06.md) | Its chemistry row gains what 30 Dec 2026 found: the silent boron estimate, the wrong boron formulas, and that decaborane's values are NIST-JANAF's. **Edited with this plan** |
| [Chemistry for modders](../../modding/chemistry.md) | Gains the `invented` mark and the per-figure sources, in its gotchas and its `PhobosSubstanceDef` row. **In fc-s1's own commit, not before** |
| [Analyser bench](../signals-and-defence/analyser-bench.md) AB8, [mail and data](../mail-and-data/mail-and-data-connections.md) MD4 | **Nothing changes**: both wait on the lot and the assay, which are `fc-s4` |
| [Genomes](../medical/genomes.md), [research, letters and payback](../mail-and-data/research-letters-and-payback.md), [Altered Carbon plans](../other-mods/altered-carbon-plans.md) | **Nothing changes**: all three lean on this record's **dealings** (`fc-s12`) and its witnesses, not on its substances |
| `config/trade-stock.json` | **No row.** A substance is not an item; the goods that need rows come with `fc-s2` and later |
| `config/test-evidence.json`, the test list | **No row, and no short list at this session's end.** fc-s1 changes nothing a player can see in play, so there is nothing for the owner to give a verdict on. The first rows come with `fc-s2` |
| `config/code-guards.json`, `framework-homes.json` | **Neither changes.** The two Def fields go in `PlantDefs.cs`, in the part that is already Chemistry's own; the one new rule (coverage) lives only in the kit |

**The words rule applies at the build**: three new substances mean three labels and three descriptions a player could read in a
plant's window, so fc-s1's commit reads them with `words list --shown-by` and judges them.

### Thought through ahead

- **Another game.** The estimator and the coverage rule are the kit's and name no game. A next game needs only a reader for its own
  substance files; the methods, the refusal and the wording come as they are. Project Zomboid's chemistry mods are the named next
  user (FC50).
- **The libraries move under us.** A new thermo or RDKit could change a group table, so each figure carries the version it was
  written with, and the gate reports a mismatch rather than failing or silently agreeing.
- **A contributor without the libraries** can still run the gate, by the rule above.
- **The game changing** cannot reach any of this: these are our own Defs and our own tool.
- **Speed**: nothing of fc-s1 runs in play. The gate costs one Python run over a handful of Defs.
- **Being wrong later.** If a measured value for the cage is published, or the owner's own reading turns one up, only the three
  Defs' figures and their sources change: no save holds a figure, and nothing holds the molecule but its name.

### The cards, and the owner's answers (30 Dec 2026)

Four cards were asked and **all four answered the same day** [O]. **The owner's pick of the lithium amine was not reopened**, and the
turned amine was not offered again: they chose it knowing nothing had been found, and allowed authored figures the same day. Every
option offered is listed, the chosen one first.

| Card | Question | Options offered | Answer [O] |
| --- | --- | --- | --- |
| `fc-cage-figures-authored` | How are the cage's figures written, now that no measured one exists? | **Authored, anchored on the computed value** (the lean) · Take the computed value as the figure, marked computed · Authored outright, with no anchor | **Authored, anchored on the computed value** |
| `fc-figure-sources` | How should a figure say where it came from? | **A source per figure, with the method and library version** (the lean) · Keep the one line, add only the invented mark · A source per figure, but only for invented substances | **A source per figure, with the method and library version** |
| `fc-benson-method` | Benson's method: leave it out, install a library, or write one? | Leave it out of fc-s1 (the lean) · **Install pgradd and use it now** · Write a Benson method of our own | **Install pgradd and use it now** |
| `fc-molecule-defs-now` | Do the three molecules ship as Defs in fc-s1, or wait? | **Ship them in fc-s1** (the lean) · Keep them in the record until fc-s2 | **Ship them in fc-s1** |

**Where the owner chose against the lean: Benson.** The agent leaned to leave it out, since no Benson implementation has boron
groups and so none serves neutroamine itself. The owner chose to install **pgradd** now. What follows from that:

- **Its licence is read** [C, read 30 Dec 2026]: **MIT**, "Copyright (c) 2016 Vlachos Research Group", the standard text, whose only
  condition is that the notice travels with copies of the software. **It places no condition on what the software produces**, so the
  figures it estimates are ours to ship, as with thermo and chemicals. The project asks, without requiring, that work citing it
  cite **Wittreich and Vlachos, "Python Group Additivity (pGrAdd) software for estimating species thermochemical properties",
  *Computer Physics Communications* 273 (2022) 108277**; our attribution rule asks it anyway, so the estimator names it beside
  every Benson figure. **Its databases name no separate data terms** [C], unlike the commercial compilations behind parts of
  `chemicals`, which the libraries record already warns about.
- **It is not yet installed, and the owner installs it** (the shared rule): `pip install --user pgradd`. **Two new packages come
  with it**, `pmutt` and `ipython`; numpy, scipy, pyyaml and RDKit are already on the PC [L, 30 Dec 2026]. **This is fc-s1's one
  remaining wait.**
- **It does not change which figures neutroamine gets.** Benson has no boron groups either, so the three molecules are still
  authored (`fc-cage-figures-authored`). What it buys is **a second method for the molecules after it** — penoxycyline, go-juice
  and wake-up — and, from the first day, **two methods that can disagree with each other**, which is itself worth having: Joback
  missed two measured cage amines by 78 and 44 kJ a mole, and nothing else so far would have caught that.
- **The coverage rule applies to it too** [A]: pgradd must account for every atom, or the estimator refuses, exactly as for Joback.
  Whether a Benson implementation is any more honest than Joback about what it could not match **is not known and is to be tested
  in the slice that builds it**, by giving it the same boron cage and seeing what comes back.

## fc-s18 as built (30 Dec 2026)

**Built**: phobos-modkit 1.368.0 (the formula reader), D'thorga Framework 0.1018.0 (the engine), D'thorga Chemistry 0.30.0 (helium and the boron step). **Nothing a
player can do changes**, no plant uses it yet, and no setting is added. [The plan](#the-plan-for-fc-s18-30-dec-2026) stands except where this part corrects it. Marks as in
the plan; [R] is read at its source on 30 Dec 2026.

| Piece | Where | What it does |
| --- | --- | --- |
| **Kinds of atom** (FC53) | `Rules/Nuclide.cs`; the kit's `NUCLIDES` | Fifteen nuclides and the neutron, with weights and natural shares. `tests/test_nuclide_tables.py` holds the two tables together |
| **The change** (FC54, FC55) | `Rules/NuclearStep.cs`, `ReactionFigures.nuclear` | Balances protons and nucleons, works the heat out of the masses, and is laid on the reaction's own atoms |
| **The source** (FC59, FC70) | `Rules/NeutronSourceRule.cs`, `ProcessPlant.Irradiate` | The device kind `NeutronSource`: so many moles of neutrons an hour into one vessel while it has power, until the step's share is turned |
| **How far it has come** | The reading `Turned` | Per cent of its share, for the kettle's window and for a batch step to end on |
| **What ships** | `Substances.xml`, `Reactions.xml` | `PhobosMatter_Helium` and `PhobosReaction_BoronSplitting` |

### The figures, now read at their sources [R]

| Figure | Value | Source |
| --- | --- | --- |
| The boron step's heat | **2.790 MeV** an atom, worked out | Ame2026's own table of masses, from the Atomic Mass Data Center |
| The gamma ray | 0.478 MeV, in **93.7** of 100 captures; so **0.16** of the heat leaves | Dietz and others, *Radiation Physics and Chemistry* 180, 109319 (2021) |
| Boron-10 in natural boron | **19.9%** | NIST, Atomic Weights and Isotopic Compositions |
| Heavy hydrogen joining, for a fusor | 3.269 and 4.033 MeV; **7.30 MeV for each neutron**, if both ways are as frequent | Worked out from Ame2026. The even split is an assumption |

### What it corrects in the plans

- **A batch's heat is less than the first kettle's plan says.** 75 neutroamine is 1.5 kg of amine, 9.4 moles. At one in 20,000 turned that is **35 kWh**, not 47 (at one in 2,000,
  351, not 470), and the helium is 0.002 g.
- **The fusor's floor is about 5.3 kW** for a batch in a day, not 14: 2.79 and 7.30 MeV for each neutron, 127 kWh in all. **For `fc-s19`'s builder**: it must draw more. The engine
  works the floor out, once the source's `bornBy` says how its neutrons are made.
- **A sealed source is refused as things stand**, since it draws nothing. `fc-s19` adds its fixed small output, as the plan says, and its own rule for it.
- **No start-up check can keep a step below 4,000 K**, since that hangs on the vessel, its load and its cooling. The source holds back instead: no look takes a vessel past half
  of what is left of the way there, so no heat vanishes.

### Choices made at the build, for the owner to revise [A]

- **The share turned is written on the step**, one in 20,000, and not on the source: so every source makes the same batch, and only takes longer or shorter (FC70, three to one to a half).
- **A step may not give neutrons back.** A step that breeds neutrons is an error, so nothing here can feed itself.
- **A source's draw for each neutron can't be changed** by an upgrade, a control or wear. They change how many neutrons an hour it gives.
- **The atoms are held by a book of what was turned**, not by counting nucleons alone: every element is still checked, with each change taken back.
- **A step may not turn more of a kind than nature puts in the substance**: checked at start-up from the natural shares.

## The plan for fc-s18 (30 Dec 2026)

**It has the owner's go** (30 Dec 2026, card `fc-road-to-kettle`: "Go for fc-s18 now, plan the other two"), **and is [built](#fc-s18-as-built-30-dec-2026)**, which corrects some of this. It is the first of the three slices between fc-s1 and the first kettle, and the only
one with no building, no goods, no picture and no setting: **the engine learns that a step may change one element into another, honestly.** Rows FC53, FC54, FC55
and FC59. Written by the session that built fc-s1, from the code as it stood that night and a check of every design list, record and saved handoff. **Its two
cards are answered** [O, 30 Dec 2026]: the step names the change (`fc-nuclear-formulas`), and a source drives the step (`fc-neutron-held`).

Marks: [O] the owner; [A] the agent's choice, for the owner to revise; [code] read in the code on 30 Dec 2026; [R] read at its source that day; **[M] from
memory, to be read at its source before the build**.

### The four questions

| | |
| --- | --- |
| **What it lets a player do** | Nothing by itself. It lets `fc-s2` and `fc-s19` build a vessel where neutrons turn boron to lithium, with the heat worked out |
| **What it stops** | A step that makes matter or energy from nothing: a nuclear step that does not balance protons and nucleons is a config error, as an unbalanced chemical one is today. **And a neutron source that would give back more heat than the power it takes** (below), so nothing here can become a reactor |
| **What it changes** | Two promises in words: "no atom is ever lost" becomes "no atom changes but in a step that says which", and "the gate refuses a reaction whose atoms do not balance" gains its one exception |
| **Who notices** | Modders (the modder page, config errors). No player, until a plant uses it |

### What the code says today [code]

| Asked | Found | What it means for the plan |
| --- | --- | --- |
| Can a formula name an isotope? | No. `ChemicalFormula.Parse` refuses a square bracket, a leading digit and any symbol not in its table; "D" is not in it | New syntax breaks nothing written: every formula that reads today reads the same |
| Is there a second formula reader? | **Yes**: the kit's `substance-estimate` has its own, with its own weights, and the gate's "substances" step runs it over every Def | **The syntax goes into both, or the gate fails.** fc-s18 needs a kit release first |
| Could the neutron be a substance held in a vessel? | Only as a gas, a liquid or a solid. As a gas it **counts in the vessel's pressure, is moved by any pump or valve that names no substance, can be vented, and is saved by name**. A substance must have a formula, a heat capacity and a weight; the porthole divides by the weight | A held neutron drags in rules that mean nothing for it |
| What keeps a step to one vessel? | **Nothing.** Every reaction of a plant runs in every vessel that is not a store. A reaction with a rate of 0 "happens only where a device drives it", and a device drives one only as a `Cell` (electricity) or a `Burner` | A nuclear step is a rate-0 reaction, driven by a device of a third kind |
| Where does a step's heat reach the vessel? | **Not through `Reaction.Heat`.** The vessel's heat is settled from its substances' enthalpies before and after (`ReactionRule.Run`, and the cell's own path in `ProcessPlant.Drive`). Above 4,000 K the settle clamps, and **the excess vanishes without a word** | Nuclear heat is one explicit term in both paths and in the plant's energy book. A config check keeps a step below the clamp |
| What would 2.79 MeV do to the equilibrium sums? | The logarithm of the constant would be near 65 million at 500 K; one reading takes its exponential, which is infinity | **A nuclear step has no equilibrium**: it runs one way, and the readings skip it |
| What holds "no atom lost"? | `ProcessPlant.Atoms()` sums elements, and tests compare it before and after every run | For a plant with a nuclear step the tests compare **protons and nucleons** |

### The design

**1. An isotope in a formula (FC53).** Written as chemists write it, in square brackets before the symbol: `[2H]2O` is heavy water, `[10B]` boron-10, `[14C]O2`
carbon-14 dioxide [A]. An atom with no bracket is the natural mix, exactly as today, with today's weight. A named nuclide has its own weight from **the Atomic
Mass Evaluation 2026** (Huang, Chakma, Wang, Kondev and Naimi, *Chinese Physics C* 50, 120002 and 120003 [R]), in a small table beside the elements': the
nuclides we use and no more (the neutron, hydrogen 1 to 3, helium 3 and 4, lithium 6 and 7, boron 10 and 11, carbon 12 to 14, nitrogen 14 and 15, oxygen 16).
**In a chemical step a named nuclide balances as its own kind**: chemistry cannot make heavy water from water. Drawing one out of the natural mix (heavy water
from the sea, FC57) is neither chemistry nor a nuclear step, and is `fc-s19`'s to design; the table carries each nuclide's natural share so that it can [M].

**2. A step marked nuclear says which atom changes (FC54)** [O, card `fc-nuclear-formulas`]. The reaction keeps whole substances on both sides, and adds the
change itself:

```xml
<uses><li><substance>PhobosMatter_CarboraneAmine</substance></li></uses>
<makes>
  <li><substance>PhobosMatter_LithiumAmine</substance></li>
  <li><substance>PhobosMatter_Helium</substance></li>
</makes>
<nuclear>
  <from><li>10B</li><li>n</li></from>      <!-- what goes into the nuclear change -->
  <to><li>7Li</li><li>4He</li></to>        <!-- what comes out -->
</nuclear>
```

Three checks at start-up, each a config error in words: the change balances **protons** (5 + 0 = 3 + 2) and **nucleons** (10 + 1 = 7 + 4); every nuclide in
it is in the table; and **the substances balance as elements once the change is laid on** (one boron fewer, one lithium and one helium more). So fc-s1's three
formulas stay as they shipped, with natural boron. That is honest: about a fifth of natural boron is boron-10 [M], so about nine cages in ten hold at least one.

**3. The neutron is in the change, and never in a vessel** [O, card `fc-neutron-held`]. A device of a third kind, a **neutron source**, drives one named
nuclear step in one vessel, as a cell drives the splitting of water: so many moles of neutrons an hour while it has power, each turning one atom. That is what
keeps the step to its vessel, and what limits how much is turned. FC53's own wording, "the neutron is a substance", was the other option on the card, and is reworded.

**4. Its heat comes from the masses (FC55).** The mass that goes missing in the change, times the speed of light squared: for the boron step **2.790 MeV** an
atom [R, AME2026], which is about 269 million kJ for a mole of atoms turned. It is never typed. **A share of it leaves the vessel** as gamma rays, a figure of the
step [A]: for boron about 0.45 MeV of the 2.79 (a 0.48 MeV ray in about 94 of 100 captures [M]). What stays heats the vessel through one named term; what
leaves is `fc-s19`'s dose, given through the one door every dose goes through (`RadiationDoses.Give`).

**5. No equilibrium.** A nuclear step runs forward only, at the rate its source gives, and the readings that ask where a reaction stops pass it by.

**6. How much is turned (FC59)** is then no new rule at all: the source's neutrons run out long before the amine does. At one molecule in two thousand, a
mole of amine takes up about 37 kWh of heat over the batch: a kettle's heat, as the owner chose [O, card `fc-turned-share`]. The figure is the source's,
authored in `fc-s19` and set again when the first kettle is played.

**7. Never more heat out than power in** [A]. A neutron source's power for each mole of neutrons must be more than the heat that mole gives, or the plant is
a config error. A real fusor spends many millions of times more [M]; ours is set for play, and this check is what keeps it on the right side of **the owner's
ruling of 15 Dec 2026, "no reactor of ours, anywhere"**. A sealed source takes no power, so `fc-s19` gives it a fixed small output instead, as a carried
radioisotope generator has.

**8. What ships with it** [A]: one real substance, **helium** (`PhobosMatter_Helium`, a gas, its figures measured), and the boron step as a reaction Def, so
that the shipped-data tests hold a real one. No plant names either until `fc-s2`. **The three molecules keep their names** [O, card
`fc-substance-names`], so a reaction may name them.

### What it changes in the other designs

Checked on 30 Dec 2026 against every list in `config/designs/`, the records that speak of isotopes, neutrons, radiation, reactors or plants, the saved handoffs
and `outstanding-work.md`.

| Where | What changes |
| --- | --- |
| `config/designs/fc.json`, **fc-s18** | Gains its `touches`: the engine's rules (`Substance.cs`, `Reaction.cs`, `ReactionRule.cs`, `PlantCheck.cs`, `PlantSpec.cs`, `ProcessPlant.cs`, `PlantReading.cs`, `PortholeScene.cs`), `Substances.xml`, `Reactions.xml`, the kit, the modder page, `building-systems.md`. **Edited with this plan** |
| `config/designs/fc.json`, **fc-s19** | **Gains `after: fc-s18`**: it uses the neutron source and heavy hydrogen's formula, and had no `after` at all. **Edited with this plan** |
| `fc-s2`, `fc-s3`, `fc-s20` | All work in the same engine files or Chemistry's Defs. `fc-s2` is already after fc-s18; `fc-s3` after `fc-s2`; `fc-s20` adds Defs only. No edit |
| `docs/development/archive/building-systems.md`, line 20 | "No atom and no joule is ever lost ... A test holds every plant to it" is reworded **in fc-s18's own commit**: no atom changes but in a step that says which, and no joule appears but what a step's masses give |
| `docs/modding/chemistry.md` | Its gotcha on atoms that do not balance, and its line on the test run, gain the exception; the formula syntax is written down for the first time. **In fc-s18's own commit** |
| This record, FC53 | "The neutron is a substance with no formula of atoms" **is reworded** (30 Dec 2026), by the owner's answer to `fc-neutron-held` |
| This record, FC54 | Its aside on a one-vessel rule "already asked of the engine" was wrong, and is **corrected with this plan** |
| Radioisotope generators (`RadioisotopeRule`, [rtg-carried.md](../archive/rtg-carried.md), MS14) | **Nothing changes.** Their heat is authored for each generator and their decay is their own. Heat worked out from masses is for a step in a plant; the two stay apart, and neither reads the other [A] |
| The dose model ([health layer](../systems/health-layer.md), [medical radiation](../systems/medical-radiation.md)) | **Nothing in fc-s18.** It is one door with one figure, a whole-body dose in grays, and no figure for neutrons apart. `fc-s19` gives the escaping share through it |
| "No reactor of ours" ([strategic-submarine.md](../boats-and-submarines/strategic-submarine.md) SB25; [walk-in-machines.md](../archive/walk-in-machines.md), the dropped WR rows) | Kept by check 7. Nothing of the dropped decay-heat or xenon rules comes back |
| [vehicle-seabed-crawler.md](../archive/vehicle-seabed-crawler.md) | **Reported, not edited**: it still says a compact reactor is "ours by default" (10 Nov), against the ruling of 15 Dec. The Crawler is set aside, and the record is not this session's |
| The saved handoff `rw-s6` | Its landing replaces two sentences of this record by exact text. **Neither is touched** by fc-s1 or this plan |
| `outstanding-work.md`, the tie-in register, `config/trade-stock.json`, the test list | **Nothing.** No row there speaks of the engine; helium is a substance, not an item; nothing a player can see changes, so no test row |
| phobos-modkit | `substance-estimate`'s formula reader takes the same syntax and weights, game-free, in a release before fc-s18 lands |

### Thought through ahead

- **A product that is itself radioactive** (carbon-14, tritium) is what fc-s18 does **not** model: nothing here gives a substance or an item a half-life or a dose.
  The owner's picked molecule makes only stable atoms. A later route that does not would need a slice of its own, through the same dose door.
- **Other modders** cannot add a nuclide in XML at first: the table is in code, as the elements' is. If one asks, it becomes a Def.
- **Another game**: the syntax and the weights are in the kit, so the owner's Project Zomboid chemistry reads the same formulas.
- **A power cut** stops the source, and the step with it. Nothing is stored that could go on reacting.
- **Speed**: one more term in a sum that already runs once every 250 ticks for each plant. Nothing every tick.
- **Saves**: a reaction is held by name; nothing new is saved. Safe to add and to remove.
- **Being wrong**: every [M] above is read at its source before the build, and the heat is recomputed from the table by a test, never typed.

## Game first, from 30 Dec 2026

**The owner's direction, 30 Dec 2026**, on being offered four design cards whose options were drawn from published routes and figures (the leach
with carbon dioxide against sulphuric acid, how diborane is made, and what a batch of heavy water should cost when the real burn is milligrams):
"we just can't go with
authored, real-life, figures and it won't be fun anyway except for the most ardent of chemists. Let's rethink all of this from the perspective
that we are designing in a game-based way first and foremost." And, of the shape offered in its place: **"The fun is a dangerous machine in the
corner of the works that you must shield, feed and keep people away from." That's what I wanted to aim for!** [O]

**What that changes in how these designs are written** [A, from that direction]:

- **Play decides the shape; chemistry names it.** A chain has as many stages as there are different things to ask of a colony, not as many as
  industry happens to use. Real names stay (colemanite, boric acid, diborane, decaborane, carborane): the names are most of the flavour and cost nothing.
- **No design waits on a figure being read at a source again.** Conditions, yields, separation factors and energy audits are flavour in a
  description a player reads, not the spine of a design. Where a figure is authored it still says so, as every mark below does.
- **What is already built is unaffected**: fc-s1's substances, the estimator and its gate step stand, and a substance's figures still say how they
  were got. The change is to the designing, not to the honesty of a figure that reaches a Def.
- **The gameplay rules that came out of the old frame stay**, because they were never about realism: **no reactor of ours** [O, 15 Dec 2026],
  leaking and burning need no setting in RimWorld [O, 16 Dec 2026], and a batch gives about three times the best other maker's [O, card
  `fc-yield-size`], which is **75 a batch** once worked out against the other makers by the day (FC59).
- **It reaches the whole of this record** [O, 30 Dec 2026, card `fc-game-first`, against three options: these two slices only, the whole
  record, every chemistry design we have]. So the medicines, the dealings and the mech serums are judged by what they ask of a colony when
  each is planned, not by how a real route runs; the other chemistry records take the same wording as each is next touched, rather than in a
  sweep, since several are other sessions' work and mid-flight.

## The plan for fc-s19 (30 Dec 2026)

**Built** ([as built](#fc-s19-and-fc-s2-as-built-1-jan-2027)). Rows FC57 and FC58: where a colony's neutrons come from, and the danger of standing near them. Written to the owner's aim above,
not to the physics. Its older answers hold: **all three ways to heavy water** (card `fc-heavy-water`), **the fusor, a sealed source and the
research reactor tie** (card `fc-neutron-source`), and **a source drives the step** (card `fc-neutron-held`).

Marks: [O] the owner; [A] the agent's choice, for the owner to revise; [code] read in our code on 30 Dec 2026; [R] another record of ours; **[S] read
at its source on 30 Dec 2026**, kept only where a player reads it.

### The four questions (fc-s19)

| | |
| --- | --- |
| **What it lets a player do** | Put a neutron source in the works, three ways of rising cost and danger, and so run the strongest route to neutroamine. Shield it, feed it and keep people away from it |
| **What it stops** | Standing it beside the beds or across a walkway. A source that needs no power is **always on**, so there is no safe idle state to lean on |
| **What it changes** | Where the works is laid out, and what a wall is made of. What spare power is for. What a Rimatomics research reactor is worth to a colony that already has one |
| **Who notices** | Whoever walks past, the doctor, the dosimeter [R], the alert, the Machine tab; raiders who have seen it |

### What the code says today, for fc-s19 [code]

| Asked | Found | What the plan does with it |
| --- | --- | --- |
| How does a dose reach a person? | One door, `RadiationDoses.Give(pawn, grays, source)`, live only while a model is registered and on (D'thorga Medical's) | The source's dose goes through it, and a colony without D'thorga Medical gets no dose at all |
| Is there a pattern for a small, local dose? | **Yes**: `MapComponent_PhobosHotDust` wakes every 625 ticks, asks the game's own list whether the map holds any hot dust, and costs a map without it one lookup | The source's dose is the same shape: one pass an hour or so, nothing on a map with no source |
| Can a device need a building beside it? | **No.** A plant's devices are its own; `PlantLink` joins a *store* to a pipe network, not a machine to a machine | **The one piece of new C# in the slice**: a device that runs only while a linked source stands, is powered and is switched on |
| Can an upgrade switch a cascade on? | **Yes**, exactly as the second cell stack does: `PhobosPlantChangesExtension` sets or multiplies a device's figures, and a control option may need an upgrade fitted | The heavy water cascade is an upgrade of that shape and needs no new mechanism |
| Can another mod's building be read without patching it? | **Yes**: Rimatomics' `ResearchReactor` is an ordinary `ThingDef` with a `CompPowerTrader` (450 W) and a facility comp | The tie is **data**: the source link names its defName behind `MayRequire`, and reads only whether it stands and is powered |
| How many kinds of device are there? | Seven: heater, wall, mover, valve, cell, chiller, burner | fc-s18 adds the eighth, the source; fc-s19 is its first user |

### The design for fc-s19

**1. The fusor is a building of its own** [A, from the owner's aim]. 3 x 3, its own picture and painted cutaway, standing in the corner of the
works and linked to the kettle that uses it. It eats power while it runs and nothing while it does not. One fusor serves several kettles **in
turn, never at once**: it drives one named step in one vessel, as fc-s18 says.

**2. Three sources, three tiers of cost and danger** [O, card `fc-neutron-source`; the tiers are the agent's]:

| Source | How it is got | How it plays | Its danger |
| --- | --- | --- | --- |
| **A sealed source** | Bought, or salvaged from a wreck or an old works | A trickle: a long batch for a little neutroamine. The cheap, nasty start, with no power and no heavy water | **Always on, powered or not.** It must have a shielded niche of its own, and whoever hauls it takes a dose |
| **A fusor** (ours) | Built, and fed heavy water | The working source: a batch in a day, for real power | A dose while it runs, and nothing when it is off. A power cut stops it, and the batch with it |
| **Rimatomics' research reactor** | That mod active, and the reactor already built | The strongest, with no fusor and no heavy water at all: a reward for a colony that went nuclear already | Its own, which that mod already models; ours adds none |

**3. Heavy water is what the fusor drinks** [A]. **Its cost is authored**, and the record says so plainly: in truth a fusor burns milligrams a
batch, so a real figure would make both the plant and the trade pointless. A batch wants a few litres, which is what makes the three ways worth
having at all:

| Way | What it is | Where it sits [A] |
| --- | --- | --- |
| **The cell's cascade** (an upgrade) | A cascade on the hydrogen cell that keeps the water the cell leaves behind. Free, and slow | First and cheapest. Enough for the sealed source's trickle, never enough to keep a fusor busy |
| **A plant of its own** | Exchange towers, hot and cold, with a gas that carries the heavy hydrogen between them. **Its gas is a poison**, and it leaks as chlorine does: no setting (the RimWorld exception) | The steady supply, for power and a hazard of its own. One picture and cutaway |
| **Bought** | A drum from a trader or a town | For a hurry or a colony with no power. **A row in `config/trade-stock.json`** in the commit that makes the item |

**4. The dose, and shielding that matters** [A]. One map component on the hot-dust pattern: a pass an hour or so, only while a source is
running (or always, for a sealed one), giving a dose to everyone within so many cells, **falling with distance** and **cut by what the walls
between are made of**. Water, wax, stone and concrete are good against neutrons; **steel is poor**, which our radiation model already says
[R: nuclear strike effects]. That is what makes "shield it" a thing a player does with a wall, not a number on a tab.

- **Setting: "Neutron sources give a dose", on** [A], in D'thorga Chemistry's section. Off, the sources still work and nobody is harmed.
- **Without D'thorga Medical there is no dose at all**, because there is no model to take it (the one door). The works still runs.
- **The alert and the Machine tab** say which source is running and that it is unshielded, so the first warning is not a colonist's sickness.

**5. What keeps it from being a reactor** [A, holding the owner's ruling of 15 Dec 2026]. fc-s18's config check stands: a source's power for each
mole of neutrons must exceed the heat those neutrons give. **One correction to that check, found in working the figures on 30 Dec 2026**: the
floor must count the source's own reaction heat as well as the step's, since a fusor that made the neutrons also made that heat. With both
counted the fusor's draw is set well above the floor, so no arrangement of ours ever gives power back.

**6. What ships with it** [A]: the fusor and the heavy water plant (two buildings), a sealed source item, heavy water as a substance and as a
bought good, the source device's first use, the dose component, one setting, and the trade rows for the two new goods.

### What fc-s19 changes in the other designs

| Where | What changes |
| --- | --- |
| `config/designs/fc.json`, **fc-s19** | Becomes **firm** with pieces: the sources (s19.1), heavy water three ways (s19.2), the dose and its setting (s19.3). `after` stays fc-s18. **Edited with this plan** |
| fc-s2 (the first kettle) | Unchanged: it already waits on fc-s19 |
| The hydrogen cell (`Plant_Gases.xml`, `Upgrades.xml`) | Gains the cascade upgrade beside the second cell stack. No change to the cell itself |
| [Machine systems](machine-systems.md) | **Nothing new asked of it.** The source link is a plant device, not a machine system |
| The dose model ([health layer](../systems/health-layer.md), [medical radiation](../systems/medical-radiation.md)) | **Nothing changes there**: ours is one more caller of the one door, as hot dust and the carried generators are |
| [Nuclear strike effects](../world/nuclear-strike-effects.md) | Its judgement that steel is poor against neutrons is what the walls rule leans on. No edit |
| The tie-in register | **A row** for Dubs Rimatomics: the research reactor as a neutron source, **XML only**, in `mods/PhobosChemistry/Mods/Rimatomics` (a new folder for that mod in this mod), in the slice's own commit |
| `config/trade-stock.json` | Two rows: heavy water and the sealed source. Lean [A]: heavy water by the `LabChemicals` tag as our other chemicals are; the sealed source by our own chemicals trader and exotic traders only |
| The test list | Rows when it is built, not before |

### Thought through ahead, for fc-s19

- **A source in a vehicle or a submarine** is not in this slice. The survey truck already carries a sealed logging source as an upgrade [R], and the two stay apart.
- **Salvage**: a sealed source found in a wreck is a story a later slice can tell; fc-s19 only needs it to be buyable.
- **Speed**: one list lookup an hour on a map with no source; a short pass where there is one.
- **Saves**: the buildings and the item are ordinary things; the dose component saves nothing. Safe to add and to remove.
- **Another game**: the dose-with-distance-and-walls rule is game-free and belongs in the kit; the buildings are RimWorld's.

## fc-s20 as built (30 Dec 2026)

**Built** on the owner's go of the same day [O, by card: "Go for the ore and the leaching tank first"]: borate ore (D'thorga Chemistry 0.33.0), batch work joined to a works
(D'thorga Framework 0.1022.0), the leaching tank (Framework 0.1023.0, Chemistry 0.34.0, and D'thorga Signals and Society 0.620.1 for its
research's joint field). No setting is added. [The plan](#the-plan-for-fc-s20-30-dec-2026) stands except where this part
corrects it. Marks as in the plan.

| Piece | Where | What it does |
| --- | --- | --- |
| **The ore** (FC60, FC61) | `BorateOre.xml` | As common as jade in a hill, 40 to a rock; one entry in the deep ores |
| **Batches** (FC66) | `Rules/PlantBatch.cs`, `PlantBatchSpec.cs`, `PlantSteps.cs` | Steps with a least time, an end, needs and changes, moved by `StepRule`. They begin by themselves, so no job starts one: that is the kettle's |
| **The tank** (FC62, FC67) | `Plant_LeachingTank.xml` | 3 by 3; five steps; acid out, limestone back as blocks |

### What building it found (fc-s20)

- **The gas may go only after the limestone has.** Carbon dioxide's pressure drives this change, and let down over the limestone it would run back. So the filter is its own step, hot and
  under pressure, before the cooling. The plan had no order for them.
- **It leaches at 65 °C and up to 8 bar.** Published work leaches this ore with carbon dioxide under pressure at 40 to 70 °C, at far higher pressures (Gönen and others, 2016, read in its
  abstract) [R]. The speed is authored [A], so that a kiln's gas sets the pace.
- **Boric acid's figures are published** (CODATA and NIST) [R]. **No published heat of forming was found for the ore's mineral, colemanite**: ours is authored [A], and says so in its Def.
- **One kiln at full fire makes gas for about two batches a day**, by the rule tests. A urea works on the same pipe takes its share of it.

### The agent's choices, for the owner to revise (fc-s20)

| What | Figure |
| --- | --- |
| The tank | 240 steel, 6 components, 20 cloth, skill 7; about 3 kW while it warms |
| A batch | 15 kg of ore; steps of at least 1, 3, 2, 2 and 1 hours |
| **Boron refining**, a project of its own | 1,600, after nitrogen fixing |
| Wear | The filter cloths come to half in about two weeks of batches, the rest in about two months |
| Prices | Ore 1.5 a kilogram, boric acid 3 |
| Sounds | Borrowed from the urea works and the kiln; the tank has none of its own |

## The owner's answers, 1 Jan 2027

Four cards, asked in the session and answered at once. The chosen option is first in each row.

| Card | The owner's choice | The others offered |
| --- | --- | --- |
| How far may be built today? | **"The whole road"**: the neutron sources (fc-s19), the three boron buildings (fc-s21) and the kettle (fc-s2), in one or two landings. **This is the go for fc-s19 and fc-s21** | "Boron line and neutrons only"; "Boron line only" |
| The pictures | **"Up to US$5, all at once"** | "Up to US$5, one pilot first"; "Up to US$3, map pictures first" |
| Acetylene for the cage | **"Carbide from the arc furnace"**: one solid good, calcium carbide, made by a new arc furnace job or bought; the cage reactor adds the water itself | "Bought cylinders only"; "A carbide furnace of its own" |
| After the kettle, what next? | **"What goes wrong" (fc-s11)**, **"Fermenter and drugs" (fc-s3 and fc-s6, with purifying)** and **"Luciferium and glitterworld" (fc-s8 to fc-s10), a plan only for now** | "Stop and play first" |

**All sixteen pictures are drawn and picked** (the same day, US$1.81): all are in the game, with a seventeenth for the
heavy water cascade, and their originals are on `art-masters`.

## fc-s21 as built (1 Jan 2027)

**Built** in D'thorga Framework 0.1067.0 and D'thorga Chemistry 0.51.0, with D'thorga Signals and Society for its research's joint field. No setting is added. FC67's plan stands, except where
this part corrects it. Marks as in the plan; **every size, time, wear and price is the agent's** [A], for the owner to revise. The heats and yields follow from the substances.

| Row | What | How it is built |
| --- | --- | --- |
| **FC71** | **Several kinds of batch in one works** | `<batches>` in place of `<batch>`; a control's option names the kind made next, and one under way is finished first. A step may `spares` a part its heat wear. Game-free |
| **FC72** | **The roasting furnace, and carbide from the arc furnace** | 18 kg of boric acid to 10.1 kg of boron glass: 4.6 h and 21 kWh cold, 3.2 h and 14 kWh hot. The arc furnace's second batch: 26 kg of quicklime and 23 kg of charcoal to 29.7 kg of carbide, 5.8 h and 108 kWh, its lining spared |
| **FC73** | **The hydride line** | 6 kg of glass, 18.4 kg of chlorine, charcoal, hydrogen and water to 2.1 kg of decaborane and 59 kg of hydrochloric acid, about 23 h and 72 to 78 kWh |
| **FC74** | **The cage reactor** | 2 kg of decaborane and 1.2 kg of carbide to 2.35 kg of carborane, about 8 h and under 1 kWh. It adds the water itself; its acetylene stays under 1.2 bar |

### What building it found (fc-s21)

- **A hot vessel takes more than its batch.** Tipped straight from a hopper, the hot furnace went on taking acid as it turned it, and made two batches' glass in one. Each charge into a hot
  vessel is now measured out into a small box first. The kettle's oxygen and ammonia want the same.
- **All the chlorine comes back out as acid.** The plan called it a waste to be got rid of. The cell hall's smiths use it, so it is the line's second product, and its tank can stop the line.
- **Water comes from a well**, or from Dubs Bad Hygiene's plumbing, as the leaching tank's does.
- **Decaborane is no trader's good, to buy or to sell** [A]: a colony that wants it makes it, and one that does not buys the finished cage.
- **Two researches, not one** [A]: boron refining covers the two machines that harm nobody, and boron cages (2,600) the two that may.

## fc-s19 and fc-s2 as built (1 Jan 2027)

**Built** in D'thorga Framework 0.1069.0 and D'thorga Chemistry 0.53.0, with D'thorga Signals and Society for the two projects' joint field. The plans stand, except where this part corrects
them. **Every size, time, dose, cost and price is the agent's** [A], for the owner to revise. Two settings, both on: **"Neutron sources give a dose"** and **"Batches spoil when they stand"**.

| Row | What | How it is built |
| --- | --- | --- |
| **FC57** | **Heavy water, three ways** | The cell's cascade: about 1 kg a day. The plant: about 8 kg a day on some 5 kW, with 10 kg of hydrogen sulphide going round in it, which leaks by blows and by worn seals with no setting. Or 15 silver a bottle |
| **FC58** | **Three sources** | The fusor: 8 kW while a kettle calls it and nothing otherwise, 4 kg of heavy water a batch. The sealed source: bought only, 900 silver, a third of the strength, never off. Rimatomics' research reactor: twice the strength, in data. Each serves **one kettle at a time**, within 8 cells |
| **FC58** | **The dose** | 0.05 Gy an hour one cell from the fusor, 0.02 from the sealed source, falling with the square of the distance, to 12 cells. Each wall between passes 0.15 (stone), 0.4 (wood), 0.75 (metal) or 0.6 (anything else). A packed or carried sealed source gives it too |
| **FC63, FC69** | **The chemist's batch** | Keep at least (0, 25, 75, 150; starts at 0), Least skill (6, 8, 10), One batch now. 70% at Intellectual 6, all of it from 10 |
| **FC64** | **A batch that stands** | Six hours of grace at each stop, then down to half over a day, and never less. One that waits its turn at a busy source does not stand, and a finished one keeps |
| **FC68** | **Oxygen** | Flasks or our pipe; with Vanilla Gravship Expanded, its canisters or its oxygen pipe |
| **FC70** | **The time** | By simulation about 23 h on the fusor, 63 h on the sealed source, 13 h on the reactor |

### Two cards, 1 Jan 2027

| Card | The owner's choice | The others offered |
| --- | --- | --- |
| How the cascade looks on the cell | **"One more paid picture"** (US$0.121) | A drawn one in code; the second stack's picture again |
| Which of its two tries | **"Try 2"** | Try 1 |

### What building it found (fc-s19, fc-s2)

- **The sealed source cannot pass the "no reactor" check, and need not**: it draws nothing because it is a grain of something decaying, as a radioisotope generator's is. The check holds for any source
  that is a works of ours, and counts the heat of making the neutrons as well.
- **Heavy water is never made from light water in the sums.** It comes from the ground as its own substance, through a well of its own, so that no atom changes unasked. How much a well gives is authored:
  a real plant passes tens of tonnes of water for a kilogram, and ours passes thirty kilograms.
- **The gas goes round for ever**, so a store may now say that it `circulates`: standing full is then no fault.
- **75 neutroamine weigh 1.5 kg, and a batch makes 1.66 kg of the amine. With the bed the 100 weigh 2 kg**, more than the pot holds [A]: the bed is worth a third more, and the sums are not stretched to hide it.
- **It waits for 6 kg of ammonia in its inlet before any batch**, bed or no bed. Begun with less, the measure would stop half full and the batch would spoil.
- **The pipe tie serves any network made with Vanilla Expanded Framework's pipe system**, by name, in one small assembly (`PhobosFramework.Plants.Pipes`), not a Gravship one. **No entry in
  `config/patch-watch.json`**: that list is for a feature we wait for another mod to gain, and we wait for none. An update that changes the pipes shows in `assembly-archive.py compare`.
- **Two kettles may both be begun when one batch would do**, if two chemists set out at once. At most one batch more than asked.

## The plan for fc-s20 (30 Dec 2026)

**The ore and the leaching tank have their go; the other three buildings wait for the owner's word once the tank is played** [O, 30 Dec
2026: "Go for the ore and the leaching tank first"]. Rows FC60 to FC62, FC66 and FC67: borate ore in the hills and deep down, and the line
that turns it into the cage neutroamine is built on. Written game-first. Its older answers hold: **surface ore with deep ore second** [O],
**every step a batch of its own** [O, card `fc-boron-chain`], and **"I want to keep the dangerous boron steps XD"** [O].

**Changed the same day, in the session that planned the kettle: each stage is a building of its own** [O, by card: "A building for each
stage"], where this plan first said "the four reactions as data on vessels the works already has". No machine of ours does more than one
job, so there were no such vessels [code]. **The list is now two slices**: `fc-s20` is the ore and the leaching tank, and `fc-s21` the
roasting furnace, the hydride line and the cage reactor ([the four buildings](#the-four-boron-buildings-fc66-fc67), below).

### The four questions (fc-s20)

| | |
| --- | --- |
| **What it lets a player do** | Feed the works from their own hillside, through a line that gets more dangerous the closer it comes to the cage |
| **What it stops** | Making neutroamine our way with no ore and no chlorine. Running the hot line in the same room as anything that matters |
| **What it changes** | Which hills are worth a road, what the lime kiln's carbon dioxide is worth, and where the works puts its walls |
| **Who notices** | The miner and the excavator's driver, whoever is downwind, the doctor, traders |

### The design for fc-s20

**1. Borate ore, in the hills and deep down** [O]. One ore, **colemanite**, as a mineable rock on the game's own pattern (the jade rock's shape:
a tinted vanilla rock atlas, so **no new rock picture**), and one entry in the game's deep-ore list so the survey truck, a ground scanner, the
drill rig or a deep drill find it [R]. **How common is authored** [A]: uncommon, about as a hill holds jade, so a map may have none and a road to
a neighbouring hill is a real decision. The ore item needs an icon.

**2. Four stages, each asking the colony for something different** [A]. The seven real steps of the old draft collapse to four, each **one batch
of its own** as the owner chose:

| Stage | What goes in, what comes out | What it asks of the colony | Danger |
| --- | --- | --- | --- |
| **1. Leach** | Ore, the lime kiln's **carbon dioxide** and water, in a pressure vessel, give **boric acid** and limestone, which goes back to the kiln | Ore, pressure, and a kiln already running: the works it already has, in a loop | Low. The friendly end of the line |
| **2. Roast** | Boric acid, heated, gives **boron glass** | Heat and power | Low: hot |
| **3. The hot line** | Boron glass, carbon and **chlorine**, then hydrogen, give the **hydride** (diborane, then decaborane) | Chlorine (bought, or from a [cell hall](cell-hall.md) since Chemistry 0.49.0), carbon, the works' own hydrogen, and room to stand apart | **High**: the hydrides catch fire in air and poison. **Always, no setting** (the RimWorld exception). Carbon monoxide comes off it too |
| **4. Close the cage** | The hydride with **acetylene** gives the **carborane cage**, which then takes its amine | Acetylene (bought in cylinders at first), and nerve | **High**: acetylene lets go if it is pressed or knocked. The last step before the kettle |

- **Why four and not seven** [A]: industry's extra steps ask the same thing of a colony twice. Four stages give four different problems —
  a loop with the kiln, heat, a machine to keep apart, and a gas that will not be pressed — and keep every dangerous one the owner asked to keep.
- **Chlorine and acetylene are bought at first**, so **fc-s20 waits on no other record**: the cell hall (chlorine, built in Chemistry 0.49.0) and a carbide
  furnace (acetylene, not built) are the ways to stop buying them.
- **Nothing is enriched.** Only about a fifth of natural boron catches a neutron, and at a small share turned that is plenty [O, card `fc-turned-share`]:
  the ore goes in as it comes out of the hill.

**3. What a player reads** [A]: the flavour that was the old draft's spine lives in the descriptions. The hydrides were made by the tonne in the
1950s as a jet fuel that burned with a green flame and was given up; boric acid is an old insecticide and antiseptic; acetylene is the welder's
gas, kept dissolved in a cylinder because it will not be pressed on its own. **Three sentences, not three pages.**

**4. What ships with it** [A]: the ore rock and its item, four or five substances (boric acid, boron glass, the hydride, acetylene, the cage),
**four buildings, one for each stage**, item icons, and the trade rows. **No sealed-room check**: the hydride line works anywhere [O, below].

### The four boron buildings (FC66, FC67)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| FC66 | **A batch's steps work a works' own devices** | Stepped work (MS21) is built in the Framework's core, and a works' heaters, pumps and valves are set only by the player's controls and by upgrades [code: `SteppedWork.cs`, `PlantSpec.cs`]. **Nothing joins the two.** A works gains steps of its own: each has its least time, what ends it, what it needs, and **the changes it makes to the works' devices while it runs**, in the words a control's option already uses (`PlantChange`). The rule that moves a step stays the one there is (`StepRule`), and the step shows as a reading on the Machine tab, as MS21 says | **Lets** any works run a batch: charge, heat, hold, cool, discharge. **Stops** nothing. **Changes** a works from always-on to a rhythm. **Noticed by** the Machine tab, the log, the works' own line | C#, in the plants part (`src/PhobosFramework.Plants/`), which is where its first user is; one comparison a look | None |
| FC67 | **A building for each boron stage** [O] | **Leaching tank** (3 x 3): ore, the kiln's carbon dioxide and water in, boric acid out, limestone back for the kiln. **Roasting furnace** (3 x 2): boric acid to boron glass. **Hydride line** (3 x 3): boron glass, carbon, chlorine and hydrogen to the hydride. **Cage reactor** (3 x 2): the hydride and acetylene to the carborane cage. Sizes are authored [A] | **Lets** a colony see its boron line as a row of machines, and wall off the one that burns. **Stops** running the whole line in one corner. **Changes** how much floor the works takes. **Noticed by** whoever is downwind, haulers, raiders who have seen it | Four plants on the model, each with batch work (FC66). **Eight paid pictures**, a map picture and a painted cutaway each | The hydride line and the cage reactor: **high**, and always, with no setting (the RimWorld exception). The other two: low |

- **The leaching tank is built first, with the ore** [O], and is **the first machine that works in batches**: FC66 is built and played there
  before the kettle exists. The owner skipped the mock-up page for that reason [O, by card: "Skip it; the leaching tank shows the pace"].
- **The hydride line works anywhere** [O, by card: "Works anywhere; a leak is the lesson"]: in a room or outdoors, with no check on where it
  stands. It warns of where it stands, and leaks and burns there. Walls and distance are the player's, as with the neutron source.
- **Each line balances** [checked 30 Dec 2026, by count]: Ca2B6O11·5H2O + 2 CO2 + 4 H2O → 2 CaCO3 + 6 H3BO3; 2 H3BO3 → B2O3 + 3 H2O;
  B2O3 + 3 C + 3 Cl2 → 2 BCl3 + 3 CO, then 2 BCl3 + 6 H2 → B2H6 + 6 HCl and 5 B2H6 → B10H14 + 8 H2; B10H14 + C2H2 → C2B10H12 + 2 H2.
  **The hydride line gives off hydrogen chloride and carbon monoxide**, which is what makes it the one to wall off.
- **The amine goes on in the kettle, not in the cage reactor** [O, by card, in [fc-s2's plan](#the-plan-for-fc-s2-30-dec-2026)]: so the last
  boron stage ends at the bare cage, and `fc-s20.4`'s old name ("and the amine on the cage") is corrected.
- **Picture budget** (picture-budget, kit 1.366.0, RimWorld's rule): 8 pieces, 8 files; 9.23 MiB packed, 36.9 MiB unpacked. Arithmetic, not
  read from a graphics card. Canvases of 512 x 512 or 576 x 384 on the map and 1,536 x 1,024 for a cutaway, as the works' other machines [Defs].
- **Held to the owner's test for new materials** (30 Dec 2026, for every game, passed on by the session writing
  [the huge machines](huge-machines-and-process-machinery.md); the rule's own home is to be `external/phobos-modkit/rules/designs.md`): a new
  good is in the thing's own bill and never a step laid first, replaces a good and never lengthens a bill, is asked for only by big things in
  round amounts, is buyable or bench-made from the first day, and needs no babysitting. **Boric acid, boron glass and the cage are buyable
  from the first day**, so any stage can be skipped by buying its product. **Two exceptions, with their reasons**: the chain is four goods
  long because the owner chose every step a batch of its own and a building for each; and the hydride is sold by nobody, because nothing
  sane ships it, which is the danger the owner asked to keep. A colony that will not make it buys the cage.

### What fc-s20 changes in the other designs

| Where | What changes |
| --- | --- |
| `config/designs/fc.json`, **fc-s20** | Becomes **firm** with pieces: the ore (s20.1), the two mild stages (s20.2), the hot line (s20.3), the cage (s20.4). **Edited with this plan.** **Changed again the same day**: `fc-s20` is the ore (s20.1), batch work joined to a works (s20.2) and the leaching tank (s20.3), with its go; **`fc-s21`** is the roasting furnace (s21.1), the hydride line (s21.2) and the cage reactor (s21.3), with none. `fc-s20` no longer comes after `fc-s18`: neither the ore nor the tank has a nuclear step [A] |
| [The lime kiln](chemistry.md) | Its carbon dioxide gains a second taker, the leaching tank, beside the urea works. The rotary kiln of [the huge machines](huge-machines-and-process-machinery.md) does not take that part: its carbon dioxide leaves by the stack with the flue gas (that record's own line, by its session, 30 Dec 2026). Limestone from the tank feeds either kiln |
| [Machine systems](machine-systems.md) MS21, [the blast furnace](blast-furnace.md) HM186 | **The leaching tank is stepped work's first user, the kettle the second, the charcoal retort the third.** Those records' lines are mended by the session that holds them, the same day; machine systems' "its first user is `fc-s2`" is **reported, not edited** |
| [Cell hall](cell-hall.md) HM165 | It already names the boron refining as a taker of its chlorine. **No `after`**: chlorine is `PhobosChlorine` since Chemistry 0.49.0, in cylinders and by pipe, bought or made |
| [Huge machines](huge-machines-and-process-machinery.md) | A carbide furnace for acetylene would belong there, with the blast furnace chain's carbon. **Reported, not written**: no row is added by this plan |
| [The excavator](../vehicles/vehicle-excavator.md), [survey truck](../archive/vehicle-survey-truck.md), [drill rig](../archive/vehicle-drill-rig.md) | **Nothing to change**: they work any ore the game knows, by the game's own marks and deep-ore list |
| `config/trade-stock.json` | Rows for the ore, boric acid, acetylene, the cage and bought chlorine. Lean [A]: the ore and boric acid by the bulk goods and `LabChemicals` tags; the hydride **sold by nobody**, as nothing sane ships it |
| `docs/player-guide/` | A chapter change only when it is built, as the gate holds |

### Thought through ahead, for fc-s20

- **A hole in the line stops the works**, which is the point: a colony that cannot get chlorine cannot make the cage, and must buy the cage or the neutroamine.
- **Fire in the hot line** is the tank farm's rule, which already burns and spills without a setting.
- **Saves**: ore in rock and in the deep grid are the game's own; the substances are held by name. Safe to add; a map already generated gains no ore, which the record should say in the guide.
- **Another game**: the four-stage shape is a design, not code; the reactions are data.

## The plan for fc-s2 (30 Dec 2026)

**It has the owner's go, to be built once what it waits on is built** [O, 30 Dec 2026, by card: "Go, once what it waits on is built"]:
`fc-s18`, `fc-s19`, `fc-s20`, `fc-s21`, and its pictures picked. **Built since** ([as built](#fc-s19-and-fc-s2-as-built-1-jan-2027)). A second round of eleven cards the same day
changed parts of this plan; **[the second round](#the-second-round-30-dec-2026) is the newer word wherever the two differ**, and the
sentences it overtook are marked where they stand.

Rows FC6 to FC8, FC17, FC23, FC63 to FC65 and FC68 to FC70: **the first kettle**, where the works finally makes
something. Written **game first**, to the owner's aim of 30 Dec 2026: a dangerous machine in the corner of the works that you
shield, feed and keep people away from. Its seven choices were answered by the owner in the session that planned it (30 Dec 2026,
[the cards](#the-cards-and-the-owners-answers-for-fc-s2-30-dec-2026)). **Its older answers hold**: the works' own gases first
(card `fc-first-route`), the game's neutroamine stays plain (card `fc-lots`), and it is built before the model's cost line
(card `fc-wait-cost`).

Marks: [O] the owner; [A] the agent's choice, for the owner to revise; [code] read in our code on 30 Dec 2026; [Defs] from the
Def tools on the owner's mod list; [R] another record of ours.

### The four questions (fc-s2)

| | |
| --- | --- |
| **What it lets a player do** | Make neutroamine, in quantity, from limestone, air, water and their own hillside: a stack of 75 from one batch, where the rim only ever buys it or renders it from meat |
| **What it stops** | Treating the works as scenery. A batch wants somebody to start it and somebody to come back for it, and the neutron source beside it wants a wall between it and everyone else |
| **What it changes** | The works stops being a fertiliser plant with a sideline and becomes the colony's chemical industry. Spare power, a spare chemist and a shielded corner are suddenly worth having, and the ammonia converter gains a second customer |
| **Who notices** | The chemist who starts it; whoever walks past the source; the Machine tab and the log; haulers; every other mod's bill that takes neutroamine; traders; sleeve gestators, where Altered Carbon 2 is active (SV32) [R] |

### What a batch is

**One batch is a day's work and a full stack** [O, card of 30 Dec 2026]:

| | |
| --- | --- |
| **What it gives** | **75 neutroamine**, one full stack, authored [A, from the owner's answer] |
| **How long it takes** | **About a day** of game time, so the kettle is an event, not a conveyor |
| **Why that size** | The owner's rule is that the long way is rewarded with yield (card `fc-yield-size`, "about three times"). **The record's old figure of 18 was wrong by the day**: a Factory Additions synthesizer makes 6 in 4,800 ticks, which is about 75 a day if it is kept fed, so 18 a day made the hardest route the slowest in the game [Defs, worked 30 Dec 2026]. At 75 a batch our kettle matches a synthesizer that never stops, **and eats no meat at all**: that machine would want some 250 human meat a day to keep up |
| **What it is worth** | About 450 silver a batch at the item's 6 silver [Defs]. Three batches grow the cheapest Altered Carbon sleeve (228) [R] |

### How it plays

**1. The kettle is one building, and the bed is one of its upgrades** [O, card of 30 Dec 2026: "Make it a kettle upgrade"]. The
amination bed (FC8) was drawn as a building of its own before the lithium amine was picked; with the boron line now closing the
cage and adding its amine (`fc-s20.4`), a separate bed had no job left in the first kettle. As an upgrade it has one, and **the
owner's own reason for keeping ammonia in the route is written into the design** [O, their words with the card]: "I feel ammonia
gives it some honesty too due to dead tissue/meat, ammonia-based compounds, amines/neutro[amine], etc." So:

- **A plain kettle takes the cage, ammonia from the pipe and liquid oxygen** (the second round, below; this line first said "the works'
  own gases"), and gives 75. The ammonia converter is on the
  critical path from the first batch, which is what makes the works one works rather than two.
- **The amination bed upgrade gives 100 a batch for twice the ammonia** [O, card of 30 Dec 2026; the figures are authored, A]. It
  is drawn on the kettle once fitted, as the shared rule asks, and it needs its own small picture before it ships.
- **One building, two paid pictures** (a map picture and a painted cutaway), where the old plan wanted four. That is the one wait
  this slice has left.

**2. Two visits, and a shielded gap between them** [O, card of 30 Dec 2026: "Start it, come back to empty it"]. The chemist starts
the batch; the steps then run by themselves (FC6, built as MS21); when it is done the kettle holds it until somebody draws it off.

- **Nobody need stand near the kettle while the source is running**, which is the point of the source being dangerous: the dose
  (`fc-s19`) is something the player designs a room around, not something a job forces on them.
- **A finished batch waits in the kettle, and the next cannot start until it is drawn off.** The Machine tab says "waiting to be
  emptied", and that is the one thing it waits for.
- **Loading, cleaning and mending stay haulers' and builders' work** (FC23, unchanged).

**3. A batch that stands begins to spoil** [O, card of 30 Dec 2026: "It waits, and slowly spoils"]. When the power or the neutron
source stops mid-batch, the batch pauses where it is.

| | |
| --- | --- |
| **The grace** | **About six hours** of game time, in which nothing is lost [A] |
| **After it** | The batch loses what it will give, **down to half and no further** [A], over about a day |
| **The warning** | From the moment it pauses: the kettle's own line, the Machine tab's step, and the works' one alert say it is standing and what it will cost. **The player can always see it coming**, as the honest-data rule asks |
| **Why not lose it** | A solar flare costing a whole day and everything that went in is the kind of loss that teaches a player to stop using a machine |

**4. What the chemist brings to it** [O, card of 30 Dec 2026: "A better chemist gets more"]. Intellectual, as seeing to a machine
already uses [R: the chemistry chapter]:

- **Intellectual 6 to start a batch at all**; below it the button is greyed with its reason, as the shared rule asks.
- **At 6 a batch gives about 70 per cent; at 10 and above, all of it** [A, the figures]. Ten is already the level at which somebody
  sets one of our machines perfectly, so the works has one ladder, not two.
- **It is shown before the batch starts**, on the button, with no dice: "Thrumbo-hide Wren, Intellectual 7: about 80 of 75". The
  share is settled when the batch is started, by who started it, and does not change if somebody else empties it [A].

**5. Batches are ordered by a level, as the tanks are** [O, card of 30 Dec 2026: "Keep a stock level"]. The kettle's window carries
what the fuel tank's already does, which the player has met before:

| Control | What it does |
| --- | --- |
| **Keep at least** | How much neutroamine to keep about the colony. Below it, the chemist starts another batch; at or above it, the kettle rests |
| **One batch now** | Starts a single batch whatever the level says |
| **Stop after this batch** | Finishes what is running and then rests |

- **It starts at zero**, so a new kettle does nothing until the player asks it to [A]: a machine that starts eating the colony's
  cage the moment it is built would be a nasty surprise.
- **The count is of neutroamine the colony can reach**, on the same footing as a tank's "leave out" [A].

### What ships with it [A]

| Piece | What it is |
| --- | --- |
| **The jacketed kettle** (FC7) | One building on the one systems model, with its steps (FC6), its parts, its heat, its window and its cutaway |
| **The amination bed upgrade** (FC8, reshaped) | An upgrade of the kettle: 100 a batch for twice the ammonia, drawn on the machine |
| **The route** (FC17) | The reactions as data: the cage and the works' gases in, neutroamine out, with the nuclear step `fc-s18` gives and the source `fc-s19` gives |
| **The chemist's batch** (FC23, FC63 to FC65) | The job that starts one, the level that orders them, the skill that sets the share, and the spoiling of a batch left standing |
| **One setting** | **Batches spoil when they stand**, **on** (below) |
| **Oxygen, and the tie** (FC68) | A hatch and a port for our liquid oxygen; with Vanilla Gravship Expanded - Chapter 1, its canisters and its oxygen pipe (the second round) |
| **The least-skill row** (FC69) | Three buttons on the kettle (the second round) |
| **Research** | The works' own project, after works refinement [A], named and costed in the slice |
| **No trade row** | Neutroamine is the game's own item and already has its traders [Defs]. Nothing new is sold by this slice |

### The new rows

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| FC63 | **A level orders the batches** | Keep at least, one batch now, stop after this batch, as a fuel tank's levels [O] | **Lets** the works be set and left. **Stops** the kettle eating the cage unasked, since it starts at zero. **Changes** nothing for a player who orders each batch by hand. **Noticed by** the chemist's job list | The model's stepped work; a comparison a look | None |
| FC64 | **A batch that stands spoils** | Six hours' grace, then down to half over a day, warned from the first moment [O] | **Lets** a power cut matter without being ruinous. **Stops** leaving a finished batch in a dead kettle for a season. **Changes** what a battery bank is worth to the works. **Noticed by** the alert, the Machine tab, the kettle's own line | A figure on the step; no new look | **Moderate**: a slow loss the player is warned of, so its setting starts **on** |
| FC65 | **The chemist's share** | Intellectual 6 to start; about 70 per cent at 6, all of it at 10, shown on the button before it starts [O] | **Lets** a good chemist be worth having. **Stops** a colony with nobody able starting one at all. **Changes** who is worth training. **Noticed by** the button, the log's entry for the batch | A read of one skill when a batch starts | None |

### Settings

**One new setting** [A], in D'thorga Chemistry's section, to be reported to the owner in the reply that delivers the build:

| Setting | What it does | Default |
| --- | --- | --- |
| **Batches spoil when they stand** | Off, a paused batch waits for ever and loses nothing. On, FC64 above | **On** (a moderate risk, by the shared rule) |

### What fc-s2 changes in the other designs

Checked on 30 Dec 2026 against every list in `config/designs/`, the records that name this slice, the saved handoffs and
`outstanding-work.md`.

| Where | What changes |
| --- | --- |
| `config/designs/fc.json`, **fc-s2** | Its name drops the amination bed as a building; it gains rows FC63 to FC65; its `waits` becomes **the kettle's two paid pictures and the bed upgrade's small picture**, one card each, where it said four pictures for two buildings. Its `after` is unchanged: fc-s1, ms-s11, fc-s18, fc-s19, fc-s20. **Edited with this plan** |
| This record, **FC8** | The amination bed stops being a building of its own and becomes the kettle's upgrade, with the owner's reason. **Edited with this plan** |
| This record, **FC59's balance paragraph** | "About 18 against Factory Additions' 6" is **corrected to 75 a batch**, with the day-by-day working that showed 18 to be wrong. **Edited with this plan** |
| This record, the **game-first note** | Its yield line follows the same correction. **Edited with this plan** |
| [Machine systems](machine-systems.md) MS21 | **Nothing changes, and this is its first user in play**: the record already says so, and says the kettle brings the job that starts a run. The job is this slice's |
| [Analyser bench](../signals-and-defence/analyser-bench.md) | **Nothing changes.** Its status says "`fc-s2` needs AB1", which was true when the assay was in this slice; the assay is `fc-s4`'s (FC14), and the kettle needs no bench. **Reported, not edited**: that record is not claimed by this session, and its line is a pointer, not a rule |
| [Secured aboard](../space/secured-aboard.md) | **Nothing changes.** It already says a trip stops a batch as a power cut does, and that what a stopped batch loses is this record's rule. **FC64 is now that rule**, so the pointer comes true |
| [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md) SV32, `sv-s11` | **Nothing changes**, and SV32's figures now work out: three batches of 75 grow the cheapest sleeve. `sv-s11` is a sketch after `fc-s2` and stays one |
| [Blast furnace](blast-furnace.md), [huge machines](huge-machines-and-process-machinery.md) | **Nothing changes.** Both name the kettle as stepped work's first user, which this slice makes true |
| `config/trade-stock.json` | **No row.** The product is the game's own item |
| The test list | Rows when it is built, not before |
| `config/decisions.json` | **The card `fc-game-first` is answered and removed with this plan** (below) |

### Thought through ahead, for fc-s2

- **A power cut** is FC64's whole subject: the batch pauses, warns, and spoils slowly rather than vanishing.
- **Other mods' bills** take our neutroamine without knowing: it is the game's own item, by the owner's answer to `fc-lots`.
- **Speed**: one plant more on the model's own look, once a rare tick. Nothing every tick. Measured once it stands, by the owner's
  choice of 24 Dec 2026 (`fc-wait-cost`).
- **Saves**: a kettle is an ordinary building; its step and contents save as every plant's do. Safe to add; removing the mod takes
  the kettle and leaves the neutroamine, which is the game's own.
- **A second kettle** needs nothing new: each is its own machine, with its own level, and they take turns at one neutron source
  because a source drives one step in one vessel (`fc-s18`).
- **Another game**: the kettle is RimWorld's; the batch level, the spoiling and the skill share are rules of the model, game-free.
- **Being wrong**: the batch size, the spoiling figures and the skill share are the first things to set again once it is played,
  which is what the stopping point after this slice is for.

### The cards, and the owner's answers for fc-s2 (30 Dec 2026)

Seven cards were asked in the session that wrote this plan, and **all seven were answered the same day** [O]. Every option offered
is listed, the chosen one first; the agent's lean is marked where it was taken.

| Card | Question | Options offered | Answer [O] |
| --- | --- | --- | --- |
| (batch size) | How much does one batch give? | **75, about one full stack** (the lean) · 225, three times a synthesizer's whole day · 18, but a batch takes a few hours · 18, a day each, as the record said | **75 a batch** |
| (the bed) | Does the amination bed still get built? | **Make it a kettle upgrade** · Drop it from this slice (the lean) · Keep it, and give it the job of adding the amine | **A kettle upgrade**, with the owner's reason: ammonia gives the route honesty, through dead tissue and meat, ammonia-based compounds, amines |
| (the bed's effect) | What does the upgrade do? | **More from each batch: 100 for twice the ammonia** (the lean) · Quicker batches · Steadier batches | **More from each batch** |
| (the chemist) | How much does a batch ask of the chemist? | **Start it, come back to empty it** (the lean) · Start it, then hands off · Start, tend in the middle, empty | **Two visits** |
| (interruption) | What happens when the power or the source stops halfway? | **It waits, and slowly spoils** (the lean) · It waits unharmed · The batch is lost | **It waits and spoils** |
| (skill) | How much does the chemist's skill matter? | **A better chemist gets more** (the lean) · Only a skill floor · Skill does not matter | **A better chemist gets more** |
| (ordering) | How are batches ordered? | **Keep a stock level** (the lean) · One at a time, by hand · Always, while there is feed | **Keep a stock level** |

**Where the owner chose against the lean: the amination bed.** The agent leaned to drop it from this slice, since the boron line
now adds the amine. The owner kept it as an upgrade and gave the reason above, which is the better answer: it keeps the ammonia
converter on the critical path from the first batch, and it keeps a route whose names a chemist can follow from meat and rot
through ammonia to the amine in neutroamine's own name.

### The second round (30 Dec 2026)

Planned again the same day by a second session, from the code as it stood and a check of the lists, the records that name this slice,
the saved handoffs and the other sessions at work. **Eleven cards, all answered by the owner in that session** [O]. Marks as above.

#### What the second round found

| Asked | Found | What the plan does with it |
| --- | --- | --- |
| Where does the cage come from? | `fc-s20` promised "vessels the works already has" for the boron stages. **There are none**: every machine of ours does one job [code, Defs]. The only general vessel in any plan was this kettle, which came after `fc-s20`: a circle | The owner chose **a building for each stage** ([the four boron buildings](#the-four-boron-buildings-fc66-fc67)), so the kettle makes neutroamine and nothing else |
| Will ammonia join the cage? | **Not by itself.** By the three molecules' own figures, cage + NH3 → amine + H2 has a free energy of about +70 kJ a mole at 80 °C, and an equilibrium constant near 5 x 10^-11: practically none reacts [mine, from fc-s1's Defs] | Something must carry the spare hydrogen away. With oxygen it becomes 2 C2B10H12 + 2 NH3 + O2 → 2 C2B10H13N + 2 H2O, which gives off about 180 kJ a mole and runs to the end. The atoms balance [by count] |
| Can a step switch a heater or a pump? | **No.** Stepped work (MS21) is in the Framework's core; a works' devices are set by controls and upgrades only [code] | FC66, built with the leaching tank, before the kettle |
| What is the helium worth? | A batch of 75 is 9.4 moles of cage. At one molecule in 20,000 turned it gives **0.002 g of helium**; at every molecule turned, 37 g [mine] | The helium is counted in the atoms and vented. **FC56's "helium for the weather station's balloons" is withdrawn** |
| How much heat is the neutron step? | 2.790 MeV an atom is 269 million kJ a mole [R, fc-s18]. A batch gives about 351 kWh at one in 2,000 turned, and about **35 kWh at one in 20,000**: some 1.5 kW while a day's batch runs (corrected by [fc-s18](#fc-s18-as-built-30-dec-2026)) | The share turned is authored at **one in 20,000** [A], a kettle's heat, which its jacket sheds into the room. Set again in play |
| What does that ask of the fusor? | fc-s18's check 7, with fc-s19's correction (the source's own reaction heat counts): for the fusor, about **5.3 kW** of heat in all for that batch in a day, at 7.30 MeV for each neutron a heavy-hydrogen fusor makes ([worked out](#fc-s18-as-built-30-dec-2026) from the masses) | **For `fc-s19`'s builder**: the fusor draws more than that, or the plant is a config error. Its plan sets the figure; this one only states the floor |
| How real is the neutron count? | The batch wants about 3 x 10^20 neutrons. A real fusor makes some 10^14 in a day [C, rough] | Game-ified, as FC59 already says. Said plainly here too |
| What does Vanilla Gravship Expanded offer? | An oxygen canister (`VGE_OxygenCanister`, 0.05 kg, 0.4 silver, bought only) and an oxygen pipe network (`VGE_OxygenNet`, on Vanilla Expanded Framework's pipe system) [Defs]. D'thorga Medical and D'thorga Vehicles already tie to that mod; D'thorga Chemistry does not | 20 canisters weigh what one of our 1 kg flasks does, so the tie counts by weight and needs no figure of its own |

#### What the second round changed

**1. The kettle wants oxygen** (FC68) [O, by card: "Liquid oxygen from our air plant and we could also have a tie-in with VGE - Chapter 1.
LOX could be an option too, again, from our own mods"]. The amine goes on in the kettle, by the works' own ammonia, and oxygen carries
the spare hydrogen away as water. **A batch takes 5 kg** [A, authored: the chemistry needs about 0.15 kg, and the rest leaves with the
spent gas]. It is got four ways:

| Way | What it is | Kind |
| --- | --- | --- |
| **Our liquid oxygen, by flask** | Haulers bring 5 flasks from the cryogenic air plant, or bought ones | Data: a hatch on the kettle |
| **Our liquid oxygen, by pipe** | The kettle takes it from our liquid pipe at any edge | Data: a port, as the air plant's own |
| **Their canisters** | With Vanilla Gravship Expanded - Chapter 1 active, haulers bring 100 oxygen canisters in place of the flasks | Data, in `Mods/VanillaGravshipExpanded`, a new folder of that mod in this one |
| **Their oxygen pipe** | The kettle joins their oxygen network and draws from it [O, by card: "Canisters and their pipe together"] | **C#**: a network of theirs read through `IPlantNetwork`, as Rimefeller's pipeline is, in a tie-in assembly of its own. **A watch goes in `config/patch-watch.json`**; it can break when that mod changes its pipes |

- **This puts the cryogenic air plant, a trader or that mod on the way to the first batch.** The air plant is behind rocket propellants
  research; liquid oxygen is already sold by the laboratory chemicals tag [Defs], so a colony without the plant buys it.
- **The words a player reads name the gas, never the mod** (in-world text only).

**2. Ammonia: 3 kg a batch, 6 kg with the amination bed** [O, by card]. Authored: the chemistry needs about 0.16 kg for 75, and the
kettle is flooded, the rest leaving with the spent gas. One ammonia converter makes roughly 6 kg a day [R: the player guide's 10 kg of
urea a day], so a plain batch is about half its day and a bed's batch the whole of it: a choice between fertiliser and medicine.

**3. A stronger source changes only how long a batch takes** (FC70) [O, by card]. Every batch gives the same:

| Source | A batch takes [A] |
| --- | --- |
| A sealed source | About three days |
| The fusor | About a day |
| Rimatomics' research reactor | About half a day |

So a sealed source is slow and never a waste of the cage. In the engine's terms the three differ only in the neutrons an hour they give
the one step (`fc-s18`), as one to three to six.

**4. A finished batch keeps** [O, by card: "It keeps, and blocks the next"]. FC64's spoiling is for a batch **stopped part-way** only.
Finished neutroamine waits in the kettle unharmed, and no new batch starts until it is drawn off.

**5. Who starts a batch is the player's, by a row on the kettle** (FC69) [O, by card: "A row on the kettle: 6, 8 or 10"]. Three buttons,
**Intellectual 6, 8 or 10**, starting at 6, each showing what a batch gives at that level (about 70 per cent, about 85, all of it [A]).
Colonists below it leave the kettle alone; an order by hand works from 6 up, whatever the row says, and the button says what that
colonist would get before the order is given.

**6. The level's steps are the tank's own** [A]: **Keep at least** offers 0, 25, 75 and 150, the steps a tank's "Leave out" already has
(`HatchLevels.OutSteps`), as buttons with round values.

**7. No mock-up page** [O, by card]: the leaching tank shows the pace of batch work in play first. `fc-s15` stays a sketch.

#### The second round's rows

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| FC68 | **The kettle takes oxygen** | 5 kg a batch, as our liquid oxygen by flask or pipe, or as Vanilla Gravship Expanded's canisters or oxygen pipe [O] | **Lets** the amine step run to the end. **Stops** a first batch with no oxygen. **Changes** what the cryogenic air plant is for: it had one user, the launch silo. **Noticed by** haulers, the Machine tab's "it waits for oxygen", traders | Data, and one small tie-in assembly for their pipe | Low: oxygen beside ammonia and heat. A leak feeds a fire, as the cold sphere's does, with no setting |
| FC69 | **The least skill is set on the kettle** | A row of three buttons, Intellectual 6, 8 or 10, starting at 6 [O] | **Lets** the player keep a beginner off a dear batch. **Stops** nothing by default. **Changes** who the work giver offers the job to. **Noticed by** the chemist's job list | One saved value a kettle | None |
| FC70 | **The source sets the time, not the make** | A sealed source about three days, the fusor about one, the research reactor about half [O] | **Lets** the cheap start be slow, not wasteful. **Stops** nothing. **Changes** what a stronger source is worth: batches a week. **Noticed by** the Machine tab's time left | A figure of each source, in `fc-s19` | None |

#### How the window meets the seven lines

The kettle's window is the works' own painted window with three rows added (the level, the skill, the batch). Held to the shared rule:

| Line | How it is met |
| --- | --- |
| 1. Each part has a name | "Batch", "Keep at least", "Least skill", beside the works' own "Readings" and "Parts" |
| 2. No meaning rests on colour alone | A standing batch says "standing: spoils in 4 hours" in words; the step's bar carries its name |
| 3. A figure says its time and unit | "75 neutroamine", "about 14 hours left", "5 kg of liquid oxygen" |
| 4. A step shows its answer; the last says the whole | Each step names itself and the one thing it waits for; the start button says the whole: who, what goes in, what comes out, how long |
| 5. One thing, one name | "Batch" everywhere; "liquid oxygen" for the gas whatever brought it |
| 6. The keys that work are shown | None of its own: the window's usual close key |
| 7. An empty screen says the next thing | A kettle at rest with a level of zero says "Set Keep at least, or press One batch now" |

**Greyed, never hidden**: One batch now is greyed with its reason while a batch runs, while one waits to be emptied, and while nobody
of the least skill can reach it. Stop after this batch shows only while one runs, as Stop does beside Start.

#### What the second round changes in the other designs

| Where | What changes |
| --- | --- |
| `config/designs/fc.json`, **fc-s2** | Gains its go, rows FC68 to FC70, `after: fc-s21`, and its touches for the tie (the tie-in folder, its assembly, the tie-in register, `config/patch-watch.json`, the player guide). Its wait is its pictures alone. **Edited with this plan** |
| `config/designs/fc.json`, **fc-s20, fc-s21** | As [fc-s20's plan](#the-plan-for-fc-s20-30-dec-2026) says. **Edited with this plan** |
| **fc-s19** | Unedited. Its builder takes FC70's three times and the fusor's floor from the table above |
| This record, FC56, FC59 | The helium by-product is withdrawn. **Edited with this plan** |
| The tie-in register | **A row** for Vanilla Gravship Expanded - Chapter 1 under D'thorga Chemistry, in the commit that builds it, not before |
| The cryogenic air plant ([chemistry](chemistry.md)) | A second user of its liquid oxygen. No change to the plant |
| [Machine systems](machine-systems.md) MS21 | Its first user is the leaching tank, through FC66; the kettle is the second |
| [Huge machines](huge-machines-and-process-machinery.md) and its new records | Checked with their session, 30 Dec 2026: no clash. The rotary kiln does not take the lime kiln's part; chlorine and charcoal are bought until its halls stand |
| `config/trade-stock.json`, the test list, `config/decisions.json` | Nothing yet. No card waits: all eleven were answered in the session |

**Picture budget** (picture-budget, kit 1.366.0, RimWorld's rule): 4 pieces, 4 files; 2.75 MiB packed, 11.0 MiB unpacked. Arithmetic, not
read from a graphics card. The kettle on the map at 512 x 512, its cutaway at 1,536 x 1,024, and the bed twice, for the map and the cutaway.

#### The cards of the second round

Every option offered, the chosen one first; where the owner chose against the lean, it is marked.

| Question | Options offered | Answer [O] |
| --- | --- | --- |
| Where do the four boron stages run? | **A building for each stage** · In the kettle itself (the lean) · Kettle, plus a sealed hot-line unit | **A building for each stage** (against the lean) |
| What carries the spare hydrogen away in the kettle? | **Liquid oxygen from our air plant** · Air blown through (the lean) · Make the amine in the boron line | **Liquid oxygen**, in the owner's words above, with the Gravship Expanded tie (against the lean) |
| How much ammonia does a batch use? | **3 kg, or 6 kg with the bed** (the lean) · The true 0.2 kg, or 0.4 · 3 kg in, most of it recovered | **3 kg, or 6 kg with the bed** |
| What does a stronger source change? | **Only how long it takes** (the lean) · Time and amount · Nothing: all the same | **Only how long it takes** |
| How does the kettle take Gravship Expanded's oxygen? | **Canisters and their pipe together** · Canisters now, their pipe later (the lean) · Canisters only | **Canisters and their pipe together** (against the lean) |
| A finished batch waiting to be emptied? | **It keeps, and blocks the next** (the lean) · It spoils too, after a day | **It keeps** |
| Who may start a batch? | **A row on the kettle: 6, 8 or 10** (the lean) · Always the best chemist you have · Only by my order | **A row on the kettle** |
| How does the hydride line ask to be walled off? | **Works anywhere; a leak is the lesson** (the lean) · Runs only in a sealed room · Runs only in a sealed, aired room | **Works anywhere** |
| Does the first kettle have its go? | **Go, once what it waits on is built** (the lean) · Ask me again when its turn comes · Not yet: I want changes | **Go**: "and just bare in mind there is another session that might have things currently in the process of design that is of relevance to here and vice versa. Communicate as appropriate" |
| Does the boron line have its go? | **Go for the ore and the leaching tank first** (the lean) · Go for the whole line · No go yet | **The ore and the leaching tank first** |
| A mock-up page before the kettle? | **Skip it; the leaching tank shows the pace** (the lean) · Yes, make the page first | **Skip it** |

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

**Newer, 1 Jan 2027** ([plan two](fine-chemicals-medicines.md)): FC9, FC10 and FC12 are one machine, the extractor; FC11 is its fermenter; FC18 to FC21 and FC25 are planned there too.

Every vessel is general: it serves any product whose steps fit it. That keeps the count of pictures down, since each wants a map picture and a
painted cutaway, with no stand-ins [R: [building systems](../archive/building-systems.md)]. **Nine new pictures** for the whole of parts two and three
[A], against one for every product otherwise.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| FC6 | **Stepped work** | A machine works through named steps, each with its conditions: charge, heat, hold, cool, discharge, clean. The chemist starts a batch; the steps then follow by themselves while their conditions hold | **Lets** a batch be a thing with a beginning and an end. **Stops** nothing. **Changes** a works from a river to a rhythm. **Noticed by** the Machine tab, the log | The model's (MS21); a look once a rare tick | None |
| FC7 | **The jacketed kettle** | A stirred, glass-lined vessel with a jacket for heating and cooling: the general reactor | **Lets** any liquid step be done. **Noticed by** the room (heat, fumes) | A plant on the model | Moderate: a runaway (FC24) |
| FC8 | **The amination bed**, the kettle's upgrade | A hot tube of catalyst on the kettle's side: more ammonia in, more neutroamine out. **An upgrade, not a building of its own** [O, 30 Dec 2026, with [fc-s2's plan](#the-plan-for-fc-s2-30-dec-2026)]: 100 a batch in place of 75, for twice the ammonia. The owner's reason for keeping ammonia in the route: it "gives it some honesty ... due to dead tissue/meat, ammonia-based compounds, amines/neutro[amine]" [O] | **Lets** nitrogen from our own ammonia go into the molecule, so the converter is on the critical path from the first batch. **Changes** what the converter is worth. **Noticed by** the kettle's picture, which shows the bed once it is fitted | An upgrade with a small picture; its catalyst a part | Low |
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

**A large use, already in the owner's game** (added 27 Dec 2026 from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md), SV32) [A]: Altered
Carbon 2's sleeve gestator takes 228 to 588 neutroamine to grow one body, and the owner's four hold 162 to 187 each. So the first kettle's
"then stop and play it" (slice `fc-s2`) has a ready test in play: grow a sleeve on the works' own make. Nothing in the kettle's design changes.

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
| FC20 | **Penoxycyline** | An invented molecule. Its nearest real medicine is doxycycline [R: [Medical's round two](../medical/medical-care-round-two.md)], which is made from a fermented antibiotic by a step with hydrogen over a metal catalyst [C]. So: fermenter, then kettle, then crystalliser. Medical's rule already gives it in an outbreak [R] | FC11; our hydrogen; CH16 |
| FC21 | **Go-juice and wake-up** | Invented molecules from neutroamine, each one more kettle step. Not medical, so Medical's care rules never give them [R: [care needs](../archive/medical-care-needs.md)] | FC7 |
| FC22 | **The real ones, beside today's recipes** | **Prussian blue**: an iron salt and a ferrocyanide, 4 FeCl3 + 3 K4Fe(CN)6 → Fe4[Fe(CN)6]3 + 12 KCl; the ferrocyanide was first made from blood, potash and iron [C]. **Vitamin D**: a compound from wool grease, changed by ultraviolet light and then by gentle heat, the same atoms before and after [C]; a lamp in a vessel, as water splits only between a cell's plates. **Potassium iodide**: iodine from seaweed ash [C], only where Rimatomics, whose item it is, is active | **Beside today's recipes, as the way to make them in mass** [O, card `fc-real-routes`]; **on the back bench** by the owner's word of 24 Dec 2026. Prussian blue's recipe is the owner's choice |

### Who works it (FC23)

The working chemist already keeps a machine adjusted [R: building systems]. Here they also **start each batch, come back to draw it off, and
take its sample**. Loading, cleaning and mending stay haulers' and builders' work. A batch nobody starts is not made; a batch nobody samples
is not known. **How much of that the first kettle asks, and what the chemist's own skill is worth, is settled in
[fc-s2's plan](#the-plan-for-fc-s2-30-dec-2026)** [O, 30 Dec 2026]: two visits, Intellectual 6 to start one, and the share rising to all of
it at 10. The sample is `fc-s4`'s (FC14), not the first kettle's.

### What goes wrong (FC24, FC25)

| # | Row | What it is | Four questions, short | Risk and setting |
| --- | --- | --- | --- | --- |
| FC24 | **A runaway batch** | A reaction that gives off heat, in a kettle whose cooling fails or was never enough: the heat speeds it, and it runs away. The US Chemical Safety Board's investigation of T2 Laboratories (2007) is the lesson [C: to be read before use] | **Lets** cooling, batch size and care matter. **Stops** scaling a recipe up for nothing. **Noticed by** the whole room, once | **High**: a building and people at once. Setting **Batches can run away**, **on** [O, 1 Jan 2027: FC75] |
| FC25 | **Solvent, fumes and waste** | Solvent that leaks burns, as the tank farm's does: no setting (the owner, 16 Dec 2026). Amines stink and solvent fumes harm, through the gases we have. Waste liquor and spent broth start a plume in the ground, as [chemistry's part two](chemistry.md) | **Changes** where the works stands, and what is done with a drum of waste | Leak and burn: always. Fumes: as **Chemical leaks**. Plumes: as chemistry's presets |

## Part three: medicines from high-technology worlds

**Newer, 1 Jan 2027** ([plan three](fine-chemicals-medicines.md#plan-three-potent-medicines-fc-s8-to-fc-s10)): three buildings and a rule. FC26 is a demand on a step, FC27 the fermenter, FC28 each
machine's last step, FC29 the vault; a culture starts only from a living one, never from a dose.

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
| FC38 | **Stimulants as policy** | Wake-up for a shift, go-juice for a client's levies ([CS10](../world/client-states-wars-diplomacy.md): levies are real people) | Work done, fights won | The game's own addictions and overdoses, at scale; levies who die are gone from their towns [R] | FC21 |
| FC39 | **The cure withheld** | A town is sick and the colony holds the cure. Give it, sell it at the market's price, or name a price | Silver, goodwill, a treaty | Towns remember, and their friends hear | **A measure of sickness in towns** (living economy's slice 2, not designed); spread between people (Medical's slice 4); a stated way past the price band of 0.8 to 1.5 [R] |
| FC40 | **The leash** | A leader made dependent on luciferium, their supply rationed | A hold no treaty gives | If it comes out, or the supply fails, that faction is lost for good | **A person to hold**: no faction leader has health today; new entries in the trust ledger (DS7); card `fc-own-order` [R] |
| FC41 | **The spoiled batch** | A drifted or tainted lot, sold or given to an enemy, or to a friend grown too strong | A rival weakened | Traced to the colony by anyone who can really assay it; the player always sees what came of it (MA11: "Nothing's happening invisibly to them" [O]) | FC13; a ledger entry for it ([FA12](../world/faction-attacks.md)) |
| FC42 | **Witnesses** | A deed is known by who really saw it: the chemist who was ordered, a prisoner later released, a visitor who stood in the room, the colony's own gazette | None: this is the price of the rest | Honest data: no deed is found out by a roll | The gazette's story kinds; patient records that travel (X12) [R] |
| FC43 | **Both ways** | Towns with an apothecary or a chemical works may do the same to the player: sell a drifted lot, withhold, even leash one of the player's people. The assay bench is then a defence | None: it is the world answering | Bought medicine can no longer be trusted unread | **High**: setting **Others deal as you do**, **off** [O, card `fc-both-ways`]; world industry's dealings slice (`wi-s6`) |
| FC44 | **The works as a prize** | Raiders who live by raiding come for a culture or a key **they have really seen** ([FA16](../world/faction-attacks.md), FA24: "Unknown is no target") | None | Hiding the works must work | The storyteller keeps the clock; one gate for strikes (FA110) [R] |
| FC45 | **Stealing a seed** | A caravan at another town's works takes its culture | Years of work skipped | A ledger entry, if seen | **Allowed** [O, card `fc-seed-theft`: "Yes"], designed with this record's dealings. It goes past the owner's earlier answer that a caravan at a place may "see and trade" (card `wi4-visit`), by their later word; `wi-s7` |

**Medical's rule is kept**: doctors acting by rule never start a dependency that kills when it stops [R: care needs]. **The player's own
explicit order may** [O, card `fc-own-order`: "Yes, by explicit order only"], with its whole consequence and no net beneath it, so FC36's last
rung, FC37 and FC40 may be designed. The owner added "Prisoners get the exception >:D", and said which on 24 Dec 2026
[O, card `fc-prisoner-exception`]: ../"Both of these, actually: * Anyone by order; a prisoner costs less * Anyone by order; a prisoner needs no order". So:

- **Anyone may be ordered**: a colonist, a guest, an ally, a leader, a prisoner. The leash on a leader (FC40) stays.
- **A prisoner costs less**: less blame in mood, beliefs and standing than the same order on anyone else. How much less is the agent's
  to propose in the slice that builds it [A].
- **A prisoner needs no order**: Medical's rule does not protect prisoners, so a care rule the player sets may start one on them. What
  that care rule looks like on screen is not designed [A].

**Where minds are kept in stacks** (added 27 Dec 2026 from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#g-a-mind-held-is-a-lever-sv65-to-sv83);
only with Altered Carbon 2 active) [A]: **`fc-s12`'s builder reads [the trial sleeve](../other-mods/altered-carbon-plans.md#asking-a-mind-and-the-trial-sleeve-sv-s19-and-sv-s20) first**, so the ladder has room for a fourth rung.

- **A held stack is a person to hold.** FC40's wait is that no faction leader has health. A leader's stack in the colony's hands is that
  person, by another road (SV69). **The wait itself stays**, for a game without that mod.
- **An empty sleeve is a rung of the trial ladder (FC36) and a living host (FC37) that harms nobody** (SV74). It is the decent route, and it
  costs more, as the rule above asks: 19 days and 228 neutroamine for the cheapest body, where a prisoner costs nothing and tells by morning.
- **Those dealings share this part's rules and its witnesses (FC42)**; none of them is asked of the owner again.

## Generations ahead

The owner asked for several generations of thought. Beyond what the rows already carry:

| # | Thing | Why it matters later |
| --- | --- | --- |
| FC46 | **A check of every batch's atoms** | Atoms in equal atoms out, for every lot, read from a save (`query-save.py checks`). The owner's test list can then accept works rows **by proof** |
| FC47 | **A vessel aboard** | A laboratory truck, the submarine, a gravship carrying a kettle or a cold store, once the model's host allows it. Recorded, not designed |
| FC48 | **A mock-up page first** | A page that runs the real rules, as the fertiliser works' did, before a vessel is drawn or built |
| FC49 | **Keys and patterns as world goods** | Towns known for one; a hall that names a single good ([world industry's](../world/world-industry.md) slice 3 says none does yet) |
| FC50 | **Other games** | The estimator and the gate step are phobos-modkit's; stepped work, lots and living quantities are game-free rules in the model. The owner's Project Zomboid chemistry mods could use the same estimator |

## What each other record gains

The cards were answered on 24 Dec 2026. Each record still carries one line pointing here, and its own rows change with the slice that
builds them. Changed with the answers: [machine systems](machine-systems.md) (the model keeps its own record; the first kettle does not wait
for the cost line), [care needs](../archive/medical-care-needs.md) (what the lethal-dependency rule covers) and [joint research](../archive/radio-data-links.md) (a
result that is a thing).

| Record | What it would gain |
| --- | --- |
| [Chemistry](chemistry.md) | A slice for the works; links at CH16, CH34 and CH36; its "what is there already" row on neutroamine |
| [Machine systems](machine-systems.md) | MS21 to MS23 and slices ms-s11 to ms-s13 (written with this record) |
| [Building systems](../archive/building-systems.md) | A pointer at BS14: batch work, cleaning and lots come through the model |
| [Analyser bench](../signals-and-defence/analyser-bench.md) | AB8, assaying a batch (written with this record, design only) |
| [Mail and data connections](../mail-and-data/mail-and-data-connections.md) | MD4 names this record as the batch-quality design it waits for |
| [Medical's round two](../medical/medical-care-round-two.md) | A pointer beside "Machines, not germs" |
| [Care needs](../archive/medical-care-needs.md) | A sentence on what the lethal-dependency rule covers (written 24 Dec 2026, on the owner's answer to `fc-own-order`) |
| [Mail and data from anywhere](../mail-and-data/remote-mail-and-data.md) | Cross-link rows: an unassayed dose, a culture host, a dependency on a chart that travels |
| [Third-party libraries](../tools-and-code/third-party-libraries-2026-12-06.md) | thermo and chemicals as the estimator, once confirmed |
| [Cross-links](../archive/soft-dependency-crosslinks.md) | "Luciferium stays out" narrowed to Luciferium Expansion in Factory Additions, which is what the owner decided on 28 Oct 2026 |
| [Fractional distillation](chemistry.md#fractional-distillation-crude-oil-split-into-its-cuts-in-dthorga-chemistry-13-dec-2026), [tank farm](../archive/tank-farm.md), [the submarine's plant](../archive/strategic-submarine-plant.md), [ventilation](ventilation-and-hydrogen.md), [farming production](../farming/farming-production.md) | The stills reused; solvent tanks; the causticiser as a works vessel; the clean room and fume hood as one subject; wool grease, sugar and bran as feeds |
| [Living economy](../world/living-economy.md) | The sickness measure, free of any other mod, that FC39 waits on |
| [Client states](../world/client-states-wars-diplomacy.md) | A dependency part beside loyalty, or a stated reason it stays outside; trust ledger entries; a sickness call; stimulants for levies |
| [Faction attacks](../world/faction-attacks.md) | Reasons "poisoned" and "cut off"; the works as a kind of target; learning by assay |
| [World industry](../world/world-industry.md) | Halls and places that hold a key; FC43's dealings in `wi-s6`, behind their setting, off [O]; FC45, stealing a seed, in `wi-s7`, allowed [O] |
| [Living region](../world/living-region.md), [mail answers](../archive/radio-mail-answers.md), [gazette](../mail-and-data/colony-gazette.md) | A town's sickness remembered; a plague letter with priced replies; story kinds for a cure given or withheld |
| [Joint research](../archive/radio-data-links.md) | A result that is a thing, not research points (its DL75): given at a project's end and never bought [O, card `fc-culture-result`], so "Nothing is traded" stands |
| [D'thorga Genomes](../medical/genomes.md) (29 Dec 2026, design only) | This part's dealings rules and witnesses, reused beside each of its parts and not asked again; real reagents, purity and yield for writing genes as a later tie (GN76, slice `gn-s11`, a sketch); a leader's genome file as a different hold from a person held (GN50) |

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
| **fc-s1** | Invented substances: the mark, the estimator, the gate step, neutroamine's molecule ([planned](#the-plan-for-fc-s1-30-dec-2026), 30 Dec 2026) | FC2 to FC5, FC52, FC56 | **The owner's go, and its four cards.** Its two older waits are answered: no measured figure for the cage exists to read, and no Benson method has boron groups |
| **fc-s2** | **The first kettle**: neutroamine from the works' own gases, the amination bed as its upgrade, and the chemist's batch ([planned](#the-plan-for-fc-s2-30-dec-2026), 30 Dec 2026) | FC6 to FC8, FC17, FC23, FC63 to FC65, FC68 to FC70 | **Built** (1 Jan 2027: [as built](#fc-s19-and-fc-s2-as-built-1-jan-2027)); measured now that it stands [O] |
| | **Stop here and play it** | | The owner's verdict |
| fc-s3 | The extractor and Amortis asphodel ([planned](fine-chemicals-medicines.md#plan-two-the-fermenter-the-extractor-and-asphodel-fc-s3-and-fc-s6)) | FC9, FC10, FC12, FC18, FC19, FC25, FC83 to FC91 | **Has its go** (1 Jan 2027); its pictures |
| fc-s4 | Lots and the assay | FC13, FC14 | ms-s13; the analyser bench's AB1 |
| fc-s5 | Handedness and the key: a poor one researched, a better one found, bought or earned | FC15, FC16 | fc-s3; `rw-s6` of [research, letters and payback](../mail-and-data/research-letters-and-payback.md), which builds "earned" (added 29 Dec 2026) |
| fc-s6 | The fermenter; penoxycyline, go-juice, wake-up (planned with fc-s3) | FC11, FC20, FC21, FC81, FC82, FC84 | **Has its go** (1 Jan 2027); its pictures |
| fc-s7 | The real medicines, made in mass | FC22 | **On the back bench** [O, 24 Dec 2026] |
| fc-s8 | What a step demands of its room; the cold vault ([a plan](fine-chemicals-medicines.md#plan-three-potent-medicines-fc-s8-to-fc-s10)) | FC26 to FC29, FC92, FC98 | fc-s6, and a go |
| fc-s9 | Luciferium: the mechanite vat | FC30, FC31, FC34, FC35, FC93 to FC96 | fc-s8, ms-s12 |
| fc-s10 | Glitterworld medicine, and the two lines together | FC32, FC33, FC97, FC99 | fc-s9 |
| fc-s11 | Runaway batches ([planned](fine-chemicals-medicines.md#plan-one-runaway-batches-fc-s11)) | FC24, FC75 to FC80 | **Has its go**, after the medicines (1 Jan 2027); six small pictures |
| fc-s12 | Dealings at home | FC36 to FC38, FC42 | fc-s4 |
| fc-s13 | Dealings with the world | FC39 to FC41 | The sickness measure; a person to hold; fc-s4 |
| fc-s14 | Both ways, the works as a prize, stealing a seed | FC43 to FC45 | `wi-s6`, `wi-s7` |
| fc-s15 | The mock-up page | FC48 | A go; best before fc-s2 |
| fc-s16 | A check of atoms; a vessel aboard; keys as world goods | FC46, FC47, FC49 | Later |
| fc-s17 | The mech serums: a closed step each for healer and resurrector serum | FC51 | Not designed; fc-s10 |
| fc-s18 | Nuclear steps in the engine: isotopes, the neutron, the balance of protons and neutrons, heat from nuclear masses, the share turned | FC53 to FC55, FC59 | **Built** (30 Dec 2026: [as built](#fc-s18-as-built-30-dec-2026)) |
| fc-s19 | Neutrons of our own: three sources of rising danger, heavy water three ways, and the dose near them ([planned](#the-plan-for-fc-s19-30-dec-2026), 30 Dec 2026) | FC57, FC58 | **Built** (1 Jan 2027: [as built](#fc-s19-and-fc-s2-as-built-1-jan-2027)) |
| fc-s20 | Boron from the ground: borate ore in the hills and deep down, batch work joined to a works, and the leaching tank ([planned](#the-plan-for-fc-s20-30-dec-2026), 30 Dec 2026) | FC60 to FC62, FC66, FC67 | **Built** (30 Dec 2026: [as built](#fc-s20-as-built-30-dec-2026)) |
| fc-s21 | The rest of the boron line: the roasting furnace, the hydride line and the cage reactor, a building each, and carbide from the arc furnace | FC62, FC67, FC71 to FC74 | **Built** (1 Jan 2027: [as built](#fc-s21-as-built-1-jan-2027)) |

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
| `fc-own-order` | May the player's own order start a dependency that kills when it stops? | Yes, by explicit order only, with its whole consequence; doctors by rule never · Only for a prisoner, never a colonist or an ally · Never, by any route | **Yes, by explicit order only**: "Prisoners get the exception >:D". What the exception is was asked again, and answered (below) |
| `fc-prisoner-exception` | On `fc-own-order` the owner wrote "Prisoners get the exception". Which is meant? | An order may start one on anyone, and on a prisoner it costs less blame · Only a prisoner may be ordered; never a colonist, guest, ally or leader · Anyone by order, and a prisoner needs no order: Medical's rule does not protect them | **The first and the third together**: "Both of these, actually: * Anyone by order; a prisoner costs less * Anyone by order; a prisoner needs no order" |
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

**Five more, on the neutron step, answered on the Decisions page the same day**, and one asked and answered in a session:

| Card | Question | Options offered | Answer [O] |
| --- | --- | --- | --- |
| `fc-molecule-pick` | Which of the three proposed molecules is neutroamine? | The lithium amine, if its figures can be read from published measurements, else the turned amine · The turned amine (nitrogen to carbon-14) · The heavy amine (heavy hydrogen) | **The lithium amine**: "Maybe we can include our excavator and the like, along with its diggable layer, for some interesting ore refining chemistry? The reward for the player going through all this is greatly increased production/yields." |
| `fc-turned-share` | How much of a vial takes the nuclear step? | A small share · Every molecule: the vessel is a boiler · The heat is left out: a closed step | **A small share** |
| `fc-neutron-source` | Where do a colony's neutrons come from? | A fusor of ours, a sealed source for a first batch, and Rimatomics' research reactor as a stronger tie · The research reactor only · A sealed source only | **A fusor, a sealed source, and the research reactor tie** |
| `fc-heavy-water` | How is heavy water got? | An upgrade to the hydrogen cell · A building of its own · Bought only | **All three**: "All three of your suggestions ^,==,^" |
| `fc-steering-key` | Is steering the same thing as the key? | Yes: the key is what steers · No: steering is research alone, and the key stays for handedness | **Yes, the key is what steers** |
| (asked in a session, no card) | Which ground is the "diggable layer"? | Surface ore in the hillsides, with deep ore as a second source · The ground itself: boron-bearing soil the excavator digs · Deep ore only | **"Surface ore, with deep ore as a second source ^ ^"** (passed on by the session that asked) |

**Against the lean**: heavy water (all three ways, not the upgrade alone).

**Three more the same day:**

| Card | Question | Options offered | Answer [O] |
| --- | --- | --- | --- |
| `fc-boron-figures` | How are the lithium amine's figures found? | Measured for the bare cage, and estimated from it for the rest by a named difference method · Authored and marked so, for this one molecule · Take the turned amine after all | **Measured for the cage, estimated for the rest, authored where nothing is published**, by three steps: first "Take the turned amine after all" on the Decisions page; then, in the session that asked, "Let's go back to how it was then"; then "It's okay if you can't find anything more, I did say some gameification is fine ^ ^" (both passed on by that session) |
| `fc-boron-chain` | How deep is the refining of borate ore played? | Every step a batch of its own · Ore to boric acid in the open, then the hydride steps as one sealed line · Ore to cage in one closed step | **Every step a batch of its own**; and, in the session that asked: "I want to keep the dangerous boron steps XD" |
| `fc-yield-size` | How much more neutroamine does a batch give than the best other maker's? | About three times · About twice · About five times · About ten times | **About three times** |

**The turned amine, chosen for a short while and set aside** (24 Dec 2026). Between the two steps above, the session that asked put a
further question by card: how a refining chain could stay if neutroamine held no boron. Options offered: turned amine with boron as
shielding · turned amine first, lithium later · turned amine and no boron · back to the lithium amine. The owner chose the first, then
asked that the dangerous steps stay, then went back to the lithium amine altogether. Boron refined only as shielding, and two grades
of shield, were proposals of that hour and are not part of this design.

### What waits now

**1 Jan 2027: no card waits.** The medicines, then the runaway batches, have their go and wait for their pictures ([the next part](fine-chemicals-medicines.md)). What follows is from 30 Dec 2026.

**No card waits** (30 Dec 2026). `fc-game-first` was answered the same day, **the whole record**, and is acted on in its
[note](#game-first-from-30-dec-2026). **Built since, by 1 Jan 2027**: `fc-s18` to `fc-s21`, and `fc-s2`. The first
kettle's seven choices are answered ([its cards](#the-cards-and-the-owners-answers-for-fc-s2-30-dec-2026)). Four cards were asked that day, for `fc-s1`, and **the owner answered all four the same day**
([their answers](#the-cards-and-the-owners-answers-30-dec-2026)): the cage's figures are authored and anchored on the computed
value, a figure says where it came from one figure at a time, **pgradd is installed and Benson used from the start** (against the
agent's lean), and the three molecules ship in fc-s1, which is built.

## Limits and unknowns

- **Everything marked [C] is unsourced** and is the agent's own: the owner is asked to correct it, and each is read at a source before use.
- **Group methods are rough**: an estimated heat of formation can be out by tens of kilojoules a mole [C]. The record's claim is honesty about
  how a figure was got, not accuracy.
- **The neutron step's rate and heat are game-ified**, and the record says where (FC59). The boron step's energy is
  [read at its sources](#fc-s18-as-built-30-dec-2026); the other molecules' steps are still from the agent's memory [C].
- **The lithium amine, the owner's pick, has no figures the tools can give.** Searched again on 30 Dec 2026: **no measured heat of
  formation for the bare cage was found**, the one computed study is unread (its server refused the file), and nothing at all exists
  for the amine or the lithium product. All three are **authored and marked so** [O], anchored on the published computed value [S].
  **Ortho-carborane's own entry in `chemicals` holds no thermal figures**, and the library's formula and weight for it are wrong [L].
- **The refining chain's conditions are not the design's any more** (30 Dec 2026): [fc-s20's plan](#the-plan-for-fc-s20-30-dec-2026) is four
  stages chosen for play, and the chain of seven in FC62 below stands only as the real chemistry it was drawn from. Where it is read at a source
  it says so; nothing in a Def comes from the agent's memory.
- **How common borate ore is, what a batch yields, and what a batch of heavy water costs are authored** [A], and are the first figures to set
  again once the works is played.
- **thermo has no Benson method**, and its Joback method missed two measured cage amines by 78 and 44 kJ a mole [L].
- **A person to hold** (FC40) does not exist in the game as we use it: no faction leader has health. It may prove too much to build.
- **Lots on goods** are untried: how they behave in stockpiles, caravans, trade and other mods' bills is not read.
- **Not read**: how the game's cleanliness is best turned into one figure; whether Ideology's precepts can be read for a trial on a person;
  how other mods' luciferium (Ushankas Luciferium Expansion, on the owner's list and not marked for 1.7) would meet ours.
- **Whether it is fun** is unknown until the first kettle is played, which is why the order stops there.

## Sources

- **Read for this record** [code, Defs, R]: our own code and Defs; the owner's mod list through the Def tools; the records linked above.
- **Read at their pages on 30 Dec 2026, for the two plans** [S], and kept **only as flavour a player reads**, never as a figure in a Def: that
  colemanite can be leached with carbon dioxide in place of sulphuric acid, the calcium leaving as calcium carbonate (Gönen, Nyankson and Gupta,
  *Industrial & Engineering Chemistry Research* 55(17), 5116, 2016, read in the publisher's abstract); that diborane was first made from a boron
  halide with hydrogen in an electric arc, "from five to ten grams per week", a way later patents call low-yielding (US 2,553,198; US 2,968,531;
  US 2,544,472, for Schlesinger and Burg's work of 1931); that decaborane comes from the smaller boranes by heating under pressure, at about 44
  per cent (US 2,987,377); that calcium carbide is made from lime and coke at about 2,200 °C and gives acetylene with water (Wikipedia, *Calcium
  carbide*, *Acetylene*); that acetylene is kept dissolved in a cylinder because it decomposes under pressure; and that boric acid is an old
  insecticide, antiseptic and neutron absorber (Wikipedia, *Boric acid*). **None of these pages endorses this record**, and the shape of the
  design is ours, chosen for play (the [game-first note](#game-first-from-30-dec-2026)).
- **Not read for this record; from the agent's memory, to be read before any use** [C]: Benson's group additivity and Joback's method;
  methanol from carbon dioxide and hydrogen, and methylamines from methanol and ammonia, as industry runs them; cadaverine from lysine;
  6-aminopenicillanic acid; doxycycline's making; Prussian blue's history (Diesbach, about 1706) and its reaction; vitamin D from wool grease
  under ultraviolet light; iodine from seaweed ash (Courtois, 1811); one-handed catalysts (the 2001 Nobel Prize in Chemistry) and enzymes
  (Savile and others, Science, 2010, for sitagliptin); the US Chemical Safety Board on T2 Laboratories (2007).
- **Read through the installed libraries on 24 Dec 2026** [L]: thermo 0.6.1 and chemicals 1.5.2 (Caleb Bell and contributors, MIT) and RDKit
  2026.09.3 (BSD): Joback's estimates; and, through chemicals, the NIST Chemistry WebBook's heats of formation for
  1,4-diazabicyclo[2.2.2]octane and quinuclidine. None endorses this record.
- **Read through the installed libraries on 30 Dec 2026** [L], the same three libraries: that `chemicals` holds no thermal figures
  for ortho-carborane; that it gives decaborane the NIST-JANAF values (Chase, *NIST-JANAF Thermochemical Tables*, 4th edition, 1998,
  as the NIST Chemistry WebBook's Decaborane(14) page cites them, reviewed December 1964) and boric acid and boron trioxide their
  measured ones; that its formulas and weights for both boron cages are wrong; and that thermo's Joback method **returns a figure
  without complaint** for molecules whose atoms its groups do not cover.
- **Read in web search summaries on 30 Dec 2026, the papers themselves not opened** [S]: that no measured heat of formation for
  ortho-carborane appears in the literature; a University of Toronto draft's computed values for the three cages (its server
  refused the file, HTTP 403); the 1960 National Bureau of Standards study of decaborane, its decomposition method, its figure near
  -66 kJ a mole and its authors' judgement of combustion calorimetry on boron hydrides (the PDF yielded no text); and the two
  published Python implementations of Benson's method, pgradd (Wittreich and Vlachos, *Computer Physics Communications*, 2022) and
  RMG. **No figure from this bullet may reach a Def**: each is a summary of a source, not the source.
- **Also from memory, to be read before use** [C]: the Szilard-Chalmers effect and hot-atom chemistry; muon-catalysed fusion; the three
  neutron reactions and their energies; carbon-14's activity; heavy hydrogen in seawater; Norsk Hydro's Vemork plant and the raid of
  1943; fusors; sealed neutron sources; heavy-water reactors on natural uranium; deuterated medicines; boron neutron capture therapy.
- **Other authors' mods** are named for what their Defs hold in the owner's game; none endorses this record.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): FC16's key "earned by joint research" had no slice that built it: `rw-s6` now does (a result that is a thing, DL75), and `fc-s5` comes after it. The grim ways of research (RW9 to RW12) follow this record's dealings rules and share its witnesses (FC42); the trial ladder stays FC36's, and only writing a trial up as a paper is added.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (30 Dec 2026):** **slice `fc-s1` is built** (phobos-modkit 1.360.0, D'thorga Framework 0.1001.0, D'thorga Chemistry 0.29.0: [what was built, and what the building found](#fc-s1-as-built-30-dec-2026)); the rest is design. **The road to the first kettle, `fc-s2`, is not open**: it waited on `fc-s18`, **now built** (30 Dec 2026), and waits on `fc-s19` and `fc-s20`, two sketches whose plans are to be written for the owner to read before either is built [O, card `fc-road-to-kettle`]. Its slices are listed in `config/designs/fc.json` (fc-s1 to fc-s20), and three it asks of the shared machine model in `config/designs/ms.json` (ms-s11 to ms-s13), of which **ms-s11 is built** (stepped work, Framework 0.903.0); ms-s12 and ms-s13 are design. **The owner answered all sixteen cards on 24 Dec 2026** ([their answers](#the-owners-answers-24-dec-2026)): neutroamine is an amine made with neutrons, the agent proposes three molecules for the owner to pick from, and a seventeenth, `fc-prisoner-exception`, the same day: an order may start a deadly dependency on anyone, a prisoner costs less blame and needs no order. **Three molecules and the neutron step were proposed the same day** ([the neutron step](#the-neutron-step-three-molecules-to-pick-from-24-dec-2026)), **and the owner picked the lithium amine**, a boron cage, with boron dug as ore and refined in seven batches, the dangerous ones kept, and a batch giving about three times the best other maker's. **The first slice, fc-s1, is now planned** ([the plan](#the-plan-for-fc-s1-30-dec-2026)), **its four cards are answered** (30 Dec 2026), and **it waits only on pgradd being installed and the owner's go**: the cage's figures were looked for on 30 Dec 2026 and **none that is measured was found to read**, so all three of its molecules are authored and marked so, anchored on a published computed value.

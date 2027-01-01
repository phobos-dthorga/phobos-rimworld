# Fine chemicals: runaway batches, medicines and living cultures (1 Jan 2027)

**Status (2 Jan 2027):** the fermenter, the extractor and the three drugs are built (slices fc-s3.1, fc-s6.1 and fc-s6.2; D'thorga Framework 0.1072.0,
D'thorga Chemistry 0.54.0), borrowing two machines' pictures until their own are drawn. Left: [asphodel](#plan-two-the-fermenter-the-extractor-and-asphodel-fc-s3-and-fc-s6)
(fc-s3.2), and fc-s3.3 behind Amortis in play; [runaway batches](#plan-one-runaway-batches-fc-s11) (fc-s11) has its go; [potent medicines](#plan-three-potent-medicines-fc-s8-to-fc-s10)
(fc-s8 to fc-s10) is a plan to come back to. Four cards wait on the pictures, the lysine figure, FC86's fumes and the drugs' batch size.

A part of [the fine chemicals works](chemistry-fine-chemicals.md), which is the hub: it holds what is built, the chemistry of neutroamine, the dealings and
the list of slices. This part holds rows **FC75 to FC99**.

**The marks:** **[O]** the owner's words or choice, 1 Jan 2027 unless dated; **[A]** the agent's, for the owner to revise; **[code]** read in our code or the game's that
day; **[S]** read at the source named beside it. Every figure is authored [A] unless it says otherwise.

## Read this first

- **Each plan is game first** [O, 30 Dec 2026]: play decides the shape, chemistry names it. Two machines that would ask the same thing of a player are one machine.
- **Nothing is ever lost by surprise.** A batch runs away over hours, a culture starves over a day, a strain changes by its own history. No dice anywhere.
- **Other roads to neutroamine stay open**: the kettle, food and the dead, asphodel, and every other mod's maker. Asphodel is never the only way to anything.
- **Plan one needs fc-s2**, which is built. **Plan two needs nothing but pictures.** **Plan three needs plan two**, for its broth.

---

## Plan one: runaway batches (fc-s11)

### The four questions (fc-s11)

| | |
| --- | --- |
| **What it lets a player do** | Push a works harder than it should go, and save it by hand when it goes wrong |
| **What it stops** | Running three hot machines on one power line with nobody near, for ever, at no risk |
| **What it changes** | A backup battery, a cooling tank and where the works stands are worth thinking about. Somebody must be able to get there |
| **Who notices** | The whole colony: an alert with hours on it, whoever runs to turn the wheel, everybody downwind if it bursts |

### The real case it leans on [S]

[The US Chemical Safety Board's final report on T2 Laboratories](https://www.csb.gov/t2-laboratories-inc-reactive-chemical-explosion/) (2009), read on 1 Jan 2027 for this plan. On
19 December 2007 a batch reactor in Jacksonville, Florida, burst and killed four people.

| What the report says | What this plan takes from it [A] |
| --- | --- |
| The likely cause was a loss of cooling during the hot step. The cooling had no backup, so any one failure could stop it | One pump, and it needs power. The backup is a thing you choose to build |
| Operators reported a cooling problem at 1:23 pm. The reactor burst at 1:33 | In the game it is hours, not ten minutes, so that there is time to play it |
| From batch 42, each batch was made a third larger, with no record of anybody checking what that did to the heat | "Hurry" is the player's own choice, and the button says what it costs |
| The relief disc was set at 400 psi. Set at 75, it would likely have vented the first reaction and saved the reactor | The relief stack opens early, and what comes out is a poison: a loss, not a cure |
| Three of the first ten batches had shown unexpected heat | The machine's book keeps every near miss, where you can read it |

The report names a maker of a fuel additive. Nothing in the game refers to it.

### What the code says today [code]

| Asked | Found | What the plan does |
| --- | --- | --- |
| Can cooling fail? | **No.** A wall that gives heat away never needs power (`PlantRun.NeedsPower`), so a cut only pauses a batch | A wall may now be marked **powered**. Only the three machines below use it |
| Does a hot pot warm by itself? | It gives off its reaction's own heat, which is too small to matter at these sizes | An authored heater named **the batch's own heat**, which works only in the hot step and needs no power. Its size is set by test, so the limit comes after four hours |
| Is there a burst? | Yes: a holed tank leaks, burns or bursts by what is in it (`StoreBreachRule`, `CompPhobosPlantBreaches`) | The same code, called with the pot's contents |
| Is there poison gas? | Yes: `ToxicRelease.Let`, for chlorine and ammonia | The same, for what the stack or the burst lets out |
| Is there a job at a batch? | Yes: begin and empty (`BatchJobs`) | A third job, **drown the batch** |

### How it plays (FC75 to FC80)

| # | Row | What it is | Risk |
| --- | --- | --- | --- |
| FC75 | **Lost cooling** | In its hot step a batch needs its cooling pump. With no power, or a worn-out pump, the pot warms for **about four hours** and then bursts. The alert counts the hours from the first minute. Power back before then, and it cools by itself and loses nothing | **Moderate**: a building and people, with hours of warning and always a way out |
| FC76 | **Hurry** | A switch: batches take **two thirds of the time**, and lost cooling gives **one hour** instead of four. The button says both | The player's own choice |
| FC77 | **Drown the batch** | An order on the machine: somebody goes and turns a wheel by hand, about a minute's work, no power and no skill. The batch is lost and the danger is over. **In the last tenth they may not finish in time**, and the order says so before they go | To whoever goes late |
| FC78 | **Emergency cooling tank**, an upgrade | A tank of water above the pot, which runs down by itself when the pump stops: **about eight hours more**. It fills again once the power is back | None |
| FC79 | **Relief stack**, an upgrade | At the limit, the batch goes up a pipe into the open air instead of bursting. The batch is lost, the machine is not, and a cloud of poison gas comes down round it | To whoever is outside |
| FC80 | **What a burst does** | By what the machine holds: the table below. The machine is left badly broken, never gone, so it can be mended | As FC75 |

| Machine | Its hot step | If it bursts |
| --- | --- | --- |
| **Neutroamine kettle** | Adding the amine, about 2½ hours of each batch | Hot ammonia and steam: burns close by, and a poison cloud |
| **Cage reactor** | Closing the cage, about 2 hours | Acetylene and hydrogen: a fire and a blast |
| **Hydride line** | Making the gas and cooking, about 3 hours | A fire, and the worst poison of the three |

- **On the kettle, Hurry also drives the source** [O]. Twenty of its 23 hours are neutrons, which no heat hurries, so heat alone would save one hour. With Hurry on, a **fusor** beside it works half as
  hard again while it serves that kettle: half as much more power, heavy water and dose, and **about 16 hours a batch**. A sealed source and a research reactor cannot be driven, so with those the switch
  saves its one hour, and says so.
- **A cut outside the hot step is harmless**, as today. The kettle's spoiling (six hours' grace) never meets this: by then the batch has burst, been drowned or been saved.
- **A solar flare is the usual cause**, and lasts longer than four hours. So a flare during a hot step is a real decision, and the emergency tank is what buys a quiet night.
- **It never surprises on the day it is built.** The [scale-up](../world/scale-up.md) rule "no surprise on the day" (HM450) holds: a pilot machine and its grown one behave alike, and the Build
  card names the danger before the first stone.
- **With both upgrades** the tank runs first, then the stack opens. The window shows which comes next.

### Settings, words, pictures (fc-s11)

- **Setting: "Batches can run away", on** [O, against the agent's lean of off]: "you are warned for hours". The shared rule starts a high risk off; this is graded moderate for its hours of
  warning and its two ways out. Off, lost cooling only pauses a batch. It sits with the other machines' settings and gets its setup question.
- **The alert**: "The cage reactor is losing its cooling: 3 hours left". At one hour it turns red and the game's own danger letter comes once.
- **Sound** [A]: the pot's rumble rises with its heat. One new sound, or the kiln's, pitched up; asked of the Picks page with the build.
- **Pictures: six small ones**, a tank and a stack for each machine, in the map picture and the window, about US$0.06 to 0.12 each. The owner chose both upgrades knowing that.
- Picture budget (picture-budget, kit 1.393.0, RimWorld's rule): 2 pieces, 6 files; 0.75 MiB packed, 3.00 MiB unpacked. Arithmetic, not read from a graphics card.

### What fc-s11 changes elsewhere

| Where | What changes |
| --- | --- |
| `config/designs/fc.json`, fc-s11 | Its name drops "solvent, fumes and waste"; rows become FC24 and FC75 to FC80; "behind its setting, off" becomes on. **Edited with this plan** |
| The hub, **FC24** and **FC25** | FC24's setting is on; FC25 moves to plan two (FC86). **Edited with this plan** |
| [Running a works](running-a-works.md) | The machine's book gains one kind of line, "a near miss". Nothing else |
| [Secured aboard](../space/secured-aboard.md) | A trip aboard a ship in a hot step is lost cooling too. Said in the setting's text; no change there |
| [Amortis](amortis.md) | Its letter for "a machine burst or burned" (HM533) gains its best customer. No change there |

### Thought through ahead (fc-s11)

- **Saves**: the pot's heat is saved already. An older save with a batch in its hot step carries on with its pump running.
- **Speed**: one comparison at each look, only in a hot step.
- **One fusor, two kettles, one of them hurried**: a source drives one step in one vessel at a time, so it works harder only in the hurried kettle's turn.
- **Who can do it**: anybody who can walk and has a hand. A colony of one asleep in hospital is the sad case; the upgrades are for them.
- **Another game**: lost cooling, hurry and relief are rules about any batch with heat of its own, with no game in them.

### The cards, and the owner's answers (fc-s11)

| Question | Options offered, the chosen one first | Against the lean? |
| --- | --- | --- |
| What starts it? | **Lost cooling, and hurrying** · lost cooling only · hurrying only | No |
| What are the ways out? | **Power back, or somebody drowns it** · it drowns itself · only the power, or run | No |
| Which machines? | **Kettle, cage reactor and hydride line** · the two boron works only · every hot, gassy works | No |
| Does the setting start on? | **On: you are warned for hours** · off: a high risk | **Yes** |
| Which safety gear? | **Both** · the tank only · the stack only · neither | No |
| Where do solvent, fumes and waste go? | **To fc-s3 and fc-s6** · fumes stay here | No |
| What does the kettle's Hurry do? (found while planning) | **It drives the source too** · no Hurry on the kettle · keep it, for its one hour | **Yes** |
| The go, for plans one and two | **Both, medicines first** · both, runaways first · only the medicines · neither yet | No |

---

## Plan two: the fermenter, the extractor and asphodel (fc-s3 and fc-s6)

### The four questions (fc-s3, fc-s6)

| | |
| --- | --- |
| **What it lets a player do** | Turn food, a crop or the dead into neutroamine with no boron, no neutrons and no reactor; and make three doses of a drug for the neutroamine of one |
| **What it stops** | Forgetting about it. One machine is alive, and dies if it is left cold or hungry |
| **What it changes** | What spare meat, a raid's dead and a patch of warm ground are worth. A small colony can have chemistry years before the kettle |
| **Who notices** | Whoever smells it; whoever sees what goes in; the cook, who wants the same meat; buyers of the drugs; the company that owns the plant |

### Two machines, not four

The older sketch had a mixer-settler, a crystalliser with a filter, and a fermenter, with a kettle at the end. **The first two and the last ask the same thing of a player:** load it, wait,
empty it. So they are one machine.

| Machine | What it asks of you |
| --- | --- |
| **The fermenter** | **Keep something alive**: fed, warm, and never long without power |
| **The extractor** | **Choose what to make, and when to change**: it does one thing at a time, and is washed between |

"Two liquid layers" are painted, not modelled: the extractor's window shows two vessels drawn as one tank, oil over water. The engine needs nothing new for it [A].

### The fermenter (FC81, FC82)

| # | Row | What it is | Risk |
| --- | --- | --- | --- |
| FC81 | **A culture that lives** | The tank's culture has a strength, 0 to 100%. Fed, warm and stirred, it grows to full in three days and makes **about 10 broth a day**. Without food, warmth or power it is safe for six hours, then weakens to nothing in about a day more. The alert says why, from the first hour. **A dead one starts again by itself** from fresh food: three days lost, nothing to buy | Low: slow, and warned of |
| FC82 | **It eats any raw food, and the dead** [O] | A hopper haulers fill. **Meat goes twice as far as grain or greens**, since it is the protein that turns into amines. Rotten meat does as well as fresh. Animal corpses go in whole | As below |

- **The human dead** follow the bone works' rules to the letter (`DeadUseRule`, HM481 to HM484): enemies and the unclaimed by a bill of their own, which starts off; anybody else by an order on
  that one body; whoever sees it knows, and a side that hears of it thinks less of you. **The bone works' setting, "The bone works may take the human dead", covers both machines**, and its label
  changes to "Works may take the human dead" [A]. Nobody is asked twice.
- **Why it is honest.** One of the amines bacteria make from meat is called **cadaverine**. It is made in industry from the amino acid lysine, by bacteria
  ([a review of its making](https://pmc.ncbi.nlm.nih.gov/articles/PMC5895699/)) [S: read only as a search summary; to be read whole before any text in the game leans on it].
- **Broth is one good**, in a drum, and keeps for ever. It feeds the extractor now, and the mechanite vat later.

### The extractor (FC83 to FC86)

| # | Row | What it is | Risk |
| --- | --- | --- | --- |
| FC83 | **Batches, begun by hand** | The same as the kettle's: somebody of Intellectual 6 begins one, and the share they get rises to all of it at 10. A level says how much to keep in stock. Its window lists what it can make | None |
| FC84 | **What it makes** | The table below | The drugs': the game's own |
| FC85 | **Washing between products** | Changing product leaves the last one in the pipes. Washing takes one person about three hours, then the next can begin. **Staying with one product costs nothing** | None |
| FC86 | **Solvent, fumes and waste** | A batch takes **5 chemfuel** as its solvent. A broken extractor leaks it, and it burns, as all fuel does. In a closed room the fumes slowly make people ill; a vent or an open roof is enough. What is left is poured on the ground or burned, by a switch: burning takes 2 chemfuel more | Leak and burn: part of the game. Fumes: under "Works' smoke at home makes people ill" |

| It makes | From | A batch gives | It takes |
| --- | --- | --- | --- |
| **Neutroamine from broth** | 60 broth | 60 | 8 hours |
| **Neutroamine from asphodel** | 60 leaves | 60 | 8 hours |
| **Penoxycyline** | 20 neutroamine, 10 broth | 30 doses | About a day |
| **Wake-up** | 20 neutroamine, 10 broth | 30 doses | About a day |
| **Go-juice** | 20 neutroamine, 10 yayo, 10 broth | 30 doses | About a day |

**"Three for the price of one"** [O]: by hand, 20 neutroamine makes 10 doses. The game's own recipes stay as they are.

- **How much neutroamine, against the kettle** [O, "Much less, and much easier"]: a fermenter about 10 a day, a good asphodel bed about 15, the kettle about 75.
- **Watch the money when it is played** [A]. At the game's prices a day's batch of wake-up is worth about 1,050 silver and go-juice about 1,590, before a trader's cut. The kettle's
  day is worth 450. What holds it back: a day for each batch, two visits by a chemist, and a market that pays less the more it is sold. If that is not enough, the batch gets longer first, never
  the yield smaller, since the yield is the owner's.
- **Why there is a hydrogen pipe on the painting but none to lay** [A]: real doxycycline is made from a fermented antibiotic by a step with hydrogen over a rhodium catalyst
  ([a patent for the process](https://patents.google.com/patent/US4902447)) [S: as a search summary]. It is named in the text and asked of nobody.

### Asphodel, the licensed plant (FC87 to FC91)

**The owner's words**: "I suggest our own self-made plant and yes, living things too :)"; "It needs to be something related to that mega-corp of ours"; and "I want the text to be full of patents,
licenses, and legalese :)". So it is an **Amortis** crop, and the name is the owner's pick: **asphodel**, the pale flower of the fields of the dead in Greek myth. No mod in the
owner's list has anything of that name, and a web search found none (1 Jan 2027).

| # | Row | What it is | Risk |
| --- | --- | --- | --- |
| FC87 | **The asphodel bed** | A planter of 3 by 3 cells with nine plants: **Amortis AS-9 asphodel**, pale, with blue leaves. Haulers bring it **5 boric acid** for each growth, from the [leaching tank](chemistry-fine-chemicals.md#fc-s20-as-built-30-dec-2026). It wants light and warmth as any crop does, and no power. Six days to grow; 90 leaves a bed. **Unfed, it grows and holds nothing** | None |
| FC88 | **The seed is licensed** | One **sack of asphodel seed**, about 250 silver, plants one bed for a year. Then the licence ends and the bed comes up empty until the next sack. Its own seed is dead. Bulk and exotic traders sell it, and Amortis's own ship once it calls | None: the date is on the bed |
| FC89 | **Break the seed** | A research project that first needs one sack studied. Long work, once. From then on beds need no sack, for ever. **The label says you may not** | What follows is FC91 |
| FC90 | **Double feed** [O: harm "only when overfed"] | A switch on the bed: twice the boric acid, **half as much leaf again**. The ground within 3 cells then fills with boron, and crops, grass and trees there wither over some days. The ring is shown before you press it. Fed singly it harms nothing. The ground is clean again about a year after the last double feed | Moderate: your own fields, shown first |
| FC91 | **Amortis finds out, by a fact** | Only once the company is in play ([HM504 to HM537](amortis.md#slices-hm-s19-and-hm-s20-in-full-the-company-in-play-hm504-to-hm537-1-jan-2027)). It knows when its ship buys asphodel's neutroamine from a colony that has bought no sack this year, or when its inspector sees the bed. Then it sends one bill, for the sacks you did not buy. Unpaid, it is the cause that HM525 already describes, under the same setting, off | As HM525 |

- **Boron and plants, in truth** [S]: plants need boron in traces, and the gap between enough and too much is narrow
  ([University of Minnesota Extension](https://extension.umn.edu/micro-and-secondary-macronutrients/boron-minnesota-soils)); in dry places it builds up in the soil, for want of rain to wash it out
  ([University of California](https://ucanr.edu/site/water-resources-management/article/water-quality-technical-note-boron-b)). Three cells, some days and a year are authored.
- **The licence is a paper by HM521's rule**: one good thing and one clause, both on one page before you agree, with what breaking it costs. Here the page is the label, shown once, before the
  first sack is opened. Nothing else in the texts may sound like a rule the game has and does not.

**Draft texts, for the owner's ear** [A]. Every claim about the plant is true in the game; every invented number is about the company:

> **Amortis AS-9 asphodel.** Nine pale plants to a bed, and blue leaves that hold neutroamine once the roots have had their boric acid. Six days from seed to harvest, in warmth and light, ten leaves to a
> plant. Feed it double for half as much again; what then becomes of your potatoes is covered by Clause 11, Neighbouring Vegetation. The seed is licensed, not sold, and retires with the licence after
> one year. By reading this sentence you have accepted it.

> **Sack of asphodel seed.** One (1) sack, hereafter "the Sack", grants one (1) Bed the right to grow asphodel for one (1) year. The Licensee owns the Sack. The Licensee does not own what is in it, what comes up
> from it, or the idea of sowing it. Saving seed is not permitted, and has been made impossible as a courtesy.

> **Asphodel seed, unlicensed** (the research). Somebody at this colony believes the seed can be taught to live again. Amortis's 340 patents on asphodel cover the leaf, the root, the colour and the
> hope. They do not cover getting caught, which is charged separately.

### Passing the five lines on materials

| Line | Broth | Boric acid and the sack | Asphodel leaves |
| --- | --- | --- | --- |
| In the thing's own bill | Yes, the batch's | Yes, the bed's | Yes, the batch's |
| Replaces a good | Two thirds of a drug's neutroamine | It is the plant's only cost | Takes the cage's and the neutrons' place |
| Only in round amounts | 10 or 60 | 5; one a year | 60 |
| From the first day | Any raw food | Borate rock and a tank; a trader | The first harvest |
| Nothing to babysit | It keeps for ever | The acid keeps; the sack's year starts at sowing | They keep for ever |

**One exception, with its reason:** the fermenter must be kept fed and warm. That is the whole of what it is, and its hopper holds four days' food.

### Settings, pictures, trade (fc-s3, fc-s6)

- **No new setting** [A]. The dead are under the bone works' (its label widened), fumes under the smoke setting, an unpaid bill under Amortis's. Drugs need none.
- **Pictures, eleven**: a map picture and a painted window for each machine; the bed; the plant small, grown and harvested; the drum, the leaf and the sack.
- Picture budget (picture-budget, kit 1.393.0, RimWorld's rule): 7 pieces, 11 files; 5.50 MiB packed, 22.0 MiB unpacked. Arithmetic, not read from a graphics card.
- **Sounds** [A]: the fermenter's slow bubbling, louder as the culture is stronger; the extractor's stirring and drip; a sack torn open.
- **Trade** (`config/trade-stock.json`, in the commit that makes them): the sack at bulk and exotic traders; broth and leaves bought and never sold, as half-made goods.
- **With Farmable Neutroamine active**, its neutroaleaf goes in the extractor as asphodel leaves do: one line of data in a folder of its own, and a row in the tie-in register.

### Pieces, in order (fc-s3, fc-s6)

| Piece | What | Waits on |
| --- | --- | --- |
| fc-s3.1 | **The extractor**: batches by product, washing, solvent, fumes and waste; neutroamine from broth and from leaves | Its two pictures |
| fc-s3.2 | **Asphodel**: the bed, the sack and its licence, double feed, breaking the seed | Its seven pictures; fc-s3.1 |
| fc-s6.1 | **The fermenter**: the living culture, what it eats, the dead | Its two pictures; lands with fc-s3.1, since neither is of use alone |
| fc-s6.2 | **Penoxycyline, wake-up and go-juice** in the extractor | fc-s6.1 |
| fc-s3.3 | **Amortis finds out** (FC91) | hm-s20.2 for its ship; hm-s20.3 for its bills |

### What these change elsewhere

| Where | What changes |
| --- | --- |
| `config/designs/fc.json`, fc-s3 and fc-s6 | New names, rows and pieces; fc-s6 no longer waits for `ms-s12`. fc-s3.3 waits for `hm-s20.2` and `hm-s20.3`. **Edited with this plan** |
| [Machine systems](machine-systems.md), **MS22** and `ms-s12` | **Split**: growing, hunger and death are built with fc-s6.1, in the model. Generations and drift stay in `ms-s12`, for fc-s9. **Edited with this plan** |
| The hub, **FC9, FC10, FC11, FC12, FC18 to FC21, FC25** | Each points here: FC9 and FC10 become the extractor, FC12 its washing. **Edited with this plan** |
| [Amortis](amortis.md), **HM522** and "Names" | A fifth paper, the seed licence; and a crop may carry the company's name. **Edited with this plan** |
| [The bone works](works-grim-side.md) | Its setting's label is widened when the fermenter lands; its rules do not change. A raid's dead now have two buyers |
| `fc-s7`, the real medicines | Waits for fc-s3 as before; the extractor is their machine too |
| `gn-s11` ([D'thorga Genomes](../medical/genomes.md)) | Real reagents may one day come from the extractor. No change |
| Our farming machines | A combine cannot harvest a bed. No change |

### Thought through ahead (fc-s3, fc-s6)

- **A winter** stops an open bed, as it should; a heated greenhouse does not.
- **A vegetarian colony** has asphodel and grain. **A colony that loathes drugs** has neutroamine and penoxycyline.
- **Two beds side by side, one fed double**: the other withers. Asphodel is not immune to its own company.
- **Saves**: safe to add. Taking the mod out takes the machines, beds, broth, leaves and sacks; drugs and neutroamine are the game's own and stay.
- **Speed**: the culture is two sums at the rare look. The ring is looked at once in some hours, and only round a bed fed double.
- **Another game**: a culture that lives and a licence with an end date are rules with no game in them.

### The cards, and the owner's answers (fc-s3, fc-s6)

| Question | Options offered, the chosen one first | Against the lean? |
| --- | --- | --- |
| How many machines? | **Two: fermenter and extractor** · three · four | No |
| Which other roads to neutroamine? | **In the owner's words**: "I suggest our own self-made plant and yes, living things too :)" · neutroaleaf only · neutroaleaf and living things · none | **Yes**, a plant of our own |
| What kind of plant? | **One fed with borax** · one of salt ground · one that grows at night · an ordinary crop | No |
| Its name, first asked | **In the owner's words**: "It needs to be something related to that mega-corp of ours, particularly with reference from the depths of Hell that Monsanto resides within." · Boraxwort · Paleleaf · Chalkherb | **Yes** |
| Its name, asked again | **Asphodel** · Hellborage · Perdition leaf | **Yes** (the lean was Hellborage) |
| How does the patent play? | **Buy yearly, or break it**: "And yes, I want the text to be full of patents, licenses, and legalese :)" · buy yearly, no way out · saved seed fades · only in the words | No |
| Does it harm the land? | **Only when overfed** · nothing else ever grows near it · no harm | **Yes** |
| What does the fermenter eat? | **Any raw food, and the dead** · raw food, never corpses · crops only | No |
| How much neutroamine, against the kettle? | **Much less, and much easier** · half as much each · the same | No |
| What do its drugs yield? | **Three for the price of one** · two for one · the same, in bulk | No |

---

## Plan three: potent medicines (fc-s8 to fc-s10)

**A plan only** [O]. It settles the shape, so that plan two leaves room for it. Its figures are first guesses, and it is looked at again before any go.

### The four questions (fc-s8 to fc-s10)

| | |
| --- | --- |
| **What it lets a player do** | Keep somebody dependent on luciferium alive without a trader, and make glitterworld medicine: the two things money on the rim cannot be sure of |
| **What it stops** | Making either in a shed. Each asks for a room most colonies have never built |
| **What it changes** | There is a reason to build the cleanest, the coldest and the highest room you ever have: in orbit, if you have a ship |
| **Who notices** | The person whose life it is; raiders who have seen the vat; towns that would give a great deal for a culture |

### Three buildings and a rule [O]

| Building | What it asks of you |
| --- | --- |
| **The mechanite vat** | Look after one living culture for years, and choose what it becomes |
| **The template assembler** | Build it a room worthy of it |
| **The cold vault** | Keep a spare, and never let it warm |

**The rule is the room** [O: "A strict demand, as theirs, because that's what makes it ultimately fun. Trying to achieve new purposes and heights."]. There is no "clean room" building: each step says what
it must have round it, and waits until it has.

| # | Row | What it is | Risk |
| --- | --- | --- | --- |
| FC92 | **A step may demand its surroundings** | Any of: how clean, how dark or bright, how warm or cold, how little air, how little gravity. Each refusal says the figure now and the figure wanted: "Too bright: 62%, and it wants 25% or less". **The batch waits and goes on by itself** once it is right. Nothing is lost by waiting but time, unless the thing is alive | None |
| FC98 | **The clean hood**, an upgrade for the vat and the assembler | A small cabinet of clean air over the work: it counts as one step cleaner than its room. The way in for a colony that cannot keep a room spotless | None |

**What was learnt from others** [S: read in the installed mods for study, in our own words]: The Dead Man's Switch's library, Fortified Features Framework, puts the demand on **the recipe**, never on the
bench, and its refusals give both figures. Its makers' expedition mod lets a linked machine lift one demand, and makes glitterworld medicine only without weight. **What ours does differently**: the demand
sits on a step of a batch, so one batch can want the dark and then the cold. None of their code or text is used.

### The mechanite vat (FC93 to FC96)

| # | Row | What it is | Risk |
| --- | --- | --- | --- |
| FC93 | **The first culture is found or earned** [O: "Only a living culture, found or earned, and further living cultures can then be made from such other living cultures."] | Luciferium in a pill is dead, and starts nothing. A living culture lies in an old works, hangs in an exotic trader's cold box for a price, ends a joint research, or is taken (FC45). **Each one comes from another**: the vat can set one aside in a flask | None |
| FC94 | **The vat** | One culture, fed on broth, in a room that is **clean, warm and dark**. At full strength: **three doses every six days**, enough for about three people [O] | Losing it, as the fermenter's: warned of for a day |
| FC95 | **It becomes what you made of it** [O: "It can become something new", decided by "Both"] | A strain changes slowly by how it was kept and what it ate. Two tables below. The vat's page names it, counts its generations and says each trait in words. **With a flask from long ago you can go back** | The wrong turn is under its setting |
| FC96 | **Spare cultures** [O: "Keep, sell, give, and have stolen"] | Flasks, in the cold vault. Sell one for a great deal, or give one to a town as a favour it will not forget; that town can then make its own, and is no longer your customer. **Raiders who have seen the vat may come for it** (FC44) | As FC44 |

| How it was kept | What it becomes |
| --- | --- |
| Perfectly | Itself. No change, for ever |
| Often cold | A dose lasts longer; the vat gives less |
| Often hungry | It eats less; its doses heal less |
| Drawn hard, never rested | It gives more; each dose wears off sooner |

| What it ate most | What it leans to |
| --- | --- |
| Grain | Steadiness: every other change comes more slowly |
| Meat | Growth: a little more from each batch |
| Insect meat | Hardness: it stands the cold and the dark longer |
| The dead | **It knows people.** It heals more, and whoever takes it may dream of who it was. Only ever by the player's own order |

- **"It can go wrong" is a setting, off**: "Potent medicines can go wrong". Off, a neglected strain only weakens. On, a strain neglected for years can turn, and its doses harm.
  The vat's page says it is turning a season before it has.
- **A dose carries its strain.** Doses of two strains do not stack. That is the whole of what this plan needs from lots, so **it does not wait for `fc-s4`**; the assay there later reads
  strangers' doses [A].

### The template assembler (FC97) and the two together (FC99)

| # | Row | What it is | Risk |
| --- | --- | --- | --- |
| FC97 | **The template assembler** | Builds glitterworld medicine from broth and neutroamine, one at a time, by a **pattern**. Its room must be **very clean and very cold**. **In orbit, without weight, it is twice as fast and wears its pattern half as much.** A pattern does about 50, and is found, bought or earned as a culture is | None |
| FC99 | **They feed each other** | Spent culture from the vat stands in for half the assembler's neutroamine. The assembler's clean carrier makes a dose of luciferium keep its strength for years | None |

**Sharing a room stays tempting and dangerous** (FC34), and the demands now say why by themselves: the vat wants warmth and the assembler cold, so one room can never please both. FC34's stray mechanites
are left to the setting above, and to a colony that carries dirt from one room to the other. **That row is smaller than it was** [A], for the owner to revise.

### The cold vault

A closed cabinet of 2 by 1 cells for flasks, patterns and doses. It holds its cold for **a day and a half without power**, and says so as it warms. What is inside then dies within hours. It follows
[the shared rule on stored charge](https://github.com/phobos-dthorga/phobos-modkit/blob/main/rules/designs.md): never flattened by surprise.

### Settings, pictures (fc-s8 to fc-s10)

- **One setting**: "Potent medicines can go wrong", off.
- **Ten pictures**: a map picture and a painted window for each building; the flask and the pattern; the hood on two machines.
- Picture budget (picture-budget, kit 1.393.0, RimWorld's rule): 4 pieces, 10 files; 7.33 MiB packed, 29.3 MiB unpacked. Arithmetic, not read from a graphics card.

### What these change elsewhere (fc-s8 to fc-s10)

| Where | What changes |
| --- | --- |
| `config/designs/fc.json` | fc-s8 becomes **what a step demands of its room, and the cold vault**, after fc-s6 in place of fc-s4; fc-s9 the vat, after fc-s8 and `ms-s12`; fc-s10 the assembler. **Edited with this plan**; all three stay sketches until a go |
| The hub, **FC26 to FC33** | FC26 becomes FC92. FC27 is the fermenter. FC28, filling, is each machine's last step, no building. FC29 is the vault. **Edited with this plan** |
| [Machine systems](machine-systems.md), `ms-s12` | Generations and drift, for this plan alone |
| [Joint research](../archive/radio-data-links.md) | A culture or a pattern as its result, already agreed (card `fc-culture-result`, 24 Dec 2026) |
| Gravships and orbit | The assembler is a reason to go. It reads the map's own gravity and asks for nothing by name; with no Odyssey it is made on the ground |
| `config/trade-stock.json` | Flask, pattern: exotic traders only, seldom and dear. With the build |

### Thought through ahead (fc-s8 to fc-s10)

- **Somebody's life hangs on a cut wire.** Three things stand between: a day's warning at the vat, a flask in the vault, and doses set aside. A colony with none of them has been told three times.
- **Medical's rule stands**: a doctor never starts anybody on luciferium by a rule. The vat changes what is in the store, never who is given it.
- **It may be too good.** A healthy vat frees a colony from the game's harshest bargain. That is the reward for the hardest rooms in the mod; if play says it comes too early, the demands rise
  before the yield falls.
- **Mech serums** (fc-s17) would be a third heart, and get a room of their own to want.

### The cards, and the owner's answers (fc-s8 to fc-s10)

| Question | Options offered, the chosen one first | Against the lean? |
| --- | --- | --- |
| How many machines? | **In the owner's words**: "Three buildings and a rule, and we can possibly learn from the third-party DMS mods for how they do their unique environmental requirements with their workstations and parts." · three buildings and a rule · four · six | No |
| What starts the first culture? | **In the owner's words**: "Only a living culture, found or earned, and further living cultures can then be made from such other living cultures." · any dose · ten doses at once · only a living culture | **Yes** |
| How much does it give? | **Enough for about three people** · for one · for ten | No |
| What does drift do? | **It can become something new** · weaker, then wrong · weaker only | No |
| How strict are the surroundings? | **In the owner's words**: "A strict demand, as theirs, because that's what makes it ultimately fun. Trying to achieve new purposes and heights." · slower outside them, stopped far outside · strict · cleanliness only | **Yes** |
| What decides a strain? | **Both** · how it was kept · what it was fed | No |
| What may be done with a spare culture? | **Keep, sell, give, and have it stolen** · keep only · keep and sell | No |

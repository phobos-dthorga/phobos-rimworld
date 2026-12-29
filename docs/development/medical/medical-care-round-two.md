# Medical care, round two: the gaps left after the care needs (27 Nov 2026)

**Status (30 Dec 2026):** built, but for one slice. **Built:** sharper dosing (slice 1), animals and mechanoid doctors (slice 2),
four vaccines of our own and cleanliness against worms (slice 3), and a request to another author (slice 5). **Not built:** slice
4, flu and plague that spread, each with a setting that starts off, and masks against them. **Waits on:** the owner's go, and a
performance measurement first.

The owner, 27 Nov 2026, of the gaps and suggestions listed once the [care needs](../archive/medical-care-needs.md) were finished: "I wish for all
of these gaps and suggestions to be fulfilled", then "Go ahead and write the record with the question cards". How care works today:
[injuries and care](../systems/medical-injuries-and-care.md). Every figure and class marked [A] is the agent's, authored, for the owner to
revise.

**Also in this file, each a record of its own until 30 Dec 2026:**

- [Vaccines and prevention for healthy pawns: design (7 Nov 2026)](#vaccines-and-prevention-for-healthy-pawns-design-7-nov-2026)

## Read this first

- **Five slices, not six.** The mods, the game's code and the owner's Defs were read before this was written, and four items on the
  list turned out to be built, or another session's, or far smaller than they looked ([what the reading found](#what-the-reading-found)).
- **Nothing is found by name**, as before: a disease's class, a drug's class and a mask are data on Defs, and another mod adds its own
  with a patch.
- **The riskiest slice is diseases that spread.** It changes how a colony plays, so it has its own setting and the agent grades it
  high: it would start off.
- **The owner's Defs file is a week old** (written 19 Nov 2026 with 364 active mods; 387 are active now). **Read the Defs again
  before building each slice.**
- None of this is medical advice. Real medicine is the model for what is plausible, never the source of a figure.

## As built: Medical 0.35.0

Slice 3, as designed below, with these differences and findings.

- **The head start needs no Harmony**: the vaccine's own condition looks, every 250 ticks, for a disease of its class and raises the
  game's immunity record to a third, once per disease. A few seconds' delay against a disease's days.
- **A vaccination need of its own** (agent choice): doctors give it only to someone lying down, so healthy people take their own, as
  for preventives; on, for doctors and self (low risk: it only helps). The preventives' reserve is kept.
- **Hygiene does less than the card said, because Dubs Bad Hygiene already does the rest**: its bad hygiene raises a cook's chance of
  food poisoning. So ours is worms only: up to half the chance at full hygiene, read from its hygiene need, behind no setting (it only
  helps; agent choice).
- **One paid picture for four vaccines**: a tray of three vials with green caps, picked by the owner; the other three by turning only
  the caps' hue, by script (`assets/phobos-medical/ship_vaccines.py`).
- **Agent defaults**: a vaccine costs 2 neutroamine and a herbal medicine for two, Intellectual 5, research 1,500 at a free spot in the
  medical lane; it lasts a year.

## Done: the request to Search and Rescue's author

Slice 5, on the owner's card 11 ("Check it and hand it over"), 27 Nov 2026.

- **Still needed**: in its newest source (`main`, f44e40b, 17 Nov 2026) the compatibility registry and the rescue destination planner
  are both `internal`, and a destination must be a bed type named in its own code (`FacilityBeds`). The registry is now data-driven by
  profiles, so the request names what it would need: a `DefModExtension` on a job (its roles) and one on a thing (a destination, with a
  capacity).
- **No earlier request**: its repository's whole list of issues and pull requests was read (one closed issue, a French translation).
- **Where it is**: the owner's private report tracker, status "drafted", label "enhancement", ready to paste, with how to check it is
  still needed before posting. The first draft in the [soft-dependency record](../archive/soft-dependency-crosslinks.md) points there now.
- **Nothing is patched**: its author is active, and our own "Take casualties aboard" already carries the downed to a parked aircraft.

## As built: Medical 0.34.0

Slice 2, as designed below, with these differences and findings.

- **The game lets mechanoids do all doctor work but tend animals**: its own operate and tend givers say nothing, which means yes. So
  "everything their body can do" opened every work giver of ours, triage's operations included, and nothing needed a body check of
  its own. A mechanoid has no skills: where a kit asks a Medicine level, its race's fixed level counts (10 for most).
- **Triage now counts mechanoid surgeons** when it asks whether anyone can do an operation, through the Framework's shared doctor test.
- **Animals have their own switch**, on (agent default, after the risk grade: moderate). The card chose which animals; the switch lets a
  player with a large herd say no.
- **An animal is dosed for pain only when it is extreme**, as the card's design said, and the pain ladder aims under the same band.
- **Agent choice: no prevention, long-term care or self-medication for animals**, and burns, smoke and triage stay people only, as the
  design said.

## As built: Medical 0.33.0

Slice 1, as designed below, with these differences and findings.

- **The serum's target was read before building**, as the limits said it must be: `HealthUtility.TryGetWorstHealthCondition` takes a
  life-threatening condition first (visible, curable by an item, not yet immune, at its life-threatening stage or 80% of the way to
  lethal; of several, the one on the largest part), then blood loss about to kill, then others. Triage asks it, without changing
  anything, and queues the serum only when its answer is the condition killing the patient. So the risk named in the limits is closed.
- **The serum's operation is found by what its item does**: an "administer" operation whose one ingredient carries the game's
  `CompUseEffect_FixWorstHealthCondition`. It has no failure outcome, so a doctor being free is all it needs.
- **The letter is sent when the serum is queued**, not when it is given (agent choice: the game's own operation ends with its own
  message, and a letter before lets the player stop it). Once per patient and condition.
- **The pain ladder's threshold** is the point where the patient would be dosed at all: 40% for doctors, the person's own threshold for
  self-medication. Agent choice.
- **Classes are a Def of their own**, with a mod extension on each disease, patched only where the disease exists. Genie's antibiotics
  are the only drug classed; the "Medicine needed" alert does not yet name a class (agent choice: the alert reads by need, and a class
  would need its own line).

## What the reading found

| Item on the list | What was found (27 Nov 2026) | So |
| --- | --- | --- |
| Triage's three open points | **All three are built**, in D'thorga Medical 0.7.0: the needle decompression kit, the button beside the health tab's medicine choice, and the expectant tag shown as an icon (the owner's answers of 7 Nov 2026, [the triage record](../archive/triage.md#open-points-and-upstream)). The agent's note saying they were open was three weeks stale | Nothing to build. Not yet tested in game, as the rest of triage |
| Medevac by radio | **The owner chose it on 27 Nov 2026 and another session is building it** ([radio friends, School of the Air, the medevac](../archive/radio-friends-school-medevac.md#the-flying-doctor-flies-a-medevac)): a convoy button, the Flying Doctor as its model | Left to that record. Nothing here |
| Evacuation to a vehicle | **Ours is built**: Take casualties aboard carries the downed to a parked aircraft's litters, in doctors' work and in Search and Rescue's field rescue work. What is missing is Search and Rescue's own planner ending a rescue at a vehicle: its list of places is fixed in its code | A request for its author, drafted in the [soft-dependency record](../archive/soft-dependency-crosslinks.md). Card 11 |
| Diseases that spread | **Vanilla Expanded Framework, which D'thorga Medical already requires, has a spreading comp** (`VEF.Hediffs.HediffCompProperties_Spreadable`): a radius, a chance, an interval, line of sight, spread within a caravan and in a chat, the game's own immunity factor, and **apparel or a stat that stops it**. No disease in the owner's game carries it | The model exists. This slice is mostly Defs, and masks come with it. Prevention in an outbreak (0.28.0) already treats a condition with this comp as an outbreak |
| Items only used, never swallowed | The one medical item is the **healer mech serum** (1,300 silver). **The game has an operation that gives it** (`AdministerMechSerumHealer`), and triage already queues operations | No new job: triage queues that operation, under a rule of its own. Card 3 |
| Hygiene that prevents | **Dubs Bad Hygiene already brings cholera and dysentery** from bad water and poor hygiene, and both can be caught only that way | The proposal narrows to gut worms and food poisoning, as the earlier record had it. Card 8 |
| Animals | Every part of care asks for a person (`Patients.IsPlayersPerson`: humanlike). Of 76 medical items that state their own category, 22 are marked for people only on their own Def; the rest inherit, unread | A real slice: who, and with what. Card 4 |
| Mechanoid doctors | Eight of our work givers say `canBeDoneByMechs` false | A switch per work giver, and a check that a mechanoid's body can do each job. Card 5 |

**The diseases in the owner's game**, read from the patched Defs: 16 a person can become immune to, and 7 more that an event brings
and immunity never ends.

| Class [A] | Diseases | Why |
| --- | --- | --- |
| Bacterial | Plague, wound infection, cholera, dysentery, pneumonia (ours, after smoke), animal plague, shambler plague | Ushanka's Biological Warfare classes plague and wound infection as bacteria in its own pathogen Defs; cholera is a bacterium; dysentery is taken as the bacterial kind; pneumonia after smoke injury is usually bacterial |
| Viral | Flu, animal flu, necroa, scaria infection, developing scaria | Biological Warfare classes flu, necroa and scaria as viruses |
| Protozoan | Malaria, sleeping sickness | Both are protozoa (*Plasmodium*, *Trypanosoma*); Biological Warfare calls them parasites |
| Worms | Gut worms, muscle parasites, exoworm infestation | Helminths, or their like from another world |
| Mechanites | Fibrous mechanites, sensory mechanites | Machines, not germs: no drug chemistry touches them ([the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md) keeps to this: its luciferium culture is machines copying themselves, a closed step, design only) |
| None | Abasia, blood rot, organ decay, infant illness | No cause the Defs name |

## The slices

| Slice | What | Size |
| --- | --- | --- |
| **1. Sharper dosing** | Pain strength; disease and drug classes; the healer mech serum through triage | Small: the dosing rules and the index |
| **2. Who is covered** | Animals; mechanoid doctors | Medium: the patient test is shared by every part |
| **3. Prevention of our own** | A vaccine; hygiene | Medium: new items, research and art (items are made the paid way) |
| **4. Diseases that spread, and masks** | The spreading comp on chosen diseases, masks that stop it, and what the colony is told | Medium in code, large in play |
| **5. Links** | The request to Search and Rescue's author | A draft to check and hand over |

**The owner's testing:** the whole is built before a first test, as the owner prefers; an install after slices 1 and 3 keeps the test
list to one sitting.

### 1. Sharper dosing

**Pain strength.** Today the best-scoring painkiller is given whatever the pain: 45% pain and 95% pain get the same drug. The proposal
is the mildest that does the job: among the items the safety rule allows, the one with the least cost whose relief brings pain under
the threshold; if none can, the strongest. This is the shape of the World Health Organization's analgesic ladder (mild medicines first,
strong ones as pain demands), named as the model, not as a source of figures. Game-free, in `DoseChoiceRule`.

**Disease and drug classes.** A disease's class is a `PhobosDiseaseClassDef` named on its HediffDef through an extension, shipped by us
for the diseases above and patchable by any mod. A drug for fighting disease may declare the classes it acts on
(`PhobosDosingExtension.actsOn`); **a drug that declares none acts on every class, as now**, so nothing changes until an item is
classed. Vanilla Races Expanded - Genie's antibiotics would be declared bacterial, in a tie-in folder, and stop being spent on flu.
The same classes carry the vaccines of slice 3. **Penoxycyline is untouched**: it prevents by the game's own `makeImmuneTo`, and is
not a drug for fighting disease. (No single real medicine covers malaria, sleeping sickness and plague as it does; doxycycline comes
nearest, used against plague and to prevent malaria.)

**The healer mech serum.** Triage would queue the game's own "administer healer mech serum" operation for someone dying of a condition
nothing else in the colony can treat: the patients it tags expectant today. The serum mends the condition the game judges worst
(`HealthUtility.TryGetWorstHealthCondition`; **its order is to be read before building**, since a serum spent on the wrong condition
is 1,300 silver gone).

### 2. Who is covered

**Animals.** The patient test gains a second kind of patient, and each care need says whether it takes it. Proposed [A]: cures,
drugs for fighting disease, protection from toxins and pain relief past the sedation band; never prevention, the long-term needs or
anything addictive. An item marked for people only is never given to an animal. Burns, smoke and triage stay people only: their
models were built on a person's body.

**Mechanoid doctors.** The owner chose everything a mechanoid's body can do, kits included (card 5). The work givers are opened to
mechanoids one at a time, each after reading that a mechanoid can do its job: it carries, it has no skill to learn, and some of our
kits ask a Medicine level, **so how a kit's level is met by a mechanoid is the first thing to settle in the slice** (the game gives a
mechanoid a fixed skill level for its work). A paramedic mechanoid already rescues and tends in the game.

### 3. Prevention of our own

**A vaccine.** As the [vaccines record](#vaccines-and-prevention-for-healthy-pawns-design-7-nov-2026) proposed: a "primed immunity" condition, so that when the disease
strikes, immunity starts part-way up and the patient usually wins the race, but can still lose. One vaccine per class is the natural
fit with slice 1. Made at a drug lab behind one research; an item in the world, so its art is made the paid way.

**Hygiene.** Clean hands and clean water lower the chance of gut worms and food poisoning, with Dubs Bad Hygiene only. Small, and
partly covered already: see card 8.

### 4. Diseases that spread, and masks

The spreading comp is added to flu and to plague, **each behind its own setting, off by default** (the owner's words on card 9),
with its figures in our rules Def. A mask stops it through the comp's own
`statsPreventingSpreading`, read from the toxic environment resistance the protective-gear lines already use, so any mod's mask counts
by what it does. **Switching it needs a restart** [A]: the comp is on the Def, and Defs are fixed once the game has loaded.

What it brings with it, each to be designed in the slice: an outbreak alert that names who caught it from whom; isolation as an
ordinary bedroom assignment (no new zone); and prevention in an outbreak, built in 0.28.0, finally protecting against the bout under
way and not only the next one.

**Performance** is the first thing to measure: the comp looks at every pawn within its radius at each interval, for each sick pawn.
On the owner's colony that is recorded before and after (`scripts/perf.py`, with the owner's go).

### 5. Links

The request to Search and Rescue's author is checked against its newest public source, as the shared rule on reports asks, and handed
to the owner to post. Nothing is patched: its author is active.

## The four questions

| Behaviour | Lets the player | Stops the player | Changes how they play | Who else notices |
| --- | --- | --- | --- | --- |
| Pain strength | Keep strong medicines for strong pain | Nothing | Mild stock is used first, so the strong stock lasts | The stockpile; the patient's consciousness |
| Disease classes | Stock the right drug for the disease | Treating a virus with an antibiotic | A second shelf to think about; an unclassed drug stays a broad one | The "Medicine needed" alert names the class |
| Healer serum by triage | Have a dying colonist saved while away from the screen | Nothing: the bill can be removed | A serum in stock is a life held in reserve | A letter when one is spent |
| Animals | Trust the barn to the doctors | Nothing | Medicine stock is shared with animals | The animal's master; the stockpile |
| Mechanoid doctors | Run a clinic with mechanoids | Nothing | A mechanitor colony gets automatic care | The mechanitor's bandwidth, already spent |
| A vaccine | Protect a colony before a disease arrives | Nothing | A research and a yearly job | Raiders and visitors are not protected |
| Hygiene | Lower two diseases by keeping clean | Nothing | Another reason to build washrooms | The cook; food poisoning's own thought |
| Diseases that spread | See an epidemic, and fight it | Ignoring one sick colonist | Isolation, masks and prevention start to matter | The whole colony; visitors; a caravan; an alert |
| Masks | Send a nurse in safely | Nothing | Masks have a use beyond toxins | Whoever is nursed |

## Risk grades (agent proposals, for the owner to confirm)

| Behaviour | What can be lost | Grade | Starts |
| --- | --- | --- | --- |
| Pain strength | A patient left in more pain than the strongest drug would leave them | Low | On |
| Disease classes | A patient with no drug of the right class goes without, where today they would get the wrong one (which does nothing real, but did count) | Moderate | On |
| Healer serum by triage | A 1,300-silver item, at once | High | Off |
| Animals | Medicine stock run down by a large herd | Moderate | On, for the animals card 4 names |
| Mechanoid doctors | A kit used by a mechanoid where a skilled doctor would have done better, if a kit's quality follows skill | Low | On |
| A vaccine | Nothing: it only helps | Low | On |
| Hygiene | Nothing: it only helps | Low | On |
| Flu that spreads | Several colonists in bed at once; flu seldom kills | High | Off, its own setting |
| Plague that spreads | Several colonists ill at once, and the deaths that follow | High | Off, its own setting |

## The owner's answers (27 Nov 2026, by card), with every option offered

Put by card in the session, in three rounds. The chosen option is first and marked; the others are kept as they were offered, so a
later change of mind starts from the same list. The owner chose the agent's lean on nine cards, and their own answer on cards 5 and 9.

### 1. Which painkiller for how much pain

- **Chosen: the mildest that does the job.** The item with the least cost that brings pain under the threshold; the strongest
  when none can.
- Strong pain prefers strong drugs, mild pain as now: only pain past the sedation band changes the choice.
- Leave it: the best score whatever the pain.

### 2. A disease nobody has classed

- **Chosen: any drug counts for it.** As now, so a new mod's disease is never left untreated because we had not read it.
- Only drugs with no class count: a classed antibiotic is never spent on an unknown disease.
- Nothing by rule: the player gives the drug by hand until the disease is classed.

### 3. The healer mech serum

- **Chosen: only for someone dying whom nothing else can save, and off until turned on.** Triage queues the game's own
  operation for a patient it tags expectant; a letter says it was spent.
- The same, on by default.
- Never by rule: it stays the player's hand, and the record says why.

### 4. Which animals get care by rule

- **Chosen: bonded animals and those with a master.** The ones the colony would grieve.
- Every tame animal.
- Animals worth more than a mark the player sets.
- None: care stays for people.

### 5. Mechanoid doctors

- **Chosen: everything a mechanoid's body can do, kits included** (not the agent's lean).
- Doses and bedside devices (the agent's lean): the jobs that carry a thing to a patient; the kits that ask a Medicine level stay
  with people.
- Leave it: our work stays with people.

### 6. How many vaccines

- **Chosen: one per class of disease.** Bacterial, viral, protozoan and worms; none for mechanites, which are machines.
- One per disease.
- One broad vaccine.

### 7. How much a vaccine helps

- **Chosen: immunity starts a third of the way up.** Most win the race, the old and weak can still lose.
- Half way up.
- Full immunity, as penoxycyline gives.

### 8. Hygiene that prevents

- **Chosen: as proposed, kept small.** With Dubs Bad Hygiene, washing lowers the chance of gut worms and food poisoning.
- Skip it: Dubs Bad Hygiene already brings cholera and dysentery from bad water and poor hygiene, and that is enough.
- Wider: clean hands also lower the chance of a tended wound becoming infected.

### 9. Which diseases spread

- **Chosen, in the owner's own words: "Flu and plague, but keep each gated behind a setting that's off by default."** So two
  settings, one for each disease, each off.
- Flu only (the agent's lean): the mildest, to learn how the model plays before anything deadly spreads.
- Flu and plague (as one choice, before the owner's own answer).
- Every bacterial and viral disease caught by breath or touch (not wound infection, cholera or dysentery).

### 10. Whether spreading starts on

- **Chosen: off until turned on.** The shared rule for a high risk: it can put several colonists in bed at once.
- On by default.

### 11. The request to Search and Rescue's author

- **Chosen: check the draft against its newest source and hand it to the owner to post.**
- Leave it: Take casualties aboard is enough.

## Agent defaults (for the owner to revise)

- **Classes are ours to ship** for the diseases above, in D'thorga Medical's Defs and its tie-in folders; a mod's own diseases are
  classed by that mod, or by a patch.
- **Only Genie's antibiotics are classed at first** (bacterial). Every other drug for fighting disease stays broad until someone
  reads what it claims to be.
- **Animals never get** prevention, the long-term needs, anything addictive, or an item marked for people only.
- **A vaccine lasts a year** and is made at a drug lab behind one research.
- **A mask counts** when it gives 0.5 toxic environment resistance or more: the game's face mask and above.
- **Spreading's figures** start gentle: three cells, line of sight, a low chance at a long interval, to be set from play.
- **Switching spreading needs a restart.**

## Limits known before building

- **The healer serum chooses its own target**: the game's worst condition, which may not be the one killing the patient. To be read
  before building; if it cannot be relied on, the slice says so and the serum stays the player's hand.
- **The spreading comp is another author's code** (Vanilla Expanded Framework, CC BY-NC-ND 4.0 with a rider that permits depending on
  it). We set its figures in Defs and never copy or adapt it; a change in it changes our epidemic.
- **Animals' medicine is mostly unread**: which items the game lets an animal swallow is on parent Defs the patched file does not
  merge. Read in the game, with the Framework's "write patched Defs" and the dose index's dev actions.
- **Not generic across games yet**: this is RimWorld's health model. A next game would need its own readers; the game-free choice,
  class and ladder rules would carry over.

## Sources

The owner's patched Defs file (written 19 Nov 2026 by game 1.7.5013 with 364 active mods), read with throwaway scripts on 27 Nov 2026
for every disease, every spreading comp and every operation that gives a usable item. Vanilla Expanded Framework's spreading comp, read
from a decompile kept locally and summarised in our own words (the Vanilla Expanded team's work). Ushanka's Biological Warfare's
pathogen classes, from its Defs. The game's own code through `query-code.py`. D'thorga Medical's code and records as of commit
63047d10. The World Health Organization's analgesic ladder is named as the model for pain strength; no figure is taken from it.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (27 Nov 2026):** slice 1, sharper dosing, is built in D'thorga Medical 0.33.0 ([as built](#as-built-medical-0330)), and
slice 2, who is covered, in 0.34.0 with Framework 0.351.0 ([as built](#as-built-medical-0340)) (rows 691 to
695). Slice 5 is done: the request to Search and Rescue's author was checked against its newest source and handed to the owner
([as done](#done-the-request-to-search-and-rescues-author)). Slice 3, prevention of our own, is built in 0.35.0 ([as built](#as-built-medical-0350)).
Slice 4 waits, on the owner's "1, 2, 3, and 5, step-wise if necessary"; slice 4, diseases
that spread, waits. The owner answered all eleven question cards on 27 Nov 2026
([the answers](#the-owners-answers-27-nov-2026-by-card-with-every-option-offered)).

## Vaccines and prevention for healthy pawns: design (7 Nov 2026)

A design record for D'thorga Medical. **Nothing is built.** The owner asked for it on 7 November 2026
("design record now"); building waits for the owner's go.

How injuries and care works now: [systems/medical-injuries-and-care.md](../systems/medical-injuries-and-care.md); this record keeps its history.

**Proposal 1 was taken into [care needs](../archive/medical-care-needs.md) on 26 Nov 2026**, as its "prevention in an outbreak" need, and built
there in D'thorga Medical 0.28.0; proposals 2 to 4 stay here, designed and not built. One finding from that
build corrects this record: Biological Warfare's vaccines and antiserums name the game's own plague, flu, malaria and sleeping
sickness (its Defs as patched, read 26 Nov 2026), not separate diseases as the first bullet below says.

### Read this first

- **What exists already** (read from the game's Defs and the owner's mods, 7 Nov 2026):
  - **The game's penoxycyline** makes a pawn immune to new **malaria, sleeping sickness and plague** for about five days (its condition
    falls 0.18 a day); players schedule it through drug policies. It does nothing for flu, gut worms, muscle parasites or mechanites, and
    nothing for someone already infected.
  - **Ushanka's Biological Warfare** (in the owner's list) has **vaccines for its own weaponised diseases** (its flu, malaria, plague,
    sleeping sickness and others, separate Defs from the game's): drug-lab items that give an 8-day immunity condition, each behind its
    own research. They do not touch the game's own diseases.
  - **D'thorga Medical's dosing part** already gives existing drugs by their effect, and gives drugs that help fight a disease already
    caught. It does nothing for a healthy pawn.
- **Existing effects first** (owner's rule): before anything new, doctors could give the drugs above to healthy pawns at the right time.
- Every figure here is a proposal, not tuned, and none is medical advice.

### Proposals (agent ideas)

| # | Proposal | What it adds | Uses |
| --- | --- | --- | --- |
| 1 | **Doctors give prevention drugs by themselves** | When a disease that a drug in stock prevents is around (an outbreak on the map, or the season's), doctors give that drug to healthy colonists whose prevention has run out, as the dosing part does for pain | Penoxycyline, Biological Warfare's vaccines, any mod's drug whose condition carries the game's `makeImmuneTo`; found by effect, never by name |
| 2 | **A head start, not immunity, for the game's other diseases** | A "primed immunity" condition from a vaccine of our own: when the disease strikes, immunity starts part-way up instead of at zero, so the patient usually wins the race | The game's immunity records; a hook when a disease is added |
| 3 | **Hygiene that prevents** | Clean water and washing lower the chance of gut worms and food poisoning | Dubs Bad Hygiene's water quality and hygiene need, where active; nothing without it |
| 4 | **Masks against airborne disease** | A worn mask lowers the chance of catching flu or plague from a sick colonist | Masks that already exist (the game's and Combat Extended's), found by their toxic environment resistance or gas mask tag |

### Proposal 1 in more detail (the cheapest, and all existing effects)

- **Who:** colonists (and, by setting, prisoners and guests) who are healthy, awake, not already protected, and not set to "no
  medicine". **When:** a disease the drug prevents is on the map (a sick pawn) or a season brings it (the game's own disease incidents
  are seasonal and biome-bound). **What:** the drug in stock whose condition lists that disease in `makeImmuneTo`, from the doctor's
  inventory first. **Not:** a pawn whose drug policy forbids it, or one with an aversion, unless the dosing part's existing setting allows medical drugs.
- **Why it fits:** it is the dosing part's own index and job, aimed at a new need; one more line in the load report; no new items.
- **Limit:** it only reaches diseases a drug already prevents. Flu, worms, parasites and mechanites need proposal 2.

### Proposal 2 in more detail (our own effect, where nothing exists)

- **Primed immunity:** a long-lasting condition (a season or a year, authored) from a vaccine item made at a drug lab, one item per
  disease group, or one broad vaccine as a simplification. When the matching disease is added, its immunity record starts at a share
  (for example a third) instead of zero.
- **Why not plain immunity:** a head start keeps the game's race, so a weak or old pawn can still lose, which plays better and is
  closer to how vaccines reduce rather than abolish risk (agent judgement, unsourced).
- **What it needs to check when built:** how the 1.7 immunity handler creates a record when a disease is added, and whether a hook
  there needs Harmony (the dosing part has one patch already; the rule is postfix, recorded reason).

### Open questions for the owner

| Question | Agent lean |
| --- | --- |
| Start with proposal 1 only? | Yes: it needs no new items and reuses penoxycyline and Biological Warfare's vaccines |
| Our own vaccines (proposal 2): one broad item, or one per disease group? | One per group (flu, worms and parasites, mechanites), behind one research |
| Should mechanites, which are not germs, be preventable at all? | No: they are machines; leave them to treatment |
| Hygiene and masks (3 and 4): this round or later? | Later, after 1 and 2 are tested |

### Sources

The game's Defs (Core `Drugs/Penoxycyline.xml`, read 7 Nov 2026) and Biological Warfare's Defs (its `CombatDiseases` folder, 1.6), read
locally; no outside figures are used.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X6: who has had what, and when the next is due, read from the patient's chart.

# Doctors replace missing body parts (1 Dec 2026)

**Status (3 Dec 2026):** built in D'thorga Medical 0.40.0, its button on every patient from 0.44.0, the
grade set fitted first from 0.45.0.

## Where it came from

On 1 Dec 2026 the owner asked: "I thought we implemented a feature that prosthetics and the like would have their surgeries
auto-assigned?" Nothing did. Triage queued only operations that **remove** a condition (a recipe's `removesHediff`, or our
`PhobosTriageExtension`), and fitting a part **adds** one, so no level of "how far the doctors may go", "any repair" included,
ever queued a part. The long-term care need for a missing part (Medical 0.31.0) regrows one with a serum, and skips a part a
prosthetic already replaces. The owner asked for cards, and answered all four the same day.

## The owner's cards (1 Dec 2026), with every option offered

The chosen option is first and marked.

### 1. Which part the doctors pick from stock

- **Chosen: a minimum grade you set.** A setting for the lowest grade to use (prosthetic, bionic, archotech). Nothing below it gets
  queued.
- Best, rare held back (the agent's lean): the best part in stock for that slot, but very rare or very valuable parts (archotech and
  the like) never used without being asked, by Triage's existing rare cut-off.
- Best in stock: always the best part in stock for that slot, archotech included.
- Cheapest that works: the cheapest part that gives the limb back (a peg leg before a bionic leg), saving the good parts.

### 2. Which body parts are replaced without being asked

- **Chosen: missing parts only** (the agent's lean). Only a part that is actually gone; nobody loses a part they still have.
- Missing and ruined parts: also a natural part still there but scarred nearly useless (a blind eye, a crushed hand), removed to
  replace it.
- Also upgrades: also swap healthy natural parts for better artificial ones when stock allows.

### 3. How beliefs count

- **Chosen, in the owner's words: "Patient's beliefs toggled behind a setting, skipping those who object by default."**
- Patient's beliefs (the agent's lean): skip anyone whose own beliefs object (body purist and similar).
- Patient's and colony's: also skip when the colony's main ideology objects, even if the patient wouldn't mind.
- Ignore ideology: install regardless.

### 4. Who gets it, and the default

- **Chosen: own switch, off** (the agent's lean). A separate on/off per group in settings (colonists, slaves, prisoners), plus a
  per-person button. Off for everyone.
- Own switch, colonists on: the same, but colonists start on.
- A Triage level: a new step on the existing ladder ("any repair and missing parts"); one control, but parts only with every other
  repair allowed.

### 5. Which of the parts good enough (3 Dec 2026)

Asked on the Decisions page: "of the parts at or above the lowest grade you set, which should the doctors fit?"

- **First answer: the best in stock.** Fits the best part you have, so the minimum only stops anything worse.
- The cheapest that qualifies (the agent's lean, as 0.40.0 built it).
- The best, rare held back: parts worth more than Triage's rare cut-off (300 silver) wait for an order.

The same day the owner took it back: **"Oh wait, it should be according to the setting made by the player."** Offered a second setting
(best or cheapest), the grade set as the only grade fitted, or the first answer as it stood, they pointed out that a setting already
exists. So the last card took their own setting as its example, "bionic or better", with a bionic leg and an archotech leg in stock:

- **Chosen: the bionic leg, as I set.** The grade set comes first; with none of it in stock, a better one, as "or better" says.
- The archotech leg: the best in stock, always.
- Bionic only, never archotech: with no bionic leg they wait, and the setting loses its "or better".

## The four questions

- **What it lets the player do:** have the doctors fit replacement parts from stock after a fight, without opening every health tab,
  at a grade the player trusts them with.
- **What it stops them doing:** nothing new; parts below the grade, and artificial parts for someone whose beliefs object, still
  wait for the player's own order, and the player's own bills are never touched.
- **How it changes the way they play:** a colony that keeps a few prosthetics in stock gets its wounded back on their feet without
  being asked; the best parts stay in stock for the player to place.
- **What outside notices:** the game's own surgery runs, so everything it records happens as for a player's bill: the surgeon's
  history event (transhumanist colonists' approval, a body purist's dismay where the setting is off), the tale, a violation on another
  faction's guest (only where Triage's violation setting allows it). A message names the part and the operation. The patient's
  beliefs are read before anything is queued.

## The risk, graded

**Moderate** (the agent's grade, for the owner to confirm): a failed operation spends the part and can hurt the patient, within the
death chance the player already allows Triage (5% by default); the player sees each bill before a doctor takes it, and a message
says when one is queued. **Off by default all the same, by the owner's card.**

## As built (Medical 0.40.0)

- **Found by what an operation does, never by name** (`PartIndex`): every recipe whose worker is the game's
  `Recipe_InstallArtificialBodyPart` or a subclass of it (Medical System Expansion 2's `Recipe_InstallArtificialBodyPartWithChildren`
  is one: every install recipe in the owner's game runs through it) with an added part, or the game's `Recipe_InstallNaturalBodyPart`,
  indexed by the body parts it fits. A recipe with `neverAutoQueue` in our extension is left out, as for every Triage operation.
- **Only the part that is gone**: the game marks only the topmost missing part, and only a recipe fitting that very part, from the
  game's own list of where it applies, is a candidate. A part under a fitted part is left alone. A bill already on the patient for
  that part or a part above it (an arm where the hand is gone), the player's or ours, stops a second one.
- **Only what the health tab would offer this body**: the recipe must be in the patient's race's recipes, so a human's bionic leg is
  never queued for a dog.
- **The grade** is the part's own efficiency against a natural part (the game's `partEfficiency`; a natural part counts as 1), read
  against thresholds in the rules Def (authored, from the parts in the owner's game: a simple prosthetic arm 0.75, the game's
  bionics 1.25, its archotech parts 1.5; a peg leg 0.6 is makeshift). **Agent default: prosthetic.**
- **The grade set is fitted first** (0.45.0, the owner's card 5; `OperationChoiceRule`): the lowest grade at or above the one set that
  can be fitted now, so a better one only when none of the set grade is in stock or allowed. **Within a grade, the best part**, from the
  owner's first answer, then the most likely to succeed, then the cheapest (**agent choice**: it only matters where a mod has several
  parts of one grade). Until 0.45.0 it was the most likely to succeed, then the cheapest, whatever the grade. The part itself never counts
  as a "rare tool", so the rare-tool setting does not hold parts back: the grade governs them.
- **Beliefs** are read by effect (`PartBeliefs`): a belief that makes its holder unhappy while carrying artificial parts, through the
  game's "has a prosthetic" thoughts or any unhappy thought of the holder's under the game's body-modification issue (Vanilla Memes
  Expanded's "only biological" among them). Transhumanists' unhappiness without parts, and thoughts about other people's parts,
  do not count. Natural parts are never objected to.
- **Withdrawn** at the next pass (every 250 ticks) once the part is no longer missing (a regeneration serum grew it back), the
  person's switch is off, the grade setting rises above the part, or their beliefs now object. **Known limit:** a bill could still
  reach a doctor in the seconds between a part growing back and the next pass.
- **The per-person button shows on every patient** from 0.44.0 (the owner's answer of 3 Dec 2026, "Always, on every patient", over the
  agent's lean of only when a part is missing, as 0.40.0 built it), so someone can be set before they lose a part. Its icon is the game's own body-part item picture
  (`Things/Item/Health/HealthItem`), as on every prosthetic and bionic item; an icon of our own can join a night run.
- **Refusals** say why in the triage line, never as a message (a missing part is no emergency): "every part known for it is below the
  grade you allow" and "their beliefs forbid an artificial part" join Triage's reasons.

## What a next game would need

Nothing generic was made: what a body part is, how an operation fits one and how beliefs are read are RimWorld's own systems. The
grade rule (`PartGradeRule`, game-free) would serve any game that rates replacement parts by efficiency.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X5: the triage mark and the parts fitted as lines of the patient's chart.

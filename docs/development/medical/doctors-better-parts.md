# Doctors cure failing parts and upgrade healthy ones (30 Dec 2026)

**Status (30 Dec 2026):** built in D'thorga Medical 0.58.0: the four-step button, a grade for each group, cures, upgrades, the
number at once and the order of service; from 0.59.0 a cure or an upgrade also waits for a good enough doctor (a slider, 85%). Implants are a sketch with no go. Rows 3886 to 3891 wait for the owner.

## Where it came from

On 30 Dec 2026 the owner showed their colonist Aryn'dythyrn with a cataract on each eye and asked for the "medical watchdog"
(Triage) to cover conditions it does not, cataracts first, and for upgrades "taken care of automatically when it comes to bionics
and the like", behind a setting that is off, with layers: "one layer gets the best care, the next gets the next best".

**What the reading found** (observed in the code and the owner's save PG17, 30 Dec 2026):

- **Triage queues only an operation that removes a condition**, and since Medical 0.40.0 a part where one is missing. No operation
  removes a cataract: the game's cure is a new eye. So no level of "how far the doctors may go" ever acted on one.
- **The same gap holds for every lasting condition the game cures only with a new part.** In the save: 79 bad backs, 68 hearing
  losses, 64 asthmas, 50 frail, 47 cataracts, 27 blocked arteries, 11 dementias, 7 Alzheimer's.
- **Her two cataracts sat on artificial eyes.** That was a fault of our radiation part, mended on its own in Medical 0.57.5.
- "Also upgrades" was offered on 1 Dec 2026 and not chosen then
  ([Doctors replace missing body parts](../archive/triage-replacement-parts.md), card 2). This record takes it up.

## The owner's cards (30 Dec 2026), with every option offered

The chosen option is first and marked.

### 1. How it is switched

- **Chosen: one ladder** (the agent's lean). The replacement-parts button grows from off and on into four steps: off, missing
  parts, missing and failing parts, also upgrades. Each group gets a default step in settings, all off.
- Two buttons: the missing-parts button as it was, and a second for upgrades with steps of its own.
- Settings only: no button for the new steps, only a default for each group.

### 2. How the layers work

- **Chosen: a grade for each group, the top served first** (the agent's lean). Colonists, slaves, prisoners and guests each get
  their own part grade. Where two people want the same part from stock, the higher layer is served first. A person can be moved
  to another layer with their button.
- Order only, one grade: today's single grade for everyone; the layers only decide who is served first.
- Layers you name yourself: three care layers of the player's own, each with a grade, and each person put in one.

### 3. What counts as an upgrade (several could be chosen)

- **Chosen: healthy natural parts.** A healthy natural part is swapped for a better artificial one of the person's grade.
- **Chosen: worse artificial parts.** A part already fitted is swapped for a better one in stock; the old one comes out as an item.
- Not chosen: implants too (things added without replacing a part). Offered as a later slice with a list of which are allowed.

### 4. Which lasting conditions are cured with a new part

- **Chosen: anything a new part cures** (the agent's lean). Found by effect, never by name, old scars included.
- Only the crippling ones: only a condition that takes away half or more of a part or an ability.
- A list I tick: every such condition found in the game, a tick each, all off.

### 5. A better part than the person's grade

- **Chosen: better only for a missing part** (the agent's lean). A missing part still gets the better one, as chosen on 3 Dec
  2026. A cure or an upgrade never goes above the person's grade: they wait for the right part.
- Never above their grade: missing parts included, which would change the 3 Dec answer.
- Better one, always: with none of their grade in stock the next better part is fitted, even for an upgrade.

### 6. How many at once

- **Chosen: a number I set, 2 to start** (the agent's lean). A slider, 1 to 20. Missing parts and life-saving operations are
  never counted or held back.
- One at a time, with no setting.
- No limit.

### 7. The cataracts already on artificial eyes

- **Chosen: remove them on load** (the agent's lean). Built in Medical 0.57.5.
- Leave them for the doctors, who would spend two eyes from stock on them.

## The four questions

- **What it lets the player do:** have the doctors work through a large colony's cataracts, bad hearts and old scars, and fit
  better parts, from stock, without opening every health tab; and say which group gets which grade of part.
- **What it stops them doing:** nothing new. Nothing is fitted above a person's grade, nothing else fitted is ever taken out, and
  the player's own bills are never touched.
- **How it changes the way they play:** stock decides. A colony that buys or makes parts sees them fitted in order of standing,
  a few people at a time; the player sets the grades and the pace, then watches the stock rather than the health tabs.
- **What outside notices:** the game's own surgery runs, so all it records happens as for a player's bill: the surgeon's history
  event (transhumanists' approval), the tale, a violation on another faction's person where that setting allows it. A message
  names the person, the part and the operation. The patient's beliefs are read first. The part taken out lies on the floor as
  an item, as after any such operation.

## The risk, graded

**High** (the agent's grade, for the owner to confirm): an operation on a healthy person can fail, spending the part and hurting
them, within the chance of death the player already allows Triage (5% by default); and it puts people in bed. The player sees
each bill before a doctor takes it, and a message says when one is queued. **Off for everyone by default**, as the owner asked.

## As built (Medical 0.58.0)

**Owner choices** are the cards above. What follows are the agent's choices, for the owner to revise.

- **A failing part** is one still on the body with a lasting bad condition on that very part (`BetterParts.LastingCondition`):
  one the game calls chronic, an old scar, or any other bad condition that never clears and takes something away. **Never**: a
  ritual scar (Ideology's own), a drug dependency, an infection or anything else that heals or is fought off, or a condition a
  bill already on the person treats (a tumour with its removal queued).
- **Only that part is replaced**, never one above it: a scarred finger needs a finger in stock, not an arm.
- **The new part must work better than the one there now**, by the game's own figure for the part (`BetterPartRule`). A clouded
  eye works at half, so a prosthetic-grade eye cures it. A bad back leaves the spine itself whole, so only a spine better than
  natural cures it. A prosthetic never replaces a sound natural part.
- **Grades.** A failing part takes the best part in stock **at or below** the person's grade, so nobody waits with a cataract
  for a part that may never come. A sound part takes **only that very grade**, so nobody is operated on twice on the way up.
- **Nothing else fitted is taken out**: a part is left alone when an implant sits on it, or an artificial part or implant
  anywhere under it. The artificial part on that very part is the one replaced.
- **Missing parts come before every cure and upgrade**, whatever the layer: the pass that reads every patient queues them first,
  the top layer first. Cures and upgrades follow in a second look, the top layer first, failing parts before sound ones.
- **Stock is counted** (`PartStock`): what lies on the map unforbidden, less one for each part bill already on anybody, the
  player's included. One eye in stock gets one bill. This holds for missing parts too, from this version.
- **Nobody dying is cured or upgraded**, nor anybody held from surgery, under no care, or already waiting for such an operation.
  Everything the stock allows for one person is queued in one visit, so they go to bed once.
- **A person's layer** is their own group's unless their button says another's. The button shows only on someone whose parts
  are switched on.
- **Cheap to run**: nothing is looked at while everybody is on "never" or "where one is gone", or while no part is in stock. A
  look takes eight people a pass, and rests an hour in game when it has been through everybody (`PhobosTriageRulesDef`).
- **Withdrawn** at the next pass once the rule would no longer fit it: the condition gone, the step lowered, the grade changed,
  beliefs now against it, or something else since fitted there.
- **Older settings carry over**: a group that was on is at "where one is gone", and the one grade becomes every group's.

**Known limits:** a part that arrives while a look is half way through may go to someone further down the order than a person the
look has already passed; the next look puts no one right, since the part is then spoken for. A part a doctor is carrying is
not counted as stock, and its bill still is, so one part may be held back for a few minutes.

## Not built: implants (a sketch, no go)

Things added without replacing a part (a coagulator, a neurocalculator) are left out, by the owner's answer. There are hundreds
across the owner's mods and many have drawbacks, so a slice for them would need a list the player ticks, by item, and a plan of
its own. **The shape is now built once**, for neural stacks (a mark, a tick for each group, a number at once), and a page to hold every such
order is sketched beside it: [care that runs itself](stacks-and-standing-care.md#one-care-sheet-for-the-whole-colony-sv-s26-the-agents-lean).

## What a next game would need

Nothing generic was made: body parts, operations and beliefs are RimWorld's own. `BetterPartRule` is game-free, and would serve
any game that rates replacement parts by how well they work and serves people in layers.

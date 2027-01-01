# The dead brought back by standing order

**Status (1 Jan 2027):** the first two of its six pieces are built (`sv-s24.1`, `sv-s24.2`; D'thorga Medical 0.66.0), with Altered Carbon 2. Every row starts at
never, so nothing happens until the owner chooses it. What was built, and what it leaves out: [as built](#as-built-sv-s241-and-sv-s242-1-jan-2027). **Waits on:** the owner seeing one death
through in play, for pieces 3 to 6. Rows SV167 to SV183 take the place of the sketch SV149 to SV154, SV158 and SV28.

**Marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise, which is every row not marked
otherwise; **[C]** read in the game's code, ours or Altered Carbon 2's, 30 Dec 2026 to 1 Jan 2027.

## In one line

Somebody of a chosen group dies, and the colony does the rest: a doctor takes their stack out with care, a body is found, the operation is
done, and they get their own life back.

**Where it came from** [O], 1 Jan 2027: "I didn't know about bringing back the dead, actually ^ ^ We can turn that into a design guide,
yes. We might need to rename Care into Healthcare alongside it." **The aim it serves** [O], 30 Dec 2026: "to reduce the burden on a player
for managing 60+ colonists."

## The owner's answers (1 Jan 2027)

| Card | Chosen [O] | Not chosen |
| --- | --- | --- |
| How far should "Healthcare" go | **Healthcare everywhere**: the bar, the page and the menus, with "Health" where the bar is crowded. Hidden and saved names stay | Only the button and the title · Keep Care |
| May a doctor take the stack out carefully, leaving the head on | **Yes, by a good doctor**: a fresh body can then be mended, and they wake as themselves | Yes, but slower and dearer · No, new bodies only |
| Which bodies may doctors use unasked | **Also mend fallen strangers**: any empty sleeve, best match first, a number kept ready, and a raider's fresh body by standing order. Its own setting, off at first | Any empty sleeve I have (the agent's lean) · Only ones I marked |
| What do they feel about having died | **Mixed and strong**: their memories back, and one of dying; dread for some, wonder for others; those who love them overjoyed and shaken at once; dying again and again wears on them | Memories back, nothing more · As the mod has it |
| How much is built first (`sv-back-go`) | **Pieces 1 and 2, then look** | Pieces 1 to 3 · All six · Piece 1 only · Not yet |
| After about three returns in a few years, may they ask not to be brought back (`sv-back-letgo`) | **They ask, and you decide**: a letter in their own words. Yes, and their answer becomes never. No, and they carry on with a heavier heart for a season | They decide · No, only the feelings |

## What the player does today, and what is lost [C]

- **Five orders for each death**: mark the body for its stack; order a sleeve; open the gestator; order the stack fitted; open the casket.
- **Two chores after it**: their work priorities and their bed are gone. The game clears both at death, and their mood's memories too.
- **The stack comes out by cutting the head off**, in two seconds. Altered Carbon's gestator can mend a dead body, and then refuses it for having
  no head. It also refuses a body with a stack still in it. So **nobody with a stack can have their own body mended today**: the
  sketch's first choice (SV151) could not have worked. The careful operation below is what makes it possible.
- **Machines can destroy a stack.** The necro-ripper of Implants Ripper did, and our own bone works did. Both are mended
  (D'thorga Patches 0.75.0, D'thorga Framework 0.1060.0, [row 37](../temporary-patches.md)).

**What the owner's save holds** (1 Jan 2027): 13 of their people with a stack, 44 with none; nine gestators, eight empty sleeves, 2,551
neutroamine and seven doctors at Medicine 13 or better. Of 31 filled stacks in store, one is the original of somebody of theirs, and three
are copies.

## Who comes back

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| SV167 | **A column on the Healthcare page, "Brought back"**: never, ask me, or yes. Every group starts at **never**. A person's own answer wins. Somebody whose beliefs despise it stays dead while beliefs are respected; the list of such beliefs is in XML | **Lets** a rule be set once for 60 people. **Stops** anybody being woken against their beliefs | None by itself |
| SV168 | **A note kept at death**, under the person's own number: their group and answers, work priorities, bed, mood's memories, and how and when they died. Dropped once they are back, or a year after | **Lets** a life be handed back whole. Without it, a name returns and the player does the rest | A short saved note for each death |
| SV174 | **Never two of one person.** Nobody is woken while they live, or while a cast ends by itself. A stranger's stack and a spare copy are never woken by a standing order. **If only a copy is left, a letter asks** | **Stops** a spare copy walking in to meet the first | None |

**Ask me** is a letter with two buttons, bring them back or let them rest. It waits; it is never answered for the player.

## The stack out, with care (stage 1)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| SV169 | **A new operation on a dead body: take the stack out with care.** A doctor of Medicine 8 or better, about an hour at the body, on a bed or where it lies. No dice: a good doctor does it, a poor one is not allowed. The head stays on | **Lets** their own body be mended. **Changes** what a good doctor does in the hour after a raid | Low: the stack comes out by Altered Carbon's own way |
| SV170 | **A promised body is kept.** It is not buried, burned, butchered, or put in a bone works or a necro-ripper. It is carried to cold storage where there is some. The mod's two-second cut stays the player's own quick order, and says that the body cannot be mended after it | **Stops** a tidy hauler ending somebody. **Noticed:** a colony short of a freezer finds out why it wants one | None |

**No doctor good enough?** After six hours, or when the body starts to rot past mending, the stack is taken the quick way and a new body is found.
The mind is never risked for the body.

## A body, best first (stage 2)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| SV171 | **Which body**, in this order: **1.** their own, mended; **2.** an empty sleeve that is ready, nearest in race, then sex, then age; **3.** a fallen stranger's body, mended (SV172); **4.** a new one grown. Never one their beliefs object to, never one with a neural receiver, which takes no stack [C] | **Changes** what a death costs: a day, or a season | Low |
| SV172 | **A fallen stranger's body, mended into a sleeve** [O]. Only an enemy or somebody of no side, as at the bone works (HM482), and only while the setting is on. **Their own stack is taken out first and kept**: this takes a body, never a mind | **Lets** a raid pay for the people it killed. **Noticed** by whoever sees it (HM483), and by a relative or friend who meets that face alive: the worst shock in this record | Heavy to standing, by the player's own choice |
| SV173 | **The operation**, which names its stack. The body must be empty when it is ordered and again as it starts: a mind already there would be killed [C]. It waits for the same chance of success as the other parts, 85% to start. A failure keeps the stack [C] | **Stops** the one mistake that kills somebody | High, held by those two checks |
| SV181 | **One list of promises.** A sleeve or a body is promised to one person at a time, and anything else that wants one asks the same list. The trial sleeve (`sv-s20`) is the next to ask | **Stops** two plans using one body | None |

### What each way costs [C]

| Way | Time | Neutroamine | What they notice |
| --- | --- | --- | --- |
| Their own body, fresh | About a day | 25, and more for missing parts and old wounds | Themselves in the mirror. Their bionics are still in |
| Their own body, rotting | Twice as long | Twice as much | The same |
| A ready sleeve | The operation only | None now: it was paid when it was grown | A new body: Altered Carbon's sleeve shock and feelings |
| A stranger's body, fresh | About a day | 25 and up | A new body, and whose it was |
| A new one grown | About 22 days | 264 | A new body, near their age |

The stack is safe while it waits, whichever it is. The Healthcare page names who waits, for which body, and how long.

**The decent way always stands**: their own body, or one grown. A stranger's body is quicker than growing one, and nothing else.

## They wake (stage 3)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| SV175 | **Their life handed back**: group and answers, work priorities, bed if it is free, and their mood's memories, each shorter by the time they were dead | **Stops** the two chores. **Noticed** by the player as nothing to do | None |
| SV176 | **What they feel about having died** [O]: two memories at once, one of dread and one of wonder. Traits, beliefs and the way they died say how strong each is. Dying in bed is not dying in a fire. Both fade; neither is always bad | **Changes** who you send to the front next | Mood both ways |
| SV177 | **What the others feel** [O]: whoever loved them is overjoyed and shaken at once. Grief for them ends the day they are seen awake, and not before. Those who saw them die feel it most | **Noticed** by the whole colony, for a season | Mood both ways |
| SV178 | **Dying again and again wears on them** [O]: each return within a few years makes the dread stronger and the wonder weaker. After about the third, **they ask not to be brought back, and you decide** [O]: yes, and their answer becomes never; no, and their heart is heavier for a season | **Stops** one brave soldier being spent for ever | None that the player cannot see coming |

| What tips it | Towards wonder | Towards dread |
| --- | --- | --- |
| Traits | Iron-willed, Sanguine, Altered Carbon's own Sleever | Nervous, Volatile, Pessimist |
| Beliefs | Those that prize a new body or a stack | Those that only put up with it |
| How they died | In their sleep, of age, quickly | Fire, long illness, alone |
| Who was there when they woke | Somebody who loves them | Nobody |

**Measured, not rolled**: each of these is something that is so, and the memory's own text says which counted.

## Bodies kept ready

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| SV179 | **A number of empty sleeves to hold**: none, 1, 2, 3 or 5. When one is used, a gestator that is allowed grows the next, to a design the player saved in the mod. It starts at none | **Lets** a big colony set a number and forget it. **Changes** neutroamine from a store into a season's plan | 264 neutroamine for each |
| SV180 | **"The doctors may use it"**, a switch on each gestator, off at first | **Stops** ours touching what the player is growing by hand | None |

## Triage knows about stacks (SV182, once SV28)

Of two people dying at once, **the one with no stack is treated first**, for the other can come back. It counts only where that person's own answer is
yes, a body is ready, and their beliefs allow it. Otherwise nothing changes. The Healthcare page says when this decided an order.

## What the player hears (SV183)

- **One message as it starts**: "Maria's stack is safe. Her body will be mended in a day."
- **A letter when they wake**, with what they feel in it.
- **A line on the page while somebody waits**, with the reason: no doctor good enough, no body, no neutroamine, no power.
- **Nothing else.** After a raid that killed six, one letter names six.

## The screen's seven lines

1. **Named parts**: the column is **Brought back**; the list below it is **Coming back**. 2. **Colour never alone**: yes, ask me and never are words. 3. **Figures**
carry their unit: "in 19 hours", "short of 40 neutroamine". 4. **The answer shows at once**: choosing yes says "Slaves who die with a stack are
brought back. 3 of 9 have one." 5. **One name**: a stack, a sleeve and "brought back" are called that in every letter too. 6. **Keys**: those of the page. 7. **Empty**:
"Nobody is coming back. People need a neural stack before they die: see the column beside this one."

## The pieces

| Piece | What | Worth | Needs |
| --- | --- | --- | --- |
| `sv-s24.1` | Who comes back, the note, the careful operation, the body kept safe (SV167 to SV170) | **Their own body can be mended for the first time**, even with the rest done by hand | Nothing |
| `sv-s24.2` | A body found, the operation, one list of promises, never two, their life handed back, what the player hears (SV171, SV173 to SV175, SV181, SV183) | **The whole of it for a player**: dead on Monday, at work on Wednesday | `.1`, `sv-s2.3` |
| `sv-s24.3` | What they and the others feel (SV176 to SV178) | Death still means something | `.2` |
| `sv-s24.4` | Bodies kept ready, and the gestator's switch (SV179, SV180) | A battle's dead back in days, not a season | `.2` |
| `sv-s24.5` | A fallen stranger's body (SV172) | The grim short way | `.2` |
| `sv-s24.6` | Triage knows about stacks (SV182) | The right one saved first | `.2` |

**The agent's lean**: build `.1` and `.2` together, then see one death through in play before the rest. `.3` should follow soon after them, since without it a
death costs only a day.

## The four questions, the risk and the settings

- **Lets** a colony of 60 keep its people through a bad raid. **Stops** five orders and two chores for each death. **Changes** what is worth
  guarding: the body, the freezer, the doctor and the neutroamine. **Noticed outside** by a stranger's kin, and by the paper once it can tell a return from an
  obituary (SV56).
- **Risk: high** [A]. An operation puts one person's mind in a body, and a wrong body is a death. **Off for everyone by default.**
- **Settings**: **Fallen strangers may be mended into sleeves**, off [O]; **The dead remember dying**, on, for those who want the memories back and nothing more. The answers
  themselves live on the Healthcare page.
- **Picture budget: nothing.** No picture is new; the operation, the column and the letters use what is there.
- **Honest about it** [A]: a fresh body makes death cheap, a day and 25 neutroamine. What keeps it dear is that they need a stack beforehand, a doctor, a
  gestator with power, and somebody to reach the body in time. **Those lost in fire, in the sea or far away are still lost**, unless their stack is found.

## Checked against the other designs

| Record | What it says | What this changes there |
| --- | --- | --- |
| [Stacks and standing care](stacks-and-standing-care.md) | The sketch `sv-s24` (SV149 to SV154, SV158, SV28); casting bodies (SV155 to SV157) | The sketch is a pointer to here. `sv-s25` takes a share of SV179's ready sleeves, so it now needs `sv-s24.4` |
| [Healthcare, once the care sheet](care-sheet.md) | A new order becomes a column (SV166); "waits for a body" was foreseen | A column, and a second list. The rename is its piece `sv-s26.7`. **A dead person has no row there today**: `.1` gives them one while they are coming back |
| [Altered Carbon plans](../other-mods/altered-carbon-plans.md) | Who is this person (SV84 to SV93): living, kept or gone. **SV99: triage counts a sleeve in bed as a guest.** Backup by link (SV125, SV127, SV128). The beacon (`sv-s6`) | `.2` needs SV85's mind that carries its number, and **SV99's "an empty sleeve is not a patient" is built in `.2` if it is not there yet**. SV127's thought for lost days and SV176's for dying stand side by side: one is for a copy, the other for a death. A stack a beacon brings home joins the list by itself. Card `sv2-kept-letters` stands: pen pals hear nothing until they wake |
| [The trial sleeve](../other-mods/altered-carbon-plans.md#asking-a-mind-and-the-trial-sleeve-sv-s19-and-sv-s20) (`sv-s20`) | Uses an empty sleeve | Asks SV181's list first, whichever is built second |
| [D'thorga Genomes](genomes.md) | GN42: a sleeve from one's own file | Comes between SV171's 1 and 2 once it exists: their own face, 22 days |
| [The bone works](../machines-and-chemistry/works-grim-side.md) | HM481 to HM484: what a bill may take, and who saw | A bill passes over a promised body. SV172 is the second user of who-saw-it, so that code moves to D'thorga Framework's core then |
| [Doctors cure and upgrade](doctors-better-parts.md) | A number of operations at once, 85% | The same slider for the chance; its own number at once, 2 |
| [Her dead come home](../boats-and-submarines/strategic-submarine-loss.md) (LS29, SV46) | A lost crew's stacks | No change: raised, they are on a map of ours and the order applies |
| [Gizmo crowding](../screens-and-first-steps/gizmo-crowding.md) | Fewer buttons | One switch on a gestator, no button on people: a person's answer joins the one Healthcare button (`sv-s26.5`) |
| Implants Ripper ([row 37](../temporary-patches.md)) | The necro-ripper takes a stack out whole | A promised body answers no to its "is this worth ripping" |

## As built (sv-s24.1 and sv-s24.2, 1 Jan 2027)

D'thorga Medical 0.66.0, in `src/PhobosMedical/BroughtBack/`. Choices not in the rows above are the agent's [A].

| Part | How it works |
| --- | --- |
| **One question for every body** (SV170, SV181) | `PromisedBodies.For`, in D'thorga Framework, says for whom a body is kept. It is asked by graves and every other casket, by every bill, by the bone works' own order, by the necro-ripper, by haulers and by the alert for the unburied. A machine of another mod that uses bodies without a bill would not ask |
| **A body is kept cold** | It goes to the nearest storage that takes dead bodies and is at freezing or below. With none, it lies where it fell |
| **The careful operation** (SV169) | 2,500 ticks at the body, an hour, at the doctor's own speed. By the standing order, or by a right-click with a good doctor |
| **No good doctor** | After six hours the stack is taken out the quick way, so that they aren't lost; then only another body will do |
| **The choice of a body** (SV171) | Their own body, mended; then an empty sleeve that is ready, by race, sex, age and xenotype; then a new one grown. Two operations at once at most |
| **Never two** (SV174) | Asked again at the moment of the operation: if somebody is in the sleeve by then, or they already live, it isn't done and the stack stays |
| **Given back** (SV175) | Work priorities, bed, and the memories that would not have faded by now |
| **An empty sleeve is no guest** (SV99) | `Patients.IsPlayersPerson` passes it over, so neither the Healthcare page nor triage counts it |

**Left out, on purpose:**

- **A death before this version has no note**, and neither does a stranger: both are brought back by hand, as before.
- **The note of somebody you don't bring back lasts a year** in game, then it is dropped. Whoever is on their way keeps theirs for as long as it takes.
- **Nothing is said of how it felt** to die: that is `sv-s24.3`.
- **Another mod's cloning or resurrection** is not used. Somebody who comes back by it leaves the list by themselves.

## Not known yet

- How long a mended person lies ill, as nobody in the owner's game has been mended yet.
- What the mod's own update, which is coming, changes in the gestator: read it again before building.

## What a next game would need

Who comes back, which body suits best, one promise for one body, and what is handed back are plain rules about people and things, written with no
game in them. A game supplies its deaths, its bodies and its surgery.

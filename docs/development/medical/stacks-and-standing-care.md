# Neural stacks fitted by the doctors, and care that runs itself (30 Dec 2026)

**Status (30 Dec 2026):** `sv-s23` is built in D'thorga Medical 0.59.0: the doctors fit empty neural stacks from Altered Carbon 2 in the
living people of the groups the player ticks. Medical 0.60.0 lets one care button set many people.
[The care sheet](care-sheet.md) (`sv-s26`) is planned in its own record. **Two sketches, none with a go:** the
dead brought back by standing order (`sv-s24`), and casting bodies (`sv-s25`). **Waits on:** the card `sv-staying-parts`. Rows 3931 to 3937 and 3950 to 3953 wait for the owner.

**Marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal, for the owner to revise; **[C]** read in the code or Defs
of ours or of the other mod on 30 Dec 2026. The rows follow [the Altered Carbon 2 plans](../other-mods/altered-carbon-plans.md) (SV138).

## Where it came from

The owner, 30 Dec 2026 [O]: "In addition to the medical watchdog we just made some further modifications towards, I want a third-party
tie-in with Altered Carbon 2, where we have automated neural stack surgeries for chosen pawn groups, like say, colonists only but not
prisoners nor guests, but perhaps an exception for slaves too."

**The aim behind it** [O]: "My aim with these solutions is to reduce the burden on a player for managing 60+ colonists." Everything
below is weighed against that.

**What the owner's save held** (PG17, read that day): 67 of their people on the map, 15 with a stack, 2 with a neural receiver and 50
with neither, beside 79 empty stacks in stock.

## The owner's cards, with every option offered

| Card | Chosen [O] | Not chosen |
| --- | --- | --- |
| Which operations | **Fit empty stacks in the living**, "though I do wish to explore the other two options, especially if we can find something workable in a genericized manner for a large economy" | That, then resleeve the dead later · That, and fit receivers too. **Both are the sketches below** |
| Who | **By group, plus a button** on each person | By group only · A fifth step on the parts button |
| Which stack | **Ordinary only**; an archotech stack stays the owner's own order | A choice for each group · The best in stock |
| How many at once | **A number of its own, 2 to start** | Share the number for cures and upgrades · No limit |

## Built: empty stacks for the living (`sv-s23`, Medical 0.59.0)

| Row | What | How [A] unless marked |
| --- | --- | --- |
| SV139 | **Four ticks, one for each group**, all off [O] | Colonists, slaves, prisoners, guests, in Triage's settings. Somebody staying for a quest counts as a guest, though the game puts them in the colony: they leave with the stack |
| SV140 | **A button on each person** [O], yes or no | It overrides the group either way, never beliefs or medical care. Shown only on someone who could be given one, so it goes once they have a stack: the question is then answered, and a greyed one would be one more button on each of sixty people for ever |
| SV141 | **Served in order** | Colonists, slaves, prisoners, guests; within a group, those whose beliefs ask for a stack first |
| SV142 | **A number at once** [O], 2 to start, 1 to 20 | Counted apart from cures and upgrades |
| SV143 | **Who is left out** | Anyone with a stack or a receiver, a body that takes none, an empty sleeve, someone dying, hurt, held from surgery or allowed no medicine, a body whose race lists no such operation, and, while beliefs are respected, a body purist or anyone whose beliefs despise stacks |
| SV144 | **The player's own order goes first** | Any bill of theirs on the neck keeps ours away, and withdraws ours if it comes later. So a body meant for a receiver is never shut out by a stack |

**The one danger, and how it is kept out** [C]. Altered Carbon 2 fits both kinds of stack with the same code, a class and its subclass.
An empty stack is harmless; a stack that holds a mind **kills the mind of a living person it is fitted in**. So nothing is guessed from
the worker: only the recipe marked in XML (`PhobosStackOperationExtension`) is ever queued, and only `AC_InstallEmptyNeuralStack` is
marked. **An empty sleeve is refused twice**: by the mod's own patch on `RecipeDef.AvailableOnNow`, which reads its list of sleeves, and
by our own test (`EmptyBodies.IsEmpty`), which reads the mark on the body. The mod's `CanImplantStackTo` alone would let one through.

**A good surgeon or none** [O]. The game gives this operation no chance of death, so Triage's limit on that never holds it back; the
harm is a wound to the neck when it fails. So the doctors want an 85% chance of success before the bed and the medicine are counted
(about Medicine 9), and the bill asks for the Medicine level of a doctor who has it. Level is a stand-in: a skilled doctor with a ruined
eye can pass it. **The figure is the player's** [O], by card on 30 Dec 2026: "A slider in Triage's settings, for all three", so cures
and upgrades wait for a good doctor too. Not chosen: the same 85% with no slider (the agent's lean) · stacks only · no floor. The level
is worked out afresh at every look, so it follows the slider and the doctors as they are. **A doctor waiting for such an operation does
not count as one**, or two good doctors would each lie in bed waiting for the other.

**Medicine by the person's own care** [C]. The game's list of missing goods asks for any medicine at all. We ask for enough that this
person's care allows, so a slave kept to herbs is not given a bill nobody could do. **A bill sends its patient to bed whether or not it can be
done**, so one of ours is taken back when the stack, the medicine or the good doctor is gone, and ordered again once they are back.
Cures and upgrades follow the same rule (`Services/TriagePlanner.Elective.cs`).

**Where it lives:** `Triage/Rules/StackRule.cs` (who, and in what order), `Services/StackOperations.cs` (which operations),
`Services/TriagePlanner.Stacks.cs` (the look), and `Mods/AlteredCarbon` (the mark, loaded only beside the mod). Stock is counted by the
same `PartStock` as body parts, so one stack is promised to one person, the player's own bills included.

**Cheap to run:** with every group and button off, a look finds nobody and rests an hour in game. Without the mod, no look is made.

**Known limits:** a bill already queued stays when the number at once is lowered; the number holds back only new ones. A failed
operation normally leaves the stack where it was laid, since the mod uses it up only on success; an ordinary part is always lost
(read in the code). Somebody lent by a client state counts as a guest
from Medical 0.60.0, as a quest's guest does.

### The four questions

- **What it lets the player do:** have a whole colony's minds kept, from stock, without opening fifty health tabs.
- **What it stops them doing:** nothing. Every operation shows in the list before a doctor takes it, and can be taken off there; the
  button keeps it off.
- **How it changes the way they play:** a stock of empty stacks becomes a promise about who can come back. They choose who that covers,
  and how many people may be in bed for it.
- **What outside notices** [C]: the operation is the mod's own, so what it records happens as for a player's order: beliefs about stacks
  are felt, and a guest's faction thinks a little better of the colony (5 goodwill).

### The risk, graded

**High** [A]: an operation on somebody healthy can fail, and it puts them in bed. What holds it back is the
chance of success it asks for (85% to start), and that nobody hurt is operated on. **Off for everyone by default.**

### Checked against what comes later

- **Who is this person (`sv-s2`)** reads whom a stack holds. An empty stack takes the person it is fitted in, by the mod's own code, so
  nothing here is in its way, and more people will have a stack on the day it is built.
- **The stack beacon (`sv-s6`) and backup by link (`sv-s7`)** gain from it: both serve people who have a stack.
- **Implants**, the sketch in [doctors cure and upgrade](doctors-better-parts.md#not-built-implants-a-sketch-no-go), would use the same
  shape: a mark, a group's tick, a number at once.

## The sketches

**No go for any of them.** Each is a shape to choose from, with what is honest about it. By card on 30 Dec 2026 the owner chose which
plan comes next: **the care sheet** [O]. Not chosen now: the dead brought back · casting bodies · none.

### One care sheet for the whole colony (`sv-s26`)

**Planned in full in a record of its own: [the care sheet](care-sheet.md)** (31 Dec 2026), which waits for the owner's go. The four ideas it
began from: a page in the game with groups down and standing orders across (SV145), groups of the player's own (SV146), who waits and for
what (SV147), and a number kept back for the player's own use (SV148). It comes first because the two sketches below need its page and list.

### The dead brought back by standing order (`sv-s24`)

**In one line:** someone of a chosen group dies, and the colony does the rest: the stack out, a sleeve found, the operation done.

What the mod asks of the player today [C], as read in its code on 30 Dec 2026. **Five orders for each death:** mark the body for its
stack to be taken; order a sleeve; open the gestator once it is grown; order the stack fitted, picking the sleeve; open the casket (not
needed with a bed). Carrying the stack to a cache and the sleeve to a casket or bed is done by itself. **Then two chores**: their work
priorities and their bed are lost. With 60 people and a bad raid, that is the burden.

| Row | Idea [A] |
| --- | --- |
| SV149 | **Who comes back**: a tick for each group, off, and a choice on each person that wins either way. Anyone whose beliefs despise it stays dead |
| SV150 | **Sleeves kept ready**: a number of empty ones to hold, grown to a design the player saved in the mod. This is stock like any other, so a large colony sets a number and forgets it |
| SV151 | **Which body, in this order**: their own corpse made good in the gestator, then a copy of their old body, then a ready sleeve nearest it in race, sex and age. A body from [D'thorga Genomes](genomes.md) (GN42) would be a fourth way. Never one their beliefs object to. When none suits, they wait and the list says so. **One sleeve is promised to one person.** A corpse whose stack was taken has no head, and the gestator refuses it [C], so the first way means taking no stack out |
| SV152 | **Only into an empty body**, checked when queued and again as the operation starts: the wrong body here is a death |
| SV153 | **Never two of one person**: nobody is woken from a stack while they live, and only somebody the colony chose to keep is woken: never a stranger's stack, never a spare copy in store |
| SV154 | **The bill is honest**: an ordinary sleeve takes about 22 days and 264 neutroamine by the mod's own figures [C], and the person wakes with its sleeve shock and feelings about a new body. A lost battle is still paid for, in time |
| SV158 | **They get their life back**: work priorities, bed and what they remember are noted at death and given back. The mod loses all three [C] |
| SV28 | **Triage knows about stacks**, moved here from `sv-s10`: with a stack and a body ready, somebody dying is tagged for their stack, and one with no stack is treated first. Changed by belief |

**Two dangers read in the code** [C]. A living person picked by mistake is killed with no question asked, so emptiness is tested when the
operation is queued and again as it starts. A plain surgery bill takes any mind from any cache, an enemy's too, so ours must name its stack.

**What to be candid about** [A]: this takes the weight out of a death. For some colonies that is the point; for others it is the story
gone. So it is off, and the group ticks matter more here than anywhere. **After** `sv-s2`, or each person brought back loses their radio
licence and letters. **Best after** `sv-s26`, which gives it a page and a list to stand in.

### Casting bodies (`sv-s25`)

**In one line:** receivers go into spare bodies, not into people.

**The agent's view is that fitting receivers in the living is not worth automating.** A neck takes a stack or a receiver, never both [C],
so each receiver is a person who cannot be brought back. For most of a large colony that is a poor trade, and a player who wants it for
one person can order it.

| Row | Idea [A] |
| --- | --- |
| SV155 | **A share of the ready sleeves become casting bodies**: a number of them get a receiver, so a mind in the matrix can take a body at once |
| SV156 | **A body for each task**: a strong one kept by the mine, a quick one by the gate, chosen when somebody casts |
| SV157 | **A person only by their button**, never by group |

It needs `sv-s24`'s ready sleeves first, and pays off once casts ride our links (`sv-s4`).

### For a large economy

**Nothing new is needed to make the stock** [A]. A bench bill set to "do until you have" already keeps a number of empty stacks, and
SV147's count says what that number should be. Our towns and merchants never stock them [O] (card `sv-their-goods`: no).

## What a next game would need

`StackRule` is game-free: who is wanted, who is left out, who goes first. The care sheet would be too, as groups by orders. The rest is
RimWorld's surgery and one author's items.

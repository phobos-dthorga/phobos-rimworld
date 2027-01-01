# Healthcare

**One page for what your doctors do without orders, for everybody at once**: who is operated on, who is given new parts, who is fitted
with a neural stack, who is brought back from the dead, who waits, and how many stacks you are short of. Part of D'thorga Medical. It was called Care, or the care sheet, before 0.65.0. [Back to Medical](medical.md).

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#medical), for Medical.
- **Clicking a cell changes nothing.** It opens that cell's answers below. Clicking an answer sets it, and **Undo** takes the last change back.
- **From your first change, this colony keeps its own answers.** The group settings on the Triage page are then for a new colony only; the
  limits there (chance of death, chance of success, how many at once) go on for every colony.
- **A person's own answer always wins** over the page. Set with the button on them, it stays until you choose **As their group**.
- **A new part or a stack goes home with somebody who is only staying a while.** They have a row of their own.
- **Who waits for a new body part is not counted yet.** The page says so, rather than that nobody waits.

## Opening it

- Press **Healthcare** on the bottom bar; it says **Health** where the bar is crowded. (Medical's settings, Triage: **Show the Healthcare
  button on the bottom bar**.)
- Or open a colonist's health tab, press the care button beside the medicine choice, and pick **Open Healthcare**.
- Or give it a key: the game's Options, Controls, **open healthcare**. It has none at first.

## Reading it

| Part | What it tells you |
| --- | --- |
| **The line at the top** | What needs you: how many of an item you are short of, and how many people wait for something only you can do |
| **The rows** | Who: groups of your own first, then colonists, people staying a while, slaves, prisoners and guests. **The higher row is served first** |
| **The columns** | What the doctors may do unasked: operations, new parts, the grade of part, and, with Altered Carbon 2, a neural stack and **brought back** |
| **Under a column's name** | How many wait, and how many of its item the doctors may still take from this map |
| **A dim cell** | It follows another row ("as colonists: to save life"), or does nothing now and says why |
| **The lower half** | Everybody who waits, and what for. **Click a line to select those people on the map** |

The list is in four parts:

- **Needs you**: nothing happens until you do something, such as finding medicine or a better doctor.
- **Goes on without you**: next in line, still healing, or the doctors are asleep.
- **Being seen to**: the operation is ordered.
- **Left out**: their beliefs, their medical care setting or an answer of their own says no.

**"Short of 24 neural stacks"** counts everybody who should have one and has none, less those in stock that no operation has claimed.

## A group of your own

**For your fighters, your doctors, or anyone who should be treated differently.** Colonists and slaves can be in one.

1. Press **New group**.
2. Press the people it should hold: those selected on the map, those drafted, everybody in one apparel policy or kept to one area, those who
   do Doctor work, or everyone.
3. Untick whoever does not belong, and press **Make it**.
4. Click a cell of its row, and give it an answer. **A cell you leave alone goes by the colonists' or the slaves' row.**

- **A new group is served first.** Click its name to serve it sooner or later, rename it, change its people or remove it.
- **A person is in one group at a time.** Joining another moves them.
- **Nobody joins by themselves**: a new colonist who puts on the same clothes is not added.
- **Somebody imprisoned or lent out goes by the other rows** until they are back, and is still in the group then. The row counts them as away.

## Bringing the dead back

**Needs Altered Carbon 2.** Somebody who dies with a neural stack in them can live again, and your people do all of it by themselves.

1. Click a cell in the column **Brought back** and choose **yes** or **ask me**. Every row starts at **never**.
2. Have ready: **a doctor with Medicine 8 or better**, a **sleeve gestator** with power and neutroamine, and a **sleeve casket or a medical bed**.
   **Freezing storage that takes dead bodies** keeps a body fit to be mended.
3. That is all. Once somebody dies, the list beside the column is called **Coming back**, with a line for each of the dead and what they wait for.
   **Click a line** to go to them or to change your mind.

- **Their own body comes first.** The doctor takes the stack out with care, in about an hour, and a gestator mends the body in about a day.
  They wake as themselves, with their bionics.
- **Altered Carbon's own Extract stack cuts the head off.** That body can't be mended after it. To do the careful way by hand, select a doctor and right-click the body.
- **No good doctor within six hours, or a body past mending?** The stack is taken the quick way, and they wake in an empty sleeve you have, or a new body is grown in
  about 22 days.
- **A body that is kept says so**, and for whom. Nobody buries it, butchers it, burns it or puts it in a bone works.
- **They get their life back**: work priorities, their bed if it is still free, and the memories that have not faded.
- **Beliefs count** while **Respect beliefs against artificial parts** is ticked in the Triage settings: somebody whose beliefs despise stacks or sleeves stays dead.
- **If their stack is lost and only a copy is left, a letter asks you.** A copy is never woken by itself.
- **Your people only**, prisoners and slaves among them if you say so. Somebody lost in fire, at sea or far away comes back only if their stack does.

## With the keyboard

With the mouse over the page, the **arrows** move between the cells, **Enter** steps into the answers and then sets one, and **Esc** steps
back and then closes the page. With the mouse elsewhere, the arrows move the map as ever.

<!-- guide covers: PhobosCare_*, window care-sheet at reading-it -->

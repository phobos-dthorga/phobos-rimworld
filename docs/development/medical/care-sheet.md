# The Healthcare page (once the care sheet): what the doctors do unasked

**Status (1 Jan 2027):** the sheet and groups of the player's own are built (`sv-s26.1` and `sv-s26.2`, D'thorga Medical 0.64.0), on the
owner's card of 31 Dec 2026: "The sheet and your own groups". Not built: parts that wait, some kept back, one Care button, medicine by group
(`sv-s26.3` to `sv-s26.6`). **Called Healthcare since Medical 0.65.0**
(`sv-s26.7`). **Waits on:** a go for those, and the owner's word on rows 4010 to 4018 and 4294. No question is open.

**Marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal, for the owner to revise, which is every row not marked
otherwise; **[C]** read in the game's code or ours on 30 Dec 2026. Three plans were written apart and judged against each other; this is the
best of them with the others' good parts put in.

## The owner's answers (31 Dec 2026)

Every option offered is listed; the one chosen is in bold.

| Question | Answer |
| --- | --- |
| The care sheet is planned: shall I build it, and how far in the first go? (`sv-care-go`) | **The sheet and your own groups** · The sheet only · All six slices · Not now |
| Should the bottom bar have a Care button from the start? (`sv-care-bar`) | **Yes, shown at first** · No, hidden at first |
| Who may be in a care group of your own? (`sv-care-who`) | Colonists only · **Colonists and slaves** · Anyone on the map |
| When you keep some parts back for yourself, does that also hold back a part for somebody who has lost one? (`sv-care-back`) | No, a lost part is always replaced · Yes, those are mine to give. In their own words: **"Make this a main menu setting."** So a setting in the mod's settings, not a rule: whether what is kept back also holds back a part for somebody who has lost one. It starts at no, the agent's lean. Built with `sv-s26.4` |
| Should each person's care buttons become one Care button? (`sv-care-one-button`) | **One Care button** · Keep them apart · None, health tab only. Built with `sv-s26.5` |
| Should people who are only staying with you be given cures and upgraded parts as guests, not as colonists? (`sv-staying-parts`) | As guests, for parts as well · **Missing parts as colonists, the rest as guests** · Leave it as it is |

## What was built differently from the plan

| Planned | Built, and why |
| --- | --- |
| A "best part" column | **Grade of part**, the words the settings already use |
| The table scrolls sideways past five columns | The columns narrow instead, and a long answer is cut with its whole text on hover. There are four today |
| `safeAnswer` in the Def | Left out. A saved number an order does not know counts as no answer, so the next in line decides |
| The staying row starts as today | It starts as the owner's answer: colonists' answer for a part that is gone, guests' for the rest. **One grade serves both**: guests' once guests are given cures, else colonists' |
| An icon on the bottom bar's button | None: the bar would show it in place of the word Care |
| A cell whose people differ | A group of both colonists and slaves with no answer set says "each as their own row" |
| A removed group's people | They keep its number, which is never given again, so Undo brings them all back |
| Nothing about the doctors' switch | With doctors' own operations switched off, the top line says that nothing here is done |

**A new part is not in the waiting list yet**, so those two columns show no figure and say that nobody has counted. That is `sv-s26.3`.

## The name (`sv-s26.7`, 1 Jan 2027)

The owner [O]: "We might need to rename Care into Healthcare alongside it." By card the same day: **Healthcare everywhere**. Not chosen: only the
button and the title · keep Care.

- **What players see** says Healthcare: the button, the page, the menus, the setting and the guide. **This record says "care sheet" where it was
  written before then**: the same page.
- **What a save or a mod can hold keeps its first name**: `PhobosCare_*`, the Defs, the setting's own key, this file and the guide's page.
- **A crowded bar says "Health"** [A]. Left alone, the game drops the vowels and says "Hlthcre" [C]. It has no field for a short name, so the button's own
  worker puts ours where the game keeps what it made.

## In one line

One page called **Care**. Choose a cell, press its answer on a large button, and see beside it who waits and what is short. **The doctors
and the page ask the same question, so they cannot disagree.**

**The aim** [O]: "to reduce the burden on a player for managing 60+ colonists." Today four kinds of standing order live in the settings
window, sixteen separate settings of them, with up to four buttons on every person. And nothing says how many stacks to make.

## The screen (SV159)

**[A page to try it on](https://claude.ai/artifact/EhC5saCCdyRwULfd6GzXhu)** (the owner's, private): it runs these rules on 67 invented people. Drawn here at 1200 by 700. The figures are samples.

```text
+--------------------------------------------------------------------------------------------+
| Care ?     [ New group ]   [ Undo: Slaves, new parts ]            Home, read at 14h    [X] |
| NEEDS YOU: short of 24 neural stacks. 1 person is dying and an ingredient is missing.      |
+--------------------+---------------+---------------+---------------+-----------------------+
| WHO                | OPERATIONS    | NEW PARTS     | BEST PART     | NEURAL STACK          |
| first served first | 1 waits       | 3 wait        |               | 36 wait, 12 free here |
+--------------------+---------------+---------------+---------------+-----------------------+
| * Fighters      14 | as colonists: | better ones   | bionic        | as colonists: yes     |
|                    | to save life  |               |               | 5 wait                |
| Your colonists  41 | to save life  | gone, failing | prosthetic    |[yes                  ]|
|                    | 1 waits       | 3 wait        |               |[31 wait              ]|
| Staying a while  2 | to save life  | where gone    | prosthetic    | no                    |
| Your slaves      6 | to save life  | never         | no new parts  | no                    |
| Your prisoners   4 | to save life  | never         | no new parts  | no                    |
| Guests           0 | never         | never         | no new parts  | no                    |
+--------------------+---------------+---------------+---------------+-----------------------+
| Neural stack, your colonists     | 31 WAIT, 2 are being seen to                            |
| [     no                       ] | [ 27  next in line, 2 at a time                       ] |
| [ (o) yes                      ] | [  3  must heal first                                 ] |
| Doctors fit an empty stack in    | [  1  no other doctor is skilled enough               ] |
| anyone here who has none.        | LEFT OUT                                                |
| Keep back for your own orders:   | [  2  their beliefs forbid it                         ] |
| [ 0 ] [ 1 ] [ 2 ] [ 5 ] [ 10 ]   | [  1  has an answer of their own                      ] |
+----------------------------------+---------------------------------------------------------+
| Arrows: move    Enter: choose    Esc: back                                                 |
+--------------------------------------------------------------------------------------------+
```

- **Rows are 44 pixels high and seven show; every button and list line is 36.** Past five columns the table scrolls sideways and the names stay.
- **It opens with no cell chosen.** The lower half is then one list for the whole colony: **Needs you** first, **Goes on without you** below.

| Input | What it does |
| --- | --- |
| Click a cell | Chooses it. **Changes nothing**, so a slip of the hand costs nothing |
| Click an answer | Sets it. **Undo** names the last change and takes it back |
| Click a line of the list | Selects those people and moves the view to the first. The page stays open |
| Click a row's name | Its people. A group of your own also has Change people, Rename, Sooner, Later and Remove |
| Arrows | Move between cells |
| Enter | Steps into the answers; pressed again, sets one |
| Esc | Steps back, then closes |
| Right-click a cell | The same answers beside the pointer. Never needed |

**It is a window, not a page of the bottom bar** [C]. While one of the bar's own pages is open the game hides people's buttons, and a click on
the map closes the page and drops the selection. So it is a window of our kit, opened by a button there, as the guide is. It must keep Enter
from closing it and the arrows from moving the map. The number keys are the game's speeds, so it uses none.

**Three ways in:** a Care button on the bottom bar, which a setting hides, "Open the care sheet" in the health tab's care menu, and a key,
unset at first.

**The seven lines every screen answers:** its parts are named; every cell is a word; a figure names its map and hour; making a group ends
with "Fighters: 14 people"; names are those the mod already uses; the keys are shown; an empty list says "Nobody waits. The doctors have nothing left to do here."

**Pictures:** no new one. The button takes an icon Medical already ships, so the graphics memory it adds is nothing.

## What a cell can say (SV160)

| What it shows | Means |
| --- | --- |
| **An answer** | Set here |
| **"as colonists: yes"**, dim | A group with no answer of its own, which follows their standing |
| **Greyed, with its reason** | "no new parts", "technique not known". It can be set all the same |
| **A second line** | "5 wait", "9 could improve", nothing, or "counting" |

- **Stock stands in the column's head, never in a cell**, since every row shares it.
- **No column for the game's own medicine level** [C]: its default reaches newcomers only, so a cell would mislead. It is a reason in the list instead.
- **No column** where the operation cannot exist in this game.
- **Words kept** from the mod as it is: your colonists, to save life, where one is gone or failing. **Words that are new:** Care, Staying a
  while, Needs you, Goes on without you, Left out, Keep back for your own orders, next in line, must heal first, has an answer of their own, short of.

**"Staying a while" (SV161)** is a new row for people who will go home: a quest's guest, or somebody a client state lends. Today they count as
colonists for operations and parts and as guests for stacks [C]. The row starts at the owner's answer above.

## Groups of the player's own (SV162)

**Making one takes three clicks and no typing.** Press **New group**. The lower half fills with large buttons made from what the game knows:
*Selected on the map (9)*, *Wears "Soldier" (23)*, *Drafted now (18)*, *Kept to "North" (11)*, *Doctors (6)*, *Everyone*. Press one, and its
people appear ticked, one wide line each. Press **Make it**. The group is named after the button pressed.

- **People are copied once.** Nobody joins later without being seen to.
- **One person, one group.** Joining another moves them, and the line says from where.
- **Who decides:** the person's own answer, then their group's cell, then their standing's.
- **Order:** a new group is served first; Sooner and Later move it.
- **Enslaved, imprisoned or lent:** the group sleeps for them and their standing answers. It wakes if they come back; the row says "1 away".
- **Dead or gone:** nothing to tidy. **A group removed:** its people follow their standing. A group's number is never used again.
- **The old "parts as for" answer** on a person still works, and is offered only to people who have one.

## Who waits, and for what (SV163)

**One judgement, asked by both.** Today the doctors' look tests and acts in one go and throws its reasons away [C]. Each is split into a
**look**, which only reads and gives the first thing in the way in the doctors' own order, and an act. The page uses the look.

| Order | The honest figure |
| --- | --- |
| Neural stack | **Short of** = everyone who waits, less those free to the doctors. Exact, since one item serves it. People still healing count: they will need one |
| Operations | From the doctors' last pass, which keeps only each person's **worst** condition [C], so "1 waits" and never a total |
| A missing part | By part of the body, since several items may fit |
| A better part | "9 could improve". A wish, **never** "short" |

**Three traps found in the code** [C], each of which would have made the page say something untrue:

- **At night** the doctors' check counts only people who are awake, and would say nobody is skilled enough. The page counts sleepers too, and
  says "the doctors are asleep or busy", under Goes on without you.
- **What was counted a moment ago is kept without its map**, so two maps would mix. It must remember which.
- **The skill needed is worked out by asking every doctor, for every patient.** The page asks once for each order, and again only for a
  patient who is a doctor.

**What it costs:** nothing while closed. Open, it reads one person at a time within the kit's 2 milliseconds a frame, afresh at most every
250 ticks, showing the last list meanwhile. **Not measured**; a timing section goes in from the start.

**A change acts at once.** Setting a cell ends both hourly rests and the round under way, which was gathered with the old answers [C].

## Keep some back (SV164)

**One number for each order**: 0, 1, 2, 5 or 10, of each kind of item, on each map.

`free to the doctors = on this map - our orders - the larger of (kept back, the player's own orders)`

- **At 0 it is today's sum** [C]. The player's own orders use what was kept back first.
- **It holds back** upgrades, cures and stacks, and a part that is gone only where a setting says so (the owner's answer above).
- Operations already ordered stay. Preventive doses keep the number they have.

## Saving, and the day it arrives (SV165)

**The settings rule until the player's first change on the sheet.** Then every cell is copied from them once, and this colony keeps its own.

- **Nothing changes that day, and nothing is written** until then. Setting up a new colony works as now.
- **A column added later has no saved cell**, so it reads its own setting until it is set.
- **The settings window then says** "This colony keeps its own care sheet. These are for a new one", with a button to it.
- **What is saved:** the cells by row and order (an order whose mod is gone is kept), the groups, their numbers, and what is kept back. Who is in
  which group is saved on the person, and nothing is written for somebody in none.
- **To mend first** [C]: a person's answer with a number the mod does not know is read as the **last** answer, which for parts is "better ones too". It
  must read as the group's.
- **The proof:** a test that gives every standing and every order the same answer before and after.

## How a new order becomes a column (SV166)

A Def and a small class, as care needs are, so another mod adds one with XML and a worker. The names are the agent's.

```csharp
public class PhobosCareOrderDef : Def            // defName is saved: never rename
{
    public Type workerClass = null!;
    public float order;                          // place from the left
    public List<string> answerKeys = new();      // saved by number: add at the end only
    public List<string> hintKeys = new();        // what each answer means
    public bool countsWaiting = true;            // false: no figure of who waits
}
public abstract class CareOrderWorker
{
    public PhobosCareOrderDef def = null!;
    public virtual bool Exists => true;                      // false: no column
    public abstract int StartFor(CareStanding standing);     // today's setting
    public virtual string? Barred(Func<PhobosCareOrderDef, int> answers) => null;   // greyed, with why
    public virtual PatientPreference? Person => null;        // a person's own answer
    public virtual CareLook Look(Pawn pawn, int answer, CareSource from) => default;   // reads only
    public virtual ThingDef? OneItem => null;                // set: "short of" is exact
    public virtual void Changed(Map map) { }                 // ends a rest
}
public enum CareStanding { Colonist, Staying, Slave, Prisoner, Guest }
public enum CareState { None, InHand, Waits, NeedsYou, LeftOut }   // .3 adds CouldImprove
public readonly record struct CareLook(CareState State, string? Why = null);

int answer = CareSheet.AnswerFor(pawn, order);   // the one question a worker asks
```

Each person's button asks the sheet for its default, so today's buttons and menus go on working. A fault in one order blanks its column and is
logged once. **All of it lives in Medical**, its only user, until a second mod needs it.

## The slices

| Slice | What | What it is worth |
| --- | --- | --- |
| `sv-s26.1`, built | **The sheet**: table, answers, undo, the ways in, saving; who waits for operations and stacks; the needs-you line | **Sixteen settings on one page**, and "how many stacks must I make?" at a glance |
| `sv-s26.2`, built | **Groups of your own**: the chooser and the serving order | **The most for 60 people** |
| `sv-s26.3` | **Parts that wait**: missing parts, and who could improve | Finds people waiting for a part nobody has, which goes unseen today |
| `sv-s26.4` | **Kept back**: a number for each order | The last one stays yours. Small |
| `sv-s26.5` | **One Care button** on a person in place of up to four, with "Move to a group" | Fewer buttons |
| `sv-s26.6` | **Medicine by group**: prevention, long-term care, their own pain relief | Costly drugs for the chosen |
| `sv-s26.7`, built | **The name**: Healthcare everywhere | The page is about more than care, once the dead come back |

`.3`, `.4` and `.6` need only `.1`; `.5` needs `.2`. In `.6` a cell is yes or no and starts as now; the colony-wide choice still says how.

**Files for `.1` and `.2`.** New, in `src/PhobosMedical/CareSheet/`: `Window_PhobosCare.cs`, `CareTable.cs`, `CareSheet.cs`,
`GameComponent_PhobosCareSheet.cs`, `CareSurvey.cs`, `CareOrders.cs`, `CareBoard.cs`, `CareChooser.cs` and three rule files in `Rules/`; with `CareOrders.xml`, a button and a key,
`Keyed/PhobosCare.xml` and `tools/Previews/CareScenes.cs`. Changed: `TriagePreferences.cs`, `TriageMod.cs`, `MedicalMod.cs`,
`HealthTabChoices.cs`, the `TriagePlanner` files, `PartStock.cs`, the Framework's `PatientPreferences.cs`, and in `config/`
`screen-previews.json` (Medical is not in it yet), `save-lists.json` and `setup-coverage.json`.

### The four questions, risk and setting

- **Lets** the player run care for everybody from one page. **Stops** nothing. **Changes** care from opening people one by one to rules set
  once. **Noticed outside:** nothing new, by choice, for the operations are the same.
- **Risk: low** [A]. It starts no new kind of operation, and what is off stays off.
- **New setting:** "Show the Care button on the bottom bar".

## Checked against the other designs

- **[Gizmo crowding](../screens-and-first-steps/gizmo-crowding.md)** gains from `.5`: up to four buttons on each person become one.
- **[The dead brought back](the-dead-brought-back.md)** (`sv-s24`, planned 1 Jan 2027) is a column, "Brought back", with a list below it of who is
  coming back. Implants would be another. Neither is built for here beforehand.
- **Who is this person (`sv-s2`)**: a group and an answer belong to the mind, so both move to a new body with it.
- **[Places that sleep](../world/places-that-sleep.md)**: a resting map's people are counted when it wakes, and the page says "resting" for it, never "nobody waits".

## Left out, and why

| Idea | Why not |
| --- | --- |
| "Nobody has come" for somebody dying | A disease between two tendings would raise it wrongly |
| A number kept back for each item | A long list to fill in |
| Guests' care for those staying, from the first day | It changes something on that day, and has its own card |
| Groups that follow an outfit by themselves | People would be moved without the player seeing |
| Orders in XML alone | Nothing needs it yet |

**Not checked:** any cost, though the reading and the words each have a timing section of their own; how often people in the owner's save have an answer of their own; the page at the owner's own screen scale; what
Medical Tab's table does beside it.

## What a next game would need

The table of groups by orders, the rule for who decides, and "short of" know nothing of RimWorld. A game supplies its orders, its standings and
its people. The rule file, `CareAnswerRule`, is written game-free for that.

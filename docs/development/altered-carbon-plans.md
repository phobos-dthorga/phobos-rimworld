# Altered Carbon 2: the plans for the owner's picks (28 Dec 2026)

**Status (28 Dec 2026):** nothing here is built. Planned, each waiting for its cards and the owner's go: `sv-s2`. The ideas and the
owner's answers are in [Altered Carbon 2 tie-ins](altered-carbon-tie-ins.md) (SV1 to SV83); the list is `config/designs/sv.json`.

**The owner's go** [O], card `sv-first-steps`, 27 Dec 2026: "All six picks, each planned". **It is a go to plan, not to build.**

**Marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in our code, or
in the other mod's code or public source, 27 and 28 Dec 2026; **[S]** a named source, listed in the
[tie-ins record](altered-carbon-tie-ins.md#sources); **[unverified]** a real-world claim with no source read. No colony has had
anybody resleeved, copied or cast yet, so what is said of play is the code's word.

## Read this first

| Slice | What | Rows | Waits on | Its cards | Setting it adds |
| --- | --- | --- | --- | --- | --- |
| `sv-s2` | [Who is this person](#who-is-this-person-sv-s2) | SV84 to SV93, with SV23 and SV37 | Nothing. **First: four others stand on it** | `sv2-kept-letters`, `sv2-new-hands`, `sv-go-s2` | None |

- **Whatever needs their mod loads only with it**, looks their names up, and switches itself off with one log line when one has moved. The
  few parts every player would get say so. Nothing of theirs is copied: their licence allows patches and forbids copies.
- **Their mod has a big update on its way.** What it changes was read and is under each plan; read it again before a build.
- **Each plan was checked** against the open slices of every design list, the saved handoffs, the owner's answers and the claims board on
  27 and 28 Dec 2026. No other session had planned any of these.

## Who is this person (`sv-s2`)

**In one line:** the Framework keeps one small table of which body holds which person, everything of ours that belongs to a person asks
it, and Altered Carbon is the first mod to answer it.

**What it mends** (SV23): after a new sleeve a person loses their radio licence and callsign, their searched and keepsake marks, a copy's
own papers and their hours of practice, and their pen pals' letters stop.

### What the checks missed [C]

- **Far more of our records hang off a person's number than SV23 lists.** `thingIDNumber` is read in 133 of our source files (not all of
  them about people). By number, beside those SV23 names: personal effects, correspondences that have ended, study at work, the radio
  log, visiting operators, expeditions, apprentices, orbit ships' crews, promises by radio, the gazette's readers and how far each has
  read, news of a person's life, letters written on the road, pen pals, prisoners' news, last-heard notes, and Combat Extended's "own
  gun" mark. By load ID: practice, and work that can be resumed. By the pawn itself: live correspondences, held memories, base
  defenders, visits by vehicle, people lent to client states, people met, and letters from the submarine.
- **Moving the records to the new number is the wrong mend.** A needlecast puts a second person's mind over a body whose own person is
  only set aside, so moved records would collide with that person's own.
- **Their number for a group of copies cannot be our key**: it is a count plus one, so two groups may share it.
- **While a cast lasts, they copy the mind across every 30 ticks**, so anything of ours hung on that copy must be cheap and must do
  nothing the second time.
- **Nothing is lost for good yet.** Each mind of theirs keeps the number of the last body it was in, so records left under an old
  number can be found again (SV91).

### The rows

| # | Row | What it is | Cost | Risk |
| --- | --- | --- | --- | --- |
| SV84 | **One table: body to person** | A person's number is the number of the first body we knew them in. `PersonOf(pawn)` answers it. **With nobody ever moved the table is empty and the answer is the pawn's own number**, so saves, and players without such a mod, see no change | A look in a table that is nearly always empty | None |
| SV85 | **The mind carries its number** | Our tie-in writes our number into their mind when it is read from a body, copied or saved, and enters the new body in the table when a mind is written over it | Once a move. During a cast, one comparison every 30 ticks | None |
| SV86 | **A cast needs no special case** | The far body answers as the caster while the cast lasts, so hours on the air go to the caster and the caster's callsign is used. When it ends, the body's own person returns with their own number | None | None |
| SV87 | **A copied mind is a duplicate** (SV37) | A copied stack gets a new number of its own and "copy of", and joins the duplicates we already keep (DU1 to DU7): mirrored papers, its own licence, its share of practice, "become their own person" | Once a copy | None |
| SV88 | **Living, kept, or gone** | A person is **living** (a living body holds them), **kept** (no living body, but a stack does) or **gone**. Letters ask this instead of asking whether the body is dead. Card `sv2-kept-letters` says what pen pals notice | Asked once an hour, only for people whose body has died, by looking for their stack | None |
| SV89 | **What holds the pawn itself is told** | "This person is now that body" is raised once a move, never during a cast. Correspondences, held memories, base defenders, lent people and people met change the pawn they point at | Once a move | None |
| SV90 | **The sorting table** | The next heading. Every use is sorted once, by hand, in the change that converts it | None | None |
| SV91 | **What was already left behind is found** | The first time our tie-in meets a mind with no number of ours, it takes the person its last body was. Saya Lisitsin's hours, left under an old number in the owner's save, come back this way | Once a mind | None |
| SV92 | **A guard keeps it so** | A new use of a person's number or load ID in our code fails the gate's "code guards" until it asks `PersonOf`, or is listed as the body's with its reason | At the gate | None |
| SV93 | **Lists count a person once** | While somebody casts, our colonist lists show one line for them, at the body they are awake in, with "resting at home" beside it. An old corpse is never listed as the person who left it | A check while a list is drawn | None |

### Mind or body

| Follows the mind | Stays with the body |
| --- | --- |
| Radio licence, callsign, contact cards, the log | Wounds, the chart's body half (RMD9), told-once health notes |
| Hours of practice; resumed work | Its bed, its reservations, its gear |
| Letters, pen pals, promises, apprentices | "Searched", for a body that was searched and is still lying there |
| Keepsake marks; a copy's own papers | A sleeve's own logbook (SV26, later) |
| What they have read in the gazette, and news of their life | The marks a doctor leaves |
| Who they are to a client state, a town, a base's defence | Which vehicle seat it is in |

**"Searched" is on both sides on purpose** [A]: the person stays known after a move, and a body lying in the grass has still had its
pockets emptied.

### The order to build it in

| Step | What | Where |
| --- | --- | --- |
| 1 | The table, `PersonOf`, the three states and the "moved" event, with tests; **nobody asks it yet** | Framework core, `Identity/`, game-free rule in `Rules/` |
| 2 | Every use sorted and converted, a system at a time: identity, practice, letters, then the radio's; the guard goes on last | Framework, Signals and Society, the Combat Extended patch, Medical |
| 3 | The Altered Carbon answerer: a small tie-in project loaded only with their mod, looking their names up, silent with one log line when one has moved | New tie-in folder in the Framework, with its rows in the tie-in register and the patch watch |

- **Steps 1 and 2 change nothing in play by themselves**, so a save checked before and after must hold the same licences, hours and
  letters: a save check (`query-save.py checks`) proves it.
- **Their next version** keeps the four places we hook and the last body's number, under the same names [C: their public source, read 27
  Dec 2026]. Only their list for other mods' data changes shape, and we do not use it.
- **Practice keeps its saved keys.** They hold a pawn's whole load ID, race and all, so a person's first load ID is kept beside their number.

### The four questions, risk and setting

- **Lets** a person keep their callsign, hours, friends and papers through any number of bodies. **Stops** nothing. **Changes** nothing
  the player does. **Noticed by** their pen pals, the radio log, the gazette and a town they serve.
- **Risk: low** [A]. The danger is ours, of a record going to the wrong person, and the save check is for that. **No setting** [A]: it mends a fault.

### Checked against what comes later

| What | How this serves it |
| --- | --- |
| A backup restored (`sv-s7`), a mind sent down a link (`sv-s8`) | The same number again. "Gone" (SV88) is the only state in which a backup may be used |
| Rolling someone back, the puppet leader (SV69, SV70) | The same number, so everyone who knew them still does |
| Patient charts (RMD9 to RMD15) | The chart asks `PersonOf` for its person's half and the body's own number for the rest. **Build this first**, or the chart is a new fault |
| The submarine's dead (`sub-ls-s4`, LS29) | Her crew are "kept" while their stacks are aboard. Nothing in that slice waits for this |
| Anomaly's duplicates | Unchanged: each is a pawn of its own and never enters the table |
| **A next game** | The table, the states and the event know nothing of RimWorld. It supplies an answerer: which of its bodies holds whom |
| Removing Altered Carbon from a save | The table stays and is harmless. Removing the Framework takes only the table |

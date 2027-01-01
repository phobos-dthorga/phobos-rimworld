# Altered Carbon 2: the plans for the owner's picks (28 Dec 2026)

**Status (1 Jan 2027):** the first is built, all of it. **sv-s2** (who a person is): its last step, the tie-in, came with Framework 0.1065.0, so
people now follow their stack into a new body. **Has its go:** sv-s3 (life support), sv-s4 (casts on our links), sv-s6 (the
stack beacon) and sv-s19 (asking a captured mind). sv-s20 (the trial sleeve) comes with fc-s12. **Waits on:** sv-s7 (backup by link)
has "not yet"; sv-s21 is a sketch. **Elsewhere:** [stacks fitted by the doctors](../medical/stacks-and-standing-care.md); [the dead brought back](../medical/the-dead-brought-back.md).

**The owner's go to plan** [O], card `sv-first-steps`, 27 Dec 2026: "All six picks, each planned". **The go to build is each slice's own card**, below.

**Marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in our code, or
in the other mod's code or public source, 27 and 28 Dec 2026; **[S]** a named source, listed in the
[tie-ins record](altered-carbon-tie-ins.md#sources); **[unverified]** a real-world claim with no source read. No colony has had
anybody resleeved or copied yet, and the first cast was seen on 29 Dec 2026, so most of what is said of play is the code's word.

## Read this first

| Slice | What | Rows | Waits on | Its cards | Setting it adds |
| --- | --- | --- | --- | --- | --- |
| `sv-s2` | [Who is this person](#who-is-this-person-sv-s2) | SV84 to SV93, with SV23 and SV37 | Nothing. **First: four others stand on it** | `sv2-kept-letters`, `sv2-new-hands`, `sv-go-s2` | None |
| `sv-s3` | [Life support through a power cut](#life-support-through-a-power-cut-sv-s3) | SV94 to SV100, with SV25, SV36 and SV45 | Nothing | `sv3-which`, `sv3-bay`, `sv-go-s3` | None |
| `sv-s4` | [A cast on our links](#a-cast-on-our-links-sv-s4) | SV101 to SV108, with SV1 to SV3 and SV12 | `sv-s2` | `sv4-grades`, `sv4-default`, `sv-go-s4` | "Casts may use radio links", **on** |
| `sv-s6` | [The stack beacon](#the-stack-beacon-sv-s6) | SV109 to SV115 and SV117, with SV39, SV41 and SV63 | `sv-s2` | `sv6-one-kind`, `sv6-whose`, `sv6-who-hears`, `sv-go-s6` | None |
| `sv-s7` | [Backup by link](#backup-by-link-sv-s7) | SV119 to SV128, with SV13 and SV14 | `sv-s2` | `sv7-giving`, `sv7-two`, `sv-go-s7` | "Minds may be kept as copies", **off** |
| `sv-s19` | [Asking a captured mind](#asking-a-captured-mind-sv-s19-sv65) | SV130 to SV134, with SV65 | Nothing | `sv-go-s19` | "Minds may be questioned", **on** |
| `sv-s20` | [The trial sleeve](#the-trial-sleeve-sv-s20-sv74) | SV135 to SV137, with SV74 | The fine chemicals' dealings at home (`fc-s12`) | `sv-go-s20` | None |
| `sv-s21` | [The puppet leader](#the-puppet-leader-sv-s21-a-sketch-and-it-stays-one) | SV69 | **A sketch, by the owner's word** | None | None |

- **Whatever needs their mod loads only with it**, looks their names up, and switches itself off with one log line when one has moved. The
  few parts every player would get say so. Nothing of theirs is copied: their licence allows patches and forbids copies.
- **Their mod has a big update on its way.** What it changes was read and is under each plan; read it again before a build.
- **Order**: `sv-s2` first, since `sv-s4` and `sv-s6` stand on it. `sv-s3` and `sv-s19` wait on nothing and may be built beside it.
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
| SV92 | **A guard keeps it so** | A new use of a person's number, load ID or `ThingID` text (the third added 29 Dec 2026: joint research uses it) in our code fails the gate's "code guards" until it asks `PersonOf`, or is listed as the body's with its reason | At the gate | None |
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
| What the doctors may do for them: every care choice made with a button (added 30 Dec 2026) | Operations already ordered |
| Who they are to a house, by name and by mind ([D'thorga Genomes](../medical/genomes.md), GN23) | Its genome file, and how well it was read (GN23) |
| Bench work done this round of joint research, and whose name is on a paper (added 29 Dec 2026) | The paper itself, wherever it lies |

**The genome stays with the body** [A] (added 29 Dec 2026 with [D'thorga Genomes](../medical/genomes.md), design only): a genome file describes the body it was
read from, so it is listed as the body's under SV92's guard when that mod's first slice (`gn-s2`) is built, after this one. **Nothing
this slice builds changes.**

**Joint research names a person by a fourth form** [C] (added 29 Dec 2026 with [research, letters and payback](../mail-and-data/research-letters-and-payback.md#a-fault-in-a-slice-that-has-its-go-sv-s2)):
the audit counted a person's number, their load ID and the pawn itself. `JointResearch.Count()` keeps each person's research record
under the pawn's `ThingID` text, and a paper saves its home author the same way (`PhobosPaperHomeAuthorId`). Unsorted, a person's bench
work would not be counted for the round in which they moved, and an author would lose "my name is on a paper". **Both follow the
mind**, and `sv-s2` in `config/designs/sv.json` names `JointResearch.cs` and `JointPaper.cs` since that day.

**"Searched" is on both sides on purpose** [A]: the person stays known after a move, and a body lying in the grass has still had its
pockets emptied.

### The order to build it in

| Step | What | Where |
| --- | --- | --- |
| 1 | The table, `PersonOf`, the three states and the "moved" event, with tests. **Built in Framework 0.1032.0** as `Persons` and `PersonTable` | Framework core, `Identity/`, game-free rule in `Rules/` |
| 2 | Every use sorted and converted, a system at a time: identity, practice, letters, then the radio's; the guard goes on last | Framework, Signals and Society, the Combat Extended patch, Medical |
| 3 | The Altered Carbon answerer: a small tie-in project loaded only with their mod, looking their names up, silent with one log line when one has moved | New tie-in folder in the Framework, with its rows in the tie-in register and the patch watch |

- **Steps 1 and 2 change nothing in play by themselves**, so a save checked before and after must hold the same licences, hours and
  letters: a save check (`query-save.py checks`) proves it.
- **Their next version** keeps the four places we hook and the last body's number, under the same names [C: their public source, read 27
  Dec 2026]. Only their list for other mods' data changes shape, and we do not use it.
- **Practice keeps its saved keys.** They hold a pawn's whole load ID, race and all, so a person's first load ID is kept beside their number.

### Checked against the code on 30 Dec 2026

Three readers sorted every use (503 lines) and a fourth looked for what they missed. **All rows here are [A] unless marked.**

**The table has two layers.** *Settled* says who lives in a body; *borrowed* lies over it while somebody casts. With one layer, the far body's
own person would look gone during a cast, and their letters would end. A move also names who was **displaced**: somebody whose body was
taken over has no body, though a living one still carries their number.

**What the sorting above had missed** [C]:

| Where | What would go wrong |
| --- | --- |
| `LifeNewsPatches`, on a person's death | **The worst.** Taking a stack from somebody living kills the body, so "they have died" would be posted and printed while they are kept. **Must be done before the tie-in lands** |
| Letters that compare `pair.ours` or `pair.other` with a pawn (nine files) | A cast raises no event, so mending on the event is not enough: they must compare persons |
| `RadioWorld.withCalls` | Only asks whether a body is dead, so somebody displaced never becomes a silent key |
| `JointNet`, `JointPapers` | Find a person by their short name: during a cast two bodies share it. Take the one awake |
| Friendships keyed by a pawn | A far body would find its own person's friends. Keep the key, put the person's number in the value |
| `Gazette`, one `ToDictionary` by person | Fails outright once two bodies are one person |

**Settled since:** a watch rota follows the mind, for the mod copies work priorities. A gun's kind follows whoever **lives** in the body, never a
caster. A troubled letter follows the mind and a bedside reading the body. Base defenders and people aboard a vehicle stay with the
body, so SV89 does not cover them.

**Saves:** no old key needs changing. A new key is written only where somebody has moved or is kept, so a save stays as it was otherwise.

| Build step | What | State |
| --- | --- | --- |
| 1 | Table, states, event | Built, 0.1032.0 |
| 2 | Hours of practice, and hours at one vehicle | Built, 0.1032.0 |
| 3 | Letters: stored numbers, the three states, every comparison, kept pairs that survive a load | Built, 0.1032.0 and Signals and Society 0.622.1 |
| 4 | Identity cards, keepsakes, duplicates (needs 3) | Built, 0.1032.0 |
| 5 | The radio's records kept by a text: joint research, tapes, lessons, mail answers | Built, 0.622.1 |
| 6 | The radio's records kept by a number: licences, the log, the gazette, promises | Built, 0.622.1 |
| 7 | The radio's references to a pawn, and deaths | Built, 0.1033.0 and Signals and Society 0.623.0 |
| 8 | Crews, watches, two-key firing, town losses, the Combat Extended guns | Built, 0.1033.0 and Patches 0.71.0 |
| 9 | Lists show a person once | Built, 0.1033.0. "Resting at home" beside a name came with step 11 |
| 10 | The guard in `config/code-guards.json` | Built: `who-is-this-person`, `the-two-who-write` |
| 11 | The Altered Carbon answerer | Built, 0.1065.0 and Signals and Society 0.636.0: [how](#step-11-how-it-was-built-1-jan-2027) |

**What steps 1 to 10 do, for the last to know** (31 Dec 2026) [A]:

- **While somebody is kept, their letters wait.** One that arrives is handed on as ordinary mail and the turn goes back to them; the letter that
  explains the silence (card `sv2-kept-letters`) comes with step 11.
- **A keepsake is marked once its owner is really gone**, not when a body of theirs is buried or burnt while their mind is kept. **The owner wants both, as a setting** [O, card
  `sv2-keepsake-when`, 31 Dec 2026: "Make this a main menu setting, please."]: "Keepsakes come when", once they are really gone (the default, as today)
  or at the burial. It is built with step 11, since only a kept mind makes the two differ.
- **Somebody whose body was taken over keeps their number and name in a correspondence, with no pawn.** A radio friendship and a pen friendship are put
  aside by number meanwhile, and are theirs again in the body they wake in.
- **A death is told as its tick ends where minds can be kept** (`Persons.WhenGone`), for a stack is taken out as the body dies and is only then known.
- **One listener for the radio** (`PeopleFollow`), one for the boats (`HerWatch.Follow`), one for the guns. Each record is told on its own.
- **Stay with the body, on purpose:** who saw a work being built and has not left with word of it, raiders on their way, base defenders, a doctor's
  readings, and every short back-off. The guard lists each with its reason.

**Each of steps 1 to 10 changes nothing while nobody has moved.** The proof is one save written by the old build and by the new: hours,
licences, letters, readers, tapes, crews and people held must be equal as sorted lists, and no new key may be there.

**Hooks mended in step 11:** ending a cast removes the borrowed entry and leaves settled ones alone; a destroyed stack must not take a
living person's place; the stand-in the mod makes when an occupied body is taken over answers for itself, or the gazette prints a death
twice; a new game must switch the hooks on as a loaded one does. **Not proved:** that Saya Lisitsin's old hours can be found again (her
saved number must be read first), and what Anomaly's own copying does to a body with a stack.

**Found by the review of steps 7 to 10, and mended in step 11** (31 Dec 2026; built 1 Jan 2027) [A]. Each needed somebody who is kept, or whose body
was taken over, so none could happen before it:

| What | What would go wrong | The mend |
| --- | --- | --- |
| `IPersonAnswerer.Holds` | It must say no for somebody alive with a copy of their mind kept, or their friends fall silent | Look for a living body first |
| `Persons.Borrow` | Which body the borrower lives in is not saved | Say it again after a load, before the first hourly look |
| A radio or pen friend whose own body is taken over | The friendship ends at once, though they are kept | Hold it by number and name, and give it back as they wake |
| Silent keys (`RadioSilentKey`) | Somebody kept and then lost for good, with no body left, is never marked | Keep their number, name and callsign until then |
| The gazette | A death held back while the mind was kept is never printed if the mind is lost later | Keep number and name; print it then |
| A tape's speaker (`PhobosTape`) | One whose body is gone from the world is never known to have died | Keep the speaker's number |
| Her captain and crews (`CompPhobosWatchBill`) | Somebody whose body is taken over loses their place for good | Three short lists by number, given back as they wake |
| The watch rota (`WatchRoster`) and mailed therapy (`MailedTherapy`) | Somebody whose body is taken over has an unticked watch ticked again, and an answer they paid for never comes | Their number beside each, given back as they wake |
| Care choices (`CompPhobosPatient`) | "No surgery" and the stack answers stay with the old body | Carry them over in a listener of our own in `Health` |
| Launch keys (`CompPhobosLaunchBay`, `PhobosStrikeMission`) | A cast that ends between two keys lets one person turn both | Remember who turned a key, as well as the body |

### Step 11, how it was built (1 Jan 2027)

**In one line:** `PhobosFramework.AlteredCarbon` listens where their mod reads, copies, writes over or destroys a mind, and tells `Persons`. Everything here
is **[A]** unless marked.

| What happens in their mod | What we do |
| --- | --- |
| A mind is read off a body | Our number and text for whoever is awake there are kept beside it, and saved with it (SV85) |
| A mind is written over a body | They live there from now on. Whoever lived there before is displaced, and told as lost within the hour if they were ours and nothing keeps them |
| A cast begins or ends | The far body is borrowed, then its own again (SV86). Said again after a load |
| A stack is duplicated | A new number of its own, of the same set of copies, with the same practice (SV87) |
| A stack is destroyed | They write its mind over a made-up body and kill that. The death is the person's, and marked effects drop where the stack lay. If the person lives elsewhere, the made-up body dies for nobody |
| A body is left empty | Nobody lives in it |
| A body with a stack dies | What its person chose (their care, their set of copies) is read off it, for it may be gone when they wake |

- **Kept** means in a stack that is somewhere in the game, or still in the sound neck of a body that lies dead. A stack in a trader's hands counts.
- **All or nothing.** If one of their names is gone, no patch goes in, one line in the log says so, and a death of a body is a death, as before.
- **A mind from before this** is whoever its last body was (SV91). Hours kept under a body before that one are **not** joined to it: two
  numbers that both have hours would have to be added together, and nobody has asked for that.
- **A copy made before this, whose stack is in no body,** is a person of their own from the first load.
- **The mends** found by the review below are in, each where its table says.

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

## Life support through a power cut (`sv-s3`)

**In one line:** a gestator or sleeve casket may be fitted with our standby battery, which holds the sleeve but does not grow it; a
vehicle may carry a powered casket bay; and people held inside things take their share of a radiation burst.

### What the plan found [C]

- **One of our batteries is small beside their machines.** It is 100 Ah at 12 V, about 1.2 kWh. At a gestator's full 450 W it would last
  about two hours, against the whole day of grace their own mod already gives a growing sleeve.
- **So on battery a gestator only holds**: warm and circulating, not growing, at the **75 W their own mod gives it when idle**. That is
  an honest figure, and it needs no invented number.
- **The matrix was left out** [A], and **the owner put it back in** [O, card `sv3-which`]: see SV138. 2,500 W would flatten this battery in under half an hour. Nobody in a matrix or a cache is hurt by a power
  cut in their mod; only casts drop. **A plain battery of the game's holds twelve times as much as ours**, and is the answer until the bank is built.
- **Only a growing sleeve is at risk.** A grown one waits unharmed. The four in the owner's save are grown.
- **"One XML row" (SV36) was wrong, and half of it is built already.** That row reaches people another mod keeps in reserve off the map,
  not people inside a building. **A strike that wrecks a casket already kills whoever is in it** (the owner, 9 Nov 2026: a casket is no
  blast shelter). What is missing is the **radiation dose** of those inside a container that stands.
- **Whoever lies in a sleeve casket is on the map, in a bed**, so blasts and doses reach them today.
- **A sleeve carried to a bed by the game's own rescue becomes a guest of the colony**, and our triage and care count it from then on
  (SV99 mends that). The bay carries it with no rescue, so it stays a sleeve.

### How long it holds

| On battery | Draw | Lead-acid (cuts out at half) | Lithium (to a tenth) | With the radioisotope cell, 70 W |
| --- | --- | --- | --- | --- |
| Gestator, holding | 75 W | 8 h | 14 h | 5 and 9 **days** |
| Sleeve casket, somebody in it | 125 W | 5 h | 9 h | 11 and 20 h |

Then a gestator's own day of grace begins, so a lithium one rides out **about 38 hours**. By day the solar panel upgrade (about 170 W
after its charge controller) carries either of them with some to spare. [A: arithmetic from the shipped figures.]

### The rows

| # | Row | What it is | Cost | Risk |
| --- | --- | --- | --- | --- |
| SV94 | **The battery fitted** (SV25) | Lead-acid, lithium, solar and the radioisotope cell: the radio stations' own four upgrades, offered on their gestator and sleeve casket too. Card `sv3-which` | The radio's rare tick, for each machine fitted | Lowers one |
| SV138 | **A battery bank, for the matrix** [O, card `sv3-which`: "What's stopping us from building a bigger battery though? MOAR POWAH."] | **Nothing stops us.** A second, larger upgrade beside SV94's four: a cabinet of lithium cells holding about 24 kWh, twenty of our 1.2 kWh batteries and a little under two of the game's own [A]. It gives nine tenths of that, so it carries the matrix's 2,500 W for **about 8 and a half hours**, a whole night. Offered on any machine our standby battery fits that draws over 1,000 W [A], so a later large machine takes it with no new code. Lead-acid at that size would give half and weigh about 700 kg, so it is lithium only [A] | As SV94 | Lowers one: casts outlast the cut. It is large enough to show, so **a picture is owed** (a cabinet against the machine's side), and it is not offered until that picture exists |
| SV95 | **A gestator holds** | While the battery carries it, their count towards losing the sleeve stands still. Growth stops, as it does today with no power | One number set on the rare tick | None |
| SV96 | **A casket keeps its sleeper under** | Their stasis ends when the power does. Our one small patch answers "still powered" while the battery carries it | Asked for each person in such a casket | None |
| SV97 | **Hours left, said early** | One alert, "Life support on battery", names each machine, the battery's hours and the day of grace after them. **Life support is never shed** (the shared rule): the battery warns and gives all it has | A count on the rare tick | None |
| SV98 | **The casket bay** (SV45) | A fitting for a vehicle that has the litter kit: one litter place becomes a powered bay for a sleeve or a sleeper, on the house battery and kept for life while occupied. Card `sv3-bay` | As the litters | Low: the sleeper wakes sick if the battery dies, after a warning |
| SV99 | **A bay is loaded by order** | An empty sleeve is carried to a bay only when told. The litter's "take casualties aboard" already passes it over (`EmptyBodies.IsEmpty`, Framework 0.914.1). **Triage and care learn to do the same** [A]: today they count a sleeve once a rescue has made it a guest. **Whichever of this and [the dead brought back](../medical/the-dead-brought-back.md) (`sv-s24.2`) is built first makes that part** | One question for each guest they look at | None |
| SV100 | **A dose reaches people inside things** (SV36, corrected) | A radiation burst or a strike's dose counts people held in any standing container: caskets, gestators, the game's own cryptosleep caskets. The steel lets through nine tenths [A]; a roof or a mountain counts as it does for anybody | One look over the map's containers at each burst, nothing otherwise | Low. **For every player, not only theirs**, under the radiation settings that exist |

### How the parts meet their code [C]

- **Their machines write their own power draw every tick**, so our charger's draw is added straight after theirs, on these machines only.
  **The game's "is it powered" question is never patched**: every machine in the colony asks it, and the
  [standby power](../archive/standby-power.md) record forbids it.
- **It is a system on the machine's tab**, on the one systems model, as at a radio station: charge, wear, cold, hours left. The tab's
  seven screen lines are met there already; the new alert names its machine and gives its time and unit.
- **No picture is owed.** The battery and cell sit inside the case. The solar panel is drawn on the roof line at a station; on a gestator
  indoors that would be untrue, so **the panel is offered only once its picture exists** [A].
- **The bay is inside the cabin**, so the vehicle's picture does not change. Its row in the vehicle's fittings says what it holds.

### The four questions

- **Lets** a power cut be ridden out, and a sleeve or a sleeper be driven or flown somewhere. **Stops** nothing. **Changes** where a
  battery is worth its lithium, and whether a sleeve can go to the wounded instead of the wounded to it. **Noticed by** the alert, the
  grid (the charger draws), and the crew who carry the bay.
- **Setting:** none of its own [A]. SV98 is low, and the dose follows its own existing settings.

### Checked against what comes later

- **Gestator wear (SV31) and the matrix as a computer (SV20)** put more systems on the same tab; this puts the first one there.
- **[Places that sleep](../world/places-that-sleep.md):** a sleeping place's ledger must count a casket's power, or its sleepers wake. The line is in that record.
- **Casts (`sv-s4`)** need the matrix powered. With SV138's bank they outlast a cut of a night; without it the alert says they end with the power.
- **The submarine's sick bay** can take the same bay as a fitting later; she has a hull battery of her own.
- **A next game** needs its own list of machines that keep someone alive; the battery is already game-free.
- **Their mod updates:** two places are looked up by name (the gestator's count, the casket's stasis), each with a row in the patch watch.

## A cast on our links (`sv-s4`)

**In one line:** where their own range ends, a needlecast may go on over our data links, as good as the link's speed and delay allow, and
a link that drops gives the body an hour to do what it was told before the cast ends.

### What the plan found [C]

- **One small hook is enough.** Their code answers why a cast cannot hold in a fixed order: the caster, the body, the matrix, its power,
  and **range last**. Our patch acts only when the answer is "out of range", and turns it to "connected" when a link of ours carries it.
  So the matrix, its power and the caster in a cryptosleep casket stay needed, as they are today, and their range and the
  Range Settings add-on are never touched.
- **SV3's three bands of delay are not needed.** [Signal delay](../radio/signal-delay.md) already has the curve, set on 15 Dec 2026: nothing below
  0.2 s; by 2 s, aiming twice as slow and four fifths of the accuracy at a moving target; by hand not at all past that. A cast is its first user.
- **The way-finder this row leaned on (RMD16) is not built**, and today's search starts at a home with a map and ends at a home, a town or a
  relay. So the first version casts **between places with a station**. A caravan on the move waits for RMD16 and RMD17, and **satellites
  wait too**: today's search leaves them and HF out. They come with the way-finder (RMD20) or a relay in orbit (`sv-s5`).
- **The choice for a dropped link is in the vehicle part today** (hold, come back, carry on). It moves to the Framework's core, so a body
  can have it without Vehicle Framework.
- **Nobody but the player casts**, so all of this is the player's alone.
- **A cast now outlasts a load** (29 Dec 2026). Their check of a cast also ran while a save loaded, before the matrix was on the map, and
  ended it: seen in the owner's log. D'thorga Patches 0.69.0 holds that check back until the game is running
  ([row 36](../temporary-patches.md)). **Our own hook must keep to the same rule**: answer nothing about a link before
  `ProgramState.Playing`, and work out the grade and the hour's grace after the load, never in it.
- **Whose bed it is may be lost on a load** [C, not seen]: a caster in a cryptosleep casket has their bed claim saved only when their
  source is already known, which it never is while a save is read. Small, theirs, and in the drafted report.

### Three grades, by the speed from the body home

The body sends far more than it is sent, so the **way home** sets the grade, and the way out needs only 1,200 bit/s.

| Grade | The way home needs | What gives it today | What the body can do |
| --- | --- | --- | --- |
| **Full** | 20 Mbit/s [A: two eyes at about ten million bits a second each, S] | A microwave path of 6 GHz or higher | Everything, slowed only by delay |
| **Narrow** | About 158 kbit/s [C: what our rules ask for one whole moving picture] | Two wide data modems with a strong signal; the slowest microwave | Sight at most half; aim and fine work poor; no surgery |
| **Orders only** | 1,200 bit/s [C: the slowest data link there is] | A data modem on VHF or UHF | Walks, carries, fetches. Cannot be drafted, talk for the colony, or do skilled work |

**Better links make better bodies**, so a second dish or a repeater is worth building for a person and not only for mail. Card `sv4-grades`.

### The rows

| # | Row | What it is | Cost | Risk |
| --- | --- | --- | --- | --- |
| SV101 | **One question, answered from what is kept** | "Does our link carry this cast?" reads the way we already found, kept a game hour, and whether it still works | A look at a kept answer every 30 ticks for each cast out of their range; nothing with none | None |
| SV102 | **Both ends need a station with a data modem** | The matrix's map and the body's map. The body's own receiver reaches the station's map and no farther | As any data way | None |
| SV103 | **Grade and delay worn as one condition** | One condition on the far body, "Thin link", with its sight, hands and barred work by grade, and aim and surgery by the round trip. It says the link's speed and delay | Set when the grade changes | None |
| SV104 | **A cast fills the link** | While it is up it takes its share of the way, so mail and pictures slow. **Calls still come first**, as they do over all our data | One entry in the ways' ledger | None |
| SV105 | **An hour's grace** (SV12) | When our link drops, the cast does not end at once. For **one game hour** [A] the body does what it was told, and a returning link takes it up again. Then their own ending runs, sickness and all | A timer on that cast | **Lowers one**: today such a body simply falls |
| SV106 | **What the body was told** | Hold (lie down where it is), go home (nearest bed, own vehicle or camp), or carry on with its work. Chosen for each body; card `sv4-default` picks where it starts | One order | Low |
| SV107 | **The list says why** | Where they list the people a cast can reach, one reached by our link shows the way, its grade and its delay. One that cannot be reached is greyed with the reason and **which repeater would bridge it** | While the list is open | None |
| SV108 | **Its line in the desk** | The link sheet and the station's channels show a cast as they show mail: who, where, how fast, since when | While open | None |

### The screens, against the seven lines

Each part has a name; the grade is a word and never only a colour; the speed and delay carry their units; the last line says the whole
("Barrera could work this body with poor sight and slow hands, by the ridge repeater"); one name in each display mode; a list with nobody in it says to
fit a data modem at both places. **There are no steps and no new keys**, so those two lines do not apply.

### The four questions, risk and setting

- **Lets** a surgeon at home operate at a second colony, and a body do heavy work where nobody should stand. **Stops** nothing of theirs;
  a thin link stops full work. **Changes** where masts, dishes and repeaters are worth putting. **Noticed by** the station's channels
  and mail, which slow; and, from `sv-s5`, by whoever listens or jams.
- **Risk: moderate** [A]: a body can be lost far away, with a warning and an hour. **Setting: "Casts may use radio links", on.**
- **In play, no text names a mod or a setting.** "Thin link" is the world's own word for it.

### What this asks of repeaters

**Repeaters are the first answer to a cast out of reach**, as to a call. A chain is as good as its slowest hop, at most three, and each
hop needs a data relay; the same three hops apply here. It asks nothing new of
[radio advice and repeaters](../radio/radio-advice-and-relays.md#relays): the list names the one that would do.

### Checked against what comes later

| What | How this fits |
| --- | --- |
| Jamming, code books, casting relays in orbit and on vehicles (`sv-s5`) | They change the link, not this. The cast already takes its grade from whatever the link gives |
| The way-finder (RMD16, RMD17, RMD20) | Replaces SV101's one question when built; caravans, vehicles and satellites follow with no other change |
| UA17's hand-over between vehicles | Untouched: a cast uses the delay rule and the round trip, never the vehicles' remote control |
| The dived submarine (SV8) | Gets orders only, or nothing, from the same table |
| Embassy sleeves and the specialist on call (SV48, SV49) | A town's end already counts as an end of a way |
| Who is this person (`sv-s2`) | **Goes first**, so the caster's hours and callsign count in the far body |
| **A next game** | The three grades and the hour are a rule with no RimWorld in it: a speed and a delay in, a grade out |

## The stack beacon (`sv-s6`)

**In one line:** a stack left behind far from home is no longer simply gone. It lies at a place on the world map and calls in short bursts;
a satellite says roughly where, a direction finder says exactly, and somebody goes to fetch it.

### What the plan found [C]

- **A beacon alone would find nothing.** Today a stack left on a map that closes, or with nobody to pick it up, **stops existing** [A: from how the game closes a map, not seen in play]. So the
  first half of this slice is making a left-behind stack a place on the world. The beacon is how it is found.
- **No distress beacon exists in our code to share.** SV39 said to use "the beacons those records already name". Three designs name one and
  none has built it: aircraft (UA14), life rafts (WB11) and the submarine's buoy (LS17). The satellite kit's "beacon" is only its
  example for modders. **So the kind is built here once, for all of them** (card `sv6-one-kind`).
- **Direction finding is built** (vehicles, aircraft and masts), but **it skips anything of the player's own** and, over the world, hears only radar
  sites. It learns to hear a distress beacon.
- **Two ways to fetch something from the world exist**: the crashed flight's site, with a map, and a dropped vehicle's wreck, which a
  caravan recovers without one. A stack weighs nothing and needs no map, so it follows the second.

### Would a stack's own power reach a satellite?

A real beacon sends 5 W for half a second about every 50 seconds at 406 MHz [S: ITU-R M.633, NOAA SARSAT]. A stack has far less; say
**0.1 W** [A]. The sum [A: my arithmetic, not a source's]: over 2,000 km to a low satellite the path loses about 151 dB, so about -131 dBm
arrives, some 8 dB over the noise in the 1.6 kHz such a burst needs. **It gets through, with little to spare.** On the ground the same burst is
heard a few tiles away, so the direction finder must come near.

### The rows

| # | Row | What it is | Cost | Risk |
| --- | --- | --- | --- | --- |
| SV109 | **A left-behind stack is a place** | When a map closes, a caravan is wiped out or a vehicle is lost with one of the colony's people's stacks in it, the stack is kept at that world tile, in its body or loose. Card `sv6-whose` | One look when a map closes or a party is lost | **Lowers one**: a person now lost for ever |
| SV110 | **The distress beacon, one kind for all** | A beacon has a place, an owner, a power, a time between bursts and an end. It sits on the list of emitters like a radio or a radar | Nothing with none lit; otherwise a look an hour each | None |
| SV111 | **Thirty days of bursts** | A stack's beacon calls for 30 days [A], then falls silent. **The stack still lies there**: a party that comes to that tile finds it all the same | None | A clock the player sees |
| SV112 | **A satellite hears it** | Any satellite of the colony's with a working radio, on its next pass overhead: honest orbits, no dice. A letter says who, and roughly where: that tile and those round it. Card `sv6-who-hears` | One sum a pass, only while a beacon is lit | None |
| SV113 | **Bearings close in** | Two bearings from a direction-finding set, a mast's array or an aircraft fix the tile | As the sets that are on | None |
| SV114 | **Somebody goes** | A caravan at the tile takes an hour to dig it out [A], with no map. An aircraft that can land may do the same | One order | As any journey |
| SV115 | **The pilot is the black box** (SV41) | A vehicle or aircraft lost off the map leaves its people's stacks in its wreck, by the same rule. **"Recover the stack" becomes one of search and rescue's jobs** | None of its own | Lowers one |
| SV116 | **The pinger** (SV40), later | At sea the burst is a ping under water for 90 days [unverified]. The working boat's sounder and the submarine's ears find it | With those boats | Lowers one |
| SV117 | **The last burst** (SV63) | A stack's first burst carries its last minute, so the letter says what killed them: only what the game really recorded | One line | None |
| SV118 | **Others can hear it too** | Anyone with a direction finder could. Nobody comes for it unless "Others deal as you do" is on, which starts off | With SV83 | High, there |

**Added 29 Dec 2026** (from [signals intelligence](../signals-and-defence/signals-intelligence.md), SI9): when `sv-s6` writes SV112's hearing, write it to take any
emitter on the list and not the beacon alone, because a satellite's signals log joining direction finding (slice `si-s4`) uses the same
sum next. **The owner said yes** ("Yes, any transmitter", card `si-sat-hears`, 29 Dec 2026), so this is part of `sv-s6`: the hearing is
written for anything on the list of emitters and used for beacons. A player sees nothing different in `sv-s6`.
**Written first in `si-s4`** (30 Dec 2026, Radio 0.611.0): a satellite's pass and bearings place anything that sends a call in the traffic ledger ([where they send from](../signals-and-defence/signals-intelligence-slices.md#where-they-send-from-slice-si-s4-30-dec-2026)). So `sv-s6` writes the
beacon's burst as a kind of traffic, and needs no hearing of its own.

### The screens, against the seven lines

The world map shows a named mark with a shape of its own: a ring for "somewhere here", a point for "here". The panel names the person, the
days of beacon left, the last pass and the next, each with its unit, and ends with one sentence: "Fly a direction finder within 5 tiles
to find the exact place." In each display mode it has one name. No new keys. With no beacon lit there is no screen to be empty.

### The four questions, risk and setting

- **Lets** the player go and get somebody back. **Stops** nothing. **Changes** a far death into a journey, and makes a first satellite worth
  its launch for people who never talk by one. **Noticed by** satellites, direction finders, the person's friends while they wait
  (they are "kept", SV88), and one day by thieves.
- **Risk: none added** [A]: today's outcome is the worst one. **No setting** [A].
- **Honest data, not dice:** the tile is where they fell, the pass is the satellite's own, and what killed them is what did.
- **A repeater does nothing for a beacon**: it is found, not talked to. Nothing new is asked of
  [radio advice and repeaters](../radio/radio-advice-and-relays.md#relays).

### Checked against what comes later

| What | How this fits |
| --- | --- |
| Search and rescue (UA14), the F-35B's pilot (`f35-s9`), forced landings (`ar-s4`, built 28 Dec 2026 without one) | They light the same beacon, at a real one's 5 W. None waits for this, and **whichever is built first builds SV110**: `ar-s4` left it, since an aircraft down over an open map is in plain view |
| The life raft (WB11) and the submarine's buoy (`sub-ls-s3`, LS17) | The same kind, on the sea |
| The submarine's wreck (`sub-ls-s4`, LS29) | Her stacks stay in her wreck, which is already a place. They are not taken out of it by SV109 |
| Backup (`sv-s7`) | A stack found after its person was restored is a second of them: card `sv7-two` |
| Raiders with stacks (SV80) | "Whose" can be widened later without a new save shape |
| A person sent by courier (SV16) | A lost courier is a lost vehicle: SV115 |
| **Removing their mod, or ours, from a save** | A place holding their stack goes with their mod, as every stack does. Without ours the place goes and its stack with it: the uninstall page says to fetch them first |
| **A next game** | The beacon and the two-step finding know nothing of RimWorld or stacks |

## Backup by link (`sv-s7`)

**In one line:** a person may leave a copy of themself in the home's data store, and a second one somewhere else by link; if their stack is
truly destroyed they can come back from it, without the days since.

### What the plan found [C]

- **It need not wait for the computers kit's copies (CK16).** A mind is one more kind of file in the store that is built. CK16 would add
  a second rack or a tape, and is welcome later. **The wait is taken off this slice.**
- **"Registering" at their matrix is not a backup**, and nothing of theirs restores a destroyed stack.
- **A mind fills a lot of disk.** At 2 TB (card `sv-mind-size`), one person is **four of the 500 GB disks**; a spacer crystal of 20 TB holds ten.
  A home that wants everybody safe buys a server room for it.

### How long a copy takes

| Road | Speed | One mind of 2 TB |
| --- | --- | --- |
| The local cable, limited by one hard disk | 100 MB/s | 5.6 hours |
| The local cable with fast disks | 1 Gbit/s | 4.4 hours |
| Microwave, 6 GHz, strong | 60 Mbit/s | 3 days |
| The wireless at home, shared | 30 Mbit/s | 6 days |
| A satellite with a beam | 225 kbit/s | About 820 days: over 13 of the game's years |
| A data modem | 48 kbit/s | About 3,900 days: 64 of the game's years |

So **somewhere else means a microwave path, or carrying a disk there**. The player is told minds are squeezed by a compression nobody alive
quite understands [O: the owner's reason], in the world's own words.

### The rows

| # | Row | What it is | Cost | Risk |
| --- | --- | --- | --- | --- |
| SV119 | **A mind is a file** | A new kind of file in the store: whose, when, how large. It never makes room for other files, and **no full store ever deletes it by itself** | One entry each | None |
| SV120 | **Giving a copy** [O, card `sv7-giving`, with the owner's own "auto-queue such work every quadrum, maybe?"] | The person lies in the neural connector while it is read, for as long as the table says. The player orders it, or sets "every quadrum" for a person. Card `sv7-giving` | One job | A person is away from work |
| SV121 | **One copy each, the newest** | A new copy replaces the old one only when it is whole. An interrupted one costs only the time | A swap | None |
| SV122 | **A second copy somewhere else** | Another home with a store takes a copy by link or by a carried disk. It is what saves people when the home burns | A long, slow transfer, as any | None |
| SV123 | **"One copy only"** | The store's page and the person's card say when, where and how many. A failed disk that held the last one is an alert with their name | While open; once at a failure | A loss, told |
| SV124 | **Only for someone who is gone** | A copy can be woken only when the person is **gone** (SV88): no living body and no stack anywhere, the lost ones of `sv-s6` included | One question | **Stops** two of one person by accident |
| SV125 | **Coming back** | The copy is written to an empty stack at the matrix, taking as long as it took to read. A sleeve and a surgeon do the rest, as their mod has it | One job | None |
| SV126 | **What is missing** | Skills, practice hours, memories and opinions are those of the day of the copy (card `sv-backup-loss`). **Others keep theirs.** The letters written since are there for them to read, in a hand they know | None | The price of it |
| SV127 | **They know** | A thought for the lost days, by how many there are: "I am told I was brave." Those who mourned them are glad and uneasy | Once | None |
| SV128 | **If the first one turns up** | A beacon found late, a stack taken back from raiders: card `sv7-two` | Once | A question worth having |
| SV129 | **Who could read it** | A mind on a rack is everything that person knew. A stolen rack or disk takes it. **Nobody steals one unless "Others deal as you do" is on**; what they learn follows [the knowledge kit](../world/faction-attacks.md) | With SV83 | High, there |

### The screens, against the seven lines

The store's page gains a part named **People**: each with a word for their state ("Kept 12 days ago, here and at the coast"), never a colour
alone; sizes in TB and times in hours; a copy under way ends in one sentence saying when it will be whole and what would stop it. The person's card
uses the same words. With no copies it says to choose somebody and a connector. No new keys.

### The four questions, risk and setting

- **Lets** the player insure a person. **Stops** nothing; the time lying down and the disks are the price. **Changes** what a fast path to a
  second home is worth, and how dearly a stack is guarded. **Noticed by** everyone who knew them: friends, pen pals, the
  gazette ("Returned"), a town they serve.
- **Risk: high** [A]: days of a person's life go at once, on a death nobody chose. **Setting: "Minds may be kept as copies", off.**
- **Switched off again,** copies are kept and cannot be woken or added to.

### Removal, saves and speed

- **The copies hold their mod's own data**, in our tie-in's part of the save. Without their mod they are gone, as every stack is. Without
  ours, the living are untouched and the copies are gone: **the uninstall page lists the people who exist only as a copy** and asks that they be woken first.
- **Save size:** each copy is another whole mind in the file. **Measure it on one person before this is offered for a hundred.**
- Nothing runs each tick: a transfer is looked at as every other file's is.

### Checked against what comes later

| What | How this fits |
| --- | --- |
| Who is this person (`sv-s2`) | **Must come first**: "gone" and "the same person again" are its words |
| People as freight (`sv-s8`), kept until the copy is proved | The same transfer and the same file, with the original asleep instead of dead |
| Rolling back, safekeeping, the puppet leader (`sv-s17`, `sv-s21`) | They wake or keep a copy against its owner's will. **SV124 refuses them today**, and each brings its own order and setting |
| Stored minds at work (`sv-s9`) | A copy on a rack is asleep. Waking one there is that slice's, never this one's |
| CK16's second rack and tape | Then a mind is copied like any file, and "one copy only" counts them |
| Persona cores that go rogue (SV22) | They reach the store through the same page, within their own setting (off) |
| Patient charts (RMD9) | The chart is a different file, smaller by a million, and stays readable while its owner is dead |
| **A next game** | "A person as a file" needs only its size and what is in it; the store is already game-free |

## Asking a mind, and the trial sleeve (`sv-s19` and `sv-s20`)

**SV65 and SV74 leave `sv-s16` for slices of their own**, so each can be built when its own needs are met. The rules for dealings are the
owner's of 24 Dec 2026 and are not asked again: each dark act is the player's order with a setting of its own; the decent route exists and
costs more; a deed is known only by who really saw it.

### Asking a captured mind (`sv-s19`, SV65)

**In one line:** a captured stack can be asked what its owner truly knew, and says it by morning; it bears a mark afterwards.

**What the plan found** [C]: **asking a prisoner (FA34) is not built.** It is designed among the faction attacks' plans and in no piece of
their list. Asking a stack is the same act at another door, so **the one question, "what could this person have seen?", is built once**, and a prisoner in a cell
and a mind on a bench both answer it. **It does not need the fine chemicals' dealings**: the knowledge kit it writes to is built.

| # | Row | What it is | Cost | Risk |
| --- | --- | --- | --- | --- |
| SV130 | **What they could have seen** | Only what is true and theirs: the plan they marched in and its stage; their town's people and vehicles on the day they left; what their raid had learned of us. Someone who knew nothing says so | One question of the plans and the world | None |
| SV131 | **One more way of learning** | Two rows in the knowledge kit: "asked, and told" and "read from a mind". What is learned shows in Threats we know of, with how and when, and ages as other knowledge does | A row each | None |
| SV132 | **The decent route** | A prisoner is asked by a warden over days, and may say nothing. Being treated well shortens it; that is counted, never rolled | The warden's ordinary talks | None |
| SV133 | **The bench** | A stack is read at their editor in one night by somebody who can. It always answers. **Its own setting, "Minds may be questioned", on** [A, as that record's dealings are] | One job | None to the colony |
| SV134 | **The mark** | Whoever reads that stack later sees it was opened, by whom and when, as our searched mark is seen. **Given back to its people, it costs the goodwill it would have earned, and they remember** | One mark, kept on the person | Trust with that faction, by the player's order |

**The four questions.** **Lets** the player buy a warning with somebody's privacy. **Stops** that stack going home clean. **Changes** what
is done with fallen raiders before the crows come. **Noticed by** who read it, a prisoner who watched, whoever gets it back; the
reader's own beliefs. **Later:** fast-time questioning (SV66) speeds SV133 and does harm; allies' dead (SV80) reads SV134's mark; a commander taken
alive (FA77) is asked by SV132. **A next game** supplies what its people can have seen.

### The trial sleeve (`sv-s20`, SV74)

**In one line:** in the fine chemicals' trials and cultures, an empty sleeve may stand where a prisoner would: nobody is harmed, and it
costs 19 days and 228 neutroamine.

| # | Row | What it is | Cost | Risk |
| --- | --- | --- | --- | --- |
| SV135 | **A fourth rung on the trial ladder** (FC36) | Between the animal and the person. A sleeve tells **everything a body can tell** by morning. **It cannot tell what a dose does to a mind**: craving, mood, a breakdown. So a sleeve clears a batch for the body only, and says so | As the ladder | None |
| SV136 | **A host with nobody in it** (FC37) | A culture grows in an empty sleeve as fast as in a person. The sleeve is used up, and worn out for wearing | As the living host | None |
| SV137 | **It is known by what it is** | Any body with nobody in it, by `EmptyBodies.IsEmpty`, never by a mod's name | None | None |

**The four questions.** **Lets** a decent player keep up. **Stops** nothing. **Changes** what a gestator is for. **Noticed by** nobody, which is the point: no
witness, no mark, no grief. Those whose beliefs hold a sleeve sacred would mind, and their mod has that belief already.

**No setting, and no card.** It waits for the dealings at home (`fc-s12`), and `fc-s12`'s builder reads this first, so the ladder has room for a
fourth rung from the start.

## The owner's answers (28 Dec 2026)

All eighteen cards were answered in D'thorga Companion the day they were asked [O]. Every option offered is kept, the chosen one first.

| Card | Chosen | Not chosen | What follows |
| --- | --- | --- | --- |
| `sv-go-s2`, `sv-go-s3`, `sv-go-s4`, `sv-go-s6`: build each? | **Go, build it**, all four | Not yet · Change the plan first | Their go is in the list. `sv-s4` and `sv-s6` come after `sv-s2` |
| `sv-go-s19`: asking a prisoner, and reading a stack | **Go, build it** | Prisoners only for now · Not yet | Both halves; "Minds may be questioned" starts on |
| `sv-go-s20`: the trial sleeve | **Yes, with the trials** | Later, by itself | Built in `fc-s12`'s change, never before it |
| `sv-go-s7`: backup by link | **Not yet** | Go, build it · Change the plan first | A destroyed stack stays the end. Asked again, with a new card, once the beacon has been played with |
| `sv2-kept-letters`: what pen pals notice while a stack lies on a shelf | **Silence, then an explanation** | They are told at once · It ends, as a death does today | Letters wait unanswered; whoever wakes answers, and says why they were gone (SV88) |
| `sv2-new-hands`: hours of practice in a new body | **Whole, at once** | Half at once, the rest over a quadrum | Their mod's own clumsiness is the only price |
| `sv3-which`: which machines take a standby battery | **The gestator, the casket and the matrix**, with the owner's words: "What's stopping us from building a bigger battery though? MOAR POWAH." | The gestator and the casket · None | SV94 on the first two; the matrix gets a bank of its own size, SV138 |
| `sv3-bay`: which vehicles carry a casket bay | **Any with the litter kit** | Only ambulances and medevac aircraft · None for now | SV98 as written |
| `sv4-grades`: what a slow link gives | **Three grades** | Two grades · Full or nothing | As the table above |
| `sv4-default`: what a dropped body does, untold | **Go home** | Lie down where it is · Carry on with its work | SV106 starts there |
| `sv6-one-kind`: one distress beacon for every design | **One kind for all** | For stacks only | Aircraft, rafts and the submarine's buoy only light it |
| `sv6-whose`: whose stacks are kept as a place | **Your own people's** | Yours, and your allies' people · Everyone's | SV109 as written |
| `sv6-who-hears`: which satellites hear it | **Any with a working radio** | Only one launched with a search receiver | SV112 as written |
| `sv7-giving`: how a copy is given | **They lie in the neural connector**, with the owner's words: "We could also have them auto-queue such work every quadrum, maybe?" | While they sleep · By itself, always | SV120 already has "every quadrum" as an order for each person. The owner wants it, so it is part of the slice, not an extra, on the day it has its go |
| `sv7-two`: a lost stack found after its person was restored | **A second one of them** | The first one, and the restored one is the copy's guest · It cannot be woken | SV128: both are people |

## The puppet leader (`sv-s21`): a sketch, and it stays one

**The owner's answer of 27 Dec 2026** (card `sv-spies`): spies and puppets "as sketches only". SV69 leaves `sv-s17` for a slice of its own
because it answers a wait in another design, the leash (FC40): "a person to hold". **Nothing here is asked, firmed or built.**

**In one line:** a leader's stack is taken and kept, an edited one goes home in their body, and their faction does as the colony asks with no treaty.

| What it would need | Where it stands [C] |
| --- | --- |
| A leader with a stack | Few have one. The Empire's people carry them at 5 to 27%, pirates 5 to 20%, most towns never. **Honest: with no stack, it cannot be done** |
| A leader who can be met | Leaders never leave home in the game. They would be taken in an attack on their town, or at a parley |
| The same person after | `sv-s2`. An edited mind keeps its number, so friends and pen pals still write to it |
| The real one, kept | A stack on a shelf, or a copy (`sv-s7`). **This is the "person to hold"** |
| What a puppet does | Client states' own requests, without the treaty: a hand on votes, wars and prices, never a new power |
| How it comes out | Someone reads that stack (SV134's mark); an old friend finds the letters wrong (SV126); the damage of editing shows; or the real one is found on our shelf |
| What happens then | That faction is lost for good, and every faction that hears of it trusts the colony less, by the trust ledger (DS7) |

**For the leash** (FC40): a faction's leader has no health in the game today. A held stack gives a hold without one, so FC40 may use either.
**What comes generations later:** a puppet who has ruled for years is somebody in their own right, and may ask to be their own person (DU4).
**That is the story in it**, and the reason to build it last and well.

**What would have to be asked before it is firmed:** the go for spies at all, whether a player's leader can be done the same way, and
whether a puppet knows.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): the fault above, in `sv-s2`. RW11 (what a prisoner's town was researching) is one more thing that can be truly known, in a slice that comes after `sv-s19`. A name on the world, a specialist's standing and a pen friend who rises (RW13, RW16, RW50) follow the mind.

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026, design only): three sketches of list `sv` gained an order on 29 Dec 2026: `sv-s5` after `si-s2` (a cast that is heard writes an intercept file, SI7), `sv-s15` after `si-s6` (knowing a net is where a voice is kept, SI22) and `sv-s17` after `si-s12` (a tapped relay is one of their ears, SI48). `sv-s6` has the owner's go, and writes its satellite hearing for any transmitter (the owner's card `si-sat-hears`); see the note under SV112's table.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (29 Dec 2026):** nothing here is built; what `sv-s4` stands on, a cast that outlasts a load, is mended by D'thorga Patches 0.69.0. **The owner answered all eighteen cards the same day** ([the answers](#the-owners-answers-28-dec-2026)): `sv-s2`, `sv-s3`, `sv-s4`, `sv-s6` and `sv-s19` have their go,
`sv-s20` has it for the day the trials are built, and `sv-s7` is "Not yet". SV69 stays a sketch. The ideas and the
owner's answers are in [Altered Carbon 2 tie-ins](altered-carbon-tie-ins.md) (SV1 to SV83); the list is `config/designs/sv.json`.

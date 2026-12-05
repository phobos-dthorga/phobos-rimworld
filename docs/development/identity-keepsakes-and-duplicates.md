# Identity: keepsakes, and people who exist twice (5 Dec 2026)

**Status (5 Dec 2026):** design only; nothing is built. The owner revised the keepsake the same day: its effects drop at the act of
cremation, with nothing held back (KS1 to KS4). A follow-up to [Identity](identity-cards.md) (ID1 to ID16, built in D'thorga
Framework 0.472.0). Both its questions are answered by the owner (DU3 cracks; KS7 the storyteller chooses).

**Where it came from:** the owner, on 5 Dec 2026, asked what happens to the cards when somebody "is sent to the crematorium, or made
into pink mist ... no longer of the corporeal realm", then: "design the keepsake idea ^ ^ But it's something that is available only
upon request, similar to the 'Extract Stack' gizmo from the Altered Carbon 2 mod, so that way there's not all this unwanted rubbish
piling up everywhere", and: "when it comes to Anomaly duplicates, we could do some interesting things here when it comes to
gameplay."

Labels: **[O]** the owner's choice, **[A]** the agent's default or proposal for the owner to revise, **[C]** confirmed in the game's or
our code.

## Read this first

- **Today a destroyed body takes its cards with it** [C]. Cremated, butchered or burnt to ash, a body leaves nothing to select, so
  there is no tab. Nothing breaks: everything the Identity cards save is by ID number, never a reference to the person. Only a pen pal's
  letters card outlives them, on the living colonist's tab (`Correspondences.Past`).
- **A keepsake is made only when the player asks** [O]. No body drops one by itself. The player marks a body, or a living colonist in
  advance, like Altered Carbon 2's Extract Stack.
- **The effects drop at the act, and nothing waits** [O] (the owner, 5 Dec 2026: a crematorium that waits "will likely lead to a buildup
  of many dead and rotting bodies, especially in a busy colony like mine"; instead, a gizmo "activated beforehand, drops the personal
  effects AT THE ACT of being [cremated]"). A marked body is cremated, butchered or buried as usual, and its effects drop there and
  then. No job, no hauling, no bill held back.
- **Altered Carbon 2's Extract Stack is a designation** [C]: `AC_ExtractStackDesignation` (Defs/Misc/Designations), one mark on a body.
  The keepsake borrows the idea of a mark, set before, and is our own code, not a tie-in.
- **Every way a body leaves passes one place** [C]: `Corpse.Destroy`, whether a crematorium burns it, a butcher cuts it up, fire or an
  explosion destroys it, or something eats it. One check there covers them all.
- **The keepsake is the one exception to "tab only"** [A]. The owner chose cards with no item (identity-item, 5 Dec 2026), so nothing
  needs hauling. A keepsake is an item, but only on request, one for each person at most, so it stays rare.
- **Anomaly's duplicates share one number with their original** [C]. `GameComponent_PawnDuplicator.Duplicate` sets
  `pawn.duplicate.duplicateOf` on both to the first original's `thingIDNumber`, so the original is whoever still holds that number. A
  duplicate gets the same name and age, but **no family relations, no royal title and no gear** (`canGeneratePawnRelations: false`,
  `forbidAnyTitle: true`, `forceNoGear: true`).
- **A duplicate already has a tell, by accident** [C]. The identity card seeds its picture with the person's own ID number, so a
  duplicate's card shows different land from the original's. DU1 makes that a choice instead.
- **Every figure here is the agent's**, for the owner to revise. Nothing here is tested.

## The four questions

### Keepsakes

- **What it lets the player do:** keep somebody's cards after the body is gone; give them to someone who loved that person; send a
  stranger's back to their own people.
- **What it stops them doing:** nothing new is taken away. A body is still cremated, butchered or buried as before.
- **How it changes the way they play:** a click on a body before it goes to the crematorium keeps something of them, and the work goes
  on exactly as before. For a colonist, the player can ask ahead of time, before any danger.
- **What outside notices:**
  - **The colonist given it**: a mood, for a while.
  - **The dead person's faction**, sent their effects: a letter back, and sometimes goodwill (KS7).
  - **The crematorium, the butcher's table and the grave**: the effects drop there, at the act (KS2).
  - **History**: the keepsake's tab says when and how it was kept, and whom it was given to.

### Duplicates

- **What it lets the player do:** tell the original from the copy at a glance; give a duplicate papers and a name of their own; see a
  hidden flaw in a duplicate's papers before it shows in the body.
- **What it stops them doing:** a duplicate no longer passes as the original on paper.
- **How it changes the way they play:** a duplicate becomes a question of who they are. Do they keep the name, or become their own
  person? Who writes to the original's pen pal?
- **What outside notices:** the duplicate and the original (moods), the original's pen pals (a letter, with D'thorga Radio
  Framework), the radio licence authority (a callsign of their own), and the duplicate's hidden fault (a mark on the card, DU3).

## The design: keepsakes [A]

### Asking for one (KS1 to KS4)

- **KS1. A button on a body: Keep their effects** [O]. On a dead person's body, wherever it lies or is stored. It marks the body, shown
  by a small icon over it; pressing it again takes the mark off. Nothing else happens yet, and nothing waits for it.
- **KS2. The effects drop at the act** [O]. When a marked body is **cremated, butchered or put in a grave**, or destroyed any other way
  (fire, an explosion, something eating it), one **personal effects** item drops where it happened: beside the crematorium or the
  butcher's table, beside the grave, or where the body lay. A body destroyed inside something (a shelf, a casket) drops them beside that.
  One for each person, ever. A body that leaves the map whole (in a caravan, say) keeps its mark.
- **KS3. The same mark on a living colonist** [A]. In their Identity tab, a tick box, **Keep their effects**. If they die, their body
  carries the mark from the first moment, so the effects drop even if the body is destroyed as they die: an explosion, a fall into lava,
  a fire. **This is the answer to "pink mist"**: asked for beforehand, never by itself. Off for everyone until ticked. The effects can
  still burn afterwards, like any other item.
- **KS4. A bill can keep everyone's** [A]. A cremation or butchering bill has a tick box, **Keep their effects**, off by default: every
  body that bill takes drops its effects, as if each were marked. In a busy colony, one tick on the crematorium's bill does the work of a
  click on every body, and it is still asked for.

### The item (KS5)

- **KS5. Personal effects**: a small item, one per person, that never stacks. It is not sold by traders (no market value, so it cannot
  become a trade good). It carries an **Identity tab of its own**, showing the cards as they were when kept, with a line saying when
  and where.
- **It keeps the cards as plain values**, never the person: each card's titles, back lines and what its front is painted from (seed,
  tile, hour, paper, tint). The picture is painted again when the tab opens. A person discarded by the game later loses nothing here.
- **For modders**: a card kept in a keepsake is painted from its saved fields alone. `IdentityCard.Data` is not kept, so a worker's own
  `Paint` must work without it, and is told so in a new note on the modders' page. A mark keeps the Def it came from (a xenotype, an
  ideology), where it has one; other marks are dropped.

### What you can do with it (KS6 to KS8)

- **KS6. Give it to someone.** Select a colonist, right-click the effects: **Give to them**. Somebody close to the dead (family, a
  lover, a friend by opinion, a pen pal) gets a mood, **Has something of NAME's**, +4 for 30 days. Anybody else just carries it.
- **KS7. Send it home.** A stranger's effects can go back to their own people: by caravan to one of their faction's towns, or, with
  D'thorga Radio Framework, in a parcel by mail. Their faction writes back. The owner's answer (identity-keepsake-goodwill, 5 Dec 2026)
  [O]: "The facts as stated for only where the colony did not kill them, and something almost inconsequential for when they were killed
  but the personal effects were sent back anyway to be remembered by. Actually, make the latter something that's chosen by the player's
  storyteller. I'm imagining in some cases, it could be a slap in the face and in others, it's still slightly appreciated above all!"
  - **Where the colony did not kill them** [O]: +3 for a trader, visitor or ally who died here, at most +10 a year from each faction,
    with a letter of thanks.
  - **Where the colony killed them** [O]: **the storyteller chooses how it is taken**, and it is almost nothing either way. One of
    three [A]: **slightly appreciated** (+1, "they will be remembered at home"), **taken coldly** (their letter only), or **a slap in the
    face** (-1, "they read it as gloating"). Their letter says which, in their own words.
  - **How the storyteller chooses** [A]: each storyteller carries the odds of the three as data, a small extension on its Def. Ours give
    Phoebe more of the appreciated, Randy even odds of all three, and Cassandra the middle; a storyteller from another mod with no odds
    of its own takes Cassandra's, and its author or a patch can give it some. The faction's feeling for the colony leans it a little: a
    hostile faction is likelier to take it badly. The odds are the agent's, for the owner to revise.
  - **At most 3 goodwill either way a year from each faction** for these [A], so the effects of enemies never add up to a way to buy
    goodwill, nor to a way to lose it (the balance rule: no loops that create value from nothing).
- **KS8. Keep it.** On a shelf, in a room, anywhere. Its tab stays readable for as long as it exists.

### The cards it shows (KS9)

- **KS9. The keepsake's identity card says the person is gone**: a line "Died" with the date, where the identity card already has one,
  and the front painted in muted colours. The letters cards keep reading `Correspondences.Past`, as on the pen pal's own tab.

## The design: people who exist twice [A]

Anomaly's corrupted obelisk (`WarpedObelisk_Duplicator`) copies a person. The game gives the copy duplicate sickness, or a hidden
fault (`CrumblingMindUndiagnosedDuplication`, `OrganDecayUndiagnosedDuplicaton`), or makes it a hostile entity [C]. Every idea below
works from `duplicateOf` and the person's own ID number, both read off the person: nothing new to save except DU4's choice.

- **DU1. The copy's papers are a copy.** A duplicate's identity card is painted from the original's number, so its front is the same
  land under the same sky, **mirrored left to right**. Its back says **Issued** with the day it was made, though it is as old as the
  original. The original's card is unchanged. With the two side by side, the player sees at once which is which.
- **DU2. A licence of their own.** A duplicate remembers its hours on the air (the game copies its skills), so with D'thorga Radio
  Framework it is **issued a licence at once, with a callsign of its own**. A callsign belongs to one person, as with a real licensing
  authority. The QSL cards earned before stay with the original.
- **DU3. A hidden fault shows in the papers.** A duplicate carrying an undiagnosed crumbling mind or organ decay has **fine cracks across
  its card's picture**, growing as the fault does. Nothing announces it: an observant player who opens the tab sees that something is
  wrong before the body shows it. The owner's choice (identity-duplicate-tell, 5 Dec 2026: "Yes, fine cracks on the card") [O].
- **DU4. Papers of their own.** On a duplicate's Identity tab: **Become their own person**. The player gives them a new name, and the
  card is issued again under it: its own land and sky (from its own number), no longer mirrored. The duplicate gets **Papers of my own**,
  +5 for 15 days. Saved: one ID number, in the identity game component. It cannot be taken back.
- **DU5. Two letters in the same hand** (with D'thorga Radio Framework). When a colonist is duplicated, each of their pen pals is
  remembered by the copy. One letter asks the player: **let the copy write to them too**, and the pen pal writes back to both, puzzled at
  first; or **leave the letters to the original**. Agent-authored words, for the owner's review.
- **DU6. A hostile copy's papers.** A duplicate turned entity carries a perfect copy of the original's cards. When a colonist looks
  through its body (the existing search), the original, if alive and a colonist, gets **Saw my own papers on a monster**, -3 for 10 days.
- **DU7. When one of them dies.** The others of the same number who are colonists get **Lost myself**, -6 for 20 days, in place of the
  game's usual thought for a friend's death where both would come. Its effects (KS) can be given to the other, with KS6's mood.

## Tie-ins worth a look later [A]

- **Altered Carbon 2: ReSleeved** (in the owner's list). It has its own copying, `AC_DuplicateNeuralStack`, with belief moods
  (`AC_StackDuplicating_*`). Its copies could be read as DU1 to DU7 read Anomaly's. **Unverified**: whether a resleeved person is a new
  pawn with a new ID number. If so, their radio licence and searched mark would not follow them into the new body, and a tie-in would
  need to follow the stack. Worth reading its public source before any build.

## Risk and settings

- **Keepsakes put nothing at risk**: they are made only on request, and no one loses anything. No setting.
- **The moods** (KS6 +4, DU4 +5, DU6 -3, DU7 -6) are each one colonist's mood, seen as they come: graded **low** [A]. One setting covers
  the duplicates' moods and letters, **Duplicates notice who they are**, starting on, under the risk rule.
- **DU3 reveals what the game hides**: no risk, but a spoiler, shown by the owner's choice; no setting.
- **KS7's slap in the face** costs at most 1 goodwill at a time and 3 a year from a faction, after the player chose to send the effects:
  graded **low** [A]. No setting: sending them is the player's own choice each time.

## Performance

- Nothing per tick. A keepsake costs a few hundred bytes in the save, and its picture is painted when its tab opens, like any card's.
- The mark is read once, as a body is destroyed or buried: one patch on `Corpse.Destroy`, one where a grave takes a body, and KS3's
  order once as a colonist dies. KS4 adds one tick box to two kinds of bill. Saved: the ID numbers marked, and each bill's tick box.
- DU1 to DU7 read two numbers off the person when cards are gathered. DU2, DU5 and DU7 happen once, when a duplicate is made or dies:
  one patch on the game's duplication (`AnomalyUtility.TryDuplicatePawn`) and one on death, never a timer.

## Slices [A]

| Slice | What | Mod |
| --- | --- | --- |
| **KS-A** | KS1, KS2, KS5, KS8, KS9: mark a body, the effects at the act, the item and its tab | Framework |
| **KS-B** | KS3, KS4: the mark on a living colonist, and the bills' tick box | Framework |
| **KS-C** | KS6, KS7: give it, send it home (the mail parcel with Radio) | Framework, Radio |
| **DU-A** | DU1, DU3, DU4, DU6, DU7: the copy's papers, its tell, its own name, the moods | Framework |
| **DU-B** | DU2, DU5: the licence and the two letters | Radio |

## Open questions

Both were answered by the owner on 5 Dec 2026 and taken out of `config/decisions.json`:

- **identity-duplicate-tell** (DU3): may a duplicate's papers show a hidden fault the game keeps hidden? **Yes, fine cracks on the
  card** [O], the lean.
- **identity-keepsake-goodwill** (KS7): goodwill for sending a stranger's effects home? **Other** [O]: as leaned where the colony did
  not kill them, and where it did, something almost inconsequential that the storyteller chooses, from a slap in the face to slightly
  appreciated (KS7).

## For a next game

The keepsake is a snapshot of a person's cards as plain values, made on request, and the duplicate rules need only "who copied whom".
Another game would need a way to mark a body for work (a designation), an item that carries the snapshot, and its own source for
copies, if it has any.

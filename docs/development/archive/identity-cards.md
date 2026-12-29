# Identity: a card for every person, drawn like a QSL card (5 Dec 2026)

**Status (5 Dec 2026):** all four slices built, ID1 to ID16, in D'thorga Framework 0.472.0 and D'thorga Radio Framework 0.228.0, on the
owner's word ("Slices 1 to 4"). Both open questions are answered by the owner's cards: tab
only, and read after a search. Where the build differs from the design is in [as built](#as-built-5-dec-2026). Keepsakes (cards kept when a body is destroyed) and
Anomaly's duplicates are a follow-up design, [keepsakes and duplicates](identity-keepsakes-and-duplicates.md).

**Where it came from:** the owner, on 5 Dec 2026: "give everyone an in-game wallet which would have a tab of its own and when opened,
will display a procedurally generated graphic similar to how our QSL card graphics work. It'll show off all the personal traits that
our mods make use of like, at the moment, the pawns' callsigns and among other things to keep it personal and unique" [O]. On the
agent's proposals the same day: "I love every one of your ideas and suggestions", and "I would absolutely love for enemies and the
like to carry wallets too, it would really add to the world-building of our mods" [O]. The tab is called **Identity**, by the owner's
card [O], after "Wallet" and "Papers" were both found taken ([the name](#the-name)).

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise;
**[C]** read in our code; **[unverified]** a claim with no source read.

## Read this first

- **The tab is "Identity"** [O]. "Wallet" is the tape wallet's word, and "papers" are research papers; Identity is used nowhere in
  our mods [C].
- **The heart of it is in the Framework, for others to build on** [O] (the owner, 5 Dec 2026: "The heart of this at the very least
  should be in Framework because it's something others absolutely can build upon"). The Framework holds the tab, the card registry,
  the seeded painter and the identity card; other modders add cards by XML and a small class, documented on the modders' reference
  site, without needing Radio. **The QSL painter moves from Radio into the Framework for this** (ID15).
- **The tab holds cards, one per mod that has something to say** [A]: an identity card from the Framework, a radio licence from
  Radio, pen pals and care mail from Radio, more later. **A card shows only when its mod is loaded**, like every other tie-in of ours.
- **Strangers carry cards too** [O]: raiders, traders, visitors, prisoners, the dead. That is where most of the world-building comes
  from: a dead raider might turn out to be a station you once worked, or a colonist's pen pal.
- **Fix with it: a callsign that can change** [C]. Today `RadioOperators.CallsignOf` builds a colonist's callsign from the colony's
  **first home still standing**, so if that home is abandoned (a gravship leaving, say) every colonist's callsign changes. The
  licence card would show that. **The callsign is stored once earned**, with the date and place it was issued (ID7).
- **It must cost nothing each tick.** Pictures are painted when the tab is opened and kept for the session, like a QSL card's front.
- **Every figure here is the agent's**, for the owner to revise.

## The name

| Word | Taken by | Result |
| --- | --- | --- |
| Wallet | The Framework's **tape wallet** (`Phobos_TapeWallet`, labels `PhobosTapes_Wallet`) [C] | Not used |
| Papers | **Research paper**, **case of research papers**, and the job "bring papers and tapes to what they are kept in" [C] | Not used |
| **Identity** | Nothing of ours [C] | **Chosen by the owner's card** [O] |

Not yet checked: whether another mod on the owner's list adds a pawn tab called Identity. Check with `query-defs.py` before building
(ID1).

## What exists today [C]

- **The QSL card painter.** `QslArtRule` (in Radio's `Physics` folder then; now the Framework's
  [CardArtRule.cs](../../../src/PhobosFramework/Rules/CardArtRule.cs)) has no game code: ridgelines
  from the tile's hills, the sky by the hour, the card stock by tech level and a signature, each from a seed, so the same seed always
  draws the same picture. `QslCardArt` ([QslCardArt.cs](../../../src/PhobosRadio/UI/QslCardArt.cs), whose painting is now the Framework's `CardLandscape`) paints a 256×176 picture (about
  180 KB) the first time a card is shown, keeps up to 48, and saves nothing. Recorded in [QSL cards, worked out](radio-qsl-cards.md).
- **Callsigns.** `RadioOperators.CallsignOf` ([RadioOperators.cs:62](../../../src/PhobosRadio/Services/RadioOperators.cs#L62)) gives a
  colonist a callsign once they have `operatorCallsignHours` on the air, built by `QslRule.Callsign` from the place prefix, the
  latitude and the colonist's ID number. It is worked out each time, never stored.
- **Pen pals are real people.** `PenPalPerson(Pawn Pawn, ...)` ([PenPals.cs:14](../../../src/PhobosRadio/Services/PenPals.cs#L14)): a
  pen pal is a pawn somewhere in the world, so one can arrive with a raid.
- **Tapes know their listener** (`PhobosTape.ListenerId`), and the care mail keeps correspondence per pair
  ([Care, friends and frenemies by mail](radio-care-mail.md)).
- **Tabs.** The Framework and Vehicles already add inspect tabs (`ITab_PhobosSoil`, `ITab_PhobosVehicleHealth` and others); none is
  on a person yet.

## The four questions

- **What it lets the player do:** see at a glance who each person is and what they have done in our mods; learn who a stranger was
  by reading their cards; keep a dead colonist's cards as a memento.
- **What it stops them doing:** knowing a stranger for free. A raider's cards are read only once someone has searched them or the
  body (ID12, if the owner agrees). And a colonist's callsign no longer changes behind the player's back (ID7).
- **How it changes the way they play:** searching the dead after a raid is worth doing; capturing someone rather than killing them
  tells you more; radio contacts get faces.
- **What outside the thing notices:**
  - **The radio log**: a stranger whose home station is one the colony has worked gets a log line, "we've talked to their station
    before" (ID13).
  - **Pen pals**: a colonist whose pen pal is found among the dead gets a letter and a sad memory; one whose pen pal is taken
    prisoner gets a letter too, and the player decides what happens (ID14). A sad memory is a mood loss, so it has its setting (see
    [risk](#risk-and-settings)).
  - **History**: a colonist's cards keep what changed and when (licence issued, a card added), following the rule that every new
    window has its past ([How things changed](history-views.md)).
  - Nothing else for now, by choice: other factions do not react to their people's cards being read.

## The design [A]

### The tab and the cards (ID1 to ID4)

- **ID1. An Identity tab on every human**, added by the Framework. It shows a row of cards, the first open; clicking one turns it over
  to its back (the details in words). Check the name against the owner's mod list first.
- **ID2. Mods add cards by data.** A card is a small class named in XML (`PhobosIdentityCardDef` [A]: who it is for, the order, the
  worker that draws its front and writes its back). Radio, Medical, Vehicles and other authors' mods add cards without touching the
  tab. Open to other modders like the mail (CL43, CL44).
- **ID3. A card is shown only when it has something to say**: no licence card before the callsign is earned; instead the licence slot
  shows an empty sleeve with "no licence yet" [A].
- **ID4. Pictures are painted on first view and kept**, as the QSL fronts are: nothing saved, nothing per tick; at most a fixed number
  kept, the oldest let go (the same figure as QSL cards, 48, to start [A]).
- **ID15. The seeded landscape painter moves to the Framework** [A, following the owner's direction above]. `QslArtRule` (the rule,
  game-free) and the painting half of `QslCardArt` go to the Framework as a general "a place's landscape on a card" painter; Radio's
  QSL cards then call it from there, drawing the same pictures as before. Without the move, the identity card would need Radio, and
  other modders' cards could not use the painter. Its tests move with it.
- **ID16. A guide for other modders** [A]: how to add a card (the Def, the worker, the front and back), with an XML example, on the
  modders' reference site beside the Framework's other extension points.

### The identity card (Framework; ID5, ID6)

- **ID5. Front:** a picture seeded from the person's ID number, so it is always the same: the landscape of where they come from
  (their faction's nearest settlement for strangers, the colony's first home for colonists, painted by the QSL rule), the card stock
  by their faction's tech level, the tint from their favourite colour [unverified: the game's `favoriteColor`], and marks for their
  xenotype, ideology and royal title where the DLCs are loaded [unverified: the fields' names in 1.7].
- **ID6. Back:** name, age (and the gap between age and body age, from cryptosleep), faction, backstory titles, and a line per other
  card ("Radio licence, issued 12 Aprimay 5502").
- **Check first:** the game's 1.7 decompile here holds selected classes only, so the vanilla fields above are not yet read. Decompile
  `Pawn_StoryTracker`, `Pawn_AgeTracker`, `Pawn_GeneTracker` and `Pawn_RoyaltyTracker` into `.local/decompiled` before building.

### The radio licence (Radio; ID7 to ID9)

- **ID7. The callsign is stored when earned**, with the tick and the tile it was issued at, and `CallsignOf` reads the stored one
  first. A colonist who earned one before this change gets it stored the first time it is asked for. **This changes what saves hold**:
  a small list of (person, callsign, tick, tile); removing Radio drops it harmlessly.
- **ID8. Front:** a QSL-style card for the colonist's own station: the home landscape, their callsign large, the grid locator.
- **ID9. Back:** hours on the air, contacts, QSL cards received, countries or settlements worked, first and latest contact.

### Pen pals and care (Radio; ID10)

- **ID10.** A card per correspondence that is going: who, since when, letters each way, tapes recorded for them. A stamp-like front
  seeded from the pair.

### Strangers and the dead (ID11 to ID14)

- **ID11. Strangers carry cards** [O]. Their cards are made the same way, from their own facts, so nothing is saved for them.
- **ID12.** Whether they are read only after a search is open ([open questions](#open-questions)).
- **ID13.** A stranger whose home station is in the radio log: a log line and a mark on their licence card, "worked by this colony".
  Whether a stranger has a licence at all goes by their faction's tech level and a seeded chance [A].
- **ID14.** A pen pal among the dead or the captured: a letter to the colonist who wrote to them; a sad memory for a death.

## Risk and settings

- **Reading cards puts nothing at risk**: no setting needed under the risk rule.
- **ID14's sad memory is a mood loss for one colonist**, seen as it happens: graded **low** [A]. As built it needs no new setting: the
  sorrow is the one friends by letter already gave when a pen pal dies (`PenPalWorker.Mourns`), under that kind's existing switch, and
  the Identity tab only adds the letter that says who the dead stranger was ([as built](#as-built-5-dec-2026)).

## Performance

- Nothing per tick. The tab costs nothing until opened. Pictures are painted once each and kept, about 180 KB each at the QSL size.
- ID13's log check runs once per stranger, when their cards are first read, never on a timer.

## Slices [A]

1. **In the Framework: the Identity tab, the card registry (ID1 to ID4), the painter moved from Radio (ID15), the identity card (ID5,
   ID6) and the modders' guide (ID16)**, after the vanilla fields are read.
2. **The radio licence (ID7 to ID9)**, with the stored callsign.
3. **Pen pals and care (ID10).**
4. **Strangers and the dead (ID11 to ID14).**

Each slice is whole by itself; the owner picks when each starts.

## Open questions

Both were answered by the owner's cards on 5 Dec 2026 and taken out of `config/decisions.json`:

- **identity-item**: are a person's cards only on the tab, or also a real thing a body drops and a colonist can pick up? **Tab only**
  [O], the lean: nothing needs hauling or storing, and a dead colonist's cards still show on the body and in the grave.
- **identity-search**: are a stranger's cards readable at once, or only after a colonist searches them (a short job on a body or a
  prisoner)? **After a search** [O], the lean: reading a raider is a small discovery rather than a list, and the radio log and pen-pal
  news have a moment to happen in.

## As built (5 Dec 2026)

Built on the owner's word, "I wish to implement Slices #ID1 through #ID4" [O], confirmed by card as all four slices. What differs from the
design above, each the agent's choice [A] for the owner to revise:

- **The letters card (ID10) is the Framework's, not Radio's.** Correspondence is the Framework's already (`Correspondences`), so one card
  covers every kind: friends by letter, counsellors, frenemies and other mods' kinds. It does not count tapes recorded for the other
  one: that would mean a walk over every tape in the world each time the tab gathers.
- **Ended correspondences are remembered** (`Correspondences.Past`, the last 100, by ID numbers and names, holding no person). A pen pal
  who dies leaves the list of pairs within the hour, so without it a dead raider read later would show no letters and send no letter
  (ID14). A dead colonist's cards keep theirs too.
- **No new setting, and no new mood (ID14).** The sorrow is the existing one; the reading adds a letter that says who it was, and a
  prisoner's letter leaves what happens to them to the player, through the game's own prisoner choices.
- **Who may be looked through** (ID12): the dead, those lying hurt, prisoners, and anybody not hostile (traders and visitors), by a
  right-click order or the tab's button, which sends the nearest free colonist; 3 seconds. An enemy on their feet offers no order.
  The colony's own (colonists, slaves, and their dead) are read at once.
- **Where a stranger comes from** (ID5, ID13): one of their faction's settlements, picked by their ID number, the same each time.
  Their licence (ID13): only peoples who talk by radio; a quarter of an industrial people, 35% of a spacer one, 40% above that, none
  below [A], seeded by their ID number (`LicenceRule`).
- **The identity card's sky is the hour they were born**, and its back adds where they are from, their favourite colour and, for the
  dead, the day they died. The royal title gives the card a gold edge rather than a mark of its own (titles have no icon to draw).
- **A colonist's licence counts their own QSL cards**: cards earned from 0.228.0 carry the operator's ID number; older ones are matched
  by the operator's name.
- **The tab is also on graves and sarcophagi**, showing the person inside.
- **Also moved for the cards** (ID15): `PaperStock`, the papers' colours by tech level, from Radio to the Framework beside the painter.
- **Costs as designed**: nothing per tick; the cards gathered at most once a game hour while the tab is open (or when a search or a
  licence changes them); each picture painted once and kept, at most 48 (`CardPictures`). Not yet measured with `perf.py`.

## For a next game

Painting from seeds and the card registry are game-free in shape: a next game needs its own facts (a person's name, home, group) fed
into the same rule, and its own tab or window. The QSL painter's rule is already game-free; the card registry would follow the same
split, rule apart from the game.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X11: the card names whose patient chart it is, and a stranger's chart can be asked for from their home town by mail.

**Linked from [D'thorga Genomes](../medical/genomes.md)** (29 Dec 2026, design only): GN16: a person's genome would be one more card on the Identity tab, closed for a stranger until they are scanned or looked through.

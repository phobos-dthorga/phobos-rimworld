# The station logbook, QSL cards, a picture for the doctor and the Morse key

**Status (30 Nov 2026):** built. The logbook, QSL cards and awards are built in Radio Framework 0.38.0 (with D'thorga Framework
0.348.0 for the medevac's lines). The picture for the doctor is built in 0.39.0 (row 683; its kit's
picture the owner's pick of two paid tries, US$0.11). The Morse key is built in 0.40.0 with D'thorga Framework 0.350.0 (row 684). The
Log tab's new look (30 Nov 2026) is built in Radio Framework 0.93.0 with D'thorga Framework 0.393.0, and its follow-up cards in 0.94.0,

The owner chose all four on 27 Nov 2026, after the radio friends, School of the Air, neighbours' calls and the medevac
([radio friends, school, medevac](radio-friends-school-medevac.md)). Seven radio features were then built and untested; the logbook makes
them visible in one place, which suits the owner's way of testing what is seen in play. QSL cards and awards were in the owner's October
radio design ([radio framework design](../radio/radio-framework-design.md), Phase 4: "QSL cards, awards"); slow-scan television (SSTV) is a mode the
owner ran on VHF; and a Morse key honours the owner's bug.

Every figure marked [A] is an agent default, authored, for the owner to revise; [O] marks the owner's choices.

## The owner's cards (27 Nov 2026)

| # | Question | Chosen | Not chosen |
| --- | --- | --- | --- |
| 1 | Which ideas to build next (several) | **All four: the station logbook (the agent's lean), QSL cards, a picture for the doctor, a Morse key** | None left out |
| 2 | What form a QSL card takes | **Pictures in the logbook, "and perhaps these can be made procedurally to some extent?"** (the agent's lean, with the owner's addition) | Real cards to hang (paid art). Both |
| 3 | What an award gives | **A lasting colony mood** (the agent's lean) | Goodwill with everyone worked. The certificate only |
| 4 | How much the picture adds to advice | **A sixth, on a clean link** (the agent's lean) | A sixth, on any working link. A third, on a clean link |
| 5 | What Morse carries | **In touch, and advice at a quarter** (the agent's lean) | In touch only. Everything, slower |

## The station logbook

A **Log** tab on the radio station and the radio terminal, as every operator keeps one.

- **What it shows** [A]: the colony's radio friends (who, of which faction, how close, how many hours); the settlements in reach now, by
  faction (worked out when the tab opens, kept an hour); the QSL cards and awards; and the log itself, newest first: each advice call
  (who, whom, what, at what level), a faction's helper and its terms, a friendship made or lost, a radio lesson, a neighbour's call, and a
  medevac called, taken and home.
- **How much it keeps** [A]: the last 200 entries, saved with the game.
- **The four questions.** It lets the player see what the radio has done and why a call did not happen (nobody in reach, an ally already
  asked today); it stops nothing; it changes play by making the radio's quiet work visible; what outside notices is nothing new: it is a
  record, stated as a choice.
- **Risk: none.** **Cost** [A]: an entry is added when a call happens, a list append; the tab costs nothing until it is open, and then
  draws only what fits; the settlements in reach are worked out once an hour while it is open.

### The Log tab's new look (30 Nov 2026)

**Status:** built in Radio Framework 0.93.0 (D'thorga Framework 0.393.0 for the shared row pieces): rows 874 to
876. The owner asked, from a screenshot of the tab in play, "What can we do to 'pretty' up this UI and make it much more visually
striking?" Until then every section was plain text lines under a medium heading. The mock-up the owner approved ("I absolutely love
this, let's proceed!") is a private page: [the Log tab mock-up](https://claude.ai/artifact/KdXouPgmtMewhSXTUxNYx1).

**The owner's addition (30 Nov 2026), on approving the mock-up:** "let's include the power of the transmission too from the
transmitter itself and any connected amplifiers". Built as the panel's **TX** figure: the most the station puts into any of its
antennas after the amplifiers on that antenna's cable (`RadioEndpoint.TransmitPowerWatts`, the figure the link budget uses), the
radio's own power beside it, and each amplifier on its coax in the tooltip; the logbook view gains a **PWR** column, and each settlement
in reach says the watts sent on its first hop.

**As built, where it differs from the design below** [A]: the awards sit inside the front panel; the log's icons are the radio's own
shipped pictures (QSL card, certificate, hand-held, mast, medical chest, base station) and the game's book, so no new art was needed;
small icons of our own wait for a local night run. Only new QSL card entries fill the logbook's call, band, mode, report and power so
far (0.93.0); other kinds of entry filled them from 0.94.0, below. The S-meter reads what our receiver hears on the first hop of the
link (its reverse direction), so a relayed settlement shows the relay's signal, as a real receiver would.

**The owner's cards after the build (30 Nov 2026):**

| # | Question | Chosen | Not chosen |
| --- | --- | --- | --- |
| 4 | Whether a QSL card's signal report follows the S-meter's scale (it was one S-unit per 3 dB of margin; the meter is IARU's 6 dB per S-unit on received power) | **Match the S-meter** (the agent's lean): a new card's strength is what their receiver hears of us; old cards keep theirs | Keep as it is: the card margin-based, the meter a separate reading |
| 5 | Whether the logbook's columns fill for other kinds of entry with one station at the far end | **Fill them now** (the agent's lean): advice by another faction, calls to factions, new radio friends, neighbours' calls | As each is next touched |
| 6 | Install 0.93.0 now | **Later**: the owner says when the game is closed | Install now |

**As built in 0.94.0** [A]: the card's strength is the S-units the settlement hears of us (at least 1, at most 9), on the last hop into
it, so a relayed call is reported as the settlement hears the relay; readability stays the margin's (5 workable, 4 marginal, 3 below).
The reach search makes one more link evaluation for a relayed settlement, once a search (kept the rules' while). Rare stations' and
listeners' cards keep the margin's report. A lost friend, a colonist's own advice and the news have no one station at the far end and
leave the columns empty. Row 877.

**The owner's cards (30 Nov 2026):**

| # | Question | Chosen | Not chosen |
| --- | --- | --- | --- |
| 1 | How far the visual change goes | **The game's own look, plus one bold station front panel at the top** (the agent's lean) | The game's own look only. A full radio-room skin (a dark rig-style panel, amber accents), most striking but against the rule that interfaces follow the game's own patterns |
| 2 | How the log's entries are laid out | **Both, switchable**: a toggle at the top of the log, remembered per player | Day headers and icon rows alone (the agent's lean). Ham logbook columns alone (DATE, UTC, CALL, BAND, MODE, RST, REMARKS) |
| 3 | See it before it is built | **A mock-up page first** (the agent's lean) | Straight into the game |

**What changes** [A unless marked]:

- **The station front panel** [O, card 1]: the station's callsign in large type (the "Our station's callsign" setting, or the one worked
  out), its grid locator, the time in UTC as operators log it, and counters for cards, awards, friends and settlements in reach. Awards
  sit under it as small framed certificates with a gilt edge, in place of flat brown bars.
- **Section headings** carry an icon and a count, on the game's own section style.
- **Radio friends**: the colonist's portrait beside the friend's faction icon in its colour, the stage, and a thin bar towards the next
  stage (new friend, friend, close friend).
- **Settlements in reach**: the faction's icon and name in its colour, the standing as a coloured pill (ally, neutral), the band and mode
  the link uses, "via N relays" where relays carry it, and an **S-meter**. A click jumps to the settlement on the world map.
- **The S-meter** follows IARU Region 1 Technical Recommendation R.1 (1981): **6 dB per S-unit; S9 is −73 dBm below 30 MHz and −93 dBm
  above it**, readings past S9 shown as "+10", "+20" and so on. It reads the received power the link sheet already works out
  (`LinkSheet.ReceivedDbm`), so the reach list carries that figure beside its margin. A real S-meter's calibration varies from set to
  set; this is the standard's scale, not any one radio's.
- **The log, day view** [O, card 2]: one header per day, then each line led by its hour; an icon and a coloured left edge for its kind
  (urgent red, watch amber, a faction's colour for diplomacy, a card for a QSL, a speech mark for talk and the world's news); stripes on
  alternate rows and a highlight under the mouse, as the game's own lists have; colonists' and factions' names in their colours.
- **The log, logbook view** [O, card 2]: DATE, UTC, CALL, BAND, MODE, RST, REMARKS, as a station log is kept. An entry that holds no call,
  band or report leaves those cells empty; entries written from now on keep them where the call had them.
- **What it adds, the four questions.** It lets the player read the radio's work at a glance; it stops nothing; it changes play only by
  showing what was already there (which settlements are strong or weak, which calls were urgent); what outside notices is nothing.
- **Cost** [A]: nothing while the tab is closed, as now. While open, the new look **draws only the rows in view**, with each entry's height
  measured once when it is written, so it costs less than today's tab, which measures and draws all 200 entries every frame (this record
  promised "draws only what fits"; the code did not keep the promise). Portraits come from the game's own portrait cache. The S-meter
  reads a figure the hourly reach search already has. **To be measured** with `perf.py` before and after, on the owner's colony, asking first.
- **Risk: none.** Saved state gains three optional fields on a log entry (call, band, report); older entries load without them.

## QSL cards

**The first time the colony works a settlement by radio, it earns that settlement's QSL card**, as operators send cards to confirm a
contact. Working means a call with one of its people: a faction's helper, a radio friend's chat, a neighbour's call.

- **Drawn in code** [O, "made procedurally"]: no art. A card is a small rectangle in the faction's own colour, its icon, the settlement's
  name, the colonist who made the contact, the date, the band, the signal report and the distance, with the operators' customary
  "thanks for the contact". The signal report is the readability-and-strength pair operators send (RS, from 31 to 59), worked out from
  the link's margin [A].
- **Awards** [O, "A lasting colony mood"]: each award shows as a certificate in the logbook and gives colonists who work the radio a
  lasting +2 mood, "our station is known far and wide", up to +6 for three awards or more [A]. **Who works the radio** [A]: a colonist
  wearing a hand-held, or with a radio friend. The awards [A]:
  - **Worked three factions**: cards from three different factions.
  - **Worked all**: cards from every faction on the planet that has radio and is not hidden.
  - **A long way**: a contact with a settlement 50 tiles or more away.
  - **Ten settlements**: ten cards.
- **The four questions.** It lets the player collect proof of the radio's reach; it stops nothing; it changes play by rewarding masts,
  relays and good relations that reach further; what outside notices is the colonists who work the radio (their mood).
- **Risk: none.** **Cost** [A]: a card is checked for when a call with a settlement happens (a dictionary lookup); the awards are counted
  when a card is earned, and the mood's worker reads a count.

## A picture for the doctor (SSTV)

**A slow-scan camera kit at hand lets the adviser see the wound** (or the engine).

- **The kit** [A]: an item, made at the machining table after local radio: a small camera and a scan converter. In the world, so its
  picture is paid, on the owner's go.
- **What it adds** [O, "A sixth, on a clean link"]: with the kit at hand (as the medical chest is: carried, in the convoy, or near) and
  the call's link **clean**, advice closes a sixth more of the skill gap, on top of the chest. A worse link sends no usable picture.
  Real basis: SSTV sends a still picture in about a minute through a voice channel, and noise ruins it well before speech is lost.
- **Which advice** [A]: tending, surgery and vehicle repairs; not the trade talks.
- **Fitted to a vehicle** (3 Dec 2026, Radio 0.149.0) [O]: the **slow-scan console** is this kit built in, and serves as it does;
  a passenger drives crewless trucks with it ([step 13](autonomous-vehicles.md#step-13-driving-from-a-convoy-the-slow-scan-console-3-dec-2026)).
- **Risk: none.** **Cost** [A]: one more look for an item near the carer when an offer is made, as for the chest.

## The Morse key

**A narrow CW signal gets through where voice cannot.** Morse needs about 500 Hz where FM voice needs 12.5 kHz, so about 14 dB less noise
under it, and a trained ear copies it a few decibels above the noise where voice wants 12 [A, approximate]: about 23 dB in all, three to
four times the reach between tiles where the ground's curve and plane-earth fading rule.

- **The keys** [A]: a **Morse key** upgrade on the base station's desk, and a **Morse key** fitting for a vehicle's radio. Both ends need
  one; hand-helds are FM only and never send Morse. No relays carry Morse [A]: they are voice repeaters.
- **What it carries** [O, "In touch, and advice at a quarter"]: a convoy reached only by Morse counts as in touch with home (its mood, its
  reach home), and advice by radio closes a quarter of the gap, as on a marginal link. No radio chats, lessons or neighbours' calls.
- **Who keys it** [A]: anyone; Morse is slow, and advice by Morse slows the work as advice does.
- **The four questions.** It lets a far convoy stay in touch beyond voice range; it stops nothing; it changes play by giving a station's
  key and a vehicle's key a reason to be fitted together; what outside notices is the convoy's in-touch mood and the advice it can get.
- **Risk: none.** **Cost** [A]: one more link budget, a direct one, only when a convoy's voice search finds no way home and both ends have
  a key, kept as the convoy's reach is kept.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X26: the station's log kept from a desk in another room.

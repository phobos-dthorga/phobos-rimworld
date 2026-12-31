# Signals intelligence: keeping, reading and using what the colony hears (29 Dec 2026)

**Status (30 Dec 2026):** partly built. **Built:** recon results told once (`si-nf-s1`) and slices `si-s1` to `si-s4`.
**Not built:** `si-s5` to `si-s17`, all sketches; among them NS5 to NS7, the captured pad and your own numbers station.
**Waits on:** a plan and a go for each sketch.

**Out of date below** (found by reading, 30 Dec 2026; mend each when you next work here, then take its line out):

- The listening mast "writes a file": [the files' record](signals-intelligence-slices.md#intercept-files-slice-si-s2-30-dec-2026)
  says nothing is kept there, and that is how it is built.
- NS1 to NS4, RE1 and the join of RS4 in the slice table: built.

Labels: **[O]** the owner's words or choice · **[A]** the agent's assumption or figure · **[C]** read in our code on 29 Dec 2026 ·
**[S]** a real-world source, listed under "Real parallels and their sources" · **[unverified]** a source not confirmed well enough.

**Also in this file, each a record of its own until 30 Dec 2026:**

- [Numbers stations (15 Dec 2026)](#numbers-stations-15-dec-2026)

## Read this first

- **What is built**: `si-nf-s1` ([as built](#as-built-29-dec-2026)), `si-s1` ([the traffic ledger](signals-intelligence-slices.md#the-traffic-ledger-slice-si-s1-29-dec-2026)) `si-s2` ([intercept files](signals-intelligence-slices.md#intercept-files-slice-si-s2-30-dec-2026)) and most of `si-s3` ([the intercept desk](signals-intelligence-slices.md#the-intercept-desk-slice-si-s3-30-dec-2026)) and `si-s4` ([where they send from](signals-intelligence-slices.md#where-they-send-from-slice-si-s4-30-dec-2026)). Every other slice is a sketch and needs its own plan and its own go.
- **Rule 5 binds every later slice**: silence when nothing changed, and what is told is gathered. No ear, desk or computer may tell
  the player one thing at a time. The owner refused the first plan of this record over exactly that.
- **The other side's listening is designed, and off.** All of it sits behind "Others deal as you do", which starts off.
- **One parked handoff lands by exact text** (`rw-s6`, kept outside the repository). A slice here that touches `WorldPost.cs`,
  `config/save-lists.json` or `config/decisions.json` reads its landing script first. The submarine's, `sub-wm-s5` and
  `sub-wm-s6`, landed on 29 Dec 2026 (Framework 0.981.0).
- **Older rows from about fifteen records are now held by this list** (the owner's answer: "Take them all in"). Their own records
  keep their numbers and words; "Older rows this list now holds" says which slice holds which.

## Why

The owner (29 Dec 2026) [O]: "Given not only the breadth and diversity of our radio features but the potential for more as well, I
think we are rightly poised for an excellent introduction to SIGINT and all of what that involves. We already have the basics with our
recon satellites, it's just we are not taking good advantage of what is right under our noses. So let's brainstorm! Include thematic
ideas from our other, up-and-coming, design documents too where you can and in addition to where we can integrate with those as well.
Also, try and think several generations ahead."

Then, refusing the first plan [O]: "At the moment when you have a recon satellite in orbit and a computer/server processing the
results, the notifications to the top-left of the screen are just SPAMMING you with notifications. We need some way of handling that
far better than what is the situation right now."

What reading the code and the records showed:

- **The ears are built.** Direction finding, the warning receiver, the listening post, the satellite's signals payload, the emitter
  list, the one link sum, the knowledge kit with its ways of learning.
- **There is almost nothing for them to hear** [C]. No code models how much a town, a raid party or a trader transmits, or when. The
  satellite's signals payload takes every station as always transmitting, and writes a 0.25 MB log that nothing reads. The listening
  post reads "busy" or "quiet" from a plan's stage, not from traffic. Ordinary radios are not on the emitter list; radars and jammers
  are.
- **What is told, is told far too often.** One save held 850 recon notices, 585 of them saying nothing had changed (Part 0).
- **The ideas were scattered** over about fifteen records, most on no design list, so the tools could not see them.

So this record gathers them into one design with one spine, and leaves a list of slices the owner can give a go to one at a time.

## The idea, and its five rules

Two ideas carry the rest:

1. **An intercept is a file.** The recon satellites made a picture a file that is stored, sent, worked up and traded (RS5). The
   signals payload's 0.25 MB log is already the first intercept file. Every ear should write the same file.
2. **A source can be spent.** Acting on what was heard can tell the other side they were heard. Two rows already say so in small
   ("noticed once used", CB4; "acting on it costs goodwill", MA29). Made general, it needs no dice.

| # | Rule | Where it comes from |
| --- | --- | --- |
| 1 | **Nothing is transmitted for the player's benefit.** Every intercept comes from a real event the game already holds: a plan's stage, a deal, a flight, a caravan leaving | "Honest data, not dice" [O, 15 Dec 2026] |
| 2 | **Listening tells who, what and why. It never adds, cancels or resizes a threat, and no ear gives more hours than its row on the warning ladder** | The storyteller keeps the clock [O, 6 Dec 2026]; RH7, RH8, RH14 [O, 23 Dec 2026] |
| 3 | **One of each**: one link sum, one emitter list, one place that hears towns (`TownEars`), one knowledge kit, one notice layer with its mail budget, one kind of desk work | The radio rules; the knowledge kit first [O, 15 Dec 2026] |
| 4 | **Using what is known can cost the source**, and the game says so before the player acts | CB4 and MA29, made general [A]; "Warn, with the reason" [O, card `si-spent`] |
| 5 | **Silence when nothing changed; what is told is gathered.** Each kind of news is one line and one report a batch, and only the urgent is told at once. An intercept is a file and a mark on the map, never a line of its own | The owner's refusal of the first plan [O, 29 Dec 2026] |

```mermaid
flowchart LR
    E[A real event: a plan's stage, a deal, a flight] --> L[Traffic ledger]
    L --> R{An ear in reach, on watch?}
    R -- no --> X[Nothing is made]
    R -- yes --> F[Intercept file in the store]
    F --> T[Reading traffic: busy, quiet, new, silent]
    F --> B[Breaking, by work, where it can be]
    T --> K[A fact in the knowledge kit, with its sources]
    B --> K
    K --> S[One gathered report a batch]
    K --> U[Use: a fix, a warning, evidence, a trade]
    U --> C{Could only one source explain it?}
    C -- yes --> W[The source may be spent]
```

## Part 0. Telling it without a flood (slice `si-nf-s1`)

**Built** on the owner's go (29 Dec 2026, by card: "Record first, flood as a slice"): [as built](#as-built-29-dec-2026).

### What was measured

In the owner's save of 29 Dec 2026, read with `python scripts/query-save.py sql` (read-only):

| Finding | Figure |
| --- | --- |
| Messages in the mailbox | 1,002 (the cap, "How much mail is kept", is 1,000) |
| Of those, recon work-ups, each also shown as a line at the top of the screen | 850 |
| Saying "Nothing has changed since the last picture" | 585 |
| Reporting something new or gone | 46 |
| First looks at a place | 220 |
| Quick looks, read before their whole picture | 128 |
| Average length of one line | 253 characters; the longest 506 |
| Read | 2 |

### Why it happens [C]

- A recon satellite takes a wide look of every place in its strip, for each sense it carries (`ReconCamera.cs`).
- Every picture that reaches the store queues a work-up by itself (`ReconWorkUps.Look`; the owner's card of 13 Dec 2026, "Automatic,
  plus by hand").
- Every finished work-up sends a notice of the kind "recon work-ups" (`ComputerJobs.Finish`). The kind is routine, so the notice
  layer shows a line and keeps a report (`NoticeRule.Usual`, `MailNotices.Keep`), also when nothing changed.
- **A second fault.** The mailbox lets go only of mail that is read (`MailboxRule.ToLetGo`) and takes a new routine letter only
  while there is room (`MailboxRule.Takes`). Reports sit in their own quiet folder, which is why the Inbox looks empty of them, but
  they count toward the cap. With 848 unread reports the box is full, so by the code new routine letters are refused. This was read
  in the code and counted in the save; it was not seen happening in play.

### The rows

| # | Row | What it is | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| SI56 | **Nothing new, nothing said** [O] | A reading, by computer or by eye, that matches the place's last mark sends no notice. The mark's date and the radio log still update | Less than today | None; no setting |
| SI57 | **One line and one report a batch** [O] | Readings that show something new, something gone or a first look are kept as news on the place's mark, then told together: one line, one report in the mail with a line for each place | Two small saved fields on a mark; no new saved list | None |
| SI58 | **Told when the computers finish** [O] | When no work-up is queued at that home, or 6 hours [A] after the oldest untold news. Looked at in the recon look that already runs each 250 ticks, behind one flag | One flag check; a walk of the home's queues only while news waits | None |
| SI59 | **Urgent is never held** | A town gathering for an attack, or a mover heading for a home: told at once, as a letter, as today | None | None |
| SI60 | **Quiet track predictions join the report** | Every mover is still reported (the owner's card of 13 Dec 2026, "Every mover, loud if coming"), as a line of the report | None | None |
| SI61 | **A gathered notice belongs to the notice layer** | One call sends a headline, its lines and several places to jump to. Any system may use it; the daily summary (SI33) is this same call. The headline's wording rule is game-free, in `NoticeRule` | Nothing between notices | None |
| SI62 | **A computer's job may finish silently** | A job's worker may say there is nothing to tell | None | None |
| SI63 | **Reports keep their latest 50 of each kind** [O; 50 is A] | Older reports of a kind go by themselves, read or not; a pinned one stays. Said once, in a message, the first time old ones go. `MailboxRule.BeforeTheLast` already does the sum | One count when a report arrives | Medium: it removes mail by itself. A constant, not a setting, unless the owner asks for one |

**The four questions.** It **lets** a player leave a satellite and a server running without the screen filling. It **stops** reports
from crowding letters out. It **changes** what silence means: no line now means nothing changed, so the report's headline always
gives the count read. **Noticed by** the player alone; nothing in the world changes.

**Words** [A, for the owner to revise]: "Recon: 14 pictures read. Changes at 2 places, 3 places seen for the first time." With
nothing new at all there is no line.

**Not a new screen**, so the seven lines for a screen do not apply: the report is ordinary mail.

### What the build changes

- **Framework**: `src/PhobosFramework/Notices/PhobosNotices.cs` (the gathered send), `Rules/NoticeRule.cs` (the headline),
  `Computing/ComputerJobs.cs` (a silent finish), `Mail/MailNotices.cs` and `Mail/PhobosMail.cs` (the latest 50 of a kind). All are
  files of the core that two mods already use; run `python scripts/framework-homes.py check` first.
- **Signals and Society**: `Recon/ReconPictures.cs` (`ReadAs` keeps news on the mark instead of telling), a small `ReconNews` beside
  it that settles a batch, `Recon/ReconWorkUps.cs`, `Recon/ReconTracks.cs`, `Defs/Recon.xml`, its Keyed texts.
- **The guide's recon chapter**, in the same commit.
- **Test rows it takes back**: 2408 (worked up), 2409 (nothing changed, what changed), 2259 (read by eye), 1221 (mail let go), and
  the track-prediction row. New rows come with their claims.
- **Versions.** The parked handoff `rw-s6` names version numbers in its files. Read its landing script before taking a number, and
  take a claim on each number used.
- **No setting is added, removed or given a new default.**

### As built (29 Dec 2026)

Framework 0.978.0, Signals and Society 0.591.0. Its test rows are 3416 to 3422.

| Row | As built |
| --- | --- |
| SI56 | **Things are compared, not lines of text, and across every sense at a place** [A]. A thing is gone only when the picture would have shown it had it been there (`ReconNewsRule`, game-free). Before, a quick look called half a place gone and the sharp picture after it called the same half new |
| SI57 | What is told is the difference since the last report, kept on the marks (`ReconNews`). So one thing is told once however many pictures show it, and a thing that came and went between two reports is not told of [A] |
| SI58 | As designed: nothing queued at that home, or six hours [A]. **Pictures a colonist reads are held the same way** [A], while one of them is at it |
| SI59 | A town gathering for an attack was already told by its own letter and still is. A group heading for a home is told at once, **once each time it is seen**: pictures by two senses within an hour are one sighting [A] |
| SI60 | A group being followed is a line of the report the first time, and again only when its course changes [A]. One pictured but not followed is told of only at the last place it was pictured [A]: 51 of the 220 first looks in the owner's save were groups on the move, each at a place of its own |
| SI61 | `PhobosNotices.Gathered`, with `NoticeRule.Headline`. The report's button lists its places |
| SI62 | An empty line from a job's worker means nothing to tell; null still gives the plain words |
| SI63 | 50 [A], in `NoticeRule.KeptOfAKind`. It holds for every kind of report, not recon alone. Old ones go in the first hour after loading, and one message says so |

**What a player may not expect.** A close look they asked for that finds nothing new is silent too, and so is a first look that finds nothing; the
radio log has both. **The count in the headline** is every picture read at that home since its last report, quiet ones too.

**Words** [A, for the owner to revise]: "Recon: 14 pictures read. Changes at 2 places, 3 places seen for the first time, 2 groups on the move followed."

**A save from before it** kept only the marks' lines, so what a mark knew is worked out from them at its next picture. At worst, one thing that had already gone goes untold once.

### Other kinds that could flood next [C]

"Home's store full" tells once for every file refused (`DataStore.cs`), and launch telemetry tells line by line. Neither floods
today. Each takes the gathered notice the next time it is worked on, as the notice layer's own pace rule says (NT6).

## What the game holds today, that this draws on

| Built today | Where [C] | What it lacks for this |
| --- | --- | --- |
| The emitter list, one model | `Phobos.Framework.Emitters` | Radios are not on it; its `Listens` use has no user |
| One link sum, one way too | `LinkBudgetService.EvaluateOneWay` | Nothing |
| Direction finding (EW12) | `src/PhobosRadio/Services/DirectionFinding.cs` | Over the world it hears only radar sites. It files facts under the player's faction, as the player's sonar does, while plans use the Colony |
| The satellite's signals payload (RS4) | `ReconPictures.Listen` | Takes all as always transmitting; its log is read by nothing; not joined to direction finding; Picture fusion leaves it out |
| The listening post | `MastListening.cs`, `TownEars`, `ListeningPostRule` | Busy or quiet only, from the plan's stage |
| The knowledge kit | `GameComponent_PhobosKnowledge`, `PhobosWayOfLearningDef` | How sure a fact is, is written only by direction finding; nothing grows stale |
| Code books for mail (ML28) | `CodeBooks.cs` | No capture, no breaking; mail only |
| Who hears our mail | `MailEyes` | Real hearing for each hop, then a roll; off |
| Hunting our emitters | `EmitterHunt`, `JammerHunters` | A flat distance and loudness, not the link sum |
| Jamming knows its jammer | `JamFields.Covering` | The message leaves out who and where |
| Desk work on a computer | The computers kit's jobs, `DataFileKind` | No intercept kind, no breaking job |
| Passive sonar bearings | `SeaFinding.cs` | A pattern to copy for bearings over the world |

**Traced on 29 Dec 2026** (it was the one inference here): enemy radar sites are in use only when "Enemy air defences fire at your
aircraft" (with Vehicle Framework) or "Help from other factions can be shot down on its way" is on [C], and both start off. **So with the
usual settings the world's direction finding has nothing to hear.** The owner plays with both on: their save holds ten watch stations.
[How it was checked](signals-intelligence-slices.md#what-was-checked-first).

## The rows

Each row says whether it is new or which older row it is, and its generation (G; 1 is soonest). **Cost and risk are given for each
part below its table**; each sketch's four questions are answered in full when its slice is planned, as every design here must be
before it is built.

### A. What is on the air

| # | Row | What it is | New, or which row | G |
| --- | --- | --- | --- | --- |
| SI1 | **The traffic ledger** | One list for the world of who sent what kind of traffic, when, on which band, from where to where. Written only when something happens (a plan changes stage, a deal is struck, a flight calls a tower, a caravan leaves), never by a clock. Capped, the oldest dropped. **Trade is read from the deals the game keeps already, never copied** [O, card `si-ledger-deals`] | New. Replaces RS4's "always transmitting" and the listening post reading a plan's stage. NS2 and the owner's card N1 ("By real events") already say this of numbers stations | 1 |
| SI2 | **Kinds of traffic are data** | Each kind is a Def: its band, how long it is, how it is protected, what reading it can teach. A modder adds a kind with no code | New, in the knowledge kit's shape | 1 |
| SI3 | **Ordinary radios can be heard** | A town's set, a raid party's, a caravan's, ours: an emitter only while the ledger says it is sending, so the list stays short | NR4, NR6, NR7, NR10; RN29 (built) made wider | 1 |
| SI4 | **What machines give away** | A town's halls make noise as our machines do; a busy works sounds different from an idle one. A network on the power lines leaks | New use of machine noise; CK26. Real parallel: TEMPEST [S] | 3 |
| SI5 | **The cheapest ear is their newspaper** | Their paper, and its front page read on the air, are sources too: free, open, late, and silent on what shames them; never false [O, 30 Dec 2026]. [Built](../mail-and-data/colony-gazette.md#the-towns-own-papers-the-owners-answers-and-the-build-gz27-to-gz31-30-dec-2026) | FA86 and the towns' own papers (GZ27 to GZ31), joined | 1 |

**Cost:** the ledger is written on events only and capped for each faction [A: 200 entries, to be measured]; nothing ticks. **Risk:**
none to the player; it is watch only until read. **Four questions:** it **lets** every ear hear something true; **stops** the
pretence that all transmit always; **changes** what the satellite's log holds; **noticed by** nobody until a slice reads it.

### B. Ears

| # | Row | What it is | New, or which row | G |
| --- | --- | --- | --- | --- |
| SI6 | **The intercept desk** | A station upgrade and a "listening watch": someone sits a band and a kind. Numbers stations and scanning the bands become kinds of watch at it, not screens of their own. **A net once heard can be followed** from band to band [O, card `si-desk-follow`]. **It is named after five of its calls, or one file read** [O, card `si-desk-names`] | NS3 and RE1, joined. Real parallel: the wartime volunteer interceptors, radio amateurs listening from home [S] | 1 |
| SI7 | **An intercept is a file** | Band, time, length, strength, bearing if any, protection, and the event it came from, hidden until read. **It says whether somebody was listening when it was made**, since a call in clear is then read at once [O, card `si-desk-clear`]. Stored, sent and traded as a picture is | A new `DataFileKind`; RS5's idea | 1 |
| SI8 | **Every ear writes the same file** | Desk, listening post, satellite, aircraft gear, boats, the submarine's mast | RC22's as-built note, "nothing is kept at the mast", changes. Aircraft finders and the Prowler's ears are built (JS11, JS24) | 1 |
| SI9 | **The satellite's log feeds direction finding** | A pass gives a rough place; bearings close in. The same piece the stack beacon needs (SV112, SV113) | RS4's own "not yet"; shares code with `sv-s6`, which writes it for any transmitter [O, card `si-sat-hears`] | 2 |
| SI10 | **A net of finders** | Two masts far apart fix a far station on shortwave; a client town's mast counts | EW12 over the world. Real parallel: HF direction-finding nets [S] | 2 |
| SI11 | **The great ring** | A very large circular aerial array, a building on the scale of the huge telescopes: bearings on shortwave from across the world | New. Real parallel: Wullenweber arrays [S; their accuracy figures unverified] | 3 |
| SI12 | **One sensor tells another where to look** | A heard station asks for a picture on the next pass; Picture fusion gains the signals layer | New. Picture fusion leaves the signals log out today [C] | 2 |
| SI13 | **A listening pallet** | Rolls on to the C-27J as the ramp bombs do; a crewless aircraft carries a small one | New; the ramp pallets' pattern | 3 |
| SI14 | **A trawler that never fishes** | A working boat fitted with aerials, sitting off a coast for days | New. Real parallel: Soviet intelligence trawlers [S] | 3 |
| SI15 | **Her mast off their coast** | The submarine at mast depth listens where no boat may sit. Being caught there is built (slice `sub-wm-s4`) | New use of the submarine's world rows. Submarines are widely said to have done this in the Cold War; no source was read [unverified] | 3 |
| SI16 | **A tap on a cable** | The one ear that hears what never goes on the air. One line only: it belongs to the Seabed Crawler, which stays out of view until the owner says | New. WL18 (built) already says a cable cannot be listened to "without going down to it". Real parallel: Operation Ivy Bells [S] | 5 |
| SI17 | **Beams leak upward** | A microwave link's beam overshoots its dish; a high satellite in the right place hears it | New; DL31. Real parallel: the Rhyolite satellites [S] | 4 |
| SI18 | **The listening forecast** | Shortwave reaches far at night, VHF only nearby; the desk shows when each net can be heard, from the propagation already modelled | A new screen on built sums | 2 |
| SI19 | **Friends who listen for us** | A client town hosts a station; a treaty term shares what each side hears | A new term. Real parallels: Central Bureau, FRUMEL, Pine Gap [S] | 4 |
| SI20 | **Who is jamming us, and from where** | The jam message names the jammer's faction and bearing, which the code already knows | `JamFields.Covering` | 1 |

**Cost:** an event asks only the ears whose watch is set on that band and kind; no intercept is made for an ear out of reach; one
link sum for each such ear and event. **Risk:** low; an ear abroad (SI13 to SI15) can be found and held, as her boat already can.
**Four questions:** it **lets** the colony place and keep what it hears; **stops** nothing; **changes** the listening post and the
satellite from telling to filing; **noticed by** whoever finds an ear in their water or their sky.

### C. From noise to words

| # | Row | What it is | New, or which row | G |
| --- | --- | --- | --- | --- |
| SI21 | **Honest levels of protection** | In clear; code words; a code book; a cipher machine; a one-time pad, which is never broken. Each faction's level follows its technology and industry | CB2, CB3 and ML28, made general | 2 |
| SI22 | **Knowing a net** | Hours listened to one net teach its call-signs, its schedule and its operators' hands. A changed hand is news | RC19, SV59, `sv-s15`, GN48 | 2 |
| SI23 | **A set has a fingerprint** | Each transmitter is slightly off in its own way, so a known radar or radio is recognised when it moves | New: no older row | 4 |
| SI24 | **Breaking is work** | A job on a computer, as research help is. It needs depth (many intercepts on one key) and cribs from honest data: the real weather that day, a flight plan the colony filed, a price it saw. A faction short of industry reuses pads | CK32's "own record"; CK39. Real parallels: Venona, "gardening" [S; details unverified] | 3 |
| SI25 | **Keys change, books are captured** | A key lasts a quadrum. A book taken in a raid, from a wreck or from a prisoner reads that quadrum's traffic | CB2 to CB6 | 3 |
| SI26 | **Old logs pay later** | A year of unread intercepts becomes readable the day a book is captured: a reason to keep them | NS5; a long affair | 3 |
| SI27 | **People who read** | A colonist who knows a faction's speech reads faster; so does a prisoner turned, or a stored mind | `sv-s19` | 3 |

**Cost:** breaking is a computer job, so it costs what jobs cost and nothing else. **Risk:** medium; it can show a raid's aim or a
hall's order before any other source. **Four questions:** it **lets** captured
books and computers earn their keep; **stops** nothing; **changes** "sealed cannot be heard" to "cannot be read without the book"
[O, card `si-sealed`]; **noticed by** a faction whose book is used carelessly (SI39).

**Words are given, by work** [O: "Words, by work", card `si-words`]: only at the desk, and only for traffic whose protection was broken
by long work or by a captured book. A one-time pad is never broken, only captured. The listening post still hears busy and quiet alone.

**A call in clear has no protection to break** [O: "At once if somebody was at the desk, else by work", card `si-desk-clear`]: the listener who
heard it knows its words, so its file is read the moment it is made. What a mast, a satellite or an aircraft recorded with nobody at the desk
still has to be read there, as a short job. So this changes nothing for code words, code books and ciphers.

**A sealed message is heard, and read only with the book** [O, card `si-sealed`]: without the book its sending is noticed and nothing
more; a book taken in a raid, from a wreck or from a prisoner reads that quadrum's sealed traffic. **It holds for the colony's own
sealed traffic too**, if one of its books is taken, but only with "Others deal as you do" on, which starts off.

### D. From words to knowledge

| # | Row | What it is | New, or which row | G |
| --- | --- | --- | --- | --- |
| SI28 | **One rule for reading traffic** | Busy, quiet, a new net, a net gone silent: one sum for every ear, on the ledger. No words needed. **A line goes out when luck alone would do it less than 1 time in 50; a net of orders is told at once, as a letter, from less than 3 in 20** [O, card `si-desk-sure`] | RC19, NS4, VL20 and `PlanSigns`, joined. Replaces RE9's roll | 1 |
| SI29 | **The net picture** | Who talks to whom, how often: a drawing of a faction's shape. Two factions "at war" who talk every night are evidence of something | New | 3 |
| SI30 | **Their forces, by ear and eye** | Heard units and pictured units joined into one list for each faction | FA22, FA26 | 3 |
| SI31 | **Sureness is arithmetic** | Each fact says which sources support it and how old they are. Two kinds of source agree: surer. Nothing new for a season: staler | Fills the kit's "how sure" | 2 |
| SI32 | **The analyst's day** | Reading is work for a person or a computer job; a persona core does it tirelessly | CK10, CK24 | 3 |
| SI33 | **One daily summary** | One notice a day at most, through the notice layer and the mail budget: what changed, how sure. Made with the gathered notice of SI61, never a second mechanism | The radio rule on unasked letters | 2 |
| SI34 | **The signals room** | Desk, store and map table in one quiet room. Machine noise already makes its siting matter | New; a room role | 3 |
| SI35 | **One name for "what the colony knows"** | Direction finding and the sonar file under the player's faction, plans under the Colony. One identity, with a conversion for saves | A fault in waiting [C] | 1 |

**Cost:** sums run when a report is made or a page is opened, never on a clock. **Risk:** none. **Four questions:** it **lets** the
player trust a figure for how sure a thing is; **stops** two stores disagreeing; **changes** nothing in the world; **noticed by**
nobody outside.

### E. Using it

| # | Row | What it is | New, or which row | G |
| --- | --- | --- | --- | --- |
| SI36 | **New rows on the warning ladder** | A satellite pass, an aircraft's warning dome, geophones: one row each, each with a most: **8 hours, 6 and 1** [O, card `si-ladder`]; the longest wins, never added | RH17 | 2 |
| SI37 | **A fix is an aim point, with an age** | A fixed station can be given to an attack run or to launch control; the screen says how old the fix is | MA30. Real parallel: the interception of Yamamoto's flight [S] | 3 |
| SI38 | **Evidence you can show** | An intercept laid before a faction: a treaty broken, a tube loaded that was declared empty | New; EB6 (built) is the model. The launcher treaties of `sub-wm-s6` | 4 |
| SI39 | **Spending a source, and cover stories** | Before the player acts on something only one source could know, the game says so. Fly a scout past first and they blame the scout. **The warning gives its reason**: which source it would give away, and what would cover it; the player may go ahead [O, card `si-spent`] | CB4 and MA29, made general. Real parallel: the Zimmermann telegram's second copy [S] | 3 |
| SI40 | **The economic ear** | Prices, shortages and orders heard before they are news | Idea 4 of the fleet ideas; IN48 | 3 |
| SI41 | **Rescue, and prey** | Distress calls placed by ear: a pilot down, a stack's beacon, a truck's mayday | RN29 (built), `sv-s6`, `sv-s22` | 2 |
| SI42 | **Warning of the sky** | A flight's calls to its own towers, heard, say an air raid is forming | New; AZ3's calls on entry (built) are the model | 3 |
| SI43 | **Intelligence as goods** | A fix, a net picture or a broken key given, traded, **sold for silver** [O, card `si-pay`] or owed | New: no older row | 4 |

**Cost:** none of its own. **Risk:** medium for SI36 (it lengthens warning, inside the ladder's rule) and SI37 (it aims weapons);
both are the player's own acts. **Four questions:** it **lets** knowledge do work; **stops** nothing; **changes** how long a raid's
warning can be, never whether it comes; **noticed by** a faction that sees its secrets acted on.

**Silver for what is known** [O: "Silver too", card `si-pay`; the agent leaned to goods and favours only]. Intelligence is a trade good
like any other, with a price. The agent's worry was silver made from nothing, so the plan of `si-s15` starts from these [A, for the
owner to revise]:

- **A faction buys a thing once**, and never what it knows already. The knowledge kit holds who knows what.
- **The price follows what it is worth to that buyer**: how sure it is and how old (SI31), and whether it is about an enemy of theirs. What
  does not touch them is worth nothing to them.
- **The town pays from the silver it really has.** One that is short offers goods, first refusal or a favour instead.
- **Selling is an act like any other**: where only one source could explain it, the warning of SI39 comes before the sale.
- **Research is not changed by this**: work done for a town is still paid in goods and favours, never silver (RW15, the owner's choice).

### F. Keeping ours

| # | Row | What it is | New, or which row | G |
| --- | --- | --- | --- | --- |
| SI44 | **"What we leak"** | One page: every emitter of ours, how far it carries, who could hear it. And a home's quiet hours | EW15, RS22's quiet radios, RN35 | 2 |
| SI45 | **Sealing more than mail** | A code book for each network, carried by hand to each end [O, 13 Dec 2026]. Getting keys to far places is a journey | CB5, NS6 | 3 |
| SI46 | **Wire, beam and burst** | Three honest ways to be hard to hear: a cable, a narrow beam, a very short sending | DL31. The cable (WL18) and hopping (EW23) are built | 3 |
| SI47 | **Our trade calls can be overheard** | The owner's pick of 1 Dec 2026, designed here. Their acting on it is an attack of their own choosing, behind FA40's setting, off | Idea 2 of the fleet ideas; `fa-s7` | 3 |
| SI48 | **Their ears are things in the world** | A listening post, a trawler, a satellite of theirs: found, pictured, jammed, struck or fed. Replaces the roll in `MailEyes` and the flat distance in `EmitterHunt` | What is left of EW15; NR11; OB11's listening posts. Replaces ML27's roll | 4 |
| SI49 | **Finding a listener by its receiver** | A receiver gives off a faint tone of its own; very close, it can be found | New. Real parallel: Operation RAFTER [S; mostly one memoir, unverified] | 5 |

**Cost:** SI44's page is drawn when opened. **Risk:** high for SI47 and SI48, which let others act against the colony: both off
unless "Others deal as you do" is on [O, 29 Dec 2026: "Design both sides, theirs off"]. **Four questions:** it **lets** the player
see and shrink what the colony gives away; **stops** dice deciding who heard; **changes** enemy listening from a roll to a place
that can be found; **noticed by** every faction with an ear in reach.

### G. Deceiving, and being deceived

| # | Row | What it is | New, or which row | G |
| --- | --- | --- | --- | --- |
| SI50 | **Dummy nets** | False traffic costs power, sets and an operator's hours, and shows as a real net to anyone listening | NS7, VL11 | 4 |
| SI51 | **Decoys that look and sound right** | A canvas radar with a transmitter. A picture and an intercept that agree are believed | EW15, RD24. Real parallel: the Ghost Army [S] | 4 |
| SI52 | **A captured net** | With their book and their set, a false order can delay a raid, never cancel it | NR8; the storyteller rule | 4 |
| SI53 | **The radio game** | A captured radioman, or a stored mind, keeps sending under the colony's hand | Faction attacks, generation 4. Real parallel: the Englandspiel [S] | 5 |
| SI54 | **False beacons** | A navigation signal that lies | New; waits for the navigation signal of `f35-s15` | 5 |
| SI55 | **We can be fooled too** | Their dummy nets raise the colony's sureness wrongly; only a second kind of source catches it | New. Real parallel: the Gulf of Tonkin intercepts [S] | 5 |

**Cost:** a dummy net is ledger entries like any other. **Risk:** high; every row here is off unless its own setting is on, and SI55
also needs "Others deal as you do". **Four questions:** it **lets** the player lie on the air at a real cost; **stops** nothing;
**changes** what a raid's commander believes, so its hour, never its coming; **noticed by** a listener who checks with a second
source.

## Generations ahead

| Generation | Name | What the player gains | Rows |
| --- | --- | --- | --- |
| 0 | **Tell it without a flood** | Recon results as one line and one report; reports that cannot fill the box | SI56 to SI63 |
| 1 | **Keep what is heard** [O: first] | The world's traffic is real; every ear writes a file; busy and quiet come from traffic | SI1 to SI3, SI5 to SI8, SI20, SI28, SI35 |
| 2 | **Know the nets** | Places from bearings and passes; sureness; one daily summary; what we leak | SI9, SI10, SI12, SI18, SI21, SI22, SI31, SI33, SI36, SI41, SI44 |
| 3 | **Read it, and reach further** | Breaking as work; the net picture; ears on aircraft and boats; spending a source | SI4, SI11, SI13 to SI15, SI24 to SI27, SI29, SI30, SI32, SI34, SI37, SI39, SI40, SI42, SI45 to SI47 |
| 4 | **Liars and hunters** | Their ears as things; dummy nets and decoys; evidence and trade; fingerprints | SI17, SI19, SI23, SI38, SI43, SI48, SI50 to SI52 |
| 5 | **The strategic level** | The radio game; orders doubted (`f35-s16`); other planets; cable taps | SI16, SI49, SI53 to SI55 |

**What generation 1 must already hold, so no later one needs a rewrite:**

| Later need | So generation 1 does this |
| --- | --- |
| Breaking, fingerprints | An intercept keeps plain numbers (band, time, length, strength), never only a sentence |
| Spending a source | Every fact records which sources could explain it |
| Their ears, and being fooled | The ledger never asks whose traffic it is: ours goes in the same way as theirs |
| Modders, other mods' factions | Kinds of traffic and levels of protection are Defs from the first slice |
| Speed | Nothing ticks. The ledger is written on events and read when a watch, a pass or a job asks |
| Notices | Rule 5: every later ear files and marks; the gathered notice tells |

[The ledger's plan](signals-intelligence-slices.md#what-later-generations-find-ready) says, generation by generation, which of its fields each need rests on.

## The grim side

Offered once, under the fine chemicals' dealings rules [O, 24 Dec 2026], and not asked again: a decent way always exists and costs
more; the cruel way wins on speed; each dark act has its own setting; a deed is known only by who really saw it; "Others deal as you
do" starts off.

| Dark act | The decent way, which costs more |
| --- | --- |
| The radio game with a captured radioman or a stored mind (SI53) | Read their traffic by long work |
| Telling raiders a rival's convoy times | Sell the rival a warning |
| Holding a heard secret over someone | Trade it openly as evidence (SI38) |
| Saying nothing of a raid on a friend, to protect a source | Warn them through a cover story, which takes a flight and a day |
| Listening to friends and clients | Ask for a sharing term (SI19) |
| Answering a distress call to rob it | Answer it to help |
| A false distress call as a lure | None: it is simply cruel, and off |
| A gift with a listener in it. Real parallel: the carved seal given to an ambassador in 1945 [S] | A hosted station, asked for |

## Thought through ahead

| What could go wrong | What the design does about it |
| --- | --- |
| Speed slipping back | The ledger is capped; an event asks only ears on watch for it; every row states its cost before it is built, as the radio rules require |
| A power cut during a save | The ledger and the files are ordinary saved lists, each with an entry in `config/save-lists.json`, so `query-save.py lists` reads them after a bad save |
| Mods that add factions; a player with none of our other mods | A faction with no Def of its own takes a level of protection from its technology level. With no ears built, nothing is computed |
| The game changing | Traffic is written from our own events (plans, deals, flights), not from patches on the game's raid code |
| Secrets on screen | An intercept's true event stays hidden until read. "Never show what a crew could not know" [O, 10 Nov 2026] holds for every screen here |
| Dice returning | ML27 and RE9 still roll. SI48 replaces the first with real ears, SI28 the second with real traffic |
| The storyteller | Rule 2. A false order delays; nothing here cancels or adds |
| People in new bodies | A known operator's hand (SI22) follows the mind, not the body |
| A player who cannot hear well | Every reading is shown, never only sounded: the waterfall, a bar for traffic, a word for sureness |
| Too many notices | Rule 5. It has already happened once (Part 0) |

## What each other record gains

| Design | What it gives this | What this gives it |
| --- | --- | --- |
| Recon satellites (`recon-satellites.md`) | The first intercept file; passes; Picture fusion | Its signals payload becomes true (SI1), read (SI28) and joined to bearings (SI9); its work-ups stop flooding (Part 0) |
| The notice layer (`notices.md`) | One loudness for each kind | The gathered notice (SI61) and the latest 50 of a kind (SI63) |
| Strategic submarine (`strategic-submarine-world.md`) | A hidden ear (SI15); being held in others' water | Evidence for the launcher treaties (SI38) |
| The F-35B and the gunship (`vehicle-f35b-signature-sensors.md`, `vehicle-ac130u.md`) | Listening gear aloft; a jam-or-listen choice | Fixes as aim points (SI37) |
| Ramp bombs and the C-27J | The pallet pattern | A listening pallet (SI13) |
| Launch control (`launch-control.md`) | The waterfall; ascent telemetry (`lc-s8`) | Other factions' launches heard by their telemetry, as one more kind of traffic |
| Signal delay (`signal-delay.md`) | Delay on the colony's clock [O, 29 Dec 2026] | Listening across delay: what is heard is already old, and the screen says how old |
| Computers kit (`computers-kit.md`) | Jobs, files, the store | Its "Security" record (CK32) is Part C here |
| Faction attacks (`faction-attacks.md`) | Plans with stages; what each side knows | A truer source for what each side knows; commanders (`fa-s8`) whose hands can be known (SI22) |
| Client states, wars and territories (`client-states-wars-diplomacy.md`) | Friends, treaties | Hosted stations and a sharing term (SI19); hidden dealings seen in a net picture (SI29) |
| World industry (`world-industry.md`) | Halls that order by air (IN48) | The economic ear (SI40) |
| Altered Carbon tie-ins (`altered-carbon-plans.md`) | Stored minds; the stack beacon | A mind that reads (SI27); a changed hand on a known net (SI22); satellite hearing written once (SI9) |
| Genomes (`genomes.md`) | A genome sent "sealed or heard" (`gn-s3`) | "Heard" is an intercept file like any other (SI7) |
| Research, letters and payback (`research-letters-and-payback.md`) | Rounds overheard (`rw-s22`); long affairs | Old logs as a long affair (SI26) |
| Airmanship (`airmanship.md`) | A Mayday on guard, heard by the one link sum (AM3, built) | Distress placed by ear (SI41) hears only a crew that called: since AM10 (29 Dec 2026) a crew may keep silent, and then there is nothing to place |
| Numbers stations, air zones, raiders' radios | Their open rows | A place on a list |
| Machine noise; the huge telescopes | Noise by layer; very large aerials | The signals room's siting (SI34); the great ring (SI11) |

## Earlier choices this presses on

Nothing is reversed by this record. Each is named so the owner can refuse it.

| The owner's earlier choice | Date | What this would change |
| --- | --- | --- |
| The listening post hears "how busy a town's net is, never what is said" (RC19) | 22 and 23 Dec 2026 | Still true at the post. Words come only from the desk, by work [O, card `si-words`] |
| "Nothing is kept at the mast" (RC22's as-built note) [A: the agent's simplification then] | 23 Dec 2026 | The mast writes a file |
| Numbers stations: "By real events"; "Logs, then a pad"; "Orders and deception" (cards N1 to N3) | 15 Dec 2026 | Kept, all three. The pad stays the one thing never broken, only captured |
| The warning ladder: each source's most, the longest wins | 23 Dec 2026 | Kept. New rows only, as RH17 foresaw: a pass 8 hours, a dome 6, geophones 1 [O, card `si-ladder`]. The listening post's 12 stays the longest |
| Spies "as sketches only" (card `sv-spies`) | 27 Dec 2026 | Kept: Part G is sketches |
| Enemy listening as high risk, off (EW15) | 27 Nov 2026 | Kept: SI48 is off unless "Others deal as you do" is on |
| Eavesdropping on trade calls, picked | 1 Dec 2026 | Designed (SI47) |
| "Overheard": "Yes, switched on" (MA29) | 7 Dec 2026 | Becomes part of SI39; its switch stays on |
| Wireless unsealed follows the plain-mail setting; sealed cannot be heard | 13 Dec 2026 | "Cannot be heard" becomes "cannot be read without the book" [O, card `si-sealed`] |
| Work done for a town is paid "in goods and favours, never silver" (RW15) | 29 Dec 2026 | Kept for research. Intelligence may be sold for silver as well [O, card `si-pay`] |
| "Noise is noise" | 27 Nov 2026 | Kept: jamming hides traffic from our own ears too |
| Track predictions: "Every mover, loud if coming" | 13 Dec 2026 | Kept in substance: every mover is reported, as a line of the batch's report (SI60) |
| The mailbox: an unread letter never goes; a cap "quite reasonably high" | 4 Dec 2026 | Changed for reports only, by the owner's answer of 29 Dec 2026 (SI63). Letters are as before |
| A routine notice is told by a quiet line (NT3) | 13 Dec 2026 | Kept: a gathered notice is one quiet line |
| Work-ups: "Automatic, plus by hand" and "Reads it, finds more" | 13 Dec 2026 | Kept. Only the telling changes |

## Choices

The owner's answers of 29 Dec 2026, with every option that was offered. The first listed in each was the agent's lean.

| Question | Options offered | The owner chose |
| --- | --- | --- |
| How much this record's session writes | Record, list and cards · those plus a mock-up page · those plus a plan for the first slice · the record only | **Record, list and cards** |
| Whether the list takes in the older rows on no list | Take them all in · only the ones about listening · take none in | **Take them all in** |
| How far the other side's listening is designed | Design both sides, theirs off · design ours only · both sides, theirs on | **Design both sides, theirs off** |
| Which part comes first | Keep what is heard · small wins first · what we leak first · the warning ladder's new rows | **Keep what is heard** |
| What a computer's reading of pictures tells | Changes only, gathered · everything, gathered · mail only, no lines · changes only, each its own line | **Changes only, gathered** |
| When the gathered one is told | When the computers finish · once a day · after each satellite pass | **When the computers finish** |
| The order of work | Fix the flood first, then the record · fix the flood only · record first, flood as a slice | **Record first, flood as a slice** |
| The old notices | A button, the owner's press · fold them once, with a message · leave them | None: the owner asked "Unless you mean the Board, there is no huge build up of email like that in the Inbox?", and the question was asked again with the Reports folder named |
| How reports are kept | Latest 50 of each kind · reports outside the cap, and a button · a button only · leave reports as they are | **Latest 50 of each kind** |

**Offered and not taken, kept for later:** a button on the Senders page, "Remove all mail from this sender"; a daily recon report at a set hour.

**The intercept desk's mock-up, also kept for later, was made the same day:** [the page](https://claude.ai/artifact/PZPukTwYD9BN2b2sL2FqNQ)
(private to the owner; its source is kept outside git, at `mockups/intercept-desk` in the owner's folder for project data). It shows SI6, SI7,
SI18 and SI28 (`si-s3`) on an invented region, by our own link sum. It is a drawing, not a build. What it found:

- **How a net picks its band decides what one listener can hear**: [the figures](signals-intelligence-slices.md#nets-and-bands).
- **"Too early to tell" has to be a word of its own**, beside busy, quiet, new and silent: four calls a day cannot tell busy from usual in an evening.
- **Most calls last 8 to 60 seconds**, so an hour of waterfall is mostly noise, and the list beside it matters more than the picture.

**The page differs from the owner's answers in one place**: it makes somebody read the day's calls in clear by desk work. By card `si-desk-clear` a
call that somebody heard at the desk is read at once. The page's other three choices (following a net, naming it, how sure to be) are as answered.

## The cards, and the owner's answers

Ten cards of this record, asked and answered on 29 Dec 2026: six with its first writing, four from the desk's mock-up. Every option offered is listed;
the first in each was the agent's lean. **None waits.**
An answer says how a slice is built, not that it may be: each still needs its own go.

**Two more, from the plan of `si-s1`, were answered the same day**: `si-net-band` and `si-ledger-deals`. [Their options and answers](signals-intelligence-slices.md#the-cards).

| Card | Question | Options offered | The owner chose [O] |
| --- | --- | --- | --- |
| `si-words` | May listening ever give the words of a message, or only how busy a net is? | Words, by work · never words · only what is sent in clear | **Words, by work** |
| `si-ladder` | The most warning a satellite pass, a warning dome and geophones may each give, in game hours | Pass 8, dome 6, geophones 1 · pass 6, dome 4, geophones 1 · pass 12, dome 8, geophones 2 · leave these three out | **Pass 8, dome 6, geophones 1** |
| `si-spent` | Should the game warn before an act that could give a source away? | Warn, with the reason · no warning · sources are never spent | **Warn, with the reason** |
| `si-sealed` | Can a sealed message be read with a captured book? | Heard, read only with the book · never heard, as now · noticed, never read | **Heard, read only with the book** |
| `si-pay` | May intelligence be sold for silver? | Goods and favours only · silver too · given, never traded | **Silver too**, not the agent's lean: what follows is under [E](#e-using-it) |
| `si-sat-hears` | May `sv-s6` write its satellite hearing for any transmitter? | Yes, any transmitter · no, beacons only for now | **Yes, any transmitter** |
| `si-desk-follow` | Should somebody at the intercept desk be able to follow one net from band to band? | Yes, once the net has been heard · no, one band at a time · yes, but only for somebody who knows the net | **Yes, once the net has been heard** |
| `si-desk-names` | When should the desk show which faction a net belongs to? | After five calls, or one file read · from the first call · only by reading a file, or by hours listened | **After five calls, or one file read** |
| `si-desk-clear` | Should a call sent in clear be read at once, or by desk work? | At once if somebody was at the desk, else by work · by desk work, a short job · at once, by whoever is listening | **At once if somebody was at the desk, else by work** |
| `si-desk-sure` | How sure must the desk be before it tells you that a net has changed? | 1 in 50 for a line, 3 in 20 for orders · 1 in 50 for both · 3 in 20 for both | **1 in 50 for a line, 3 in 20 for orders** |

## Slices

The list is `config/designs/si.json`. `si-nf-s1`, `si-s1`, `si-s2` and most of `si-s3` and `si-s4` are built; the rest are sketches.

| Slice | Name | Rows of this record |
| --- | --- | --- |
| `si-nf-s1` | Recon results told once: changes only, gathered; reports keep 50 of a kind | SI56 to SI63 |
| `si-s1` | Keep what is heard: the ledger and its kinds, watch only ([built](signals-intelligence-slices.md#the-traffic-ledger-slice-si-s1-29-dec-2026), 30 Dec 2026) | SI1, SI2, SI35 |
| `si-s2` | An intercept is a file, and every ear writes it ([built](signals-intelligence-slices.md#intercept-files-slice-si-s2-30-dec-2026), 30 Dec 2026) | SI3, SI7, SI8, SI20 |
| `si-s3` | The intercept desk, and one rule for reading traffic ([built](signals-intelligence-slices.md#the-intercept-desk-slice-si-s3-30-dec-2026), 30 Dec 2026) | SI5, SI6, SI18, SI28 |
| `si-s4` | A satellite hears, bearings close in ([built](signals-intelligence-slices.md#where-they-send-from-slice-si-s4-30-dec-2026), 30 Dec 2026; RN42 left out) | SI9, SI10, SI12 |
| `si-s5` | Sureness and the daily summary | SI31, SI33 |
| `si-s6` | Levels of protection, and knowing a net | SI21, SI22, SI27 |
| `si-s7` | Breaking as work; keys and captured books; old logs | SI24 to SI26 |
| `si-s8` | The net picture, their forces, the analyst, the room | SI29, SI30, SI32, SI34 |
| `si-s9` | New ladder rows; fixes as aim points; the sky | SI36, SI37, SI42 |
| `si-s10` | Spending a source; evidence | SI38, SI39 |
| `si-s11` | What we leak; sealing more; our calls overheard | SI44 to SI47 |
| `si-s12` | Their ears in the world | SI48, SI49 |
| `si-s13` | Reach: pallet, trawler, her mast, the ring, hosted stations | SI11, SI13 to SI15, SI17, SI19 |
| `si-s14` | Fingerprints; what machines give away | SI4, SI23 |
| `si-s15` | The economic ear; rescue; intelligence as goods | SI40, SI41, SI43 |
| `si-s16` | Deceiving and being deceived | SI50 to SI55 |
| `si-s17` | The cable tap, out of view with the Seabed Crawler | SI16 |

## Older rows this list now holds

Taken in by the owner's answer of 29 Dec 2026 ("Take them all in"). **Each row keeps its own record, number and words**; the slice
named here is where it is planned and built. Every row was read again in its record on 29 Dec 2026 before being placed.

| Slice | Older rows it holds | Their record | As it stands there |
| --- | --- | --- | --- |
| `si-s2` | NR4, NR6, NR7, NR10 | [Raiders' radios](npc-radios.md) | Built in part (Radio 0.609.0 and 0.612.0) |
| `si-s3` | NS1 to NS4, NS8 to NS10 | [Numbers stations](#numbers-stations-15-dec-2026) | Designed; the owner's cards N1 to N3 are answered ("By real events"; "Logs, then a pad"; "Orders and deception") and stand |
| `si-s3` | RE1 | [Everyday radio and radar](../archive/radio-everyday-and-radar.md) | Recorded only |
| `si-s4` | RS4's "not yet feeding direction finding" | [Recon satellites](../space/recon-satellites.md) | RS4 is built (Radio 0.402.0); only the join waits |
| `si-s4` | RN38, RN42 | [Life on the air](../archive/radio-life-on-the-air.md) | Proposals that waited for direction finding, which is built |
| `si-s7` | CB1 to CB8 | [Air zones and identification](air-zones-and-identification.md) | Designed only |
| `si-s7` | CK32 | [Computers kit](../mail-and-data/computers-kit.md) | "Its own record first": Part C is that record |
| `si-s7` | NS5 | [Numbers stations](#numbers-stations-15-dec-2026) | Designed |
| `si-s9` | RH17 | [Raid warnings](../archive/raid-warnings.md) | Left for later. That record's "As built" line says "All of RH1 to RH18", which is wrong for RH17: a pass, a dome and geophones start no warning today |
| `si-s10` | MA29 | [Mail answers](../archive/radio-mail-answers.md) | "Wanted, and switched on" [O, 7 Dec 2026]; not built |
| `si-s11` | RN35 | [Life on the air](../archive/radio-life-on-the-air.md) | A proposal that waited for EW15 |
| `si-s11` | NS6 | [Numbers stations](#numbers-stations-15-dec-2026) | Designed |
| `si-s11` | DL31; what is left of DL38 (beacons and broadcasts heard) | [Data links](../archive/radio-data-links.md) | "Later, with electronic warfare" |
| `si-s11` | Idea 2 | [Fleet ideas](../archive/radio-fleet-ideas.md) | Picked by the owner, an idea only |
| `si-s12` | What is left of EW15 (raiders hunting our emitters) | [Electronic warfare](electronic-warfare.md) | Not built |
| `si-s12` | NR11 | [Raiders' radios](npc-radios.md) | Recorded, not built |
| `si-s15` | Idea 4 | [Fleet ideas](../archive/radio-fleet-ideas.md) | Picked by the owner, an idea only |
| `si-s16` | NS7 | [Numbers stations](#numbers-stations-15-dec-2026) | Designed |
| `si-s16` | NR8 | [Raiders' radios](npc-radios.md) | Recorded, not built |
| `si-s16` | RD24 | [Radar and air defence](radar-and-air-defence.md) | Not built |

**Two rolls this list would replace, both built:** RE9 (the watch overhears something about every 6 days) by the ledger in `si-s3`,
and ML27 (an enemy in reach may read plain mail) by real ears in `si-s12`.

**Named here but not taken, because another list or record holds them:** DL79 (slice `rw-s22`); the faction attacks' rows (list
`fa`); IN48 (slice `wi-s6`); the towns' own papers, GZ27 to GZ31 (list `tp`, built); the other boats' hunters, OB11; the VLF rows VL11 and VL20;
SV59 and GN48; the computers kit's wireless and supercomputer rows, CK24, CK26 and CK39. **Already built, so only read from:** RN29,
NR9, MA30, WL18, JS11, JS24, AZ3, AZ4, EB6, RC19 and RC22. **Not about signals, so left where they are:** the live views, RS13 to RS18.

## Real parallels and their sources

Each is a reason a row feels true, never a claim that our figures are theirs. Our rows are simplified models and authored balance.
**Every source below is a Wikipedia article: a summary by its volunteer editors, hosted by the Wikimedia Foundation, and not a
primary source. No primary source was read for this record, so every date and figure here is unverified**, and none is used as a
figure in a row. A slice that leans on one for a number reads its primary source first.

| Parallel | What we take from it | Row | Wikipedia's article |
| --- | --- | --- | --- |
| Central Bureau, a wartime signals unit at Ascot in Brisbane, named there as a forerunner of the Australian Signals Directorate | Friends who host a station | SI19 | [Central Bureau](https://en.wikipedia.org/wiki/Central_Bureau) |
| Fleet Radio Unit, Melbourne (FRUMEL) | The same | SI19 | [Fleet Radio Unit, Melbourne](https://en.wikipedia.org/wiki/Fleet_Radio_Unit,_Melbourne) |
| Pine Gap, a joint station near Alice Springs | The same | SI19 | [Pine Gap](https://en.wikipedia.org/wiki/Pine_Gap) |
| The Radio Security Service's volunteer interceptors, radio amateurs who listened from home | The intercept desk as ordinary people at ordinary sets | SI6 | [Radio Security Service](https://en.wikipedia.org/wiki/Radio_Security_Service) |
| TEMPEST, the study of what equipment gives away without meaning to | What machines give away | SI4 | [Tempest (codename)](https://en.wikipedia.org/wiki/Tempest_(codename)) |
| High-frequency direction finding ("huff-duff") | A net of finders | SI10 | [High-frequency direction finding](https://en.wikipedia.org/wiki/High-frequency_direction_finding) |
| The circularly disposed antenna array, also called a Wullenweber | The great ring | SI11 | [Circularly disposed antenna array](https://en.wikipedia.org/wiki/Circularly_disposed_antenna_array) |
| Soviet trawlers fitted for listening | A trawler that never fishes | SI14 | [Spy ship](https://en.wikipedia.org/wiki/Spy_ship) |
| Operation Ivy Bells, taps on undersea lines | A tap on a cable | SI16 | [Operation Ivy Bells](https://en.wikipedia.org/wiki/Operation_Ivy_Bells) |
| The Rhyolite and Aquacade satellites, reported to have heard microwave traffic from a high orbit | Beams leak upward | SI17 | [Aquacade (satellite)](https://en.wikipedia.org/wiki/Aquacade_(satellite)) |
| Venona, which read cables because one-time pad pages had been used twice | A faction short of industry reuses pads | SI24 | [Venona project](https://en.wikipedia.org/wiki/Venona_project) |
| "Gardening", getting a known text into the other side's messages | Cribs from honest data | SI24 | [Gardening (cryptanalysis)](https://en.wikipedia.org/wiki/Gardening_(cryptanalysis)) |
| Operation Vengeance, flown on a decoded itinerary | A fix is an aim point | SI37 | [Operation Vengeance](https://en.wikipedia.org/wiki/Operation_Vengeance) |
| The Zimmermann telegram, shown to the world as "bought in Mexico" to hide how it was really read | Cover stories | SI39 | [Zimmermann telegram](https://en.wikipedia.org/wiki/Zimmermann_telegram) |
| Operation RAFTER, finding a receiver by what its own oscillator gives off. The article rests largely on one memoir | Finding a listener by its receiver | SI49 | [Operation RAFTER](https://en.wikipedia.org/wiki/Operation_RAFTER) |
| The Ghost Army, with inflatable tanks and false radio traffic | Decoys that look and sound right | SI51 | [Ghost Army](https://en.wikipedia.org/wiki/Ghost_Army) |
| The Englandspiel, captured agents' radios worked under the captor's hand | The radio game | SI53 | [Englandspiel](https://en.wikipedia.org/wiki/Englandspiel) |
| The Gulf of Tonkin incident, where intercepts were wrongly read | We can be fooled too | SI55 | [Gulf of Tonkin incident](https://en.wikipedia.org/wiki/Gulf_of_Tonkin_incident) |
| The listening device in a carved seal given to an ambassador in 1945 | The grim side's gift | The grim side | [The Thing (listening device)](https://en.wikipedia.org/wiki/The_Thing_(listening_device)) |

**Looked for and not found:** an article for Cold War submarine listening patrols under the name the agent expected. SI15 therefore
stands with no source at all, and says so.

## What a next game would need

- **The gathered notice** (SI61) and **the latest few of a kind** (SI63) are rules with no game in them (`NoticeRule`,
  `MailboxRule`); a next game needs only a way to show one line and keep one report.
- **Reading traffic, sureness and breaking work** (SI28, SI31, SI24) are to be written game-free. A next game needs a ledger of its
  own events and a list of its kinds of traffic.
- **What stays RimWorld's**: the ears as buildings, satellites and vehicles; the desk; the mail.

**Linked from [the stock market](../world/stock-market.md#d-knowing-first-and-being-found-out)** (31 Dec 2026, design only): news heard before it is public can be traded on (SX15), so the economic ear (SI40, slice `si-s15`) gains a use once `sx-s4` is built. Neither waits for the other.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (30 Dec 2026):** built are `si-nf-s1` (the flood of recon notices: Framework 0.978.0, Signals and Society 0.591.0),
`si-s1`, [the traffic ledger](signals-intelligence-slices.md#the-traffic-ledger-slice-si-s1-29-dec-2026) (Framework 0.1002.0, Signals and Society 0.608.0), `si-s2`, [intercept files](signals-intelligence-slices.md#intercept-files-slice-si-s2-30-dec-2026)
(Framework 0.1004.0, Signals and Society 0.609.0), `si-s3`, [the intercept desk](signals-intelligence-slices.md#the-intercept-desk-slice-si-s3-30-dec-2026) (Signals and Society 0.610.0), and `si-s4`,
[where they send from](signals-intelligence-slices.md#where-they-send-from-slice-si-s4-30-dec-2026) (Signals and Society 0.611.0 and 0.613.0). Of `si-s3`, other people's papers wait for towns that print them; tracking collars are left out. On 30 Dec 2026 the owner gave a go for `si-s1` to `si-s4`; the rest of
`config/designs/si.json` are sketches. The owner answered all twelve of its cards the same day ([the answers](#the-cards-and-the-owners-answers)):
none of those waits. The three from `si-s2` are answered too ([the answers](signals-intelligence-slices.md#the-cards-1)). So are the three from `si-s3` ([its cards](signals-intelligence-slices.md#the-cards-2)) and the three from `si-s4`
([its cards](signals-intelligence-slices.md#the-cards-3)), on 30 Dec 2026. **An answer is not a go.**

## Numbers stations (15 Dec 2026)

**Status (15 Dec 2026):** designed, NS1 to NS10, with the owner's three answers by card (N1 to N3, [below](#the-cards)); nothing was built then.
**Since 30 Dec 2026 NS1 to NS4 and NS8 to NS10 are built** in slice `si-s3` (Signals and Society 0.610.0; [the intercept desk](signals-intelligence-slices.md#numbers-stations-si-s33-ns1-to-ns4)). NS5, NS6 and NS7 are not.
Built after [air defence zones and enemies' bluffs](air-zones-and-identification.md) [A].

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise.

### Where it came from

The agent's suggestion after the guard bluff, and the owner, 15 Dec 2026 [O]: "This includes the numbers station idea which I love the
parallel to real-life ^ ^".

### Real parallels

Each named source is the source's own finding; how we use it is ours.

- **What a numbers station is.** A shortwave broadcast of read-out numbers or letters to agents in the field, usually enciphered with a
  one-time pad, which is unbreakable when used correctly (Wikipedia, "Numbers station", secondary:
  <https://en.wikipedia.org/wiki/Numbers_station>). The Conet Project's notes say they have been reported since the First World War (as
  quoted there; unverified at first hand).
- **The Lincolnshire Poacher**, named for the folk tune it played, believed to have been run by the Secret Intelligence Service and later
  broadcast from RAF Akrotiri in Cyprus; its last recorded broadcast was at the end of June or early July 2008, sources differ (Wikipedia,
  "Lincolnshire Poacher (numbers station)", secondary: <https://en.wikipedia.org/wiki/Lincolnshire_Poacher_(numbers_station)>). Neither
  government has confirmed who ran it.
- **Decoding needs the pad.** In the case of Ana Belén Montes, federal prosecutors alleged she took encrypted shortwave messages from Cuba;
  a conversion table from Cuban intelligence was found in her home (Dirk Rijmenants, "Cuban Agent Communications", Cipher Machines and
  Cryptology: <https://www.ciphermachinesandcryptology.com/papers/cuban_agent_communications.pdf>; the table reproduced at Duke
  University: <https://people.duke.edu/~ng46/collections/crypto-cuban-numbers.htm>).
- **Traffic alone tells something.** How much a station sends, and when, can be read without any key (traffic analysis); our use of it as
  a warning is ours.
- **A false voice misleads.** Operation Corona's false radio orders to German night fighters, 1943 (Wikipedia, "Operation Corona",
  secondary: <https://en.wikipedia.org/wiki/Operation_Corona>).

### The design

| Row | What | Labels |
| --- | --- | --- |
| NS1 | **Who runs one.** Each industrial or higher faction with spies, client states or wars runs a station on HF, heard as any HF signal is (the radio's propagation tables). | [O] card N1; since Signals and Society 0.610.0 any with an enemy, and by the card `si-numbers-who` (30 Dec 2026) any with a client state, once another faction than the colony can have one |
| NS2 | **What it sends follows real events.** How much it sends rises as a war of that faction nears or goes on (the wars' tension and fronts), with its client states and its raids; a quiet faction is a quiet station. No dice. | [O] card N1 |
| NS3 | **Logging.** A colonist at an HF radio desk logs a station over days (a job, like radio watch), keeping groups in a log (an item, or pages of the radio log). | [A] |
| NS4 | **Traffic analysis.** The log's volume alone warns: a station sending more than its usual warns of trouble coming from that faction, in a letter. | [O] card N2 |
| NS5 | **The pad.** A faction's one-time pad can be captured: from a raider who carried it, a downed aircraft's wreck, or a town's radio room. With it, the logs decode into what was really sent: raid orders, where its agents are, its trade. | [O] card N2 |
| NS6 | **Your own station: orders.** An HF transmitter of yours sends one-way orders to client states beyond normal radio range, who hold your pad. | [O] card N3 |
| NS7 | **Your own station: deception.** It can also send false traffic to mislead an enemy that logs it, as Operation Corona misled by voice. | [O] card N3 |
| NS8 | **What outside notices:** the factions whose stations you log and decode, your client states, an enemy fooled by your false traffic. | [A] |
| NS9 | **Risk:** low [A]: listening and broadcasting put nothing of the player's at risk on their own. | [A] |
| NS10 | **Ties.** Codebooks (CB3) and pads are captured the same ways, so one capture can yield both; the radio's HF desk and tables carry it. | [A] |

**VLF ties, row by row** (the owner's card `vl-numbers-ties`, 16 Dec 2026: "Tie each in as its numbers-station row is built";
[submarine signals](../boats-and-submarines/submarine-signals.md#the-vl--cards-16-dec-2026), VL11). Each row below, when built, carries its VLF line in the same
slice: **NS4** counts a VLF station of another faction's that stands by between messages, and finds nothing to count in one that sends
filler (every VLF station of ours has the Send filler button, Radio 0.497.0); **NS5**'s pad reads that faction's VLF broadcast too, so one
pad tells where its boats are sent; **NS6** and **NS7** may go by the colony's own VLF station, at any hour, beside HF. NS1's factions
with boats run a VLF station as well as their HF one, with VL20 [A].

**What it lets the player do:** listen to the world's secrets and, with a pad, read them; send orders beyond radio's reach. **What it
stops them doing:** nothing. **How it changes the way they play:** a colonist with Intellectual at an HF desk becomes the colony's
intelligence service; raids and wrecks are worth searching for paper.

### The cards

Each card as put, the chosen option first.

| # | Question | Chosen | The other options, as put |
| --- | --- | --- | --- |
| N1 | Who runs numbers stations, and what drives their broadcasts? | **By real events** (recommended): each industrial or higher faction with spies, client states or wars runs one, sending more as a war nears or goes on | A few fixed stations on a steady schedule · Only enemies of yours |
| N2 | What can your colony get from listening to one? | **Logs, then a pad** (recommended): both traffic analysis and decoding once a pad is captured | Decoding only · Traffic analysis only |
| N3 | Can you run one of your own? | **Orders and deception** (recommended): one-way orders to far client states, and false traffic to mislead | Orders to clients only · Not ours |

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV67: an agent in place would take orders by numbers station. Open as a sketch only (the owner's card `sv-spies`, 27 Dec 2026).

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): NS5's pad pays off long after the logs were kept. If it is built with a letter, that letter is a long affair (RW39) and draws on the one budget for unasked mail (RW28).

**Linked from [signals intelligence](signals-intelligence.md)** (29 Dec 2026, design only): this record's rows are on a design list now: NS1 to NS4 and NS8 to NS10 in slice `si-s3` (a numbers station is a kind of watch at the intercept desk, SI6), NS5 in `si-s7`, NS6 in `si-s11` and NS7 in `si-s16`. Each row keeps its number and words here. The owner's answers to N1 to N3 stand; the pad stays the one thing never broken, only captured (SI21).

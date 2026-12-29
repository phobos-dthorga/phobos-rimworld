# Intercept files: slice `si-s2` (30 Dec 2026)

**Status (30 Dec 2026):** built, on the owner's go of 30 Dec 2026 for `si-s1` to `si-s4` (Signals and Society 0.609.0, Framework 0.1004.0). Test rows 3643 to 3651.
The owner has answered its three cards, and what a raid loses with its radio operator is built on the answer (Signals and Society 0.612.0, rows 3666 to 3668): [the cards](#the-cards).

This is the plan and the build of rows **SI3, SI7, SI8 and SI20** of [signals intelligence](signals-intelligence.md) and **NR4, NR6, NR7 and NR10** of
[raiders' radios](npc-radios.md). Its slice is `si-s2` in `config/designs/si.json`. It reads [the traffic ledger](signals-intelligence-ledger.md) and adds nothing to what others do.

Labels: **[O]** the owner's words or choice · **[A]** the agent's choice or figure, for the owner to revise · **[C]** read in our code on 30 Dec 2026.

## Read this first

- **Nothing is told of a call.** No message, no letter, no alert, whatever is heard. The station's own line counts today's calls; a line goes in the radio's log when a net gets its
  name and when somebody has read a log. That is rule 5 of the main record.
- **A log is one net's calls of one day at one home**, never a file a call.
- **What is kept secret stays sealed.** A call in code words or better is heard, counted and stored, and says nothing until `si-s6`.
- **A raid's radio operator is new, and yours to stop.** A raid going badly calls home. Down that raider, or jam them, and it does not.
- **Nothing here adds, cancels or resizes a raid.** The storyteller keeps the clock.
- **No setting was added.** Everything listens because a radio the colony built is on.

## The four questions

| Question | Answer |
| --- | --- |
| What does it let the player do? | Keep what other people say on the air, learn whose nets are about, find parties and ships by reading their plain reports, and choose which raider to shoot first |
| What does it stop them doing? | Nothing they do today. A raid wiped out to the last is no longer silent by itself: its operator may have called |
| How does it change the way they do things? | Somebody at the desk, a post on a hill and an aircraft with listening gear all pay a little every day. In a fight the one with the radio is worth finding |
| Can the player see it coming? | Yes. The operator's line says so while they stand |

**Risk: low** [A]. The worst of it is that a faction learns from a beaten raid what it learns today from any raider who gets away, so there is no setting.

## Who hears, and what

One list of ears (`Ears`), one sum (`LinkBudgetService.EvaluateOnBand`: the ordinary link on the very band the call went on, with today's sky, noise, ground and jamming).

| Ear | When it hears | Bands | Where its notes go |
| --- | --- | --- | --- |
| **A home's station** | While somebody listens, or its subpersona keeps watch | VHF, UHF and those beside them, where the station has them. Far shortwave waits for the desk (`si-s3`) [A] | Its home |
| **A listening post** at a mast | Always, while its receivers run and its word gets home by radio | Its tall antenna's and its long wire's, shortwave too | That home. RC22's "nothing is kept at the mast" stands: it passes calls on, and with no way home they are lost |
| **A vehicle, boat or aircraft** with a direction-finding set or listening gear | While the gear works | VHF, UHF, both air bands, marine | Aboard, until it is back at a home of yours. Lost with it |
| **A satellite** with a signals receiver | While a place is in view: half an hour a pass [A] | Any but shortwave | In its log, filed as the log comes down |

- **A home files a call once**, by whichever ear made it out best. A bearing is written beside it from any ear that takes one, for `si-s4`.
- **Camps and raiders on the road talk** (SI3, NR4): six times a day and about once an hour [A], in code words. That is read from the world as somebody asks, and never saved.
  Raiders' talk made out by somebody at home names their faction on the map, as a radio warning does (RN30). It says nothing of when they come.
- **A satellite's log changed**: a camp, a party, a ship or raiders are marked by radio only when they were talking as it passed. A town still is on any pass [O, card `si-sat-towns`].

## An intercept file (SI7)

| | |
| --- | --- |
| Holds | For each call: when, how long, band, strength to spare, what heard it and from where, a bearing and its error, whether somebody was listening; and, unseen until read, who sent it to whom, its kind, goods, protection and the event behind it |
| Copies, never points | A plan is forgotten in time and a town may fall. An old log must still pay (SI25) |
| Size | 16 kbit for the notes, 16 kbit a second of speech [A]: a minute is about a megabit |
| Limits | 40 calls in a log, the rest only counted; 100 logs and 1,500 calls a home; 60 days [A]. The oldest that are done with go first |
| On a data store | A file like a picture or a letter (`DataFileKind.Intercept`). **It never pushes another file out and never says a word** (`IDataFile.FileQuiet`): with no room it waits at the station |
| Its name | "An unknown station on 145.230 MHz" until the net is known: after five calls, or one read [O, card `si-desk-names`] |

**Reading.** A call in clear that somebody was listening to is understood at once [O, card `si-desk-clear`]. Any other call in clear waits for a short job: Research work at a research bench,
or at a desktop on the store's network, once the day is over. A quarter of an hour and two minutes a call [A]. Reading a party's or a ship's report finds it on the map; a town's makes it heard of.

## Raiders' own nets

- **Who carries the radio** (NR6): in a group of four or more from a faction that keeps radios, the one best at Intellectual who can talk [A]. No dice. Selecting them says so.
- **What they carry is what their town has** (NR7): the field set on the town's bands. A town with no shortwave cannot be reached from far away, so its raids cannot call home.
- **The call** (NR10): once a third of the group is lost in the fighting [A], with the operator up and awake, a band open within the hour and no jammer of yours over them. The town then knows what
  survivors would have told it on foot (`CarriedHome.Told`, one place for both). It is told once, in one message, and only when somebody at your station hears it.
- **NR10's "asks its town for help" is not built.** Help would be another raid, and the storyteller keeps those [O, card `si-raid-help`: "It only tells"].
- **When the operator falls** (`si-s2.4`, Signals and Society 0.612.0), on the owner's card `si-raid-operator-lost`: "A mix of all three, as determined by the Storyteller?" [O]. How the storyteller decides
  is the agent's reading [A]: by the say it already has in trouble (`StoryMercy.Share`), which goes by the difficulty and by how the colony has fared, and works for any storyteller. No dice.

  | The storyteller's say | What the group loses beside the call home |
  | --- | --- |
  | 0.85 or more [A]: you can take it | Nothing |
  | In between | Its plan. With none to lose, some of its will to go on |
  | Under 0.4 [A]: you have fared badly, or trouble has just come | Both |

  - **A plan** is to dig or break through a wall, or to wreck a great work or a jammer of yours. Without it they assault as any raid does. Besiegers keep to theirs [A].
  - **Less will** means they run at a tenth less losses than they would have [A]. The game draws that figure for each group, between two fifths and seven tenths. Those who never run, do not.
  - One message, and only where it makes a difference. It is decided once a group, and is never harder on you than before.
- **Not built of NR4 and NR6**: call-signs in words, and a set in each raider's vehicle.

## Who is jamming you (SI20)

The message that a vehicle is jammed goes on to say whose jamming it is and from which side, where the field has an owner and is not right overhead. It still comes once a visit.

## What it costs

| Part | Cost |
| --- | --- |
| Listening | Every 250 ticks a look at what was sent since the last: a few calls. With any, one link sum for each call and ear. Nothing with no ear |
| A post's way home | Looked for once an hour |
| When a call goes | Worked out once and kept in memory, so an hour's look does not sum hundreds of calls again |
| Raid operators | One look over a group as it comes; then a comparison every 250 ticks while such a raid is on a map |
| The save | Up to about 0.7 MB for a full home [A], one line a net |

No figure here is measured in the owner's game. Two dev actions help: **Traffic: what each ear hears** (with its time) and **Traffic: this home overheard the last two days**.

## Saved data and removal

Three new lists: `PhobosIntercept_Logs`, `PhobosIntercept_Nets` and `PhobosRaidOperators`, and calls in a satellite's log (`PhobosReconCalls`). Safe to add mid-game. An older version ignores them with
one harmless error each. `python scripts/query-save.py lists intercepts`, `lists nets-heard` and `lists raid-radios` read them.

## How it is proved

Unit tests of `InterceptRule` and `RaidCutOffRule`; save checks `intercept-logs-size` and `intercept-log-calls`; rows 3643 to 3651 and 3666 to 3668.

## The cards

Answered by the owner on 30 Dec 2026.

| Card | Question | Answer |
| --- | --- | --- |
| `si-sat-towns` | Is a town marked by radio on every pass of a listening satellite, or only when it was really talking? | "Every pass, as today": nothing changed |
| `si-raid-help` | May a raid that calls home be answered with help? | "It only tells": nothing changed |
| `si-raid-operator-lost` | What do raiders lose with their radio operator? | "A mix of all three, as determined by the Storyteller?": built in 0.612.0 |

## The agent's own choices, for the owner to revise

Every figure in `Traffic.xml` marked for 0.609.0. A home station hears only near bands. Posts record with nobody at home listening, a station does not. Vehicles hear near bands only. A log is read only once its
day is over. Reading is Research work. The best at Intellectual carries the radio. The submarine's mast is left to `si-s13` (SI15).

## What a next game would need

`InterceptRule` and `TrafficRule` are game-free. A next game needs its own list of ears, its link sum, and a place to keep files.

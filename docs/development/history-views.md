# How things changed: history where the player already looks

**Status (5 Dec 2026):** HV1, HV2 and HV6 are built, with the sky (Framework 0.461.0, Radio Framework 0.213.0), not yet tested in game. **HV3, HV4, HV5 and HV7 are designed only**, in the order the owner chose: towns, links and signals, prices by mail, the station log. Each waits for the owner's word.

**Where it came from:** with the go for [the sky](living-region.md#slice-4-the-sky-as-built-radio-02130), the owner wrote: "Although one thing I worry is that we are not providing the player with enough visual aids to track the history of things as they change over time. We are rich in information as it stands *currently* but not with how it has changed over time. What are your thoughts regarding this?" [O]

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in our code or the game's.

## Read this first

- **The worry is right** [A]. We say how a link, a town or a price stands. What it was last week is in the log as a line of text, or nowhere.
- **Three kinds of history, three pictures** [A]:

| What changed | Its picture | We have it already |
| --- | --- | --- |
| **An amount** (a signal, a price, savings) | A small line graph | `HistoryRing`, `PhobosWidgets.HistoryGraph`, `Sparkline` (Framework) [C] |
| **A happening** (a silence, a new owner, a missile) | A strip of time with a mark for each, one row a kind | `TimeStrip`, new with the sky |
| **A movement** (an aircraft, a raid) | A trail that fades, and a slider that winds the picture back | `TrackLine`, new with the sky |

- **No big history window** [A]. The history of a thing sits where the player already looks at it: the scope, a town's tab, the price sheet, the log.
- **Fine for days, coarse for years** [A]. A trail is kept to the tile for a day, a mark for fifteen days, a town's years for ever as one line each.
- **Only what was seen or heard is in it** [A]. A gap stays a gap. A colony that had no radar last week has no sky from last week.
- **Not built twice** [A]: UI Rethemed and the game's own History page graph wealth, mood and goodwill. Those are theirs.

## The owner's answers (5 Dec 2026)

Three cards. Every option that was offered is here; what was chosen is bold.

| The question | Options | Chosen |
| --- | --- | --- |
| How should the sky show its past? | **Trails and rewind** (the agent's lean): a fading trail behind each contact, a slider that winds the last 24 hours back on the scope and the world map, and a strip of 15 days below · Trails only · The strip only | **Trails and rewind** |
| What next, after the sky? Several could be picked | **Towns · Links and signals · Prices by mail · The station log** | **All four**, in this order |
| Should things that changed since you last looked be marked? | **Yes, a small mark** (the agent's lean): a dot on rows that changed, with what it said before in a tooltip; it goes once you have looked; it starts with the sky and the towns' tabs, and has a setting · No | **Yes, a small mark** |

## The rows

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| **HV1** Built | **Tracks.** Each home's radars remember what they followed: its way over the last day, and for fifteen days that it was there, how near, what it was taken for, and whether it was seen to be stopped | **Lets** everything below be drawn. **Changes** the radar from a picture into a witness | A look at the home's own picture every 250 ticks, every 60 while a missile is up. A flight straight across is two points. 500 tracks a home at most, each a line of the save | None |
| **HV2** Built | **Trails, rewind and the strip** [O] on the radar scope; the trails and the wound-back moment on the world map too | **Lets** the player see where something came from, and what they missed while asleep. **Stops** an absence from being invisible: a regular flight that did not come is a question mark. **Noticed by** whoever opens the scope | Only while the scope is open or the world map shown | None |
| **HV3** Design | **A town's years** [O] on its Radio tab: a strip of years with silences as bars, new radios and new owners as marks; and a line for its savings | **Lets** the player see that their gifts did something. **Changes** a town from a state into a story | The past lines are kept already; the savings need one figure a season for each town known, 40 at most | None |
| **HV4** Design | **Links and signals** [O]: how well each town, home and convoy was heard, over days; HF by the hour of the day | **Lets** the player see what a new mast did, and when the band opens. **Noticed by** the operator | One figure an hour for each link already worked out; none worked out for this | None |
| **HV5** Design | **Prices by mail** [O]: a town's older sheets are kept, with a small graph for each thing | **Lets** the player sell in the dear month | A sheet is a few hundred bytes; the last 12 of each town | None |
| **HV6** Built, two places | **What is new** [O]: a small yellow dot on a row that says something else than when the player last looked, with what it said before. On the scope's strip and the towns' Radio tabs. **Other windows join by one line of code each** | **Lets** a glance do what reading did. **Stops** the player from comparing by memory | One look-up for each marked row of an open window | None. **Setting, on** |
| **HV7** Design | **The station log as a strip** [O]: the same lines, a row for each kind, above the list; a click goes to the line | **Lets** a busy week be seen as one | Laid out when the log changes, while its tab is open | None |

## HV1, HV2 and HV6 as built

**Where it is.** In the Framework, for any mod of ours: `Rules/TrackRule.cs` (`TrackLine`: a way on the globe as its corners), `Rules/LookedAtRule.cs` (`LookedAt`), both game-free with tests; `UI/TimeStrip.cs`, `UI/WhatIsNew.cs`. In the Radio Framework: `Services/LivingSky/RadarTracks.cs` (the memory), `UI/RadarStrip.cs`, `UI/Dialog_RadarScope.cs`, `UI/RadarWorldView.cs`.

| What | How, and why [A] |
| --- | --- |
| A trail | Three hours, in eight pieces that fade, in the colour of what the contact is taken for |
| Winding back | A slider, and buttons for an hour back, an hour on, play and now, so that nothing needs a steady hand. Play shows about an hour in each second |
| The past on the scope | No sweep turns, the moment's date stands below, and the list beside it is the list of that moment |
| The scale | While the sky is wound back it stays at what the whole day needs, so nothing jumps |
| The world map | Shows the same moment while the scope is open. Closing the scope is back to now |
| The strip | A row for each regular flight once it was seen three times; then other aircraft, missiles and shells, raids, and what fell from orbit. A click on a mark of the last day winds back to it |
| A dot on the strip | For a regular flight that did not come, came again or stopped, and for a new missile or raid. **Other aircraft never get one**: they come and go all day |
| A dot on a town's tab | Each radio's row, what they save for, and each line of their past. How long a silence still lasts gets none: it changes by itself each day |
| A look | All the frames a window is drawn in without a pause of a second and a half. Nothing is new at a first look. Kept in the save |

**An over-the-horizon radar, a passive one and a data link all count as seeing** [C]: the memory is of the home's whole picture. What comes by a slow link has a place as old as the link is slow.

**A side effect:** a home's radars now look by themselves every 250 ticks, where they used to look when a scope or the world map did. So an unknown aircraft of another mod may call the radar watch sooner than before.

## Cost

| Part | When | What |
| --- | --- | --- |
| The radars' look | Every 250 ticks for each home with a radar that works; 60 while a missile is up | The scope's own picture, worked out once for both. With 12 flights up, about a dozen radar sums for each radar |
| The scope | While open | Trails again every 30 ticks, the strip when a look changed something |
| The world map | While shown, and a home has a radar | Eight short lines and a blip for each contact a frame |
| The dots | While a marked window is open | One look-up a row. **Nothing with the setting off** |
| The save | | A line for each track. 500 of them are about 60 KB at most |

Not measured yet. It is to be recorded with `python scripts/perf.py` before it is called cheap, and that asks the owner first.

## Who chose what

- **[O]** That history is missing, and that it matters; trails and rewind with the strip; towns, links, prices and the log after it, and their order; the small mark, where it starts, and that it can be turned off.
- **[A]** One kind of picture for each kind of change; no history window; only what was seen; every figure; what gets a dot and what does not; the buttons beside the slider.

## Links with other records

- **[A living region](living-region.md)**: the sky it was built with, and the towns of HV3.
- **[Radar and air defence](radar-and-air-defence.md)** (RD6, RD8): the scope and the world map as they were.
- **[Radio advice and relays](radio-advice-and-relays.md#relays)**: HV4 would show what a relay did for a link, before and after. It needs nothing new of them.
- **[Radio mail](radio-mail.md)**: HV5's sheets come by it.

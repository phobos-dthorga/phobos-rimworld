# How things changed: history where the player already looks

**Status (5 Dec 2026):** HV1, HV2 and HV6 are built, with the sky (Framework 0.461.0, Radio Framework 0.213.0), and HV3, a town's years (0.462.0, 0.214.0), and HV4, links and signals (Radio 0.215.0), HV5, prices by mail (0.216.0), and HV7, the station log (0.217.0). **All seven rows are built.** The owner's go for these, 5 Dec 2026: "Implement a few slices, step-wise if necessary".

**Where it came from:** with the go for [the sky](../world/living-region.md#slice-4-the-sky-as-built-radio-02130), the owner wrote: "Although one thing I worry is that we are not providing the player with enough visual aids to track the history of things as they change over time. We are rich in information as it stands *currently* but not with how it has changed over time. What are your thoughts regarding this?" [O]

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
| **HV3** Built | **A town's years** [O] on its Radio tab: a strip of years with silences as bars, new radios and new owners as marks; and a line for its savings | **Lets** the player see that their gifts did something. **Changes** a town from a state into a story | As built: one short entry when something happens, 60 a town at most, and one figure of the savings every fifth day, 72 at most: about 1 KB of the save for a busy town, nothing for one nobody knows | None |
| **HV4** Built | **Links and signals** [O]: how well each town, home and convoy was heard, over days; HF by the hour of the day | **Lets** the player see what a new mast did, and when the band opens. **Noticed by** the operator | As built: one letter an hour for each link already worked out, 360 at most, and none worked out for this. With 30 links about 11 KB of the save | None |
| **HV5** Built | **Prices by mail** [O]: a town's older sheets are kept, with a small graph for each thing | **Lets** the player see who always has what, who has silver, and where a price has turned | As built: the last 12 lists of each town, about 10 KB of the save for a town asked 12 times, nothing for one never asked | None |
| **HV6** Built, two places | **What is new** [O]: a small yellow dot on a row that says something else than when the player last looked, with what it said before. On the scope's strip and the towns' Radio tabs. **Other windows join by one line of code each** | **Lets** a glance do what reading did. **Stops** the player from comparing by memory | One look-up for each marked row of an open window | None. **Setting, on** |
| **HV7** Built | **The station log as a strip** [O]: the same lines, a row for each kind, above the list; a click goes to the line | **Lets** a busy week be seen as one | Laid out when the log changes, while its tab is open | None |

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

## HV3 as built (Radio 0.214.0)

**Where it is.** `Physics/TownYearsRule.cs` (what is kept and how it is written, game-free, with tests), `Services/TownYears.cs` (who calls it), `UI/TownYearsView.cs` (the strip), and `TimeStrip.Line` in the Framework.

| What | How, and why [A] |
| --- | --- |
| Beside the past, not instead of it | `TownPast` keeps a year and a story, and works much of it out from the town's numbers. The strip keeps the day, and only of what happened in play |
| Five rows, and a line | Silent, Radios, Owners, From the air, From you; then Savings. A row with nothing is not drawn, and with nothing at all the tab is as it was |
| Only what the colony knows | Each entry says whether it is known. Hearing the town on a new set, or being told of it, makes known what was not, on its own day |
| A silence nobody here noticed | Is not kept: there was nobody to see it |
| Gifts | Those within five days are one mark with their sum. Over 60 entries the oldest gift or trade goes first, so what made the town what it is stays |
| Savings | As a share of what they save for, never in silver: the tab tells it in words too, and a town does not open its books |
| The times | A year at least, ten at most, and from a little before the first thing |
| No dots | The past's lines beside it have them already, and say the same news |

## HV4 as built (Radio 0.215.0)

**Where it is.** `Physics/SignalLine.cs` (a letter an hour, game-free, with tests), `Services/SignalBook.cs` (whose, and saved), `UI/SignalPicture.cs` (the small picture), `UI/HeardByHourView.cs` (HF by the hour of the day).

| What | How, and why [A] |
| --- | --- |
| Written down, never worked out | Each figure is noted where the game finds it anyway: a faction's where its reach is worked out in turn, a beacon's where the monitors listen, a caravan's with its hourly place, a microwave link's as it stands |
| Fifteen days | A season, as on the radar's strip. An hour is one letter, in steps of 2 dB from -30 to +92 |
| Three answers for an hour | So much to spare; nothing got through; **nobody listened**. The last is never drawn as a silence. A faction is asked after in turn, so what was last known stands for two hours more |
| A faction, not a town | The best of its towns at that hour, as the Log tab's row is. Over the ground and by HF: a satellite's passes are left out, as they come and go by the minute |
| Colours | Those of the radio's lines on the map, so they need no key of their own |
| HF by the hour of the day | The best beacon of the chain on each band, over all monitors of the home, with the same columns as the forecast above it, so the two can be read against each other |
| Homes among themselves | Their microwave links have the picture. A voice link between two homes is not worked out by the hour, so it has none |
| A caravan that comes home | Its line goes with it, as its trail does |

## HV5 as built (Radio 0.216.0)

**Where it is.** `Physics/PricePast.cs` (what is kept, game-free, with tests), `Services/TownPrices.cs` (`PastOf`, `Remember`), `UI/PricePastView.cs` (the graph), and the arrows in `UI/Window_PriceList.cs`.

**"The dear month" was wrong** [A]: the design said a town's prices would show when to sell. In the game's own sums a settlement's price for a thing is its market value, a fixed factor of the trader's kind, the difficulty, and the
negotiator [C]. None of them has a season, and of the owner's active mods only Combat Extended patches either of the two sums through Harmony [C, `query-patches.py who`]. **What changes is what a town has, and its silver**, with each new stock. So the graph shows how many as well as how much.

| What | How, and why [A] |
| --- | --- |
| Where | Below the price list, by a click on a thing. A table of towns has no room for a graph in each box |
| A line a town | In the list's order, nearest first, with a key at the right. The key's tooltip says on how many of its lists the thing was |
| A list without the thing | A nought on the line of how many. The line of prices goes on: it is what they ask when they have it |
| A list asked again within 12 hours | Takes the place of the last, as it says the same |
| The arrow | 3% off the mean of the earlier lists; green where it is good for the colony, amber where not |
| An older save | Its last list of each town is the beginning |
| A thing whose mod is gone | Stays in the text, and is never shown |

## HV7 as built (Radio 0.217.0)

**Where it is.** `UI/LogStripView.cs`, called by the Log tab right above its lines, in both of its views.

| What | How, and why [A] |
| --- | --- |
| The rows | Only the kinds there are, the one written last at the top, with how many. Eight in view; with more the strip scrolls |
| The colours | The log's own, so a faction's calls are in its colour |
| The times | As far back as the log goes, a day at least |
| A click | Brings the line to the middle of the tab and lights it for four seconds, as with two hundred lines the eye needs help |
| Fewer than two entries | No strip |

## Cost

| Part | When | What |
| --- | --- | --- |
| The radars' look | Every 250 ticks for each home with a radar that works; 60 while a missile is up | The scope's own picture, worked out once for both. With 12 flights up, about a dozen radar sums for each radar |
| The scope | While open | Trails again every 30 ticks, the strip when a look changed something |
| The world map | While shown, and a home has a radar | Eight short lines and a blip for each contact a frame |
| The dots | While a marked window is open | One look-up a row. **Nothing with the setting off** |
| The save | | A line for each track. 500 of them are about 60 KB at most |
| Signals (HV4) | An hour | A letter for each link there is, and a look through the microwave links. A picture is painted once an hour while it is looked at |
| Earlier prices (HV5) | When a list comes | One point for each of its lines. A graph is laid out when a thing is picked |
| The log's strip (HV7) | While the Log tab is open | Laid out when an entry is written or an hour has gone by; up to 200 strokes a frame |

Not measured yet. It is to be recorded with `python scripts/perf.py` before it is called cheap, and that asks the owner first.

## Who chose what

- **[O]** That history is missing, and that it matters; trails and rewind with the strip; towns, links, prices and the log after it, and their order; the small mark, where it starts, and that it can be turned off.
- **[A]** One kind of picture for each kind of change; no history window; only what was seen; every figure; what gets a dot and what does not; the buttons beside the slider.

## Links with other records

- **[Mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X50: a device's ways home over time, drawn as links and signals are.
- **[A living region](../world/living-region.md)**: the sky it was built with, and the towns of HV3.
- **[Radar and air defence](../signals-and-defence/radar-and-air-defence.md)** (RD6, RD8): the scope and the world map as they were.
- **[Radio advice and relays](../radio/radio-advice-and-relays.md#relays)**: HV4 would show what a relay did for a link, before and after. It needs nothing new of them.
- **[Radio mail](radio-mail.md)**: HV5's sheets come by it.

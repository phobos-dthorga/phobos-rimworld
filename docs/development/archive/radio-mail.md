# Radio mail: letters that wait, travel and arrive (4 Dec 2026)

**Status (5 Dec 2026):** every list of the station can be searched, ordered and filtered since Radio 0.219.0 with Framework 0.464.0 ([as built](#lists-that-can-be-searched-ordered-and-filtered)), and the inbox has folders since Radio 0.220.0 with Framework 0.465.0 ([as built](radio-care-mail.md#the-care-folder-as-built)). Before that: slice 1, the inbox (ML1 to ML6), is built in Framework 0.439.0 and Radio 0.184.0 ([as built](#slice-1-as-built)). Slice 2, across the planet (ML7 to ML11, ML14), is built in Radio 0.188.0 ([as built](#slice-2-as-built)). Slice 3, your own people (ML12, ML15 to ML21), is built in Radio 0.189.0 with Framework 0.442.0, Farming 0.10.0 and Medical 0.46.0 ([as built](#slice-3-as-built)). Slice 4, ask and it comes (ML22, ML23, ML25, ML26), is built in Radio 0.191.0 ([as built](#slice-4-as-built)); ML24 waits for the weather station. Slice 5, the world writes (ML29 to ML33, ML35), is built in Radio 0.196.0 ([as built](#slice-5-as-built)). Slice 6, eyes on the mail (ML13, ML27, ML28, ML34), is built in Radio 0.197.0 with Framework 0.444.1 ([as built](#slice-6-as-built)). **All six slices are built, but for ML24.**

**Where it came from:** asked what could come next for the radio, the agent listed slices. The owner: "Perhaps we can configure some of these (where appropriate and where it would make sense of
course) to work with our email system? Maybe other things too outside of the scope mentioned here ^ ^". The agent found that our mail has no inbox, and named Winlink, email over amateur radio, as the
real thing to follow. The owner: **"Yes, let's absolutely go with a Winlink-like system! Make it look visually striking too ^,==,^ Proceed with the question cards and design record."** [O]

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in our code; **[S1] to [S5]** a [source](#sources) read for
this record; **[unverified]** a real-world claim with no source read.

**A working mock-up** of the window, with its four looks: [Radio Mail Mock-up](https://claude.ai/artifact/47U22VnN3J82PFhAAYDUny) (the owner's, private). [What it runs](#the-mock-up-page) is below.

## Read this first

- **A message arrives only if something really carried it.** No link, no news. A report that stops coming is itself a message.
- **Mail waits.** A station holds it until you can reach that station, so two places that are never on the air together can still write to each other. Today both ends must be joined all at once, or
  share a satellite [C].
- **Every letter shows the road it took**, with a postmark from each place it passed through.
- **HF carries mail for the first time.** The waiting is for the band to open, not for the bits: a letter crosses in seconds of game time.
- **Alarms never go by mail.** Raid warnings, calls for help, the road camera and talk stay as they are. Mail is for what can wait.
- **It is quiet by default.** Only urgent mail interrupts ([how it tells you](#how-it-tells-you)).
- **In the game it is called radio mail.** Winlink is a registered mark [S5, seen in a search summary], and text in play never names real products.

## What exists today [C]

| Exists | Where | What mail takes from it |
| --- | --- | --- |
| Letters, pictures and books to towns and the colony's other homes | `SatelliteMailDef`, `SatelliteMail`, `Window_RadioMail` (then `Window_SatelliteMail`) | The pieces, their sizes and their worker classes. They become kinds of radio mail |
| Four ways to carry them: satellite, far ground station, microwave, data radio through relays | `SatelliteMail.Way`, `RadioWay`; `DataWays`; `GroundStations` | Every hop but HF's |
| The speed rule, and one setting that decides how deeply it is worked out | `DataSpeed`, `dataSpeed` | Unchanged. The HF modem is one more `ModeDef` |
| HF by forecast: which band is open to where, at each hour | `HfForecast`, `HfService.Ahead`, `HfOutlook` | When a hop opens |
| Who is listening, and who sits at the desk | `RadioWatch` | Who works the mail |
| Letters written by the game's grammar and fed what really happened | `JointLetters`, `JointLetter` | How people write. These letters move into the inbox |
| The station's log, picture album and QSL cards | `RadioLog`, `Dialog_SstvAlbum`, `Dialog_QslAlbum` | Cards drawn in code from a faction's colour and sign: the stamps |

**What is missing:** a place where messages are kept; anyone but a researcher writing first; a mailbox between the two ends; data by HF (a data modem's channel is four times too wide for it).

## The real thing

| Fact | Source |
| --- | --- |
| Winlink is run by volunteers. Licensed amateurs the world over use it, above all where there is no internet: yachts at sea, aid and emergency groups. Besides email with attachments it has position reports and weather bulletins | [S1] |
| A radio station passes mail on to mail servers on the internet. **Where the internet fails**, some stations pass messages to each other by radio alone | [S2] |
| In that mode your mail waits at a **message pick-up station** you chose. You may name **three**; one guide says to pick two, outside your own area, **one you can reach by day and one by night** | [S3] |
| A message may be passed through other stations on the way. Each works out the best next step from **the HF forecast, the hour, the speed and the size**, and goes round a station that is busy or gone | [S3] |
| A test message comes back with its path printed on it: which stations, and at what time. One writer's went through three stations in under two hours | [S3] |
| Four grades: **Flash, Immediate, Priority, Routine.** A higher one is passed on first | [S2] |
| A message may be **120,000 bytes** at most, compressed. One nobody reads is kept **21 days** | [S2] |
| About **90% of what arrived from the internet was junk**, so mail is taken only from addresses you have accepted or written to | [S2] |
| Messages must be in plain language, and most can be read by anybody | [S2] |
| An HF modem measured on a simulator carried **44,400 bytes a minute** (5,920 bit/s) at 30 dB over the noise, and in steady noise every mode tested still worked at 5 dB under it | Tom Whiteside, N5TW [S4] |
| APRS, the amateurs' position network, sends short packets at 1,200 bit/s on one shared frequency. Relay stations repeat them | Bob Bruninga, WB4APR; read in [S5] |

## The owner's choices

Answered by card on 4 Dec 2026, after the mock-up page.

| # | Question | Options offered | Answer |
| --- | --- | --- | --- |
| 1 | Which look? | **All three, each in its place** (the lean) · The map leads · The letters lead · The radio leads | **All three, each in its place** |
| 2 | Where may mail wait? | **Friendly towns and your own places** (the lean) · Only your own places · Chosen for you | **Friendly towns and your own places** |
| 3 | Who sends and collects? | **The machine, better with a person** (the lean) · Always a person · Always the machine | **The machine, better with a person** |
| 4 | Can others read it? | **Raiders may act on it, off at first** (the lean) · The same, on from the start · Nobody reads it | **Raiders may act on it, off at first** |
| 5 | How does it tell you? | **Pop-ups for urgent mail only** (the lean) · Inbox and lamp only · Everything pops up | In their own words: **"Pop-ups for urgent mail, letters for important, and anything else gets an alert and a lamp on the station as it waits in the inbox."** |
| 6 | Junk mail and strangers? | **Mostly jokes, rarely true** (the lean) · Only jokes · Jokes, truths and traps · No junk mail | **Jokes, truths and traps** |
| 7 | How long is mail held? | **15 days** (the lean) · 21 days, as the real one · Until collected | In their own words: **"Until collected though there should be a limit still, so save files don't get *too bloated*. Set it to something quite reasonably high."** |
| 8 | What is built first, after the inbox? | **Mail across the planet** (the lean) · Your own reports · The world writes to you | **Mail across the planet** |

## How it tells you

The owner's card 5, fitted to the four grades. The fitting is the agent's [A].

| Grade | What it is for | How it tells you |
| --- | --- | --- |
| **Flash** | Somebody will die or a convoy is lost | **Pop-up**: the message opens by itself. If the player's own game options pause on a big threat, it pauses too |
| **Immediate** | Overdue, stranded, "tonight or not at all" | **Pop-up**, with no pause |
| **Priority** | Important, and can wait a day: a town's request, stores running low | **A letter** at the side of the screen, as the game's own |
| **Routine** | Everything else | **An alert** ("3 new in the mail at Amber Eyrie") and **a lamp on the station**, until read |

- **Every sender can be set apart** in the window: pop-up, letter, alert and lamp, inbox only, or off. And how often: only when something is wrong, daily, weekly.
- **The sender writes the grade, and the player's choice wins.** Strangers never get above Routine.
- **The alert is one line for the whole colony**, never one a message.

## How much is kept

- **Mail waits until it is collected** [O]. It has no time limit, wherever it is held.
- **The limit is 1,000 messages in all** [A], for "quite reasonably high" [O]: in the inbox, waiting and kept. At about 2 kB each in the save that is about **2 MB**. The owner's own save is 364 MB, so
  a full mailbox would add about half of one per cent. [Worked out from the saved fields when built: 1.9 to 3.6 kB, by the length of the words and the number
  of postmarks. So 1,000 are 2 to 3 MB. A real save is still to be weighed: row 1221.]
- **At the limit, the oldest read Routine message goes first**, then the oldest read of any grade. What is unread, kept with a pin or still waiting somewhere never goes to make room. When nothing may go,
  a new Routine message is turned away and its sender is told.
- **A setting**, "Most mail kept": 250, 500, **1,000**, 2,500.
- **Reports** (SI63 of [signals intelligence](../signals-and-defence/signals-intelligence.md), built 29 Dec 2026, Framework 0.978.0): the colony's own reports keep the
  latest 50 of each kind [O; the 50 is A], and an older one goes by itself, read or not, unless it is pinned. This changes "what is unread never goes" for
  reports only; letters stay as above. Before it a report counted toward the limit like any mail, so by the code a box full of unread reports turned new
  Routine letters away [C: read in `MailboxRule`, and counted in the owner's save, where 848 unread reports filled the box; not seen happening in play].

## The rows

Each says what it lets the player do, what it stops, how it changes play, and who else notices.

### A. The mailbox

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| ML1 | **The inbox** | Every message is kept: who, when, grade, size, route, words. Read and unread, a pin to keep, search by sender. Today's towns' letters, letters from home, notes from research partners and answered pictures all come here | **Lets** the player reread and answer. **Changes** mail from a button into a correspondence. **Noticed by** the alert and the lamp | A saved list. Nothing runs | None |
| ML2 | **Postmarks and the route** | Each hop stamps the place, the time and the way: "Kestrel Point, 13th 23h, HF". The route is a line on the map | **Lets** the player see why one letter took an hour and another four days. **Changes** a mast from a figure into a postmark | A few words a hop, kept with the message | None |
| ML3 | **Four grades** | Flash, Immediate, Priority, Routine: the order on the air and [how it tells you](#how-it-tells-you). Answers take the grade of what they answer | **Lets** a short urgent word pass a long book on a slow link. **Stops** nothing | The mail's own order; data stays below every call [C] | None |
| ML4 | **Answer, and do it** | A letter that asks for something has the button that does it: load 200 steel, send medicine, show the last place. The same choices the game's own letters give | **Lets** the inbox be a place of work. **Noticed by** whoever asked | Each kind's worker offers its own | None |
| ML5 | **Whom you take mail from** | People you know get through. A stranger's first letter is marked as one, with Accept and Block | **Lets** the player shut somebody up. **Noticed by** nobody: a blocked sender is never told | A small list, saved | None |
| ML6 | **The outbox** | What waits to go, what for, and how long: "Waits for the band, 7 h". It can be called back until it has left | **Lets** the player write by day and send by night | As today's "Under way" | None |

### B. Carrying it across the planet

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| ML7 | **The HF modem** | Data in HF's own 3 kHz channel, fitted inside the HF station, the terminal and a desk with the all-mode set. [Its figures](#the-hf-modem) | **Lets** a colony with no satellite write across the world. **Stops** nothing. **Changes** HF, which carried talk, Morse and pictures. **Noticed by** every town with an HF set | One `ModeDef`, one upgrade, one research row. Inside the case, so nothing to draw | None |
| ML8 | **Places that hold your mail** | Up to three: friendly towns with a station, your other homes, your own masts and posts with a mailbox fitted. The window shows the hours each can be reached, so one can be chosen for the day and one for the night [O, after S3] | **Lets** mail reach you while you are off the air. **Changes** friendship: a town worth befriending for its place on the map. **Noticed by** that town | Chosen, saved. The hours come from the HF forecast, once a day a pair | **Low**: a town that turns on you keeps what it holds, until you are friends again |
| ML9 | **The mailbox on a mast** | A small computer in the cabinet of a relay mast, relay post or ground station. It holds mail, and sends it on by any way that place has | **Lets** a chain of masts carry mail that is never joined end to end. **Changes** a mast's worth. **Noticed by** raiders, as any mast: what it held is lost with it, and you are told what | An upgrade; inside the cabinet | **Low** |
| ML10 | **Step by step, and the best next step** | A message goes to the place from which it would arrive soonest, by HF, satellite, microwave or data radio, and is thought about afresh there. Three held stops at most [A] | **Lets** a letter take HF by night, then microwave. **Changes** nothing the player must do | [The cost](#cost) | None |
| ML11 | **Set hours, and a person at the desk** | The machine connects by itself four times a day, at the hours the player sets. **A colonist at the station connects at once**, tries every band, and works 3 dB weaker signals [A]. A new piece of radio watch work, "work the mail" | **Lets** a good operator matter. **Stops** nothing when everybody is busy [O]. **Noticed by** the operator, who reads the subjects as they come in, and has a word about it | One look at each set hour; a job | None |
| ML12 | **Mail for the road** | A convoy or aircraft with a modem collects and sends at any station that holds mail, and by its own HF set at a halt. A letter can be sent to a convoy | **Lets** news reach people who are away. **Noticed by** the crew: a letter from someone dear lifts them for days [C, as letters between homes do] | The vehicle's own reach, asked when a session starts | None |
| ML13 | **The mailbag** | What is too big for the air (a book on HF) can be written to a case and go by road, boat or drop pod. This is DL51 of [data over the radio](radio-data-links.md) | **Lets** the truck win where it should. **Noticed by** whoever robs it | An item, saved with its pieces. Its picture is bought | **Low** |
| ML14 | **Echo** | Send an empty message to a place; it returns with the path it took | **Lets** a player test a route before trusting it with a plea | One small message | None |

### C. Your own people report

The reports come from any of our mods, through one door ([where it goes](#where-it-would-go)). Each report is graded, and only goes if the place it comes from can send it.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| ML15 | **Where they are** | Position beacons: DL39 and the owner's own pick of 26 Nov ([the fleet on the air](radio-fleet-ideas.md#1-position-beacons-as-aprs-does-o-picked-the-agents-first-recommendation)). The beacon stays a tiny signal and a mark on the map. Mail brings what it means: **"Overdue: the tanker. Last heard 13th, 22h, 12 km north of Hollow Creek"** | **Lets** a lost vehicle leave a trail. **Noticed by** the fleet board, the roll call | One reach a vehicle a game hour, settled when sent | None by itself; see ML27 |
| ML16 | **A trip's report** | At a halt, a convoy writes what happened: the road, fuel, wounds, what was met | **Lets** home follow along. **Noticed by** those who love someone aboard | Written from the trip record vehicles keep [not read] | None |
| ML17 | **Far places** | A depot's fuel, an outpost's battery, a mast's dish knocked askew. DL40 | **Lets** far things be watched. A figure is as old as its last report | One small message a chosen time | None |
| ML18 | **The other home** | Stores each week, what runs low, and "please send 200 steel" with the button that loads it. DL49 | **Lets** two homes be run as one by people who write to each other. **Noticed by** both | The stores the game already counts | None |
| ML19 | **The works and the fields** | At another home: the soil test is done, the fertiliser works is out of sulphur, the first frost took the beans | **Lets** a home that is off screen speak up. **Changes** nothing on the map you are looking at: there, our alerts do this already | Each mod hands over a line where it has an event already | None |
| ML20 | **Someone far away writes home** | A colonist with a convoy, at a camp or lent to a town writes to their partner, friend or parent, in their own manner | **Lets** the player see who misses whom. **Noticed by** the one who gets it, whose mood it lifts, and by the writer when it is answered | The letters' grammar. A few a season | None |
| ML21 | **A patient's readings** | Sent to a far doctor, who answers with advice that counts as a call would, some hours later. DL41 | **Lets** a colony with a weak signal and no doctor still get help. **Noticed by** the patient | The advice rule that exists [C] | None |

### D. Ask, and it comes

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| ML22 | **The list of what can be asked for** | A page of things with sizes: prices, weather, HF openings, regional news, a lead, a book. Tick them once or have them each week. A request is 200 bytes; the answer is what costs | **Lets** information be something you order. **Changes** an evening's session: what is worth the air? **Noticed by** the town that answers: a little goodwill for a big favour | Each is a `SatelliteMailDef` with a worker, so others can add more in XML | None |
| ML23 | **Prices** | What the towns in reach buy, sell and pay. DL34 | **Lets** a caravan be planned. Old prices go stale | The trade net's own figures [C] | None |
| ML24 | **The weather chart** | DL33, feeding [the weather station](../world/weather-station.md)'s forecast. Waits for that record's first slice | **Lets** a forecast come from afar | That record's rule | None |
| ML25 | **HF openings** | A week's forecast from a town with a better sounder than yours | **Lets** a small station plan its nights | `HfForecast` | None |
| ML26 | **A lead** | Where somebody saw a wreck, a ruin or a camp, with a sketch map. DL36 | **Lets** exploring start at the desk. **Noticed by** the world map | The game's own sites [not read] | None |

### E. The world writes, and what can go wrong

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| ML27 | **Others may read it** [O: off at first] | With the setting on, an enemy within reach of any hop on the air may read plain mail: silver on the road, a home with few guards, a convoy's trail. They act on what they read and nothing else | **Lets** raiders be clever for a reason the player can see. **Changes** what is written in the clear, and which way it goes: microwave is narrow and hard to overhear. **Noticed by** them | One roll a hop, when it crosses, over the enemies in reach | **High**: a convoy or an empty home. Its setting starts off |
| ML28 | **Code books** | A pair of books made at a desk and **carried by hand** to the other home or town. Mail between the two is then sealed. Lose one with a caravan, and it is read again until a new pair is made | **Lets** care be rewarded. **Changes** the first visit to a friend: bring the book. **Noticed by** whoever takes it off a body | An item that looks like the game's own book [A] | None beyond ML27 |
| ML29 | **Towns write first** | A request, an invitation, thanks, a wedding, a death, a quarrel with a neighbour, news of a raid that went past them. The research partners do this already [C] | **Lets** friendships go on between visits. **Noticed by** the town: an answer counts, and silence is remembered a little | One chance a game hour, as far calls [C] | None |
| ML30 | **People you have met** | A guest you healed, a prisoner you let go, a child who moved away, a trader who liked you | **Lets** a kindness come back as a letter, years later. **Noticed by** whoever knew them | The game's own people of the world | None |
| ML31 | **Junk** | A prince of the Empire with silver to move; knee oil; a newsletter nobody signed up for. **Silver is lost only if the player sends it**, and everyone who saw it will bring it up | **Lets** the player laugh. **Noticed by** the colony, for days, if they paid | Word lists in XML | None unless you pay |
| ML32 | **Not meant for you** | A letter for somebody else arrives. Send it on and two strangers owe you one; or read it, and know something | **Lets** small decency or small mischief. **Noticed by** both, if sent on | One message, two outcomes | None |
| ML33 | **The stranger who tells the truth** | One letter in many: the silver is real, the wreck is there, the child does need a doctor. It reads just like the junk | **Changes** how quickly junk is thrown away. **Noticed by** whoever wrote it, if nobody came | The junk's own path, with a true end | **Low** |
| ML34 | **False letters** [O: traps, with their own setting] | A letter in a town's name, sent by an enemy: meet us at the ford. **It can be seen through**: the postmarks are wrong for that town, the wording is off, the stamp is an old one, and a sealed letter cannot be forged | **Lets** the careful reader win by reading. **Changes** the postmarks from decoration into evidence. **Noticed by** the real town, if asked | The ambush the game already has for caravans | **High**: people may be lost. Its setting starts off |
| ML35 | **The last letter** | A town that is wiped out may have mail still waiting somewhere. It arrives as if nothing had happened | **Lets** the world be sad. **Noticed by** whoever wrote to them | Nothing: mail waits until collected | None |

## How it looks

The owner's card 1: the three looks, each in its own place. One window, over the station's **Mail and data** button.

- **The world, on top.** The planet laid flat in its hexes, with day and night where they are now. Homes are lit diamonds, towns are dots in their faction's colour. Letters travel as small envelopes on
  arcs coloured by the way: **amber HF, blue satellite, pink microwave, green data radio**. A hop that is shut is dotted, and says when it opens.
- **The letter, on paper.** Typed words on ruled paper, a stamp and a ring of postmarks. **The stamp is drawn in code** from the faction's colour and sign, as QSL cards are [C]. A postmark's tilt and ink
  differ a little each time, from the message's own number, so it never changes between looks.
- **The radio, along the bottom.** A falling picture of the signal, blocks that fill as they cross, and the operator's log. At rest, a thin line of noise.
- **On the map outside**, the station has a small lamp that blinks while something is unread; on the world map a thin amber line runs along an HF hop while mail crosses, under the setting the microwave
  beams have.
- **Text is never only in colour**: every grade, way and state has its word beside it. The map's motion stops with the game's pause.

**Pictures to buy:** only the mailbag (ML13). Everything else is drawn by the game from its own data, or is inside a case.

## The HF modem

| Figure | Value | From |
| --- | --- | --- |
| Width | 2,400 Hz, inside one 3 kHz HF channel | [A], near the wide HF modes tested in [S4] |
| Least signal over noise | −5 dB | The lowest tested in [S4] |
| Top speed | 5,900 bit/s | 44,400 bytes a minute at 30 dB [S4] |
| Short of Shannon's limit by | 6 dB | [A], as our other data modems have |
| With the fixed-speed setting | 600 bit/s | [A]. The limit at −5 dB is 950 |
| With the steps setting | 300 bit/s at −5 dB, 1,200 at 0, 2,400 at 5, 3,600 at 10, 4,800 at 15, 5,900 at 20 | [A], each under the limit there |
| Largest message by HF | 120 kB | [S2] |

| What | Size | On the air at 12 dB | Waiting |
| --- | --- | --- | --- |
| Position report | 100 bytes | under a second | For the band |
| Letter | 2 kB | 3 seconds | For the band |
| Prices | 4 kB | 6 seconds | For the band |
| Weather chart, picture | 30 kB | 43 seconds | For the band |
| Book | 24 MB | 9½ hours | **Not by HF**: satellite, microwave, or the mailbag |

**The speeds are for a steady signal.** [S4] measured its modes slower over a fading HF path. Ours takes 3 dB off for it [A] (settled in slice 2).

## Cost

Performance first, as the radio's rules ask. **Every figure here is a reading of the code, not a measurement**; each slice is recorded with `scripts/perf.py` when built, asking the owner first.

- **A kept message costs nothing.** It is words in a list. Only the open window draws it.
- **What waits is looked at once a game hour**, and at the set hours. With nothing waiting, one comparison.
- **Finding the next step** is asked when a message is posted or held, and then once a game hour while it waits. It looks at few places: this one, the end, and up to three holding places for each.
  That is 16 pairs at most. Each pair's HF hours are worked out **once a game day** and kept: 12 looks ahead a pair, 192 link sums for a far letter in all, done a pair at a time. `HfOutlook` does 144 in one
  go today, and its note says a few milliseconds [C].
- **Crossing** is settled when a hop starts and when it ends, never by the tick.
- **The map picture** is drawn once to a texture and kept; day and night is one strip over it, redrawn a few times a minute. The falling signal runs only while the window is open.
- **The lamp** is one small glow that is drawn with the station, only while something is unread.
- **Reports** are made where an event already happens. No mod looks for something to say.

## Settings

| Setting | Default | Why |
| --- | --- | --- |
| Most mail kept | 1,000 | Card 7 |
| Enemies may read plain mail | **Off** | Card 4; risk **high** |
| False letters | **Off** | Card 6; risk **high** |
| Strangers write to you | On | Junk and truths cost nothing unless the player acts |

How each sender tells you, and how often, belongs to the colony and is kept in the save, not in the mod's settings. **How fast a data link runs** stays the one setting that changes the physics.

## Where it would go

- **The inbox is D'thorga Framework's** [A]: a message, its grade, its route and a list, with one call any mod can make ("this place reports this"). **Nothing in it knows about radio.** D'thorga Radio
  Framework says whether and when a report can travel. Without the Radio Framework no report is made, and the mods' alerts and letters stay as they are today.
- **In the Radio Framework:** the HF modem, the places that hold mail, the next step, the session, the window. `SatelliteMail` becomes one of the ways a piece travels.
- **Game-free rules, with tests:** the grade order, what goes first at the limit, the next step over a table of hours, who can read a hop. Nothing in them touches the game.
- **Words are in XML**: rule packs for each kind of writer, as the research partners' are, so other writers can add to them.
- **Stable from the first version:** the kinds' defNames and the saved keys of a message. A kind that is gone leaves its message readable: the words are saved as written.
- **Removing the mod** takes the mailbox with it, and nothing else.

## An order of slices

The owner chose that mail across the planet follows the inbox. The cutting, and the order after that, are the agent's [A].

| Slice | Rows | What you would see |
| --- | --- | --- |
| **1. The inbox** | ML1 to ML6; the window without the radio strip; the alert and the lamp | Today's mail is kept, on paper, with the postmarks of the ways it has now. You can answer |
| **2. Across the planet** | ML7 to ML11, ML14; the radio strip, HF's arcs on the map | A letter waits for the night and crosses the world |
| **3. Your own people** | ML12, ML15 to ML21 | Beacons, overdue convoys, the other home's stores, letters from the road |
| **4. Ask, and it comes** | ML22, ML23, ML25, ML26; ML24 once the weather station is there | Things ordered by size |
| **5. The world writes** | ML29 to ML33, ML35 | Friends, strangers and princes |
| **6. Eyes on the mail** | ML27, ML28, ML34, and the mailbag ML13 | Code books, and a reason to read postmarks |

**It stands on work that is not yet tested in game**: satellite mail, data radio, microwave and HF data all shipped in the last few days. Slice 1 touches `SatelliteMail`'s answers and its window only. A round
of testing of the mail there is today, before slice 2, would find faults while they are cheap.

## Slice 1 as built

On the owner's word of 4 Dec 2026: "Go with Slice 1, please! ^ ^" [O]. Framework 0.439.0 and Radio 0.184.0; test rows 1214 to 1224.

| Part | Where | What it is |
| --- | --- | --- |
| The mail itself | `PhobosFramework/Mail/PhobosMail.cs`, `PhobosMessage.cs` | One saved list for all homes, the senders and what is settled about each. Any mod can post |
| Its rules | `PhobosFramework/Rules/MailboxRule.cs` | Grades, how each tells, what goes at the limit, what goes on the air first. Tested without the game |
| Postmarks | `PhobosRadio/Services/MailRoutes.cs`, `IMailPiece.Crossed` | A piece notes each place as it crosses a leg: towers, relays, far ground stations and satellites by name. Nothing looks for them in between |
| What the radio posts | `PhobosRadio/Services/RadioMail.cs` | Answers, pictures, books, what other homes send, and researchers' letters |
| The window | `PhobosRadio/UI/Window_RadioMail*.cs` | Inbox, Under way, Write, Who writes |
| The paper | `PhobosRadio/UI/MailPaper.cs` | Stamp, postmarks and signature, all drawn in code: no bought pictures |
| The map | `PhobosRadio/UI/MailMap.cs` over the UI kit's `KitMap` and `KitMapPicture` (`PhobosFramework/Kit`, since Framework 0.844.0), `Rules/FlatMapRule.cs` | The ground painted once to a picture, at most 2 ms in a frame; night laid over it afresh every quarter of a game hour or so |
| The lamp | `CompRadioMarks`, mark `MailLamp` | Amber, two winks every two seconds of play, on the desk, the terminal and the HF station |

**What differs from the design, or was settled while building [A]:**

- **A stranger's letter only ever counts as Routine**, so a town that writes first out of the blue lights the lamp, and does not come as a letter at the side. One you work with does.
- **Flash pauses the game only if the player's own options pause it for a major threat.** Immediate never does.
- **Researchers write in their own names**: what is settled about one is not about their town.
- **Grades for researchers' letters**: notes are Routine; a project finished, a doubt, and a town's question are Priority.
- **What a letter brings comes whether or not it is kept.** Blocking costs only the words.
- **At the limit the player is told once a day at most** that a letter was turned away.
- **"How often"** for each sender waited for [slice 3](#slice-3-as-built): until somebody reports by the clock there is nothing to set.
- **The station's pane and the world map** are as they were; the radio strip is slice 2's.
- **The map's picture and the lamp are not yet measured in play** with `scripts/perf.py`: that asks the owner first.

## Slice 2 as built

On the owner's word of 4 Dec 2026: "Go with Slice 2, please! ^ ^" [O]. Radio 0.188.0; test rows 1273 to 1284. D'thorga Framework is as it was, and no setting is new.

| Part | Where | What it is |
| --- | --- | --- |
| The HF modem (ML7) | `Defs/Radio/Modes.xml` (`PhobosRadio_DataHf`), two upgrades, research **HF data** | The [figures above](#the-hf-modem), and 3 dB off for fading. No message over 120 kB |
| When HF is open | `Services/HfMail.cs` | For each pair of places, a day of 12 looks ahead, one look a tick and only for pairs somebody asks about. At most 64 pairs are kept, and none is saved |
| The rule of steps (ML10) | `Physics/MailStepRule.cs` | When a message is across hour by hour, and the soonest way over a table of places. Tested without the game |
| Who holds mail, and when (ML8, ML11) | `Services/MailPlaces.cs` | Up to three places and four hours, saved with the mail |
| The mailbox (ML9) | `Services/MailPlaces.cs` (`Mailboxes`), the mast and the post | Fitted by a caravan for 25 steel and 3 components [A] |
| A message on its way | `Services/MailSteps.cs` | What it is held at, the step it is on, the plan, and the sessions kept for the strip |
| A person at the desk (ML11) | `Work/MailDesk.cs` | **Radio watch** work, about 35 minutes, offered only while they would be an hour sooner than the machine |
| The echo (ML14) | `Defs/Radio/SatelliteMail.xml`, `SatelliteMailEcho` | One kind for towns and one for homes; nobody there writes, so it comes straight back |
| **Places and hours** | `UI/Window_RadioMail.Places.cs` | The fifth tab: the hours set, the places chosen, and each place's day in 24 boxes |
| The radio strip | `UI/MailStrip.cs` | Along the bottom of the mail window: a falling picture of the modem's 3 kHz, the message as blocks, and the last sessions, which play again on a click |
| The maps | `UI/MailMap.cs`, `UI/BackboneView.cs` | Amber arcs, dotted with a time where the way is still shut; on the world map a thin amber line while a letter crosses |

**What differs from the design, or was settled while building [A]:**

- **When it goes by steps:** only where that is an hour sooner than a satellite or data radio straight there, or where nothing else would take it. A further stop must save an hour.
- **Who calls whom:** a home calls at its set hours and answers at any. Towns call each other at any hour. One list of hours serves every home, each by its own clock.
- **"Tries every band" became the best band of the hour now.** The machine's plan looks every two hours, so a person finds openings it would miss, on 3 dB less.
- **A mailbox has no HF set.** It passes mail on by microwave, data radio or a satellite, as the place has. A far ground station is a mast or a post, so it takes one too.
- **HF's channels are not counted for mail** [simplification]. A home's letters cross one after another.
- **A mailbox is one of the places that hold mail as soon as it is fitted**, if there is room.
- **An answer that has left a town comes home** even if that town turns hostile. A hostile town keeps what it holds until you are friends again, and then sends it on.
- **A satellite takes a held letter whole**, from one pass to another, and it is lost only if it is aboard when the satellite dies.
- **Joint research never goes by HF**: the smallest round is 1,000 kB.
- **Working the mail gives a mood of +2 for a day**, the same however many went through.
- **The falling picture is drawn for the look of it.** It measures nothing, and its tip says so.
- **Not yet measured in play** with `scripts/perf.py`: that asks the owner first.

## Slice 3 as built

On the owner's word of 4 Dec 2026: "Before proceeding with Slice #3, just make sure any other sessions aren't working on it already, or already have finished it" [O]; none was. Radio 0.189.0, Framework 0.442.0, Farming 0.10.0 and Medical 0.46.0; test rows 1297 to 1315. No setting is new or changed. No picture was bought.

| Part | Where | What it is |
| --- | --- | --- |
| Where they are (ML15) | `Services/LastHeard.cs`, `Physics/OverdueRule.cs`, `PhobosRadio.Vehicles/RoadSource.cs` | One look an hour at each caravan, convoy and aircraft, by the way home its pane already keeps. 96 places of a trail are kept |
| Mail for the road (ML12) and a trip's report (ML16) | `Services/RoadPost.cs` | Letters to them, read out or fetched; what they have for home, sent by radio or left at a place that holds mail |
| Far places (ML17) | `Services/FarPlaces.cs` | Relay masts and posts with data gear, and depots, garages and other outposts on their tile or beside it |
| The other home (ML18, ML19) | `Services/HomeReports.cs`, `Physics/StoresRule.cs` | Stores, what runs low, what has happened, and the button that loads it |
| The door for any mod's news | `PhobosFramework/Mail/PhobosReports.cs`, `Rules/MailReportRule.cs` | What happened is posted, what stays wrong is asked for. Crops and works (Framework), fields (Farming) and care (Medical) use it |
| Letters in somebody's own hand (ML20) | `Services/RoadLetters.cs`, `Defs/Radio/Road.xml` | Eight manners by trait over one shared pack. `tests/test_road_letters.py` proves each can be put together in every state |
| A patient's readings (ML21) | `Services/MailedAdvice.cs` | A kind of mail to towns and one to homes; the advice is a lift to one patient's carers |
| How it goes home | `Services/OwnPost.cs` | One road for all of it: microwave or data radio at once, else by steps, as any mail |
| What is seen | `UI/Window_RadioMail.Road.cs`, `UI/MailMap.cs`, `PhobosRadio.Vehicles/ReachDrawing.cs` | Blue diamonds, the trail, **Away from home** under **Write**, and how often under **Who writes** |

**What differs from the design, or was settled while building [A]:**

- **Overdue** is 12 hours after the hour they gave, and never within 6 hours of their last word. With no hour given it is 24 hours on the move and 72 standing. One message a silence, and a routine one when they are heard again. One never heard cannot be missed. After 30 days they are forgotten.
- **It opens by itself (Immediate)** and does not pause as Flash would: silence is usually only a hill.
- **Reports of a trip are daily, at a halt, by somebody able to write.** None comes from a crewless or flying one. The vehicles' own logbooks say what happened.
- **A letter to the road needs no modem there.** Home reads it out by voice, or a place that holds mail keeps a copy. The design asked for a modem in the convoy.
- **One letter at a time to each, every three days.** The colony gets a letter home every three days at most, and from one person every eight.
- **A reader answers by themself.** The player never has to keep up a correspondence.
- **Colonists lent by a quest** write from that faction's nearest town. The game does not say where they really are [simplification], so they get no answer.
- **One home takes the reports** and writes none: the one with most colonists until the player chooses. A report is due weekly, and the same day when something is wrong; what stays wrong is said again after three days.
- **"Send 200 steel" opens the game's own caravan window.** Sending it by a supply run of ours was not built.
- **A far place tells of what we model**: condition, keepers, links, mailbox, fuel, an outpost's own line of work. **An outpost's battery and a dish knocked askew are not modelled**, and nothing is made up for them. Garages and other outposts never count as trouble.
- **A place that is gone is not missed**: the player took it down, or its loss has a letter already.
- **The far doctor sees what a vitals monitor sees**, so the patient must lie beside a powered one. The advice closes half the gap between the two doctors' levels for three days, for that patient only. A call does the same at its best, and slows the carer.
- **Letters to and from the road do not count against the eight pieces** a home may have under way.
- **Not yet measured in play** with `scripts/perf.py`: that asks the owner first. By reading, it is one look an hour for each who is away, and one a day for each place and home.

## Slice 4 as built

On the owner's word of 4 Dec 2026: "go with Slice 4, please!" [O]. Radio 0.191.0; test rows 1316 to 1330. No setting is new or changed. No picture was bought. The Framework did not change.

| Part | Where | What it is |
| --- | --- | --- |
| The list (ML22) | `UI/Window_RadioMail.Ask.cs`, `SatelliteMailDef.asked` | The **Ask** part: a town, ticks, one press. The scanned book moved here from **Write** |
| Every few days (ML22) | `Services/MailOrders.cs`, `Physics/AskedRule.cs` | Standing orders, saved. One is looked at every 208 ticks, so each once an hour |
| Prices (ML23, DL34) | `Services/TownPrices.cs`, `UI/Window_PriceList.cs` | The game's own two price sums for the home's best negotiator. The last list from each town is kept |
| Regional news (ML22) | `Services/TownNews.cs` | Lines read from the world as it is: nothing is made up |
| HF openings (ML25) | `Services/HfWeek.cs`, `HfForecast.CarryAt` | Seven days for up to four places, by the sky every HF contact is weighed by |
| A lead (ML26, DL36) | `Services/TownLeads.cs`, `UI/SketchMap.cs`, `Physics/SketchMapArt.cs` | One of the game's own quests, told by our letter, with a sketch of the country |
| Drawings in a letter | `UI/AskedLetters.cs`, `UI/MailPaper.cs` | `IMailDrawing`: a kind's worker may draw under the words |
| One walk over the tiles | `KitNearestTile.cs` in the UI kit (`UI/NearestTile.cs` until Framework 0.844.0) | Taken out of the mail's map, and shared with the sketch |

**What differs from the design, or was settled while building [A]:**

- **Prices, news and HF openings cost no goodwill**, as they cost a town a few minutes. A lead costs 8 and a book 12 as before.
- **An order may come every 3, 7 or 15 days**; the design said weekly. Only what is free can be ordered, so an order never spends goodwill unseen. There may be 12 in all.
- **Questions are counted apart from letters**, eight at a time for each home, so that a round of orders leaves room to write.
- **Prices are for each town, a book and a lead for each faction**: a new field, `perTown`.
- **A price list is what was true when it was written.** It is called old once the town's own day for new stock has passed. Trade with them in between is not followed.
- **What they pay** is asked for what the home counts as resources, with what the stores report and the trade net watch. Single weapons, clothes and works of art are left out: each has a price of its own.
- **The "better sounder" of the design is not modelled.** Every town with an HF set can answer. What its letter has over the station's own forecast is **the luck of each day**: the station shows on how many days in a hundred a band opens, the letter on which. That luck is settled by the day, the band and the two
  places [C], so it can be told before.
- **A week of HF is not kept in the save.** The letter keeps where, from when and by which bands, and the picture is worked out again each time it is opened, one day of one place a frame. It comes out the same.
- **A lead is a quest the game makes.** With Odyssey it is one that the game's traders pass on, from any mod; without it, an item stash, or with Ideology an ancient complex. It is near the home and not near the town, as the game places it.
- **The letter takes the place of the game's own.** If the town is blocked or the box is full, the game's letter comes after all.
- **If no quest can be made**, the letter says so, the goodwill comes back, and they can be asked again at once.
- **ML24, the weather chart, is not built**: [the weather station](../world/weather-station.md) has no slice yet.
- **Not yet measured in play** with `scripts/perf.py`: that asks the owner first. By reading, it is nothing with no orders; one price list is about a hundred price sums when it comes; a sketch is 2 ms a frame for some ten frames, once.

## Slice 5 as built

On the owner's word of 4 Dec 2026: "Go with both Slice 5 and 6, please! ^ ^" [O]. Radio 0.196.0; test rows 1491 to 1506. One new setting, **Strangers write to you**, on. No picture was bought. The Framework did not change.

| Part | Where | What it is |
| --- | --- | --- |
| Who writes, when | `Services/WorldPost.cs`, `Physics/WorldPostRule.cs` | One look a game hour. A letter is handed in at a real town and comes by whatever carries mail |
| One matter, from its first letter to its end | `Services/WorldAffair.cs` | Saved: who, what about, what was answered, what is still to come of it. **Since 0.588.0 it may wait for something to come true** instead of ending ([long affairs](../mail-and-data/research-letters-and-payback.md#rw-s4-long-affairs-signals-and-society-05880)) |
| The letters | `Defs/Radio/WorldMail.xml`, `Defs/WorldLetterDef.cs` | 18 Defs with their words, figures and moods. Anybody can add more |
| What each means | `Services/WorldLetters.cs` | A worker for each sort: news, thanks, alive?, a new leader, a request, a feast, a quarrel, the met, kin, a prince, a sale, a map, a newsletter, a chain letter, a sick child, not for you, the last letter |
| People you have met (ML30) | `Services/PeopleMet.cs` | Who was tended, let go or traded with, kept by the game until they have written |
| The last letter (ML35) | `Services/PeopleMet.cs`, `LastLetters` | The towns you write with, as they were last seen |
| The answers | `UI/RadioMailWorkers.cs`, `RadioMailWorld` | Buttons under the letter, each with what it does and what it costs |

**What is so, and what is made up:**

| Letter | What of it is so in the game |
| --- | --- |
| Are you alive? | A raid really came, and the name is the raiders' |
| A new leader | Their faction's leader really changed |
| Thanks | You really did their faction a favour: about one favour in three is written about |
| A request | Any caravan can bring it and is paid; a gift that holds it counts too. Nothing dearer than their people know |
| A feast | It is on that day, at that town. Whoever of yours stands there is a guest |
| A quarrel | Two real towns within 45 tiles of each other, and your word changes what both factions think of you |
| People you have met, and kin | The same person as in the game, and the same one walks in if they ask to come and you say yes |
| Not for you | Opened, it holds that town's real prices or one of the game's own quests; or only that somebody misses somebody |
| **Everyday news** | **Since 0.590.0, what is so of that town** ([RW30](../mail-and-data/research-letters-and-payback.md#rw-s5-the-board-signals-and-society-05900)): its fields, its season, its halls, who was lost, what it is short of. With nothing to tell, small talk that claims nothing. Before, it was made up |

**What differs from the design, or was settled while building [A]:**

- **How often:** a letter from a town, kin or a stray one about every 6 days, and one from a stranger about every 9, taken over a long time, and never two such within a day. Rules Def, `worldTownDays` and `worldStrangerDays`. **Nothing caps the total of unasked mail**; the owner chose one budget for all of it on 29 Dec 2026, [built in 0.582.0](../mail-and-data/research-letters-and-payback.md#as-built) (RW28).
- **An answer is mail, and counts when it is there.** It can be lost or called back, and the question then stands again for three days.
- **Silence costs nothing by itself** but that the same town writes less, until you answer it once.
- **Whether a stranger is honest is settled when they write, and their letter reads the same either way.** A test holds the words to that. **Since 0.582.0 it is a fact of the town it was handed in at**, no longer a roll [O, card 4 of 29 Dec 2026, [RW35](../mail-and-data/research-letters-and-payback.md#as-built)]: before, one prince in six, one seller of oil in six, one map in five and two sick children in five were true. A prince asks three times at most, for half as much again each time.
- **A child who was real and whom nobody helped dies**, and one letter says so. No goodwill is lost; everybody at home feels it for six days.
- **A doctor's letter may be enough**: 4 % for each level of Medical, 70 % at most. If it is not, the medicine can still be brought.
- **Goods that come with a letter are set down where traders' goods land** [simplification]: whoever carried them is not seen.
- **Who was good to a guest** is whoever the game remembers as their rescuer, and otherwise the home's best doctor; for a prisoner, the best talker [simplification].
- **At most 12 people you have met are kept**, and each writes twice at most. The game is asked to keep them, and told when that is over. **If the mod is removed while some are kept, those few stay among the world's people** and nothing else comes of it.
- **They write from a town of their own faction**, whichever can reach you, and not from where they really are: the game does not say where its people live.
- **The last letter** comes only from a town you have written with, by way of the next town that still talks to you. Its first postmark is the town that is gone.
- **Related things by voice and by road stay as they are**: [a radio friend's news](radio-life-on-the-air.md#rn24-friends-with-lives-0800), [runners with a request](radio-life-on-the-air.md#rn46-a-runner-with-a-request) and [pen friends by caravan](radio-life-on-the-air.md#rn47-pen-friends-by-caravan). They serve who has no
  mail. This asks for a station that can take mail in.
- **One Harmony patch**: a look at whoever walks off a home's map, before the game forgets how often they were tended. It changes nothing.
- **Not yet measured in play** with `scripts/perf.py`: that asks the owner first. By reading, it is one look an hour at 12 matters and 12 people at most, and one walk over the settlements a day.

## Slice 6 as built

On the owner's word of 4 Dec 2026: "Go with both Slice 5 and 6, please! ^ ^" [O]. Radio 0.197.0 with Framework 0.444.1; test rows 1507 to 1521. Two new settings, both **off**: **Enemies may read plain mail** and **False letters**. Its two pictures came a little later, in Radio 0.200.1.

| Part | Where | What it is |
| --- | --- | --- |
| Others may read it (ML27) | `Services/MailEyes.cs`, `Physics/MailEyesRule.cs` | One roll when a plain report crosses a hop on the air; what was read is saved, and acted on hours or days later |
| Code books (ML28) | `Services/CodeBooks.cs`, `Things/CodeBook.cs`, `Work/CodeBookWork.cs` | Written at a radio station, carried by hand. `PhobosMessage.isSealed` is the Framework's part |
| False letters (ML34) | `Services/WorldMeetings.cs` | One more letter of slice 5's kind, `PhobosRadio_TownMeeting`, which a town writes whatever the setting says |
| The mailbag (ML13) | `Services/Mailbags.cs`, `Things/Mailbag.cs` | Too big for the air: packed, carried, and opened at home |
| Where a thing is that is carried by hand | `Services/HandCarried.cs` | One rule for books, bags and [joint research](radio-data-links.md)'s cases, which had its own copy |
| What is seen | `UI/MailPaper.cs`, `Window_RadioMail.*` | The red wax seal, drawn in code; **Sealed** and **Plain** where you write; **By mailbag**; the code books under **Places** |

**Who can hear what:**

| How it crosses | Who may read it |
| --- | --- |
| VHF and UHF (data radio, beacons' stations) | An enemy town whose radio has a real link to the sender |
| HF | Up to three enemy towns with HF, as the sky carries it far [simplification] |
| Satellite | Enemy towns within the rules' search of either end on the ground, at half the chance |
| Microwave, light, by hand, by pod | Nobody |
| Anything sealed | Nobody |

Each who hears it has 15 % to have somebody listening, three of them at most. [Authored, as every figure in this slice is.]

**What each does about it:**

| | On the road | At a home |
| --- | --- | --- |
| **What is read** | A caravan's or a convoy's report | A home's report to another home, which says how many live there |
| **What comes of it** | The game's own ambush, 3 to 10 hours after | The game's own raid, at three quarters of its strength, 1 to 3 days after |
| **When nothing does** | They have turned aside, or are more than 10 tiles from where they said they would be | Many live there: 60 % with four people or fewer, 35 % to eight, 15 % above, and 20 more if something is wrong |
| **At most** | One in 8 days | One in 20 days |
| **What the player is told** | In the letter of the ambush: which report, when, and on which stretch | The same |

**What differs from the design, or was settled while building [A]:**

- **Only reports tell enemies anything.** Prices, orders, letters to towns and drawings do not: there is nothing in them to act on. A silver load is not read from them either.
- **One thing read at a time of each sort.** While they are on their way for one report, the next is not rolled for.
- **A vehicle convoy is asked first, as for any ambush**: that goes by [the rule vehicles already have](../../player-guide/vehicles-on-the-road.md).
- **A code book costs time alone**, about 4 hours at a station (rules Def, `codeBookHours`), and no material. The one who writes it needs no skill.
- **One for the road** works for as long as a caravan or a convoy carries it, and any home reads what was written with it. It was not in the design: without it, a report from the road could not be sealed at all.
- **A gift to a town hands its book over too**, so it can go by drop pod or a supply run.
- **A lost book ends its pair at once.** The design had it read again by whoever took it; here the colony hears of the loss and stops using it [simplification].
- **4 goodwill for a town that is trusted with one**, once for each town.
- **A town really does ask to be met, setting or no setting.** The place is a free one near the middle of the caravan way, 0.6 to 7 days on foot, with at least three days to spare. Who comes trades from the town's own stock, for 4 goodwill the first time. If nobody goes, they write once that they waited,
  and it costs nothing.
- **With False letters on, two in five of them are false.** The words are the same. **Two things are wrong with each**: its first postmark is another town's, and its stamp's colour, its signature or its season does not fit. One who looks closely finds it at 25 % and 3.5 more for each level of Intellectual, once, 95 % at
  most. Asking the town by mail is sure, and worth 2 goodwill.
- **A town that has your code book never writes without it**, so a false letter in its name is seen through as it comes, and the letter says so.
- **Who forges a letter is any enemy with a town**, and the town it is handed in at takes in anybody's letters [simplification].
- **A meeting that is an ambush is the game's own ambush**, by a Def that nothing but the mail starts.
- **Mailbags are offered only where nothing on the air would take it** and it is too big for HF: that is the only place where the design's "let the truck win" was missing, as a satellite or microwave is quicker than a caravan. A town is asked by a small letter, packs it in the time it would take to answer, and keeps it
  until it is fetched.
- **A bag between homes opens at the home it is for**, or at another if that one is no more. A town's bag opens at any home.
- **Pictures:** the book and the bag had the game's own picture of a schematic in a colour of their own at first. Since Radio 0.200.1 each has its own, bought on the owner's word of 4 Dec 2026 ("Go with pictures for both, please!") and picked by them: try 1 of both. Four tries cost US$0.22. The place on the world map has the game's picture of peace talks.
- **If the mod is removed**, code books, mailbags and the place on the map go with it, as any mod's things do.
- **Not yet measured in play** with `scripts/perf.py`: that asks the owner first. By reading, with both settings off it is nothing but one look an hour at whatever books, bags and meetings there are; with the first on, one evaluation of the links from a few enemy towns when a plain report crosses, which is some times a day.

## Moving the map

Radio 0.218.0 with Framework 0.463.0, 5 Dec 2026; test rows 1825 to 1827. No setting is new. The owner, of the map in the mail window: "You're not able to scroll that lovely map above? Is that by
design and on purpose for a reason?" It was not: the map framed itself, and moving it had never been thought of. Told how it could work, they said "Yup, we can absolutely do that" [O].

| Question | Answer |
| --- | --- |
| What it lets the player do | Look at any part of the planet, tell apart towns that lie close together, and click one that was not in view |
| What it stops them doing | Nothing. A drag that began on the map used to move the window; the rest of the window still does |
| How it changes what they do | A town to write to can be found by where it is, not only by its name in a list |
| What outside it notices | Nothing, on purpose: it is a way of looking |

- **What is painted is slid and stretched while it moves**, and is dark where there is no paint yet. The owner: "The player can approximate where they need to go on the map by lining up non-rendered areas with areas that are already rendered. It's a compromise, but a necessary one" [O].
- **It is painted afresh once it has been still for 0.2 s** [A], behind what is shown, and takes its place when done. The picture turns a little as it does: each has north up in its own middle.
- **A box in the middle when the painting is slow**, saying to pause the game: the owner's idea, "It's something I already do" [O]. It comes after 0.35 s with half a second or more still to go [A], and then stays until it is done. **Paused, it paints for 10 ms a frame and not 2** [A], so that the advice is true.
- **A click on empty ground is a way to move it with no drag**, and a press counts as a click until the mouse has gone 9 pixels, about twice the game's own distance [A]: for anyone whose hand is unsteady.
- **By hand it comes to 8 tiles from its middle to its edge**, twice as close as by itself, and goes out to the whole globe [A].
- **What the colours mean moved to a strip under the map**, with the buttons. Over the map it hid the places along its lower edge, as the owner's screenshot showed.
- **A fault found on the way** [C]: the map stopped widening at half the globe from its middle to its sides. As it is more than five times as wide as high, places over some 54 degrees apart from north to south did not all fit. Such a place was never in view, so the ground was begun afresh at each look, once a second of play.
- **Cost** [C], not measured: while it moves, the one texture it draws at rest. Afterwards, one painting, as when the window opens.

## Mail that came many times

Radio 0.220.1 with Framework 0.465.1, 5 Dec 2026; test rows 1881 and 1882. The owner: "the recent mail I have received has been duplicated over not only dozens of times, but hundreds of times". Their save held
254 letters, of which 252 had come in one tick. They were six answers, one of them 68 times. Read from the save, the log and the code [C]:

1. **A price list failed to open at 75 looks in a row.** `TownPrices.Negotiator` went through `FreeColonistsSpawned` while working out a stat. The game keeps one such list and fills it afresh whenever anybody asks for it, so a question asked in the middle breaks it off. Who asked is not known. It now goes through a copy.
2. **What was home was noted in a second list, which an error left uncleared.** Every look noted each waiting answer again, and the first look without an error opened them all. The counts fit: one copy for each look of 250 ticks an answer had waited. There is no second list now. `MailRule.TakeHome` takes what is home out of what is under way, so nothing can be taken twice.
3. **What came by steps was noted twice even with no error**, once by its last step and once by the look itself, since slice 2. That is why the one price list that failed came twice.

**One that fails to open is lost, and said to be** [A]: it is not tried again, as an error that stays would stop the player's mail for good. Whoever waited for it is told, as when a satellite dies with it aboard.

**The copies go when a save is loaded.** Two are the same when they were written and came in the same ticks, by the same way, from the same sender, about the same thing. Their words may differ, as each opening chose its greeting again; only among the colony's own reports do the words count. Pictures, books and quests that came twice are things in the world, and stay.

## The mock-up page

[Radio Mail Mock-up](https://claude.ai/artifact/47U22VnN3J82PFhAAYDUny), one file, made on 4 Dec 2026 and checked in a browser on a wide and a narrow screen.

- **It runs** the mod's speed rule (Shannon's limit less a shortfall, capped) on the figures above, with the signal on a slider.
- **It invents** its planet, places, letters and sizes, and opens an HF path when its middle is dark. The game has a real forecast.
- **It draws slower than it is**: an envelope takes over a second to cross, where a letter takes three seconds of game time.

**What it found:**

1. **HF's speed hardly matters for letters.** A letter takes 21 seconds at 0 dB and 3 at 20. What matters is whether the band opens. So an operator's worth is in finding an opening, not in speed (ML11).
2. **The 120 kB limit does real work.** It sends the book to the satellite or the truck without a rule written for books.
3. **The route has to be in words too.** On a small map two near places lie on top of each other, so the letter says "Route: Kestrel Point > Saltmarsh > Amber Eyrie" in a line.

## Limits and unknowns

- **How much a fading HF path slows the modem** is settled at 3 dB [A] in slice 2. The study's charts show the real figure, and only its text was read [S4].
- **A town that holds your mail** is taken to keep its set on at all hours [A], as faction towns are for calls [C].
- **Towns' own post**, between two towns that are not yours, is not worked out. Their letters start at the town that writes.
- **Trade ships and people in orbit** as writers: talking to orbit is being built by itself ([gear for talking to orbit](radio-orbit-gear.md)), and its people could write later.
- **Whether old letters in a save move into the inbox.** Settled in slice 1: they are shown there, read and without postmarks, and stay with their partner.
- **Amateurs may not hide their meaning** [S2]. Code books would not be allowed on real amateur bands. The rim has no such office [A].

## Lists that can be searched, ordered and filtered

Radio 0.219.0 with Framework 0.464.0, 5 Dec 2026; test rows 1828 to 1838. No setting is new. It is the first part of step 1 of [care, friends and frenemies by mail](radio-care-mail.md) (its rows CL1 to CL3), and stands by itself.

The owner, while that record was planned: "We need the ability to sort by various factors in other areas of Mail & Data, I have noticed. The ability to Filter might need expanding too from its very first inception. Can you do an analysis and see where we are falling short?" [O]

### Where the lists fell short [C]

Read in the code on 4 Dec 2026, before anything was changed.

| List | Search | Order | Filters |
| --- | --- | --- | --- |
| Inbox | Yes | Newest first only | All, Unread, Pinned, and "Only here" |
| Towns to write to and to ask | Yes | By name only, in a world with about 465 towns and bases | None |
| Under way | No | As sent | None |
| Who writes | No | Your own first | None |
| What can be sent or asked | No | As listed | None |
| Regular orders | No | As set up | None |
| Places that hold mail | No | Chosen first | None |
| Compare prices | Yes, of its own | Most towns first | None |
| Joint research, towns | No | Work in hand first | None |
| Station's Log | No | Newest first | None |
| QSL album | No | Date, faction or distance, **sorted again every frame** | None |
| Picture album | No | Newest first, **every picture drawn each frame, in view or not** | None |
| Papers not in a folder | No | By shelf | None |

**Each was written separately**, so each would have needed its own search, order and filters. One shared bar does it once.

### The owner's choices

Card 4 of that record. **(R)** marks the option the agent recommended.

| Question | Options | The owner's answer |
| --- | --- | --- |
| Which lists get the bar | **All of mail and data (R)**: the mail window, Compare prices, joint research and tapes; the Log and albums later. **Everything on the radio station**: those and the Log, the QSL album, the picture album and the papers, in this round. **Only the worst two**: the towns and the inbox | Everything on the radio station |
| How filters look and work | **One button, choices shown as tags (R)**. **Toggles always in view**, as All, Unread and Pinned were. **Typed words in the search**, such as from:saltmarsh | One button, choices shown as tags |
| Many letters at once | **Yes, on whatever is shown (R)**. **Yes, with tick boxes**. **Only mark all as read** | "Yes, with tick boxes, and I absolutely love how the vanilla game lets you drag and (un)tick many things all at once. We should make use of that here." |
| What a list remembers | **Order always, filters until you quit (R)**. **Both always**. **Neither** | "Both always, unless there's a strong reason to otherwise not do so :)" |

**No strong reason was found against remembering both** [A]. The one danger, a forgotten tick hiding a letter weeks later, is met another way: see "Nothing is hidden unnoticed" below.

| Question | Answer |
| --- | --- |
| What it lets the player do | Find one town among hundreds, one letter among a thousand, and deal with many letters in one go |
| What it stops them doing | Nothing. Every list starts in the order it always had |
| How it changes what they do | A list is asked a question ("who is nearest", "what is unread from this town") and not read from the top |
| What outside it notices | Nothing, on purpose: it is a way of looking. Counts, the alert and the lamp never look at what is ticked |

### How the bar works

- **A search box** on the longer lists. It finds several words in any order.
- **An order button**, and beside it a button that turns the order round.
- **A Filter button** opens tick boxes in groups. **Ticks under one heading widen what is shown** (allies or neutral); **headings narrow each other** (allies, and holding your code book). The boxes there can be dragged across too.
- **What is ticked stands as tags** above the list. A click on a tag removes it.
- **Nothing is hidden unnoticed.** The bar says how many rows the ticks keep out of sight, with one press to show all. A letter opened from an alert is shown whatever is ticked, and the ticks stay. A town or place that is chosen stays in view too.
- **Remembered with the game**, for each list by its name: a tick may name one colony's own faction or town. A tick whose faction, town or sender is gone drops out.
- **Rows the chosen order calls equal keep a fixed second order**, so nothing jumps about.

### Each list as built

Each keeps the order it had as its first choice. **Bold** marks what the plan's table did not have.

| List | Orders | What can be ticked |
| --- | --- | --- |
| Inbox | Date, sender, urgency, size, unread first | Read or not, pinned or not, urgency, somebody you know or a stranger, in a code or plain, sent to which home, sort of letter, sender |
| Towns to write to and to ask | Name, nearest, goodwill, faction, last written to, quickest answer now | Your stars, ally or neutral, has your code book, holds your mail, faction |
| Under way | As sent, soonest done, urgency, place | What it is doing; the way it goes |
| Who writes | Your own first, name, most letters, last to write | Who they are; how their mail tells you |
| What can be sent, and asked | As listed, quickest, smallest, least goodwill | Can go now or not; costs goodwill or not |
| Regular orders | As set up, next due, town, what is asked | Held up or not |
| Places that hold mail | Chosen first, nearest, name | Holds your mail or could; yours or another faction's |
| Compare prices | Most towns first, name, best price, biggest gap between towns, most in store | In your store or not, **one town or several**, type of goods |
| Joint research, towns | Work in hand first, name, nearest, most trust | Worked with before, a project under way, asking on the research net, field |
| Station's Log | Date, **callsign** | Sort of line, with whom, **with a callsign or not**; **a search** |
| QSL album | Date, faction, farthest, **callsign** | Kind of contact, faction, **band**; **a search** |
| Picture album | Date, sender, **callsign** | Sent or received, to be printed or not, **what it shows**; **a search** |
| Papers not in a folder | Where it is, project, stage, **field** | Its start used or not, **going into a folder or not**, field; **a search** |

**Left out, and why** [A]:

- **"Most hours open" for the places that hold mail.** The day's HF hours are worked out for a pair when asked, and the oldest answer is dropped to make room [C, `HfMail.Day`]. Asking for every place would cost many link sums and push out the answers the mail itself needs.
- **"In a folder or not" for papers.** That list holds only papers in no folder; what is in a folder is listed under its folder. "Going into a folder or not" took its place.
- **Tapes** come with step 2.

**Differences from the plan** [A]:

- **"Quickest answer now"** is worked out inside the window, a few towns a frame for 1.5 ms at most (`SliceBudgetRule`), and only while that order is chosen. The plan named the Framework's frame queue; this is simpler and stops with the window. An answer is worked out again once it is a game hour old, not "kept until the net changes".
- **"Last written to" was kept nowhere**, by the game or by us. It is saved from this version on (`MailTowns`), so a town shows "never" until something is sent to it.
- **The favourite star is drawn in code**, so it needs no picture.
- **The old "Only here" switch** is the group "Sent to", shown with more than one home.
- **Short lists** (what can be sent or asked, regular orders, under way) have no search box, and show the bar only with more than one or two rows.

### Many letters at once

- **A tick box on each letter**, with the game's own painting [G, `Widgets.Checkbox`]: press on one and go over the others to tick or untick them.
- **Nothing needs a drag.** One box ticks everything shown, and Shift with a click ticks all between two letters, for days when dragging is too much.
- **Read, Unread, Pin, Unpin, Throw away** for the ticked ones. Throwing away asks first, says how many, **leaves pinned letters**, and says how many are unread.
- **A tick goes when its letter is no longer shown**, so nothing out of sight is ever thrown away.
- The papers' tick boxes can be dragged across in the same way.

### Cost [C], not measured

- **Rows are put in order only when they, the search, the order or a tick changed.** A test counts it (`ListViewRuleTests`): asked twice with nothing changed, the work is done once.
- **Only rows in view are drawn**, and an inbox row's words are made once and kept until the list changes.
- **The QSL album sorted its cards every frame** before this, and **the picture album drew every picture each frame**. Both now work only on a change, and draw only what is in view.
- **"Quickest answer now"** costs link sums: at most 1.5 ms a frame, only while chosen and the window is open.
- **Nothing runs while no window is open.** The choices are a few words for each list in the save.

### For other mods

Each list has a name and a row type that other mods can rely on once released ([stability](../../modding/stability.md)): `PhobosLists.AddOrder` and `PhobosLists.AddFilter` add to a list by its name, and another mod's own list can use `PhobosListBar` as ours do.

## Links with other records

- **[Mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): RMD2 (a networked desktop sends mail), RMD21 (a letter's home may be a caravan) and X43 (devices sealed by the code books of ML28).
- **[Mail that answers back](radio-mail-answers.md#b-answer-becomes-a-reply)** (7 Dec 2026, design only): what ML4's Answer would become (a reply tied to its letter, with results shown), a Sent folder, more kinds, and pictures of ties. It also records the news letter's empty brackets and three more faults seen in play, found and not yet fixed. **ML24, the weather chart, is no longer blocked**: the weather station's first slice is built since (Framework 0.451.0); that record's MA33 takes it up.
- **[Data over the radio](radio-data-links.md)**: this record takes over DL48 (a mailbox station) and DL51 (data carried by road), and gives DL33, DL34, DL36, DL39 to DL41 and DL49 a place to arrive.
- **[Radio advice and relays](../radio/radio-advice-and-relays.md#relays)**: a relay mast or post gains a mailbox; data relays and their channels are used as they are.
- **[HF](radio-hf.md)** and **[HF across the planet](radio-hf-planet.md)**: the forecast and the bands.
- **[The fleet on the air](radio-fleet-ideas.md)**: beacons (its idea 1, built in slice 3), and listeners who wait on the road for what they heard (its idea 2) meet ML27.
- **[A laptop, a pocket terminal and a phone](../mail-and-data/remote-mail-and-data.md#a-laptop-a-pocket-terminal-and-a-mobile-phone-4-dec-2026)** (design only): this mail on other screens, and away from a desk.
- **[The weather station](../world/weather-station.md)**: the chart and the frost warning can be had by mail.
- **[Care, friends and frenemies by mail](radio-care-mail.md)** (design approved; step 1 built): therapy, tapes, pen pals and folders build on this mail. Its lists are the section above; **the quiet Care folder beside the inbox** (Radio 0.220.0, Framework 0.465.0) is [recorded there](radio-care-mail.md#the-care-folder-as-built).

## Who chose what

- **[O]** A system like Winlink, strikingly visual; the eight answers above.
- **[A]** Every row, figure, size, default and setting name; the fitting of the four grades to the owner's card 5; the limit of 1,000; the order of slices after the second; the mock-up and its letters.

## Sources

Read on 4 Dec 2026. Figures are the authors'; how they are used here is ours, and none of them has any part in this mod.

- **[S1] Wikipedia**, ["Winlink"](https://en.wikipedia.org/wiki/Winlink) (secondary): who runs it, who uses it, what it carries.
- **[S2] K7BFL and contributors**, ["Frequently Asked Questions (FAQ) about Winlink 2000"](https://winlink.org/sites/default/files/download/wl2k_faq_7.pdf), revised 10 Apr 2020: the hybrid network (Q164), limits
  (Q360), junk and the accept list (Q630 to Q670), grades (Q690), plain language.
- **[S3] "Configuring RMS Express For Radio Only"**, a guide kept at [qsl.net, W7OWO](https://qsl.net/w/w7owo/NewsletterArticles/RadioOnlyConfigurationAndTest.pdf), about Sept 2020, author not named in the text: pick-up
  stations, how a message is passed on, the printed path.
- **[S4] Tom Whiteside, N5TW**, ["A comparison of Winlink digital mode performance based on simulation results using the Teensy IONOS Simulator, Take
  Two"](https://winlink.org/sites/default/files/a_winlink_digital_mode_performance_comparison_based_on_the_ionis_sim_hf_vhf_channel_simulator_-_july_5_2020_0.pdf), 5 July 2020. Its text was read, not its charts. Signal to
  noise is over the simulator's 3 kHz. Simulator by Rick Muething, KN6KB, and Tom Lafleur, KA6IQA.
- **[S5] Wikipedia**, ["Automatic Packet Reporting System"](https://en.wikipedia.org/wiki/Automatic_Packet_Reporting_System) (secondary): Bob Bruninga, WB4APR, its speed and its relays. That Winlink is a registered mark was seen
  in a search summary only.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026): one budget for every unasked letter (RW28) and the stranger's honesty from who wrote (RW35), [built in 0.582.0](../mail-and-data/research-letters-and-payback.md#as-built); a letter's affair that waits for a fact of the world in place of a date (RW39 to RW41, RW43, RW48, RW50), [built in 0.588.0](../mail-and-data/research-letters-and-payback.md#rw-s4-long-affairs-signals-and-society-05880); design only: carriers as data (RW31), new kinds from real causes (RW32 to RW34), and more affairs that wait (RW42 to RW61).

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026, design only): SI63, noted above under "How much is kept". ML27's roll (an enemy in reach may read plain mail) would give way to real ears in the world when slice `si-s12` is built (SI48); ML28's code books are the first of the levels of protection (SI21). The owner chose on 29 Dec 2026 that a sealed message will be heard, and read only with a captured book (card `si-sealed`; slice `si-s11`): until that is built, nobody hears anything sealed.

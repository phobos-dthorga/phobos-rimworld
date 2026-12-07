# Mail that answers back: replies with results, Sent, more kinds, and pictures of ties (7 Dec 2026)

**Status (7 Dec 2026):** **slices 0 to 4 are built** (slice 4 without MA22; MA21 since, as [step 1 of the way forward](#step-1-as-built-soil-and-seed-by-post), Radio 0.282.0, Framework 0.515.0, Farming 0.12.0; step 2 [built](#step-2-as-built-kinds-between-people): MA47 in Radio 0.301.0, MA45 in Radio 0.302.0 and Framework 0.527.0, MA46 in Radio 0.303.0, MA54 in Radio 0.304.0; step 3 [built, MA25 and MA35 held](#step-3-as-built-radar-and-weather-by-mail): MA34 in Radio 0.305.0, MA33 in Radio 0.306.0 and Framework 0.528.0, MA32 in Radio 0.307.0, MA23 in Radio 0.308.0, MA24 in Radio 0.309.0; step 4 [under way](#step-4-as-built-jamming-and-the-mail): MA30 in Radio 0.310.0), on the owner's word: [the faults](#slice-0-as-built) (MA1 to MA7; D'thorga Radio Framework 0.265.1, D'thorga Framework 0.504.1), [results and Sent](#slice-1-as-built) (MA11, MA12, MA40, MA41's number, MA44, MA67; Radio 0.266.0, Framework 0.505.0), [the reply sheet](#slice-2-as-built) (MA8 to MA10, MA16; Radio 0.267.0, Framework 0.506.0), [promises and trust](#slice-3-as-built) (MA13 to MA15; Radio 0.268.0, Framework 0.507.0) [towns that write truly](#slice-4-as-built) (MA17 to MA20; Radio 0.269.0), and [the replies left from slices 1 to 3](#the-left-out-pieces-as-built) (Radio 0.270.0 to 0.273.0, Framework 0.508.0). The owner gave the word for slices 2 to 4 on 7 Dec 2026, and for slice 5, [the Ties tab](#slice-5-as-built), which is built (Radio 0.274.0 to 0.281.0, Framework 0.509.0 to 0.513.1). **The way forward is agreed, and every step of it has the owner's word** ([the agreed way forward](#the-agreed-way-forward-7-dec-2026)): MA21, then the kinds between people, then radar and weather by mail, then what of jamming needs no new jammer, then the other kinds; what waits on other work keeps waiting. Rows MA1 to MA68. All eight of the owner's cards are answered (7 Dec 2026).

**Where it came from:** the owner, on 7 Dec 2026, with five pictures of Mail and data in play [O]:

- "For sometime now, there's been empty areas in a few types of emails where there should be text? That needs to be rectified".
- "The 'Answer' button seems to take you to just the 'Write' page in general for many cases. I would like to hear suggestions on where it should be more context sensitive than that and ontop, replies in many events should garner something more meaningful than just another message into the empty void. Maybe you raised the hopes of everyone at your secondary camp/colony with a wishful reply, or by fulfilling some request? Are you helping to develop more interpersonal and intrapersonal relationships overtime? [...] Plus the measured outcome of what was achieved should be shown to the player, so that they can observe the actual, meaningful, results of what they are doing. Nothing's happening invisibly to them."
- "is there anything we can add that takes advantage of our new features involving settlements, their unique sizes and growth, land quality around the global map, our new radio, RADAR, and signal jamming features, etc."
- "We might need another folder for 'Sent' mail and data too."
- "I would also like to expand on the number of types of messages that can be sent and received. I'm not sure what at this stage, but I'm open to any suggestions or ideas you might have."
- "I really like visually striking screens that show the relationships between differing things".

Before the record was written the owner asked: "Have you taken into account features we are about to implement, soon? You might want to communicate with the other sessions I have open" [O]. So it has a section for that: [what is coming](#what-is-coming-and-what-each-row-waits-for).

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in our code; **[G]** read in the game's files; **[I]** inferred, not confirmed; **[S]** told by another of the owner's open sessions on 7 Dec 2026, not read by this one.

## Read this first

- **The empty brackets have one cause**: the game gives a town's own trader no name of its kind, and our news letter puts that name in brackets. Two lines of one file. [The faults](#a-the-faults-in-the-pictures) has it, with three more faults the same pictures show.
- **Answer does not answer today.** It opens Write with the sender chosen, and nothing ties the new piece to the letter [C].
- **Most replies change nothing the player can see.** A letter to a town gives 2 goodwill; news and prices give nothing; a letter between our homes gives a mood for 3 days. Each tells of it in one line of words.
- **What was sent is forgotten once it arrives** [C]. There is nothing to make a Sent folder from yet.
- **The centre of this design is one thing: a result kept as data** (MA11). The reply sheet, Sent, the pictures and the season's tally all read it. It comes first in [the order](#an-order-of-slices).
- **Towns do not grow in people** [C]. A town's people are fixed by its kind, its land and the world's seed. What grows is its radio kit, bought from savings. "Growth" in the rows below means that.
- **Jamming rows are designed on the jammers' next slice, which is not built** [S]. They wait for it and say so.
- **Nothing here changes a threat.** No row cancels, swaps, resizes or adds a raid; a letter may warn of one only after the storyteller has chosen it (`src/AGENTS.md`).
- **Towns are never wiped out by our code** [O, in [a living region](living-region.md#the-rows)]. A letter may tell of a town hurt, silent or mending, never gone by our hand.
- **Every figure here is the agent's** [A], for the owner to revise.
- **Performance comes first, as for all radio work**: nothing in these rows runs each tick. [Cost](#cost) says what each part touches and when.

## The owner's choices

Every card as put on 7 Dec 2026, with every option offered. **(R)** marks the one the agent recommended.

| Question | Options | The owner's answer |
| --- | --- | --- |
| The three letter faults are found (empty brackets, pale dates, a heading that scrolls away). Fix them now? | **Fix them now (R)**: a small fault fix in the Radio Framework, in its own commit, with a check so a hole like "()" is caught before it ships again. **Record only**: the record says what is wrong, why, and the smallest fix; the fix waits for the owner's word | **Record only** |
| What should "Others near us who trade: Toxo (), Orange Bringa () and Bluffhurst ()" say? | **Kind of town and where (R)**: "Toxo (a village, 120 km south)", from the town sizes and distances we already work out; "Our trader ()" loses its brackets. **Just the names**: the brackets go and nothing replaces them. **Their faction**: "Toxo (Ryūmon Protectorate)" | **Kind of town and where** |
| How far may an answer reach, in the design? | **Everything, promises too (R)**: moods and ties between people; standing with towns (goodwill, favours, trust in stages); the towns themselves (savings, a radio mended sooner, defenders recovering); and promises that lift hopes now and let people down if broken, with their own setting. **Everything but promises**: nothing can be broken, so an answer can only help. **People and standing only**: an answer never changes a town itself | **Everything, promises too** |
| Which pictures of how things relate should the record design? | **Both views, one tab (R)**: a Ties tab with the world map (a line for every tie) and a ring of people (lines across for who writes to whom), with a slider to play the seasons back. **World map only**: the cheapest, since that map exists. **Ring of people only**: a new piece for the UI kit. **Both, with a mock-up first**: a working page to try before any build | **Both views, one tab** |

Four more were put on the Decisions page once the record was written, and answered there the same day [O]:

| Question | Options | The owner's answer |
| --- | --- | --- |
| Which part should be built first, when the owner gives the word? | **The faults, then results and Sent (R)**: the small fix first, then every letter shows what came of it as figures, with a Sent folder. **The faults only, for now**. **The reply sheet first**: Answer opens fitting replies at once; results stay as words until the next slice. **The Ties pictures first**: drawn from what exists today, before replies change. **Hold all of it**: nothing is built until what waits to be tested has been played | **The faults, then results and Sent** |
| How much should trust with a town's voice give (MA14)? | **News, speed, a warning, holding mail (R)**: news sent unasked, quicker answers, word at once of a raid setting out from near them, and the town holds your mail. **News and speed only**: nothing that helps in a fight or in trade. **All of that, and better prices**: as the first, and a small favour in that town's prices at the highest stage; this touches trade balance, which other mods of the owner's also change | **All of that, and better prices**. This goes beyond the agent's lean |
| Should stations overhear other towns' plain mail (MA29)? | **Yes, switched on (R)**: its own setting that starts on, as the design rules give for a moderate risk. **Yes, switched off at first**: as enemies reading your mail and false letters do now. **Leave it out**: mail stays between sender and receiver | **Yes, switched on** |
| Which of the new kinds (MA45 to MA57) should come first? | **Between people first (R)**: a game by mail, news of a life, a request for a person, a round letter. **With towns first**: an apprentice, a referral the other way, an exchange of prisoners, the market circular, invitations, work by post. **Machines that write first**. **In the record's order** | **Between people first** |

## What the pictures showed

| Picture | What it shows | Row |
| --- | --- | --- |
| "How things stand at Barracuda's Stream", twice, and "at Crockett" | "Our trader () has most of this", and "Toxo (), Orange Bringa () and Bluffhurst ()" | MA1 |
| The same letters | "23 days", "2.2 days" and "29 days" in pale cyan on cream paper, nearly unreadable | MA2 |
| The first picture | The paper begins at "To Amber Anchorage": the town's name and its faction are scrolled out of sight, though the letter is short | MA3 |
| The first picture | "is short of fighters: A raid of theirs went badly", with a capital after the colon | MA4 |
| "Your letter" from the other home | "Read out to everyone at Amber Anchorage. People there with someone dear at Lump of compacted machinery: 34." Nothing in it is wrong: 34 people got the larger mood. It is the only result the mail shows as a figure today | MA11 |
| The same, and the Write list | "Show lump of compacted machinery" and "lump of compacted machi..." with a small first letter | MA7 |

The box "Painting the map: 87%" in the second picture is as designed ([radio mail](radio-mail.md#moving-the-map)).

## What exists today

Read in code on 7 Dec 2026. Most of it was read by three searches this session ran; the writer read `TownNews.cs`, `PhobosMailDefs.cs`, and the parts of `MailPaper.cs`, `Window_RadioMail.Write.cs` and `TownLossNews.cs` named here, line by line.

- **Answer** is `WriteTo` (`src/PhobosRadio/UI/Window_RadioMail.Write.cs`): it sets the place and the urgency and opens Write. The row for it in [radio mail](radio-mail.md#the-rows), ML4, left a real reply to each kind's own worker [C].
- **Kinds with a reply of their own** [C]: the world's letters (a button for each choice, settled when the answer arrives), offers of joint research (Yes, No), pen pals (who write back by themselves), letters from the road and from another home (Write back), a home's report (load a caravan), and letters asked for (Ask again).
- **What an answer does today** [C]:

| Kind | Its result | Where the player sees it |
| --- | --- | --- |
| A letter to a town | 2 goodwill when answered | One line under the letter, and the radio log |
| News of a town, prices, the HF week | Nothing beyond what it says | Nowhere |
| A letter between our homes | Mood for 3 days for every free colonist at the home that reads it: 6 with someone dear at the other home, 3 otherwise | "People there with someone dear at X: 34" |
| A lead, a scanned book | A quest, a book; costs 8 and 12 goodwill | The quest; the book |
| A patient's readings, somebody's troubles | Carers work as if a doctor talked them through, for 3 days; a mood, and a chance of a breakthrough | The Care folder; a message |
| A friend's letter, a frenemy's note | Mood, and opinion up to 45 | The letter's note |
| The world's letters | Goodwill, favours, silver, goods, a person who joins, thoughts | Added to the letter's note |

- **A letter's result is words**: one text field, `note`, on `PhobosMessage` [C]. Nothing can count it, draw it or add it up.
- **Sent mail is not kept** [C]: a piece under way (`SatelliteMailItem`) is let go when it is done. What stays is the reply, a line in the radio log, and when a town was last written to.
- **Folders are Defs** (`PhobosMailFolderDef`), and a letter's folder is read from its kind each time [C]. Inbox, Care (quiet) and Personal exist.
- **Two people who write and grow closer are one shared thing** in the Framework (`Correspondences`), today between two people only [C].
- **The mail's map** (`MailMap`) draws places and lines, pans and zooms, takes its own legend, and is shared with the calls window already [C]. The UI kit has no node-and-line picture, and no shared legend or pan and zoom [C].

**What the newer features hold that the mail does not read** [C]:

| Feature | What it holds | Does the mail read it? |
| --- | --- | --- |
| Town kinds ([Location Matters, LM7](location-matters-lessons.md#the-rows)) | Size (village, town, large town, city) and people: `TownKinds.Of` | No |
| Land | A score from 0 to 100 a tile, in five grades: `LandQuality.Of` | No |
| Towns that change ([a living region](living-region.md#the-rows)) | Storms, good years, raids, mending; savings toward the next radio; owners; a year-by-year record: `TownHappenings`, `TownSavings`, `TownOwners`, `TownYears` | **No**: the letter a town writes by itself is invented each time, and says so in its code |
| A beaten raid | Losses felt, and days to full strength: `TownLosses` | One line in the news letter |
| Radar | Contacts now, and 15 days of tracks: `RadarPicture`, `RadarTracks` | No |
| Jamming | Whether a band is drowned at a place: `RadioJamming.Jammed`; each station's place in its band: `BandPlaces` [S] | **For satellite mail only** |
| Allies drowned by our jammers | Hours for each faction: `GameComponent_PhobosJammedAllies` | No |
| The satellite planner | What towns, aircraft and telescopes need of a satellite: `SatelliteNeeds` | No |
| The weather station | A forecast a map: `MapComponent_PhobosForecast` | **No**. ML24, the weather chart, waited for the station's first slice, which is built since (Framework 0.451.0). It is no longer blocked |
| The sky | Regular flights, flights that fail to come, crossfire: `GameComponent_PhobosSky` | No |

## What is coming, and what each row waits for

Asked of the owner's five other open sessions on 7 Dec 2026, and read from the living-world handoff the owner pointed to. All of it is [S] unless marked.

| What is coming | Where it stands | What it means here |
| --- | --- | --- |
| **The jammers' slice 20** ([radio jammers](radio-jammers.md)): aimed antennas (JAM6), a radar jammer (JAM7), over-printing a station (JAM10), the protected gap that sets itself up with no colonist's job (JAM5, the owner's answer), and upgrades (JAM11) | Queued in another session, which holds that record | **Mail and jamming (MA26 to MA31) is designed on slice 20, not on today's jamming.** An aimed jammer drowns one direction; the gap lets our own mail through our own jammers; over-printing is a new kind of piece |
| **Each station's place in its band** | Built (Radio 0.248.0) | The mail rows read `BandPlaces`, never a whole band |
| **Direction finding** ([electronic warfare](electronic-warfare.md), EW12) | Built (Radio 0.262.0). **Bearings and fixes are kept in memory only, never saved** | A letter that tells of a fix is written when the fix is made (MA30); nothing can be looked up later |
| **The marine radar on boats** ([radar on the move](radar-on-the-move.md), RMV5) | Queued; waits for the owner's picture picks | Boats' contacts join the radar report by mail (MA23) |
| **A home in orbit that circles the planet** ([radio from orbit](radio-from-orbit.md#the-rows)) | Built (to Radio 0.264.0). Towns below are in reach only during a pass | Mail to or from orbit goes through `SpacePath` and the link budget's space path, **never a tile distance** (MA6, MA35) |
| A satellite deployer in orbit (OH7), a space radio telescope (OH8) | Wait for the owner's word | Nothing yet |
| **On the air** ([the radio station](radio-broadcast-station.md#an-order-of-slices), slice 3 of [the region's order](living-region.md#an-order-of-slices)), then the studio and tapes | Design only; next in that order | Listeners write in (MA36). The row waits for slice 3 |
| **The storyteller's beats** (LR10, LR14, LR15, LR17 to LR19) | Design only | A town's fate and a flight's distress told by mail (MA38) wait for it |
| **The world listens** (LR20 to LR23) | Design only | The mail feeds the news (MA37) |
| **Conquerors who jam or broadcast** | Not built; the true news whispered at night is | A conquered town's letters in code (MA39) wait for it |
| The save explorer's pictures of family and rivals, in D'thorga Companion | Not scheduled; outside the game | If built, it could share one table of ties with MA58 to MA62 |

## The four questions, for the whole

| Question | Answer |
| --- | --- |
| What it lets the player do | Answer a letter in a way that fits it, and see what came of it in figures. Make promises worth keeping. Earn the trust of a town over seasons. Help a town mend, and watch the map change. Look back over everything sent. See at a glance who is tied to whom |
| What it stops them doing | Promising freely: a promise not kept lets people down. Jamming freely: a jammer may cut the player's own mail, and friends write to say so |
| How it changes what they do | A letter becomes something to act on, not to file. A town's news is read for what can be done about it. Radar, jammers, weather and land become things to write about and be written to about |
| What outside it notices | The people who read, and those dear to the writer; the other home as a whole; the town's voice, its savings, radios and defenders; its faction's goodwill and favours; the radio log, the town's own years, and the evening news once the station is built |

## The rows

Each table gives what a row is, how it plays, the questions it answers beyond the table above, and what it leans on or waits for. Cost is in [its own section](#cost), by part.

### A. The faults in the pictures

Found, with the smallest fix for each. **Not fixed**: the owner's card.

| Row | Fault | Cause | Smallest fix |
| --- | --- | --- | --- |
| MA1 | **Empty brackets**: "Our trader ()", "Toxo ()" | `TownNews.cs` fills `{TRADER}` with the trader kind's label in two places: `PhobosRadioAsk_NewsTrade` and `PhobosRadioAsk_NewsDeals` [C]. The game's settlement traders (`Base_Outlander_Standard`, `Base_Neolithic_Standard`, `Base_Empire_Standard`) have no label; only caravans and orbital traders do [G]. A modded faction whose town trader has a label shows text, so the hole comes and goes | **The owner's choice**: "Our trader has most of this", with no brackets; neighbours as "Toxo (a village, 120 km south)", from `TownKinds.Of`, `WorldDistance.Km` and `RadarWarning.CompassOf`, which the same file already uses for an enemy [C] |
| MA2 | **Pale dates on the paper** | A sentence passed through the game's text resolver has every time span ("23 days") wrapped in the game's pale cyan, meant for dark windows [G, by a search of the game's code]. `MailPaper` draws the words with those colours on cream [C]. Sums of silver and counts of colonists are coloured the same way | Take colour tags out once, where the paper draws the words; keep bold |
| MA3 | **The heading scrolls away** | `MailPaper.Draw` draws the heading inside the scroll view, and makes the view 48 px taller than what is in it, so a short letter still scrolls by about that much [C]. That a turn of the mouse wheel is what moved it is [I] | Draw the heading above the scroll view, fixed; scroll only what is below; no extra height when all fits |
| MA4 | **"is short of fighters: A raid"** | **Not explained.** Our text has a small "a" (`PhobosRadioAsk_NewsLosses`) [C]; the screen shows a capital. Something in the game's text resolver capitalises after a colon [I] | Reword to do without the colon, once the cause is read |
| MA5 | **Nothing catches a hole** | No value is checked for being empty before it goes into a letter, and no test covers the news letter [C] | A Debug line when a delivered letter holds "()", a doubled space or " ."; and a check in phobos-modkit's `words` that a key with `({NAME})` has a plain twin for when the name is empty. The check is free of any game, so it belongs in the kit |
| MA6 | **Orbit is infinitely far in the mail's order by distance** [S] | The mail orders places by tiles apart, which puts orbit at no distance at all or at infinity | Ask `SpacePath` for a home in orbit, as its own record does. **To look at**: not read by this session |
| MA7 | **A small first letter on a place's name** | "Show {PLACE}" takes the place's `Label`, where the list of letters takes `LabelCap` [C, `PhobosMailDefs.cs`]. A home on a site the game names itself ("lump of compacted machinery") shows it | `LabelCap` in the button and in the Write list |

### B. Answer becomes a reply

| Row | What | How it plays | What it answers | Leans on, waits for |
| --- | --- | --- | --- | --- |
| MA8 | **A reply sheet, tied to the letter** | Answer opens a small sheet over the paper: "In answer to: How things stand at Barracuda's Stream", and two to four replies that fit. One press sends. The piece that goes carries the letter's number | **Lets** an answer be one press, and be known as an answer. **Noticed by** the sender, who is told which letter is answered | A new call on the mail's worker, `Replies(message)`, beside `Actions` [C]. A kind with none keeps today's Write page |
| MA9 | **Replies read from what the letter says** | The news says "Hard to get here: packaged survival meals": a reply offers to send some. It names a neighbour short of fighters: a reply asks after them. [The table below](#replies-by-kind) has each kind | **Changes** how news is read: for what can be done | Each kind's worker; the lines of `TownNews` kept as data beside the words |
| MA10 | **What it may do, before it goes** | Each reply says its size, how long it takes, what it costs, and what may come of it, as a range: "2 to 4 goodwill; the town's stores for a season" | **Stops** nothing. **Lets** the player choose knowing | The rule behind each result gives the range, so the words cannot drift from it |
| MA11 | **What came of it: a result kept as data** | Under every letter and every sent piece, a list: who, what, how much, for how long. "34 people at Amber Anchorage: +6 mood for 3 days." "Ryūmon Protectorate: goodwill 45 to 47." "Barracuda's Stream: HF back 6 days sooner." Each line has its own small mark | **Lets** the player see and measure what they did [O: "Nothing's happening invisibly to them"]. **Noticed by** Sent, the Ties pictures, the season's tally, and other mods | A result is a kind (a Def, so another mod adds its own), an amount, who or where, and when. The `note` stays for words. In the Framework, with no radio in it |
| MA12 | **Late results** | A promise kept on day 3, a town that mends a week later, a lesson studied all season: the result is added to the letter when it happens, and the letter shows a dot for "something came of this" | **Changes** the inbox from a pile to a record that goes on | MA11. Told by the quiet lamp, never a pop-up |
| MA13 | **Promises** | A reply may promise: a visit, goods, help, by a day it names. Hopes rise now, at the home or town it is made to. Kept, the tie grows and the mood is larger and longer. Broken, people are let down, and trust falls. Under way shows each promise with its days left | **Lets** a wishful reply be worth something [O]. **Stops** promising freely. **Noticed by** everyone it was read out to | A small ledger of promises; kept or broken is checked when something arrives or the day passes. [Its risk](#risk-and-settings) is low, and it has a setting |
| MA14 | **Trust with a town's voice** | The voice a town already has (`TownVoice`) comes to know this home. Answers, requests met and promises kept bring it closer, in stages; long silence lets it fade. Each stage gives a real thing [O, by card]: news sent unasked; quicker answers; word, at once and by the fastest way, of a raid setting out from near them; holding our mail; and, at the highest stage, **a small favour in that town's prices** | **Lets** a town become a friend over seasons, apart from its faction's goodwill. **Noticed by** that town, its trade window, and whoever takes it: the voice may stay, grow careful or go | The Framework's `Correspondences`, today between two people; a place as one end is new. **A raid is told of only once the storyteller has chosen it.** The price favour adds to the game's own for a settlement (`Settlement_TraderTracker.TradePriceImprovementOffsetForPlayer`, 2% today [G]), so the trade window shows it as the game shows its own |
| MA15 | **How close our homes are** | The same, between two of our own homes: letters answered, needs met and visits promised and made bring them closer. A close pair reads each other's letters with more feeling, and a death or a wedding at one is felt at the other | **Lets** a second home be more than an outpost. **Noticed by** everyone at both | MA11, MA13 |
| MA16 | **Open to other modders** | A mod adds a reply to any kind, a kind of result with its mark, and a stage of trust, in XML with a worker where needed | **Lets** others' letters answer back too | As [care mail opened the rest](radio-care-mail.md#open-to-others-as-built) |

#### Replies by kind

The agent's first list [A]. "Send again" and today's Write page stay beside them.

| The letter | Replies that fit | What comes of it, and is shown |
| --- | --- | --- |
| **How things stand** (news of a town) | **Send what is short**: a caravan, or [a parachute drop](airdrop.md), with the goods chosen. **Ask after a neighbour** it named. **Good wishes** | Paid above the price, goodwill or a favour, and the shortage gone from their next letter. A line in the town's years: "Amber Anchorage sent meals in the winter of 5518" |
| **What we sell, and what we pay** | **Hold this for us**: a price kept for some days until a caravan comes. **We have this to sell** | The price held, shown when the caravan trades; trust |
| **Your letter** (a town's answer to ours) | **Write on**: the next letter of a correspondence with their voice. **Ask a small thing** | Trust (MA14), told in stages |
| **Your letter, News from us** (between our homes) | **Good news**, plainly. **A promise**: a visit, or goods, by a day. **A request**. **Something for one person**, read to them alone | Mood by name and number, as now, and the promise in the ledger. Kept: a larger mood for longer, and closeness (MA15) |
| **X needs something** (a home's report) | **It is coming**: loads the caravan or the drop, and promises it. **Not now**: an honest no, a small dip now and none later. **Make do**: advice from whoever knows the work best | Relief at once, then "Arrived 3 days later: 200 steel", and who was glad |
| **A lesson, a book, drawings to print** | **Thank the teacher** | The teacher's mood when the lesson is studied, and opinion between teacher and learners. "3 people studied it" |
| **Thank you, We have heard what you did** | **You are welcome**. **One thing in return**: spends a favour | Trust; the favour's result ([help by radio and favours](radio-help-and-favours.md)) |
| **About a patient, A letter for a patient** (Care) | **Tell them how it went**, sent by itself after the 3 days if the player allows | The far doctor's or counsellor's trust grows, and their next advice is better. "Tended at 81% where 62% was usual" |
| **A friend's letter** (Personal) | **Send something with the next one**: a small thing from our stores | Opinion, and the gift named in their answer. The writing stays their own |
| **A rare station's card, a contest's result** | **Send our card** | [The logbook](radio-logbook-qsl-sstv-morse.md) has cards and awards already; whether they pass through this inbox was **not checked** |

### C. The new features in the mail

| Row | What | How it plays | What it answers | Leans on, waits for |
| --- | --- | --- | --- | --- |
| MA17 | **Towns write what really happened to them** | "The storm took our mast. We are on the hand-held until spring." "We bought a satellite set this year." "New owners, and the old operator is careful what he says." Each is true of that town in this game | **Changes** the world's letters from invented to true. **Noticed by** the map: what they say is what its lines show | `TownHappenings`, `TownSavings`, `TownOwners`, `TownYears`, `TownLosses` [C]. Closes LR13 and LR14's letters in [a living region](living-region.md#the-rows) |
| MA18 | **Answers that change a town** | To the storm: **Talk them through the repair** (our best hand, by radio), **Send a set**, **Send silver toward it**. Their radio is back sooner, by a number of days the letter then shows, and **the amber line to them returns on the map** | **Lets** an answer be seen on the map. **Noticed by** the town's savings, its years, its faction | `TownHappenings.TalkThrough`, `TownSavings.Given` and `Put` exist [C]; the answers are new ways in |
| MA19 | **A town's size shapes its post** | A city answers within hours, has many writers, better counsellors and doctors, and more to say. A village has one voice, answers when it can, and a kindness there counts for more: the same gift is a larger share of its savings | **Changes** whom the player writes to for what. **Noticed by** every reply's time and worth | `TownKinds.Of`: size and people [C] |
| MA20 | **The land shapes what is asked and offered** | A town on poor land asks for food, seed and lime, and more so after a bad year. A town on rich land offers its surplus cheaply in a good one | **Lets** the world map's land be read in the inbox | `LandQuality.Of`, and the good years of `TownHappenings` [C] |
| MA21 | **Soil and seed by post** | Send a town your soil readings and your grower's advice: their next good year is likelier, and they remember who helped. Ask a rich-land town for theirs: a season's help to your own field care | **Lets** farming skill be worth something abroad | [Field care](farming-soil.md): soil readings already go by the reports' channel [C]. Only with D'thorga Farming active |
| MA22 | **A weakened town writes** | A friendly town short of fighters asks for weapons, medicine or a few days' watch. Sent, its days to full strength shorten, and the letter shows by how many. A hostile one, while weak, may ask for quiet: a road to peace by letters, in steps, which the player may walk or not | **Lets** a beaten raid have a second chapter. **Never changes a raid**: goodwill moves as the game's own does | `TownLosses`: felt, and days to full [C] |
| MA23 | **A radar report by mail** | A new piece, sized by what it carries: the last days of your radar's tracks, sent to a town or to another home. A town learns of flights and raiders near it | **Lets** radar be something to give. **Noticed by** the town's faction; and by a home with no radar, which gains the picture, as old as the post was slow | `RadarTracks` (15 days) [C]. Boats' contacts once the marine radar is built [S] |
| MA24 | **Reports back** | A trusted town with a radar sends its own: marks on your world map beyond your reach, each with its age, fading as they go stale | **Lets** friendship widen what the player can see | MA14; the world map kit's marks (`KitGlobe`) [C] |
| MA25 | **The flight that did not come** | The Thursday shuttle is missed. Days later a letter says why: shot down in the crossfire, and a plea for medicine; or only a storm | **Lets** the player piece it together from the mail as well as the air | The sky's routines and crossfire [C]; LR13 |
| MA26 | **Jamming reaches the mail** | A piece whose place in the band lies under a jammer, on a hop the jammer covers, is slowed by repeats or spoilt. The route line on the map breaks at that hop, with the jammer's mark. The mail goes another way where it has one | **Stops** jamming without thought. **Noticed by** every route drawn on the map | `RadioJamming.Jammed` with `BandPlaces` [C, S]; today only satellite mail is checked. **Waits for slice 20** for aimed jammers |
| MA27 | **Our own mail passes our own jammers** | With the protected gap fitted, the mail's own places in the band stay clear, and the route line says so | **Lets** a colony jam and still write | JAM5, as the owner answered it: set up by the station's computers. **Waits for slice 20** |
| MA28 | **Friends drowned out write to say so** | A faction whose towns our jammers have drowned for hours writes. Replies: **We will stop** (a promise, and it is checked), **This is whom we jam, and why** (by the best talker), **Take this place in the band** (with the gap) | **Noticed by** allies, in their own words | `GameComponent_PhobosJammedAllies` [C]; MA13 |
| MA29 | **Overheard** | A station in reach of two towns' plain mail, on a band it listens to, catches some of it: prices, a quarrel coming, a raid already on its way. Reading it is free; acting on it in a way they notice costs goodwill, as opening a letter gone astray does now | **Lets** listening be worth building for. **Stops** nothing. **Noticed by** the towns, if the player shows what they know | The mirror of enemies who read our plain reports ([radio mail, slice 6](radio-mail.md#slice-6-as-built)). **Wanted, and switched on** [O, by card]; [risk](#risk-and-settings) moderate, with a setting |
| MA30 | **A fix, written down** | When direction finding fixes a sender, a note is written at that moment: where, on what band, how sure. It can be sent on to a friend whose town is near it | **Lets** a fix outlast the evening | Fixes are never saved [S], so the note is made when the fix is |
| MA31 | **Our words over their station** | Over-printing a station is listed in Sent as a piece like any other: what was said, over whom, for how long, and who heard | **Lets** it be looked back on | JAM10. **Waits for slice 20** |
| MA32 | **A pass over us** | A town the planner lists as wanting a satellite writes: put one over us, and we will hold your mail and pay toward the launch. Launched, a new blue line joins the map | **Lets** a launch be asked for by someone | `SatelliteNeeds` lists towns [C]; [the satellite planner](satellite-planner.md) |
| MA33 | **The weather chart, and neighbours' readings** | The chart comes by HF to anything that can receive. Towns upwind send their readings; ours go to those downwind, and a frost warning sent on may save a poor town's crop, which is a good year they remember | **Lets** a forecast come from afar, and be given | ML24 of [radio mail](radio-mail.md#the-rows), no longer blocked; WX6 and WX8 of [the weather station](weather-station.md#the-instruments) |
| MA34 | **A signal report by mail** | A town's operator writes how you sound there: strong at noon, gone by dusk, and what would help: "Try the lower band after dark. A taller mast at your end would do more than power." Every word of it comes from the real link | **Lets** a player learn the radio from a friend, not a table. **Noticed by** nothing else: it is advice | The link budget's own figures and its limiting direction; the outlook already written for rare stations ([radio menus made clear](radio-menus-clear.md)) |
| MA35 | **Letters during a pass** | A home in orbit reaches the towns below only while it passes. A note says when the next pass is, and a piece for a town waits for it, shown in Under way | **Changes** when to write to whom from orbit | `SpacePath.InView` and the link budget's space path [S] |
| MA36 | **Listeners write in** | Once the station is on the air: fan mail, a request for a song, a dedication to someone dear at another home. The answer goes out on the air, and its result is the audience, as a figure | **Lets** the mail and the station feed each other | **Waits for "On the air"**, slice 3 of [the region's order](living-region.md#an-order-of-slices). The station's record says those who cannot ring in write instead |
| MA37 | **The mail feeds the news** | What the week's letters brought is what the evening news has to read out. Answering mail gives the station something to say | **Noticed by** every listener | LR20. **Waits for "The world listens"** |
| MA38 | **A fate, and a call for help, by mail** | A town hurt, silent or mending tells of it, and what it needs. A flight in trouble that no voice link reaches is told of by the town it was bound for. Towns at war write from both sides, and do not agree | **Lets** the player come, or not. **Never** names a storyteller or changes what it chose | LR10, LR14; `FactionWars` and `StoryMercy` [C]. **Waits for the storyteller's beats** |
| MA39 | **A conquered town writes in code** | The voice you knew, under new owners, writes with the code book you share, or in plain words that say less than they mean. A conqueror's jammer over the town cuts it off | **Lets** an old friendship outlast a conquest | The whispers at night are built; **conquerors who jam are not**, and this waits for them |

### D. Sent, and other folders

| Row | What | How it plays | What it answers | Leans on, waits for |
| --- | --- | --- | --- | --- |
| MA40 | **Sent** | A folder beside the others. Each piece: to whom, what kind, when it went, by which way, when it arrived, the answer it got, and what came of it. Its state reads at a glance: under way, arrived, answered, came to nothing, lost | **Lets** the player look back over what they did [O] | A small record kept when a piece is let go, where today it is forgotten [C]. Under way stays the live view |
| MA41 | **Threads** | A letter that answers ours says "In answer to yours of 5 Dec", and a click shows it. A sent piece shows the answer the same way. The list marks both with a small arrow | **Lets** a conversation be followed | MA8's number on the piece |
| MA42 | **Send again, and call back** | From Sent: the same piece to the same place once more; or, while it is still under way, call it back as now | **Lets** Sent be a place of work | `SatelliteMail.Send` and the calling back that exist [C] |
| MA43 | **Asked of us** | A folder, or a filter, for letters with a day they must be answered by: a town's request, a person who would join, a sick child, a home in need, a promise of ours. Days left on each, soonest first | **Stops** a deadline passing unseen | The world's letters already carry their days [C]; a filter may be enough |
| MA44 | **Room for it all** | Sent counts toward the letters kept (1,000 as set), as a record far smaller than a letter. Finished and read pieces go first; a promise still open never goes | **Stops** saves growing | `MailboxRule.ToLetGo` [C] |

### E. More kinds

Suggestions, for the owner to pick from [A]. Each has an answer that does something.

| Row | Kind | Between | How it plays | Leans on |
| --- | --- | --- | --- | --- |
| MA45 | **A game by mail** | Two people at different homes, or one of ours and a far friend | A board game, a move a letter. Each move is a little recreation and a little liking; a game takes a season. The paper shows the board as it stands | Pen pals' correspondence; no board of ours exists yet |
| MA46 | **A request for a person** | Our homes | "We need a doctor here until the fever passes." Yes forms the caravan; the person's own feelings about going are in the answer | A home's report |
| MA47 | **News of a life** | Our homes; a far friend's town | A birth, a wedding, a death, told to those dear by a letter in the writer's own hand. Those who hear it this way are glad of the birth together, and grieve with company | Who is dear to whom (`RoadLetters.Kin`) [C]. The game's own thoughts at a death are not changed |
| MA48 | **An apprentice** | A town and us | A city offers to teach one of ours a trade for a season; or a village asks to send a youngster to learn here. Skill for the one, goodwill for the other, letters home meanwhile | A town's size (MA19); people away, as the road letters have them |
| MA49 | **A referral the other way** | A town's doctor to ours | Their readings, our advice. Our doctor learns; their patient's fate comes back in a letter | A patient's readings, turned round |
| MA50 | **An exchange of prisoners** | A town whose raid was beaten | They ask for theirs back: for silver, for goodwill, or for one of ours they hold | `RaidHomes`, `TownLosses` [C]. Never a raid changed |
| MA51 | **The market circular** | A town, on request | Once a week, the best prices among the towns it trades with. A standing order of the Ask page | Prices, and Compare |
| MA52 | **Machines that write** | Our own kit | A radar's day ("14 contacts, 2 unknown"), a jammer's week (hours on, who was drowned, who wrote), a satellite's health, a far outpost's power. Data on paper: a small graph, not prose | The kit's graphs; a quiet folder of its own, so they never crowd the inbox |
| MA53 | **What is coming** | Our homes | A list sent ahead of a caravan or a drop. The home that expects it is not worried by the wait, and "arrived" closes the thread | A promise (MA13), kept by arriving |
| MA54 | **A round letter** | All our homes | One letter that goes from home to home, each adding a line, and comes back whole. A small thing, and a picture of the colony in its own words | Letters between homes |
| MA55 | **A notice** | A town, to all in reach | Somebody is missing; something was lost on the road; somebody is wanted. Finding them is a dispatch or a drive | [Dispatches](faction-dispatches.md) |
| MA56 | **An invitation** | A town | A wedding, a funeral of someone we wrote to, a fair. As the feast letter is now, with a promise to come | The feast letter [C]; MA13 |
| MA57 | **Work offered by post** | A town | A haul or a build, with its terms, as a letter with Yes and No | [Vehicle contracts](vehicle-contracts.md) |

### F. Pictures of how things relate

| Row | What | How it looks and plays | What it answers | Leans on |
| --- | --- | --- | --- | --- |
| MA58 | **A Ties tab, with two views** [O] | A seventh tab of Mail and data, with a switch: On the map, As a ring. Both show the same ties, and a click in one finds it in the other | **Lets** the player see at a glance who is tied to whom [O] | MA11; the correspondences; favours; goodwill |
| MA59 | **Ties on the world map** | The mail's own map, with a line for every tie, not for every letter. Its width is how close; its colour is its kind: family, a friend by letter, a sweetheart, a frenemy, a counsellor, a doctor, a partner in research, a trusted town, a favour owed, a quarrel. A line brightens while a letter is on its way along it. Click a place: its ties fan out and the rest dim | **Changes** the map from "what is moving" to "what holds" | `MailMap` with its own legend, as the calls window uses it [C] |
| MA60 | **Ties as a ring** | People stand round a ring, grouped by home and by town, each a small portrait. Lines cross the ring between those who write. Hover over one person: their lines stay and the rest fade. Thick lines are old friendships; a new one is a thread | **Lets** people be seen, where the map shows places | A new piece for the UI kit; the correspondences |
| MA61 | **A tie's story** | Click any line: a strip of time for that pair, a mark for every letter each way, and under each what came of it. A meter shows the stage they have reached, and what the next would give | **Lets** "over time" be seen [O] | The kit's time strip and segment meter [C]; MA11 |
| MA62 | **Play the seasons back** | A slider under either view. Drag it: ties form, thicken, fade and break, season by season | **Lets** the colony's history be watched | Results and letters carry their dates |
| MA63 | **A letter's journey** | "How it came", drawn: a strip of hops in each way's colour, the hours on each, where it waited for a pass or an opening, and where it was jammed | **Lets** the route be read without words | The route line that is text today [C] |
| MA64 | **A town's sheet** | One card for a town: its size and people, its land, its radios (lit, dark, or down until a day), its savings as a bar toward the next set, its fighters, its standing with us (goodwill, favours, trust), what it has and lacks, and its years as a strip. Opened from "Show", from the map, from a line | **Lets** everything known of a town be in one place | All of it exists apart [C]: the town's pane line, `TownYearsView`, the price list |
| MA65 | **What our mail did this season** | A picture in two columns joined by bands: on the left what was sent, by kind; on the right what came of it: mood-days, goodwill, favours, skill learnt, silver, days of repair saved. Band width is how much. A season, a year, or all | **Lets** the whole be measured, not only each letter [O] | MA11 added up; [the history graphs](history-views.md#the-rows) for the same figures over time |
| MA66 | **Shared pieces for the kit** | The map's pan, zoom and legend, the ring, and the banded picture become pieces of the UI kit, so the calls window, the mail and anything later draw them one way | **Lets** the next such screen cost little | [The UI kit](ui-kit-2026-12-06.md); the code-guard rule on copies |
| MA67 | **Marks for kinds of result** | A small mark for each kind of result (a mood, goodwill, a favour, liking, silver, a mended radio), drawn in code from the kit's shapes | **Lets** a line of results be read at a glance | No paid art [A] |
| MA68 | **Nothing is hidden** | A tie that cannot be shown yet (a friend not heard from, a town not yet known) is drawn faint with why, not left out | The shared rule: what is possible stays in view | The reason each tie already knows |

## Starting figures

All [A], for the owner to revise.

| Figure | Start | Why |
| --- | --- | --- |
| A promise made: mood at the home or town it is read to | +2 for as long as it is open, 10 days at most | A small hope, smaller than the letter itself |
| A promise kept | +5 for 5 days, and closeness | Worth more than not promising |
| A promise broken | -4 for 5 days, and trust falls by a stage's worth of letters | It must cost more than it gave, or every reply would promise |
| Trust with a town: stages | Known, familiar, trusted, close; about 4, 10, 20 and 35 answered exchanges | A season or two of ordinary writing reaches "trusted" |
| Trust fading | A stage in 60 days of silence | Slow; worked out when read, never ticked |
| The price favour of a close town | 3% beside the game's own 2% for any settlement [G], both buying and selling, at that town only | Enough to see in the trade window, small beside what a good negotiator gives. Lost if trust falls a stage |
| A village against a city: what the same gift is worth | In proportion to people, within one half to twice | A kindness counts for more where there are fewer |
| Sent records kept | Within the letters kept (1,000); a record is about a third the size of a letter | No new limit to learn |
| People on the ring | 60, the closest tied first; the rest as "others at X" | So it reads, and draws quickly |
| Lines on the map view | 200, the strongest first | The same |

## Risk and settings

**Three settings would be new, all the agent's proposals** [A]. None exists yet, so none is to report as added.

| Behaviour | What can be lost | Grade | Setting, and its start |
| --- | --- | --- | --- |
| Promises (MA13) | Mood for some days, and trust with a place. Seen coming: the promise shows its days left | Low | "Promises by mail can be broken": on |
| Jamming reaches the mail (MA26) | A letter late, or spoilt as mail already can be. Seen coming: the route shows the jammed hop before sending | Low | "Jammers slow and spoil mail": on |
| Overheard mail (MA29) | Goodwill, only when the player acts on what was heard, and is told so first | Moderate | "Stations overhear others' mail": on [O, by card] |
| Everything else | Nothing of the player's | None | No setting. The existing "How busy the mail is" paces every letter the world writes by itself |

## Cost

**Nothing here runs each tick or each frame while the window is shut** [A]. Not measured: nothing is built.

| Part | What it touches | When | What is saved |
| --- | --- | --- | --- |
| Results (MA11, MA12) | One small entry added to one letter | When something happens: an arrival, a promise's day, a town's daily pass that already runs | An entry is a kind, an amount, a name or place and a tick: a short line. A few a letter |
| The reply sheet (MA8 to MA10) | The open letter's kind, and the rules behind its replies | When Answer is pressed | Nothing |
| Promises (MA13) | A list of open promises, a few at most | When something arrives; and once a day for days that passed | A short line each, gone when settled |
| Trust (MA14, MA15) | One pair's entry | When a letter is answered; fading is worked out from the last tick when read | A line a pair, as correspondences are |
| Towns' true letters (MA17 to MA22) | What the towns' daily pass already found | In that pass; no new walk over the world | Nothing new |
| Radar by mail (MA23, MA24) | One map's tracks, once, when the piece is made; marks on the globe while they last | On sending and on arrival | The marks, until stale |
| Jamming and the mail (MA26, MA27) | The hops of one route against the jammers that are on | When a route is worked out, as it is today, and when a jammer is switched | Nothing |
| Overheard (MA29) | The pieces passing between two towns in reach | On the towns' own posting, which already runs; never a search for them | A letter, as any |
| Sent (MA40 to MA44) | One record a piece | When a piece is let go | About a third of a letter each [A, an estimate]; inside the same limit |
| The Ties views (MA58 to MA62) | Every pair and place with a tie, up to the caps above | Laid out when the tab opens and when a tie changes; drawn only while open | Nothing: it is drawn from what is kept already |
| The season's tally (MA65) | Every result in the span | When opened, and kept until a new result | Nothing |

**To measure, when built** (the radio's rule): a recording with the Ties tab open on the owner's colony, and one with it shut, before and after; and the save's size with a full Sent folder.

## An order of slices

**Slices 0 and 1 come first by the owner's card** [O]; the rest is the agent's order [A], for the owner to revise. Each slice is whole by itself and waits for the owner's word to start.

| Slice | Rows | Why here |
| --- | --- | --- |
| **0. The faults** [O] | MA1 to MA7 | Small, and seen in every news letter |
| **1. Results, and Sent** [O] | MA11, MA12, MA40 to MA44, MA67 | Everything after shows through these. Today's results (goodwill, moods, favours) become entries at once, so the first slice already makes the invisible visible |
| **2. The reply sheet** | MA8 to MA10, MA16, and the first replies of the table | Answer answers |
| **3. Promises and trust** | MA13 to MA15 | What makes a reply matter over time |
| **4. Towns that write truly, and answers that change them** | MA17 to MA22 | The living region reaches the inbox |
| **5. The Ties tab** | MA58 to MA66, MA68; the map view first, then the ring | By now there are ties and results worth drawing |
| **6. Radar and weather by mail** | MA23 to MA25, MA32 to MA35 | Each a small kind of its own |
| **7. Jamming and the mail** | MA26 to MA31 | **After the jammers' slice 20** |
| **8. More kinds** | **Between people first** [O]: MA45 (a game by mail), MA46 (a request for a person), MA47 (news of a life), MA54 (a round letter). Then MA48 to MA53 and MA55 to MA57, a few at a time | The owner's card |
| **Waiting on other work** | MA36, MA37 (the station on the air); MA38 (the storyteller's beats); MA39 (conquerors who jam) | Each says what it waits for |

### The agreed way forward (7 Dec 2026)

**The owner, 7 Dec 2026, on the agent's leans after slice 5** [O]: "given all of your leans which I agree with, I'd record them in the appropriate design records as the way to go forward, henceforth", and the word to build steps 1 to 5 below "as soon as ready", with the small pieces still open. This order replaces the table above from here on; each step is still built a piece a commit, with its own version, test row and entry here.

| Step | Rows | What it does | Why here |
| --- | --- | --- | --- |
| **1. Soil and seed by post** | MA21 | With D'thorga Farming active: send a town your soil readings and its next good year is likelier; ask a rich-land town for a season's help with your field care | The owner's card on MA21 and MA22 (7 Dec 2026): "Build soil and seed by post". MA22's road to peace stays a recorded idea, not chosen |
| **2. Kinds between people** | MA45 a game by mail, MA46 a request for a person, MA47 news of a life, MA54 a round letter | Letters between your own people and far friends | The owner's card: between people first. They need nothing else built |
| **3. Radar and weather by mail, in part** | MA34 a signal report first; then MA33 the weather chart, MA32 a pass over us, MA23 and MA24 radar reports | A friend's operator explains your signal from the real link; forecasts and radar pictures given and received | MA34 teaches the radio the owner cares for most. **MA25 and MA35 are held**: they touch the sky's crossfire and the satellites, where another session works on the nuclear pulse (7 Dec 2026) |
| **4. Jamming and the mail, what needs no new jammer** | MA30 a fix written down; MA26 jamming reaches the mail (with the jam marks on a letter's journey, left from slice 5); MA28 friends drowned out write | Built on direction finding (Radio 0.262.0) and the jammers of slices 14 to 19 | **MA27 and MA31 wait for the jammers' slice 20**, as before |
| **5. The other kinds** | MA53 what is coming and MA52 machines that write first; then MA48, MA51, MA55 to MA57; MA50 and MA49 last | A few at a time | MA53 and MA52 are cheap and make the colony's own mail feel alive; MA50 (prisoners) and MA49 (a referral) need the most care, near raids and medicine |
| **Waiting** | MA36 and MA37 (the station on the air, "the world listens"), MA38 (the storyteller's beats), MA39 (conquerors who jam) | | None of the work they read is built; each starts when its own does |

**The small pieces still open:** where a letter was jammed goes in with MA26 (step 4). The save's size with a full Sent folder, and a recording with the Ties tab open and shut, need the owner's game: they are asked for when the owner next plays, not built round. `MailMap` moves into the Framework's kit only when a mod besides the Radio Framework needs a world map in a window.

**The agent's advice, kept with it** [A]: a play session after step 1, before step 2, since sixteen rows of mail work (2027 to 2042) have no verdict yet and the new screens are where a quick look finds layout faults cheaply. The owner's word lets the steps go on regardless; the advice stands for the owner to take or not.

## Slice 0 as built

Built 7 Dec 2026 (Radio 0.265.1, Framework 0.504.1; phobos-modkit 1.205.0). What differs from the rows above:

- **MA1**: a neighbour reads "{TOWN} ({KIND_indefinite}, {KM} km {BEARING})". The article comes from the game's language worker through the kind's Def, not from code. A town with no known kind uses a twin text with distance alone.
- **MA4's cause, found**: the game's `GrammarResolverSimple.Formatted` runs `GenText.CapitalizeSentences` over the whole resolved text, and that counts a colon as the end of a sentence [G]. Every colon in a resolved text of ours capitalises what follows. The losses line has no colon now; others are left, since what follows them is a name or a list.
- **MA2**: `MailTextRule.OnPaper` (Framework, with tests) takes the game's colour tags off, once a letter, when the paper first draws it.
- **MA5**: the Debug line is under Mail's detailed log; the kit's check is `words`' finding `bracket-hole`. Its first run also pointed at `PhobosRadioPost_FolderCount` "({COUNT})", whose count is never empty.
- **MA6, confirmed**: from a home in orbit, every ground town counted as infinitely far, so the twelve the map showed were in list order. The map, the Write list and the list of places now measure with `SpacePath.Apart`, which is the same as before on one layer.
- **Cost**: nothing new each tick; the colour strip runs once a letter, and the neighbour's kind is a dictionary look-up `TownKinds` already keeps.

## Slice 1 as built

Built 7 Dec 2026 (Radio 0.266.0, Framework 0.505.0). What differs from the rows above:

- **A result** (`MailResult`) is a kind (`PhobosMailResultDef`: goodwill, favour, mood, opinion, silver, each with its line, mark and colour in XML), an amount, a count, days, who in words, the place while it stands, and when. It lives on the letter (`PhobosMessage.results`), with `newResults` for MA12's dot and `piece` for the number of the piece it answers. `PhobosMail.AddResult` adds one later.
- **Where today's results became entries**: a town's thanks for a letter (the goodwill note is gone); the moods a letter between homes gives, at both ends, the answer carrying what the first letter did there (the "glad" note is gone); the goodwill and favour an answer to one of the world's letters brings, gathered around its worker's `Answered`, so no worker was changed; and silver paid with such an answer. A doctor's advice, a counsellor's answer and a friend's or frenemy's letter followed in Radio 0.270.0: the advice (`PhobosRadioResult_Advice`), how far two trust each other (the Framework's Trust kind, in place of the notes), what came with a friend's letter (`PhobosRadioResult_Came`), and late, when read or heard, the mood and opinion they gave and a coma shortened or a breakthrough (`PhobosRadioResult_Care`). A care letter's note on how to use it stays, being no result.
- **How they reach the letter**: a piece gathers results while it is opened (never saved), and `RadioMail.Brought`, through which every answer letter is made, hands them on with the piece's number.
- **Sent** (`MailSent`, `PhobosMail.KeepSent`): made wherever a piece is let go: opened at home (Arrived, or Answered when a letter carries its number), lost, or called back. A letter one of the colony's own wrote is not the colony's sending, and is not kept. The tab lists this home's, newest first, with Show the answer. No ordering or filters yet.
- **MA41**: the piece keeps `answers`, the number of the letter it answers, and Sent keeps it; nothing sets it until the reply sheet (slice 2).
- **MA44**: three records weigh one letter (`MailboxRule.SentPerLetter`, authored) and always go before any letter (`MailboxRule.SentToLetGo`, with tests).
- **Cost**: entries are written when something happens, never by a tick. A record is made once a piece; Sent's rows are written again only when the mail changes and the tab is open. **Not measured**: the save's size with a full Sent folder, which waits for the owner's game.

## Slice 2 as built

Built 7 Dec 2026 (Radio 0.267.0, Framework 0.506.0). What differs from the rows above:

- **The sheet** (`Dialog_MailReplies`, Framework) is asked for its replies only when Answer is pressed, since each works out how long its answer would take. A letter with none opens the page to write on, as before; **Write a letter instead** is on the sheet.
- **A reply** (`MailReply`) has its label, its words, its figures (size, time, cost), what may come of it as ranges (`MailMayBring`, written by `MailRangeRule`), and an optional promise line for slice 3. A kind's worker offers its own (`PhobosMailWorker.Replies`); another mod adds one with a `PhobosMailReplyDef`.
- **The first replies are all XML** (`RadioReplySends` with `RadioReplyExtension`): Good wishes and Ask after (each neighbour) on a town's news, Write on to a town's answer, Good news to a letter from another home. Each sends an existing piece carrying the letter's number, so Sent names the letter it answered. Their goodwill and mood ranges come from the piece's `goodwillGain` and the stages of the thought a letter between homes gives, which are what `Answered` and `HomeLetter` grant.
- **MA9's data**: a news letter keeps the neighbours, the weakened town and the goods it is short of beside its words (`MailFactsRule`, tested), for the replies to read.
- **Not in this slice**: replies that promise (Send what is short, It is coming, a visit) wait for slice 3's ledger; the prices letter, a lesson's thanks, a care letter and a friend's letter have no replies yet.
- **Cost**: nothing new in play until Answer is pressed; then each reply asks once how long its answer would take.

## Slice 3 as built

Built 7 Dec 2026 (Radio 0.268.0, Framework 0.507.0). New setting: **Promises by mail can be broken** (Framework, Mail; on). What differs from the rows above:

- **Ties** (`MailTies`, Framework) are their own, not the Correspondences', which need a person at each end: a town and the colony, or two homes, with points, the last exchange's time and a little data. Four stages from `PhobosMail_TieStages` (known 4, familiar 10, trusted 20, close 35 points [A]); an answered exchange gives 1, a promise kept 2; a broken promise drops a stage; 60 days of silence fade a stage, worked out when read (`MailTieRule`, tested). A new stage is a message and a Trust result under the letter that did it.
- **What a town's trust gives** (`TownPost`, Radio): answers a fifth sooner (`SatelliteMail.Send` and its estimate); news unasked every 15 days [A] from familiar, by the daily look at towns; from trusted, a raid warning when a raiding faction has a town within 30 tiles [A] of the trusted town (held for the warning only, as an ally's is, in the same TryFire chain, after an ally's and before word of mouth), and the mail-holder goodwill limit waived; from close, +3% on `Settlement.TradePriceImprovementOffsetForPlayer` [A]. The town's card says the stage and what it gives.
- **Promises** (`MailPromises`, Framework) are looked at once a game hour by `GameComponent_PhobosMail`, never by a tick otherwise. Goods to a town are kept by `TownSavings.WithoutSets`, where every trade, drop and gift to a town is already counted; goods to a home by its stores; a visit by anybody of the promising home standing there. Hope (+2) is given when the letter carrying the promise is read out at a home; kept +5 and broken -4, each 5 days [A].
- **MA15**: two homes at trusted or more feel each letter as the "dear" stage of the letter thought. Every answered letter between homes adds an exchange's points.
- **Not in this slice**: a town's own promises to the colony; "not now" as a reply; replies to prices, lessons and care letters. A town's size and land (MA19, MA20) wait for slice 4.
- **Cost**: the ties are a short list read when something passes or a town's price, answer time or card is asked for; promises, a handful of cheap questions once a game hour; unasked news, one pass over the ties once a game day. **Not measured.**

## Slice 4 as built

Built 7 Dec 2026 (Radio 0.269.0). No setting is new. What differs from the rows above:

- **MA17**: a town writes when it remembers something of the colony's years as it happens (`TownPast.Add`, so a storm, a set bought and new owners all come the same way), if any mail has passed between it and the colony, it is not at war with it and its people talk. The letter is a town's news (the same kind, so the news replies fit it too), with the event kept as data; it marks the event told. A town that only changed hands to a hostile faction does not write.
- **MA18**: two replies, Talk them through the repair (`TownHappenings.TalkThrough`, the hour on the radio a call offers, with nobody pressing it from a call) and Send silver toward it (100 silver [A] from the home's stores, through `TownSavings.Given`, as a draft the town's traders honour: a simplification, since no silver travels). **Send a set** is not built: a set already goes by caravan or drop pod, as a gift.
- **MA19**: answer time by size (village 1.4, town 1, large town 0.8, city 0.6 of the usual [A]) and a gift's worth by size (twice in a village, three quarters in a large town, half in a city [A]), in `TownPost`. More writers and better counsellors in a city are not built.
- **MA20**: a town's news says its land is poor (the lowest grade of `LandQualityRule`) and names pemmican as short, so Send what is short answers it; or rich (the highest), with food to spare, in words only: its prices are the game's. Bad and good years are not read.
- **Not built, and why**: **MA21** (soil and seed by post) needed D'thorga Farming to read a town's advice into its next good year; it was built later, as [step 1 of the way forward](#step-1-as-built-soil-and-seed-by-post). **MA22** (a weakened town writes): `TownLosses` weakens the home town of a beaten raid, which is nearly always at war with the colony, so a friendly weakened town hardly ever occurs; the hostile road to peace "in steps" is a design of its own. The agent recommends leaving MA22 until the owner wants a peace road by letters.
- **Cost**: a town's letter, one look along the ties when something happens in a town (a few times a day across the world); the replies, only when Answer is pressed; size and land, a lookup each when a reply or news is worked out. **Not measured.**

## The left-out pieces as built

Built 7 Dec 2026 on the owner's word ("the smaller pieces left out, so that they are not lost"), each its own commit:

- **Slice 1's results for care and friends** (Radio 0.270.0): see slice 1 above.
- **Slice 2's replies by kind** (Radio 0.271.0; `MailAnswers` decides, the four workers in `AnswerReplies.cs` only call it):
  - **Hold this for us**, on a town's prices: the town's `TradePriceImprovementOffsetForPlayer` is 3% [A] higher for 10 days [A], in the same postfix as a close town's favour, so the trade window shows it as the game shows its own. A simplification: it holds every price a little, not the one line; it lasts its days rather than ending when a caravan trades. One hold a town at a time. Saved in `GameComponent_PhobosSatelliteMail` as a short list (`PriceHold`); the price reads it without allocating. **We have this to sell is not built**: the game's traders already buy what a caravan brings, and nothing of ours would change what they pay; it waits for a reason to exist.
  - **Thank the teacher**, on a lesson brought to print: the letter keeps the teacher's id (`RecordedLesson.TeacherId`); the teacher, while they live and are the colony's, gains "thanked for my lesson" (+3 for 5 days, stacking 3 [A]). "3 people studied it" is not counted.
  - **Tell them how it went**, on a counsellor's answer: the letter keeps the correspondence's number; trust grows by 0.1 [A], about one exchange, and `TherapyRule.Quality` reads trust, so the next answer is better. Sent by the player; nothing sends it by itself after 3 days. A doctor's advice has no correspondence to grow, so it has no such reply.
  - **Send something with the next one**, on a friend's letter: up to 5 [A] of the first of chocolate, beer, insect jelly, a smokeleaf joint, ambrosia or psychite tea [A] in the home's stores goes at once (no carrier is modelled); trust grows by 0.06 [A] and the friend's next letter opens with thanks naming it. One waits at a time.
  - Each adds its result under the letter: a new `PhobosRadioResult_Held` and `PhobosRadioResult_Sent`, and the Framework's Mood and Trust. Each is sent once a letter.
- **Cost**: nothing runs by itself. The price hold is a loop over a list of a handful, read where the game asks a town's price; the rest happens on a press. **Not measured.**
- **Slice 3's left-out pieces** (Radio 0.272.0, Framework 0.508.0):
  - **A town's own promise** (`TownPromises`): when the colony's promise of goods to a town is kept, a town at familiar or more that talks and is not hostile writes ("From (town), in return", a town's letter, so Write on fits) and promises 100 silver [A] within 10 days [A] (`PhobosRadio_PromiseFromTown`). The day it comes is drawn between 2 and 9 days [A]; one in ten [A] falls through, drawn when it is made. Once a game day, after the unasked news, a promise whose day has come is kept by a drop pod of silver (`WorldPost.Bring`), with "Came with it" under the letter; a town that fell, turned hostile or stopped talking is passed over, and the ledger breaks it at its day. The Framework now counts a promise made by a town on the town's tie with the colony (`MailPromises.TieOne`), where before it would have begun a tie between the home and the town. A simplification: the town promises silver only, whatever it was sent.
  - **Not now**: everyone at the asking home gains the thought told "not now" (-1 for 2 days [A]), shown under the report as a Mood result. Nothing is remembered against a later report.
  - **Make do**: the work is read from the first thing the report asks for [A] (food cooking, medicine medicine, weapons, apparel and components crafting, else construction); the best at it at the answering home gives the best at the asking home 50 [A] experience a level, refused where nobody can or the learner knows as much. Shown as `PhobosRadioResult_Learned`.
  - **Cost**: one pass over the open promises once a game day; the replies only on a press. **Not measured.**
- **Slice 4's left-out pieces** (Radio 0.273.0):
  - **Send a set** (MA18): a promise of goods to the town (the same `PhobosRadio_PromiseGoodsToTown`) for one set of the first silent part's kind (`TownReplies.SetFor`), within 15 days; `TownSavings.WithoutSets` already counts what comes against promises before the set goes up, so it is kept as the set arrives.
  - **MA19, better doctors and counsellors**: `TownPost.SizeLevels` [A] (city +3, large town +1, village -1) is added to a town's doctor level (`MailedAdvice.LevelAt`, which every refusal and figure reads) and to a town counsellor's social skill in `MailedTherapy.Answered`. **More writers in a city is not built**: a town's post is one voice by design (`FactionDoctors` keeps one counsellor and one doctor a faction), and more voices would be a design of their own.
  - **MA20, good and bad years**: `TownPast.HardYear` is any in-play event this calendar year or last that broke the radio or cost savings (storm, burnt out, raid, set taken, struck, struck near); `GoodYear` one that added savings (a rich trader). After a hard year land one grade above the poorest is short of food too (pemmican, the same fact); rich land with a good year says "It has been a good year". Prices stay the game's, so "offers its surplus cheaply" is words only.
  - **Cost**: a look along a town's kept past (a handful of events) when its news is written. **Not measured.**

## Slice 5 as built

Built 7 Dec 2026 on the owner's word ("let's build what you've suggested next"), a piece a commit. No setting is new.

- **Part 1, the tab and the map** (MA58, MA59, MA68; Radio 0.274.0): an eighth tab, **Ties** (the record said a seventh; Sent came first). `MailTieList` reads every tie when the tab is open: correspondences (friend, sweetheart from the pen friends' love fact, frenemy, counsellor), `MailTies` (a town and the colony, drawn from the colony's home nearest it with a station; two homes) and research partners. On the tab the window's map draws one bowed line a tie in its kind's colour [A], 1.2 to 4.4 pixels wide by closeness [A] (`MailMapLeg.Width`, new), brighter while a piece is under way between its ends, faint where it is not heard from or has faded. A click on a place lights its ties and dims the rest; a click on a row lights its line. The legend under the map is the kinds. **Not yet**: the switch to the ring (part 2); doctors (advice has no correspondence to show), family and favours are not kinds yet, since nothing of the mail holds them as ties.
- **Part 2, the ring** (MA58's switch, MA60, MA66's ring; Radio 0.275.0, Framework 0.509.0): **As a list / As a ring** in the tab's head. The ring is a kit piece, `KitRing`, with `RingLayoutRule` (game-free, tested) placing nodes from the top clockwise, a place's gap between groups. Nodes are the people of each tie between people (correspondences, and a research partner with the home they work with), grouped by place: the colony's homes, then towns, then "Elsewhere"; portraits come from the game's cache as drawn. Hovering a node keeps its lines and fades the rest to an eighth; a click sets the map's focus to that person's place, so the map lights the same ties (MA58's "a click in one finds it in the other"). Ties between places (towns and homes) are on the map only: they have no people to stand round a ring. Its rim was drawn as a square box until Framework 0.513.1, a circle of 64 strokes since.
- **Part 3, a tie's story** (MA61; Radio 0.277.0): clicking a row opens its story under the list, 150 pixels high. `MailTieList.Story` gathers the letters kept: for two who write, those their correspondence carried (by its number in the letter's data); for places, the letters from the far place to the near one and the pieces the near one sent it (Sent's records). Two of the kit's time strips run from the first letter kept to now, theirs above and ours below; the kit's segment meter shows the stage, with the next stage's name and, for a town or a home, what it gives (its `gives` in the tie stages Def). Under them, what came of the three latest letters with results, in the mail's own result lines. Letters the player has deleted are not in it: the story is what is kept.
- **Part 4, the seasons** (MA62; Radio 0.278.0, Framework 0.511.0): a slider under the tab's head, a quadrum a step from the first letter or Sent record kept to now, with **Play** (0.7 s a season) and the season's name and year. Back from Now, the map and the ring draw each tie as `TieReplayRule` (game-free, tested) says it stood: shown from its first letter, its width today's closeness times the share of its letters passed, faint once none passed for `MailTieRule.DaysToFade` (60 days). **An approximation, labelled in the guide and the tip**: a tie's points are not kept over time, so its past closeness is read from its letters; a tie's letters are those its story shows (MA61), so deleted letters and correspondences' outgoing letters are not counted. The list below stays as today. At Now nothing of this runs.
- **Part 5, a letter's journey** (MA63, MA66's hop strip; Radio 0.279.0, Framework 0.512.0): "How it came" is drawn by default, with **In words** / **Drawn** beside it. A hop is the time between two postmarks, in the colour of the way it came by; `KitHopStrip` lays hops out by `HopLayoutRule` (game-free, tested: as long as it took, each at least 26 pixels). A postmark gains `waited` (saved, Framework): the mail's steps set it from when the step's first bit left (`MailStep.begins`) less when the piece reached the place before, so a wait for a satellite's pass or for an HF opening is drawn pale before its hop. Letters kept before this, and ways that are not stepped (by hand, straight from a town), show no wait. **Left out, with what it needs: where it was jammed.** Nothing records a jam on a letter's way: jamming is judged live, when a pass or a link is tried, and kept nowhere. Drawing it means noting, on the piece, a pass or an opening lost to jamming at the place it waited (one small saved list a piece, written where `SatelliteSky.WhyNot` or the band's judge refuses it for jamming), and a mark on the strip there.
- **Part 6, a town's sheet** (MA64; Radio 0.280.0): `Window_TownSheet`, read by `TownSheet` (a service) from what each card already knows: `TownKinds` (kind and people), the tile and `LandQuality.PaneLine` (land), `TownRadios.CardOf` (radios, with the world tab's own words and colours), `TownSavings.Along` (the set it saves for, shown as `TownChangeRule.Along`'s five steps, the same the card says in words, not as silver: the colony is told "about half", not a sum), `TownLosses` (defender share and its pane line), goodwill, `RadioFavours.Owed`, `MailTies` (stage, meter and what the next gives), the kept `PriceSheet` (what it has most of by value; what it lacks, the rules' trade-net goods its trader deals in and the list did not have, as the news does), and `TownYearsView`. Opened by **Town sheet** from a town's letter, from the Ties head when a town is chosen on the map, and from a tie's story. Not from the world map's own town tab, which already shows most of it there.
- **Part 7, what our mail did** (MA65, MA66's banded picture; Radio 0.281.0, Framework 0.513.0): **What our mail did** at the head of Sent opens `Window_MailDid`, read by `MailDid` (a service). Sources are the sent records by their kind's name, each with its answer letter's results, and the letters nobody asked for together as one; outcomes are the results' kinds; the span is this quadrum, this year (both at the home's longitude) or everything kept, by each result's own time. **Sizes, an approximation stated in the window's tip and the guide**: an outcome is as tall as its number of results, as mood-days, goodwill and silver have no measure in common; it is shared among its sources by the absolute amount each brought (an amount counts its people: +6 mood to ten people is 60). Totals are signed sums, with the days lasted in all where a kind lasts. Drawn with `KitBands` (Framework), laid out by `BandLayoutRule` (game-free, tested). **MA66 as built**: the ring (part 2), the hop strip (part 5) and the bands (this part) are kit pieces. **The map's pan, zoom and legend stay in `MailMap`** (Radio): the calls window and the mail already draw with that one class, so there is no copy; it moves into the Framework's kit when a mod other than the Radio Framework needs a map of the world in a window.
- **MA68**: every tie is listed, one with no place for an end (somebody elsewhere in the world, a town not known) faint with why, never left out.
- **Cost**: nothing unless the tab is open; then one pass over the correspondences, ties, partners and pieces under way at the window's own reading (at most once a second of game time, or when the mail changes), and one line of 14 strokes a tie on the map; the ring, while shown, a pass over its nodes and 16 strokes a line, its nodes made again only when the ties are read; a story, one pass over the kept letters and Sent's records when another row is clicked or the mail changes; the seasons, back from Now, one pass over the kept letters for all the ties at each reading and a binary search a tie at each step, and nothing at Now; a letter's journey, its hops made again only when another letter is shown, a box or two a hop while drawn, and one more saved figure a postmark; a town's sheet, read when opened and again only when the town's radios, the mail or the prices change; what our mail did, one pass over the sent records and kept letters when opened, when the mail changes or the span is changed, and 24 boxes a band while drawn. **Not measured.**

## Step 1 as built: soil and seed by post

Built 7 Dec 2026 on the owner's word ("start on MA21 now"; Radio 0.282.0, Framework 0.515.0, Farming 0.12.0). No setting is new.

- **The meeting point**: `FieldAdvice` (Framework, `Soil/`). D'thorga Farming registers how many of a map's growing zones had a soil reading in the last 60 days (`ReadingDays` [A]), and answers 0 with its field care off; D'thorga Radio Framework registers what a town's advice adds to a harvest at a home. Neither mod references the other, so either alone runs as before: without Farming the replies are not offered; without the Radio, the advice adds nothing.
- **Send our soil readings** (`RadioReplySoilReadings`, on a town's news from a friendly town that talks): needs a field read lately and a colonist who can do plant work; once a season (15 days [A]) with each town. The odds the town's good harvest comes within the season are 25% plus 3% a level of the best grower's Plants skill, at most 85% [A], kept on the town's tie as facts (when, the odds, the letter), so nothing new is saved. `SoilByPost.Daily`, called from `TownPost.Daily`, rolls each such tie once a day at the day's share of its odds (`DailyChanceRule`, game-free and tested). When it comes: the town's good year through `TownHappenings.Happen` with a new in-play event, `PhobosRadio_PastPlaySoilHarvest` (never drawn by itself; savings 0.2 to 0.5 of what it saves for [A]), which the town remembers and writes about in its own letter as any happening; +3 goodwill [A] and a promise's closeness on the tie; both shown as results on the letter that sent the readings. **A town saving for nothing** still gets the goodwill and the closeness, without a year to remember.
- **Ask their growers' advice** (`RadioReplyAskGrowers`): only from a town whose land is grade 4 or better (the news's own "rich land", `TownNews.RichGrade`) and at closeness stage 1 or more. For 15 days the fields in care at that home give 8% more [A], one town's advice at a time; multiplied into `SoilCare.FactorFor`, so only fields with field care on feel it.
- **Cost**: the replies are worked out only when Answer is pressed; once a game day, one pass over the ties (a few dozen at most) for readings sent; the fields' help, a look in a small table of homes at each plant's harvest (a combine asks once a plant), the table made again from the ties after a load, at the day's pass and when advice is asked. **Not measured.**

## Step 2 as built: kinds between people

Built a piece a commit from 7 Dec 2026, on the owner's word ("Slices #1 through #5, which I wish to be implemented as soon as ready"). No setting is new.

- **MA47, news of a life** (Radio 0.301.0): `LifeNews`, called by three postfixes in `LifeNewsPatches` (the game has no event or extension point for any of them): `MarriageCeremonyUtility.Married`, Biotech's `PregnancyUtility.ApplyBirthOutcome`, and `Pawn.Kill` (it returns at once unless the dead pawn is a humanlike of the colony). For a colonist of ours at a home with a station, each other home with a station whose free colonists hold any of those it is about dear (`RoadLetters.Kin`, one-sided: the reader's partner, family or opinion at the friend line) gets one letter, a new kind `PhobosRadio_LifeNews`, through the colony's own post (`SatelliteMail.SendReport`, the way home reports go), written by the one it happened to (a birth, a wedding) or else whoever at that home holds them in highest opinion. A death goes as Priority. **A newborn is never itself the subject**: the mother is, as nobody far away holds a newborn dear yet. On arrival `OwnPost.Deliver` hands it to `LifeNews.Read`: those it was written for who are at that home now gain `PhobosRadio_LifeNewsRead` [A]: a birth +5, a wedding +4, and for a death, only if two or more read it there together, "grieved with company" +3, all for 6 days; the game's own thoughts at a death are not touched, and one alone gets nothing beyond them. Its note says who read it, alone or together; the mood stands under it as a result. **Left out, with what it needs: a far friend's town.** The row also names a far friend: a pen friend already hears of a death through their correspondence's own ending (`PenPalWorker.Ended`), and telling one of a birth or a wedding needs the pen friends' letters to carry it as a fact for their next answer to speak of. **Lost with a sudden save and load**: nothing, as each letter is in the post the moment it happens.
- **MA45, a game by mail** (Radio 0.302.0, Framework 0.527.0): **Play a game by mail**, a reply on a friend's letter (`RadioReplyGameByMail`), sets three facts on the correspondence (where it stands, moves made, who started), so nothing new is saved. A letter of the two then carries **two moves**, the reader's sent with their last letter and the writer's answer, since only letters that arrive are worked out (`GamesByMail.Move`, from `PenPalWorker.Arrived` before the letter is kept). `GameByMailRule` (game-free, tested): a move goes the mover's way at 50% between equals, 3% a level of Intellectual difference, between 20% and 80%; the standing is held within 5 either way; after 12 moves [A] whoever is ahead wins. Each letter of moves gives whoever reads it at home 0.06 recreation of the game's own board-game kind, and half a letter's closeness; its words gain where the game stands. At the end ours (both, between two of our homes) feel won +4, lost +1 or drawn +2 [A] for 4 days, shown under the letter. **Not drawn as a board**: the row's "the paper shows the board as it stands" is said in words (level, a little ahead, ahead, well ahead); a drawn board would need a picture of each position, which a game with no real pieces does not have.
- **Cost of MA45**: nothing until a letter of a game comes; then two rolls and a line of text.
- **MA46, a request for a person** (Radio 0.303.0): `PersonRequests.Daily`, from `TownPost.Daily`. A home of ours with a station where any free colonist needs tending or has a sickness (a hediff that makes the sick thought), and with no doctor (up, doctoring allowed, Medicine 6 or more [A]), writes a Priority letter, a new kind `PhobosRadio_PersonRequest`, to the nearest other home with a station, a doctor and a way for the post; once in 5 days [A] a home, read from the kept letters (nothing new saved). **Send our doctor** (`RadioReplySendPerson`) names the best doctor there and how they feel, by `RoadLetters.Kin`: reluctant if a partner or family stays behind, glad if anyone dear is at the asking home, willing otherwise; pressing it gives them `PhobosRadio_SentToHelp` (+3, +1 or -3 [A], 5 days), shown under the letter, and opens the game's caravan window there with them chosen and the way begun, as a home report's goods do. Nothing leaves until the player sends it. **Not now** (MA16's reply) answers it as well. **Left out, with what it needs: other kinds of person and coming home.** Only a doctor is asked for, the row's example; another kind (a builder for a wall, a grower at harvest) needs a test of what the home lacks for each. Nobody is brought back when everyone is well: the doctor stays until the player forms a caravan home, as with any colonist sent.
- **MA54, a round letter** (Radio 0.304.0): `RoundLetters.Daily`, from `TownPost.Daily`. Every 15 days [A], when the home the others report to (`HomeReports.Main`) has a station and the colony's post reaches at least one other home with one, its best Social writer starts a letter, a new kind `PhobosRadio_RoundLetter`, with an opening and the home's own line; the homes still to visit ride in its facts. `OwnPost.Deliver` hands it to `RoundLetters.PassOn` before anything else that keeps a letter: at each home on the way, that home's best Social writer adds a line (the first of `PhobosReports.Standing`, good news before trouble, or that all is quiet and how many they are), everyone there gains `PhobosRadio_RoundLetterRead` (+2 [A], 4 days, shown under the letter), and it goes on to the next home the post reaches now, or back to where it began; there it is kept and read out (+3). Where nothing can carry it on, it is kept at the home it reached, with a note. When the last round began is read from the kept letters once a game (the round letter's own facts), then kept in memory; **deleting the last round letter lets the next start sooner**. **Two homes are enough**: the row's "all our homes" goes there and back. It follows the starting home's **Who writes**.
- **Cost of MA54**: once a game day, a comparison of two times (a pass over the kept letters newest first once after a load); then once a season, one look at each home's standing news as the letter passes.
- **Cost of MA46**: once a game day, a look over the colony's homes and their colonists' health conditions; a pass over the kept letters newest first only for a home that needs a doctor and has none.
- **Cost**: nothing until a wedding, a birth or a death; the death postfix's check for anyone else is three field reads. Then once: a look over the colony's other homes and their free colonists, an opinion read per pair. **Not measured.**

## Step 3 as built: radar and weather by mail

Built a piece a commit from 7 Dec 2026, on the owner's word, in the order of [the way forward](#the-agreed-way-forward-7-dec-2026). No setting is new.

- **MA34, a signal report by mail** (Radio 0.305.0): **A signal report**, a new piece to ask for (`PhobosRadio_AskSignalReport`, worker `SatelliteMailSignal`), for a home and a town that both have HF, every 7 days [A] per town. The answer (`SignalReports.Answered`) takes 8 looks 3 hours apart, each the real link from the colony's HF ends (`FactionDoctors.CallEnds`, so its relays and other homes count) to the town's (`HfReach.LinkTo`) with the sky of that hour (`HfService.Ahead`), and reads them with a game-free rule, `SignalReportRule` (Physics, with tests). The letter is a new kind, `PhobosRadio_SignalReport`, and keeps only its words.
  - **What it says**: each look's strength (the link's outcome: strong, readable, weak, not heard) and band, on the town's clock; the best hour and the first hour after it with no contact; and the advice. **Which advice is the agent's reading [A], for the owner to revise**: a lower band after dark where the best night look is on a lower band than the best day look (night 18:00 to 06:00, a simplification of the sun's own hours); where any look is weak or lost, quieter machines when the colony's own noise is within 3 dB of its floor and the colony's end hears worse, else a taller mast when the tallest aerial is under 15 m, else more power under 400 W; nothing where nothing failed. The 3 dB a doubling of power gives is physics; 15 m and 400 W are authored.
  - **Relays** ([radio advice and relays, Relays](radio-advice-and-relays.md#relays)): where the best look came from a station of the colony's away from this home, the report names it first: "You came in best through your relay at ...".
  - **Not built of the design**: the outlook for rare stations is not quoted; the report teaches by its own lines.
- **Cost of MA34**: nothing until a town answers; then 8 link evaluations for each of the colony's HF ends at that home, once, and a few lines of text. Reading the letter costs nothing more. **Not measured.**
- **MA32, a pass over us** (Radio 0.307.0): `SatellitePasses.Daily`, from `TownPost.Daily`. About one game day in 10 [A], while the colony has a silo (`SatelliteChoices.Silos`), the planner's needs are read once (`SatelliteNeeds.Read`), and the town worst served of those short (`Kind == Town`, so one the colony orders mail from with no ground way) that is friendly, talks and gets the colony's news (stage 2), and has not asked in 60 days [A], writes to the home that orders from it. A satellite launched after the letter whose track passes over the town (`SatelliteSky.Track`) within 60 days [A] keeps it: 500 silver [A] by drop pod (`WorldPost.Bring`), +5 goodwill [A] and the closeness of a kept promise, shown on the letter; and **the town holds the colony's mail whatever its goodwill** (`TownPost.Holds` asks `SatellitePasses.Holds`), as a trusted one does. Kept as facts on the town's tie.
  - **Not built of the design**: the new blue line on the map. A launched satellite already draws its own track, and the planner's needs show the town served; nothing else is added.
- **Cost of MA32**: once a game day, a look along the ties, and for a town waiting, each satellite's kept track over it. About one day in 10 with a silo, the planner's needs once. **Not measured.**
- **MA23, a radar report by mail** (Radio 0.308.0): two new pieces, `PhobosRadio_SendRadarReport` (to a town, every 3 days per town) and `PhobosRadio_HomeRadarReport` (to another home, one way), 6 kB each [A]; refused with nothing on the home's radar in the last 3 days. `RadarReports.Words` reads the home's kept tracks (`RadarTracks`, 15 days) **as they stood when the piece was sent** (`item.sentAt`), so the picture is as old as the post was slow: counts by kind and how many were hostile, then the 6 newest hostile or unknown tracks by name, how long before writing each was last seen, and its nearest distance. A town within 10 tiles [A] of the home gives 1 goodwill per hostile track, up to 4 [A], and writes back; every town grows closer by an exchange. Another home gets the report as a letter of a new kind, `PhobosRadio_RadarReport`.
  - **Not built of the design**: the report's size does not grow with what it carries (a fixed 6 kB), and a home receiving it gains a letter, not marks on its own radar picture.
- **Cost of MA23**: nothing until one arrives; then one pass over the sending home's kept tracks. **Not measured.**
- **MA24, reports back** (Radio 0.309.0): `TownRadarReports.Daily`, from `TownPost.Daily`. Each trusted town (`TownPost.Holds`, so MA14's stage or a satellite put over it) that is friendly and talks, and has a radar (industrial or more advanced, with a radio [A]), takes what is in flight (`RadarTargets.InFlight`) within 8 tiles [A] of it and more than 4 tiles [A] from the colony's nearest home with a station, as a `TownRadarPicture`: a `SentPicture` that never comes again by itself and places to about a tile, given to that home's radar picture through the existing `ISentPictureSource` hook. The picture already keeps such a one until it is stale (`OverHorizonRulesDef.staleHours`, 12 hours) and shows each contact's age; a home with no radar of its own counts it as eyes. A contact from it carries `ReportedBy`, and its world map mark reads "Reported by the radar at ..., ... ago".
  - **Not saved**: the reports are held for the session; a stale one is let go within hours anyway, so a load loses at most a few hours of marks.
  - **Not built of the design**: marks fading by age on the map; the mark's text gives its age.
- **Cost of MA24**: once a game day, a look along the ties and, for each trusted town with a radar, the in-flight list by distance; every 250 ticks the picture asks for the held reports, a list per home. **Not measured.**
- **MA33, the weather chart and neighbours' readings** (Radio 0.306.0, Framework 0.528.0): D'thorga Framework's forecast takes **help sources** (`MapComponent_PhobosForecast.AddHelpSource`, a `ForecastHelp` of a label and a table of skills); the forecast takes the better of its own skill and each help's at each distance ahead (`ForecastRule.Best`), and **a map with help and no instruments has a forecast from the help alone**. The Radio's `WeatherByRadio` gives two:
  - **The chart by HF**: from the nearest industrial or higher town with HF whose link to us is readable (`Budget.Reverse.MarginDb >= 0`), trying the nearest 3 [A]; skills `ForecastRule.Chart` (0.45, 0.40, 0.30, 0.15 at the next change, a day, two, three) [A]. A chart needs no friendship: anything that can receive takes it down.
  - **A neighbour's readings**: the friendly, talking town with a radio within 25 tiles [A] that knows the colony a little (closeness 1), most upwind by `PrevailingWindRule` (Framework, with tests): easterlies within 30° of the equator and beyond 60°, westerlies between, **a simplification** with no season, land or sea. The map's own wind (`MapWind`) wanders at the ground and is not used: weather moves with the belt above it. Skills `ForecastRule.Neighbour` (0.30, 0.40, 0.15, 0) [A] times the cosine of the angle off straight upwind.
  - **A frost sent on**: a new event, `FrostWarning.Foreseen`, at each evening look with temperatures; where the low would harm the game's usual crop (lowest growth 0 °C, so below −10 °C by the frost rule), each friendly town within 60° of straight downwind [A] that knows the colony is warned once in 15 days [A], and its crop is saved at 50% [A] times how straight downwind it lies: a town event `PhobosRadio_PastPlayFrostSaved`, +2 goodwill, closeness, a message and the radio log.
  - The town's tie keeps when it was last warned (`frostAt`, through the new `MailFactsRule.Long`, which `SoilByPost` now uses too), so nothing new is saved.
- **Cost of MA33**: once a game day for each home with a station, at its forecast's first look: a pass over the world's towns, and the HF link to up to 3 towns until one is heard; the forecast's hourly asks get the kept answer. An evening with a frost foretold: a pass over the towns. **Not measured.**

## Step 4 as built: jamming and the mail

Built a piece a commit from 7 Dec 2026, on the owner's word, in the order of [the way forward](#the-agreed-way-forward-7-dec-2026). No setting is new.

- **MA30, a fix, written down** (Radio 0.310.0): `DirectionFinding` (the Vehicles tie-in) calls `FixNotes.Write` at the moment of each fix, on a map (once for each sender, as before) and over the world (once, as the site becomes known). The note is a new mail kind, `PhobosRadio_FixNote`, in the home's mail (the vehicle's own home, or the nearest): what, where (`WorldDistance.Where` over the world), on what band (the middle of the emitter's first span, or every band; a radar site's own band), when, the crossing angle with an operator's word for it (a good cut from 60 degrees, fair from 35 [A]), and how far the spot may be off: `BearingRule.Spread` (Physics, with tests), the range times the sine of the set's 3 degree error over the sine of the crossing angle, **a simplification** of the error ellipse. **Send it on to them** (`RadioReplySendFixOn`) offers it to the friendly, talking town nearest the place within 10 tiles [A] that knows the colony, once: +2 goodwill [A] and an exchange.
- **Cost of MA30**: nothing but at a fix, once for each sender: the note, and on reading it a look over the world's towns for the nearest. **Not measured.**

## What a next game would need

The shared rule asks what cannot be generic yet. **Results, promises, trust between places, the Sent record, and the ring and banded pictures hold nothing of RimWorld**: they belong in D'thorga Framework's core as written, and the pictures in its UI kit. A next game would bring its own mail, its own kinds of result and its own places. The replies by kind, and every row of part C, are this game's.

## Relays

Leans on the relays ([radio advice and relays, Relays](radio-advice-and-relays.md#relays)): every reply, radar report and overheard piece travels as mail does now, through the holders and relays the ground has, and a signal report (MA34) names a relay where one is the first answer to a weak link. **It asks nothing new of them.** MA26 marks a jammed hop on a route that may pass through a relay, which is a way of drawing them, not a change to them.

## Limits and unknowns

- **Slices 0 to 4 are built (without MA22), and slice 5 and MA21, not measured**; the rest is not built.
- **That the heading scrolled by the mouse wheel was inferred** from the code, not seen; the fix stands either way.
- **Whether the logbook's cards pass through this inbox was not checked.**
- **A place as one end of a correspondence is new**; `Correspondences` was read only as far as its public calls.
- **Word of a raid from a trusted town (MA14) needs a look at how the radar's warning holds a raid** before it is firm: the letter must come after the storyteller's choice and before the raid, and the mail is slow.
- **The price favour of a close town (MA14) meets other mods' prices.** The owner chose it knowing that; which of their mods patch a settlement's prices was not looked up. Before it is built: `python scripts/query-patches.py` on the game's price methods, and the favour is added where the game adds its own, so it stacks plainly and shows in the trade window.
- **How other mods in the owner's list change towns** (RimPacts, Custom Base Framework) was not read again for this record. A row that changes a town's savings or radios goes through the calls [a living region](living-region.md#rules-it-must-keep) names, so they are told.
- **No source on real correspondence, signal reports or games by post was read.** That such things exist in amateur radio and in chess is from the agent's memory, with no citation.

## Links with other records

- **[Radio mail](radio-mail.md#the-rows)**: the inbox, its kinds and its map. ML4, "Answer, and do it", is what part B finishes; ML24 is what MA33 takes up.
- **[Care, friends and frenemies by mail](radio-care-mail.md#b-the-shared-correspondence-step-2-built-first)**: the shared correspondence that trust is built on, and the way the mail was opened to other modders.
- **[A living region](living-region.md#the-rows)** and **[Location Matters: what we learn](location-matters-lessons.md#the-rows)**: towns that change, their losses, their land and their sizes.
- **[The radio station for music and talk](radio-broadcast-station.md#an-order-of-slices)**: listeners who write in.
- **[Radio jammers](radio-jammers.md)** and **[electronic warfare](electronic-warfare.md)**: what drowns the mail, and what finds a sender. The jammers' record is held by another session; this one links to it and changes nothing in it.
- **[Radar on the move](radar-on-the-move.md)** and **[radar and air defence](radar-and-air-defence.md)**: what a radar report carries.
- **[Radio from a home in orbit](radio-from-orbit.md#the-rows)**: passes, and the space path.
- **[The weather station](weather-station.md#the-instruments)** and **[the satellite planner](satellite-planner.md)**: the chart, neighbours' readings, and a town that asks for a pass.
- **[How things changed](history-views.md#the-rows)**: the graphs the season's tally sits beside.
- **[The UI kit](ui-kit-2026-12-06.md)** and **[frameworks to gather](frameworks-to-gather-2026-12-06.md)**: where the shared pictures go.
- **[Help by radio and favours](radio-help-and-favours.md)**, **[dispatches](faction-dispatches.md)**, **[parachute airdrops](airdrop.md)**, **[field care](farming-soil.md)**, **[vehicle contracts](vehicle-contracts.md)**, **[the logbook and cards](radio-logbook-qsl-sstv-morse.md)**, **[radio menus made clear](radio-menus-clear.md)**: what the replies and new kinds call on.

## Who chose what

- **[O]** The six requests; research and record only; the faults recorded and not fixed; "kind of town and where" in the brackets; an answer may reach everything, promises too; both pictures in one tab, with no mock-up first; that work about to be built be taken into account, by asking the other sessions; the faults, then results and Sent, as the first to build; trust that gives everything offered and better prices too; overheard mail, switched on; the kinds between people first; MA21 built and MA22's road to peace not chosen; the agent's leans after slice 5 agreed as the way forward, with the word to build its steps 1 to 5 (7 Dec 2026).
- **[A]** Every row, name, figure, grade and default; a result kept as data as the centre; the order of slices after the first two; which rows wait for what.
- **[S]** What the other sessions are building and have built since this session's code was read.

## Sources

No source outside the game and our own code was read for this record.

- **[G] The game's files** (Ludeon Studios, RimWorld 1.7), read on 7 Dec 2026 in the owner's installation: the settlement trader kinds `Base_Outlander_Standard`, `Base_Neolithic_Standard` and `Base_Empire_Standard` have no label, and factions name them as their towns' traders. The colouring of time spans by the text resolver was read in the game's code by a search of this session, not by the writer. A settlement's own price favour, `Settlement_TraderTracker.TradePriceImprovementOffsetForPlayer` (0.02), was found with `scripts/query-code.py` in the game's decompiled code.
- **[C] Our code**, read on 7 Dec 2026: `TownNews`, `TownLossNews`, `MailPaper`, `Window_RadioMail` (Write and Inbox), `PhobosMailDefs`, `PhobosMessage`, `PhobosMail`, `SatelliteMail`, `WorldPost`, `WorldLetters`, `HomeDataWorkers`, `RadioMail`, `Correspondences`, `TownKinds`, `LandQuality`, `TownRadios`, `TownHappenings`, `TownSavings`, `TownLosses`, `RadarTracks`, `RadioJamming`, `MailMap` and the UI kit, where this record names them.
- **[S] The owner's other sessions**, by message on 7 Dec 2026, and the living-world handoff of that day.

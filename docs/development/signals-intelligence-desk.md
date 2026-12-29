# The intercept desk: slice `si-s3` (30 Dec 2026)

**Status (30 Dec 2026):** built but for one piece, on the owner's go of 30 Dec 2026 for `si-s1` to `si-s4` (Signals and Society 0.610.0). Test rows 3652 to 3658.
Reading other people's papers (`si-s3.6`) waits for towns that print their own. No card waits: [the cards](#the-cards).

This is the plan and the build of rows **SI6, SI18 and SI28** of [signals intelligence](signals-intelligence.md), **NS1 to NS4 and NS8 to NS10** of [numbers stations](numbers-stations.md), and
**RE1 and RE9** of [everyday radio](radio-everyday-and-radar.md). Its slice is `si-s3` in `config/designs/si.json`. It reads [intercept files](signals-intelligence-files.md).

Labels: **[O]** the owner's words or choice · **[A]** the agent's choice or figure, for the owner to revise · **[C]** read in our code on 30 Dec 2026.

## Read this first

- **Silence when nothing changed** [O, rule 5]. A net that is as busy as ever is never told of. What changed is one report a day at most. Only a net that carries orders is told of at once.
- **Busy means counted.** The game compares the calls your people heard with the hours they listened. It never looks at what the other side plans.
- **The listening watch also keeps the radio watch.** Whoever sits at it hears a call that comes in to the home, so it takes nobody extra.
- **Listening still changes nothing outside.** No raid is added, moved or resized by any of it.
- **No setting was added.** The watch is off until the player switches it on at a station.

## The four questions

| Question | Answer |
| --- | --- |
| What does it let the player do? | Listen to shortwave on purpose, know which nets are far busier than usual or have gone silent, follow one that matters, and see when each can be heard |
| What does it stop them doing? | Nothing, but one thing they got for free: a town gathering for an attack is known by its radio only once its calls were counted as unusual. Before, one look at a net in reach was enough |
| How does it change the way they do things? | A second pair of ears pays every day. Which band, which sort and which hours is a choice, as one receiver hears one band at a time |
| Can the player see it coming? | It is their own doing. The desk's window says what is counted, and how sure it is |

**Risk: low** [A].

## One rule for reading traffic (`si-s3.1`, SI28)

`NetReadingRule`, game-free. Two things are kept: how many calls of each net were heard in each quarter of a day, and for how long somebody listened on each band in it. Both go back a quadrum.

**The sum.** Say a net was heard `m` times over the hours listened before the last day, and `k` times in the last day. Were it as busy as before, each of the `m + k` calls would fall in the last day with the
chance `q`, the last day's share of all the hours. So `k` follows a binomial, and its tail is how often luck alone gives so many, or so few.

| Reading | When | Told |
| --- | --- | --- |
| Too early | Under 12 hours listened before the last day, or under 2.5 calls due [A] | Never |
| Usual | Between the two below | Never |
| Busy | At least 3 calls, and twice what is due [A] | By the sureness below |
| New | At least 3 calls, and none ever before | The same |
| Quiet | At most half of what is due [A] | A line at most |
| Silent | None, with at least 3 due [A] | By the sureness below |

- **How sure** [O, card `si-desk-sure`]: a line of the day's report when luck gives it less than 1 time in 50; at once, as a letter, for a net that carries orders, from less than 3 in 20.
- **Told once.** Nothing is said again of the same net until it has been usual in between, and never within two days [A].
- **A net with no name is not told of.** An unknown station's coming and going means nothing yet; the window shows it.
- **What counts:** calls a home's own steady ears made out: a station, a listening post, the desk. What a vehicle or a satellite brings home does not, as nobody can say how long it listened.
- **Which hours count for a net:** those on a band it was heard on. Following one net counts for that net only; a sort of net for that sort only.
- **A simplification:** calls are taken as sent apart from one another, which operators' are not quite.

**The signs of a plan use it** (FA32, RC21; `PlanSigns`). A gathering is known by the town's net only while that side's orders read as busy or new and were told as such. The letter about the orders is then the only
word of it, where there were two notices before. The lull a listening post hears is unchanged.

## The desk and its watch (`si-s3.2`, SI6 and SI18)

| | |
| --- | --- |
| What it is | An upgrade, **intercept desk**, for the base station, the radio terminal and the HF station: 30 steel, 3 components, Construction 5, after HF radio [A]. It needs a shortwave antenna |
| The watch | Radio watch work, above plain radio watch. Off as built. A subpersona keeps it alone |
| What is set | Band (one, or all in turn, six minutes on each [A]), sort of net, hours of the day |
| Following [O, card `si-desk-follow`] | A net once heard, from band to band, and no other. Not pilots', as the desk has no air band |
| The forecast | For each named net, the next 24 hours: heard well, fairly, faintly or not, from the same sums that carry the calls (`TrafficNets.Forecast`). Storms and flares to come are nobody's to know |

**Its window** opens from every station, since a station's own ears and the listening posts feed the same table. The seven screen lines: every part has a heading; the bars have a key, and their height says the same
as their colour; every figure says what it counts; the three steps show their answers and a sentence says what they come to; a net has one name everywhere; the keys that work are the panel's own; and an empty
table says what to do. The watch's button and **Follow** stay visible, greyed with the reason. Drawn as `intercept-desk` in `tools/Previews/ListeningScenes.cs`.

**Not built:** the picture of the band as it is now, a waterfall. The station's own waterfall is there; one that shows other people's calls waits for `mn-s6`, which draws storms in the same picture.

## Numbers stations (`si-s3.3`, NS1 to NS4)

- **Who** [O, card `si-numbers-who`: "Any with an enemy or a client state"]: any industrial faction or better with an enemy and a town that sends on shortwave. Its main town reads them out.
  **The client states change nothing yet** [C]: only the colony has any in this game. No other faction is ever anybody's patron, so there is none to add, and the card was wrong to promise "a few more stations". When other
  factions can hold client states, one without an enemy runs a station too. The colony's own messages to its clients are NS6 (slice `si-s11`).
- **How much:** four lists a day of five minutes, four more for each war it fights and eight for each attack it plans, 24 at most [A]. So how often it speaks is true, and there is no dice [O, card N1].
- **What it says** is under a one-time pad, which nothing breaks [O, card N2].
- **NS3 and NS4 need nothing of their own:** the log is an intercept file, and a station that reads out more than usual is told at once by the rule above, as a net that carries orders.
- **VLF** (card `vl-numbers-ties`): no other faction has a VLF station yet, so there is none to count. It comes with VL20.

## Scanning the bands (`si-s3.4`, RE1)

Recreation: a colonist turns the dial at a shortwave desk for an hour, through every band. It is a kind of recreation of its own [A]. Whatever really goes by is written down, and the radio's log says how many calls
were made out. Not built: scanning on a hand-held, and finding a listener card this way.

## Heard, not rolled (`si-s3.5`, RE9)

The roll "about every 6 days" is gone. A town that something bad befell now calls for help on the air, in clear; a trading party reports as it sets out, as it did. When somebody at home understands such a call from a
friend, the same letter comes as before. Four days lie between two at the least [O, card `si-region-days`]. The letter for help says what befell the town. The trader who turns for you is still a caravan of its own: the
party on the road goes on [a simplification, as before].

## Other people's papers (`si-s3.6`, SI5)

**Not built.** It waits for towns that print their own papers (GZ27 to GZ31), and none do [O, card `si-open-sources`].

## What it costs

| Part | Cost |
| --- | --- |
| Counting | Two numbers added for each call heard |
| Judging | A net as one of its calls comes in, and all of them four times a day: a walk of the hours kept, a few hundred lines |
| The desk | A walk of a home's colonists with each look of the ears, every 250 ticks |
| The window | While open: read again once a second, and one net's forecast in a frame, kept for the hour |
| The save | A line for each band listened to and quarter of a day, for 15 days: about 25 KB [A] with one desk |

No figure is measured in the owner's game. Two dev actions help: **Listening: how each net reads** and **Listening: this home listened for the last ten days**.

## Saved data and removal

New: `PhobosIntercept_Listened` and a few numbers for each net heard, and the watch's settings with each station. Safe to add mid-game; an older version leaves them out without harm.
`python scripts/query-save.py lists listened` reads the hours.

## How it is proved

Unit tests of `NetReadingRule`; save check `listening-hours-kept`; rows 3652 to 3658.

## The cards

All three were answered on 30 Dec 2026.

| Card | Question | Lean | Answer [O] |
| --- | --- | --- | --- |
| `si-numbers-who` | Which factions run a numbers station? | Any with an enemy, as built | **"Any with an enemy or a client state"** (not the lean; the second half waits until another faction can have one) |
| `si-region-days` | How often may an overheard call for help, or a trader setting out, ask you something? | Every four days at most, as built | "Four days at the least": as built |
| `si-open-sources` | Does reading other people's news wait for towns' own papers? | Yes | "Wait for the towns' papers" |

## What a next game would need

`NetReadingRule` is game-free: it needs a list of nets, how often each was heard and how long somebody listened.

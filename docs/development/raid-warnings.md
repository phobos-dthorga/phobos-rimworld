# How long a raid warning lasts (23 Dec 2026)

**Status (23 Dec 2026):** design only, slice `fa-s10`; nothing is built, and it waits for the owner's answers to [three cards](#the-cards) and their go. It comes
from the owner's answer to card `fa-s5-notice`.

Labels: **[O]** the owner's words or choice, **[A]** the agent's proposal, for the owner to revise, **[C]** checked in our code, **[M]** measured in
the owner's save, **[I]** the agent's inference.

## Where it came from

Since D'thorga Framework 0.861.0 a warned raid that walks in from a town is on the world map, and a caravan can fight it there
([slice 5](faction-attacks.md#slice-5-move-is-the-hold-as-built-23-dec-2026)). The warnings are two or three hours, so the raiders are only two or
three tiles away. The agent asked whether to lengthen them (keep · up to half a day, by distance · a setting) and leaned to half a day. The owner chose none:

> "I feel that we should balance this against our other design decisions like our over-the-horizon RADAR, our listening posts we've just designed, etc." [O]

**As the agent reads it** [I]: a warning's length should follow from what the colony has built to see and hear with, and no cheap source should do the work of a dear one.

## Read this first

- **A warning holds the raid back.** The game decides on a raid at the moment it would arrive, so each hour of warning is an hour's grace. That is a real advantage, to be paid for.
- **Walking raids and air raids are seen by different things.** Every radar, the over-the-horizon one too, warns only of raids by air and drop pod [C]. Everything here is
  about raids on foot, so the two never compete for the same raid.
- **The listening post hears a town, not a column.** It tells of a gathering days ahead, never of the day [C]. Today it adds nothing once the raid sets out.
- **A colony with nothing gets nothing, as today.**

## What warns of a raid today

All of it is in the code [C]. One raid is held once, by the first of these that can.

| Source | What it needs | Raids | Warning | What it tells |
| --- | --- | --- | --- | --- |
| Word of mouth | Visitors on the map, or a friendly town within 8 tiles; one time in three | Any | 1.5 hours | That raiders come |
| An ally by radio | An ally in reach of a station, somebody listening | Any | 3 hours | That raiders come |
| A trusted town by letter | A town that trusts the colony, within 30 tiles of one of the raiders' | Any | 3 hours | Whose they are |
| Their radios overheard | A station that hears a hand-held 3 tiles out, somebody on watch | On foot, by aircraft | 2 hours | On a good line: whose, how many, which side |
| Jamming their net | An aircraft with a jammer over their way | Any with radios | 3 hours, a delay | Whose they are |
| A radar | The building, its power, a view | Air and drop | Up to 4 hours, by what it sees | How many, which side |
| **The over-the-horizon radar** | Two far sites, one quarter of the compass, one job at a time | Air and drop | **Up to 24 hours** | The same, roughly |
| **The listening post** | A mast far from home, its antenna, a radioisotope generator, a way home for word, somebody listening | A plan, before any raid | **Days**, but no date | Which town, and that it may come to nothing |

**The gap** [I]: for raids on foot there is no step up. The simplest radio and the best give two to three hours. For raids by air there is one: 4 hours, then 24.

## What the figures say

- A column walks about **18 tiles a day**, three quarters of a tile an hour, day and night [C].

| Warning | How far out the raiders are |
| --- | --- |
| 2 hours | 1.5 tiles |
| 3 hours | 2.3 tiles |
| 6 hours | 4.5 tiles |
| 12 hours | 9 tiles |
| 24 hours | 18 tiles |

- **Earshot alone would not balance it.** By the radio horizon, a hand-held on the road is over the edge of the world at about 18 tiles from a 10 m aerial, and about 26 from the
  listening post's tall antenna (25 m). That is the most there could be; the link budget gives less. Even 18 tiles is a day's walk, so a plain aerial at home could match the
  over-the-horizon radar. **Each source needs a most of its own.**
- **Distance alone would not balance it either.** The nearest hostile town to the owner's home is 27 tiles off, then two more within 80 [M, 15 Dec 2026]: a day and a half's walk or more. A
  rule by distance would give nearly every raid the full time.
- **The storyteller's large threats come a median of 2.6 days apart** [M, same save]. A hold of 12 hours is a fifth of that; one of 24 is two fifths, and raids would begin to crowd together.

## The proposal: a ladder

**Each source warns from where the raiders first come within its reach, on the way they really take, up to a most of its own** [A]. None gives less than today.

| # | Source | Most, today | Most, proposed [A] | Why |
| --- | --- | --- | --- | --- |
| RH1 | Word of mouth | 1.5 hours | **1.5 hours** | Costs nothing |
| RH2 | An ally by radio, a trusted town by letter | 3 hours | **6 hours**, where the raiders' way passes within 8 tiles of a town of theirs; else 3 | Friends in the right place are worth more. Card `rh-friends` |
| RH3 | Their radios overheard at home | 2 hours | **6 hours**, on a good line, from as far out as they are heard; on a poor one, 2 | A better aerial and a manned desk earn something |
| RH4 | **Their radios overheard by a listening post** | None | **12 hours**, where their way passes within its earshot and its word gets home | The dearest thing that listens for people on foot. Only its tall antenna: hand-helds do not work HF. RC23 left room for it |
| RH5 | Jamming their net | 3 hours | **3 hours** | A delay, not a warning |
| RH6 | Radars, the over-the-horizon radar | 4 and 24 hours | **As they are** | Another kind of raid. A day stays the longest warning there is |

- **RH7, how they add up** [A]: every source is asked, and the **longest** warning holds the raid, once. What the others know is told too: a side from one, a name from
  another. Hours are never added together.
- **RH8, a plan the colony knew of** [A]: when the raid is the plan a post heard gathering, its raiders are named from the start. It lengthens nothing: a sign days ahead is its own
  reward.
- **RH9, where they stand is true** [A]: the column starts where it was first heard, so a longer warning is a longer way to meet it.
- **RH10, what a post's word tells** [A]: whose they are, about how many and which way they walk, as a net overheard at home does today (`PlanSigns.Overheard`). That is more than a post tells
  of a gathering (who and where only), because here it hears the raiders themselves.
- **RH11, only walking raids with a way by land from their town.** All others keep today's figures.

```mermaid
flowchart LR
  A["A raid sets out from its town"] --> B{"Who first hears it<br/>on its way?"}
  B -->|"A listening post"| C["Up to 12 hours"]
  B -->|"Home's radios, or friends on the way"| D["Up to 6 hours"]
  B -->|"A traveller"| E["1.5 hours"]
  B -->|"Nobody"| F["No warning"]
```

## The four questions, for the whole

| Question | Answer |
| --- | --- |
| Lets | A colony with good ears send a caravan out in time; a mast be placed to watch a road |
| Stops | Nothing. No warning is shorter than today |
| Changes | Where a mast is worth building: beside the way an enemy would take |
| Who notices | The raiders' town, through what it loses on the road |

- **The storyteller rule**: a hold is allowed for a warning's sake. When a raid is chosen, who sends it and how large it is stay the storyteller's.
- **Risk**: low. A benefit; warned raids get easier for a colony that has paid for the ears.
- **Settings** [A]: none new. Each source keeps the setting it has today.
- **Saves**: nothing new. A held raid's record already carries its hour and its place.
- **Cost** [A]: one more look at each raid when the storyteller sends it: its way, already worked out for the column, against the home's stations and each post, at a few tiles along it.
- **How a post would hear them** (the listening post session's notes, 23 Dec 2026): one way, by `LinkBudgetService.EvaluateOneWay`, never a fixed distance; the masts from
  `MastFittings.WithGenerators`; and `TownEars`' search for a way home and a listener split out for both, never copied. It is asked once a raid, not each hour.
- **What a next game would need**: a pace, a way, and each source's reach and most. The sum is game-free.

## The cards

| Card | Question | The agent's lean |
| --- | --- | --- |
| `rh-ladder` | Should a warning's length follow from what heard the raiders? | A ladder, each source with a most of its own |
| `rh-most` | How long should the best of them, a listening post on the raiders' way, give? | Up to 12 hours |
| `rh-friends` | Should allies and trusted towns warn sooner when the raiders pass close to them? | Yes, up to 6 hours |

## Limits and unknowns

- **How far a hand-held is really heard is not worked out here**, only the horizon, which is the most it can be. The first step of building is to run the link budget for a home aerial
  and a post, before any figure is trusted.
- **The save's figures are of 15 Dec 2026**, and are straight lines, not roads.
- **A satellite's or an aircraft's picture does not find a column** today. It could name one, or start a warning; left for later [A].
- **Raiders with no radio are never overheard** (savage tribes, mostly). Friends and travellers still see them.

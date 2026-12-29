# How long a raid warning lasts (23 Dec 2026)

**Status (23 Dec 2026):** slice `fa-s10` is **built** in D'thorga Signals and Society 0.546.0 and D'thorga Framework 0.865.0, on the owner's go of the same day (by card):
[as built](#as-built) says how, and what the agent chose on the way. The rest of this record is the design as it stood before. The owner answered its first three cards the same day and asked for a wider balance
([their words](#what-the-owner-answered)), so [every source has been counted](#every-source-counted) and rows RH12 to RH18 added. The first step, how far a
hand-held is really heard, [is worked out](#how-far-a-hand-held-is-heard): 6 and 12 hours hold. The three cards
that raised [are answered](#the-cards) too. It comes from the owner's answer to card `fa-s5-notice`.

Labels: **[O]** the owner's words or choice, **[A]** the agent's proposal, for the owner to revise, **[C]** checked in our code, **[M]** measured in
the owner's save, **[I]** the agent's inference.

## Where it came from

Since D'thorga Framework 0.861.0 a warned raid that walks in from a town is on the world map, and a caravan can fight it there
([slice 5](../world/faction-attacks.md#slice-5-move-is-the-hold-as-built-23-dec-2026)). The warnings are two or three hours, so the raiders are only two or
three tiles away. The agent asked whether to lengthen them (keep · up to half a day, by distance · a setting) and leaned to half a day. The owner chose none:

> "I feel that we should balance this against our other design decisions like our over-the-horizon RADAR, our listening posts we've just designed, etc." [O]

**As the agent reads it** [I]: a warning's length should follow from what the colony has built to see and hear with, and no cheap source should do the work of a dear one.

## Read this first

- **A warning holds the raid back.** The game decides on a raid at the moment it would arrive, so each hour of warning is an hour's grace. That is a real advantage, to be paid for.
- **Walking raids and air raids are seen by different things.** Every radar, the over-the-horizon one too, warns only of raids by air and drop pod today [C]. Everything here is
  about raids on foot. RH12 would let radars at home see those too.
- **The listening post hears a town, not a column.** It tells of a gathering days ahead, never of the day [C]. Today it adds nothing once the raid sets out.
- **A colony with nothing gets nothing, as today.**

## What the owner answered

On Companion's Decisions page, 23 Dec 2026.

| Card | Answer [O] |
| --- | --- |
| `rh-ladder`: should a warning's length follow from what heard the raiders? | "I forgot too, we also need to balance even further against these factors, additionally: All of the available RADAR types available at home. All of the available ways you can listen onto enemy communications from home. There's probably other things I'm missing even further as well XD So yeah ^ ^" |
| `rh-most`: how long should the best of them give? | "Perhaps see my previous comment about further balancing types?" |
| `rh-friends`: should friends warn sooner when the raiders pass close to them? | **Yes, up to 6 hours** |

**As the agent reads it** [I]: yes to a ladder, with every radar and every way of listening on it, and anything else that was missed. How long the best
gives is settled last, once they all stand side by side. So RH2 is decided, and the hours are asked again in card `rh-balance`.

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

- **Earshot alone would not balance it.** On flat, quiet land a hand-held on the road is made out right to the edge of the world: 18 tiles from a 10 m mast, 25 from the
  listening post's tall antenna ([the sums](#how-far-a-hand-held-is-heard)). Eighteen tiles is a day's walk, so a plain mast at home could match the
  over-the-horizon radar. **Each source needs a most of its own.**
- **Distance alone would not balance it either.** The nearest hostile town to the owner's home is 27 tiles off, then two more within 80 [M, 15 Dec 2026]: a day and a half's walk or more. A
  rule by distance would give nearly every raid the full time.
- **The storyteller's large threats come a median of 2.6 days apart** [M, same save]. A hold of 12 hours is a fifth of that; one of 24 is two fifths, and raids would begin to crowd together.

## How far a hand-held is heard

Worked out on 23 Dec 2026 with our own rules (`Propagation`, `TerrainRule`, `NoiseFloor`) and the figures in the Defs [C]: a raider's VHF hand-held (5 W, 1.5 m up), FM voice,
a tile of 1 km as all our VHF takes it, 1 dB lost in the home's cable. **These are sums, not play.** The figure is how many tiles off it is on a **good line** (6 dB to spare: whose, how many, which side).

| The ear | Quiet, flat land | Some machine noise | A noisy home | Quiet, one low hill (30 m) between | One large hill (100 m) between |
| --- | --- | --- | --- | --- | --- |
| Compact ground-plane, 3 m | 9 | 4.5 | 2.5 | 4 | 2 |
| Full-size ground-plane, 5 m pole | 13 | 6.5 | 4 | 6.5 | 3 |
| Mast, 10 m | 18 | 10 | 6 | 11 | 6 |
| Mast with its extension, 15 m | 21 | 12 | 7 | 14 | 8 |
| **Listening post, 25 m** | **25** | (far from machines) | (far from machines) | **16** | **9.5** |

"Some" and "noisy" are −115 and −105 dBm of machine noise at the aerial, picked by the agent to show the range [A]; the hill stands halfway. Behind a mountain (300 m) none of them reaches past
about 4 tiles. A home or a post on high ground hears much farther.

**What it says:**

- **6 hours at home (4.5 tiles) holds.** Every aerial gives it on quiet, flat land; in a noisy home, or behind a large hill, only a mast does.
- **12 hours from a post (9 tiles) holds**, even with a large hill between. A mountain stops it.
- **On quiet, flat land the most decides, not the aerial** [I]: a 3 m ground-plane gives the same 6 hours as a mast. A better aerial earns its keep through noise and hills.
- **The radio outreaches the radar partly by scale** [C]: our VHF counts a tile as 1 km, our radars as 30 km. Both are choices made earlier, and the reason a radar's hours are short beside a radio's.

## Every source, counted

Read in the code and the Defs on 23 Dec 2026 [C]. The question for each: what could it tell of raiders **on foot**?

### The radars at home

Worked out with our own radar sum for people on foot (2 m² of echo, 2.5 m tall, as the truck's mast takes them), a world tile of 30 km and the column's
pace. Flat land, no rain, no jammer. **These are sums, not play.**

| Radar | Sees people at | Which is | What stops it |
| --- | --- | --- | --- |
| Gap-filler | 8 km | 0.4 hours | Its power; a tower does not help |
| Air search · on a 30 m tower | 22 km · 29 km | 1 · 1.3 hours | The curve of the world |
| Long-range · on a 60 m tower | 29 km · 38 km | 1.3 · 1.7 hours | The curve of the world |
| Air search · long-range, 300 m above the land around | 40 km · 81 km | 1.8 · 3.6 hours | Power · the curve of the world, and any ridge between |

- **Radars at home already see trading parties on foot by this very sum** (`GroundTrafficTargets`). A raid's column is not on that list, so nothing on a scope shows it [C].
- **The moving-target filter** (an upgrade we have) counts for less in our sum than this record first said (corrected 23 Dec 2026). Without it the gap-filler sees 4.5 km, not 8, and the
  air-search radar 22 km from any height; the long-range radar loses nothing, as the curve of the world stops it first. The filter is asked for because a real radar loses slow walkers in
  the ground's own echo [I].
- **They need no radio on the other side**, so they see savage tribes, whom nobody can overhear.
- **The other radars cannot help.** The over-the-horizon radar loses people in the ground's echo, since they walk too slowly to stand out [I]. Passive radar hears echoes
  off aircraft. A telescope's radar looks up. A battery's fire-control radar looks where it is told to. The weather radar looks for rain. A trusted town's radar report
  lists what flies. Rimatomics' radar has a hold of its own, which stays its author's.

### The ways to listen from home

| Way | What it hears of raiders | On the ladder |
| --- | --- | --- |
| A base station, a radio terminal or a mast's receiver on VHF and UHF | Their hand-helds, by the link budget. A higher or better aerial, a preamplifier and a quiet site all count already | RH3 |
| Another home of ours, or a repeater mast with a listening receiver | The same, from where it stands, if its word gets home | RH3, RH4 |
| The direction-finding array on a mast | Which way they are; two that cross, where they are | RH15: it tells more, not sooner |
| HF receivers | A raid's own HF set, if its town has one: heard by the sky, from no known distance | RH16: a name, no hours |
| The town's net, busy before a raid | That they gather, days ahead | Built (`PlanSigns`), RH8 |
| A recon satellite's signals receiver, camera or radar | A party's radios, or the party, where it passed at that hour | RH17: later |
| VLF, NAVTEX, AIS, marine and air bands | Nothing: raiders on foot do not use them | None |

### What else there is

| Source | Today | On the ladder |
| --- | --- | --- |
| **Our own people beside their way**: a halted caravan or a convoy with a radio that reaches home | They see a column pass, but only once something else has warned of it | RH13 |
| **A truck with its ground surveillance mast up** | Sees caravans and trading parties on foot within 8 km, so on its own tile. A raid's column is not one of its targets yet, and it starts no warning | RH13 |
| **An aircraft with the early-warning dome** | Sees no ground targets at all. By its sum it would see people at 55 km | RH17: later |
| **Geophones** ([ground listening](../world/weather-station.md#listening-to-the-ground-seismographs-and-geophones-5-dec-2026), GL9) | Not built. Feet near the walls, minutes ahead | RH17: later |

**A fault in how we model it, found on the way** [C]: a raid's radios are two different things. Jamming takes the bands of its home town's radios
(`RaidNets.BandsOf`); overhearing always takes one VHF hand-held (`fieldSet`). RH16 makes them one.

## The proposal: a ladder

**Each source warns from where the raiders first come within its reach, on the way they really take, up to a most of its own** [A]. None gives less than today.

| # | Source | Most, today | Most, proposed [A] | Why |
| --- | --- | --- | --- | --- |
| RH1 | Word of mouth | 1.5 hours | **1.5 hours** | Costs nothing |
| RH2 | An ally by radio, a trusted town by letter | 3 hours | **6 hours** [O], where the raiders' way passes within 8 tiles of a town of theirs; else 3 | Friends in the right place are worth more. Decided: card `rh-friends` |
| RH3 | Their radios overheard at home | 2 hours | **6 hours**, on a good line, from as far out as they are heard; on a poor one, 2 | A better aerial and a manned desk earn something |
| RH4 | **Their radios overheard by a listening post** | None | **12 hours**, where their way passes within its earshot and its word gets home | The dearest thing that listens for people on foot. Only its tall antenna: hand-helds do not work HF. RC23 left room for it |
| RH5 | Jamming their net | 3 hours | **3 hours** | A delay, not a warning |
| RH6 | Radars, the over-the-horizon radar, for raids by air | 4 and 24 hours | **As they are** | Another kind of raid. A day stays the longest warning there is |
| RH12 | **A radar at home with the moving-target filter, for raids on foot** | None | **4 hours**, by its own sum: half an hour to about two on flat land, more from a height | The most a radar at home gives for any raid. Sure, and blind to nobody, but short. Card `rh-ground-radar` |
| RH13 | **A picket**: our own people halted beside their way, or a truck there with its mast up, with a radio that reaches home | None | **6 hours**, from where the picket stands | It costs people, or a truck, kept away from home. Card `rh-pickets` |

- **RH7, how they add up** [A]: every source is asked, and the **longest** warning holds the raid, once. What the others know is told too: a side from one, a name from
  another. Hours are never added together.
- **RH8, a plan the colony knew of** [A]: when the raid is the plan a post heard gathering, its raiders are named from the start. It lengthens nothing: a sign days ahead is its own
  reward.
- **RH9, where they stand is true** [A]: the column starts where it was first heard, so a longer warning is a longer way to meet it.
- **RH10, what a post's word tells** [A]: whose they are, about how many and which way they walk, as a net overheard at home does today (`PlanSigns.Overheard`). That is more than a post tells
  of a gathering (who and where only), because here it hears the raiders themselves.
- **RH11, only walking raids with a way by land from their town.** All others keep today's figures.
- **A column becomes a radar target** [A] with RH12 and RH13, beside the trading parties, so a scope and a warning agree.
- **RH14, each source tells what it is good at** [A]. A radar tells how many and which side, never whose. A radio tells whose, and on a good line how many. A picket tells all of it.
  With RH7, a colony with both a radar and a radio learns the most, which is a reason to keep both.
- **RH15, the direction-finding array tells where, not sooner** [A]: with it, a raid overheard on a poor line still gives its side.
- **RH16, one net for a raid** [A]: overhearing takes the same bands as jamming, so a raid from a town with better sets is heard as such. A net heard by the sky on HF
  gives a name and no hours, since it could be anywhere.
- **RH17, left for later** [A]: a satellite's pass, an aircraft with the dome on station, geophones. Each is one more row in the same table when it comes.
- **RH18, the hours are data** [A]: every most in this table is a figure in `Rules.xml`, so balance after play is a changed number.

**The whole ladder, for raids on foot, shortest first:** travellers 1.5 hours · jamming 3 · friends 3, or 6 beside their way · a radar at home by its sum, at most 4 · radios at home 2, or 6 on
a good line · a picket 6 · a listening post 12. Raids by air keep 4, and 24 over the horizon.

```mermaid
flowchart LR
  A["A raid sets out from its town"] --> B{"Who first hears it<br/>on its way?"}
  B -->|"A listening post"| C["Up to 12 hours"]
  B -->|"Home's radios, friends or a picket on the way"| D["Up to 6 hours"]
  B -->|"A radar at home"| G["Up to 4 hours, by its sum"]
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

## As built

23 Dec 2026, in D'thorga Signals and Society 0.546.0 and D'thorga Framework 0.865.0. All of RH1 to RH18 [C].

**How it works.** When the storyteller sends a raid that walks in by land from its town, each source is asked once how far out along that very way it would first
know of them. It gives the walk from there, up to its own most. The longest holds the raid, once; hours are never added together. What the others know goes in the same letter.

| Part | Where |
| --- | --- |
| The sum: places on the way, the walk from one, how far out to look | `src/PhobosFramework/Rules/RaidWarningRule.cs`, game-free, with its tests |
| The way, the pace, and the column a held raid became | `src/PhobosFramework/WorldMap/RaidColumns.cs` (`WayOf`, `TilesPerHour`, `ColumnOf`) |
| Every source asked, and the one letter | `src/PhobosRadio/Services/RaidWarnings.cs` |
| People beside the way (`IRaidPicketSource`) | Halted caravans in the core, radar trucks in `src/PhobosRadio.Vehicles/CarriedRadarLink.cs` |
| Every most and reach | `RadioRulesDef`, in `Rules.xml` |

- **Places are counted from the colony**: 1 is the tile beside it, and the last step into the colony counts as a tile walked. The Framework's column now counts that step too, so the time a
  letter gives and the column on the world map agree.
- **Two sources that give the same hours**: the one asked first speaks. They are asked in this order: our jamming, listening posts, this home's radios, other homes, pickets, radars, towns
  by letter, an ally, word of mouth. The rest is told as extra lines.
- **Raids by air, by drop pod, by water, or with no way by land** keep the holds they had.

**What the agent chose** [A], for the owner to revise:

- **Overhearing at home is one-way now**: only their set and our ears count, as at a listening post. A poor line still gives the old two hours.
- **Another home of ours warns only when it makes out the words**, has somebody listening, and can get word here by radio.
- **People beside the way have no switch.** The player put them there. A caravan resting for the night counts as one.
- **An ally is asked only where the call would be the first word**, as somebody has to take it.
- **Word of mouth is asked only when nothing else has warned**, so its one time in three never shortens anything.
- **A trusted town beside their way warns even when it is far from the raiders' own town.** The old 30 tiles hold for one that only sees them set out.
- **A column on the world map is a radar target**, as other walkers on the road are.

**Settings**: none new. "Radar warns of drop and air raids" is now named **Radar warns of raids**, as it covers both; its saved name and its default are unchanged.

**Saves**: nothing new.

**Cost**: once for each such raid and nothing in between: a radio sum for each station at up to 5 places, for each other home and post at up to 10, a few distances for the rest, and a
search for a way home only for what heard them. It has not been measured in a recording; a raid is sent too seldom for one to be likely to catch it.

**For trying it**: the dev action **Raids: send one on foot past every warning** sends one and says what each source gave.

**Test rows**: 3004 to 3009.

## The cards

| Card | Question | The agent's lean, and the owner's answer [O], 23 Dec 2026 |
| --- | --- | --- |
| `rh-balance` | With every source counted, are these the right hours? | **Yes, these hours**: the table as it stands |
| `rh-ground-radar` | Should radars at home see raiders who walk in? | **Yes, with the moving-target filter** |
| `rh-pickets` | Should our own people or a radar truck beside their way warn home? | **Yes, both, up to 6 hours** |

`rh-ladder`, `rh-most` and `rh-friends` are answered: [their words](#what-the-owner-answered). `rh-ground-radar` was asked because the owner's card of 28 Nov 2026 kept
radar's warnings to raids by air (RD7 in [radar and air defence](../signals-and-defence/radar-and-air-defence.md)).

## Limits and unknowns

- **The hand-held's distances are for made-up ground** (flat, or one hill halfway), with no weather and no jammer. The owner's own map and noise were not read; the game works each case out by
  itself.
- **The save's figures are of 15 Dec 2026**, and are straight lines, not roads.
- **A satellite's or an aircraft's picture does not start a warning** today; left for later (RH17) [A].
- **Raiders with no radio are never overheard** (savage tribes, mostly). Friends and travellers still see them, and a radar at home would (RH12).
- **A column walks 22 km in a game hour** at 30 km to a tile. That is the game's own scale, not a real pace, and it is why a radar's kilometres buy so few hours.

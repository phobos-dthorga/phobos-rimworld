# Where our mods keep the clock: timers a storyteller could own (29 Dec 2026)

**Status (30 Dec 2026):** it lists 32 timers of ours (ST1 to ST32) and what the owner chose for each. **Built:** the asks (st-s1),
the raid on a mast (st-s2), and mail read by enemies with a prisoner's people (st-s3). **Not built:** a design for war and the odd
signal (st-s4), and what comes of it (st-s5). **Waits on:** a session; st-s4 has the owner's go.

**In short:**

- **32 places** in our mods decide, by a clock, countdown or chance of their own, when another side does something to the colony.
  All but two are in D'thorga Signals and Society (`src/PhobosRadio`); ST4's roll and ST5 are in D'thorga Framework.
- **Three add a threat at a time of our own with no say for the storyteller**: a raid on a repeater mast (ST1), enemies acting on
  mail they read (ST2), and a prisoner's people coming for them (ST3). These matter most. **Corrected the same day:** the last two
  are exceptions the owner had already made, written down in the faction attacks record
  ([a correction](#a-correction-and-the-one-card-it-leaves)).
- **Six are asks by radio or runner, each on its own hourly roll** (ST12 to ST17). They are the easiest to hand over: the runner's
  letter is already the one the Mayday favour uses.
- **Eight are mail nobody asked for** (ST22 to ST29). My lean is to keep them on the mail's one budget, and to write that reason down.
- **Six things are the storyteller's already**, listed for contrast.
- **The owner answered all five cards on 29 Dec 2026**: the six asks go to the storyteller now, and so do the three threats; the
  storyteller's share counts for what exists; the mail stays on its budget; the rest are kept, with a second look at war and the
  odd signal. A sixth card, asked because of the correction, was answered the same day: hand both over.

## Why this list

On 29 Dec 2026 the owner wrote, on the card `am-enemy-town`: "The storyteller should be given appropriate agency in some respects
because I feel we are taking the reigns in too many situations". By card they chose "Add it, and list today's timers". The rule is in
[`src/AGENTS.md`](../../../src/AGENTS.md): **"When something of ours happens is the storyteller's, unless a reason is written"**. It binds
new designs, and existing ones change only when next touched. This is the list of what exists.

## How it was looked for

- A scan of every C# file in `src/` for `Rand.MTBEventOccurs` (23 lines), `Rand.Chance` and its kin (154 lines in 94 files), every
  incident or quest our code fires or queues itself, and every saved "next at", "due" or "until" tick (about 80 fields).
- Each hit was read with the lines round it and its class's own summary. The owner's cards named below are the ones those summaries quote.
- **"How often" is the default**, from the C# or the Def. Where the player has a setting for it, the row says so.
- **"Reason written" means**: the code or its record says why the time is ours and not the storyteller's. An owner's card for the
  feature or its rate is named, but is not such a reason by itself.
- **Limits.** This is a reading of each place, not a proof of every branch. The dated clocks of buying a submarine (slices
  sub-so-s1 and sub-so-s2, being built by another session today) are promises with a date; their reasons go in
  [`strategic-submarine-order.md`](../boats-and-submarines/strategic-submarine-order.md), and are not listed here.

Every lean below is the agent's, for the owner to revise.

## A. Trouble we time ourselves

| ID | Place | What it times | How often | Reason written | Lean |
| --- | --- | --- | --- | --- | --- |
| ST1 | `WorldObject_PhobosRelayMast.Tick`, [`RelayNodes.cs`](../../../src/PhobosRadio/Services/RelayNodes.cs) line 643 | Raiders from the nearest hostile town knock down a repeater mast and carry off what it holds | Each mast, each look: on average every 20 days beside a hostile town, to 120 days at 12 tiles; none beyond. Behind the mast losses setting | The owner's card for the feature, 27 Nov 2026 ("raids and wear", its setting off at first; [`radio-advice-and-relays.md`](../radio/radio-advice-and-relays.md)). None for the clock | **Hand over** |
| ST2 | `MailEyes.Heard` and `Hourly`, [`MailEyes.cs`](../../../src/PhobosRadio/Services/MailEyes.cs) lines 134 to 190 | Enemies who read a report act on it: an ambush of the caravan, or a raid on the home, forced, with points of our own | The read is by the link's physics and a chance. Then a countdown: 3 to 10 hours on the road, 24 to 72 hours at home. Setting off at first | The owner's card for the feature ("raiders may act on mail, off at first"). **In part, corrected:** the faction attacks record lists it among the exceptions the owner made, "set off by something the player did" | **Hand over**, in the salvage party's shape |
| ST3 | `RadioGuests.ComeForThem`, [`RadioGuests.cs`](../../../src/PhobosRadio/Services/RadioGuests.cs) lines 174 to 181 | A prisoner who reaches their people by hand-held brings a raid of their faction, queued by us | Their travel time, at least 6 hours. Setting off at first | **In part, corrected** (this cell first said "No"): the faction attacks record lists it among the exceptions the owner made, "set off by something the player did". Its summary says "sooner than the storyteller would send anyone" | **Hand over**, as a cause for a plan of attack |
| ST4 | `WorldLineEnemies.Comes`, [`WorldLineEnemies.cs`](../../../src/PhobosFramework/WorldLines/WorldLineEnemies.cs) line 23; [`PowerLineDangers.cs`](../../../src/PhobosRadio/PowerLines/PowerLineDangers.cs) lines 76 and 77 | Hostile towns cut a power line, fuel line or cable near them, or tap power from it | Once a day, each hostile town: the storyteller's share divided by 30 days (power line), 45 (fuel line, a tap) or 90 (cable). Settings off at first | **Yes**: "Have them follow the storyteller" (the owner, 5 Dec 2026), through `StoryMercy` | Keep (card `st-story-share`) |
| ST5 | `CrashSites.Make`, [`CrashSite.cs`](../../../src/PhobosFramework.World/Skies/CrashSite.cs) line 61 | Whoever shot a flight down sends people after it, met at the crash site | Decided once, as it comes down: one half times the storyteller's share. A setting | **Yes**, the same way: `StoryMercy.Share` and `Note` | Keep |
| ST6 | `OddSignal.Answer` and `Hourly`, [`OddSignal.cs`](../../../src/PhobosRadio/Services/OddSignal.cs) lines 153 and 166 to 198 | Whoever sent the signal comes after the colony answers: friends, or foes by drop pod | Once a game: 4 to 12 days after the answer, half the time foes. Its danger setting is on | The owner's answer of 4 Dec 2026 ("danger may follow, on by default, with a warning first"). It answers the player's own act | Keep, and write the reason |
| ST7 | `ColonyWars.Threats`, [`ColonyWars.cs`](../../../src/PhobosRadio/Services/WorldWar/ColonyWars.cs) line 220 | A faction warns of war by radio, then declares | At a quadrum's turn, from measured tension, never rolled; the declaration one quadrum after the warning. Setting on | The owner's card ("told by radio first"). A warning, then a date | Keep, and write the reason. The war itself fires no raid |
| ST8 | `CreditUnion.LoanDaily` and `SendCollectors`, [`CreditUnion.Loans.cs`](../../../src/PhobosRadio/Services/CreditUnion.Loans.cs) lines 133 and 209 | The lender's visitors come to collect an overdue loan | Once the loan is about 120 days late (sooner or later by its size and the town's mood), then every 30 days. Behind its setting | **Yes**, in the code: "Our event, on the owner's word and behind its setting" | Keep: a promise with a date |
| ST9 | `LivingEconomy.Door`, [`LivingEconomy.People.cs`](../../../src/PhobosRadio/Services/LivingEconomy/LivingEconomy.People.cs) lines 116 to 134 | People leaving a town's hard times come to the colony's door, as the game's "wanderer joins" | At a quadrum's turn, up to the setting's count a year | In part: "never one of the storyteller's choices: it is this town's people, measured". That says who, not when | **Hand over**: they already wait in a list |
| ST10 | `RadioStrangeSignals.Hourly`, [`RadioStrangeSignals.cs`](../../../src/PhobosRadio/Services/RadioStrangeSignals.cs) lines 57 to 65 | With Anomaly, a signal that should not be there: a memory for the listener | At 02:00 each night: 3% for each monolith level, plus one. Setting off | No | Hand over when next touched |
| ST11 | `SkyCrossfire.Hourly` and `IsOver`, [`SkyCrossfire.cs`](../../../src/PhobosRadio/Services/LivingSky/SkyCrossfire.cs) lines 108, 192 to 196 and 278 | Two factions at war trade a few missiles, never at the colony. Then: boasts, a plea for medicine, and sometimes travellers at the nearest home | An exchange every 8 days on average. The plea 9 to 16 hours later; travellers (6 in 10) after 24 to 48 hours | "No second war ... it never comes at the colony". None for the clock | Keep, and write the reason |

## B. Asks, offers and word by radio or in person

| ID | Place | What it times | How often | Reason written | Lean |
| --- | --- | --- | --- | --- | --- |
| ST12 | `RadioRunners.Hourly`, [`WordOfMouth.cs`](../../../src/PhobosRadio/Services/WordOfMouth.cs) line 184 | A runner from a town the radio does not reach asks for the colony's best healer or builder | A roll each hour: every 15 days on average | No | **Hand over** |
| ST13 | `RadioNeighbours.Hourly`, [`RadioNeighbours.cs`](../../../src/PhobosRadio/Services/RadioNeighbours.cs) line 80 | A neighbour asks by radio for a colonist for an hour | Every 15 days on average | The owner's card for the rate ("Goodwill, now and then"). None for the clock | **Hand over** |
| ST14 | `RadioRegionalNet.Hourly`, [`RadioRegionalNet.cs`](../../../src/PhobosRadio/Services/RadioRegionalNet.cs) line 30 | A neighbour asks our station to pass traffic to another | Every 8 days on average | No | **Hand over** |
| ST15 | `RadioRegion.Hourly`, [`RadioRegion.cs`](../../../src/PhobosRadio/Services/RadioRegion.cs) line 26 | Somebody listening overhears a town's call for help, or a trader setting out who can be asked here | Every 6 days on average | No | **Hand over**. **No roll since 30 Dec 2026** (Radio 0.610.0, slice `si-s3`): it answers calls really sent and heard, four days apart at the least, so nothing is left to hand over ([as built](../signals-and-defence/signals-intelligence-slices.md#heard-not-rolled-si-s35-re9)) |
| ST16 | `RadioFarCalls.Hourly`, [`RadioFarCalls.cs`](../../../src/PhobosRadio/Services/RadioFarCalls.cs) line 36 | A far faction calls by HF: news, a trader offered, or an ask for help | The player's setting, 10 days on average; never two in a day | The owner's card for the feature ("Far factions call you") | **Hand over**; the setting becomes a share of the chance |
| ST17 | `TelescopeGuests.Hourly`, [`TelescopeGuests.cs`](../../../src/PhobosRadio/Services/TelescopeGuests.cs) line 26 | A friendly faction asks for hours on a telescope | Every 24 days on average; 5 quiet days after one | No | **Hand over** |
| ST18 | `RadarNoise.Hourly`, [`RadarNoise.cs`](../../../src/PhobosRadio/Services/OverHorizon/RadarNoise.cs) lines 159 and 160 | A town writes that the colony's radar spoils its HF; somebody sends dots back | While the radar is loud or leaks: every 6 days, and every 8 | No. It answers the colony's own radar, for as long as it runs | Keep, and write the reason |
| ST19 | `TownOwners.Hourly`, [`TownOwners.cs`](../../../src/PhobosRadio/Services/TownOwners.cs) line 152 | A voice the colony knew, now under its enemies, whispers at night | Every 12 days on average, at night, for 90 days after the town changed hands | No | Keep: word from a town, nothing asked |
| ST20 | `MarketMemory.Daily`, [`MarketMemory.cs`](../../../src/PhobosRadio/Services/MarketMemory.cs) line 110 | A town the colony is a regular of calls with what it has plenty of | Once a quadrum while the colony stays its regular | The owner's card of 8 Dec 2026 for the feature. It follows the colony's own orders | Keep |
| ST21 | `RadioFriends.LookOver`, [`RadioFriends.cs`](../../../src/PhobosRadio/Services/RadioFriends.cs) line 201; `RadioSstv.Hourly`, [`RadioSstv.cs`](../../../src/PhobosRadio/Services/RadioSstv.cs) line 259 | A radio friend calls first, or sends a picture | Each friendship's weekly turn, half the time; a picture every 5 days on average | No | Keep: between two friends, nothing asked of the colony |

**Taken together, ST12 to ST17 put something before the colony about once in two days** where every one of them can happen (the sum of
their rates: 0.57 a day). Cassandra's whole pool of small events, for comparison, gives one about every 4.8 days. This is the
plainest measure found of "taking the reins".

## C. Mail nobody asked for

All of these draw on the home's one mail budget (`MailBudget`, the owner's card `rw-budget-rule` of 29 Dec 2026): the setting "How
busy the mail is" says how much, and what finds no room waits.

| ID | Place | What it times | How often |
| --- | --- | --- | --- |
| ST22 | `WorldPost.Hourly`, [`WorldPost.cs`](../../../src/PhobosRadio/Services/WorldPost.cs) lines 102 and 103; the kinds are in [`WorldLetters.cs`](../../../src/PhobosRadio/Services/WorldLetters.cs) | A town or a stranger writes: about twenty kinds, among them an ask for goods, an invitation to a feast, a quarrel to judge, somebody who asks to come and live here, a swindle | Two draws each hour: a town's letter every 6 days on average, a stranger's every 9 (a setting). Each kind has its own days between; what follows a letter comes days later |
| ST23 | `LetterPace.Due`, [`FriendlyTowns.cs`](../../../src/PhobosRadio/Services/FriendlyTowns.cs) lines 52 to 68; used by [`Notices.cs`](../../../src/PhobosRadio/Services/Notices.cs), [`Referrals.cs`](../../../src/PhobosRadio/Services/Referrals.cs) and [`WorkByPost.cs`](../../../src/PhobosRadio/Services/WorkByPost.cs) | A notice (somebody missing, something lost), a patient's readings sent for advice, work offered for the colony's vehicles | No sooner than 8, 12 and 10 days after the last; then a chance each day of 1 in 12, 1 in 20 and 1 in 15 |
| ST24 | `Apprentices.Daily`, [`Apprentices.cs`](../../../src/PhobosRadio/Services/Apprentices.cs) line 49 | A city offers to teach one of ours; a village asks to send a youngster | Each town that knows the colony: 1 in 40 a day, 60 days apart |
| ST25 | `SatellitePasses.Daily`, [`SatellitePasses.cs`](../../../src/PhobosRadio/Space/SatellitePasses.cs) line 50 | A town short of satellite time asks for a pass over it | One day in ten, while the colony has a silo |
| ST26 | `JointInitiative.Look`, [`JointInitiative.cs`](../../../src/PhobosRadio/Services/JointInitiative.cs) lines 95 to 104 | A town's researcher writes first, to ask for help or to be taught | A saved countdown: 12 to 24 days after the last |
| ST27 | `PeopleMet.Hourly`, [`PeopleMet.cs`](../../../src/PhobosRadio/Services/PeopleMet.cs) lines 104 and 136 | A guest tended, a prisoner let go or a trader dealt with writes | A countdown from the day they left: 15 to 55 days |
| ST28 | `PenPalWorker.Look`, [`PenPalWorker.cs`](../../../src/PhobosRadio/Services/PenPalWorker.cs) lines 187 and 195 | Somebody at home takes up a friendship by letter, now and then with a stranger | A chance each hour, by how many have room for a friend: one about every 20 days each |
| ST29 | `PaperPromises`, [`PaperPromises.cs`](../../../src/PhobosRadio/Services/PaperPromises.cs) lines 135 and 224 | Somebody writes for the last copy of a paper written with a town that has fallen | A saved countdown from the town's fall |

**Reason written:** the budget's rule says how much mail comes, and that a warning goes anyway. It does not say who decides when.
**Lean: keep all eight on the budget, and write that as the reason** (card `st-mail`). The game's Cassandra sends one small event
to a home about every 4.8 days (her Def's `Misc` part, read with `query-defs.py`), and every other mod's small events share that
pool. Thirty kinds of letter there would crowd it, or come too seldom to be a post. The owner's setting already paces them, and
nothing here is a threat. A false letter's ambush is left out below.

## D. Happenings on the air

| ID | Place | What it times | How often | Reason written | Lean |
| --- | --- | --- | --- | --- | --- |
| ST30 | `RareStations.Hourly`, [`RareStations.cs`](../../../src/PhobosRadio/Services/RareStations.cs) line 109 | A rare station comes on the air for a few hours | Every 15 days on average | No | Keep |
| ST31 | `RadioExpeditions.Hourly`, [`RadioExpeditions.cs`](../../../src/PhobosRadio/Services/RadioExpeditions.cs) line 91 | A DX expedition is announced, days ahead | The player's setting: one a year | The owner's cards of 1 Dec 2026: its rate is a setting | Keep |
| ST32 | `RadioContests.Hourly`, [`RadioContests.cs`](../../../src/PhobosRadio/Services/RadioContests.cs) line 95 | A radio contest is announced, days ahead | The player's setting: four a year | The same cards | Keep |

These are the world's own calendar, offered to the colony, not done to it. The player sets two of the three rates. Keeping them
needs only the reason written (card `st-kept`).

## Already the storyteller's, for contrast

Each is an ordinary incident or quest any storyteller may pick, which can fire only while its facts hold.

| What | Class | The facts that must hold |
| --- | --- | --- |
| A favour asked back after a Mayday | `IncidentWorker_PhobosFavourAsked` | A favour is owed to a town that stands and is friendly, and the home has somebody good enough |
| Enemies come for a downed aircraft | `IncidentWorker_PhobosSalvageParty` | The aircraft still stands away from home, within reach of enemies who heard its call |
| A coaster in trouble at sea | `IncidentWorker_PhobosCoasterInTrouble` | A coaster near home really is caught in a sea above her limit, and somebody can hear or see her |
| A persona core goes rogue | `IncidentWorker_PhobosRogueCore` | A core is fitted and the setting is on; its chance is the least restrained core's |
| A coastal friend's boat calls | `IncidentWorker_PhobosSeaCaller` | The home has a mooring post |
| A town's contract for the colony's vehicles | The quest `PhobosVehicleContract` | The game picks it among its quests; the player's setting scales its weight |

A faction's **plan of attack** also leaves the clock alone ("a plan never makes a raid"): the storyteller's own raid becomes the
ripe plan's. Every **raid warning** holds a raid the storyteller already sent.

## Left out, and why

- **Warnings.** A raid held back for its warning (radar, allies, word of mouth, a column on the road), rocks and flares seen
  coming, trade ships and traders that call ahead, frost. The storyteller chose the event; we only hold it for the time the warning needs.
- **Answers to the player's own act.** A dare to a hostile faction (a raid in 6 to 24 hours), military aid or a trader asked for,
  a dispatch ordered, a keepsake brought back, enemy air defences firing on a flight the player sent, insects woken by the
  colony's drill, a lonely call that somebody answers, a town that hears the colony's paper and asks to subscribe, the ambush
  at a false letter's meeting place (sprung when the caravan goes there).
- **Promises with a date.** Orders of goods and their late days, treaties' terms, a town's promise of silver, a feast's day,
  agreed regular calls, loans' due days, an aircraft bought, standing orders, the research net every seventh evening.
- **News of what already happened.** A client town's call for help after a strike or in hard times, a town that changed hands,
  a friend's death told by the next group, letters that wait until a fact comes true (they are drawn for nowhere), the last
  letter from a town that is gone.
- **What rides on the storyteller's own event.** A trader's wanted goods and hurt guard, pen friends and healers among
  visitors, what town a raid comes from and what it is after, which vehicles a raid or a road party brings.
- **Physics, wear and weather.** Every hit, miss, fire, leak, crack, fall and breakdown; a line brought down by wind or a
  fire in dry country; a satellite's or a mast's wear; the sea; the ionosphere; a pulse.
- **Colonists' own doings.** Radio chatter, breaks on the air, letters home from the road, the round letter.
- **Standing conditions.** Pirate and propaganda stations every evening, the regular flights and weekly ground runs of the
  towns: they have no moment anybody could choose.
- **Dev actions**, which fire things on the owner's click.

## What handing one over takes

The shape is the favour's (`MaydayFavours.cs`, the Def in `Mayday.xml`), and for a threat the salvage party's:

1. An `IncidentDef` with a worker of ours. Its `CanFireNowSub` is the test the place already makes before it acts (a town in
   reach, somebody able, a station that works).
2. The hourly roll or countdown goes. The dev action stays.
3. A rate the player sets (ST16) becomes `ChanceFactorNow`, as the rogue core's does.
4. **How often it then comes is the storyteller's, and will differ from today's figures**; another storyteller may send it more,
   less or never. With the game's own storytellers the six asks would very likely come less often than today's one in two days. That is
   the point of the rule, and the test rows of each place would say so.

**An agent's idea, not a design:** the six asks (ST12 to ST17) could be one incident, "somebody asks something of the colony", whose
worker picks among those that could ask now. Six small incidents would each compete with every mod's own; one keeps our share modest.

## The owner's answers (29 Dec 2026)

The owner answered all five cards on D'thorga Companion's Decisions page the same day. Each card is given as it was put: **the
chosen option first and marked**, then the others, so a later change of mind starts from the same list. The leans were the agent's.

**`st-asks`**: six asks by radio or runner come on rolls of our own (ST12 to ST17). Should the storyteller pick when they come?

| Option | What it meant |
| --- | --- |
| **All six now** (chosen; the agent's lean) | One slice. Each becomes an ordinary incident any storyteller may pick. The far calls' setting stays, as a share of the chance |
| The runner first | Only the runner's request (ST12); the owner plays with it, then says whether the other five follow |
| When next touched | As the rule stands: each changes when other work brings a session to it |
| Keep them as they are | They stay on their own rolls, with the owner's reason written into their records |

**`st-trouble`**: three threats come at times of our own with no say for the storyteller (ST1 to ST3). Hand them over now?

| Option | What it meant |
| --- | --- |
| **The three threats now** (chosen; the agent's lean) | ST1, ST2 and ST3 as one slice. ST9 and ST10 when next touched |
| All five now | The three threats, and ST9 and ST10 with them |
| When next touched | As the rule stands |
| Keep them as they are | They stay, with the owner's reason written into their records |

**`st-story-share`**: does a chance of ours that is scaled by the storyteller's share (ST4, ST5) still count as the storyteller's?

| Option | What it meant |
| --- | --- |
| **Yes, for what exists** (chosen; the agent's lean) | ST4 and ST5 stay as they are. A new design uses an ordinary incident, and the rules say so |
| Yes, for new designs too | Either form is the storyteller's; the rule of 29 Dec is reworded to allow the share |
| No, incidents only | ST4 and ST5 become ordinary incidents when next touched, and the rule of 5 Dec loses its second form |

**`st-mail`**: mail nobody asked for comes on draws of our own (ST22 to ST29). Keep it on its budget, or give the storyteller the post?

| Option | What it meant |
| --- | --- |
| **Keep, on the budget** (chosen; the agent's lean) | The budget and the player's setting pace the mail, and that is written as the reason |
| One incident: the post comes | The storyteller picks when an unasked letter comes; our code picks which. Mail would come far less often |
| Each kind its own incident | About thirty incidents, crowding every other mod's small events. Not recommended |

**`st-kept`**: eleven timers look right to keep, each with a reason (ST6 to ST8, ST11, ST18 to ST21, ST30 to ST32). Does the owner
agree, and are the reasons written down?

| Option | What it meant |
| --- | --- |
| **Keep, but look again at war and the odd signal** (chosen) | ST6 and ST7 are the two that bring danger. The agent designs how a storyteller could pick their day, and shows the owner before anything is built |
| Keep all, write the reasons (the agent's lean) | One commit of records only, each with a line saying why its time is ours |
| Leave the reasons until next touched | Nothing is written now |

**What was done with them, in the commit that wrote this section** (records only): the rule's wording for the share went into
[`src/AGENTS.md`](../../../src/AGENTS.md); the reasons are written [below](#the-reasons-written); the work that follows is listed in
`config/designs/st.json` ([the slices](#the-slices-that-follow)); and the five cards left `config/decisions.json`. **ST9 and ST10
change when next touched**, as the rule says, and have no slice.

## A correction, and the one card it leaves

**The card `st-trouble` told the owner that nothing written says why these three threats come at times of our own. That was wrong
for two of them.** It was found the same day, while the slices were checked against the other designs.

- **ST2 and ST3 are exceptions the owner had already made.** The faction attacks record
  ([`faction-attacks.md`](faction-attacks.md), "Earlier words this record faces squarely") lists them: "the dare, a prisoner
  calling home and mail read by enemies (each a forced raid set off by something the player did), the debt collectors' visit".
  Each has its setting, off at first. **What they share is that the player's own act sets each off**, which is one of the three
  reasons the rule of 29 Dec allows.
- **ST1 has the owner's card for the feature** (27 Nov 2026: a mast is lost to "raids and wear", its setting off at first), but
  nothing for its clock, and no act of the player's sets it off. For ST1 the card was right.
- The tables above are corrected. The dare was already under "Left out", as an answer to the player's own act.

So the owner's answer stood as given for ST1, and **for ST2 and ST3 it ends two exceptions the owner made earlier**. Those two are
a slice of their own, `st-s3`, and one more card asked the owner to confirm, with the correction in it. **The owner answered it
the same day** (29 Dec 2026, on the Decisions page):

**`st-own-act`**: mail read by enemies and a prisoner's call home are exceptions the owner made earlier. Hand them to the
storyteller anyway?

| Option | What it meant |
| --- | --- |
| **Hand both over, as I answered** (chosen; the agent's lean) | Nothing of ours forces a raid. The prisoner's call gives their faction a cause for a plan of attack, and the opened report becomes something they know; the storyteller's own raid or the game's own ambush then carries it. Both settings stay. It may come later than today, or not at all |
| Keep both as the exceptions they are | They stay answers to the player's own act, at their own times, with that reason written; the hours come from the road's length, not a roll |
| Hand over the prisoner's call only | The call becomes a cause for a plan of attack. Mail read by enemies stays an exception, with its reason written |

**So two of the exceptions the faction attacks record lists as the owner's own end when `st-s3` is built** (the owner, knowingly,
29 Dec 2026). The dare and the debt collectors' visit stay. The faction attacks kit already has a place for both that forces no
raid: a prisoner's call is a cause for a plan of attack, and opened mail is one of its ways of learning (FA22).

## The reasons, written

The rule asks that a thing which comes at a time of our own says why. For the timers kept, the reasons are written here, once
[A: in one place, not as a line in each of some fifteen records; each timer's own record is named in its row above].

| Timers | Why the time is ours and not the storyteller's | On whose word |
| --- | --- | --- |
| ST4, ST5: lines cut or tapped; hunters after a downed flight | The chance is multiplied by the storyteller's share and the storyteller is told when trouble came (`StoryMercy`), so one sort of trouble gives way to another. **This form is for what exists**; a new design uses an ordinary incident | The owner, 5 Dec 2026 ("Have them follow the storyteller"), and card `st-story-share` |
| ST6: whoever answers the odd signal | **Kept for now.** An answer to the player's own act: nobody comes unless the colony answers, once a game, with a warning first | The owner's answer of 4 Dec 2026; card `st-kept` asks for a second look (`st-s4`) |
| ST7: a faction declares war | **Kept for now.** A warning, then a date: the day comes from measured tension at a quadrum's turn, is told by radio a quadrum before, and the war itself adds no raid | The owner's card of 13 Dec 2026 ("told by radio first, never adding raids"); card `st-kept` asks for a second look (`st-s4`) |
| ST8: debt collectors | A promise with a date: the loan's due day, which the player agreed to. One of the exceptions the faction attacks record lists | The owner, as that record has it; card `st-kept` |
| ST11: crossfire between two other factions | It is never done to the colony: two others fight, and what reaches the colony (a boast, a plea, travellers) follows that fight by its own hours. **Its day is still a roll**; the owner chose that it should come from two sides' flights really meeting (faction attacks, card 6), which is not built | Card `st-kept` |
| ST18: a town complains of the colony's radar | An answer to the player's own act: it comes only while the colony's own radar is loud or leaks, for as long as it runs | Card `st-kept` |
| ST19: a whisper from a town that changed hands | News of what already happened, told for 90 days after the town fell. Nothing is asked | Card `st-kept` |
| ST20: a regular's call with an offer | It follows the colony's own orders: only while the colony stays that town's regular, once a quadrum | The owner's card of 8 Dec 2026; card `st-kept` |
| ST21: a radio friend calls, or sends a picture | Between two friends the colony made itself; nothing is asked of the colony | Card `st-kept` |
| ST22 to ST29: mail nobody asked for | **The mail's one budget paces it**: the player's setting "How busy the mail is" says how much comes, and what finds no room waits. A post is many small letters; one storyteller event every few days could not carry them, and none is a threat | The owner's card `rw-budget-rule` (29 Dec 2026) and card `st-mail` |
| ST30 to ST32: rare stations, DX expeditions, contests | The world's own calendar, offered to the colony, not done to it. The player sets the rate of two of the three | The owner's cards of 1 Dec 2026; card `st-kept` |

## The slices that follow

Listed in `config/designs/st.json`, which says what is built.

| Slice | What it builds | Rows | Stands |
| --- | --- | --- | --- |
| `st-s1` | The six asks become ordinary incidents any storyteller may pick, each firing only while its facts hold; their hourly rolls go, their dev actions stay; the far calls' setting becomes a share of the chance | ST12 to ST17 | **Built**, Radio 0.614.0 ([as built](#as-built-the-asks-st-s1-radio-06140)) |
| `st-s2` | A raid on a repeater mast or radar site becomes an ordinary incident, firing only while a mast stands within reach of a hostile town and its setting is on; each mast's own roll goes | ST1 | **Built**, Radio 0.615.0 ([as built](#as-built-the-raid-on-a-mast-st-s2-radio-06150)) |
| `st-s3` | Enemies who read the colony's mail, and a prisoner's people: no raid forced by us. The call is a cause for a plan of attack; the opened report is something they know, which the game's own ambush and the storyteller's own raid then carry | ST2, ST3 | **Built**, Radio 0.616.0 ([as built](#as-built-what-enemies-know-st-s3-radio-06160)) |
| `st-s4` | A design, shown to the owner before anything is built: how a storyteller could pick the day a faction declares war, and the day the odd signal's sender comes | ST6, ST7 | **Has its go**, for the design only (card `st-kept`) |
| `st-s5` | Building what `st-s4` shows | ST6, ST7 | A sketch, until the owner has seen the design |

**How often each then comes is the storyteller's.** With the game's own storytellers the six asks will very likely come less often
than today's one in two days. Each slice's test rows say so, and its changelog tells players.

## As built: the asks (st-s1, Radio 0.614.0)

Five, not six: **ST15 had already stopped rolling** (Radio 0.610.0, slice `si-s3`), so nothing of it was left. The other five are
ordinary small events for a home (`Misc`, in `Defs/Radio/Asks.xml`), with one worker base in `RadioAsks.cs`.

**The owner's card of 30 Dec 2026, asked in the session: how much of a storyteller's small events should the asks be?**

| Option | What it meant |
| --- | --- |
| **A fair share** (chosen; the agent's lean) | About one ask every 17 to 20 days, roughly one in four small events |
| A larger share | About one every 11 to 12 days, four in ten |
| A small share | About one every 29 to 35 days |

Measured on the owner's own game (Cassandra: a small event about every 4.8 days; some 20 to 25 of the pool's weight usable at a
time), a fair share is a weight of 8 in all. **Shared out by the agent as the old rolls stood to each other**:

| Ask | Chance | Days before it can come again |
| --- | --- | --- |
| A message to pass on (ST14) | 2.4 | 3 |
| A far faction calls (ST16) | 2, times the setting's share | 1, so never two in a day |
| A runner (ST12) | 1.4 | 3 |
| A neighbour asks by radio (ST13) | 1.4 | 3 |
| Telescope time (ST17) | 0.8 | 5, the quiet days it had |

What differs from before, all the agent's choices:

- **A call nobody hears is still the event.** It is missed and logged, and a neighbour still tries once more three hours later.
- **Only homes are asked.** A storyteller's small events go to homes, so a camp with a radio is no longer called.
- **A home in orbit is asked by radio** as before; a runner walks, and does not come there.
- **"Far factions call you" keeps its saved values** (0, 5, 10, 20). They now mean never, twice as likely, as likely as the Def says, half as likely.
- The archived records of these features are left as they were written, by the archive's rule; this section is where the change is told.

## As built: the raid on a mast (st-s2, Radio 0.615.0)

An ordinary **small threat** for a home (`ThreatSmall`, in `Defs/Radio/MastRaids.xml`; the worker in `MastRaids.cs`). It can be picked only
while the setting is on and a mast or radar site worth raiding stands within 12 tiles of a hostile town. All of this is the agent's,
for the owner to revise:

- **It takes the place of another small threat**, and never adds one: a raid on a mast is one the home is spared.
- **Chance 3** for one mast right beside a hostile town. Farther off it falls by the curve the old clock had: a third at about five
  tiles, a sixth at twelve. Several masts add up, to twice the chance at most. At least 10 days lie between two.
- **Which mast** is drawn by the same shares, so the nearest to their lands goes first most often.
- **How often that is, reckoned from Cassandra's Def and the pool on the owner's list:** one mast beside a hostile town about every 55 to
  60 days (it was 20), at six tiles about every 150 (it was 70). Another storyteller will differ.
- **What a raid does is unchanged**: a mast is gone with its generators, a site keeps its foundations. Whether a far site should only be
  put out of action is FA41's question, in the faction attacks record.
- **Wear stays ours**: it is wear, not somebody's act.

## As built: what enemies know (st-s3, Radio 0.616.0)

Nothing of ours forces a raid or an ambush for these two any more. Both settings stay, and stay off at first.

**The owner's card of 30 Dec 2026, asked in the session: a caravan's report was read. How does the ambush come?**

| Option | What it meant |
| --- | --- |
| **Its own ambush, the storyteller picks** (chosen; the agent's lean) | An ordinary ambush event of ours, in the shape of the salvage party's (AM4): it can fire only while the report is fresh and the caravan is where it said |
| Only the game's own ambush | Nothing new: when the game's ambush happens to come from the faction that read it, its letter says so. It would hardly ever be seen |
| Both | The two together |

| What was | What it is now (the agent's choices, for the owner to revise) |
| --- | --- |
| **A report read on the road** brought a forced ambush 3 to 10 hours later | `PhobosRadio_ReadMailAmbush`. It can be picked from 3 to 22 hours after the report, while the caravan is within 10 tiles of where it wrote from or farther on the way it said. In each sort of country it comes twenty times as readily as the game's own ambush: about even odds for a report read in temperate country, less for a small, quiet caravan. How strong is the storyteller's. Still 8 days between two |
| **A report read from a home** brought a forced raid of three quarters' strength, 1 to 3 days later, on a roll by how few live there | A fact in the knowledge kit, `PhobosRadio_WayReadInMail`, for 20 days: how many live there, and whether anything was wrong. When the storyteller sends that faction against that home, the raid's letter says how they knew, once. For people who live by raiding it is also a cause (`PhobosRadio_ReasonReadMail`) where eight or fewer live, or something is wrong |
| **A prisoner's call** queued a raid of their faction, at least 6 hours later | A fact, `PhobosRadio_WayPrisonerCalled`, which holds while they are a prisoner, and a cause for that faction (`PhobosRadio_ReasonPrisoner`, and its twin for people who live by raiding). A cause can be behind a raid or a plan of attack; nothing says one will come |

- **People with goodwill hold only the colony's deeds as causes** (faction attacks, card 3), so a home read of is no cause to them. Their raid's letter still says how they knew.
- **Holding one of theirs is a deed, so the call is a cause for everybody.** Strength 2, as a wrong done is.
- **The warning gives no hours now**, because nobody knows them. It says that they know, and for how long it stands.
- **Who reads is unchanged**: still a chance for each hop (`MailEyesRule.ReadChance`), until SI48 puts real listeners there.
- **A false letter's ambush stays ours** (`MailEyes.Strike`): the trap is at the place and on the day its letter named, and the colony chose to go.
- **A save part-way through:** a road report already read stands until it is stale; one about a home becomes a fact at the next hour; a raid already queued for a prisoner still comes.

## Checked against the other designs

Read on 29 Dec 2026: every list in `config/designs/` for the files these slices change, the handoffs saved on K:, the queue of
handoffs (none waiting), and the records below.

| Design | How it meets these slices | What changes there |
| --- | --- | --- |
| Faction attacks ([`faction-attacks.md`](faction-attacks.md), list `fa`) | It lists ST2, ST3 and ST8 among the owner's exceptions. FA111 counts six raids our code forces (opened mail, a dare, a prisoner's call, a crash site, a rogue core, an odd signal). Its card 6 has the owner replacing the rolls in `MailEyes` and `SkyCrossfire` with honest data. FA41 would have a far site "only disabled", where ST1's raid takes the mast | **A line added there**, pointing here. `st-s3` reads FA22 (ways of learning), FA40 (the game's own ambush gains a sender and a cause) and `AttackReasons` before it plans, and ends two of FA111's six. `st-s2` keeps the mast's loss as it is: FA41 is `fa-s7`'s, a sketch, and that question stays there |
| Airmanship (list `am`) | `am-s6`, built, reuses the runner's request whole for the favour owed (`RadioRunners.AcceptOwed`), in the same file as ST12 | Nothing: `st-s1` changes when a runner comes, never the letter or the owed form. The favour's own incident is the shape to copy |
| Research, letters and payback (list `rw`) | The mail's budget is its `rw-s1`. `rw-s6` is written and parked on K:; its landing script changes none of these slices' files, and puts its card before the first card in `config/decisions.json` | Nothing. The six asks do not draw on the mail's budget today (none calls `MailBudget`), and `st-s1` leaves that as it is |
| Signals intelligence ([`signals-intelligence.md`](../signals-and-defence/signals-intelligence.md), list `si`) | SI48 replaces the roll in `MailEyes` with listeners that are things in the world | Nothing now. `st-s3` changes what follows a read, not who reads; whichever is built second reads the other first |
| The F-35B's sensors (list `f35`), framework homes (list `fh`), world lines (list `wl`) | Their slices name the whole of `src/PhobosRadio/Services/` or `src/PhobosRadio/`. Those built are done; `fh` moves files | Nothing. New code goes in Signals and Society, the mod it is for |
| Life on the air ([`radio-life-on-the-air.md`](../archive/radio-life-on-the-air.md)) | The record of ST13, ST14, ST15 and ST3. ST13's rate was the owner's card ("Goodwill, now and then"); the regional net's 8 days is an agent's figure | `st-s1` and `st-s3` reword its "When" lines in their own commits. **The owner's "now and then" for ST13 gives way to the storyteller's pace**: named here because it is an earlier choice of theirs |
| Relay masts ([`radio-advice-and-relays.md`](../radio/radio-advice-and-relays.md)) | The record of ST1: the owner's "raids and wear", the 20 and 120 days as agent's figures | `st-s2` rewords its "Masts that are lost" line. Wear stays ours: it is wear |
| Client states, wars and diplomacy ([`client-states-wars-diplomacy.md`](client-states-wars-diplomacy.md)) | The record of ST7, with the owner's card of 13 Dec 2026 | `st-s4` reads it, and `scripts/war-replay.py tension`, before it proposes anything; it changes no rule there until the owner has seen the design |

**Test rows a build will touch** (found by their words in the test list; each build confirms with `scripts/test-pass.py`):
the runner 836, 1570 and 2797; a neighbour's call 661, 805, 1097 and 1458; the regional net 915; the region overheard 937;
telescope time 1475; masts raided 676 and 1547; guests and prisoners 917. A row that waits "about a fortnight" for a roll is
reworded by the slice that removes the roll.

**Settings.** This record changes none. `st-s1` changes what one setting means (the far calls' rate becomes a share of a chance),
and each build reports its settings as the rule asks.

## Thought through ahead

- **A storyteller that never sends small events.** A player's storyteller may come from any mod. Under one that picks few or no
  events of the `Misc` kind, the asks would hardly come. That is the storyteller's right under the rule; each build says so in
  its guide chapter, and the dev actions stay.
- **A save part-way through a countdown.** ST2 and ST3 keep saved countdowns and a queued raid. `st-s3` says what becomes of one
  already running when the mod updates: it runs out as it was, or is dropped with a line in the log. Never a raid nobody can explain.
- **Speed.** The storyteller asks an incident whether it can fire far less often than our hourly rolls run, so removing six
  rolls is a small saving. Each `CanFireNowSub` still reads kept lists and never searches the world (the radio's rules).
- **Crowding.** Six new small incidents share the storyteller's pool with every other mod's. One incident for all six asks
  (the agent's idea above) is the fall-back if play shows them crowding; the owner chose six, so six are built first.
- **Other games.** The rule is about RimWorld's storyteller. A game with no such thing needs nothing from this record.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (29 Dec 2026):** a list of what exists today, ST1 to ST32, and the owner's six answers on it the same day
([the answers](#the-owners-answers-29-dec-2026)). **No code is changed and nothing is built.** What follows is in the list
`config/designs/st.json`: `st-s1` (the six asks), `st-s2` (the mast raid), `st-s3` (mail read by enemies, a prisoner's people) and
`st-s4` (a design for war and the odd signal) each have their go. No card waits.

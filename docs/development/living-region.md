# A living region (4 Dec 2026)

**Status (4 Dec 2026):** design only. **Nothing is built.** Each slice waits for the owner's word. The owner wants this feel "eventually ... and soon".

**Where it came from:** while [the radio station](radio-broadcast-station.md) was being planned, the owner wrote: "I do wish to eventually setup something that works more in-tune with the games' own storytellers, so some towns might end up with VHF and UHF transceivers of their own but not HF, and other towns could have a totally
different mix to that. Also, depending on what RADAR you have setup, you might start to notice some local aircraft traffic in your region, for example, or even crossfire of missiles between one faction who is enemies with another. That's the sort of feel I wish to eventually go with, and soon." And then: "I think once again, we are
approaching completely new territory." [O]

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in the game's code, our code, the Defs or another mod's code; **[sum]** worked out by hand from our own rules. No outside source is cited here: the real-world figures are in the records linked.

## Read this first

- **The idea in one line** [A]: **you know the world only through what you have built to hear and see it.** A war is tracks crossing on your scope, then a town you used to talk to that does not answer.
- **Each town would have radios of its own mix** [O]. Today every town of one kind has the same.
- **The radar is ready for other factions' aircraft.** The sky is empty because nobody sends any.
- **Missiles between factions are there with the ballistic missile mod, but only in a nuclear war at its default settings**, which are the owner's today. So a small, ordinary crossfire would be new.
- **Your storyteller sets the pace** [O]. Nothing here is a second storyteller.
- **One thing starts switched off** [A]: towns that are lost for good in other factions' wars.
- **A gotcha of our two scales**: in tiles, an air band radio hears aircraft **thirty times farther** than a radar sees them. [LR8](#b-traffic-in-the-air) says what to do about it.

## What exists today

| What | Where it stands | What it means here |
| --- | --- | --- |
| One kit for each kind of faction: none up to medieval; an industrial one; a spacer one; the Empire's. The oldest town has a stronger set [C] | `SettlementRadioKitDef`, `SettlementKits.xml`, [RN32](radio-life-on-the-air.md#rn32-each-settlements-own-kit-built-radio-0770) | The place to change |
| One service answers for every town [C] | `SettlementRadios` | Those who ask for a **town's** set follow by themselves. Those who ask whether a **faction** has radio need a look each: [the list](#who-asks-the-faction-and-not-the-town) |
| The radar takes targets from any source that registers: any faction's aircraft in flight, missiles, Combat Extended's shells [C] | `IRadarTargetSource`, `RadarPicture.cs` | A flight of ours is one more source. The scope, the world map's marks, friend or foe, and passive radar all follow |
| Another faction's aircraft in flight, as Vehicle Framework makes one, is never updated [C: noted in our `AircraftRelay`] | Vehicle Framework | So traffic should not be real aircraft on the world map. A light track is better, and cheaper |
| The game has incidents aimed at **the whole world** as well as at a colony [C] | `IncidentTargetTagDef` "World" | Any storyteller can pick ours at its own pace, mods' storytellers included |
| The game keeps how hard your people have had it lately [C] | `StoryWatcher_Adaptation`, which every storyteller reads for the size of raids | The region can read the same figure, and be kind after a disaster |
| Held raids, warnings by allies and by radar [C] | `RadioNews`, `RadarWarning`, one hook on `Storyteller.TryFire` | Untouched. The region's events are not raids |

### The two mods that run wars already [C]

**InterRim Ballistic Missile**, read in its 1.6 build of 18 Oct 2026:

- **Strategic strikes pick any faction with the means, and a town of one of *its* enemies**, the player's or not. The town is destroyed, and a letter says who did it.
- **At the mod's defaults these happen only in its nuclear war** (`strategicMissilesOnlyInNuclearWar` is on). The owner plays with every setting of it at its default (read 4 Dec 2026).
- **It keeps its own time**, not the storyteller's: it looks once a day in peace and every hour in war, after 60 days, and only for a rich colony.
- **Our radar already takes in every other faction's missile**, and tells that mod what it sees, so its own "missile passing by" alert should work from our radar too. Not seen in game.

**RimPacts** keeps a list of which factions are at war with which, and lets them take towns from each other. Crossfire can follow its real wars. Without it, the game's own "hostile to each other" decides.

## The rows

### A. Each town its own mix

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| LR1 | **A town's kit is put together from parts** [O]: VHF, UHF, HF, air band, marine, satellite, a fast modem, listening only, or nothing. Its faction's level sets the odds; the coast, hills, distance from neighbours and its ideoligion lean on them [A]. **The same town gives the same answer in the same save.** A faction's kit named in XML still wins | **Lets** towns differ: the valley that only has VHF, the mountain town that lives by HF. **Stops** one HF station from reaching everybody. **Changes** what you build, and why. **Noticed by** every radio feature we have | Worked out once for each town, and kept. Not saved, but for what changed (LR3) | Low. A setting for how mixed: all alike as today, some, or very [A] |
| LR2 | **You find out by listening.** A town's card fills in: "heard on VHF; never on HF; somebody there has a marine set". Friends and traders tell you too | **Lets** a watch at the radio discover something. **Stops** the player from reading the answer off a list. **Changes** the first season. **Noticed by** the operator | A few marks for each town, saved | None. An "all known" setting for those who do not care for it |
| LR3 | **It changes, as a story** [A]. A storm takes a mast. A town buys an HF set after a trader came by. A raid silences one, and weeks later a weak signal is back | **Lets** the world have a history. **Changes** which friends you can reach. **Noticed by** your net: "nothing from Tarn Hollow since Friday" | One draw a day over all towns | Low: warned, and slow. [A choice](#the-choices) |
| LR4 | **Sell, give or mend a town's radio.** Bring a set by caravan, or talk their own hands through it by radio | **Lets** you build the network you want, town by town. **Changes** what a relay or an HF set is worth in trade. **Noticed by** that town, for good | A trade or a job at the town, with what we have for [help by radio](radio-help-and-favours.md) | None |
| LR5 | **What is in use is never cut** [A]. In a save that has friends, regular calls, mail or research partners, a town keeps every band it is being reached on. Its mix is drawn around that | **Stops** an update from taking a friend away | A look at the saved links, once | None. **This is a condition, not an option** |

#### Who asks the faction, and not the town

These ask `HasRadio(faction)` today [C], and each needs a look when towns differ within one faction:

| File | What it asks for | What would be right [A] |
| --- | --- | --- |
| `FactionDoctors`, `RadioParley`, `HfOutlook` | Whether to offer a call at all | "Any town of theirs has a set that could reach" |
| `RadioPropaganda`, `RadioContests`, `RadioBeacons`, `PassiveRadar` | Which towns send | The town's own set. A listening-only town sends nothing |
| `JointAsks`, `JointJourneys` | Whether a partner can be written to | The partner's own town |
| `WordOfMouth`, `RadioWorld` | Whether news comes by radio or by foot | The town's own. More towns then live by word of mouth, which is a good thing |
| `RadioNetwork`, `RadioGuests`, `ConvoyReachSource` | Raiders' and travellers' field sets | The faction's level, as now: people on the move carry their own |

### B. Traffic in the air

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| LR6 | **Flights with a reason** [O, "local aircraft traffic"]: a trader's shuttle between friends, a patrol along a border, a doctor's flight, a survey, a lost pilot who asks the way [A]. A faction flies by its level; with Vehicle Framework, the names are of aircraft in your game | **Lets** the radar have something to show on a quiet day. **Stops** every blip from being a threat. **Changes** the watch: telling them apart is now a skill. **Noticed by** the radar crew, passive radar, and the other end's town | A start, an end, a height and a time. Its place is worked out only when something looks. At most about a dozen at once [A] | Low. A setting for how many: none, few, some, many |
| LR7 | **What you have set up decides what you see** [O]. The table below | **Changes** what a better radar is for, beyond raids | The radar's sum, as for any target [C] | None |
| LR8 | **Hearing them.** An air band set picks up pilots and the tower they speak to. At 1 km a tile that would be a whole continent [sum], so **what is listened to is only what passes within the region**, about 40 tiles [A] | **Lets** a colony without a radar know the sky a little. **Noticed by** the operator, and [word on the net](radio-life-on-the-air.md) | One line in the log for a flight heard | None |
| LR9 | **Habits are news.** You come to know the Thursday shuttle. **One Thursday it does not come** | **Lets** an absence be an event. **Changes** what "quiet" means. **Noticed by** whoever kept the log | Routes last some weeks, so they can be missed | None |
| LR10 | **A flight in trouble.** An engine fails over the hills, in your reach: a distress call, a place, and people who will die there or owe you their lives | **Lets** your own aircraft and medics be the ones who come. **Noticed by** that faction, warmly | The game's own crash sites and rescues | Moderate to those you send; nothing if you stay at home |

**How far a flight or a missile can be seen at all [sum]:** the radio horizon over smooth ground, from a 30 m mast. A radar's own strength and the hills between cut this down further. One tile is 30 km to a radar.

| What | Height | Horizon | In a radar's tiles |
| --- | --- | --- | --- |
| A low flyer | 300 m | 94 km | 3 |
| A helicopter between towns | 1,500 m | 182 km | 6 |
| A high transport | 10,000 m | 435 km | 14 |
| A ballistic missile at its height | 50,000 m, as our missile contacts are taken to fly [C] | 944 km | 31 |

So **traffic has to pass near you to be seen**. Flights are drawn for the region round your colonies and not for the planet.

### C. Crossfire

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| LR11 | **Missiles and air strikes between enemies** [O]. You see the tracks: one goes up, one comes to meet it, one of them is gone | **Lets** a war nearby be watched. **Stops** peace on your map from meaning peace. **Changes** where you send a caravan this week. **Noticed by** the radar crew; everyone, if it is close enough to hear | Two or three light tracks for some minutes of play | Low to you. A setting, on |
| LR12 | **Whose missiles they are.** With the missile mod, its own, when it fires them. Besides, small exchanges of **our own light tracks**, which never destroy a town and which only radar and radio notice [A] | **Stops** two wars being run side by side | A tie-in that reads, and one source of ours | [A choice](#the-choices) |
| LR13 | **Then the radio tells you what it meant.** A town goes silent. A plea for medicine. People on the road. A boast from the other side. Nobody tells you everything, and two of them do not agree | **Lets** the player piece it together. **Changes** goodwill on both sides by whom you help. **Noticed by** friends in both places | Letters and calls, with what we have | None |
| LR14 | **A fate for towns.** Hurt, silent, mending; **and lost, if you allow it** | **Lets** your help matter. **Changes** the map over years. **Noticed by** everybody who traded there | A small state for each town hurt | **High** when towns can be lost: friends, traders and partners go with them. **Its own setting, and it starts off**: then strikes hurt a town and never end it. Other mods' rules for their own strikes stay theirs |
| LR15 | **Something falls near you**, rarely: a stage, a wreck, a dud. Salvage, and somebody who wants it back | **Lets** a far war leave a thing in your field. **Noticed by** the owner of the missile | The game's own falling wrecks | Moderate. Never on a building of yours [A]. A setting, on |

### D. In tune with the storyteller

| Row | What | Lets, stops, changes; who notices | Cost |
| --- | --- | --- | --- |
| LR16 | **Background life** runs by itself: flights, chatter, a mast mended. It threatens nobody, so it needs nobody's leave | **Lets** a quiet day be alive | One draw an hour |
| LR17 | **Beats are incidents, aimed at the world** [O, "in-tune with the games' own storytellers"]: a war opens, a strike, a town falls silent, a truce. **The storyteller you chose picks them, when it likes.** Cassandra's come in cycles, Phoebe's far apart, Randy's as they come. Other mods' storytellers use the same parts | **Changes** the region by whom you play with. **Noticed by** the storyteller, which counts it as something that happened | Nothing between. An incident Def for each |
| LR18 | **It knows how your people are.** After a disaster of your own the region goes quiet, or somebody who heard calls to ask [A] | **Stops** it from piling on. **Noticed by** you, when a stranger's voice asks if you are still there | Reads the game's own figure |
| LR19 | **Each beat leads somewhere.** Tension, then flights stop, then a strike, then people on the road, then a truce, over weeks. You can step in at each | **Lets** a story have a middle. **Changes** when it is worth turning the radio on | One small state a war |

**How the parts meet:**

```mermaid
flowchart LR
    S[The storyteller you chose] -->|picks a beat| W[What is going on between factions]
    H[How your people have had it] --> S
    R[RimPacts' wars, or who is hostile to whom] --> W
    W --> F[Flights, and flights that stop]
    W --> M[Missiles between enemies]
    W --> T[Towns: radios, silence, mending]
    F --> D[Your radar, as good as you built it]
    M --> D
    F --> A[Your air band]
    T --> N[Your net, mail and friends]
    D --> Y[What you know]
    A --> Y
    N --> Y
    Y -->|your news| B[Your own station]
    B -->|warns, warms, gives away| T
```

### E. With your own station

| Row | What |
| --- | --- |
| LR20 | **Your news has something to say.** What was seen and heard this week is read out, and an audience grows when people need to know |
| LR21 | **Music crosses front lines.** A town at war with your friends has fans of yours too |
| LR22 | **Your weather and warnings help whoever flies or walks here**, and some of them say thank you |
| LR23 | **Who hears you, and who can ring in, is LR1's answer.** A town with VHF and no HF is a neighbour's voice. A far town with only HF hears your shortwave, and answers on it. One with only receivers writes |

### F. "What if" rows, marked speculative [A]

| Row | What |
| --- | --- |
| LR24 | **A track that is nobody's.** It answers no call, follows no route, and turns where nothing turns. The log of the colony before yours has it too |
| LR25 | **They see you as well.** Towns with radar know your flights, ask about them, and remember an answer |
| LR26 | **A corridor.** You are asked to let one side's flights pass over, and the other side hears that you said yes |
| LR27 | **You are the only one both sides can hear.** A truce made over your radio desk |

## Rules it must keep

- **Cheap.** The radio's first rule is performance. A flight or a missile of ours is a start, an end and two times, and nothing moves it. Counts have a limit. Nothing is worked out while no radar, radio or window asks.
- **Honest.** What the radar shows is there, by the same sums as a raid. Nothing is drawn for looks.
- **No second war.** Where RimPacts or the missile mod does a thing, we show it and report it, and do not run ours beside it.
- **Nothing needed.** It works with the game alone. Each mod is a tie-in.
- **The player's links are safe** (LR5).

## The choices

These stand on D'thorga Companion's **Decisions** page (`config/decisions.json`), with the station's own four.

| | Question | The options | The agent's lean |
| --- | --- | --- | --- |
| 1 | Do towns' radios change as the years go by? | Yes, as events · Only by what you sell, give or mend · No, fixed for the game | **Yes, as events**, slowly and with word of it |
| 2 | Whose missiles are the crossfire? | Both: the missile mod's, and light ones of ours · Only with that mod · Only ours | **Both**, and never both for the same war |
| 3 | Can towns be lost for good? | A setting that starts off · A setting that starts on · Never | **A setting that starts off**, by the shared rule for high risks |

## An order of slices

| Slice | Rows | What it gives |
| --- | --- | --- |
| 1. **Each town its own mix** | LR1, LR2, LR5, and the list of who asks the faction | Towns that differ, found out by listening. **Before the station's [fourth slice](radio-broadcast-station.md#an-order-of-slices)**, which needs it |
| 2. **Traffic in the air** | LR6 to LR9, LR16 | Something on the scope, and on the air band |
| 3. **Crossfire** | LR11 to LR13 | Wars seen and heard |
| 4. **The storyteller's beats** | LR17 to LR19, LR3, LR4 | The whole thing in step with the story you chose |
| 5. **What comes of it** | LR10, LR14, LR15, LR20 to LR23 | Rescues, fates, wrecks, and your own news |
| On their own word | LR24 to LR27 | The speculative ones |

**A candid word:** slice 2 alone is pretty and thin. Blips with no story behind them would be ignored after a week. It should be tested together with slice 3, or at least with LR9's missing shuttle.

## Cost

| Part | When it costs | What |
| --- | --- | --- |
| A town's mix | Once each, when first asked | A seeded draw. How many towns the owner's world has was not counted; one faction of it has had over 80 |
| Flights | Each radar look (every 30 ticks, only while a radar or the world map looks [C]) | One place worked out for each flight in the list, a dozen at most |
| Background life | Once an hour | One draw |
| A beat | When the storyteller picks it | One look over the factions |
| Towns' states | Once a day | Only towns that are hurt |

It is to be measured with `scripts/perf.py` before it is called cheap, and that asks the owner first.

## Where code would go

- **In the Radio Framework**: the mix (beside `SettlementRadios`, whose questions stay), and the flights as one more `IRadarTargetSource`.
- **In the Framework's core**: what is going on between factions, and the beats as incidents, since nothing in them is about radio. A world component that other mods of ours can read.
- **In tie-ins**: RimPacts' wars, and the missile mod's strikes. Both read only.
- **Pictures**: none needed for slices 1 to 3. Contacts are drawn in code already.

## Limits and unknowns

- **Every figure is the agent's** and stands for revising in play.
- **The missile mod was read in its 1.6 build** of October. The owner plays 1.7, where it runs without declaring it. Read it again before a tie-in.
- **RimPacts changes often.** Its list of wars is public in its code today, which is not a promise.
- **A world that is too busy is worse than an empty one.** How many flights and beats feel right can only be found in play.
- **What counts as a region** (about 40 tiles round each colony) is a guess, made for the station's reach and the radar's.
- **No mod was found that shows a world by what you built to see it.** That was not searched for properly, so it is an impression and not a finding.

## Links with other records

- **[The radio station](radio-broadcast-station.md)**: what towns hear, and who rings in.
- **[Life on the air](radio-life-on-the-air.md#rn32-each-settlements-own-kit-built-radio-0770)** (RN32): towns' kits as they are.
- **[Radar and air defence](radar-and-air-defence.md#part-2-what-a-radar-tells-the-colony)** (RD8, RD9): contacts, and friend or foe. Our own air defence, when it comes, must not shoot down the Thursday shuttle.
- **[Radio advice and relays](radio-advice-and-relays.md#relays)**: with a mix in every town, a relay that changes bands is worth more, and a town out of reach on one band is in reach on another. It needs nothing new of them.
- **[HF across the planet](radio-hf-planet.md)**: main stations keep their strong HF set, so every faction with HF keeps a voice far away.
- **[Electronic warfare](electronic-warfare.md)**, **[striking another map](cross-map-strikes.md)** and **[working boats](working-boats.md)**: jamming, strikes and ships of other factions are the same world.

## Who chose what

- **[O]** Being in tune with the storytellers; towns with mixes of their own; local aircraft traffic by the radar you have; missiles between enemies; the feel, and that it is wanted soon.
- **[A]** A record of its own; every row's shape, figure and default; finding out by listening; what is in use never being cut; light tracks; beats as world incidents; the speculative rows; the order; the three questions and their leans.

## Commands to run again

```text
python scripts/query-code.py show Storyteller.MakeIncidentsForInterval --in full
python scripts/query-code.py outline StoryWatcher_Adaptation --in full
python scripts/query-defs.py show IRBM_AIFactionStrategicMissileStrike
python scripts/mod-settings.py --mod "*irbm*"
grep -rn "SettlementRadios\." src --include=*.cs
```

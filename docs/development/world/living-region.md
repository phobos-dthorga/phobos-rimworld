# A living region (4 Dec 2026)

**Status (30 Dec 2026):** about half built. **Built:** towns' radios, the air, crossfire, ground and sea traffic, cargo, forecasts
at sea and weather radar (LR1 to LR9, LR11 to LR13, LR16, LR28 to LR53, LR66). **Not built:** the storyteller's beats (LR10, LR14,
LR15, LR17 to LR19), your own station (LR20 to LR23), LR24 to LR27, distress and logs (LR54 to LR56), sea raiders (LR57 to LR65).
**Waits on:** the owner's go for each slice.

**Out of date below** (found by reading, 30 Dec 2026; mend each when you next work here, then take its line out):

- "Not even a nuclear strike" ever wipes a town off the map (LR14): since Framework 0.765.0 that is the player's setting, "What
  our nuclear warhead does to a town you cannot see", with heavy losses, the town standing, by default.

**Where it came from:** while [the radio station](../radio/radio-broadcast-station.md) was being planned, the owner wrote: "I do wish to eventually setup something that works more in-tune with the games' own storytellers, so some towns might end up with VHF and UHF transceivers of their own but not HF, and other towns could have a totally
different mix to that. Also, depending on what RADAR you have setup, you might start to notice some local aircraft traffic in your region, for example, or even crossfire of missiles between one faction who is enemies with another. That's the sort of feel I wish to eventually go with, and soon." And then: "I think once again, we are
approaching completely new territory." [O]

**What its parties would carry**, and which trip sets out, is designed in [world industry](world-industry.md) (17 Dec 2026, IN16 to IN23).

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in the game's code, our code, the Defs or another mod's code; **[sum]** worked out by hand from our own rules. No outside source is cited here: the real-world figures are in the records linked.

## Read this first

- **The idea in one line** [A]: **you know the world only through what you have built to hear and see it.** A war is tracks crossing on your scope, then a town you used to talk to that does not answer.
- **Each town has radios of its own mix** [O], since Radio Framework 0.199.0, **and a past that explains them**, since 0.201.0. **They change**, by themselves and by what you do, since 0.208.0.
- **Towns have a kind and a size already, in the owner's game** [O, C]: "metropolis", "large town", "modern village", "vicus". All of them come from one mod, Custom Base Framework. We read it where it is installed, and have sizes of our own where it is not.
- **Towns change hands by default where a mod does that** [O], and keep their radio, their voices and your fans. **Nothing of ours ever wipes a town off the map, not even a nuclear strike** [O]: it would cheat the player.
- **A nuked town stays, too** [O, seen in play]: it usually passes to the owner's side or an ally's, with the ground polluted and radioactive. [Why, in the code](#what-becomes-of-a-beaten-or-a-nuked-town).
- **Other factions fly**, since Radio Framework 0.213.0, and [the radar remembers what it saw](../archive/history-views.md).
- **Missiles between factions are there with the ballistic missile mod, but only in a nuclear war at its default settings**, which are the owner's today. So our small, ordinary crossfire (0.213.0) was new.
- **Your storyteller sets the pace** [O]. Nothing here is a second storyteller.
- **A gotcha of our two scales**: in tiles, an air band radio hears aircraft **thirty times farther** than a radar sees them. [LR8](#b-traffic-in-the-air) says what to do about it.

## What exists today

| What | Where it stands | What it means here |
| --- | --- | --- |
| One kit for each kind of faction: none up to medieval; an industrial one; a spacer one; the Empire's. The oldest town has a stronger set [C] | `SettlementRadioKitDef`, `SettlementKits.xml`, [RN32](../archive/radio-life-on-the-air.md#rn32-each-settlements-own-kit-built-radio-0770) | The place to change |
| One service answers for every town [C] | `SettlementRadios` | Those who ask for a **town's** set follow by themselves. Those who ask whether a **faction** has radio need a look each: [the list](#who-asks-the-faction-and-not-the-town) |
| The radar takes targets from any source that registers: any faction's aircraft in flight, missiles, Combat Extended's shells [C] | `IRadarTargetSource`, `RadarPicture.cs` | A flight of ours is one more source. The scope, the world map's marks, friend or foe, and passive radar all follow |
| Another faction's aircraft in flight, as Vehicle Framework makes one, is never updated [C: noted in our `AircraftRelay`] | Vehicle Framework | So traffic should not be real aircraft on the world map. A light track is better, and cheaper |
| The game has incidents aimed at **the whole world** as well as at a colony [C] | `IncidentTargetTagDef` "World" | Any storyteller can pick ours at its own pace, mods' storytellers included |
| The game keeps how hard your people have had it lately [C] | `StoryWatcher_Adaptation`, which every storyteller reads for the size of raids | The region can read the same figure, and be kind after a disaster |
| Held raids, warnings by allies and by radar [C] | `RadioNews`, `RadarWarning`, one hook on `Storyteller.TryFire` | Untouched. The region's events are not raids |

### The two mods that run wars already [C]

**InterRim Ballistic Missile**, read in its 1.6 build of 18 Oct 2026:

- **Strategic strikes pick any faction with the means, and a town of one of *its* enemies**, the player's or not, and a letter says who did it. What becomes of the town is [below](#what-becomes-of-a-beaten-or-a-nuked-town).
- **At the mod's defaults these happen only in its nuclear war** (`strategicMissilesOnlyInNuclearWar` is on). The owner plays with every setting of it at its default (read 4 Dec 2026).
- **It keeps its own time**, not the storyteller's: it looks once a day in peace and every hour in war, after 60 days, and only for a rich colony.
- **Our radar already takes in every other faction's missile**, and tells that mod what it sees, so its own "missile passing by" alert should work from our radar too. Not seen in game.

**RimPacts**, read in its build of 16 Nov 2026, keeps a list of which factions are at war with which. Crossfire can follow its real wars. Without it, the game's own "hostile to each other" decides. Two things in how it ends a battle matter here:

- **A town taken is the same town with another owner**: it calls the game's own `SetFaction` on it, and the town keeps its number. So everything we keep for a town by that number goes on.
- **It razes nothing in the owner's game.** Its rule is a chance of razing after a battle, and that chance is **nought in its strategy mode and in a World War**. The owner's world runs in strategy mode, and its list of razed places is empty (read in the save of 4 Dec 2026). "I've never seen
  this happen, to be honest!" [O] Outside that mode it can raze: always when pirates win (with an exception in coalition wars), about a third of the time for others.

### What becomes of a beaten or a nuked town

The owner, 4 Dec 2026: "But it doesn't remove it from the map? If it's an enemy town, usually it converts over to either my faction or an allied one. There's a tonne of pollution and radiation, but yeah XD" **This is what is seen in play, and it corrected an earlier reading of the code in this record**, which said that a
strategic strike removes the town.

| When | What the code does [C] | What is left |
| --- | --- | --- |
| A strategic warhead arrives **while the town's map is open** | The missile mod plays the strike out on that map, and leaves the town itself alone | The town, with the ground polluted and (by [our own fallout](../archive/radiation-bursts.md#the-boomursh-repair-28-nov-2026)) radioactive |
| The last defender on that map then falls, by the strike or by an assault | RimPacts steps in before the game's own defeat. **The player's client state takes the town**; in a World War, the fall is booked to the side that won | The same town, with a new owner |
| The last defender falls, and there is neither a client state nor a World War | The game's own defeat | Ruins. Not what the owner sees |
| A strategic warhead arrives **while no map is open** there | The missile mod removes the town. Read in its 1.6 build only, and **not seen in play** | To be looked at before the tie-in is written |

### Where "metropolis" and "vicus" come from [C]

**One mod, Custom Base Framework** by Evil Eye Guy ([Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3813689040)), which builds the towns you visit. The owner thought they might be two mods, and half of that is right: it has plans of its own, and extra ones that load only beside other
mods, which is why a label can end in "(VFE Classical)" or "(VFE Medieval 2)". It is kept up: updated 18 Nov 2026, and its author answered comments on 2 Dec 2026.

- **Each town has a plan**, drawn by its faction and level from the town's own number. So it is the same every time, until the mod draws again because the faction's level no longer fits.
- **The plan can be asked for without choosing it**: the part it puts on every settlement has a public method for the plan a town *would* get (`WorldObjectComp_Plan.VoraussichtlicherPlan`). The name is in the 1.7 build installed on 4 Dec 2026; its code was read in the build of late October.
- **No plan says how many people live there.** They say how large the town is and how strong its garrison: from 300 points for a village to 3,000 for a metropolis. Our numbers of people go by its kind.

## The rows

### A. Each town its own mix

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| LR1 | **A town's kit is put together from parts** [O]: VHF, UHF, HF, air band, marine, satellite, a fast modem, listening only, or nothing. Its faction's level sets the odds; the coast, hills, distance from neighbours and its ideoligion lean on them [A]. **The same town gives the same answer in the same save.** A faction's kit named in XML still wins | **Lets** towns differ: the valley that only has VHF, the mountain town that lives by HF. **Stops** one HF station from reaching everybody. **Changes** what you build, and why. **Noticed by** every radio feature we have | Worked out once for each town, and kept. Not saved, but for what changed (LR3) | Low. A setting for how mixed: all alike as today, some, or very [A] |
| LR2 | **You find out by listening.** A town's card fills in: "heard on VHF; never on HF; somebody there has a marine set". Friends and traders tell you too | **Lets** a watch at the radio discover something. **Stops** the player from reading the answer off a list. **Changes** the first season. **Noticed by** the operator | A few marks for each town, saved | None. An "all known" setting for those who do not care for it |
| LR3 | **It changes, as events** [O]. A storm takes a mast. A town buys an HF set after a trader came by. A raid silences one, and weeks later a weak signal is back | **Lets** the world have a history. **Changes** which friends you can reach. **Noticed by** your net: "nothing from Tarn Hollow since Friday" | One draw a day over all towns, until [the storyteller's beats](#d-in-tune-with-the-storyteller) take it over | Low: slow, and you are told. A setting for how often, with never among its steps |
| LR4 | **And by what you do** [O]: sell, give or mend a town's radio. Bring a set by caravan, or talk their own hands through it by radio. **Even a medieval town can be given one**, and somebody there will learn to use it [A] | **Lets** you build the network you want, town by town. **Changes** what a relay or an HF set is worth in trade. **Noticed by** that town, for good | A trade or a job at the town, with what we have for [help by radio](../archive/radio-help-and-favours.md) | None |
| LR28 | **A town's kind and size** [O, "We should absolutely take advantage of this, even as a soft-dependency"]. Read from Custom Base Framework where it is there; drawn by us from the faction's level where it is not. **It decides much**: how many people can listen, how many sets and how good, how soon something broken is mended, how many flights come and go. The table is [below](#how-many-people-live-there) | **Lets** "a metropolis" mean something on the radio. **Stops** every town from being the same size. **Changes** which town is worth a tall mast. **Noticed by** everything that asks about a town | One look for each town, kept, and taken again when its owner or its level changes. A small Def for each kind, so other mods' kinds can be added in XML | None |
| LR29 | **Trade and gifts help a town along** [O, "Maybe trade or gifts can affect the outcome too?"]. Each town has **savings towards its next radio**. What you buy and sell there adds a little; a gift adds more; a raid on it takes some. When there is enough, it buys what it lacks most. Its card shows it: "saving for an HF set, about half-way" [A]. A gift may be **given for a purpose**: "for the mast" | **Lets** a trading partner grow in a way you can hear. **Stops** gifts from being only a goodwill number. **Changes** which of two markets you go to. **Noticed by** the town, which calls you first on the new set | One figure for each town, added to when a trade or a gift ends | None. Your enemies' towns save too, by their own trade, slowly |
| LR30 | **Towns that change hands** [O, by default where a mod does it]. The set, the people and your fans there stay. **The voice you knew is still there**, under new owners [A]: they may speak less freely, whisper at night, or be gone and a stranger answers. Who may call whom follows the new owner. A conqueror may take the good set home, jam you, or play their own programme | **Lets** a war far off reach your own evening. **Stops** a conquest from being a colour on a map. **Changes** friendships: do you still talk to them? **Noticed by** your operator, at the next call | We follow the game's own change of owner, so any mod that does it that way is followed. Where a mod takes a town away and puts another on the same tile, it is matched by tile and name [A] | Moderate: a friend may be lost to you. It is another mod's event, and you are told. A setting to follow it or not, **on** |
| LR31 | **What towns remember** [O, "should we generate a back-history for towns going back to the year from when you started the game?"]. How each began, its first radio, and a few things of the colony's own years, told piece by piece. **Built, Radio 0.201.0**: [below](#what-towns-remember-lr31-built-in-radio-02010) | **Lets** you know why a town is as it is, and gives slice 2 a past to go on from. **Stops** nothing. **Changes** nothing about a town. **Who notices**: you, through whoever tells | One draw a town, when somebody first tells; some 80 KB of a save at most | Low: an invented past could contradict what happened in play, so it never tells of wars, deaths or the colony. No setting |
| LR5 | **What is in use is never cut** [A]. In a save that has friends, regular calls, mail or research partners, a town keeps every band it is being reached on. Its mix is drawn around that | **Stops** an update from taking a friend away | A look at the saved links, once | None. **This is a condition, not an option** |

#### How many people live there

Every number is the agent's [A], for the owner to revise, and each town differs from it by up to a quarter either way, always by the same amount. **The kinds in the first column are Custom Base Framework's** [C]. "Garrison" is its own figure, and is why they stand in this order.

| Kind of town | Garrison, points [C] | People [A] | What it tends to have on the air [A] |
| --- | --- | --- | --- |
| Modern village | 300 | 180 | One VHF set, or only a receiver |
| Modern town | 1,800 | 900 | VHF, UHF, and perhaps a marine or an HF set |
| Large town | 1,800 | 1,500 | VHF and UHF, usually HF, sometimes air band |
| Metropolis | 3,000 | 4,000 | Nearly everything, and a station of its own |
| Mountain city | 3,000 | 1,800 | HF before VHF: the hills are in the way |
| Village, market town (Medieval 2) | 300, 900 | 130, 450 | Nothing, until somebody brings it |
| Large market town, fortress city (Medieval 2) | 1,800, 3,000 | 1,100, 1,600 | Nothing, until somebody brings it |
| Vicus, urbs (Classical) | 300, 1,800 | 130, 1,100 | Nothing, until somebody brings it |

**Without that mod**, or for a town it does not build, each town is a village, a town, a large town or a city of its faction's level, drawn once from its number, with the same figures. So the sizes are there for every player, and the mod's own names where it is installed.

#### Who asks the faction, and not the town

These ask `HasRadio(faction)` today [C], and each needs a look when towns differ within one faction:

| File | What it asks for | What would be right [A] |
| --- | --- | --- |
| `FactionDoctors`, `RadioParley`, `HfOutlook` | Whether to offer a call at all | "Any town of theirs has a set that could reach" |
| `RadioPropaganda`, `RadioContests`, `RadioBeacons`, `PassiveRadar` | Which towns send | The town's own set. A listening-only town sends nothing |
| `JointAsks`, `JointJourneys` | Whether a partner can be written to | The partner's own town |
| `WordOfMouth`, `RadioWorld` | Whether news comes by radio or by foot | The town's own. More towns then live by word of mouth, which is a good thing |
| `RadioNetwork`, `RadioGuests`, `ConvoyReachSource` | Raiders' and travellers' field sets | The faction's level, as now: people on the move carry their own |

#### Slice 1 as built (4 Dec 2026)

**Where it is:** the kinds and sizes are the Framework's (`WorldMap/TownKinds.cs`, `Rules/TownKindRule.cs`, `TownKinds.xml`). The mixes are the radio's (`Services/TownRadios.cs`, `Physics/TownMixRule.cs`, `Defs/Radio/TownRadios.xml`), and `SettlementRadios` stays the one answer to what a town has. Every chance is in that XML, [A].

| The design said | What was built, and why [A] |
| --- | --- |
| LR1: worked out each time, saved only where it changed | **A town's parts are saved once drawn.** A later version's odds, or a new part, then change no town a player has learnt. It also gives LR3 and LR30 somewhere to write |
| LR1: a faction's kit named in XML wins | So **the Empire's towns are all alike**, since its kit names it. A kit can say `mixed` to change that |
| Nothing on main stations | **A faction's main station keeps its whole set**, so a faction that has radio can always be heard somewhere, and "does this faction have a radio" stays true |
| LR5: a town keeps every band it is being reached on | **It keeps its whole set**, which is simpler and can cut nothing. Towns with a card, a shared project, mail under way or letters are kept, and the 3 nearest to each home of a faction with a radio friend or a regular call, since those belong to a faction and not to a town |
| LR28: many sets and good ones in a big town | **Power and mast follow the size**: half of its kit's in a village, twice the power and a quarter more mast in a city, in steps of a quarter, so a few kinds of set serve every town |
| LR2: "never on HF" | The card says **not heard yet**, which is all that silence proves; **they have none** is only for what was told or seen |
| A town with no set: more live by word of mouth | The runner's letter, research by road and the mail ask the town. **Visitors' news still goes by the faction**, as the visitors may come from any of its towns |

**Cost:** nothing each tick. A town is drawn once, when first asked for (its tile, and one walk over the towns for how near the next one is), then a dictionary look-up. Once a game hour each caravan is looked at for the town it stands in; once a day the towns are walked for those that are gone. Not measured.

**Slice 2 has since made towns change**: [as built](#slice-2-as-built-radio-02080-5-dec-2026).

#### What towns remember (LR31, built in Radio 0.201.0)

The owner asked on 4 Dec 2026: "Before we go ahead with Slice #2, should we generate a back-history for towns going back to the year from when you started the game? What's your feel on that?", and to the agent's suggestions: "Alright, I agree with all of your suggestions, but how do we handle this when it comes to procedural generation, and what about save file bloat? Actually, on the latter, should we implement some kind of compression like LZMA?"

**What was agreed** [O, on the agent's suggestions]:

- **It explains the present and never changes it.** A village with no HF may have lost its mast; no past ever takes a mast down.
- **Both stretches of time**: before the colony came, and the colony's own years. The owner's world is 18 years old, and all but 7 of its 485 settlements were there from the start [C, read in their save].
- **Found out piece by piece**, as the radios are, and shown on the same tab.
- **Never an invented war, conquest, death, or anything with the player's colony.** What has the player in it comes only from the save: the first QSL card.
- **Two good lines, not long texts.**

**How it is drawn** [A]: from the town's own number and the world's seed, so the same town always has the same past, in the same order. Hard years are drawn for a part of the planet, so neighbours share them (about one year in seven; seven in ten towns there remember it). The facts (year, happening, which wording, whose name) are separate from the words, which are XML and can be translated.

| What | Figure [A] |
| --- | --- |
| How old a town is when the colony comes | 12 to about 40 years for a village, to about 145 for a city; twice that for tribes |
| Things remembered of the colony's years | 2 to 5 in 18 years, none in the first |
| A call tells one | 3 in 10, once a day a town; `callTellsChance` in `TownRadios.xml` |
| Who is spoken of | The nearest town, each thing already known of it counting as 8 tiles farther |

**When it is kept**: at the first telling, and (for the rest of slice 2) **just before anything in a town first changes**: `TownPast.Keep`. Until then it takes nothing in a save, and a better version may still draw it otherwise. After it, neither a new version nor a change in the town rewrites what a player was told.

**Save size, measured on 4 Dec 2026** with a made-up past for 485 towns, every one of them told:

| How it is kept | Size |
| --- | --- |
| As nested XML, with the words | about 660 KB |
| As nested XML, facts only | about 390 KB |
| **One readable line a town** (chosen) | **about 55 KB** |
| The same, with deflate and Base64 | about 12 KB |
| The same, with LZMA and Base64 | about 11 KB |

- **So no compression** [A]: it would save some 43 KB of a save of 440 MB, and cost being able to read a town in a save, search it, or mend it by hand.
- **The radios of 0.199.0 moved to the same line**: about 150 KB became about 22 KB. The older form is still read.
- **What a save is really made of** [measured on the owner's]: about 105 MB of the 440 MB are the tabs at the start of lines, and about 6 MB are Base64. Our own named entries are about 6 MB. Compressing whole saves is another matter, and was left alone: the first 60 MB shrink to about 10 MB in a tenth of a second with deflate, and to about 5 MB in four seconds with LZMA.

**Where it is**: `Services/TownPast.cs`, the game-free `Physics/TownPastRule.cs` and `Physics/TownLineRule.cs`, `PhobosTownEventDef`, and the 51 happenings in `Defs/Radio/TownPast.xml`, whose top says how a line is written.

**Cost**: nothing each tick. A town's past is worked out once, from one pass over some fifty Defs a happening and one over the colony's years. Visitors and friends walk the list of towns once when they speak. Not measured.

#### Slice 2 as built (Radio 0.208.0, 5 Dec 2026)

The owner: "Go for the next step of the living towns ^ ^" [O]. LR3, LR4, LR29 and LR30, on top of [LR31](#what-towns-remember-lr31-built-in-radio-02010).

**Where it is:** `Services/TownHappenings.cs` (what happens, and how it is put right), `Services/TownSavings.cs` (trade, gifts, sets), `Services/TownOwners.cs` (other owners, voices), the game-free `Physics/TownChangeRule.cs`, the happenings in `Defs/Radio/TownHappenings.xml` and the prices in `TownRadios.xml`. A town is still one readable line of the save.

| The design said | What was built, and why [A] |
| --- | --- |
| LR3: a storm takes a mast | **A part falls silent and always comes back**; it is never lost. So a town can only grow, but for what conquerors take |
| LR3: noticed by your net | Only what the station has **heard** there before is missed, a day or two later. Enemies give no reason |
| LR5: what is in use is never cut | A town with research or mail under way is never struck; one the colony works with is silent 7 days at most; main stations, the Empire's towns and towns set Alike do not change |
| LR4: a set at the town, with what it does | A base station or terminal brings VHF and UHF, an HF station or manpack HF, a satellite manpack satellites. Hand-helds bring nothing |
| LR4: talk their own hands through it | An hour's call like a neighbour's, from the call with the faction. **Neighbours with a silent town ask for a builder first** |
| LR4: a medieval town can be given one | It is made by the industrial kit, its faction can be called from then on, and **its raiders and travellers still have none**. Silver counts there only with a purpose chosen, so an ordinary gift to a tribe is an ordinary gift |
| LR29: a raid takes some of the savings | 30 to 60 in 100 |
| LR29: it buys what it lacks most | What towns like it most often have, by the same odds as the first draw; then the cheaper |
| LR30: they may whisper at night | True news of their town, about every 12 days, between 22:00 and 04:00, for 90 days. Only where a home's station hears them |
| LR30: a conqueror may jam you or play their own programme | **Not built.** A faction with another belief already has its propaganda station, and jamming by towns belongs to [electronic warfare](../signals-and-defence/electronic-warfare.md) |

**The figures, all [A]:**

| What | Figure |
| --- | --- |
| Happenings a town and year | Never 0, Seldom 0.12, **Sometimes 0.3**, Often 0.75; 5 a day in the whole world at most |
| How likely each is | Storm 3, good year 3, burnt-out set 2, raid 1 |
| Days to put up a mast, by people | 100: 25; 500: 16; 1,500: 9; 4,000: 4; a third less to a third more. A burnt-out set half, a raid 1.4 times |
| Savings | 5 in 100 of a trade in the town, 2.5 with visitors, a gift whole, 0.25 silver a person and year by themselves |
| Prices | VHF 800, UHF 900, marine VHF 900, satellite antenna 1,800, fast modem 2,200, HF 2,500, air band 4,000 |
| Mending | 40 in 100 of the price, or an hour's talk, or 2 components and somebody at the neighbours' Construction level |
| The voice, after a conquest | Stays 35, careful 40, gone 25 in 100. By a friendly hand: 75, 10, 15 |
| Conquerors take the dearest set | 3 in 10, never the last |

**Seen by comparing the owner once a day**, not by a patch on the game's change of owner: RimPacts lends a town to another owner for a moment while it makes the map [C]. A town that another mod takes away and puts up anew on the same ground by the same name is taken for the same town; QSL cards from it still point at the old one.

**Reach is the station's own.** Whether a new set, a whisper or a silent town matters depends on what a home hears, by the same links as any call. So a mast or [a relay](../radio/radio-advice-and-relays.md#relays) is what brings more of it.

**Cost:** nothing each tick. Once a day three passes over the towns (for owners, happenings and savings; an offer of something to buy is worked out only for a town that could pay for something). Once an hour a look at each town with a careful voice. One sum when a trade or a gift ends. Not measured.

### B. Traffic in the air

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| LR6 | **Flights with a reason** [O, "local aircraft traffic"]: a trader's shuttle between friends, a patrol along a border, a doctor's flight, a survey, a lost pilot who asks the way [A]. A faction flies by its level; with Vehicle Framework, the names are of aircraft in your game | **Lets** the radar have something to show on a quiet day. **Stops** every blip from being a threat. **Changes** the watch: telling them apart is now a skill. **Noticed by** the radar crew, passive radar, and the other end's town | A start, an end, a height and a time. Its place is worked out only when something looks. At most about a dozen at once [A] | Low. A setting for how many: none, few, some, many |
| LR7 | **What you have set up decides what you see** [O]. The table below | **Changes** what a better radar is for, beyond raids | The radar's sum, as for any target [C] | None |
| LR8 | **Hearing them.** An air band set picks up pilots and the tower they speak to. At 1 km a tile that would be a whole continent [sum], so **what is listened to is only what passes within the region**, about 40 tiles [A] | **Lets** a colony without a radar know the sky a little. **Noticed by** the operator, and [word on the net](../archive/radio-life-on-the-air.md) | One line in the log for a flight heard | None |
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
| LR12 | **Whose missiles they are.** With the missile mod, its own, when it fires them. Besides, small exchanges of **our own light tracks**, which never destroy a town and which only radar and radio notice [A] | **Stops** two wars being run side by side | A tie-in that reads, and one source of ours | None. **Both, by [the owner's answer](#the-owners-answers)** |
| LR13 | **Then the radio tells you what it meant.** A town goes silent. A plea for medicine. People on the road. A boast from the other side. Nobody tells you everything, and two of them do not agree | **Lets** the player piece it together. **Changes** goodwill on both sides by whom you help. **Noticed by** friends in both places | Letters and calls, with what we have | None |
| LR14 | **A fate for towns.** Hurt, silent, mending. In our own events **a town is never wiped off the map, not even by a nuclear strike** [O]. **A town struck by one** [A]: it is silent at once, its masts down; few are left, and they ask for medicine and clean water; its people on the roads can be heard, and some come to you; its ground stays poisoned for years, so flights go round it; and the first voice back on the air, weeks later, may be the new owner's. Our events do not hand a town to another owner either [A]: that comes from a mod that runs conquests, and LR30 follows it | **Lets** your help matter. **Changes** the map over years. **Noticed by** everybody who traded there | A small state for each town hurt | Low to moderate: a friend may be hurt or silent for a season, never gone with the town. **No setting wipes towns out** [A, from the owner's words: "I feel we're cheating players especially if we do that"]. Other mods' own rules are theirs |
| LR15 | **Something falls near you**, rarely: a stage, a wreck, a dud. Salvage, and somebody who wants it back | **Lets** a far war leave a thing in your field. **Noticed by** the owner of the missile | The game's own falling wrecks | Moderate. Never on a building of yours [A]. A setting, on |

#### Slice 4, the sky, as built (Radio 0.213.0)

The owner, 5 Dec 2026: "Go for the sky ^ ^" [O], with a worry about history that became [a record of its own](../archive/history-views.md). LR6 to LR9, LR11 to LR13 and LR16.

**Where it is:** `Services/LivingSky/` (`GameComponent_PhobosSky`, `SkyFlight`, `SkyPlans`, `SkyHearing`, `SkyCrossfire`, `RadarTracks`), the game-free `Physics/SkyTrafficRule.cs`, and the flights in `Defs/Radio/SkyTraffic.xml`. In the Framework: `FactionWars` (who is at war, RimPacts' own list where it is). The scope, the world map and the dots are in [the history record](../archive/history-views.md#hv1-hv2-and-hv6-as-built).

| The design said | What was built, and why [A] |
| --- | --- |
| LR6: names of aircraft in your game | Each kind of flight lists aircraft by name; one the game has, and the faction's level allows, gives its name, height and size. Without any, "cargo aeroplane" and the like |
| LR6: flies by its level | Industrial factions and above. Tribes fly nothing |
| LR6: drawn for the region | Towns within 40 tiles of a home, and only ways that pass within 14. **Nothing flies while no home has a radar or a station**: nobody would notice |
| LR6 | **Nobody flies by choice where they would be shot at**, where [the dangers of the sky](../archive/faction-dispatches.md#the-way-there-and-what-is-on-it) are switched on |
| LR7: the radar's own sum | As it was, and unknown until it answers or is identified. Civil flights answer every radar. **The sky's ordinary life calls nobody to the scope and rings no bell** |
| LR8: heard once, as a line | When it passes nearest to a home within 40 tiles, by the ordinary link sum, on the air band or military UHF. A regular flight is written down twice, and then everybody knows its voice |
| LR9: one Thursday it does not come | After three sightings it is known. It fails to come 5 times in 100, and always while its town is silent or was struck within 3 days. A word when it does not, when it is back and when it stops. Regular flights last 20 to 45 days |
| LR6: a lost pilot asks the way | A letter with a choice. A radar that sees them makes it certain; else 35 in 100 and 5 for each level of Intellectual. They get home either way |
| LR11: one goes up, one comes to meet it | Two or three of ours at a time, with an interceptor for those that are met and for half of the others. One exchange at a time, every 8 days on average, between towns whose way passes within 20 tiles of a home |
| LR12: no second war | Where RimPacts is, only its real wars count. Nothing changes hands and nothing is wiped out. The missile mod's own missiles show as they did |
| LR13: two of them do not agree | The attacker says all got through but one at worst; the defender says one fewer than did. **Your radar is the third witness**, if it saw them. Each is heard only if a home's station hears that faction |
| LR13: a plea, people on the road | 5 medicine of any kind within 10 days: 8 goodwill beside the gift's own. The road is the game's own passing travellers, 6 times in 10 |
| LR11: a town hit | One of its radios is down for some days and 20 to 40 in 100 of its savings are gone, as after a storm, by [slice 2's rules](#slice-2-as-built-radio-02080-5-dec-2026): a town with research or mail under way keeps its radios, and with towns set never to change nothing is hurt |

| Setting | Regular flights at a time | Others a day |
| --- | --- | --- |
| None | 0 | 0 |
| Few | 3 | 1 |
| **Some** | 6 | 2 |
| Many | 10 | 4 |

**Not built, and why:** what the missile mod's own strikes meant is not told by radio, since that mod was read only in its 1.6 build; a town it hits is missed like any other that falls silent. A flight in trouble (LR10) belongs to slice 7. A helper's way home does not show, only the way out: their order ends half way.

**Reach is the station's own.** Which side is heard after an exchange depends on what a home hears, by the same links as any call, so a mast or [a relay](../radio/radio-advice-and-relays.md#relays) brings the second side of the story.

**Cost:** a glance at a dozen records at most every 60 ticks, and one draw an hour. Where a flight is gets worked out for whoever looks: the radars, every 250 ticks (60 while a missile is up). One link sum as a flight passes. Not measured.

### D. In tune with the storyteller

| Row | What | Lets, stops, changes; who notices | Cost |
| --- | --- | --- | --- |
| LR16 | **Background life** runs by itself: flights, chatter, a mast mended. It threatens nobody, so it needs nobody's leave | **Lets** a quiet day be alive | One draw an hour |
| LR17 | **Beats are incidents, aimed at the world** [O, "in-tune with the games' own storytellers"]: a war opens, a strike, a town falls silent, a truce. **The storyteller you chose picks them, when it likes.** Cassandra's come in cycles, Phoebe's far apart, Randy's as they come. Other mods' storytellers use the same parts. **Read before building it** [O, 5 Dec 2026]: "you can't design for a storyteller. You have to read for what a player might potentially have, which is anything". So no storyteller's name or part in code or in what the player reads: ordinary incidents any of them may pick, or `StoryMercy.Share()` | **Changes** the region by whom you play with. **Noticed by** the storyteller, which counts it as something that happened | Nothing between. An incident Def for each |
| LR18 | **It knows how your people are.** After a disaster of your own the region goes quiet, or somebody who heard calls to ask [A]. **Only as kind as the chosen storyteller is** [O, 5 Dec 2026: "some storytellers ARE NOT kinder afterwards"]: the quiet comes from `StoryMercy.Share()`, never from a kindness of ours | **Stops** it from piling on. **Noticed by** you, when a stranger's voice asks if you are still there | Reads the game's own figure |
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

### G. Traffic on the ground (9 Dec 2026; LR32 to LR35 built in Radio 0.350.0, LR36 in 0.352.0, LR37 in 0.354.0)

Asked by the owner after seeing World Map in Motion (another author's mod) draw NPC caravans walking between towns, and taking it
for ours: "we've been striving to implement this". The owner is turning that mod off, expecting it to clash. Nothing here is
built, and before this section no record of ours had trader caravans that move on the world map: "{FACTION} trader on the move"
(word of mouth) is a letter only, and [radar-on-the-move](../archive/radar-on-the-move.md) works out a horizon for caravans that did not yet
exist. The owner's answers to the four cards are [below](#ground-traffic-the-owners-answers).

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| LR32 | **Trader caravans that travel** between towns, each with a reason: trade with a friend, a town's weekly run, the trader the radio already says is "on the move" [A]. **Each is a real world object** [O], so it can be ambushed or attacked if the player chooses Since Signals and Society 0.530.0 (world industry slice 2, piece 4, IN19) each **carries a real load**, by goods family, from the deals between its towns or its town's spare ([piece 4](../archive/world-industry-slice-2.md#piece-4-as-built-20-dec-2026)) Since Signals and Society 0.531.0 (piece 5, EC12) **the trips follow the deals**: the pair near home whose delivery has waited longest goes first ([piece 5](../archive/world-industry-slice-2.md#piece-5-as-built-20-dec-2026)) | **Lets** a caravan be met, followed, robbed or guarded. **Changes** the region from places into traffic. **Noticed by** the faction that sent it, and by whoever was robbed | A world object for each, for a capped number at once, only in the region near your colonies [A]. To be measured | Low. A setting for how many: none, few, some, many [A] |
| LR33 | **Drawn on the world map, with a panel**: who it is, from where to where, how far along [O, the first slice] | **Lets** you watch the trade between towns | Drawing only what is on screen | None |
| LR34 | **Found out, not shown** [O]: a caravan appears only once your radio has heard it, a radar has seen it or one of your caravans has met it, as LR2 does for towns. A setting shows them all [A] | **Lets** listening and radar pay off on the ground. **Noticed by** the operator and the radar crew | A few marks for each caravan | None. "All known" setting |
| LR35 | **Routes follow the roads** [O], worked out once and kept, measured before anything is promised. **A setting lets the game's own world pathfinder route them instead** [O], for players who want ground and rivers respected | **Changes** what a road is worth: it is where traders pass | Route once for each trip; the pathfinder setting costs more | None. Setting: roads (default) or pathfinder |
| LR36 | **Habits and absences**: the weekly trader from a town, and the week it does not come. A town hurt (LR14) sends none for a while [A] Since Signals and Society 0.531.0 (world industry slice 2, piece 5, card `wi2-route-dice` [O]) a run **from a deal lasts while the deal does**, its hour comes from a seed, never the dice, and a week is missed **only for a cause the colony is told** | **Lets** an absence be news, as LR9 does in the air | None beyond LR32 | None |
| LR37 | **Meeting them**: your caravan crosses theirs to trade, help or fight. Attacking one costs goodwill with its faction, and its friends hear of it by radio [A] | **Lets** a choice of trade or piracy. **Noticed by** the faction, for good or ill | The game's own caravan meetings where they fit | Moderate, by the player's choice |
| LR38 | **Ties**: the air band and VHF hear their chatter; a radar sees them by [radar-on-the-move](../archive/radar-on-the-move.md)'s horizon; mail mentions them; [VehicleRaid](../archive/vehicleraid-tie-in.md)'s town-sized vehicles may ride with them [A] | **Lets** every system we have see the same traffic | Reading only | None |

**Open for the build, not for the owner** [A]: whether a world object per caravan stays cheap enough with hundreds of mods (the
radio's first rule is performance; a cap and region-only drawing are the plan), and how removing the mod from a save leaves its
caravans (to be reported honestly when built).

#### Ground traffic: the owner's answers

Given by question cards on 9 Dec 2026, with every option as it was offered. **Bold** is the choice.

| Question | Offered | The owner's answer |
| --- | --- | --- |
| What is each trader caravan in the game? | Cheap drawing (the agent's lean) · **Real world object** · Drawing, real when met | **Real world object**: "because I want the ability to ambush/attack, if the player so chooses." → LR32 |
| When can you see one on the world map? | **Found out** (the agent's lean) · Always shown · Near yours only | **Found out** → LR34 |
| Which way do they travel? | **Roads, measured first** (the agent's lean) · Straight lines · The game's pathfinder | **Roads, measured first, by default**, "but there's also a setting for enabling the game's pathfinder for player's to choose if they wish." → LR35 |
| Which part comes first? | **Traders you can see** (the agent's lean) · Meeting them first · Habits and absences first | **Traders you can see** → slice 11 |
| LR37: may your caravan attack a party it meets, from the start? (asked 9 Dec 2026) | **On by default** (the agent's lean), a setting turns it off · Off by default | **On by default** → LR37 |

#### Slice 11, first part, as built (Radio 0.350.0)

The owner, 9 Dec 2026: "Let's build the what could come next" [O]. LR32 to LR35; row 2149 of the [test list](../in-game-test-pass.md).

**Where it is:** `Services/LivingGround/GameComponent_PhobosGroundTraffic.cs` in the Radio (who travels, who finds them out, the panel's
words); in the Framework, game-free of the radio, `WorldMap/RoadTravellers.cs` (the world object, `WorldObject_PhobosRoadTraveller`, and the
ways, `RoadRoutes`, on the shared `TileRouteRule`).

| The design said | What was built, and why [A] |
| --- | --- |
| LR32: each with a reason | Two for now: goods to a town of its own faction, or trade with a friend (any faction not hostile to it). The word-of-mouth "trader on the move" letter is not joined to it yet |
| LR32: real world objects, capped, near your colonies | One world object each. Towns within **30 tiles [A]** of a home send them, to towns within **25 tiles [A]**; at most one new trip an hour. **Few (3) by default [A]**, the radio's first rule, until measured on the owner's colony |
| LR32: can be ambushed or attacked | **Not yet**: that is meeting them (LR37). They are plain world objects, not the game's caravans, so nothing of the game's caravan meetings applies to them yet |
| LR33: drawn, with a panel | The game's own caravan pictures in the faction's colour, drawn between tiles as they move; the inspect pane is the panel |
| LR34: found out | Heard by the colony's stations (the town's own radio mix carried on the road, by the ordinary link sum, within the sky's 40 tiles); seen by a home's radar within **3 tiles [A]** (RMV4's sum gives about its own tile on flat land; 3 stands for a mast on high ground); seen by a home or a caravan within **1 tile [A]**. Looked for every 2 game hours. Once found, it stays shown |
| LR35: roads, worked out once and kept | A search that costs 1 a road tile and **5 [A]** off the road, so a way keeps to the roads where they go near and leaves them where it must. Kept for the session by pair of places, never saved. The pathfinder setting takes the game's world path |
| Speed | A walking caravan's pace as the radio's traders keep it, the same on and off the road **[simplification]** |

- **Cost, as built:** nothing per tick in the Radio; once a game hour a glance at the parties and at most one new trip (one route search the
  first time a pair is asked); every 2 hours each party not yet found costs a few distances and one link sum for each home's station. Each
  party is a world object that steps every 250 ticks. **Not yet measured with `scripts/perf.py`** on the owner's colony: the owner's go is
  needed for a recording.
- **Removing the mods from a save [C]:** the parties are D'thorga Framework's world objects. Without the Radio Framework they keep walking
  and leave at the end of their way, and no new ones start. Without D'thorga Framework the game cannot load their class and drops them with
  an error in the log on load; nothing else of the save depends on them.

#### LR36, habits and absences, as built (Radio 0.352.0)

The owner, 9 Dec 2026: "Let's get all of these implemented then" [O]. Row 2150 of the [test list](../in-game-test-pass.md).

**Where it is:** `Services/LivingGround/GroundHabits.cs` (the runs, `GroundRoute`, saved in the ground traffic's game component).

| The design said | What was built, and why [A] |
| --- | --- |
| The weekly trader from a town | A **run**: a pair of towns near a home, picked as any trip is, that sends a party **every 7 days [A]** (an hour or so either way), for **30 to 60 days [A]**. Up to **half the setting's parties, rounded up [A]** at once (Few: 2), one new run an hour at most. A run's party goes even when random trips are at their limit, since the runs have their own cap. Its panel says "Its weekly run to ..." |
| You come to know it | Once the colony has found **2 [A]** of its parties (heard, seen by radar or seen pass, as any party), the radio log and a quiet message say the run is known |
| The week it does not come | A known run that does not set out is told once, with why: **a town hurt** (below), or, until Signals and Society 0.531.0, **5 in 100 [A]** for no reason anybody knows (since then: no road open, or nothing to spare); and told again when it is back. A run that ends (its time is up, a town is gone or changed hands, the two fell out) is told if it was known |
| A town hurt sends none for a while | **Read from LR14's existing state, never a flag of its own**: struck from the air in the last 3 days (the sky's crossfire), its radio silent, or still feeling a raid the colony beat (D'thorga Framework's `TownLosses`, at least half a person, as its pane counts them). A hurt town sends no run and starts no random trip either |

- **Cost, as built:** nothing per tick. Once a game hour, a pass over at most a handful of runs, with the same route search (kept for the
  session) any trip uses. Saved: each run's two towns, its faction, names and a few numbers. **Not yet measured with `scripts/perf.py`**.
- **Removing the mod:** the runs are in the Radio Framework's game component and go with it; their parties are D'thorga Framework's
  world objects, as LR32's.
- **The words reused** from the sky's runs (LR9) for "struck", "silent" and the endings, so a town's troubles read the same in the air and on the road.

#### LR37, meeting them, as built (Radio 0.354.0)

The owner, 9 Dec 2026: "Let's get all of these implemented then", and by card the same day, **attacking on by default** [O]. Row 2153 of the
[test list](../in-game-test-pass.md).

**Where it is:** in D'thorga Framework, game-free of the radio, `WorldMap/RoadParties.cs` (the buttons, `RoadPartyTrader`, the fight site
`WorldObject_PhobosRoadFight`) with `Defs/Phobos/RoadParties.xml`; in the Radio, the setting and `GroundTraffic.Attacked` (who hears).

| The design said | What was built, and why [A] |
| --- | --- |
| Your caravan crosses theirs | A caravan of the player's **stopped on a found party's tile** gets **Trade** and **Attack** (the game shows a world object's caravan buttons only on its own tile [C]). The party **waits up to half a day [A]** for a caravan stopped with it, so the two can meet; a caravan can stop on the road ahead of one |
| To trade | The game's own trade window. Each party carries one of its faction's **caravan trader kinds**, chosen when it sets out; its goods are made the first time the window opens, as the game stocks a town's (`Settlement_TraderTracker` is the pattern [C]), and bought and sold from and into the caravan |
| To fight; attacking costs goodwill | **Its faction turns hostile at once**: it loses the goodwill that makes it hostile, as the game does when the player attacks one of its towns [C]. A **site of its own** takes the party's place (MD17's road ambush is the pattern), and the caravan goes in at once. The party's people are made **as the game makes a trader caravan** of their kind (traders, carriers with the goods, and guards; **400 raid points [A]**), standing by their goods. What the player wins is what they carried |
| Its friends hear of it by radio | **Every ally of its faction** (the game's Ally relation) **loses 10 goodwill [A]** with the colony, and the radio log names them. **[Simplification: every ally hears, wherever its towns are.]** |
| To help | **Not built**: nothing puts a party in trouble yet. It may come with LR38 or a later slice |
| Its own setting (moderate risk) | **Caravans may attack traders on the ground**, **on** (the owner's card). Off takes the Attack button away |

- **The storyteller is untouched:** nothing here makes a threat for the colony; the only fight is the one the player starts, where the player
  sends people.
- **Cost, as built:** nothing per tick. Each party, at the step it already takes every 250 ticks, looks for a player's caravan stopped on its
  tile (a pass over the player's caravans). A party's goods are made once, when its window first opens, and saved with it after. The fight's
  map is the game's own, made only when the caravan goes in. **Not yet measured with `scripts/perf.py`**.
- **Removing the mods from a save:** a party's goods are saved with it, in D'thorga Framework; a fight site is D'thorga Framework's too. Without
  it the game drops both with an error in the log on load, as for LR32's parties. The faction's hostility and the allies' goodwill are the
  game's own and stay.

#### LR38, the ties, as built (Radio 0.357.0)

The owner, 9 Dec 2026: "You may begin on LR38, the ties (chatter, radar seeing ground traffic by its real horizon, mail, VehicleRaid)" [O].
Row 2156 of the [test list](../in-game-test-pass.md).

| The design said | What was built, and why [A] |
| --- | --- |
| The air band and VHF hear their chatter | **VHF only**: a found party's talk is overheard **once a trip**, once it is **3 tenths of the way [A]** along, on the same link sum that finds one by radio (its town's own radio mix carried on the road). A line of the radio log, from six. **Not the air band**: a caravan's sets are a town's VHF and handhelds; the air band stays the sky's (LR8) [A] |
| A radar sees them by radar-on-the-move's horizon | **Each party is a radar target** (`GroundTrafficTargets`, on the radar's shared seam), on the ground at its tile, **2.5 m tall, 2 m² on foot, 10 m² with a vehicle** (RMV4's own figures for a caravan). **Every radar decides by its own sum**, its horizon and the high ground between, as for a flight. A home's radar pays the ground's clutter unless it has the moving-target filter (RU26); of the radars vehicles carry, only those that look at the ground (RMV4's mast) see them. **Found by radar** now means a home's radar picture holds it, pictures sent home by a vehicle's radar included: **the 3-tile stand-in of 0.350.0 is no longer read** (`groundTrafficRadarTiles` stays in the rules, unread, until the next first-number version removes it) |
| Mail mentions them | A town's **news letter** (asked for, or sent unasked by a town that knows you) says where **its own party** is on the road and when **a party coming to it** is due, as they truly are. A party a letter names is **found by mail** and shown from then on ("A town's letter told you of them") |
| VehicleRaid's town-sized vehicles may ride with them | **With VehicleRaid Framework on**, a party may take **the vehicle MD17's truck would be** (the first land vehicle of those its town keeps, VR11), as often as VehicleRaid's own settlement chance says a town keeps vehicles. Its panel names it, a radar sees a bigger echo, and **in a fight it stands parked by the goods, empty and theirs**, for the player to take (VR4). **[Simplification: the party keeps a walking pace with it.]** Without VehicleRaid, none ever rides along |

- **Where it is:** the Radio's `Services/LivingGround/GameComponent_PhobosGroundTraffic.cs` (chatter, the radar finding, the letter's lines, the
  radar targets), `Services/TownNews.cs` (the lines' place in a letter) and `PhobosRadio.Vehicles/CarriedRadar.cs` (only ground-looking radars);
  D'thorga Framework's `WorldMap/RoadTravellers.cs` and `RoadParties.cs` (the party's vehicle, the seam `IRoadPartyVehicles`), filled by the
  vehicles' `Dispatches/RoadPartyVehicles.cs`.
- **Cost, as built:** nothing per tick. Every 2 game hours, each found party not yet overheard costs one link sum; each party is one record when a
  radar picture is asked for (at most a dozen), and the finding reads the home's picture, which is kept between its looks. A letter walks the
  parties once. Choosing a vehicle is one seeded roll of the town's list as a party sets out. **Not yet measured with `scripts/perf.py`**.
- **Removing the mods:** what is overheard is a list of party ids in the Radio Framework's game component, and goes with it. A party's vehicle is a
  Def name saved with the party in D'thorga Framework; with VehicleRaid or the vehicles gone, the name finds no Def and the game drops it with a
  line in the log, and the party goes on without it.
- **Still owed:** a party in trouble that the colony can help (LR37's "to help").

### H. Traffic at sea (11 Dec 2026; LR39 to LR46; built whole by 13 Dec 2026)

**Where it came from** [O]: the living economy's coastal trade (ST, `living-economy-next.md`) asked whether other factions' coastal
ships (ST4) should have a design; the owner answered on 10 Dec 2026: **"Yes, a design of their own, as a living-region row"**, and asked
for it on 11 Dec 2026. **Slice 1, ships that sail (LR39, LR40, LR43, and LR41's coast watch), is built** (Radio Framework 0.397.0 with
Framework 0.612.0; [what differs](#traffic-at-sea-slice-1-as-built-radio-03970)), and **slice 2, seen and weathered (LR41, LR42)** (Radio
Framework 0.399.0 with Framework 0.614.0; [what differs](#traffic-at-sea-slice-2-as-built-radio-03990)), and **slice 3, met and calling (LR44,
LR45)** (Radio Framework 0.400.0 with Framework 0.615.0; [what differs](#traffic-at-sea-slice-3-as-built-radio-04000)), and **LR46, in trouble at
sea**, with WB13's tow and WB14's award (Radio Framework 0.438.0 with Framework 0.650.0; [the owner's answers and what differs](#traffic-at-sea-lr46-in-trouble-as-built-radio-04380)): section H is built whole. It is to the sea what slice 11 is to the roads, and it reuses slice 11 wherever the sea
does not need something different. **The owner answered its four questions on 11 Dec 2026**, each with the agent's lean
([the answers](#traffic-at-sea-the-owners-answers-11-dec-2026)), and asked for the work to continue the same day ("Handoff, please, for
another session to continue this work"), read as the go for LR39 to LR45. **LR46's go came on 13 Dec 2026**, with its four cards.

**Why it is needed** [C, read 11 Dec 2026]: no world object of the game's is a ship. The marine radar (RMV5, [radar-on-the-move](../archive/radar-on-the-move.md#rmv5-as-built-slice-22-8-dec-2026))
can only see boat convoys; ships that call ([working boats](../boats-and-submarines/working-boats.md), WB48) are made at the colony's map edge out of nothing on the
world map; and ST2's town-to-town sea partners have nothing to feed them. Coasters are the missing traffic.

**Four questions.** **Lets** the coast be as alive as the roads: ships seen on the radar, heard on the marine channel, met at sea, and a
far port's famine reaching yours along the shipping lane. **Stops** a coastal town's trade from being only what crosses land. **Changes**
where a harbour is worth building, and what a storm season costs a coast. **Noticed by** the marine radar, the radio operator on the
marine channel, the harbour board, the Ledger's economy page ("by sea"), and the factions whose ships you meet.

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| LR39 | **Coasters that sail** between ports (ST1's test), each with a reason as LR32's parties have: goods to a port of the same faction, or trade with a friend's. **Each a real world object** [O, as the owner chose for caravans], **a ship class built on the road traveller** [O, card `st4-object`]: the traveller's panel, found-out code and saved form, with a ship's own parts (cargo, name and port, wear, logbook) and a way over water | **Lets** a ship be watched, met, followed, boarded. **Changes** a coast from places into a lane | One world object each, capped; only ports within **30 tiles [A]** of a home, to ports within **25 tiles [A]**, as slice 11 | Low. A setting for how many: none, **few (default)**, some, many (card `st4-count`, answered: their own setting, few by default [O]) |
| LR40 | **Sea lanes**, worked out once and kept: a search over water tiles from each port's water tile (`TileSea.WaterFor`), costing more near the shore and over shallow water [A], so a lane keeps to open sea and comes in at the port. Kept for the session by pair of ports, never saved (derived state). A pair with no lane under **60 water tiles [A]** has no coaster | **Changes** which ports are neighbours by sea: across a bay, not round it | One search a pair, a session; capped by the distance | None |
| LR41 | **Found out, not shown**, as LR34: **the marine radar sees them** (RMV5's vessel look gains coasters as one more source, by its own sum); **the marine channel hears them** (the port's radio mix, carried aboard, by the ordinary link sum, as LR34's caravans); a home on the coast **sees one within 1 tile [A]**. Slice 11's "show them all" setting covers them too [A] | **Lets** a marine radar and a coast watch pay off on the world map | A few marks each, every two hours, as LR34 | None |
| LR42 | **The sea decides** (feeds ST3): before sailing and once a day at sea, the worst waves ahead on her lane (`TileSea.WorstAhead`) against her limit (`SeakeepingRule`, from her faction's typical boat, `SeaCallers.TypicalBoat`). **Above it she waits in port**, or **turns back** to the nearer port if caught out. A sheltered harbour (an Odyssey coastal mutator, ST1) adds to the limit there [A]. Each wait or turn-back is ST3's "stormbound" | **Changes** a stormy winter into an empty lane and a thin market. **Noticed by** the harbour board's gale warning, the radar (nothing at sea) | A few wave readings a day for each ship | None |
| LR43 | **What they carry** (feeds ST2): an arrival raises ST2's `SeaTrade.Arrived` between two towns, so they become partners by sea and EC4's spill follows the lane; the Ledger says "by sea". A ship that never arrives (taken, LR44) is the sea's version of LR37's robbed party | **Lets** a famine travel by sea. **Noticed by** the Ledger's economy page | One sum per arrival | None |
| LR44 | **Meeting them at sea**: the colony's boat convoy on the same tile can **trade** (the game's caravan meeting, as LR37), or **board** her: with WB56 a deck map, without it a choice in a window as WB52's taking. Attacking or taking one costs goodwill with her faction, and her friends hear of it by radio, as LR37 (card `st4-board`, answered: on, under that setting [O]) | **Lets** trade or piracy at sea, honestly. **Stops** nothing. **Noticed by** her faction, for good or ill | The game's own caravan meetings where they fit | Moderate, by the player's choice. Slice 11's "may attack" setting covers it [A] |
| LR45 | **A caller from the traffic**: when the storyteller sends a ship that calls (WB48's incident), a coaster already at sea within reach of the colony **is the one who calls**, leaving her lane for the jetty and going on afterwards; with none near, WB48 makes one as today (card `st4-callers`, answered: yes, where one is near [O]). The storyteller still chose the visit: this only gives it an origin | **Lets** a ship you watched on the radar be the one at your jetty. **Changes** callers from strangers into traffic | One look over the coasters when the incident fires | None |
| LR46 | **In trouble at sea** (**built, Radio 0.438.0 with Framework 0.650.0**: [below](#traffic-at-sea-lr46-in-trouble-as-built-radio-04380)) [A, speculative, later]: a coaster caught out in a gale may call for help on the marine channel; your boat may reach her (WB14's salvage, LR17's rescue beats). **Never** a storm of our own making: only the weather that is already there | **Lets** the marine radio matter in a storm | When it happens | Low; on its own word, after LR39 to LR45 |

**Cost, before anything is built** (the radio's performance rule): nothing per tick. Once a game hour, a glance at the coasters (a dozen at
most, shared with slice 11's cap or its own, card `st4-count`) and at most one new trip, its lane searched once a session; once a day, a
few wave readings for each at sea; every two hours, each one not yet found is listened and looked for, as LR34. The marine radar's look
gains the coasters only while its scope is open and it transmits, as now. **To be measured with `scripts/perf.py` on the owner's colony
before it is called cheap**, asking first.

**Other factions' vehicles** (the vehicles' rule): a coaster is a world object, not a vehicle, until she is met, boarded or calls. Then she
becomes a vehicle of WB48's kind, and every rule for other factions' boats (WB52 to WB56) applies to her from that moment.

**What a next game needs**: towns on a coast, a way to read the sea at a place (waves), and ships that really move between them.

**Limits and unknowns** [A]:
- **Whether the game draws and moves a world object over water tiles** as it does a caravan over land is unchecked: `WorldObject_PhobosRoadTraveller`
  moves along a list of tiles we give it, so it should, but the first build must look before promising it.
- **A sea lane search** may be costly on a large ocean: the 60-tile cap is a guess, to be measured.
- **How many ships feel right** can only be found in play, as with the roads.

#### Traffic at sea: later directions (11 Dec 2026)

**Ideas only** [A]: written down on the owner's word ("write the list in", 11 Dec 2026), after they asked what coasters could lead to.
**None is designed or has the owner's go**; each would get rows, a cost and questions of its own before it is built. All of them keep the
rules above and the shared ones: honest data, never dice; the storyteller's threats stay its own; nothing per tick. **The last column says
what the coaster has to be for the idea to work** (card `st4-object`): "real" means a world object that keeps her state at sea (any option
but the drawing); "own parts" means she keeps state a land party has no use for (best served by the ship class built on the road traveller).

| Area | Idea | What it builds on | Needs |
| --- | --- | --- | --- |
| Radio | **Marine traffic heard on the world map**: ships call each other and the harbour on the marine channel, so a busy coast is heard, and silence means a gale or a war | LR41's listening, the ordinary link sums | Real |
| Radio | **Position reports, like AIS**: a ship's name, port and course sent over the radio's data links, seen on a chart without radar | [Data over the radio](../archive/radio-data-links.md) | Own parts (name, course) |
| Radio | **Distress and safety calls**: a ship caught in a real gale calls for help, one that sees a hazard warns; a colony with a good marine station becomes the coast's rescue coordinator | LR46, the marine channel | Real |
| Radio | **Marine forecasts sold to shipping**: a ship that heard the forecast waits in port instead of turning back, so the colony's station lowers ST3's storm losses, measured from the same wave sums | WF2 to WF6's forecast trade, `TileSea.WorstAhead` | Real |
| Radar | **Tracks, not dots**: course, speed and next port, from watching her over hours | RMV5's vessel look, LR41 | Real |
| Radar | **Close-approach warnings** for the colony's own boats on the same lane | LR40's lanes, the boat convoys | Real |
| Radar | **Lighthouses and coast-watch posts** that see ships, and perhaps let them come in by night; never a change to the waves, which a light cannot make | LR41's coast watch, WB48's way in | Real |
| Economy | **Real cargo**: a coaster carries what her port has to spare, and a port's prices follow what came in by sea, so a famine across the water shows at your jetty as dearer food | ST2, EC8 (what prices remember) | Own parts (cargo) |
| Economy | **Marine insurance**: shipping cover priced from a lane's own record of storms and losses | CI's `InsuranceRule`, ST3's turned-back trips | Own parts (cargo) |
| Economy | **Blockades in war**: where another mod lists wars, an enemy's ships stop calling at a port and its sea trade dries up, measured from what did not arrive; it never starts, lengthens or ends a war | `FactionWars`, ST2 | Real |
| Economy | **People leaving by sea**: people leaving a town in hard times sail to another port on a real ship | PL1 to PL3 | Real |
| At sea | **Trade at sea**, as caravans meet on land | LR44 | Real |
| At sea | **Boarding and piracy**, at a real cost in goodwill, her friends hearing of it by radio | LR44, WB52 to WB56 | Real |
| At sea | **Salvage and rescue after a real gale**: a wreck, people in the water, cargo washed up; only ever after weather that was already there | LR46, WB14's salvage, LR17 | Own parts (cargo, crew) |
| At sea | **Escorting a convoy** through dangerous water, for a fee | LR44, the boat convoys | Real |
| The colony's port | **Harbour dues, fuel and a repair yard**: ships choose your port when it is worth it, and it earns from traffic as well as trade | Mooring posts, the service yard, bollards | Own parts (wear, fuel) |
| The colony's port | **Pilots**: a colonist who knows the harbour brings a ship in | WB48's way in, the seat and skill helpers | Real |
| The colony's port | **Your own shipping line**: the colony's boats on lanes it chooses, carrying for towns | WB19's cargo by sea, LR40's lanes | Real |
| The colony's port | **Passage on real ships**: WB18's passage books a berth on a coaster really sailing, instead of a voyage made for the trip | WB18 | Real |
| The colony's port | **Mail by sea**: letters and parcels that travel on a real ship, and can be late, lost or held in port by a gale | Radio mail, care mail | Own parts (cargo) |
| Ships | **Names, her port on the stern, a logbook**: the ones that call often become known ships | WB58's registry, the identity tab | Own parts (name, logbook) |
| Ships | **Wear and age**: a ship never mended sails less in rough weather and is in the end retired | `SeakeepingRule`, vehicle health | Own parts (wear) |
| Ships | **Sea ice and icebergs** closing lanes in winter, from the world's real temperatures and Odyssey's tiles | LR40's lanes, ST1's landform reading | Real |
| Ships | **Fishing boats** that do not trade, working the waters Odyssey already counts fish in | Odyssey's fish populations | Real |
| At sea | **Searching for survivors** (added 13 Dec 2026): a ship lost with her crew aboard leaves a raft that drifts, the place it might be growing by the hour, and a convoy searches outward from where she was last heard (as the real expanding-square search). The world has no wind on each tile, so its drift would be an authored figure | LR46, LR63's fix | Own parts (crew) |
| At sea | **Spills** (added 13 Dec 2026): a ship lost with fuel or chemicals aboard leaves a slick sized from her real cargo, which harms the fish Odyssey counts and drifts toward a coast; with a tie-in to a fuel or chemicals mod, a cargo that is truly chemical | LR47's manifest, Odyssey's fish | Own parts (cargo) |

**Taken into section I** (13 Dec 2026): the rescue coordinator, DSC, AIS, the forecasts sent to ships (as NAVTEX), sea raiders, escorts, blockades and beacons heard by satellite are rows LR51 to LR64 now. **The agent's view, for the owner to revise** [A]: lighthouses and pilots add a step with no choice in it, since the game has no night approach for a light to fix, and sea ice would make lanes be worked out again each season for little play; all three are left as ideas.

#### Traffic at sea: the owner's answers (11 Dec 2026)

**All four answered on the Decisions page on 11 Dec 2026, each with the agent's lean** [O]: a ship class built on the road traveller; their
own setting, few by default; boarding on, under the roads' "may attack" setting; and a caller is a coaster already at sea where one is near.
The table keeps the questions as they were asked, with the answer in bold.

| Card | Question | Options | Lean and why |
| --- | --- | --- | --- |
| `st4-object` | What is each coaster in the game? | The road traveller, reused with a way over water · A world object of its own for ships · A drawing only, real when met · **A ship class built on the road traveller** (added 11 Dec 2026, on the owner's word) | **A ship class built on the road traveller**: it shares the traveller's panel, found-out code and saved form, and adds a ship's own parts (cargo, name and port, wear, logbook), so most of the [later directions](#traffic-at-sea-later-directions-11-dec-2026) stay open without converting saves later. A drawing would shut most of them out. The lean was "reused" until the later directions were listed |
| `st4-count` | How many at once? | **Their own setting, few by default** · Counted within the roads' setting · Always few | **Their own setting**: a player with no coast loses nothing; one with a long coast may want more |
| `st4-board` | May your boats attack or board one they meet, from the start? | **On, under slice 11's "may attack" setting** · Off until WB56's deck map is built · Never | **On, under the same setting**: the owner chose "on by default" for caravans (LR37); a choice in a window stands in until WB56 |
| `st4-callers` | Should a ship that calls be a coaster already at sea, where one is near? | **Yes, where one is near** · No, callers stay separate | **Yes**: the visit stays the storyteller's; it only gains an origin, and the radar's echo becomes a ship at your jetty |

#### Traffic at sea: slice 1 as built (Radio 0.397.0)

**Built 11 Dec 2026** (Radio Framework 0.397.0 with Framework 0.612.0; test rows 2254 and 2255). What differs from the rows above, and what
was found:

- **The game draws and moves a world object over water as over land** [C, read in the game's code 11 Dec 2026]: `WorldObject.Draw` and the
  world objects' holder never look at whether a tile is water, so the unknown in "Limits and unknowns" is settled.
- **LR39, the ship class**: `WorldObject_PhobosShip` in Framework core (`WorldMap/SeaTravellers.cs`) is built on `WorldObject_PhobosRoadTraveller`,
  which gained three small hooks (`ReachedEnd`, `MeetingGizmos`, `TakesVehicle`) and read access to its way. Her own parts **in this slice**
  are her **name** (the rule pack `PhobosSea_ShipNames`, agent-authored, for the owner's review), her **home port** (the town she sailed from)
  and her **logbook** (twelve lines at most [A]; "sailed" and "came in" so far). **Cargo and wear are not built yet**: nothing would read them
  until LR42 (wear against her limit) and the later "real cargo"; they are appended to her saved keys when something reads them. No town
  vehicle rides with her, and a caravan on her tile is offered nothing until LR44.
- **LR40, the lanes**: `SeaLanes.Between` searches water tiles only, from one port's water (`TileSea.WaterFor`) to the other's, with
  `SeaLaneRule`'s costs [A]: open water 1, each side of land beside a tile 0.5 more, water under 100 m deep 1 more. A lane is the port's own
  tile, the water and the far port's tile. More than 60 water tiles, or more than 4,000 tiles looked at, is no lane. Kept per pair of towns
  for the session, never saved. Tested with a strip of coast in `SeaLaneRuleTests`.
- **LR39's count and figures** (Radio `RadioRulesDef`, [A]): few 2, some 4, many 8; ports within 30 tiles of a home, to ports within 25;
  sailing at twice a walking caravan's pace. Their own setting, **Coasters at sea**, few by default (card `st4-count`), in the setup
  wizard's "How busy should the world around you be?" with the traders on the ground (none, few, few, some).
- **LR41, in part**: only the **coast watch** is built (a home or a caravan within 1 tile sees her, every two hours). The marine radar and the
  marine channel come with slice 2. Slice 11's "show them all" setting covers ships, renamed **Show every trader on the ground and at sea**.
- **LR43**: reaching the far port she raises `SeaTrade.Arrived(from, to, tile, 0)`, so the economy makes the two ports partners by sea with
  its arrival figure (150 silver) as a road party does; she does **not** raise `RoadTravellers.Arrived`, so nothing is counted twice. The
  economy's note for it is its own case, "partners by sea", so row 2246 (a caller's trade) is never passed by a coaster.
- **The world-map picture** is drawn by script beside the radar station's (`assets/phobos-framework/draw_skies.py`): a coaster from the side
  on a line of sea, in white for the game to tint. An icon, so made locally; a painted one may replace it on the owner's word.
- **Cost as built**: as written above; nothing per tick. **Not measured yet**: a recording with `scripts/perf.py` on the owner's colony,
  asked for first, is still owed before it is called cheap.

#### Traffic at sea: slice 2 as built (Radio 0.399.0)

**Built 11 Dec 2026** (Radio Framework 0.399.0 with Framework 0.614.0; test row 2256, and row 2254's radar and radio cases). What differs:

- **LR41, the radar**: coasters are radar targets of their own (`SeaTrafficTargets`, kind Vessel), at the marine radar's figures (50 m², 4 m
  [A]), now kept in one place and read by the carried marine radar too. **A home's radar sees them by its own sum** (a coastal mast sees ships
  as it sees traders on the road), and of the radars vehicles carry **only a marine radar** does; a carried marine radar that holds one marks
  her found itself. **The marine channel** is the ground traffic's own listening (`GroundTraffic.Hears`): her port's radio mix carried aboard,
  by the ordinary link sum [A, as LR34]; a harbour town's mix usually holds a marine set.
- **LR42, the sea decides**, in Framework core (`SeaVoyageRule`, tested; the ship's `LookAtSea`): the worst waves at up to **6 places** along
  the lane ahead, for the hours left of her trip (6 to 48, every 6 hours), against her limit. **Her limit is her side's typical boat's**
  (`SeaCallers.TypicalBoat`, the same as a caller's), passed in by the Vehicles assembly; without it, **4 m** [A]. **In port** she waits and looks
  again every **6 hours**; **at sea** she looks **once a day**: nearer home she turns back (her lane reversed from where she is), nearer the far port
  she runs on. **A sheltered harbour adds 1 m** [A] to the limit at its port's own tile and the water beside it. Each wait (once, until she sails)
  and each turn back raises `SeaTrade.TurnedBack`, ST3's stormbound; a ship turned back raises no arrival when she is home.
- **Not built**: the harbour board's gale warning naming coasters; "nothing at sea" on the radar is simply an empty scope.
- **Cost as built**: at most 6 sea readings (each up to 9 hourly sums) a ship every 6 hours in port, once a day at sea; eight ships at most on
  "many". Still to be measured on the owner's colony, asked for first.

#### Traffic at sea: slice 3 as built (Radio 0.400.0)

**Built 11 Dec 2026** (Radio Framework 0.400.0 with Framework 0.615.0; test rows 2263 and 2264). What differs:

- **LR44, meeting**, in Framework core (`SeaMeetings`, and `BoardingRule`, tested): a boat convoy on her tile gets **Trade** (slice 11's own
  trade button) and **Board her**, the latter under slice 11's "may attack" setting [O, card `st4-board`], **relabelled to name the sea**. Without
  WB56 boarding is **a choice in a window** [O]: her crew against the convoy's colonists able to fight, those aboard its vehicles counted. **She
  gives up only to twice her crew or more** [A: no fight is modelled, so the window never offers one it cannot honestly show]; **her crew is her
  side's typical boat's movement seats** (as a caller is crewed), **4** without one [A]. Taking her makes her faction hostile as LR37 does,
  passes her hold to the convoy (pawns as if bought, by the game's own rule), raises slice 11's `Attacked` (her allies hear, the economy's robbed
  cargo), and sends her home empty: she raises no arrival there. **Not in port**: only out on the water. **Not built**: a fight at sea, a deck map
  (WB56), escorting.
- **LR45, a caller from the traffic** (Vehicles: `SeaCallers.CoasterNear`): when WB48's incident fires, the nearest coaster at sea within **6
  tiles** [A] that is neither calling, weatherbound nor homeward, of a friendly faction, is the one who calls: **from her own home port, under her
  own name**. While she calls she is held and hidden on the world map, off the radar and the marine channel; her run's end sends her on along her
  lane if she sailed away, and **destroys her if she never left** (her boat taken, sunk or kept). A run that never ends lets her go after **10
  days** [A]. With none near, WB48 is as before. The storyteller still chose the visit.
- **Cost as built**: nothing until a button is pressed; one look over the coasters when the incident is checked.
- **Since (Framework 0.648.0, Radio Framework 0.434.0; rows 2400, 2401)**: **a town held against its owner** (a World War's occupation, read
  through `TownHolders`, RimPacts' own or ours) sends and receives no traffic, by road or sea, and no caller: `GroundHabits.Hurt` gives it as a
  reason, so a weekly run says who holds the town [A: the owner chose "Occupied ports", 13 Dec 2026]. A party already under way still arrives.
  **The harbour board's gale alert names the known coasters at sea within 6 tiles** (`SeaCallers.KnownAtSeaNear`), the gap slice 2 left.

#### Traffic at sea: LR46, in trouble, as built (Radio 0.438.0)

**The owner's answers, 13 Dec 2026** (four cards, each taking the agent's lean but the third, where the owner took all three):

| Card | Options offered | The owner's answer |
| --- | --- | --- |
| When | **The storyteller picks** (lean) · The sea alone · Both, as a setting | **The storyteller picks** |
| Trouble | **By how bad** (lean): Pan-Pan above her limit, Mayday far above · Drifting only · Sinking only | **By how bad** |
| On reaching her | **Take off her crew** (lean) · Stand by her · Tow her in: build WB13 (several allowed) | **All three**, WB13 built with it |
| Reward | **Salvage law** (lean, WB14) · Goodwill only · Law, no blame | **Salvage law**, blame included |

**Built 13 Dec 2026** (Radio Framework 0.438.0 with Framework 0.650.0; test rows 2410 to 2413). What differs from the row:

- **When** (Radio, `IncidentWorker_PhobosCoasterInTrouble`, incident `PhobosSea_CoasterInTrouble`, Misc, chance 1.5, refire 3 days [A]): it can fire only
  while a coaster within 30 tiles of a home is at sea in waves above her limit **now**, and a home's station hears her on the marine channel
  (`GroundTraffic.Hears`) or she is within a tile; the worst caught out is picked. A letter says who heard, where she is, her crew and the sea; she is
  marked found. **Never a storm of ours**: the sea is `TileSea`'s.
- **Which trouble** (Framework core, `SeaDistressRule`, tested): above her limit a **Pan-Pan** (drifting; rides it out once the sea is within her
  limit), at **1.5 times** it a **Mayday** [A]: she stays afloat **36 hours** at the edge, falling with the square of how far above, never under
  **6** [A]; her hours run down only while the sea stays at a Mayday's. A Pan-Pan whose sea worsens becomes a Mayday. Looked at every **2 hours**.
- **On reaching her**, a convoy with a boat, in a sea its weakest boat was made for (`SeaCallers.SeaLimit`), gets three buttons (two icons drawn by
  script, [A]; standing by uses the game's own "pause caravan"):
  - **Take off her crew**: they ride with the convoy and are landed at the next stop at the colony or a town at peace with it (`GameComponent_PhobosSeaRescues`),
    then their side gains **5 goodwill each, 20 at most** [A]. She is left with nobody aboard: she founders in a Mayday's sea when her hours run out,
    or after **5 days** adrift [A], unless towed in. **Simplification**: they are a count carried with the convoy, not pawns in it.
  - **Stand by her**: if she founders, the convoy takes her crew off first; if she rides it out, her side gains **10** [A].
  - **Take her in tow (WB13)**: she goes where the convoy goes, at **half** its pace [A] (a cap in the drivetrain's speed patch, its explanation
    saying so); the line parts when the sea where the convoy is passes the weaker of her limit and the convoy's; a tow carries her but does not keep
    the water out, so a sinking ship still founders, her crew going to the convoy. **Brought into** the colony, or a port at peace with it and
    held by its owner, **her side pays WB14's award** on her hull (her side's typical boat's worth, 1,500 silver without one [A]) and her hold:
    **15%**, plus up to **25%** for the worst sea against her limit (from her limit to twice it), plus **10%** for help within a day of her call, at
    most **50%** and never more than was saved [A, the shares; the matters weighed are the 1989 Convention's]. She is then laid up there and leaves
    the traffic. A hostile side pays nothing.
- **Sailing past** (WB14): if a convoy of the player's with a boat was within **3 tiles** [A] in a sea it could sail while nobody helped, and she
  rides it out, her crew tell: her side loses **10** [A]. Lost with all hands, nobody tells. No boat, or a sea above the convoy's limit, is a
  reason everyone accepts.
- **Her loss** costs her town her cargo, as a robbed party's (`LivingEconomy.Robbed`, EC1). The radio log tells each turn for a known ship.
- **No trade or boarding** while she is in trouble [A].
- **Not built**: people in the water or a raft as a place of its own (WB11), the hull worked from above (WB15), keeping her as a prize.
- **Cost as built**: nothing until the storyteller asks; then a look over the coasters (eight at most) and one sea reading each. A ship in trouble
  reads the sea every 2 hours; a tow is a set look-up in the speed patch; landed crews are looked for once an hour only while any are aboard.

### I. Cargo, the coast station, raiders and beacons (13 Dec 2026; LR47 to LR65; I1 built in Radio 0.440.0)

**Where it came from** [O]: with section H built whole, the owner asked "What's next for traffic at sea? Even if it's brand new territory?"
(13 Dec 2026), and on the card that followed chose **all four** offered: real cargo (the agent's lean, first), the colony's coast station,
sea raiders and blockades, and distress beacons heard through satellites; and **"Yes, write them in"** for the new ideas, which are in
[the later directions](#traffic-at-sea-later-directions-11-dec-2026) below section H. **Slice I1, real cargo, is built** (Radio Framework 0.440.0
with Framework 0.652.0; [the owner's answers and what differs](#traffic-at-sea-cargo-slice-i1-as-built-radio-04400)). Each other slice gets its own
cards before it is built, in the order of its letter [A]; the questions each will ask are listed with it.

**Four questions.** **Lets** a coaster carry what her port really has, so a famine across the water shows at your jetty, and lets the
colony be the coast's ears and voice: forecasts that keep ships in port, ships on a chart without radar, distress heard from far away and
passed to whoever can reach her. **Stops** the sea being safe for everyone but the colony's own boats. **Changes** where a coast station is
worth building, and what a war costs a port that lives by sea. **Noticed by** the Ledger's economy page, the marine channel and its new MF
set, the radar, the satellite ground stations, and the ports whose ships you help or fail.

**Rules it keeps** (the shared ones and section H's): honest data, never dice; **the storyteller's threats stay its own**: no raider of
ours ever attacks the colony's map or its convoys by itself; nothing per tick; a figure from the real world is marked unverified until
[the reference checks](../radio/radio-reference-checks.md) show its source.

#### Slice I1: real cargo (LR47 to LR50), built

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| LR47 | (**built**, Radio 0.440.0) **What she loads**: a manifest of figures, by goods kind (food, raw goods, made goods, medicine, weapons) [A, the kinds EC8 names], in silver, written when she sets out from **her port's own state**: what it can spare, from its output against its need (`EconomyPlace`), so a port in hard times loads little food and a booming one much. Her goods stay figures until somebody meets her; then the things in her hold are made from the manifest, as her stock is made today (`RoadPartyTrader`), so a meeting shows what she really carried Since Signals and Society 0.530.0 (world industry slice 2, piece 4, card `wi2-ship-holds` [O]) her holds' **mix** follows her port's spare by goods family, each family's ship kind; her total and her food by the harvest are as before | **Lets** a coaster's hold mean something. **Changes** what a meeting at sea is worth | One sum per sailing; things made only at a meeting | **Question**: figures turned into things at a meeting, or her port's own trade stock moved aboard (the game restocks a town about every 30 days, so a moved stock lasts until then) |
| LR48 | (**built**, Radio 0.440.0) **Why she sails**: the port she makes for is the one that **needs** her cargo most, among those in reach (a partner in hard times wanting food first), in place of today's random pick; the same need, read the same way, gives the same port | **Lets** a famine draw ships. **Noticed by** the Ledger's "by sea" | The same look as today, weighed | **Question**: by need alone, or need with her own side first |
| LR49 | (**built**, Radio 0.440.0) **What her arrival does**: the manifest is landed at her port of call: its value is the silver `SeaTrade.Arrived` counts (in place of today's estimate), and **its food eases that port's hard times** by the share it covers of the need [A]. With EC8 built, prices there lean by kind too | **Lets** a town be fed by sea. **Changes** EC4's spill along lanes | One sum per arrival | **Question**: build EC8's prices with it, or the hardship first and prices later |
| LR50 | (**built**, Radio 0.440.0) **What is told and what is lost**: her panel and the radio say what she carries, once known ("grain for Port X"); a ship robbed, taken or foundered loses her manifest to her port (`LivingEconomy.Robbed`, EC1); WB14's award is on what was really aboard | **Noticed by** the panel, the radio log | None per tick | None |

**Cost**: a manifest is five figures, saved with the ship; nothing runs while she sails. **What a next game needs**: a town's output and
need, in any unit.

#### Slice I2: the colony's coast station (LR51 to LR56)

**A hand-off for the session that builds it** (13 Dec 2026): [coast-station-handoff.md](../archive/coast-station-handoff.md), with its cards, its order and what to know first. Most of all: coasters already read the true sea 48 hours ahead, so LR52's forecast saves nothing until a skipper without one sees less. **The cards are answered** (13 Dec 2026, [the owner's answers](#traffic-at-sea-the-coast-station-slice-i2s-answers-13-dec-2026)): a skipper's own look of 12 hours, a weather radar that warns ships at sea (LR66, new), a mast of its own, the ports paying, a button to relay, AIS on the map and the scope, and MF's night sky wave modelled.

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| LR51 | **Marine MF** (a new band): the 2 MHz marine calling band and 518 kHz, by ground wave over the sea from the LFMF tables (`scripts/hf-tables.py ground`). **Physics sets the kit**: at 518 kHz a quarter wave is about 145 m, so a sending station is a tall top-loaded mast, a building of its own with real power, never a fitting; hearing needs only a whip | **Changes** where a coast station is worth building | Tables made once, offline | **Question**: one building that sends and hears both, or the mast as an upgrade of the existing one |
| LR52 | **Built** ([as built](#lr52-sea-forecasts-sent-to-ships-as-built-radio-04640)). **Forecasts sent to ships** (as NAVTEX [unverified: 518 kHz, a slot every four hours, a few hundred nautical miles]): the colony's station sends its sea forecast on a schedule; a coaster that hears it before sailing reads the **forecast** sea along her lane (`TileSea.WorstAhead` over the forecast's hours) as well as the sea now, so she waits in port rather than turning back. What it saved her port is measured as WF4's frost saving is, and **the ports pay for it** through the forecast trade (WF2 to WF6) | **Lets** the station lower ST3's storm losses, honestly measured. **Noticed by** the Ledger, the ports | One look per sailing within reach | **Question**: paid by the ports, or goodwill only |
| LR53 | **Ships on a chart** (as AIS [checked, `radio-reference-checks.md`: 161.975 and 162.025 MHz, inside the marine band we have; a Class A set sends 12.5 W; 20 to 30 nautical miles at sea, by antenna height]; **built**, Radio 0.460.0): a station with an AIS receiver finds every coaster within reach by the ordinary link sum and its aerial's height, with her name, port and course, on the world map and the radar's scope, **without a radar**. Raiders sail dark (LR57) | **Lets** a coast be watched cheaply. **Noticed by** the marine radar's scope, the panel | Folded into section H's two-hourly listen | None |
| LR54 | **Distress by DSC** [unverified: VHF channel 70; 2187.5 kHz on MF]: LR46's call is heard as a digital alert, by VHF within its reach and **by MF far beyond it** with LR51's set, so the incident's reach is the station's, not a fixed 30 tiles | **Changes** how far trouble is heard | The incident's look, unchanged in kind | None |
| LR55 | **Mayday relay**: when no convoy of the colony's can reach her in time, the station may **relay** her call: the coaster or friendly ship really nearest her that can take the sea is diverted; if she comes in time, the crew are saved and the colony gains goodwill for coordinating [A, less than a rescue]. With no ship near, nobody comes | **Lets** the colony save lives without a boat. **Noticed by** her side, the radio log | One look over ships at the call | **Question**: a button on the letter, or always relayed when the station hears it |
| LR56 | **The station's log**: what it sent, who heard, what it saved, on the Ledger | **Noticed by** the Ledger | None | None |
| LR66 | **The weather radar warns ships at sea** (the owner's answer on card 1, 13 Dec 2026, [chosen on card 1b](#traffic-at-sea-the-coast-station-slice-i2s-answers-13-dec-2026)): a weather radar on the coast station's mast sees the sea within its range [unverified: a few hundred km, about 8 tiles; real basis RD28's, a nowcast of where the weather is and a couple of hours ahead], and when rough sea lies on the lane of a ship at sea within it, the station warns her at once: she looks again now (in place of her next daily look) and turns back or runs on for the nearer shelter. Ties to the weather station's own radar (RD28, [weather-station.md](weather-station.md)) where that is built. **Built** (Radio 0.469.0 with Framework 0.678.0, [what differs](#lr66-the-weather-radar-warns-ships-at-sea-as-built-radio-04690): 12 tiles, a warning that reads 12 hours, a turn back costing by its hours) | **Lets** the colony keep ships at sea out of a gale. **Noticed by** the ships' ports, the radio log | One look over ships at sea within range, at each of the radar's looks | None |

**Cost**: the forecast is the one the colony already makes; a sending is a look over coasters in port within reach, every four hours.
**What a next game needs**: a forecast of the sea, and ships that read it.

##### LR51, marine MF, as built (Radio 0.457.0)

Built on the owner's "You may proceed" of 13 Dec 2026, with cards 2 and 6 as answered. **What it is**: two bands, a coast station that sends
on them and an upgrade that hears them. Nothing in LR51 yet sends to a ship or a town: the forecasts (LR52), the chart (LR53) and the alerts
(LR54) are what use it, so **in play it shows as the station and the bands on the radio pane**, and the night sky wave first shows with LR52.

- **The bands** (`Bands.xml`): NAVTEX, 518 kHz, and marine MF, 2182 kHz, both on the HF path and both `upgradeHearsOnly`: a station that
  gains one by an upgrade only hears on it (`RadioEndpoint.SendsOn`, which sends nothing there, so a two-way call on it never works; a
  broadcast's one-way hearing comes with LR52). The frequencies: 518 kHz "is used exclusively by the international NAVTEX system" (ITU
  [Radio Regulations](https://www.itu.int/pub/R-REG-RR-2024), 2024, Appendix 15); 2182 kHz is "an international distress frequency for
  radiotelephony" (the same, No. 52.189).
- **The coast station** (`CoastStation.xml`): a 2 by 2 building with a tall guyed mast, top-loaded by an umbrella of wires, and a hut with
  a desk. 1 kW: the IMO's [NAVTEX Manual](https://wwwcdn.imo.org/localresources/en/OurWork/Safety/Documents/Documents%20relevant%20to%20GMDSS/MSC.1-Circ.1403-Rev.2.pdf)
  (MSC.1/Circ.1403/Rev.2, sections 4.3.6 and 14.6) gives 250 to 400 nautical miles from "no more than 1 kW during daylight", with at least
  60% less at night; **the night cut is left out**, a simplification. Its aerial is counted 30 m high, the tables' tallest (a real mast is
  taller), at −1 dBi [A]. Its power, 400 W, is an average [A]. Its picture is one paid try (US$0.042), shipped for the first test and offered
  on the Picks page.
- **The MF receiver** (`Upgrades.xml`, on the base station, the radio terminal and the HF station): it hears by a **ferrite rod in its
  case** [A], so it needs no antenna on the coax and no picture (gear inside a case), at −25 dBi [A]. At MF the sky's noise is far above a
  receiver's own, and the link sum takes outside noise through a weak aerial's loss too (`NoiseFloor.ToInputDb`), so the figure barely
  moves what is heard. **Revised by the owner** (card of 14 Dec 2026, "An MF whip on a mast as well"; Radio 0.466.0): the rod is gone,
  and the receiver hears only through the **MF whip** (`PhobosRadio_UpgradeMastMfWhip`), a short active whip on a side arm of a radio mast
  on the station's coax, at −20 dBi [A], as the marine transceiver needs the marine antenna. Its picture is drawn by
  `assets/phobos-radio/compose_upgrades.py` from our own mast and feed box, as the mast's other antennas are: no paid try, though the card's
  option had said one (row 2497).
- **The ground wave** (`scripts/radio/ground_wave.py`, NTIA's LFMF, ITU-R P.368): 518 and 2182 kHz added, and the tables now reach
  **2,000 km** (700, 1,000, 1,500 and 2,000 km added), past NAVTEX's 400 nautical miles. 518 kHz over sea loses 88.7 dB at 500 km and
  142.2 dB at 2,000 km.
- **The night sky wave on 518 kHz** (card 6): [Rec. ITU-R P.1147-4](https://www.itu.int/rec/R-REC-P.1147/en) (2007, in force, 150 to
  1,700 kHz), worked out per path in game (`Physics/MfSkyWave.cs`, 12 tests), never rolled: the median every night. Its terms: the slant
  path over an E layer at 100 km, the latitude's absorption, the coupling loss (Lp), the sea gain at each end on the open sea
  (`TileSea.OnOpenSea`, Fig. 2 read by eye), the sunspot loss beyond 45 degrees, and the hourly loss by Appendix 1 from the midpoint's
  sunset and sunrise, capped at 30 dB at midday. **Our inference**: the field strength is turned into a loss by Lb = 141.97 − E +
  20 log f (MHz). It is used where it beats the ground wave. At 800 km over sea at 50 degrees, about 94.5 dB at night.
- **2182 kHz takes VOACAP's sky wave**: it lies within VOACAP's 2 to 30 MHz, so it joins the VOACAP tables (`hf_tables.py`; 11
  frequencies, VOACAP's most in one deck). **518 kHz takes only its noise from VOACAP** (the CCIR 322 fit spans 10 kHz to 30 MHz); its sky
  wave there was wrong, losing less by day than 2 MHz's, so it is never read, and **518 kHz is left out of the HF forecast** (the bands
  tab, the week's openings, the over-the-horizon radar), which is VOACAP's.

**Cost.** The ground-wave table grew from 62 KB to 95 KB and the VOACAP table from about 13.2 MB to 16.1 MB, shipped once, both read at
load as before. In play, a path on 518 kHz is P.1147's sum (a few logarithms and a sun's times), worked out and kept as every HF path is;
nothing runs until something works out a link on it. The MF receiver adds a short loop over a station's bands when its ends are made,
only for a station that has an upgrade comp.

**What a next game needs**: a band's sky-wave model is per band in `HfService.WorkOutPath`; another game's medium waves take the same
P.1147 sum and its own sea test in place of `TileSea`.

##### LR53, ships on a chart, as built (Radio 0.460.0)

Built on the owner's "Go ahead with LR53, ships on a chart" of 14 Dec 2026, with card 5 as answered (the world map and the radar's scope).

- **The AIS receiver** (`Upgrades.xml`, on the base station and the radio terminal, after the marine transceiver): figure `aisReceiver`. It
  hears through any end of the station that works the marine band, so the **marine antenna on the mast** is needed as for voice. Gear in the
  case, so no picture. Costs and work authored [A].
- **The ship's set** (`ShipAis.xml`): `PhobosRadio_ShipAisSet`, never on a map, as a town's radio is not; a Class A set's 12.5 W (M.1371-6),
  a 15 m mast and 2 dBi [A]. **The AIS mode** (`PhobosRadio_Ais`): 25 kHz (M.1371-6); 10 dB needed [A: GMSK at 9,600 bit/s in 25 kHz
  decodes at about 6 dB, and a real receiver's quoted sensitivity leaves a margin]; keyed 1% of the time [A].
- **Which ships send** (`Patches/SeaAis.xml`): the extension `ShipAisExtension` on the coaster's WorldObjectDef names her set. **A ship Def
  without it sails dark**: LR57's raiders and LR65's smugglers need only leave it out. Another mod's ship may add one the same way.
- **Heard one way** (`ShipAis.HeardAt`): the forward direction of the link sum, from her set to the station, at 0 dB or better; nothing is
  sent back, so the reverse never decides. **Nobody needs to listen**: the receiver decodes by itself, where a voice call needs an ear.
- **Found** (section H's two-hourly look): after the eye and the radar, before the marine voice channel, with a log line and a panel line of
  its own. While she is heard, her panel adds what she says (name, port, where she is bound) and her heading from the home's radar tracks.
- **On the chart**: each home's AIS picture (`AisPicture`, a sent picture) holds the ships it hears, each **civil** (known at first sight, as
  a civil aircraft's transponder makes it) and exact. **It is kept apart from `AnyEyes`**, which says a radar watches: raid and missile
  warnings ask that, and AIS is no radar. The world map's marks and the tracks ask `AnyPicture` instead, so a home with an AIS receiver and
  no radar has the ships on its world map, named, with speed and heading from the tracks. With a radar too, a ship the radar holds is named
  by her AIS at once (`Named`). A ship only AIS knows is never counted as on the radar (`RadarContact.Ais`).
- **The scale** (card 5's note): AIS is VHF, so it counts VHF's settled 1 km a tile (`decisions/radio-links.md`). Over the sea the link has
  margin to spare, so the radio horizon decides: about 40 km for a 30 m mast and her 15 m one, so **some tens of tiles**, where a real
  station hears 20 to 30 nautical miles. The squeeze is the world's, as for every VHF link between tiles. Homes farther than 40 tiles are not
  weighed [A], which spares the sums.

**Cost.** Nothing per tick. For each coaster (eight at most), one link sum to each AIS end of each home within 40 tiles, worked out again
only when she moves to another tile or a game hour has passed; a home's AIS ends are gathered again at most every 250 ticks. The radar
picture asks for the AIS picture every 250 ticks, and only for a home that has an AIS receiver; its tracks and the world map's marks read
what is kept. A home with no AIS receiver pays one look at its stations' upgrades every 250 ticks while its picture is asked for.

**What a next game needs**: the ship's set is a Def and a mod extension, and the hearing is the radio's own link sum; another game's ships
need a set Def and the extension on their Def, and its own world object in place of `WorldObject_PhobosShip`.

##### The sea replay, as built (14 Dec 2026, before LR52)

**Since LR52 the replay's own look is 12 hours, as the game's** (`lookHours`), and `forecastHours` gives the forecast heard in port; the figures
below were taken before, when its rules' look was 48 hours. What a forecast is worth now is in [LR52, as built](#lr52-sea-forecasts-sent-to-ships-as-built-radio-04640).

**What it is.** `python scripts/sea-replay.py` sails coasters over a save's whole past through the mod's own sea rules, so that what a change
to the skipper's look would do to ST3's storm losses is measured before LR52 makes it. It is the kit's replay command, as the economy replay
is (`config/replays.json`, "sea-voyages"): `scripts/sea-replay.py inputs` reads the save, and `tools/SeaReplay` compiles `SeaRule`,
`SeaVoyageRule`, `SeaLaneRule` and `TileRouteRule` straight from `src/PhobosFramework/Rules`, so no rule is written a second time. The gate
builds it ("build the sea replay"). `totals --set lookHours=12` puts the rule's own figures and the changed one side by side, every voyage
counted; `--sweep` and D'thorga Companion's What If page take its three figures (`lookHours`, `limitMetres`, `sailEveryHours`).

**How it sails.** The lanes are found as `SeaTraffic.Pick` and `SeaLanes` find them: trading towns within `seaTrafficRegionTiles` of a home
whose tile touches water (`TileSea.WaterFor`), each to every port within `seaTrafficTripTiles` of a side not hostile to it, by the game's own
lane search over the save's elevation and biomes. Every lane sails one coaster a day since the game began, hour by hour, as
`WorldObject_PhobosShip.LookAtSea` sails her: the wind of every past hour from the world's seed (`SeaWindPattern`, the seed worked out from
the seed string as the game does), her look before sailing every 6 hours and once a day at sea, waiting, turning back or pressing on by
`SeaVoyageRule.Decide`, and every hour out on the water in a sea above her limit counted as an hour caught out. Tile centres, headings and
distances are the game's own, from phobos-modkit's `planet` (kit 1.240.0, which added them for this).

**What it found in PG23** [measured, 14 Dec 2026; 79 quadrums, 19.7 years]:

- **PG23 sails no coaster at all.** No trading town within 30 tiles of Amber Anchorage touches water: the nearest coastal one, Assassin's
  Pond, is 35.6 tiles out, and its side sends no traders. So the game has never started a ship for this colony, which is why none is at sea.
- **So the measure is taken on the nearest real lanes**, with `--region 120`: Lindinis to Lycia and back (688th Logistic Division), 2,350
  voyages under the world's real weather. A region of 75 finds one way of it, and 200 finds no more.
- **A 12-hour look is eight times as dangerous** as today's 48 (which a lane this long cuts to about 44, by `HoursAhead`):

| Over the whole past, two lanes | 48 hours (the rule) | 12 hours | Change |
| --- | --- | --- | --- |
| Voyages caught out in a sea above her limit | 32 (1.4%) | 259 (11.0%) | +227 |
| Hours out in that sea | 53 | 2,564 | +2,511 |
| Voyages held in port | 1,112 (47%) | 724 (31%) | −388 |
| Hours held in port | 79,008 | 28,632 | −64% |
| Turned back | 13 | 89 | +76 |
| Pressed on past halfway into rough sea | 2 | 282 | +280 |

- **The look's whole range** (`--sweep lookHours`), as the share of lane-quadrums with a voyage caught out: 6 hours 89%, 12 hours 82%, 24 hours
  45%, 36 hours 9%, 48 hours 6%. The step is between 24 and 36 hours: a lane of a day and a half is safe only when the skipper sees its whole.
- **What it means for LR52** (agent's reading, owner to revise): card 1 makes her own look 12 hours, so ships sail into weather they cannot
  see, and are held in port far less. A forecast heard before sailing gives back the long look, and with it about 227 voyages and 2,500 hours
  in heavy sea over these 19.7 years on these two lanes: **that difference is what the station's forecast is worth**, and what LR52 measures
  and the ports pay for. It also gives back the waiting: at 48 hours nearly half of all sailings are held at least once.
- **The limit matters as much as the look** (`--sweep limitMetres`): lane-quadrums with a voyage caught out fall from 8% at 2 m to 1% at 6 m.
  Every coaster here is held to the rules' fallback 4 m (see below), so LR52's measure in play will differ by the faction's own boat.

**What it leaves out** (each a reason the game's figures will differ):

- **No harbour is sheltered**: the replay reads no landforms, so the extra a sheltered harbour adds to the limit (`LimitAt`) is never given.
- **Every coaster has the fallback limit**, 4 m (`SeaVoyageRule.FallbackLimitMetres`): her faction's typical boat (`SeaCallers.TypicalBoat`)
  is Vehicle Framework's, which the replay does not load.
- **Today's towns and sides for the whole past**: the save keeps no history of which towns were hurt, held or hostile years ago.
- **One coaster a day on every lane** (`sailEveryHours`): the counts are of voyages, not of the ships the game sends (two to eight near home).
- **Hour by hour**, where the game moves her every 250 ticks (a tenth of an hour): she reaches a tile up to an hour later.
- **The lake is the biome named `Lake`**, by its short hash in the save.

**Cost.** None in play: it is a tool. On PG23, gathering the history takes about 15 seconds once the save is indexed (3,283 water tiles read),
and each run of the rules about 5 seconds.

**What a next game needs**: its own `inputs` (its ports, its water and where each tile lies) and a runner compiling its own sea rules; the
replay command, the figures' sliders and the totals are the kit's.

##### LR52, sea forecasts sent to ships, as built (Radio 0.464.0)

Built on the owner's "Go ahead with LR52, forecasts sent to ships" (14 Dec 2026), with Framework 0.672.0, and three cards answered the same
day, each on the agent's lean: **caught out costs cargo**, **a free gale word, then a subscription**, and **no setting, a rules figure**.
Rows 2491 to 2494.

**What it is:**

- **Her own look is 12 hours** (`SeaVoyageRule.OwnLookHours`; card 1 of 13 Dec 2026). Before LR52 every coaster read the true sea 48 hours
  ahead, so a forecast could save nothing.
- **Every 4 hours the colony's coast station sends its forecast** (`seaForecastHours` in Rules.xml; NAVTEX's own slot, NAVTEX Manual §5.2.5).
  The forecast reads as far as the best harbour board on the home's map: 24 hours with the signal mast, 48 with the lit screen. **With only the
  chalkboard (12 hours) nothing is sent**: it sees no further than she does.
- **Who hears it**: a port within 70 tiles (`seaForecastFarthestTiles`, authored [A]) that the sending reaches, judged **one way**: the
  forward direction of the link sum, from the station's NAVTEX end to a ship's NAVTEX receiver (`PhobosRadio_ShipNavtexReceiver`: 1 W class,
  noise figure 10 dB, -10 dBi, 10 m; authored [A]), in the NAVTEX mode (300 Hz, 8 dB needed; FSK at 100 baud, ITU-R M.625-4).
- **A port that does not subscribe hears only a gale word**: the sending reaches it only when one of its ships in port would be held by the
  forecast where her own look would have sailed. A port that subscribes hears every sending.
- **A coaster in port that heard it reads the forecast's horizon** (`SeaVoyageRule.LookHours`) instead of her own. Where her own look shows a
  sea she could sail and the forecast does not, **the forecast held her** (`SeaVoyageRule.ForecastHeld`).
- **Caught out costs cargo** (card "Caught out costs cargo"): a coaster at sea in waves above her limit costs her port a quarter of her cargo
  (`seaCaughtOutShare` 0.25 [A], of her cargo's worth, or 150 silver where she carries no list), counted once a voyage, with the turned-back
  trips in the port's storm losses (`EconomyQuadrum.seaLost`). The loss is the port's economy only; her cargo is not reduced.
- **What a hold spared is that share**, measured from the true sea she would have met, never rolled. For a port that does not subscribe it
  brings goodwill and a thank-you, and once a year a letter asking for the forecast for a fee a year (`ForecastTrade.FeeOf`, the frost
  trade's). A port that subscribes adds it to the year's saving; at the year's turn it renews only while the forecast spared it something
  in the last two years (`ForecastTradeRule.Ends`). The forecast is the true sea, so it never misses.

**Cost** (performance first): every 4 hours, for each home with a working coast station and a board that reads past 12 hours, one link sum
per subscribing port and per home port of a ship in port (eight ships at most near home); for a port that does not subscribe, at most 12 sea
readings per ship in port to find a gale. Every hour, one sea reading per ship at sea, to find her caught out. A ship's sea look adds one
dictionary look. Nothing per tick, nothing on a map.

**Risk grade**: low. The losses fall on NPC ports' figures, never on the player's things, so no setting is given (card "No setting, a rules
figure").

**What the replay says it is worth** (`python scripts/sea-replay.py totals --set forecastHours=48 --region 120` on PG23; the replay's own look
is now 12 hours, the game's): on Lindinis and Lycia's lanes, 2,350 voyages over 19.7 years, a 48-hour forecast heard in port cuts the voyages
caught out from 259 to 37 (11.0% to 1.6%) and the hours in heavy sea from 2,564 to 68, and turns back 4 voyages where 89 were. **It holds 388
more voyages in port**, though (724 to 1,112), and for longer (28,632 hours to 79,008). As first built, each wait cost its port a whole
stormbound trip (75 silver), and by those figures a forecast left the ports about 14,400 silver worse off. **The owner's answer (card of 14 Dec
2026, "A wait costs by the hours held") makes a wait cost by its hours** (Framework 0.673.0, Radio 0.465.0): `seaHeldDayShare` 0.02 of her cargo
a day [A: roughly a small coaster's day of hire against her cargo's worth], by the hour, never more than half her cargo (the owner's card bh-held-loss-cap, 14 Dec 2026: a rich cargo costs more to hold than a trip
turned back, so the promise is worded by her cargo), and a wait no longer
counts as a stormbound trip. **With it, the agent's sum** (the replay's fallback cargo of 150 silver; waits by their hours, turn-backs at 75, a voyage
caught out at a quarter): without a forecast the sea costs these ports about 19,970 silver over the 19.7 years (waits 3,580, turn-backs 6,680,
caught out 9,710); with a 48-hour forecast about 11,560 (waits 9,880, turn-backs 300, caught out 1,390). **The forecast saves them about 8,400
silver**, some 430 a year on two lanes. The option's own wording had guessed a quarter of a turned-back trip a day; by that figure a forecast still
cost the ports more than it saved, so the agent chose the day-hire figure, labelled authored, for the owner to revise.

**Limits** (simplifications, labelled):

- Ports hear it only in port: a ship at sea is LR66's, the weather radar's warning.
- The forecast's horizon is the home's best board, not the board nearest the station.
- "Caught out" is read from her place now, once an hour, not along the hours between.
- The sending is judged by the link sum at its hour (`LinkBudgetService.EvaluateWorld`), whatever that holds for the hour of day.

**What a next game needs**: the rule parts (`SeaVoyageRule.LookHours`, `ForecastHeld`, `ForecastTradeRule`) are game-free; a next game needs its
own ships, its own way of reading the sea along a lane, and a one-way hearing from its radio.

##### LR66, the weather radar warns ships at sea, as built (Radio 0.469.0)

Built from the [hand-off](../archive/lr66-weather-radar-handoff.md) on 14 Dec 2026, with Framework 0.678.0, on five cards answered the same day
([the answers](#lr66-the-weather-radar-the-answers-14-dec-2026)). Rows 2509 and 2510.

**What it is:**

- **An upgrade of the coast station**, the **weather radar** (`PhobosRadio_UpgradeCoastWeatherRadar`; its figure `weatherRadar`): a white
  radome on a short lattice tower beside the station's pad, after radar research. Costs and work authored [A]: 150 steel, 6 components,
  4,000 work, construction 7. Its picture is a paid edit of the station's own master (card C), cut as an overlay in the station's frame
  (`CoastStationRadome.png`, US$0.049).
- **It sees 12 tiles** (`SeaVoyageRule.RadarTiles`; card D, "half NAVTEX": half of NAVTEX's 400 nautical miles at 30 km a tile, about
  370 km). A real weather radar reads rain to 460 km and the wind in it to 230 km (NEXRAD), so the owner's reach lies between.
- **Once an hour** (`SeaVoyageRule.RadarLookHours`; a real radar sweeps every 5 to 10 minutes), for each ship at sea and outward within 12
  tiles of the home, not yet warned this voyage, it reads the sea on her lane ahead, **only at the places within its reach**, for the next
  12 hours (`SeaVoyageRule.WarningAheadHours`; card E, "Radar now, forecast 12h": the radar shows the weather now, the warning carries the
  station's forecast, as real coast stations send gale warnings from forecasts). Where that sea is above her limit and she hears the station
  on NAVTEX, judged **one way** as LR52's sending is, **she is warned**.
- **Warned, she looks now** (card B, "look first", `WorldObject_PhobosShip.Warn`) and makes for the nearer port by `SeaVoyageRule.Decide`:
  back home before halfway, on past it. Her logbook says she was warned; the radio log says what the radar saw and what she did. Once a
  voyage, so a ship running on is not warned every hour.
- **What it costs her port** (card A, "Cost by hours lost"): turned back by a warning, she is told home by her hours back
  (`SeaTrade.WarnedHome`, `EconomyRule.WarnedBackLoss`): `seaHeldDayShare` 0.02 of her cargo a day, by the hour, never more than half
  her cargo, as a wait in port costs. **Such a turn back is not counted as a stormbound trip**; one her own daily look calls still is.

**The four questions.** **Lets** the colony keep ships already at sea out of the weather. **Stops** nothing. **Changes** what a coast
station is worth to ports beyond its forecast's subscribers. **Noticed by** the ships' ports (their sea losses on the Ledger), the radio log
and the ship's own logbook.

**Cost** (performance first): once an hour from the sea traffic's existing tick. With no radar, a look over each home's stations that the
radio net already holds, only once a ship near home is at sea. With one: for each ship at sea (eight at most) one distance, then for one in
reach at most six sea readings, and only where the radar sees rough sea one link sum to each of the home's coast stations. Nothing per
tick, nothing on a map.

**Risk grade**: low. Its losses fall on NPC ports' figures, never on the player's things, so no setting is given, as for LR52.

**What the replay says it is worth** (`python scripts/sea-replay.py totals --set radarTiles=12 --set radarAtPort=1 --region 120` on PG23, the
same lanes as LR52's: 2,350 voyages over 19.7 years). Measured from PG23's own home, the radar sees none of these lanes (they start 35 or more
tiles away), so the run stands a station at each lane's home port (`radarAtPort`), as if a colony stood there. **At the hand-off's 2 hours
ahead, a radar's own nowcast, it saved no voyage**: 20 warned, all turned back, the caught-out count unchanged at 259, about 18 silver worse
off: by the time a radar sees a gale, it is on her. 6 hours saved 3; **12 hours (card E) saves 68**: caught out 259 to 191 (11.0% to 8.1%),
hours in heavy sea 2,564 to 1,230, 142 warned, all turned back, 1,284 hours back. **The agent's sum** (as LR52's: cargo 150, waits by their
hours, own turn-backs at 75, warned ones by their hours, caught out at a quarter): the sea's cost falls from about 19,970 silver to about
14,950, **about 5,000 saved**, some 255 a year on two lanes. **With LR52's 48-hour forecast heard in port as well**, it adds little: caught
out 37 to 35, 28 warned, about 140 saved. So the radar's worth is to the ships of ports that do not hear the whole forecast: a port that
does not subscribe hears only a gale word for a ship in port.

**Limits** (simplifications, labelled):

- **A weather radar sees rain and the wind in it, not waves**: the warning reads the sea the rules give (`TileSea`), a gameplay
  simplification.
- The reach is from the home's tile, not the station's place on the map, and only a ship whose own tile is in reach is looked at.
- The radar's power is left inside the station's own average draw (400 W).
- A warning that spared her cargo brings no goodwill or letter, unlike LR52's held ship; a next step if wanted.
- Warned once a voyage: a ship that runs on past halfway is not warned again.

**What a next game needs**: the rule parts (`SeaVoyageRule.RadarTiles`, `WarningAheadHours`, `RadarWarns`; `EconomyRule.WarnedBackLoss`) are
game-free; a next game needs its own ships at sea, a way of reading the sea along a lane within a reach, and a one-way hearing from its radio.

#### Slice I3: sea raiders, blockades and smuggling (LR57 to LR61, LR65)

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| LR57 | **Raiders at sea**: ships of a hostile faction with a port of its own, sailing out on the busiest lane near it (by the trade it carries, not dice), taking the coasters they really meet on the same tile: her manifest lost (LR50), her crew taken, the radio hearing "being boarded" where a station is in reach. **They never sail at the colony or its convoys of their own will**; meeting one, they sheer off. Raiders send no AIS (LR53): the radar and the eye find them | **Lets** the sea be dangerous for others. **Noticed by** the radio, the radar | Section H's hourly look, a few more ships | **Question**: their own count setting, or within section H's |
| LR58 | **Meeting a raider**: a convoy of the colony's on her tile may attack her under LR44's rules (goodwill, her friends told); one that takes her frees the crews she holds [A] | **Lets** the colony hunt pirates | As LR44 | None |
| LR59 | **Escorts for a fee**: where raiders are known on a lane, a port of a friendly faction asks for an escort (a letter, a request on the marine channel); a convoy that sails with her to her port of call is paid on arrival [A, a share of her manifest]. A raider meeting an escorted coaster sheers off | **Lets** the colony's boats earn by protection | One look per ask | None |
| LR60 | **Blockades in war** (`FactionWars.AtWar`): a side at war with a port within reach of its own posts a picket off the enemy's port, a ship that stays; coasters to and from it turn back or are taken, and its sea trade dries up, **measured from what did not arrive**. The picket goes when the war ends. **Never starts, lengthens or ends a war**, and with no list of wars, no blockades | **Changes** what a war costs a port. **Noticed by** the Ledger, the radar | One look a day per war | **Coordinated with the client-states and wars work** before it is built |
| LR65 | **Smuggling** (the owner's answer of 13 Dec 2026 on LR48's card: "with enemy/warring factions, we could perhaps introduce smuggling too"): where a port at war needs a hold badly enough [A, a need above a line], a coaster of a faction at war with it may still sail there, dark (no AIS, LR53), and her trade pays more [A]; a picket (LR60) or a raider that meets her takes her, and her side hears of it. The colony's own boats may smuggle too, at the goodwill cost LR61 names. Never a war started or ended | **Lets** war be traded around. **Noticed by** the radio, the Ledger | One look per sailing | **Question**: how much need opens a run; whether the colony is told of smugglers it finds |
| LR61 | **Running a blockade**: a convoy of the colony's may trade at a blockaded port, at a goodwill cost with the blockading side if seen, and is paid more for it [A]; or break it by taking the picket (LR58) | **Lets** blockade running | None per tick | None |

**Cost**: raiders are ships like coasters, under a count; a picket is one ship that stays. **What a next game needs**: hostile ships
and a list of wars.

#### Slice I4: distress beacons heard through satellites (LR62 to LR64)

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| LR62 | **A ship's beacon** [unverified: as an EPIRB on 406 MHz, as the Cospas-Sarsat system hears them]: a coaster's beacon goes off when she founders or calls a Mayday; it is heard **only where a satellite with a beacon receiver** (a new payload kind of the satellite kit, `PhobosSpacePayload`) is over her and a ground station of the colony's (`GroundStations`) hears the satellite, by the kit's own orbits | **Lets** trouble be heard anywhere on the sea | One look per beacon, at its satellite's passes | **Question**: whose satellites: only the colony's, or a world network any faction keeps (as the real one is shared) |
| LR63 | **The fix**: a low satellite fixes her by Doppler to within a few kilometres after a pass [unverified]; a higher one at once. On the world map, a mark on her tile | **Noticed by** the world map, a letter | None | None |
| LR64 | **What it lets**: a beacon heard far beyond the radio's reach brings LR55's relay to any ship near her, and LR46's rescue to a convoy that can reach her | **Lets** satellites save lives. **Noticed by** her side | None | None |

**Cost**: a beacon exists only while a ship is in trouble or lost; a pass is the kit's own sum. **What a next game needs**: satellites
that hear a place.

#### Traffic at sea: cargo, slice I1 as built (Radio 0.440.0)

**The owner's answers** (13 Dec 2026, by card in the session) [O]:

| Card | Offered | The owner's answer |
| --- | --- | --- |
| Her hold (LR47) | **Figures, made at meeting** (the agent's lean) · Her port's own stock | **Figures, made at meeting** |
| Why she sails (LR48) | By need alone (the agent's lean) · Own side first, then need | **"By need alone, and with enemy/warring factions, we could perhaps introduce smuggling too."** → LR65, in slice I3 |
| Prices (LR49) | **Hardship first, prices later** (the agent's lean) · Build EC8 with it | **Hardship first, prices later** |

**Built 13 Dec 2026** (Radio Framework 0.440.0 with Framework 0.652.0; test rows 2420 to 2423). What differs from the rows above:

- **The rule** (Framework core, `CargoRule`, `CargoManifest`, tested): a hold is five figures in silver by kind, in an ordinary mix of
  **35% food, 25% raw goods, 25% made goods, 5% medicine, 10% weapons** [A]. Its size is an ordinary arrival's silver (`arrivalSilver`, 150),
  times **1 + twice the port's gap from trend** [A], held to **a quarter and twice** [A]; its food by the port's last kept harvest share (up
  to twice the ordinary [A]), the rest of the hold making up the same total.
- **Why she sails** (Radio, `SeaTraffic.Pick`): each port in reach is weighed by its **need** (her food times its want of food, 1 less its
  last harvest share, plus her whole hold times its hardship above 1, the loans' figure); the neediest first, then the one her port traded
  with least lately, then the nearest, then by id. The first **three** in that order are tried for a lane [A]. **Her port is still drawn**
  among those near a home, as before: the owner's card was about where she goes.
- **Her goods** (Framework core, `SeaCargo`): made the first time anyone trades with her, boards her or she calls at a jetty, by a virtual
  `MakeGoods` on the road traveller: the game's trader stock of her kind for its silver and animals, its goods replaced by **up to three goods
  of each kind** her trader deals in (any trader's, where hers deals in none of that kind), of her people's technology, sharing the kind's
  silver; **at most 20 things of a good** [A]. Which goods is drawn from her id, so she always carries the same; how much of each kind is never
  drawn. Once made, her hold is what is aboard, counted back into figures (`Reckon`), so what was bought, sold or taken counts. A caller from
  the traffic brings the same hold to the jetty, and **sails on with what her skipper carried away**.
- **Her arrival** counts her hold's silver as the trade by sea (in place of the ordinary 150), and **her food lands** (`LivingEconomy.FedBySea`):
  half of it [A, `seaFoodRecovery`, as the colony's supplies], **never more than the port's harvest fell short** (its people, 4 silver of
  harvest each, its want of food), counts in its next output as recovery, with a cause of its own (**Fed by sea**; the almanac's year name
  **the Grain Ships**). Nothing where its harvest was ordinary: there it is trade only.
- **Lost or taken**: boarded, her port loses her hold as it was before it was taken; foundered, as it is (`LossValue`). A ship from before has no
  figures, and counts 150 as before.
- **Told**: her panel's "Her hold" line, and a radio log line when she is found.
- **Not built**: prices by goods kind (EC8, the owner's "prices later"); smuggling (LR65, in I3).
- **Cost as built**: five figures saved on each ship; at a new trip one look over the ports in reach and at most three lane searches (each kept
  for the session); goods made once per ship, at a meeting; food landed is one sum per arrival.

#### Traffic at sea: the coast station, slice I2's answers (13 Dec 2026)

**Seven cards, answered by card in the session on 13 Dec 2026** [O]: the five the [hand-off](../archive/coast-station-handoff.md#ask-the-owner-first-the-cards)
listed, and two that followed from reading the code. Every option offered is kept, the answer in bold and first.

**What reading the code showed first** [code]: a coaster looks ahead for **the hours left of her trip**, at least 6 and at most 48
(`SeaVoyageRule.HoursAhead`), not always 48. She sails about **one tile an hour** (a walking caravan's 12.1 tiles a day, `radioTraderTravelFactor`
1.5, twice over by `seaTrafficPace`), on trips of up to 25 tiles apart, so a trip takes roughly 5 to 40 hours. A look of 12 hours of her own
misses most of a long trip's sea, so a forecast has something real to save. **The economy replay cannot measure it**: it replays harvests and never
sails a coaster, so a sea replay (the same `SeaRule` over the save's past, for real lanes) is built before LR52 to measure ST3's storm losses
before and after.

| Card | Question | Options offered | The owner's answer |
| --- | --- | --- | --- |
| 1 (LR52) | What does a skipper see without the colony's forecast? | **Her own 12-hour look** (the agent's lean: with the colony's forecast she reads as far as its harbour board reads) · Each port's own look, by its tech and radio mix, the colony's forecast filling in for ports with none · Keep the 48 hours; the forecast earns goodwill only | **"Own 12-hour look and perhaps with the addition of a weather RADAR fitting, there's further room for improvement here where appropriate."** → card 1b and LR66 |
| 1b (LR66) | What should a weather radar add to the coast station's forecast? A weather radar shows where the weather is now and a couple of hours ahead, within a few hundred km (about 8 tiles, unverified) | **Warn ships at sea** (the agent's lean: the station warns ships within its range at once, and one at sea looks again and runs for shelter, instead of waiting for her next daily look) · Longer forecast hours (past 48; simplest, but a radar shows rain now, not days ahead) · Wider forecast reach (without a radar the colony forecasts only its own waters; the radar widens it along the lanes) | **Warn ships at sea** |
| 2 (LR51) | One building or an upgrade? | **A coast station mast of its own** (tall, top-loaded, real power; sends on MF), and a receive-only MF set as an upgrade any radio station can take (the agent's lean) · Sending on MF as an upgrade of the existing radio mast | **A mast of its own, and the MF set as an upgrade** |
| 3 (LR52) | Who pays for forecasts? | **The ports, through the forecast trade** (WF2 to WF6: a share of what was really saved, measured as WF4 measures the frost saving; the agent's lean) · Goodwill only | **The ports, through the forecast trade** |
| 4 (LR55) | How is a Mayday relayed? | **A button on the letter**, which calls the best colonist to a desk (`RadioDeskCall`; the agent's lean) · Always relayed when a station of the colony's hears it | **A button on the letter** |
| 5 (LR53) | Where are AIS ships shown? | **The world map and the radar's scope both** (as real ships lay AIS over radar; the agent's lean) · The world map only | **The world map and the radar's scope** |
| 6 (LR51) | MF by night: the sky-wave tables (VOACAP) are for HF only. Does night sky wave on MF matter? | **Model the night sky wave** (an MF sky-wave model, for example ITU-R P.1147's method [unverified until read], made offline once, before LR51) · Ground wave only, day and night, labelled as a simplification (the agent's lean: over sea the ground wave alone reaches hundreds of km) | **Model the night sky wave** (not the agent's lean) |

**What the answers change in the rows above**: LR52's skipper without the forecast reads only 12 hours of her own [O]; LR66 is new, in slice I2's table; LR51
gains a night sky-wave model for MF, built before the band. **Setting expected** [A]: how often the station sends, every four hours by default.

#### LR66, the weather radar: the answers (14 Dec 2026)

**Five cards, answered by card in the session on 14 Dec 2026** [O]: the four the [hand-off](../archive/lr66-weather-radar-handoff.md#ask-the-owner-first-the-cards)
listed, and one that followed from the sea replay. Every option offered is kept, the answer in bold and first.

| Card | Question | Options offered | The owner's answer |
| --- | --- | --- | --- |
| A | What should a warning save, when turning back costs a whole trip (75) and being caught out a quarter of her cargo (about 37.5)? | **A turn back on a warning costs by the hours lost** (the agent's lean, as the owner's wait answer) · She shelters in place, holding until it passes, costing by the hours held · Leave the figures: a warning that turns her back costs the trip | **Cost by hours lost** |
| B | Past halfway she runs on today. Should a warning change that? | **Nearer port, look first** (the agent's lean: past halfway she runs on, as now, but looks first) · No change: the warning only moves her look earlier | **Nearer port, look first** |
| C | The radar's picture on the coast station | **A radome on a short gantry, drawn by script** (the agent's lean) · A paid try on the station's picture, one try, offered on the Picks page | **A paid try on Picks** (not the agent's lean) |
| D | Its range. Sources: NEXRAD's wind to 230 km, rain to 460 km; the Bureau's best 5 to 200 km; a tile is 30 km | **8 tiles, 240 km** (the agent's lean) · 7 tiles, 210 km · The station's MF reach | **"How many tiles would it be for half of MF's average expected reach?"**, then, of 12 tiles (half NAVTEX's 400 nautical miles), 9 (half the average with 2182 kHz's 200, the agent's lean) and 6 (half 2182 kHz's): **12 tiles, half NAVTEX** |
| E | The replay: a radar seeing its sourced 2 hours ahead saves nothing. What should a warning read? | **Radar now, forecast 12 hours** (the agent's lean: 68 of 259 caught-out voyages saved) · The radar's own 6 hours (3 saved) · The sourced 2 hours (saves nothing) · Set LR66 aside | **Radar now, forecast 12h** |

## Rules it must keep

- **Cheap.** The radio's first rule is performance. A flight or a missile of ours is a start, an end and two times, and nothing moves it. Counts have a limit. Nothing is worked out while no radar, radio or window asks.
- **Honest.** What the radar shows is there, by the same sums as a raid. Nothing is drawn for looks.
- **No second war.** Where RimPacts or the missile mod does a thing, we show it and report it, and do not run ours beside it.
- **Nothing needed.** It works with the game alone. Each mod is a tie-in.
- **The player's links are safe** (LR5).

## The owner's answers

Given on D'thorga Companion's Decisions page on 4 Dec 2026, with every option as it was offered. **Bold** is the choice.

| Question | Offered | The owner's answer |
| --- | --- | --- |
| Should towns' radios change as the years go by? | Yes, as events (the agent's lean) · Only by what you do · No, fixed for the game | **In their own words:** "Yes, as events, and by what you do as well. Maybe trade or gifts can affect the outcome too?" → LR3, LR4, LR29 |
| Missiles between enemy factions: whose are they? | **Both** (the agent's lean) · Only with that mod · Only ours | **Both** → LR12 |
| Can towns be lost for good in other factions' wars? | A setting that starts off (the agent's lean) · A setting that starts on · Never | **In their own words:** "Depending on the mods you have, as a soft-dependency, like the ones I have, they should be able to change hands by default but when it comes to being wiped off the map, that itself is by default, strictly off." → LR14, LR30 |
| From the station's questions: which part comes first? | On the air, small (the agent's lean) · The studio at once · Tapes first · **The region's towns first** | **The region's towns first** → [the order](#an-order-of-slices) |
| From the station's questions: what does one fan stand for? | **One person in a town** (the agent's lean) · A share of each town · Points | **One person in a town**, and: "I have a feeling this might be due to mods I have, but on my global map and when you enter the settlements too, you have things like the following: * Metropolis (industrial) * Modern village (industrial) * Vicus (VFE Classical) * Large Town (industrial) And so on and so forth. We should absolutely take advantage of this, even as a soft-dependency." → LR28 |

### The question that was withdrawn

Asked the same day, and taken back when the owner's play showed that its first half does not happen in their game.

| Question | Offered | What the owner said |
| --- | --- | --- |
| Other mods wipe out towns by their own rules. What should we do about it? | Leave them alone, and tell the story · A setting for RimPacts' razing, off (the agent's lean) · The same setting, on · A setting for razing and for missiles | "Like, not even strategic nukes wipe towns off the map. I feel we're cheating players especially if we do that." Then, on nukes and on razing, the words quoted [above](#what-becomes-of-a-beaten-or-a-nuked-town). → LR14, and **nothing to build against other mods** |

If a town is ever seen to vanish in play, that is the time to ask again, with the case in hand.

## An order of slices

**One order for this record and [the radio station](../radio/radio-broadcast-station.md)**, remade after the owner's answer that the towns come first. The order after the first is the agent's [A]. Each slice waits for the owner's word, and ends in something to play with.

| Slice | Rows | What it gives |
| --- | --- | --- |
| 1. **Towns of their own** | LR1, LR2, LR5, LR28, and the list of who asks the faction | Each town has a kind, a size and a mix of radios, found out by listening. Everything the radio does today follows |
| 2. **Towns with a history** | LR31 (built, 0.201.0), LR3, LR4, LR29, LR30 (built, 0.208.0) | Towns have a past, told piece by piece. Masts fall and are mended; trade and gifts buy radios; a town that is conquered still answers, differently |
| 3. **On the air** | Station: BR1, BR6 to BR11, BR13, BR15, BR32, BR33 | The desk's broadcast upgrade. Your people and crews listen, **and so do the towns, from the first evening**, since they are ready for it |
| 4. **The sky** (built, 0.213.0) | LR6 to LR9, LR11 to LR13, LR16 | Flights on the scope and the air band, and crossfire between enemies. Together, because blips with no story would be ignored after a week |
| 5. **The studio** | Station: BR2 to BR5, BR12, BR14, BR16 to BR23 | Rooms, gear, programmes, two hosts; callers from your own people and from towns, on what each of them has |
| 6. **Tapes** | Station: BR24 to BR31, BR40 | Sessions, the archive, the station that plans itself |
| 7. **The storyteller's beats** | LR17 to LR19, LR10, LR14, LR15 | The whole thing in step with the story you chose: rescues, fates, wrecks |
| 8. **The world listens** | Station: BR34 to BR37; LR20 to LR23 | Fan clubs and visitors, goodwill, trade by air, taller masts, music across front lines |
| 9. **Machines on the air** | Station: BR41, BR42, BR49 | A subpersona, then a persona with a will |
| 10. **The wide world** | Station: shortwave and satellites, BR38, BR39 | The planet, and those who listen for other reasons |
| 11. **Traffic on the ground** (designed 9 Dec 2026; built whole, LR38 last in 0.357.0) | LR32 to LR35 first; LR36 to LR38 after | Trader caravans as real world objects on the roads, found out by radio and radar, with a panel; then habits, meetings and ties |
| 12. **Traffic at sea** (designed 11 Dec 2026; built whole by 13 Dec 2026) | LR39 to LR46 | Coasters as real world objects on sea lanes, found out by the marine radar and the marine channel; the sea's weather deciding; meetings at sea; ships that call drawn from them; the economy's trade by sea fed |
| 13. **Cargo and the coast station** (designed 13 Dec 2026; I1 built in Radio 0.440.0) | LR47 to LR65: I1 cargo first, then I2 the coast station, I3 raiders and blockades, I4 beacons | A hold that is her port's own; forecasts, a chart and distress from the colony's station; pirates and blockades among others; beacons heard by satellite |
| On their own word | LR24 to LR27, BR43 to BR48 | The speculative ones |

**Slices 1, 2 and 4 need no bought picture.** Slice 3 needs a rec-room set, and may begin without it.

## Cost

| Part | When it costs | What |
| --- | --- | --- |
| A town's mix | Once each, when first asked | A seeded draw. How many towns the owner's world has was not counted; one faction of it has had over 80 |
| Flights | As built, each radar look: every 30 ticks while the scope or the world map is open, every 250 otherwise (60 while a missile is up) | One place worked out for each flight in the list, a dozen at most |
| Background life | Once an hour | One draw |
| A beat | When the storyteller picks it | One look over the factions |
| Towns' states and savings | Once a day, and when a trade or a gift ends | As built, three passes over the towns, a few figures each |

It is to be measured with `scripts/perf.py` before it is called cheap, and that asks the owner first.

## Where code would go

- **In the Radio Framework**: the mix (beside `SettlementRadios`, whose questions stay), and the flights as one more `IRadarTargetSource`.
- **In the Framework's core**: what is going on between factions, and the beats as incidents, since nothing in them is about radio. A world component that other mods of ours can read.
- **In tie-ins**: Custom Base Framework's town kinds, RimPacts' wars, and the missile mod's strikes. All read only. The change of owner needs no tie-in: it is the game's own.
- **Pictures**: none for this record's own slices (1, 2, 4 and 7). Contacts are drawn in code already.

## Limits and unknowns

- **Every figure is the agent's** and stands for revising in play.
- **The missile mod was read in its 1.6 build** of October. The owner plays 1.7, where it runs without declaring it. Read it again before a tie-in.
- **A strike on a town with no map open** has not been seen by the owner. By the missile mod's 1.6 code the town goes. If so, it is that mod's rule, and our radio would tell of it as any silence.
- **RimPacts changes often.** Its list of wars is public in its code today, which is not a promise.
- **Custom Base Framework's method was read in an older build** than the one installed; only its name was found in the new one. Keep the mod's files in the assembly archive when the tie-in is written.
- **A town's kind may be drawn again** when its faction's level changes, or its owner. So the kind is asked for, and what is ours (savings, radios, fans) is kept by us. Fans above the people of a smaller town would leave slowly.
- **A world that is too busy is worse than an empty one.** How many flights and beats feel right can only be found in play.
- **What counts as a region** (about 40 tiles round each colony) is a guess, made for the station's reach and the radar's.
- **No mod was found that shows a world by what you built to see it.** That was not searched for properly, so it is an impression and not a finding.

## Links with other records

- **[Mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X40: a town's own cells used by its leave, where the region's towns have them.
- **[Mail that answers back](../archive/radio-mail-answers.md#c-the-new-features-in-the-mail)** (7 Dec 2026, design only): towns that write what really happened to them, with answers that mend them (MA17, MA18: the letters of LR13 and LR14); listeners who write, and mail that feeds the news (MA36, MA37: LR20 to LR23); a fate told by mail (MA38). Each says which slice here it waits for.
- **[Dispatches](../archive/faction-dispatches.md)** (4 Dec 2026): help and goods one faction sends another, with or without you at either end. What may happen to them on the way (FD20 to FD24) is built in part in Framework 0.458.0, for anything here that flies: the sites and the sums (`Skies`), and **the storyteller's say in trouble that is not on its own list (`StoryMercy`), which LR17 and LR18 should use**. **LR10's place exists** (0.459.0, `CrashSites.Make`): what is left of LR10 is the distress call and why it fell. [The way there](../archive/faction-dispatches.md#the-way-there-and-what-is-on-it).
- **[How things changed](../archive/history-views.md)** (5 Dec 2026): what the radars remember, trails, and what is planned for towns, links, prices and the log.
- **[The radio station](../radio/radio-broadcast-station.md)**: what towns hear, and who rings in.
- **[Life on the air](../archive/radio-life-on-the-air.md#rn32-each-settlements-own-kit-built-radio-0770)** (RN32): towns' kits as they are.
- **[Radar and air defence](../signals-and-defence/radar-and-air-defence.md#part-2-what-a-radar-tells-the-colony)** (RD8, RD9): contacts, and friend or foe. Our own air defence, when it comes, must not shoot down the Thursday shuttle.
- **[Radio advice and relays](../radio/radio-advice-and-relays.md#relays)**: with a mix in every town, a relay that changes bands is worth more, and a town out of reach on one band is in reach on another. It needs nothing new of them.
- **[HF across the planet](../archive/radio-hf-planet.md)**: main stations keep their strong HF set, so every faction with HF keeps a voice far away.
- **[Electronic warfare](../signals-and-defence/electronic-warfare.md)**, **[striking another map](../archive/cross-map-strikes.md)** and **[working boats](../boats-and-submarines/working-boats.md)**: jamming, strikes and ships of other factions are the same world.

## Who chose what

- **[O]** Being in tune with the storytellers; towns with mixes of their own; local aircraft traffic by the radar you have; missiles between enemies; the feel, and that it is wanted soon. From the answers: towns first; radios that change by events and by the player, with trade and gifts; crossfire from both sources; towns changing
  hands by default and never wiped out, not even by a nuclear strike; what becomes of a nuked town, as seen in play; the kinds of towns the mods give, as a soft tie; a past for every town, and the five points agreed for it.
- **[A]** A record of its own; every row's shape, figure and default; finding out by listening; what is in use never being cut; light tracks; beats as world incidents; the speculative rows; the order after the first slice; how many people each kind of town has; savings towards a radio; what becomes of a conquered town's voice; every chance, price and time of slices 2 and 4, and slice 4's two settings' defaults (some flights, and crossfire on, as the rows said); and the two settings' defaults but that following new owners is on, which is the owner's; what a nuked town is like on the air; no setting that wipes towns out; every happening, its words and chances; who tells and how often; one readable line a town, with no compression.

## Commands to run again

```text
python scripts/query-code.py show Storyteller.MakeIncidentsForInterval --in full
python scripts/query-code.py outline StoryWatcher_Adaptation --in full
python scripts/query-defs.py show IRBM_AIFactionStrategicMissileStrike
python scripts/mod-settings.py --mod "*irbm*"
python scripts/query-defs.py sql "SELECT def_name,label,load_folder FROM def_view WHERE wins AND def_type LIKE '%SettlementPlanDef'"
python scripts/query-defs.py show CBF_Plan_Metropolis
python scripts/query-patches.py who "SettlementDefeatUtility.IsDefeated"
grep -rn "SettlementRadios\." src --include=*.cs
```

**Linked from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): a town's sickness as a kept fact, remembered. That record's cards were answered on 24 Dec 2026; rows here change with the slice that builds them.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (5 Dec 2026):** slice 1, towns of their own (LR1, LR2, LR5 and LR28), is built, on the owner's "Go for slice 1, Towns of their own" (Radio Framework 0.199.0 with Framework 0.446.0); [what differs from this design](#slice-1-as-built-4-dec-2026). **Slice 2, towns with a history, is built**: what towns remember ([LR31](#what-towns-remember-lr31-built-in-radio-02010), Radio Framework 0.201.0), and how they change (LR3, LR4, LR29 and LR30, Radio Framework 0.208.0; [what differs](#slice-2-as-built-radio-02080-5-dec-2026)). **Slice 4, the sky, is built** (LR6 to LR9, LR11 to LR13 and LR16, Radio Framework 0.213.0 with Framework 0.461.0, on the owner's "Go for the sky"; [what differs](#slice-4-the-sky-as-built-radio-02130)). **Traffic on the ground** (LR32 to LR38, slice 11) was designed on 9 Dec 2026 from the owner's cards; **its first part, LR32 to LR35, is built** (Radio Framework 0.350.0 with Framework 0.556.0, on the owner's word of 9 Dec 2026; [what differs](#slice-11-first-part-as-built-radio-03500)). **LR36, habits and absences, is built** (Radio Framework 0.352.0; [what differs](#lr36-habits-and-absences-as-built-radio-03520)), and **LR37, meeting them** (Radio Framework 0.354.0 with Framework 0.558.0; [what differs](#lr37-meeting-them-as-built-radio-03540)), and **LR38, the ties** (Radio Framework 0.357.0 with Framework 0.561.0; [what differs](#lr38-the-ties-as-built-radio-03570)): slice 11 is built whole. **Traffic at sea** (LR39 to LR46, section H) was designed on 11 Dec 2026 on the owner's word, for the living economy's ST4; its four questions were answered the same day, and **its first slice, ships that sail (LR39, LR40, LR43, and LR41's coast watch), is built** (Radio Framework 0.397.0 with Framework 0.612.0; [what differs](#traffic-at-sea-slice-1-as-built-radio-03970)), and **its second, seen and weathered (LR41 whole, LR42)** (Radio Framework 0.399.0 with Framework 0.614.0; [what differs](#traffic-at-sea-slice-2-as-built-radio-03990)), and **its third, met and calling (LR44, LR45)** (Radio Framework 0.400.0 with Framework 0.615.0; [what differs](#traffic-at-sea-slice-3-as-built-radio-04000)): LR39 to LR45 are built. LR46 waits on its own word. **Slice I2's first row, LR51, marine MF, is built** (Radio Framework 0.457.0 with Framework 0.665.0; [what differs](#lr51-marine-mf-as-built-radio-04570)), and **LR53, ships on a chart** (Radio Framework 0.460.0; [what differs](#lr53-ships-on-a-chart-as-built-radio-04600)), and **LR52, sea forecasts sent to ships** (Radio Framework 0.464.0 with Framework 0.672.0; [what differs](#lr52-sea-forecasts-sent-to-ships-as-built-radio-04640)), and **LR66, the weather radar warns ships at sea** (Radio Framework 0.469.0 with Framework 0.678.0; [what differs](#lr66-the-weather-radar-warns-ships-at-sea-as-built-radio-04690)); LR54 to LR56 are not. **The rest is not built.** The owner's answers are in (4 Dec 2026, [below](#the-owners-answers); none is open), and **the towns of this record come first**, before the radio station. Each slice waits for the owner's word. The owner wants this **World industry's slice 2 changes LR32, LR36 and LR47** (20 Dec 2026): parties and coasters carry real goods (Signals and Society 0.530.0, [piece 4](../archive/world-industry-slice-2.md#piece-4-as-built-20-dec-2026)), and the trips and the weekly runs follow the deals, with no dice (0.531.0, [piece 5](../archive/world-industry-slice-2.md#piece-5-as-built-20-dec-2026)).
feel "eventually ... and soon".

# A home with a client state: settling refugees and your own people (15 Dec 2026)

**Status (30 Dec 2026):** design only; every card is answered. **Not built:** NC1 to NC12, a home at a client state's towns for
refugees and for your own people. **Waits on:** the owner's word to build.

**Where it came from:** the owner, 15 Dec 2026, with a colony suddenly full: **"I have SO MANY MORE pawns than before ... How do you
suggest and where I should be sending them off towards? Even if it's something new we should be implementing?"** [O] Of three ideas
offered, the owner chose this one: **"Write up settling refugees with a client state, please."** [O] It grows from
[client states](client-states-wars-diplomacy.md): CS2 already names "refugees taken in" among the people who may found a town.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]**
read in the game's code, our code or the owner's save. Every figure marked [A] is a ballpark to tune in play.

## Read this first

- **Refugees who lodge with a colony cannot be taken anywhere by the player** [C]. The game's caravan window leaves out every quest
  lodger (`CaravanFormingUtility.AllSendablePawns`, its `allowLodgers` switch off). So refugees are never carried to a town: **they walk
  there themselves when their stay ends**, and this design only gives them somewhere to walk to.
- **In an old client's numbers, thirty people are almost nothing** [C]. The owner's Ryūmon Protectorate holds 6,765 people in six towns
  (500 at Orange Bringa to 1,636 at Toxo; save PG24), and already grows by about 68 a quadrum in ordinary times. Thirty refugees are
  under half of one in a hundred. **What this gives an old client is a story and a destination, not growth.** Where the count matters
  is a young client: a town founded by two people needs 30 to become a client realm, and one group of refugees does that at once.
- **The part that answers the owner's first question most widely is NC8**, settling the colony's own spare people at a client town.
  Refugees are the special case; NC8 is the general one [A].
- **The game's quest is left as it is** [A]. We add nothing to it and take nothing from it, so a save with a stay in progress loads the
  same with our mods removed. Its own dice stay its own: whether the group mutinies or is offered up for betrayal is rolled when the
  quest is made, and its later reward is a coin toss [C].
- **Honest data, never dice** (the shared rule `external/phobos-modkit/rules/designs.md`). Who goes, whether a town can take them and
  how long the walk takes all come from facts the game holds: each person's mood, the economy's verdict for the town, the tiles
  between.
- **The storyteller rule holds** (`src/AGENTS.md`): nothing here adds, sizes or brings forward a threat to the colony.

## What the game does today [C]

Read in the game's code with `python scripts/query-code.py` (Ludeon Studios' `QuestNode_Root_Hospitality_Refugee`,
`QuestPart_PawnJoinOffer` and `CaravanFormingUtility`, RimWorld 1.7), said in our own words.

| What | How the game does it |
| --- | --- |
| Who they are | People of a hidden faction made for the quest, which the game removes afterwards. They join the colony as lodgers for 5 to 20 days |
| During the stay | They work and fight for the colony. Arresting, harming, banishing or leaving one behind ends the quest badly, and the rest may leave or attack |
| The game's own dice | When violent quests are allowed, the quest is made with one of three courses: nothing (half the time), a mutiny part-way through (a quarter), or an offer from their enemies to betray them (a quarter) |
| An offer to join | Each lodger whose **mood is at half or better** may offer to join. The game looks once an hour; the offer comes on average after 60 days at half mood, 15 days at full mood. So in a stay of 18 days most never offer |
| The end | A letter says they are leaving, and they walk off the map. If all left healthy the quest succeeds, and half the time a reward comes later |
| Taking them elsewhere | Not possible: the caravan window leaves lodgers out |

**The owner's stay, in save PG24 [C]:** quest "Unknown Nomads", 30 refugees for 18 days at Amber Anchorage, about 9 days left. Their
skills are low (averages of 3 to 6). **20 of the 30 are at half mood or better today**, which is the line NC2 uses.

## Ours already [C]

- **A client town's people are a number, not pawns**: the client states' store keeps one figure a town (`GameComponent_PhobosClients`).
  People a client lends are made into real pawns when lent, and counted back when sent home.
- **Sending one of the lent home** already does what settling needs: the pawn takes the client's faction, walks off the map, and the
  town's people rise by one (`ClientStates.SendHome`).
- **A town in hard times** is the living economy's verdict for it; such a town already calls the colony for five days' food for its
  people (CS11, `callFoodDays`).
- **Parties on the road** are already drawn on the world map (`PhobosRoad_Traveller`, the living region's traffic on the ground, LR32).
- **A client's caravan** takes one hour for each world tile (`bringTicksPerTile`).
- **Founding a town** takes any free colonist who stays (CS2), so a refugee who has joined the colony can already found one.

## The rows

Each row answers the four questions of the shared design rules: what it **lets** the player do, what it **stops**, what it **changes**,
and what else **notices** it.

| Row | What | The four questions | Cost [A] |
| --- | --- | --- | --- |
| NC1 | **The offer.** While refugees lodge with the colony, a client town's card has **Offer a home**: it names the group, how many would go today (NC2), and how long their walk would be (NC4). The offer can be changed or taken back until they leave. Greyed with its reason when no refugees lodge here, when the town cannot take them (NC3), or when the client has no town left standing | **Lets** a stay end with the guests somewhere, not nowhere. **Stops** nothing the game allowed. **Changes** a refugee quest from a short loan of hands into a choice about the sphere. **Noticed by** the client's page, the town's card | Drawn only when the page is open |
| NC2 | **Each decides, by their own mood.** When the stay ends, every refugee whose mood is at half or better goes to the town; the rest walk their own way, as the game has them. Half is the game's own line for a lodger offering to join [C], so one rule serves both. Children go where their parent in the group goes, and by their own mood where they have none. No roll | **Lets** good hosting be worth something. **Stops** a miserable stay being rewarded: guests fed on fungus without a table do not take your advice on where to live. **Changes** why a player bothers with tables, beds and food for guests. **Noticed by** each refugee, by name, in the leaving letter | One look an hour at each lodger's mood while an offer stands; nothing otherwise |
| NC3 | **What the town can take: means, or moved on** [O, the hard-times card, after the 1930s]. In ordinary times or a boom, a town takes them all. **A town in hard times takes them with means**: five days' food each (CS11's own figure), set aside from the colony's stock when the offer is made and carried by the refugees as they leave. **Without it the town feeds them once and moves them on** to the client's nearest town not in hard times, a longer walk; the offer shows where they would really end up before the player chooses. If every town of the client is in hard times and none has a relief camp (NC11), they go their own way, and the promise is broken (NC12) | **Lets** a rich colony place people even at a struggling town, and never leaves an offer a dead end while one town prospers. **Stops** new mouths being dumped on a hungry town for nothing. **Changes** which town the player picks, and what a caravan of food is worth. **Noticed by** the town (its people), the colony's stock, the road | When the offer is made |
| NC4 | **The walk.** They leave the map as the game has them, then are on the road: one hour a world tile, the pace of a client's caravan. Where traffic on the ground is on, they are a party on the world map, on foot, that the player can watch arrive. **They are counted at the town when they arrive, not when they leave.** If the town falls or changes hands on the way, they turn to the client's nearest other town; with none left, they go their own way | **Lets** the player see the promise kept. **Stops** instant people at a far town. **Changes** nothing in play besides the wait. **Noticed by** the world map, the road, a war in their way | One world object for the walk |
| NC5 | **What it changes at the client.** The town's people rise by those who arrived, which counts toward its tier (a realm needs 30 people, a state 120). Loyalty moves only by what was really carried: food sent to a town in hard times counts as that town's call answered, to the food's worth. Nothing else is given: people are not a gift of silver | **Lets** a young client be lifted by people, as CS2 intends. **Stops** loyalty from nothing. **Changes** what a refugee quest is worth beside a young client. **Noticed by** the client's tier, its page, its lendable people (a tenth of its people at full loyalty) | Once, on arrival |
| NC6 | **Remembered.** The town's past keeps it ("took in 20 refugees from Amber Anchorage, led by The Weak"), the gazette prints it, and the client's page shows it in the town's history. **The group's leader stays a real person** at that town: a later visit, a letter or people lent may bring them back by name. The others become part of the town's number, as its people are today | **Lets** the story be found again. **Stops** thirty named people vanishing without a line. **Changes** nothing in play. **Noticed by** the gazette, the town's card, mail from the town | One kept person a group; one line in the town's past |
| NC7 | **When the stay goes wrong.** A group that mutinies is not settled: the offer ends with a message. A refugee who died, was arrested, was kidnapped or joined the colony is simply not among those who go. If the player takes the betrayal offer, the offer of a home ends, and the town remembers that too (the colony's name, CS6) | **Stops** a promise surviving its own betrayal. **Noticed by** loyalty's "colony's name" part, the town's past | Read at the end |
| NC8 | **Settle your own people at a client town.** A caravan standing at a client town has **Settle here**: pick who stays. They leave the colony for good and join the town's people, after a confirmation that says so. For free colonists and for slaves freed as they settle. It is not banishing: nobody takes it as one, and family elsewhere in the colony keep their ties. A town in hard times needs their five days' food from the caravan (NC3) | **Lets** the colony place people it cannot feed, house or use: the old, the hurt, the unskilled, the extra. **Stops** banishing or worse being the only way down in numbers. **Changes** how the player handles a crowded colony, and gives every wanderer taken in a second use. **Noticed by** the town, the client's tier, the gazette, the settler's family | When pressed |
| NC9 | **Refugees who joined can found a town** [C]. This needs no new code: a refugee who accepted into the colony is a free colonist, and CS2's founding takes them. The player guide says so, beside this | **Noticed by** the guide | None |
| NC10 | **Other guests, later** (a direction, not designed). Beggars, guests from the Hospitality mod, people rescued from a crashed pod, prisoners set free. Each leaves by a different piece of the game's code and would need its own look | | |
| NC11 | **A relief camp the colony pays for** [O, the hard-times card: "the option for a relief camp you paid for as well, particularly when there's few other options"]. A work at a client town, of the kind CS9 already builds: the town's people build it in **45 person-days** [A], and **the colony pays its 250 silver** [A] in silver or goods carried there or handed to the client's caravan, unlike the other works, which the client pays from what it could give (the cheapest of those is the immigration office, 300 silver and 60 person-days [C]). The colony then keeps its store of food filled, by caravan, by a supply run or handed to the client's own caravan. **While its store holds five days' food for each newcomer, the town takes them in any times**, means or none, and each draws their five days from it. It serves the colony's own settlers too (NC8). Named after the Federal Transient Program's camps of 1933 to 1935. Its picture and its mark on the town's card follow the works' own rule: nothing shown that is not there | **Lets** the colony keep a way open through hard times, most of all when every town is hungry. **Stops** nothing; an empty camp helps nobody, and says so. **Changes** where the colony sends spare food, and gives a client's worst-off town a use. **Noticed by** the town's card, the client's page, the supply network, the gazette | One work a town; its store is one number |
| NC12 | **An offer is a promise, and the colony's name is at stake** [O, the same card: "(and your reputation is at stake?)", and the owner's answer by card of 15 Dec 2026, **"A promise both ways"**; the figures stay the agent's [A]]. **Kept** when those who chose to go arrive at a town of the client: the colony's name rises a little (CS6) and the trust ledger books a promise kept with that client (DS6, at DS7's own weight for a promise, +3 [C]). **Broken** when they chose to go and no town took them, because every town was in hard times, no camp was stocked and no food was sent: the colony's name falls, the client's loyalty with it, and the ledger books a promise broken (-6 [C]). **Never broken** by the refugees' own choice (mood below half), by a mutiny, or by a town falling to an enemy on the way. The offer says which it will be before it is made, so the player never breaks one by surprise | **Lets** hospitality count in the world's eyes. **Stops** offers thrown about for nothing. **Changes** an offer from a button into a word given. **Noticed by** every client (loyalty's "colony's name" part), the client's trust in the colony, the gazette | Read once, at the end |

```mermaid
flowchart TD
    A[Refugees lodge with the colony] --> B{Offer a home at a client town?}
    B -- no --> Z[They leave as the game has them]
    B -- yes --> D[The stay ends]
    D --> E{Each one's mood at half or better?}
    E -- no --> Z
    E -- yes --> F[On the road, one hour a tile]
    F --> C{Town in hard times?}
    C -- no --> H[Counted at the town; remembered; promise kept]
    C -- yes, with food or a stocked relief camp --> H
    C -- yes, with neither --> M{Another town of the client not in hard times?}
    M -- yes --> N[Moved on: a longer walk to that town] --> H
    M -- no --> X[They go their own way; promise broken]
```

## Where randomness stays

- **Ours: none.** Who goes is each one's mood against one line; whether the town takes them is the economy's verdict and the food
  sent; the walk is tiles and pace.
- **The game's own, left alone:** the course of the stay (nothing, mutiny, betrayal offer), when a lodger offers to join, and the
  later reward. They are Ludeon's quest, not ours to change, and changing them would mean patching a quest every player knows.

## Settings, with their risk

**No new setting** [A]. All of it sits behind the existing **Client states** setting.

| Behaviour | What the player can lose | Grade [A] |
| --- | --- | --- |
| Refugees settle at a town (NC1 to NC7) | Nothing of theirs: guests who were leaving anyway, and food only if the player chose to send it | None |
| A relief camp (NC11) | The silver and food the player chose to put into it | None |
| A promise broken (NC12) | Some of the colony's name and a client's loyalty: a slow loss, told before the offer is made, and never without the player's own choice | Low |
| Settle your own people (NC8) | A colonist, for good. But only by the player's own order, with a confirmation that says so, as founding a town already does | The player's choice, not a risk put on them |

The shared rule asks for a setting where a behaviour puts the player's things or people at risk. None of these puts anything at
risk the player did not choose, and the one loss (NC12) is low and warned of, so none gets a setting of its own; the owner may grade
NC8 or NC12 otherwise.

## Cost [A]

- **While no offer stands, nothing runs.**
- **While one stands:** one look an hour at each lodger's mood (thirty readings an hour in the owner's game), kept as one number each.
- **Saved:** the quest's number, the town, each lodger with their last mood, and the food set aside. A few lines, gone when they arrive.
- **The rule itself is free of the game** (who goes from a list of moods, the food a town needs, the walk's hours), in the Framework's
  rules beside `ClientStateRule`, with tests. Finding the quest and its lodgers is RimWorld's own and stays in Signals and Society.
- **What another game would need:** its own way to find guests who are about to leave, and a town with a people count. The rule
  carries over as it is.

## The cards, as put

Six cards, put to the owner on 15 Dec 2026. Each lean is the agent's [A].

| Card | Question | Options | Lean, and why |
| --- | --- | --- | --- |
| nc-who-goes | Who goes to the town when the stay ends? | **Each by their own mood**, at half or better · **All or none**, by the group's average mood · **All who are offered**, whatever their mood | Each by their own mood: it is the game's own line for joining, it rewards hosting them well, and "20 went, 10 walked their own way" is a better story than all or none |
| nc-walk | How do they reach the town? | **A party on the road**, counted on arrival · **Counted at once** when they leave the map | A party on the road: the map shows the promise kept, and a far town is honestly far. Counted at once is cheaper and plainer |
| nc-hard-times | A town in hard times is offered refugees. What then? | **Only with five days' food each**, sent with them · **It takes them anyway**, and loyalty's burden rises · **It refuses**, whatever is sent | Only with food: real goods for a real need, as CS11 already asks, and the player can still choose that town |
| nc-faces | How many of a group stay real people at the town? | **The leader only** · **None**, names kept as words in the town's past · **Up to five**, the leader and those happiest in the stay | The leader only: one face to meet again, for about a third of a megabyte in the owner's save, where each person saved is large |
| nc-own-people | Settling the colony's own people at a client town (NC8): when, and who? | **In the same slice, colonists and freed slaves** · **Refugees first**, own people later · **In the same slice, prisoners too** | In the same slice, colonists and freed slaves: it is the wider answer to "where do I send them", and it reuses the same count and the same food rule. Prisoners need their own rule for whether they agree |
| nc-reminder | Should the game remind the player before refugees leave? | **A letter the day before**, where a client could take them and no offer stands · **No letter**, the town's card only | A letter the day before: an offer forgotten is a button that never mattered. It says how many would go today, and opens the client's page |

## The owner's answers (15 Dec 2026)

| Card | Answer |
| --- | --- |
| nc-who-goes | **Each by their own mood** [O], as leaned |
| nc-walk | **A party on the road** [O], as leaned |
| nc-hard-times | First asked back: **"What happened during the depression of the 1930s in cases like this? I feel we should draw parallels from that."** [O] Researched ([below](#what-the-1930s-did-with-newcomers-in-hard-times)) and put again. Then: **"Means, or moved on, and the option for a relief camp you paid for as well, particularly when there's few other options (and your reputation is at stake?)."** [O] So NC3 is means or moved on, NC11 is the relief camp, and NC12 puts the colony's name at stake |
| nc-faces | **The leader only** [O], as leaned |
| nc-own-people | **In the same slice, colonists and freed slaves** [O], as leaned |
| nc-reminder | **A letter the day before** [O], as leaned |

**Answered on the Decisions page (15 Dec 2026):** `nc-reputation`, whether NC12 reads "(and your reputation is at stake?)" as the
owner meant it. Offered: a promise both ways (kept: the colony's name rises a little and trust books +3; broken: the name and the
client's loyalty fall and trust books -6), the agent's lean; only a broken one counts; no reputation at all. **The owner chose
"A promise both ways"** [O].

## What the 1930s did with newcomers in hard times

The owner's question on the hard-times card: **"What happened during the depression of the 1930s in cases like this? I feel we
should draw parallels from that."** [O] Researched on 15 Dec 2026. The findings are the sources'; the parallels are ours [A].

| What happened | Source | Our parallel [A] |
| --- | --- | --- |
| **Towns looked after their own first.** "Communities hard-pressed to take care of their own residents had no enthusiasm for newcomers" | Maurine H. Beasley, "Transients", *Encyclopedia of the Great Depression* ([hosted by Encyclopedia.com](https://www.encyclopedia.com/economics/encyclopedias-almanacs-transcripts-and-maps/transients)) | A town in hard times does not take newcomers for nothing |
| **The test was means, not origin.** In 1936 Los Angeles police at California's borders stopped people with "no visible means of support". Those held for vagrancy chose between the border and "a month of hard labor in a rock quarry". It ended quietly, "simply because it wasn't all that effective" | Matthew Wills, [JSTOR Daily](https://daily.jstor.org/how-the-lapd-guarded-californias-borders-in-the-1930s) (2021), after H. Mark Wild, "If You Ain't Got that Do-Re-Mi", *Southern California Quarterly* 83 no. 3 (2001) | Newcomers who carry their own food are let in: the five days' food each is their visible means |
| **A higher power paid, for a while.** The Federal Transient Program (1933 to 1935) ran "camps, centers, and rooming houses" in forty states with federal money the states matched, gave many a dollar a week and free medical care, and at its peak aided about 300,000 people. It was closed in 1935, and newcomers were the towns' problem again | Beasley, as above | The colony is that higher power for its clients: the food it sends is the relief the town cannot pay |
| **Those who got in worked for little and camped at the edge.** Migrants to California picked grapes and cotton for "seventy-five cents to $1.25 a day"; growers pressed sheriffs to break up roadside camps; the Farm Security Administration built 13 camps | "Mass Exodus from the Plains", *American Experience*, produced by WGBH ([PBS](https://www.pbs.org/americanexperience/features/surviving-the-dust-bowl-mass-exodus-plains/)) | People a hungry town is made to take are resented: loyalty's burden rises |
| **Relief on condition of moving on** (Australia). Travelling men drew rations at country police stations on a card showing they had travelled at least 50 miles that week. **Unverified:** read only in a search summary of pages of the National Archives of Australia and the Queensland Police Museum, which would not open; to be checked before any text leans on it | [National Archives of Australia, "Rations and work"](https://www.naa.gov.au/students-and-teachers/learning-resources/learning-resource-themes/society-and-culture/great-depression/rations-and-work-travelling-unemployed-canberra) (not opened) | A town that cannot keep them feeds them once and moves them on: they walk to the client's next town that can |

**What it suggests for NC3 [A]:** the 1930s answer was rarely a flat yes or no. It was **means, or move on**: a newcomer with means
stayed, one without was sent down the road, and things eased only while someone higher up paid. So the card is put again with that
as its lean: with food they stay; without it the town moves them on to the client's nearest town not in hard times, a longer walk
that the offer shows before the player chooses; if every town is in hard times, they go their own way.

**The hard-times card, as put again:**

| Card | Question | Options | Lean, and why |
| --- | --- | --- | --- |
| nc-hard-times | A town in hard times is offered refugees. What then, drawing on the 1930s? | **Means, or moved on**: with five days' food each they stay; without it the town moves them on to the client's nearest town not in hard times · **Means only**: with food they stay, without it the offer is refused (the border blockade) · **A relief camp the colony pays for**: a work at the town, kept supplied by the colony, lets it take newcomers in any times (the Federal Transient Program) · **It takes them anyway**, and loyalty's burden rises | Means, or moved on: it is what the period did, the player always sees where their guests will really end up, and no offer is ever a dead end while one town prospers. The relief camp is the richest and the largest to build; it could follow as a work of its own |

## What comes next

The rows are settled. On the owner's word to build: test rows and versions are claimed, and the build is one
slice in Signals and Society with its rule in the Framework, the relief camp (NC11) as its last step since it is the most to build. The player guide's client states chapter gains a section, and NC9's line.

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV52: refugees who arrive as stacks, settled as fast as bodies are grown.

**Linked from [D'thorga Genomes](../medical/genomes.md)** (29 Dec 2026, design only): GN71: a cadet house begins where a colonist of the House's blood or name settles at a client town (NC8), so that row's slice `gn-s10` waits on this one.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (15 Dec 2026):** design only, nothing built. Twelve rows, NC1 to NC12, and **the owner's six answers are in**
([below](#the-owners-answers-15-dec-2026)): five as the agent leaned, and on hard times the owner asked for the 1930s as the model,
then chose two ways through, means or moved on **and** a relief camp the colony pays for, with the colony's name at stake
(NC3, NC11, NC12). The owner confirmed NC12's reading by card the same day: **a promise both ways**. Building waits for the owner's word.

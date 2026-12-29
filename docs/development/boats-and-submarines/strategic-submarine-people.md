# Her people: Part E of the strategic submarine (18 Dec 2026)

**Status (30 Dec 2026):** built, but for single rows. **Built:** watches, comforts, daylight, settling, letters, shared air and
vitamin D (all seven slices). **Not built:** creeping with no helm, fire control's two posts, posts cut by upgrades (PE12),
Halfway night (PE15), air on her casing (PE20), burial at sea (PE34), sending someone home (PE35), the air filter, shedding
comforts, and mail being heard (PE29). No slice holds them.

**Designed (18 Dec 2026).** It is Part E (SB32 to SB37) of [the strategic
submarine](strategic-submarine.md#part-e-her-people-sb32-to-sb37), which the owner opened for building toward feature-complete on
16 Dec 2026 ("I really wish to get my Typhoon-like submarine mod as feature-complete as soon as possible"). It also designs the watch
bill, the bridge between rooms that [rooms that close](../archive/rooms-that-close.md#what-waits) left waiting for her posts (the owner's answer to
`br-watch-bill`, 16 Dec 2026: "With her posts (SB32)"). Rows PE1 to PE36. **The owner answered all ten `pe-` cards on 18 Dec 2026**
([the cards](#the-cards)): nine as the agent leaned, and on vitamin D their own answer, **a slow vitamin D condition behind a setting,
off unless chosen** (PE36).

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today (the
game's 1.7 build with `scripts/query-code.py`, or our own `src/`), **[S]** a source says so ([sources](#sources)), **[I]** the agent's
inference. Arithmetic from labelled figures is called arithmetic.

## Read this first

- **Her people live in three states, and each needs its own answer.** On her **open deck** they are on a map and the game runs them
  as it runs anyone indoors. **Held in a closed room** they do not tick at all: hunger, rest and age wait, as a gravship's people wait
  in flight [C: rooms that close, as built], and they are settled up when the room opens. **Seated in her as Vehicle Framework riders**
  while she is a caravan on the world map, the game treats them as people who are not on a map. Every row below says what it does in
  each state.
- **Settling up already lists moods, sickness and sleep as waiting** [C: `SettleUpRule.WaitingLine.MindAndSickness` and `Sleep`]. So
  today a long patrol closed costs her crew's minds nothing: closing her is a holiday. **Part E's settling lines are what end that**
  (PE21 to PE24), from what she held and what her watch bill did, with no dice.
- **The game cures the need for the outdoors in anyone not on a map.** Its outdoors need treats someone not spawned as if they stood
  under open sky, the fastest rise it has [C: `Need_Outdoors.NeedInterval`, `!pawn.Spawned` takes the outdoors branch with no roof,
  +8]. So her riders would come home refreshed from months below. Ours holds them to what her deck gives (PE18).
- **Under her roof the outdoors need falls 0.32 a day, to a floor of 0.2: "cabin fever", −5 mood** [C: `Need_Outdoors`, the thin-roof
  indoor rate and floor; `ThoughtWorker_NeedOutdoors`, stage 2; arithmetic: −0.32 × 0.0025 each 150 ticks, 400 times a day]. Her
  rooms are roofed with the game's constructed roof, which is thin [C: `InsideLayout` sets `RoofConstructed`; `RoomLedgers` puts back
  what was saved]. **The game's sun lamp does nothing for that need** [C: the need reads only roofs; the sun lamp is a glower]. A
  daylight room aboard is ours to make (PE19).
- **No disease passes between people in the game**, nor in the owner's mods as read on 26 Nov 2026 [C: the medical record's reading].
  "Sick at sea" spreading in shared air is new, and it is ours (PE33).
- **The game's diseases strike a map's colonists and prisoners, or a caravan's** [C: `IncidentWorker_DiseaseHuman.PotentialVictimCandidates`].
  A closed room's held people are neither, as far as we can tell [I], so a closed boat at sea is out of the storyteller's reach for
  sickness. That is honest (nobody comes aboard), and it is why sickness that starts aboard comes from what people carry on board.
- **A worsening condition must not be frozen.** Held people do not tick, so a bleeding or fevered crewman held in a closed room would be
  a free stasis casket. **A worsening condition holds her open** (PE31, card `pe-sick-closed`), as an operation under way already does
  ([working boats, WB35](working-boats.md#rooms-that-close-wb35)); the owner's answer was "It holds her open".
- **Vitamin D needs ultraviolet light, not daylight's brightness.** The skin makes it under UVB, about 290 to 315 nm [S: textbook
  photobiology, in outline]; white lamps give next to none [I]. So the daylight room eases the mind (PE19) and **does nothing for
  vitamin D** (PE36): only the sun on her casing, a tablet or oily fish do.
- **Her watch changes every eight hours, so her helm is the wrong captain.** The standing order (TB17, built) takes "whoever has her
  helm" as her captain [C: [tubes, TB17](../archive/strategic-submarine-tubes.md)]. With a watch bill that is whoever's watch it is. PE7 names a
  captain on her roster instead (the owner's answer to `pe-captain`: "A captain named on her roster").
- **No dice anywhere here.** Who catches a sickness, who is tired, who has cabin fever and what a letter says all come from hours,
  rooms and events the game holds (the shared rule, `external/phobos-modkit/rules/designs.md`). The game's own chances (its mental
  breaks, its disease incidents) stay the game's.

## The four questions

| | |
| --- | --- |
| **What it lets the player do** | Crew her round the clock in three watches, choose who goes and who stays, keep a crew sane for months with a daylight room, a sauna or a pool, hear from home and answer when she comes up, and look after the sick with no hospital in reach |
| **What it stops them doing** | Sailing her deep with two people; closing her to dodge her crew's minds; curing months below by being off the map; freezing a dying man in a closed room; sending a crewman home without coming up and being seen |
| **How it changes the way they play** | A patrol becomes a crew to choose: enough hands for three watches, a doctor, someone with good ears for sonar. Space aboard is a choice between bunks and a pool. The colony at home is short of those people for a season, and their families write |
| **Who else notices** | The colony's empty beds and undone work; the crew's relations at home, by letter, in their moods; the finding sums, through the sonar watch's ears (PE10); the standing order, through her captain (PE7); the two keys, through who is awake (PE8); the sick bay; other boats' hunters, when she comes up to send a man home (PE35) |

## Real practice, briefly

What the design leans on. Every figure is a source's, labelled in the rows where it is used.

| Practice | What the sources say | What we take |
| --- | --- | --- |
| **Watches** | US submarines stood **six hours on, twelve off, an 18-hour day, for about 45 years**, then moved in 2014 to 2015 to **eight-hour watches on a 24-hour day**, after the Naval Submarine Medical Research Laboratory compared the two [S: The Day, 2015; Military Times, 2014]. Before the early 1960s the force stood **four on, eight off, in three sections** [S: Naval Postgraduate School newsletter]. A study found circadian rhythms "free run" on the 18-hour day [S: DTIC ADA422572, as summarised] | **Three watches of eight hours** on the game's 24-hour day. The game's rest has no body clock, so an 18-hour day would only be a worse day (PE3) |
| **Her stations** | The ship control station is the helmsman and the planesman in front, the diving officer behind them [S: PBS NOVA]. No published count of an Ohio's whole watch was found | Her posts (PE2) are her fixed stations (SH16); **the count is ours** [A] |
| **Two crews** | US missile boats have two crews, Blue and Gold, taking her in turn [S: the hub's sources] | A second crew is the player's own plan; nothing forces it |
| **Comforts** | The Typhoon had a small pool, an oak-lined sauna, a gym and a lounge with painted forest scenes; the pool is given as **about 4 by 2 metres** and as **2 metres deep**, though another account says two feet [S: secondary press, disagreeing]. A solarium, a waterfall and an aviary are claimed on thinner grounds [unverified] | The pool, the sauna and the gym as things of ours (PE13), the pool's water counted in her weight |
| **Food and rations** | Soviet submariners had **100 grams of dry red wine a day**, a chocolate bar and stockfish [S: a submariner's memoir, RBTH, 2014]. US crews mark the middle of a patrol with a "Halfway Night" of songs and sketches [S: Submarine Force Museum] | The game's drug policy already gives a daily drink; Halfway Night is PE15 |
| **Light** | Bright, cool white light while awake, on a real patrol, "can promote circadian entrainment and sleep" [S: Lighting Research Center, 2015]. Red light at night dates from the Second World War, and dim white light was found preferable [S: NSMRL report, as summarised] | A daylight room of ours (PE17), drawing power |
| **Sunlight and the body** | Submariners on a 76-day patrol lost vitamin D on 400 IU a day; six days of sun made up for 49 days without [S: Duplessis and others, 2005, abstract only] | A slow vitamin D condition behind a setting (PE36), the owner's answer to `pe-vitamin-d` |
| **Letters** | US "familygrams" were held to a few lines: accounts give 20 to 50 words, about five a patrol [S: accounts differ]. The Royal Navy today: **a weekly message of 120 words**, or 60 words from each of two people, or 60 twice a week [S: Forces News]. **Bad news is not passed without approval**; in the Royal Navy the captain breaks it to the person near the end of the patrol [S: the same] | Letters of 60 words, weekly (PE27); bad news held until she turns for home (PE28) |
| **Medicine** | A US missile boat's crew is cared for by **one Independent Duty Corpsman, with no doctor** [S: NSMRL overview], trained about 44 weeks plus 8 of radiation health [S: Naval Undersea Medical Institute]; "even minor emergencies cannot lead to evacuation" [S: Navy Medicine]. **British deterrent boats have carried a junior doctor since the start**, mainly so nobody need be evacuated; over 13 years a patrol-threatening case came **about once in three patrols**, most often appendicitis, an evacuation **about once in fifteen**, and **79% of those cases were managed aboard** [S: Scutt and O'Shea, 2009, abstract only] | A doctor aboard matters (PE32); sending someone home means coming up and being seen (PE35) |
| **Sickness aboard** | Over 885 Polaris patrols, illness fell mainly because respiratory illness fell; that cleaner air caused it was not proven [S: Tansey and others, 1979, as summarised]. An outbreak of colds "after several weeks of patrol" is described in a later report [unverified: a search result only, not opened] | Spreading by shared air (PE33), by hours and nothing rolled |

## The rows

### Posts and watches (SB32), and the watch bill (SB20)

| Row | What | How | Lets · Stops · Changes · Noticed by |
| --- | --- | --- | --- |
| PE1 | **Posts are her fixed stations** [A] | Each of her control room's stations (SH16: helm and planes, the ballast panel, sonar, the plot, fire control, signals) and the plant room's panel is **a post**: a building with a place to stand, a post kind and the capacities it needs, as data (`PhobosPostDef` [A]). A modder's boat names its own | **Lets** any host with stations have a watch. **Noticed by** the census, which counts posts as it counts beds |
| PE2 | **How many posts, by her rung** [A; the hub's "four on watch to sail her deep, two in harbour" A] | **At her berth**: 2 (the plant and the ballast panel, for a boat that keeps her trim at a jetty). **Surfaced, under way**: 4 (helm and planes, the plot, signals, the plant). **Periscope depth**: 5 (and sonar). **Deep**: 4 (helm and planes, the ballast panel, sonar, the plant). **At a launch**: two more at fire control, for the two keys (PE8). The rungs are the depth ladder's (SB38), so another boat's ladder sets its own counts in data | **Lets** her depth decide how many hands she needs. **Stops** two people taking her across an ocean. **Changes** whom the colony can spare for a season |
| PE3 | **Three watches of eight hours** [A; S for the practice] | Her roster has three sections. Each person stands one: 8 hours on, 16 off, the same hours every day, as US boats have stood since 2015 [S]. **Crew needed = posts × 3**: 12 to run her deep, 15 at periscope depth [arithmetic] | **Lets** her sail on while people sleep. **Changes** a crew into a roster to fill |
| PE4 | **The Watch hour, in the game's schedule** [O, card `pe-watch-where`: "A Watch hour in the Schedule tab"; the rest A] | A new hour type, **Watch**, beside Work, Sleep, Recreation and Anything, painted in the game's own Schedule tab. The game already lets an expansion add one: Royalty's Meditate is such an hour [C: `TimeAssignmentDefOf.Meditate`]. Her window's **Fill the watches** button paints the three sections into her crew's schedules; the player may paint by hand too | **Lets** the player see and change who is on watch where they already set hours. **Noticed by** the Schedule tab |
| PE5 | **On her open deck: standing a watch is a job** [A] | In a Watch hour a person goes to an empty post of a kind they can stand and stays there for the hour, as a person stays at a research bench. The job is a duty, taken before other work, and broken off only for the game's own emergencies (a fire, a fight, being downed) [I: as the game's own duties are]. **The plant's post is in the plant room**: the watch bill is the bridge that takes a person to their post in the other room and back at the end of the hour (SB20), the only time people cross rooms by themselves | **Lets** a watch be seen on her deck. **Stops** an idle crew in a moving boat. **Noticed by** her window's list of posts, each with who stands it |
| PE6 | **Who can stand which post** [A] | Helm and planes: Manipulation and Sight. Ballast panel and plot: Intellectual. Sonar: **Hearing** and Intellectual. Signals: Intellectual, as our radio's own desks read operators [C: `JointNet` teaches Intellectual at desks]. The plant: Construction, the game's repair skill. Each post has **a fitness**, from the person's capacities and skill as the game's own work speeds are worked [I]. A person in a mental break, downed, or in bed with a sickness stands no watch | **Lets** good people matter where it shows. **Noticed by** her window, which names a weak post |
| PE7 | **Her captain is named** [O, card `pe-captain`: "A captain named on her roster"; the default A] | Her roster has **a captain**, named by the player, standing no watch [A]; by default whoever has the highest Social skill aboard. The standing order (TB17) reads this captain, not whoever has her helm: the helm changes every eight hours | **Lets** "the captain's judgement" mean one person. **Noticed by** the standing order, her people's opinions of the captain |
| PE8 | **The two keys come from who is awake** [A; C for TB16 as built] | Aboard, TB16 needs two able crew there, with no walk [C]. With a watch bill, the two are taken from those on watch first, then from those awake off watch, then sleepers woken, and the panel says which | **Lets** a launch at 3 in the morning be honest. **Noticed by** the two, and their rest |
| PE9 | **Closed, the watch bill is sums** [A] | Each hour her ledger counts the people held who could stand each post (PE6, from what they were when closing) and the posts her rung needs. **Full**: every post is filled for every watch. **Short**: see PE11. Nothing walks; the figure is saved and shown in her window ("Watches: 3 of 3", "Sonar: 2 of 3 watches") | **Lets** a closed boat still need her crew. **Stops** a closed boat sailing herself. **Noticed by** the rest line at opening (PE22) |
| PE10 | **Her sonar watch's ears count** [A] | The fitness of whoever stands sonar is a factor on her listening in the finding sums ([finding and depth](../archive/submarine-finding-and-depth.md)): a good ear hears a hunter sooner, a deaf post hears nothing. Closed, the factor is the mean of the three sonar watches' fitness | **Lets** the sonar watch be a real choice. **Noticed by** the plot, and the hunters who are or are not heard |
| PE11 | **A short watch bill** [O, card `pe-watch-short`: "Longer watches, then empty posts"; the details A] | **Two sections where three are needed**: every post is still filled, but those people stand 12 hours in 24 and come out tired (PE22). **Fewer hands than posts**: the posts nobody can fill are empty. An empty helm or ballast panel holds her at creep speed at her depth, and **she cannot dive deeper**; an empty sonar post deafens her (PE10); an empty plant post leaves the plant at what it was set to, with no one to answer a fault (SB27). **Never a refusal to sail**: the window says which post is empty and what it costs | **Lets** a skeleton crew bring her home. **Stops** a skeleton crew being as good as a full one. **Noticed by** her speed, her ears, her plant |
| PE12 | **Upgrades cut posts, never to none** [A, the hub's] | A node of her tree (her plan's automation) joins the ballast panel to the helm (one post fewer deep), and another lets the plot run on the helm's display. **At least two posts always remain under way** [A]: someone steers, someone watches her plant | **Lets** a smaller crew be an upgrade. **Stops** an empty boat |

### Comforts (SB36)

| Row | What | How | Lets · Stops · Changes · Noticed by |
| --- | --- | --- | --- |
| PE13 | **Her comforts are things of ours on her free floor** [A; S for the Typhoon's] | *(The pool was taken out on 23 Dec 2026 [O], and the sauna tied to Dubs Bad Hygiene: the status above.)* **A pool** (3 by 2 cells [A]; its water about 16 tonnes, from 4 by 2 by 2 metres [arithmetic on S, disputed], counted in her weight and trim, SH19 and SH20; a pump that runs, counted in her quiet, SH24). **A sauna** (2 by 2 [A], a heater of 6,000 W [A], wood-lined; heat counted in her cooling, SH22). **A gym** (2 by 2 [A]; no power). **A lounge wall**, a picture of a forest for a mess or a lounge [S: the Typhoon's painted landscapes], beauty only. Each is a recreation source of the game's own kind, so the game's own recreation and its tolerance for one kind work aboard as on land [I: by the game's recreation kinds] | **Lets** a happy boat be a choice with a cost. **Stops** a pool for free: it is the room of six bunks, and 16 tonnes. **Noticed by** moods, the weight and trim budgets, her quiet |
| PE14 | **Other mods' comforts count too** [A] | Anything on her free floor that gives recreation, ours or another mod's, counts in the census as a recreation kind (PE23). Her own are there so a player with no such mod has some | **Lets** the player's own mods furnish her. **Noticed by** the census |
| PE15 | **Halfway night** [A; S for the custom] | On the day her planned patrol is half done (her window's planned days, or half of her days left at sailing), her crew gather in her mess, as the game's own party gathering does [I: a party is the game's own gathering], if her deck is open. Closed, each person held gets the memory **"Halfway night"** at the settling, if it is still within its days | **Lets** a long patrol have a shape. **Noticed by** moods |
| PE16 | **The game's own comforts stay the game's** [C for the rules named; A for leaving them] | Meals and their quality, bedrooms and barracks, a cramped room, beauty and space: the game's own thoughts work on her open deck as anywhere. Her narrow bunks in a shared cabin are a barracks by the game's rules, and that is honest | **Changes** nothing of the game's. **Noticed by** moods |

### Months without daylight (SB34)

| Row | What | How | Lets · Stops · Changes · Noticed by |
| --- | --- | --- | --- |
| PE17 | **On her open deck: the game's own need** [C] | Under her roof the outdoors need falls 0.32 a day (a fifth of that asleep in bed) to 0.2: "cabin fever", −5 [C]. From full that takes 2.5 days awake [arithmetic]. Nothing of ours is added. Her roof stays thin, so the worst is cabin fever, never "entombed underground" (−9, the thick-roof stage, whose words speak of a mountain) [A] | **Lets** a long patrol weigh on a crew honestly. **Changes** who likes going |
| PE18 | **Her riders are held to her deck** [A] | Anyone seated in her as a rider while she is on the world map, and so not on a map, gets **her deck's rate** instead of the game's open sky (the reason is in [read this first](#read-this-first)): a small patch on the outdoors need for people aboard a hull whose rooms are listed. While she is surfaced with her hatch open, they get the open sky after all. How Vehicle Framework ticks its riders' needs on the world map is read before the build [I] | **Stops** closing her being a cure. **Noticed by** moods at home-coming |
| PE19 | **A daylight room** [O, card `pe-daylight`: "As outdoors under a thin roof"; S for the light; the panel A] | **A daylight panel**, a ceiling light of ours drawing 1,200 W [A]; the cells it lights are a **daylight room**. In it the outdoors need **rises as it does outdoors under a thin roof**, 1.0 a day [C for the game's rate; A for using it]. So a person who spends a quarter of the day there holds steady, and less than that only slows the fall [arithmetic: +1.0 × 6/24 against −0.32 × 18/24]. It is the honest form of the hub's "sunlamp room". Its power is the price, and it is shed with the comforts when her charge runs low (the shared rule on stored charge) | **Lets** a crew stay well for months, at a cost in watts and floor. **Noticed by** the power budget, moods |
| PE20 | **Air on the casing** [A] | Surfaced, with her hatch open, people may **Take the air** on her casing a few at a time: on her hull outside, under open sky, the game's +8 a day [C], so three hours makes up for a week below [arithmetic: 8 × 3/24 = 1.0]. It is seen: surfaced, she is as findable as surfaced is (SB40) | **Lets** coming up mean something to the crew. **Stops** taking the air and staying hidden. **Noticed by** the finding sums, moods |

### Closed, the settling lines (SB34, SB36, SB37)

Each is a new line of settling up ([places that sleep](../world/places-that-sleep.md), `SettleUpRule`), worked when a room opens from the hours it
was closed and what it held. They are game-free rules, with tests. **Mental breaks are not settled**: they happen after opening, by the
game's own rules, from the needs and memories settled here (the owner's answer to `pe-closed-moods`: "Outdoors, rest and recreation").

| Row | Line | How | Noticed by |
| --- | --- | --- | --- |
| PE21 | **Outdoors** [A] | Each person's outdoors need, from where it was at closing, run hour by hour at her deck's rate, asleep in their off-watch hours by the watch bill, with the daylight room's hours (PE19) for those whose off-watch hours could be spent there (the room's places, shared by the crew in turn [A]). Nobody leaves a closed room to take the air | Moods at opening |
| PE22 | **Rest** [A] | Settled by the watch bill (PE9): **three sections**, each person comes out as rested as someone who sleeps 8 hours in 24; **two sections**, as someone who sleeps 4; **none to spare**, exhausted. The game's own rates of rest falling and rising are read before the build [I: `Need_Rest`]. This ends the waiting line `Sleep` for her rooms (fault-read B14) | Moods; who can stand a watch next |
| PE23 | **Recreation** [A] | Each person's recreation settles to what her comforts could give in their off-watch hours: **0.3, and 0.15 more for each recreation kind aboard, up to 1** [A, authored]. A boat with nothing aboard settles her crew bored | Moods |
| PE24 | **Memories with dates** [A] | What happened while closed that leaves a memory (a letter, PE26 to PE28; Halfway night, PE15; a death aboard, PE34) is given at opening **with its real date**, so a memory whose days are past is not given, and one half-spent has half its days left [I: the game keeps a memory's age] | Moods |

### Who may be aboard (SB33)

| Row | Who | Open deck | Closed | Noticed by |
| --- | --- | --- | --- | --- |
| PE25 | **Anyone a caravan may carry** [A, the hub's] | As anywhere | Held still, as built | The census |
| PE25a | **Children** | Learn and grow as on land [C: the game's own] | Their growth moments wait, as settling already lists [C: `WaitingLine.Births`]; age by the hours (the ageing line) | Their parents' moods, by letter if the parents stay home |
| PE25b | **Animals** | As on land; flesh ones breathe [C: `SealedAir.Count`] and eat from her stores | Fed by the census's feed, as built | The air and food budgets |
| PE25c | **Prisoners** | In **a brig**: a prison cell on her free floor, by the game's own prison rules | Held; recruitment waits [A: work waits while held] | The warden; prisoners' moods |
| PE25d | **Guests** (Hospitality) | **Not carried** [A]: a guest's stay runs on its own timer, which a patrol of months would make nonsense of. Closing waits for them to go ashore, and says so | — | — |
| PE25e | **Crew who do not breathe** (mechanoids, and any race that is not flesh) | Cost the air budget nothing [C: `IsFlesh`]; need power, so a charger aboard counts in her power budget | Held | The power budget |
| PE25f | **A baby, or a birth near** | A birth on her open deck happens as on land; it holds her open while it lasts (WB35) | Pregnancies wait [C: `WaitingLine.Births`] | The sick bay |
| PE25g | **Other factions' people** (traders, visitors) | **Never aboard** [A]: she is not a town | — | — |

### Mail that cannot be answered (SB35)

What is built: a VLF station sends a letter one way to a boat that is shallow enough, held to 400 bytes, three times, eight hours
apart; those who hear it get "a letter from home on the long wave" (+4) or "word from home on the long wave" (+2) [C: [her
signals](submarine-signals.md#slice-1-and-2-as-built-radio-04960); `VlfTimetable`]. The ELF line carries the slowest letters of all [C:
the same record]. Nothing yet writes the letters, and nothing at home hears back.

| Row | What | How | Lets · Stops · Changes · Noticed by |
| --- | --- | --- | --- |
| PE26 | **Who writes home's letters** [O, card `pe-letters-from`: "From what happened at home, and you may add one"; the details A] | For each crew member, **their people at home**: those the game names as family or lover, and friends of high opinion [C: the game's relations and opinions]. A letter is written when **something happened at home that they would tell**: a birth, a death, a wedding, a raid lived through, a harvest in, a new colonist, a bond with an animal; read from the game's own records of what happened [I: the game's tales and its letters' history]. Nothing is written from nothing; a quiet week brings a short "all well" from the closest of them [A], since silence too is news. **The player may write one too**, from her station's window | **Lets** the colony stay in the crew's days. **Noticed by** moods on both sides |
| PE27 | **Sixty words, once a week** [S for the Royal Navy's; A for ours] | Each crew member may receive **one letter a week**, held to **60 words** (about 360 bytes, inside the 400 the station sends [arithmetic, I: six bytes a word]). More news than that waits for next week. The station's air time is the real limit, as built | **Stops** a chat. **Changes** what is worth saying |
| PE28 | **Bad news** [O, card `pe-bad-news`: "Held until she turns for home"; S for the practice] | A letter of bad news (a death of someone close, a partner leaving, a home burnt) is **held at the station** by default, and given to the person **when she turns for home** (her window's "Turn for home", or the last week of her planned days) [A, after the Royal Navy's practice]. Meanwhile the person does not know: the game's thought for a death of someone close waits with the letter [I: how the game hands out relation-death thoughts to someone not on a map is read before the build] | **Lets** a crew keep its mind on the patrol. **Changes** a homecoming into a time of grief, as it is. **Noticed by** the person, when told; the captain, who tells them |
| PE29 | **Answers wait for periscope depth** [A; S for one-way] | Deep, she cannot send [S]. Her crew's answers are written as they read, and wait in her signals room until she is at periscope depth with a mast up and the player orders **Send the mail**. Sending is a transmission, so it can be heard (SB40). Home's people get **"Word from them at sea"** [A]; until then, after two weeks without word, **"No word from them"**, a small weight that grows to a limit [A] | **Lets** coming up be a choice between quiet and the family. **Noticed by** the finding sums; moods at home |
| PE30 | **The other boats** [A] | Another faction's boat writes and hears nothing: her people are sums ([other factions' boats](#other-factions-boats-by-the-vehicle-rule)) | Cost |

### Sick at sea (SB37)

| Row | What | How | Lets · Stops · Changes · Noticed by |
| --- | --- | --- | --- |
| PE31 | **A worsening condition holds her open** [O, card `pe-sick-closed`: "It holds her open"; the list A] | She does not close while anyone aboard has **a condition that worsens untended**: bleeding, a disease or infection they are not yet immune to, an operation waiting, a birth under way. Closing waits and names the person and the condition, as it waits for a fire. Already closed, nothing worsens (nobody ticks), so nothing can start a sickness inside a closed room (above) | **Lets** the game's own medicine run aboard exactly. **Stops** a closed room being a free stasis casket. **Changes** what a sick crewman costs: the open deck's performance |
| PE32 | **The sick bay** [A; S for real practice] | A room of hospital beds on her free floor, and **D'thorga Medical's care** working there as on land ([medical](../systems/medical-injuries-and-care.md)). Her window warns before she sails if **nobody aboard can tend wounds** (Medical skill not disabled, above a figure [A: 6, after real boats' one trained hand]), as the game warns of a caravan with no food [I: the game's own caravan warnings]. There is no hospital to send for | **Lets** a doctor aboard matter. **Changes** who must go: the colony's best doctor, or nobody's |
| PE33 | **Sickness in shared air** [O, card `pe-air-spread`: "Flu and plague"; the figures A] | On her open deck, everyone breathes her air as one (her air budget is one figure for the boat, SB28). Each hour that someone aboard **carries a disease that passes by breath**, everyone else aboard gains **exposure hours**, times their own chance of catching it [C: the game's `DiseaseContractChanceFactor` stat]. **At 24 exposure hours a person catches it** [A, authored], unless they are immune [I: the game's immunity record]. Which diseases pass by breath is a list in data: **flu** [I: influenza passes by breath], and the game's **plague**, as pneumonic plague does [I] (the owner's answer); never malaria, sleeping sickness or worms, which do not [I]. A scrubber fitted with filters (an upgrade of her air plant) halves exposure [A]. Nothing is rolled: the same crew, the same hours, the same result | **Lets** a sick crewman put in the sick bay, apart, be a real choice. **Stops** a plague aboard being one patient. **Noticed by** the watch bill, when half of it is in bed (PE11) |
| PE34 | **A death aboard** [A] | A body aboard is kept in her cold room or sent to the sea from her casing when surfaced (an order of ours, **Commit to the sea**, with the game's own funeral memory if the colony's ideology has one [I]). Otherwise the game's own thoughts of a body nearby work on her deck | **Changes** a death at sea into a choice the crew sees. **Noticed by** moods, her relations at home by letter (PE28) |
| PE35 | **Sending someone home** [A; S for why real boats avoid it] | No hospital comes to her. To send someone home she must **come up**: surfaced, or at periscope depth with a ship's boat or a helicopter sent from a colony or an ally's town (SB11's ways ashore). It is seen, as any surfacing is (SB40), and it breaks her being "at sea and unfound" for deterrence (SB53, the owner's answer "Only at sea and unfound") while she is up | **Lets** a life be saved at a price the player can see. **Stops** a free medevac. **Noticed by** the finding sums, deterrence, the trust ledger if an ally's helicopter came |
| PE36 | **A slow vitamin D condition** [O, card `pe-vitamin-d`: "Also a slow Vitamin D condition, gated behind a main menu setting or something enabled via our wizard"; the rest A; S for the rates' basis] | **Low vitamin D**, a condition of D'thorga Medical's [A: a body condition, on land as at sea], with severity 0 to 1. **It rises 1/56 a day** for anyone who has had no sun that day, so a full deficit takes eight weeks [A, after the 76-day patrol], and **falls 1/7 a day** for anyone with at least an hour under open sky in daylight [A: about eight times as fast, after six days of sun making up for 49 without, S: Duplessis and others, 2005, abstract only]. **A vitamin D tablet a day stops the rise** [A; S: 400 IU a day was too little on patrol, 2,000 IU raised levels: Gasier and others, 2014], sold by medical traders; a meal with fish counts as a tablet that day [I: oily fish carries vitamin D; which of the game's foods count is read before the build]. **The daylight room does nothing for it**: it gives light, not ultraviolet [S, I above]. Stages [A]: from 0.5 **low** (rest falls 5% faster); from 0.8 **deficient** (moving 5% slower, and a broken bone heals at 80%). Never lethal. **Closed**, a settling line counts the days without sun and the tablets eaten from her stores. **Behind a setting, off unless chosen** [O], also offered on the mod's setup card in the game (the owner's "wizard") [A: Medical's card, since the condition is Medical's] | **Lets** a player who wants it feel months below in the body, and plan for it: tablets in the stores, an hour on the casing a week. **Stops** nothing for a player who leaves it off. **Changes** a mountain base too, by the same rule, when chosen. **Noticed by** the sick bay, the stores, the watch bill when someone is slow |

### Other factions' boats, by the vehicle rule

| | In a raid on us, or at sea | Moored at a base we attack | Captured |
| --- | --- | --- | --- |
| **Watches** (PE1 to PE12) | **Sums only**: her crew from her ledger's plan, always three full watches [A]; her sonar's ears a fixed figure from her faction's tech [A]. No moods, no mail, no sickness: each would cost a ledger of people, and the player could never see it | Her crew stand on her deck as people, as any base's do; the game's own needs work on them | Her people are prisoners, or ours if they join; her posts take our watch bill from then on |
| **Comforts and daylight** | Not counted | Her comforts are things on her deck, to take or break | Ours |
| **Sickness** | Not counted | The game's own | The game's own |
| **Cost with several about** | One figure a boat, saved; nothing an hour | As any base | As ours |

## Settings with their risk

Grades are the agent's proposals until the owner confirms them (the shared rule: a behaviour that puts the player's people at risk has
its own setting, on unless its risk is high). **No setting exists yet**; each is added with its row, and the owner told then.

| Setting [A] | What can be lost, and how it is seen coming | Grade [A] | Starts |
| --- | --- | --- | --- |
| **Months below weigh on her crew** (PE18, PE21, PE23) | Mood, slowly; the need and its stages show | Low | On |
| **A short watch tires her crew** (PE11, PE22) | Rest and mood; her window names every short post before she sails | Low | On |
| **Sickness spreads in her shared air** (PE33) | Health, and a life if nobody tends it; exposure is shown on each person, and the sick are seen | Moderate | On |
| **Vitamin D without sun** (PE36) | Speed and rest, slowly, never life; the condition and its stages show | Low | **Off** [O: "gated behind a main menu setting or something enabled via our wizard"], against the rule's "on" for a low risk, by the owner's choice; offered on the setup card |
| **Bad news waits for home** (PE28) | Nothing lost; it changes only when a person is told | None | No switch: the owner chose "Held until she turns for home" |

## Cost to run

Stated, not measured.

| Work | How often [A] |
| --- | --- |
| The watch bill, closed (PE9) | Once a game hour, a count of the held people against her posts: a few dozen figures |
| Watches on her open deck (PE5) | Ordinary jobs, one a person on watch; the schedule's own look each hour |
| The outdoors patch (PE18) | One check in the game's need, every 150 ticks a rider, only for people aboard a hull with rooms |
| Sickness in shared air (PE33) | At a rare tick, only while someone aboard carries such a disease: one sum for each person aboard |
| Letters (PE26 to PE29) | When something happens at home, and once a game week a person at sea; letters are a short saved list |
| Settling up (PE21 to PE24) | Once, when a room opens: an hour-by-hour run of a few figures a person, as the hunger line already runs |
| Nobody aboard, no boat at sea | **Nothing at all** |

## Saves and removal

- **New saved state**: her roster (sections, captain), each closed room's watch-bill hours by section, each person's exposure hours, the
  letters waiting at the station and in her signals room, each person's held bad news. Keys prefixed `PhobosCrew_` [A].
- **The Watch hour in schedules**: removing the mod leaves a schedule naming an hour type the game cannot find. The game's loader is read
  before the build for what it does with an unknown Def in a schedule [I]; if it does not fall back cleanly, the uninstall sweep paints
  every Watch hour back to Anything first.
- **Safe to add** to a running colony: nothing exists until she is built.

## What a next game would need

The game-free pieces (posts by rung, three sections, a short watch bill, the settling lines, exposure by hours, letters a week) take
only a list of people with capacities and skills, a list of posts, and hours passed. A next game supplies those from its own crew and
stations, and its own needs where RimWorld's outdoors, rest and recreation stand. The schedule hour (PE4) and the game's needs are
RimWorld's and stay here.

## The order of slices

Each piece is first useful on land or on a smaller host, where it can be [A]:

1. **The game-free rules**, with tests: posts by rung, the watch bill's sums, the short watch, exposure by hours, the settling lines.
2. **The Watch hour and posts**, first on her measuring hull's helm, with her deck's first stations (Part B's fixed pieces).
3. **The settling lines**, for her rooms and for [places that sleep](../world/places-that-sleep.md) (the rest line ends its waiting line B14).
4. **Daylight and comforts**: the daylight panel works on land too, for a crew who live under any roof, a bunker's or a mine's.
5. **Letters**: home's letters through the built VLF timetable, then answers from periscope depth with SB40.
6. **Sickness in shared air**: for her deck first; the same rule could serve a sealed bunker.
7. **Vitamin D** (PE36), in D'thorga Medical behind its setting, with its tablet's trade-stock row; her settling line calls it when Medical is active.

## The cards

**The owner answered all ten on 18 Dec 2026**, on the Decisions page; every option offered is kept here. Nine went as the agent leaned; on vitamin D the owner wrote their own answer.

| Card | Question | Options | Lean [A] | The owner chose [O] |
| --- | --- | --- | --- | --- |
| `pe-watch-where` | Where are watches set? | A Watch hour in the game's Schedule tab, filled by her window; her window only, no schedule; a work type in the Work tab | The Watch hour | **A Watch hour in the Schedule tab** |
| `pe-watch-short` | What does a short watch bill do? | Longer watches and tired people, then empty posts that cost speed, depth and ears; a refusal to dive; a warning only | Tired, then empty posts | **Longer watches, then empty posts** |
| `pe-captain` | Who is her captain for the standing order? | A captain named on her roster; whoever has her helm (as built); the crew member with the best Social | Named on her roster | **A captain named on her roster** |
| `pe-closed-moods` | Which of her people's needs settle when a closed room opens? | Outdoors, rest and recreation, with memories by date; those and comfort and beauty too; leave minds waiting, as now | Outdoors, rest and recreation | **Outdoors, rest and recreation** |
| `pe-daylight` | How strong is a daylight room? | As outdoors under a thin roof (a quarter of the day holds steady); as indoors with no roof (an hour a day cures); it only stops the fall | As outdoors under a thin roof | **As outdoors under a thin roof** |
| `pe-vitamin-d` | Do months without sun do anything to the body? | The need for the outdoors only; also a slow vitamin D condition, eased by a daylight room, surfacing or a supplement | The need only | **Their own: "Also a slow Vitamin D condition, gated behind a main menu setting or something enabled via our wizard."** Against the lean: PE36 |
| `pe-letters-from` | Who writes the letters from home? | Written from what really happened at home, by the crew's own people, and the player may add one; the player writes every one; only from what happened | From what happened, and the player may add | **From what happened at home, and you may add one** |
| `pe-bad-news` | What happens to bad news for someone at sea? | Held until she turns for home; sent as it comes; the player decides each time | Held until she turns for home | **Held until she turns for home** |
| `pe-sick-closed` | What happens to someone whose condition worsens while she would close? | It holds her open; it is settled by sums when she opens; nothing | It holds her open | **It holds her open** |
| `pe-air-spread` | Which diseases pass by her shared air? | Flu and plague; flu only; none until a modder lists one | Flu and plague | **Flu and plague** |

## Who chose what

- **The owner:** the boat herself and every choice in [the hub](strategic-submarine.md#who-chose-what); the watch bill waits for her
  posts (`br-watch-bill`, 16 Dec 2026: "With her posts (SB32)"); deterrence only at sea and unfound (SB53); honest data, not dice
  (9 Dec 2026); parallels from real history (15 Dec 2026); her standing order's and two keys' cards (TB16, TB17).
- **The owner, by card, 18 Dec 2026:** a Watch hour in the Schedule tab; longer watches, then empty posts; a captain named on her roster; outdoors, rest and recreation settled at opening; a daylight room as outdoors under a thin roof; a slow vitamin D condition behind a setting, off unless chosen or enabled on the setup card; letters from what happened at home, with the player's own; bad news held until she turns for home; a worsening condition holding her open; flu and plague in shared air.
- **The agent, for the owner to revise:** everything marked [A]: posts as data, their counts by rung, three sections of eight hours, the
  Watch hour, who stands which post, a named captain, the two keys from who is awake, the watch bill as sums, sonar's ears in the
  finding sums, the short watch, upgrades that cut posts; her comforts and their sizes and power; Halfway night; holding riders to her
  deck; the daylight panel and its rate; taking the air; the four settling lines and their figures; who may be aboard; letters from
  home's events, weekly, 60 words, bad news held, answers at periscope depth; a worsening condition holding her open; the sick bay's
  warning; exposure hours and 24 to catch; Commit to the sea; sending someone home; other boats as sums; every risk grade.

## Limits and unknowns

- **How Vehicle Framework ticks a rider's needs on the world map** is not read (PE18).
- **How the game hands out a death's thoughts to someone held or at sea** is not read (PE28).
- **Whether a pocket map is a target for the storyteller's disease incidents** is not read: if it is, an open deck can catch a disease
  as a map does; if not, sickness aboard only comes aboard with people.
- **Whether held people at her berth are listed as the berth map's pawns** (and so can catch a disease from an incident at home while
  frozen) is not read [I].
- **The game's recreation kinds and tolerance**, and **its rest rates**, are named from memory of the game's design and are read before
  the rows that use them [I].
- **The pool's size is disputed** between sources, and the solarium, waterfall and aviary are unverified. **The mid-patrol colds** are
  a search result only.
- **The vitamin D and the British medical figures are from abstracts**; neither paper was opened. PE36's rates are authored after them, and **ultraviolet's part** is stated in outline, not from a paper opened.
- **No published count of a missile boat's whole watch** was found: the posts by rung are ours.
- **Nothing is measured**, nor tested in game.

## Sources

Read on 18 Dec 2026 through search results unless marked. "As summarised" means the search's summary of the page was read, not the
page itself. Nothing here implies that any of these authors endorses our design.

- **Watches.** [The Day, New London, 25 Oct 2015, "Submariners on new 24-hour watch schedule", hosted by the State of
  Connecticut](https://portal.ct.gov/oma/in-the-news/2015-news/submariners-on-new-24-hour-watch-schedule?archived=true) (already cited
  in the hub); [Military Times, 2 Nov 2014, "Submarine boss urges better crew rest in the fleet"](https://www.militarytimes.com/news/your-military/2014/11/02/submarine-boss-urges-better-crew-rest-in-the-fleet/);
  [Naval Postgraduate School, Crew Endurance newsletter, sleep edition](https://my.nps.edu/documents/105475179/105675443/FON+Newsletter+Sleep+Edition+-+Final.pdf/66e0b291-3708-428b-844d-e633d6c50527)
  (the four-on, eight-off schedule before the early 1960s; as summarised); [DTIC ADA422572](https://apps.dtic.mil/sti/pdfs/ADA422572.pdf)
  (the 18-hour schedule and circadian rhythms; as summarised).
- **Her stations.** [PBS NOVA, "Sub secrets: control room"](https://www.pbs.org/wgbh/nova/subsecrets/spriconlortscc.html) (helmsman,
  planesman and diving officer; as summarised).
- **The Typhoon's comforts.** [National Interest, "Typhoon-class: Russia built the biggest submarine ever (it had a swimming
  pool)"](https://nationalinterest.org/blog/buzz/typhoon-class-russia-built-biggest-submarine-ever-it-had-swimming-pool-208883);
  [We Are The Mighty, "This is what it's like inside the world's largest submarine"](https://www.wearethemighty.com/mighty-tactical/this-is-what-its-like-inside-the-worlds-largest-submarine/);
  and the hub's [H I Sutton, Covert Shores](https://www.hisutton.com/The-20REAL-20Red-20October-20-20Typhoon-20SSBN.html). All
  secondary; the pool's size differs between them.
- **Rations and customs.** [Russia Beyond, 8 Jan 2014, "Two months underwater: the life of a Russian
  submariner"](https://www.rbth.com/society/2014/01/08/two_months_underwater_the_life_of_a_russian_submariner_33007.html) (a memoir);
  [Submarine Force Museum, "Hijinks on the high seas"](https://ussnautilus.org/hijinks-on-the-high-seas/) (Halfway Night; as summarised).
- **Light.** [Lighting Research Center, Rensselaer, 2015, circadian lighting for submarines](https://www.lrc.rpi.edu/resources/newsroom/pdf/2015/Submarines_8511.pdf);
  [USNI News, 15 Jun 2021, "Sub force experimenting with anti-fatigue measures to mimic natural light"](https://news.usni.org/2021/06/15/sub-force-experimenting-with-anti-fatigue-measures-to-mimic-natural-light);
  [DTIC ADA148883](https://apps.dtic.mil/sti/pdfs/ADA148883.pdf) (red against dim white light at night; as summarised).
- **Vitamin D.** Duplessis and others, 2005, in *Aviation, Space, and Environmental Medicine* (the abstract, as summarised; not opened);
  [Gasier and others, "The efficacy of vitamin D supplementation during a prolonged submarine patrol", PubMed 25005834](https://pubmed.ncbi.nlm.nih.gov/25005834/).
- **Letters.** [Forces News, "Sublife: the brief and brutal way submariners can message loved ones while
  deployed"](https://www.forcesnews.com/services/navy/sublife-brief-and-brutal-way-submariners-can-message-loved-ones-while-deployed)
  (the Royal Navy's words a week and bad news; as summarised); [Wikipedia, Familygram](https://en.wikipedia.org/wiki/Familygram)
  (secondary; already cited in the hub); US word counts from personal accounts, which differ, and are not cited as fact.
- **Medicine.** [Naval Submarine Medical Research Laboratory, an overview of submarine medicine, DTIC AD1082304](https://apps.dtic.mil/sti/pdfs/AD1082304.pdf)
  (one corpsman; as summarised); [Navy Medicine, "An undersea medical officer's tale from the silent service"](https://www.med.navy.mil/Media/News/Article/3811813/an-undersea-medical-officers-tale-from-the-silent-service/)
  (no evacuation; medical officers on missile boats from 1959 into the 1970s); [Naval Undersea Medical Institute, Submarine Independent
  Duty Corpsman](https://www.med.navy.mil/Navy-Medicine-Operational-Training-Command/Naval-Undersea-Medical-Institute/Submarine-Independent-Duty-Corpsman)
  (the course); M J Scutt and M K O'Shea, "Morbidity rates on Vanguard class submarines during nuclear deterrent patrols: a retrospective
  review over 13 years", *Journal of the Royal Naval Medical Service*, 2009 (the abstract, as summarised; not opened).
- **Sickness aboard.** Tansey, Wilson and Schaefer, 1979, on 885 Polaris patrols, [DTIC ADA076223](https://apps.dtic.mil/sti/tr/pdf/ADA076223.pdf)
  (as summarised); Sawyer and Sommerville, *JAMA*, 1966, a Mycoplasma outbreak aboard a nuclear submarine (as summarised; not opened).
- **Code.** The game's 1.7 build, read with `scripts/query-code.py` from decompiles kept in `.local/`, never committed, and described in
  our own words: `Need_Outdoors` (`NeedInterval`, `CurCategory`), `ThoughtWorker_NeedOutdoors`, the `NeedOutdoors` thought's stages
  (read with `scripts/query-defs.py`), `Pawn_NeedsTracker.NeedsTrackerTickInterval` (every 150 ticks), `TimeAssignmentDefOf`,
  `IncidentWorker_Disease.PotentialVictims` and `IncidentWorker_DiseaseHuman.PotentialVictimCandidates`. Ours: `SettleUpRule`,
  `SealedAir`, `InsideLayout`, `RoomLedgers`, `JointNet`.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): answers written aboard wait and go together when she sends the mail (PE26 to PE30, built), which is the shape of a post day (RW36).

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (20 Dec 2026):** **slice `sub-pe-s1` is built**, in D'thorga Framework 0.814.0: the game-free rules alone, with tests
(`CrewPostRule` for PE1, PE2, PE6 and PE12; `WatchBillRule` for PE3 and PE8 to PE11; `AirSpreadRule` for PE33; `SettlingLineRule` for
PE21 to PE24). Two choices made in building them, the agent's [A]: the bill matches **sonar first**, so the best ears stand sonar (PE10),
and the rest line settles to **the mean of the spell's last day**, since rest on a watch bill rises and falls within each day. The game's
rest, recreation and outdoors rates were read from 1.7 before the build, as PE22 and PE23 asked. The slices are in
[`config/designs/sub.json`](../../../config/designs/sub.json). The rest of the record is as designed on 18 Dec 2026.

**Slice `sub-pe-s2` is built** (20 Dec 2026), in D'thorga Framework 0.817.0 and D'thorga Submarines 0.13.0: the **Watch** hour on the
Schedule tab, the stand-watch job and posts as comps (`CompPhobosPost`, `Work/Watches.cs`), and the measuring hull's watch bill
(`CompPhobosWatchBill`, `LifeAboard/HerWatch.cs`) with Fill the watches and Name her captain. Built: PE4 to PE7 (posts by where she is, her
stations as posts, a plant panel of her own), PE8 and PE9 (the bill painted into schedules, sleep before each watch), PE10 (her sonar
watch's ears feed her hearing), PE11 (no dive with the helm or ballast panel empty), the two keys drawn from the bill, her captain for
standing orders, and the bill's sums kept while her rooms are closed. The agent's [A] choices: each post's capacities and skill, the plant
panel's place in her plant room, and that the hour's own order (stand watch) outranks work and rest unless a person is starving or
exhausted. **Still waiting:** creep speed with no helm (the cost is named, the speed not yet moved), fire control's two posts during a
launch, PE12's merged posts (no upgrade gives one yet), and her own boat taking the bill (she has no stations of her own yet).

**Slice `sub-pe-s4` is built** (20 Dec 2026), in D'thorga Framework 0.822.0 and D'thorga Submarines 0.14.0: the daylight panel and the
outdoors patch in the Framework's core (`Mood/Daylight.cs`: `CompPhobosDaylight`, `OutdoorsRates`, one prefix on the game's need, its step in
`SettlingLineRule.OutdoorsStep`), her riders' rate in her own mod (`HerDeck.cs`), and her comforts as things anyone may build
(`Comforts.xml`). Built: PE13 (the pool, sauna, gym corner and forest panel, with the pool's 16 tonnes in her census and its pump in her
noise), PE14 (any recreation source counts, as the game's own do: nothing of ours to add), PE16 and PE17 (the game's own, unchanged), PE18
(riders below the surface held to her deck's rate, behind **Months below weigh on her crew**, on) and PE19 (the daylight room at +1.0 a
day). The agent's [A] choices, two of them asked on cards and **both kept by the owner as built** (20 Dec 2026): the panel works under any
roof, rock included [O, card `pe-daylight-under-rock`: "The same under rock"]; only a boat that dives and is under holds her riders,
surfaced counting as her hatch open, and the Osprey's riders keep the game's open sky [O, card `pe-riders-which-boats`: "Only a boat
below the surface"]; every size, cost, power draw and joy figure [A]. Their pictures borrow the game's own, tinted, until the owner picks from
`assets/phobos-submarines/requests/comforts-paid.json`. **The owner picked on 23 Dec 2026** (Submarines 0.25.0, Framework 0.862.0): try 1, with
three words of theirs [O]. **No pool**: "I feel other mods, especially Dub's Hygiene, do them so much better than we ever could", so ours is gone, and
its 16 tonnes and its pump with it; a pool of another mod's built aboard counts by its own mass. **The gym** must look "proper and realistic": people are
drawn on the rowing machine's seat, sliding along its rail, a quick drive and a slow return at 24 strokes a minute [A]; the bench and the weights are
scenery until someone asks for more [A]. **The sauna** is "a tie-in with the Dub's Hygiene one ... but meant for our submarine": with that mod it takes its
research, its kind of recreation and what it does for a body; it stays a 2 by 2 cabin, as Dubs' needs a room of its own [C], people go in under its roof, two at a
time [A], and without that mod it is plain recreation as before [A]. **Still waiting:** PE15 (Halfway night needs her patrol window), PE20 (Take the
air on her casing), the comforts shed when her charge runs low (her inside runs on the game's own grid, which has no shedding of ours yet),
and PE14's count in the closed census (slice `sub-pe-s3`).

**Slice `sub-pe-s3` is built** (20 Dec 2026), in D'thorga Framework 0.835.0 and D'thorga Submarines 0.21.0: four new settling lines,
**Rest**, **Recreation**, **Outdoors** and **Memories** (`SettleLines`), worked by `Settling/MindLines.cs` from `SettlingLineRule` when any
closed room opens or is set ashore (`RoomLedgers.Open`, `SetAshore`), and rest and recreation for a place that rests too (`SettleUp.Place`);
the waiting line for sleep is gone (fault-read B14). Her watch bill gives the rest line its sections (`HerWatch.RoomPlan`, from the closed
sums of PE9); with no bill, people sleep a night a day. Memories with dates (PE24) have their one door, `HeldMemories.Give`, which keeps a
memory for someone held and gives it at opening with its real age (`GameComponent_PhobosHeldMemories`, saved under `PhobosCrew_`); nothing
gives one yet (letters, Halfway night and a death aboard come with their slices). PE14's count is made at opening, by the kind of recreation
each held building gives, ours or any mod's. Her mod's settings: **Months below weigh on her crew** now also covers PE21 and PE23, and **A short
watch tires her crew** (new, on, low risk) covers PE22. The agent's [A] choices: 8 hours of sleep a day where there is no watch bill, **4
places a daylight panel** for PE21's shared hours, the panels counted as lit while closed (her plant runs by sums), and the outdoors line kept
to closed rooms (a place's people can walk outside).

**Slice `sub-pe-s6` is built** (20 Dec 2026), in D'thorga Framework 0.835.0 and D'thorga Submarines 0.21.0. **PE33**: sickness in shared air,
the game side of `AirSpreadRule` (`Breathing/SharedAir.cs`): a disease passes by breath when its Def carries `PhobosPassesByBreathExtension`
(flu and the game's plague, by patch), a mod registers its groups of shared air, and each game hour everyone in a group with a carrier gains
exposure by their own chance (the game's immunity factor and its `DiseaseContractChanceFactor` stat), shown as a "breathed in ..." line in the
Health tab, caught at 24 hours, with a message. Her open rooms and her riders are one group (`HerAir.cs`), behind **Sickness spreads in her
shared air** (new, on, moderate risk). **PE31**: a worsening condition holds any closed room open (`Health/WorseningConditions.cs`,
`CloseWait.Worsening`): bleeding, a disease or infection not yet overcome, an operation queued; a birth was already a wait. **PE32**: her inspect
text warns when nobody aboard has Medicine 6 or more. The agent's [A] choices: exposure fades by itself at half a share a day once nobody carries
it; a queued operation counts as worsening; the warning sits in her inspect text, as her window is not built yet. **Still waiting:** the filter
upgrade of her air plant (PE33 halves exposure with it; nothing fits one yet), **Commit to the sea** (PE34) and sending someone home (PE35), which
need her casing and her ways ashore (SB11).

**Slice `sub-pe-s7` is built** (20 Dec 2026), in D'thorga Medical 0.55.0 and D'thorga Framework 0.838.0. **PE36**: low vitamin D, a condition
of Medical's (`PhobosMedical_LowVitaminD`), worked once a game day by `Sunlight/VitaminD.cs` through the game-free `VitaminDRule`: an hour
under open sky while the sky's glow is at least half (the game's own line for daytime) is a day of sun, on a map or in a caravan by day; a
tablet taken that day (`PhobosMedical_VitaminDDose`, for a day after one) holds it. Stages as PE36 says, except **a broken bone healing at 80%,
left out** (the owner's answer to card `pe-vd-bones`, 20 Dec 2026: "Leave it out"; healing stays as the game has it). People held in a closed room are left to their room's line at opening, a held line Medical gives the core
(`MindLines.RegisterHeldLine`): every day closed is a day without sun, and each person takes a tablet a day from what the room held. **Fish
counts** (the owner's answer to card `pe-vd-fish`, 20 Dec 2026: "Fish counts"; Medical 0.56.0): raw fish, or a meal with a fish among
its ingredients, gives the day's dose a tablet gives (`Sunlight/FishVitaminD.cs`, an ingestion outcome added at start-up to every fish of the
game's Fish category and every meal made from ingredients); every fish counts alike [A], and a closed room's line still counts its tablets only. Behind **Vitamin D without sun** (new, off), on the General page of Medical's settings and asked
on its setup card. The tablet: ten from one neutroamine at a drug lab [A], sold by medical traders (its row in `config/trade-stock.json`),
drawn as the game's penoxycyline tinted until a picture of its own is made. A resting place (PS7) does not settle vitamin D yet: its people
wake as they went.

**Slice `sub-pe-s5` is built** (20 Dec 2026), in D'thorga Signals and Society 0.533.0: SB35 and PE26 to PE30, by `SeaLetters`
(`Services/SubmarineLetters.cs`) and the game-free `SeaLetterRule`. Once a game day, for each colonist aboard one of the colony's boats with
a VLF receiver, away from home: a week after the last, their closest person at home (family, lover or partner, or a friend of opinion 20 or
more, alive on a home map) writes **one letter, sixty words at most**, from the game's tales since the last (a birth, a wedding, new lovers, a
raid or great threat, someone recruited, an animal bonded or tamed, a long piece of work or research done), "all is well" for a quiet week;
nothing is written with nobody at home. It goes on the VLF timetable as a letter for that person (`VlfItem.forPawn`), and only they read it
(**a letter from my people at home**, +5). **Bad news** (a death of someone close, or a breakup) is kept at the station and told by a letter to
the player when the colonist is back home (the owner's answer to card `pe-turn-for-home`, 20 Dec 2026: "When they are home, for now"; it
moves to when she turns for home once her "Turn for home" is built); coming ashore elsewhere, it waits for home (Radio 0.534.0). **The game's
own thought for that death waits with it** (the owner's answer to card `pe-bad-news-thought`, the same day: "Make it wait"; Radio 0.534.0): a
patch (`Services/SeaGriefPatches.cs`) keeps each thought the game gives for a death while someone is at sea, away from where it happened, and
gives it when the kept news is told, as if just heard. Answers wait aboard; **Send the mail**, on her convoy, sends them when no
boat of it is under with masts down, and each writer gets **word from them at sea** (+4); after two weeks without word their people at home
get **no word from them at sea**, from -1 to -3 by six weeks. The sending is not yet heard by anyone else: it will be, as a transmission, when SB40 is built (the owner's answer to card
`pe-mail-heard`, 20 Dec 2026: "When SB40 is built"; noted on SB40's row).
Another faction's boat writes and hears nothing (PE30). Behind **Letters from home for those at sea** (new, on) in Signals and Society's
settings. A "harvest in" (PE26) is not told: the game keeps no tale of it.

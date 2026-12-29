# The over-the-horizon radar (4 Dec 2026)

**Status (4 Dec 2026):** slices 1 and 2 are built, in Radio Framework 0.200.0 with D'thorga Framework 0.447.0: the two sites, what flies far off, and raids up to a day ahead ([as built](#slices-1-and-2-as-built); rows 1536 to 1552). Slice 3, its noise on HF, is built in Radio Framework 0.202.0 ([as built](#slice-3-as-built); rows 1591 to 1599). Slice 4, the HF bands as they truly are, is built in 0.205.0 ([as built](#slice-4-as-built); rows 1705 to 1713). Slice 5 (the sea and ships) is designed, and waits until the boats have been tried. **Since Radio 0.243.0 a receiver beside a town hears its noise** (GAT12 in [three frameworks to gather](frameworks-to-gather-2026-12-06.md#gat12-as-built-slice-35-6-dec-2026); row 1970). **Since Radio 0.244.0 an array with the sea in front gains** (GAT13, [as built](frameworks-to-gather-2026-12-06.md#gat13-as-built-slice-36-6-dec-2026); row 1971).

**Where it came from:** row RU30 of [the radio's upgrades](radio-upgrades-review.md) and row RD32 of [radar and air defence](../signals-and-defence/radar-and-air-defence.md#part-7-over-the-horizon) are the same radar. The owner chose both, and RU30 was to have a record of its own first. The owner, 4 Dec 2026: "Let's write the over-the-horizon radar design record next". While it was being planned they added: "As it loses maintenance, it could perhaps get noisier across the bands?" That is now [OH11](#c-its-noise).

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in code; **[D]** in a Def; **[run]** worked out from our own HF tables for this record; **[authored]** made up for play. Letters such as [H] and [EA] name a [source](#sources), which says how much of it was read.

## Read this first

- **What it is:** a radar that bounces its beam off the sky and comes down 500 to 3,000 km away, which is **17 to 100 world tiles**. Our longest radar today sees about 314 km (10 tiles) [C].
- **It stands in two places, both away from home** [O]: a sender, and a receiver 3 to 6 tiles from it. Caravans build them. Home reads them by microwave, data radio or HF.
- **It is blind close in.** Nothing nearer than about 17 tiles is ever seen. **So where you put it matters more than anything else**: [beside home it loses a raid about 11 hours before it lands; 17 tiles behind home it follows the raid almost to the door](#where-to-put-it).
- **The sky decides.** At dusk it may see 2,000 km. At a summer noon it may barely see 750.
- **It warns of drop and air raids up to a day ahead** [O], where every radar stops at 4 hours today. **Raiders on foot are never seen.**
- **It does one job at a time** [O]: air, ships, the sea, or the bands.
- **It is loud.** A switch decides whether it keeps out of the way or sees its best and spoils HF for half a continent [O]. **A neglected one leaks across the bands even when it is polite** [O].
- **Nothing is at risk unless you ask for it** [O]: the sites wear and can be raided only with **Relay masts and radar sites wear and can be raided** on (until 0.200.0 its name spoke of relay masts alone). That setting starts off.

## The honest part

- **In a quiet world there is little to see.** Other factions send almost nothing through the air today [C]. Until [a living region](../world/living-region.md) is built, the first slice mostly shows your own aircraft, your pods and missiles. **The raid warning is what would earn its keep**, so slices 1 and 2 should be built and tested together.
- **Small things are often missed.** A missile of 1 m² is followed at 500 km for about 29% of the hours of a year, and hardly ever farther out [run]. The real ones have the same trouble: cruise missiles are often beyond them, above all at night [LP].
- **It cannot aim anything.** It places a target to about a tile [RS: 10 to 40 km], with no height. The American one was built to warn, not to direct an interception [HAER].
- **The warning does not make a raid come sooner, and it does not only warn.** The game decides on a raid at the moment it would arrive, so our radars **hold it back** for as long as the warning lasts [C: `RadarWarning.TryHold`]. A day's warning is a day's grace. That is a true advantage and is priced as one.
- **In PG12, the owner's colony, only 2 of the 9 hostile factions have a town within 100 tiles** (at 27 and 72 tiles; the next nearest is 150) [run, from the save, read only]. A raid is taken to come from its faction's nearest town [C], so nearly every one would cross the radar's view, **if it faces that way**. It has one quarter of the compass.

## The owner's choices

Put as cards on 4 Dec 2026. Every option is recorded, with the agent's lean marked.

| # | Question | Options, as put | Answer |
| --- | --- | --- | --- |
| 1 | Where does it stand? | Sender at home, ears away (lean) · Both halves away · One building at home · A small one first, then the great one | **Both halves away**: "Both halves away, setup via caravan, and that setting for relays and whether they can be raided or not also applies here. It sends what it hears home by microwave, data radio, or HF. Would this all work?" **Yes**: [OH2](#a-the-radar-and-its-two-sites) and [OH13](#d-keeping-it) say how |
| 2 | How early may it warn of drop and air raids? | Up to a day (lean) · Up to 12 hours · As far as it truly sees, about 2.8 days · No earlier than now (4 hours) | **Up to a day** |
| 3 | What does it watch, one job at a time? (several allowed) | Aircraft and missiles · Ships and boats · The sea and its storms · The bands as they truly are | **All four** |
| 4 | How does its noise work? | A switch on the radar (lean) · Always the Woodpecker · Always polite | **A switch on the radar**. Polite: it keeps to clear channels, sees a little less, and bothers only your own HF close by. Any frequency: it sees its best and buzzes across the bands; friends write to complain, and one may send dots back |
| 5 | Who is there? | Nobody, run from home (lean) · People live at both · People only at the receiver · Either, your choice | **Either, your choice**: the sites run by themselves, and anybody you leave there keeps them mended and tells contacts apart sooner |
| 6 | What does wear do? | Not a card: the owner's own idea | **It gets noisier across the bands** |

**An older choice still stands:** on 28 Nov 2026 the owner chose that its noise fills HF, behind a setting that starts on.

## How it works

```mermaid
flowchart LR
    S["Sender<br>never stops"] -->|up| I(("The sky"))
    I -->|down, 17 to 100 tiles out| T["Aircraft, ships, sea"]
    T -->|a faint echo, the same way back| I
    I --> R["Receiver<br>3 to 6 tiles from the sender"]
    R -->|"microwave, data radio or HF"| H["Home's radar console"]
    B["Blind: nearer than 17 tiles"] -.- R
```

- **Two sites, because it never stops sending.** Real ones send a steady sweeping tone, and a receiver beside it would hear nothing else. The Australian sites are about 100 km apart [EA], the American ones 80 to 160 km [FR].
- **It tells moving things from the ground by their speed** [H]. The ground's own echo is tens of thousands of times stronger than an aircraft's (47 dB in the handbook's example). Only movement separates the two.
- **So somebody walking is never seen**, and neither is a parked or slow vehicle [A, from the physics; no source read gives a figure for land vehicles].

### The sum (OH1)

The handbook's HF radar equation [H] is used as it stands:

`signal/noise = power × gain out × gain back × time × wavelength² × target × sky losses ÷ (noise × losses × (4π)³ × distance⁴)`

**Our HF tables already hold the hard half** [C]: what the sky loses one way, how often a path is open, and the noise at the receiver, by band, month, hour, latitude and sunspots. The radar uses the same loss twice.

| Figure | Value | From |
| --- | --- | --- |
| Average power | 158 kW (52 dBW) | Jindalee's second stage [EA] |
| Gain, sending and receiving | 21 dB and 32 dB | The same [EA] |
| Time on one patch of sky | 20 s | [A]; real figures are 1 to 10 s for aircraft [LP], longer for ships |
| Other losses | 10 dB | [A] |
| Wanted above the noise, to follow a target | 13 dB | [A]; Lewis and Postol use 6 dB [LP] |
| Beam | 0.5° wide; a patch about 20 km deep | [EA] |
| Reach | 500 to 3,000 km | Read as 1,000 to 3,000 for Jindalee [EA], 500 to 1,600 nautical miles for the American ROTHR [FAS]. A single bounce cannot pass about 3,300 km in practice [LP] |

**How much of a year it can follow a target** (share of all hours and months, at 40° latitude, on the best frequency) [run]:

| Target | Sun | 500 km | 750 | 1,000 | 1,500 | 2,000 | 2,500 | 3,000 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Airliner, 100 m²** | Quiet | 80% | 97% | 94% | 43% | 13% | 6% | 1% |
| | Middling (50 sunspots) | 100% | 96% | 93% | 62% | 40% | 32% | 23% |
| | Busy (150) | 95% | 88% | 88% | 84% | 76% | 69% | 52% |
| **Ten raiders in pods, 20 m²** | Quiet | 80% | 81% | 48% | 1% | 0 | 0 | 0 |
| | Middling | 97% | 80% | 38% | 6% | 8% | 2% | 0 |
| | Busy | 86% | 80% | 56% | 37% | 35% | 23% | 8% |
| **Missile, 1 m²** | Middling | 29% | 2% | 0 | 0 | 0 | 0 | 0 |

**Three things follow, and they are the game:**

1. **The sun's cycle matters.** Ours runs 5 to 180 sunspots over three game years [C]. In the busy year this radar is magnificent; in the quiet one it is a short-sighted giant.
2. **Near is always better than far.** The best view of anything is at 500 to 1,000 km.
3. **Latitude matters a little.** Near 60° the small targets do better at 750 to 1,000 km, with the quieter bands there (a 20 m² target at 1,000 km 95 to 97% of the time with a quiet or middling sun) [run]. Near the equator everything does a little worse. **Our tables do not carry the aurora's own clutter**, which is why the American sites faced no farther north [HAER]; so a radar facing the poles is flattered here.

**Through one day in March**, an airliner, 40° latitude, 50 sunspots: how many dB it stands above what is wanted, and the band [run]. A minus means it is lost.

| | 00h | 03h | 06h | 09h | 12h | 15h | 18h | 21h |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 500 km | 14 (4 MHz) | 19 (4) | 26 (4) | 20 (7) | 7 (7) | 19 (7) | 19 (7) | 18 (4) |
| 1,000 km | 2 (4) | 5 (4) | 12 (4) | 6 (10) | **-3** (10) | 7 (10) | 11 (10) | 6 (4) |
| 2,000 km | **-4** (10) | **-3** (10) | 0 (10) | 4 (18) | 0 (21) | 3 (21) | 4 (18) | **-1** (10) |
| 3,000 km | **-8** (10) | **-7** (10) | **-7** (14) | 1 (21) | **-6** (25) | 0 (25) | 1 (21) | **-6** (14) |

### Where to put it

**This is the finding the record turned up, and it is the best decision in the whole design.** The blind ring is round **the radar**, not round your home. So a radar far behind home, looking over it, has its blind ring at its own back, and home's own sky in its best range. Australia's sites stand well inland for the same reason [A: our reading of the map; no source read says so].

**A raid of ten in pods (20 m²), flying straight in at the game's 45 km an hour, 40° latitude, middling sun, warnings stopped at 24 hours** [run]:

| The radar stands | First seen before landing | Last seen before landing |
| --- | --- | --- |
| Beside home | **22 hours** | 12 hours. Then it is in the blind ring, and only an ordinary radar sees it again |
| 10 tiles behind home | 18 hours | 5 hours |
| **17 tiles behind home** | 15 hours | **Almost at the door** |
| 25 tiles behind home | 11 hours | 1 hour |

- **Beside home: the longest warning, and then silence.** Behind home: a shorter warning, and you never lose them.
- **A raid of five** (10 m²) is first seen at 20, 14, 9 and 5 hours. **A raid of thirty** (60 m²) at 24, 22, 21 and 18.
- Over the three suns, the twenty-four hours and the twelve months run, a raid of ten was missed at most 1% of the time, if it crossed the quarter the radar faces.
- **The links allow it.** Radar and HF count a tile as 30 km, VHF and microwave as 1 km [D]. The 17 tiles that the radar sees as 510 km are 17 km to a microwave dish.

## The rows

### A. The radar and its two sites

| Row | What | Lets, stops, changes; who notices | Risk |
| --- | --- | --- | --- |
| OH1 | **The sum**, as above: a game-free rule beside `PassiveRadarRule` [C], with tests | The ground for the rest | None |
| OH2 | **Two sites, built by caravan** [O]. Each is a place on the world map of the relay mast's kind, with no map of its own. Each grows by stages from what caravans bring, as [the valley telescope](radio-huge-telescopes.md#the-valley-is-a-site-like-a-relay-post) does. **They must stand 3 to 6 tiles apart**, and the sender offers the tiles that fit. Founded on land that is not mountainous: the arrays are kilometres long [A] | **Lets** a colony have a great work that is not inside its walls. **Stops** nothing. **Changes** where caravans go. **Noticed by** towns near it and anybody on HF | See [OH12](#d-keeping-it) |
| OH3 | **The quarter it faces.** 90° [A]; one American sender covers 64° [FAS]. **Chosen when the receiver is founded, and fixed.** The window shows the ring and the quarter on the world map before anything is paid, with how many known hostile towns are in it and whether home is | **Lets** you choose whom to watch. **Stops** you watching everyone. **Changes** where you stand it | None: it is shown first |
| OH4 | **One job at a time** [O], set at the radar console at home: air, ships, the sea, or the bands. It goes on until it is changed. A change takes an hour [A]. The real one serves them in turn too, and each takes time from the others [T] | **Changes** the day: watching the sea for a convoy is a day without raid warnings. **Noticed by** whoever is on radar watch | Low: the console says in plain words what is not being watched |

### B. What it watches

| Row | What | Lets, stops, changes; who notices | Risk |
| --- | --- | --- | --- |
| OH5 | **Air.** Everything the radar picture knows already: aircraft of any side, missiles, Fortified's tracks [C]. **New:** drop pods and shuttles on their way across the world, which our radars cannot see today. A contact is drawn as a smudge a tile wide, with a heading and a rough speed and **no height**. It is unknown until told apart | **Lets** you see farther than anything else you own. **Changes** how you plan flights. **Noticed by** the radar watch | None |
| OH6 | **Drop and air raids, up to a day ahead** [O]. The raid's path is followed back from the landing, hour by hour, against the bands of those hours. It is warned of at the first hour it can be seen, 24 hours at most. **If it was lost again in the blind ring the letter says so**, and gives the hours it will be unseen. The raid's kind and size are rough until it is told apart. One hold for a raid, whoever saw it, as now [O, 28 Nov] | **Lets** you bring a caravan home, call friends, build. **Stops** surprise from one quarter. **Changes** what a day before a raid is. **Noticed by** everybody: letter, alert, and the blip | Low. A day's grace is strong; the [price](#what-it-costs) is meant to match |
| OH7 | **Ships.** Metal hulls under way, when they move clearly faster or slower than the waves. **At 15 MHz the sea's own echo sits at about 4 m/s (8 knots)**, so a ship at that speed hides in it [BR]. Rough seas hide them all [EA]. Small wooden boats are "highly improbable" [EA]; the smallest the real one was made for is a patrol boat of the Armidale class [EA]. So: **the coaster and the large workboat yes, the trawler in calm seas, a dinghy never** [A] | **Lets** you find a ship of yours that has gone silent: it ties to the overdue reports there are. See [a ship that calls](../boats-and-submarines/working-boats.md#part-eleven-ships-that-call-ships-taken-and-ransoms-wb48-to-wb57) before she is at the door. **Changes** what a lost contact means. **Noticed by** harbours | None |
| OH8 | **The sea and its storms.** The waves and wind of `SeaRule` over the quarter, read off the echo of the waves themselves, as the real one does: wind maps were a regular product of Jindalee [H]. A storm is drawn with its track for the next hours | **Lets** boats be sent, or not, on knowledge. **Changes** when a convoy sails. **Noticed by** harbours and crews | None |
| OH9 | **The bands as they truly are.** The HF forecast gives chances. The day's true openings are drawn by the game for each path [C]. This radar listens to its own echo over its quarter and shows **which bands are open now, and where they come down** | **Lets** an operator stop guessing. **Changes** how far HF is planned. **Noticed by** the radio watch, calls, mail by HF | None |

### C. Its noise

| Row | What | Lets, stops, changes; who notices | Risk |
| --- | --- | --- | --- |
| OH10 | **A switch: polite, or any frequency** [O]. **Polite** keeps to clear channels, keeps off the amateur bands as the American one must for good [FR], and loses 3 dB [A]: beside home, a raid of five is then missed 12 to 23% of the time at 40°, and up to 39% near the equator [run]. It is heard only by **your own HF close by**, within 3 tiles of the sender [A]. **Any frequency** sees its best, and is heard wherever the sky sets it down | **Lets** you choose between seeing and being a neighbour. **Stops** quiet HF in its quarter. **Changes** how friends think of you. **Noticed by** every HF radio there, yours included: friends write to complain through the mail there is, and one may sit down and **send dots back** | Low. Setting: **Over-the-horizon radar fills HF with noise**, on |
| OH11 | **Wear makes it noisy** [O]. Corroded joints between metal parts act as crude diodes, and turn one strong signal into many. Ships with strong HF sets know it as the rusty bolt effect [RB]. **Below 60%** it leaks into the bands on either side. **Below 30%** it is heard at twice its frequency too. **This happens even when it is polite** [A, the steps]. The bands' view names the culprit | **Lets** you hear neglect before you see it. **Changes** why you would send somebody. **Noticed by** friends, who ask politely whether you know | Low, and only with wear on. Cured by a service, or by people there |

**How loud, honestly.** By our own tables the true signal would be 36 to 80 dB above a voice channel's noise wherever the band it uses is open in its quarter, and still 15 to 59 dB outside it [run: March noon, 40°, 10 and 18 MHz]. That is a band with nothing else in it. But a radar is one signal about 10 to 40 kHz wide in a band hundreds wide, and an operator moves away from it. **So the floor on that band is raised by 12 dB in its quarter and 4 dB elsewhere, wherever the sky brings it** [A, authored]: enough to lose far voice and spoil mail, not enough to end HF.

**What it was really like.** The Soviet radar people called the Woodpecker ran from July 1976 to December 1989, mostly at 10 pulses a second between 7 and 19 MHz, about 40 kHz wide, and brought thousands of complaints [W]. Makers sold receivers with "Woodpecker blankers". Amateurs formed a hunting club, and sent dots back at its own rate to make it move. **Sources disagree on whether that worked** [ARRL, MH]. Ours may move off, or may not: a roll, and a line in the logbook either way [A].

**Its sound.** The owner has their own recording of a modern one on the 20 m band, at 12.0 sweeps a second. It is a fair model, if they want it used. **The owner chose a made sound, modelled on it** (4 Dec 2026): [in since slice 3](#slice-3-as-built).

### D. Keeping it

| Row | What | Lets, stops, changes; who notices | Risk |
| --- | --- | --- | --- |
| OH12 | **People there, or nobody** [O]. The sites run by themselves. **Keepers are any outpost of yours on the same tile, or a caravan halted there.** No new kind of place is needed: the outposts mod refuses a tile only for a settlement or another outpost on or beside it, and a place like ours does not count [C: `Outposts.Utils.CanSpawnOnWithExt`]. Keepers stop the wear and tell contacts apart in half the time [A]. **The setting Relay masts and radar sites wear and can be raided covers the sites** [O] | **Lets** you leave it alone or live there. **Changes** what an outpost is for. **Noticed by** hostile towns within 12 tiles, with the setting on | **High** with the setting on: a whole site can be lost at once. So the setting starts **off**, as it does now |
| OH13 | **The way home** [O]. The receiver needs a link: microwave hops, a data radio, or an HF modem. All three carry a colony's radar picture today, more slowly on a slower link [C: `Backbone`, `DataWays`, `FarRadarPicture`]. The sender needs only to be told its job, over any of them. **With HF as the way home, the receiver is deaf while it sends.** With no link, what was last seen stays on the map and grows old | **Lets** relays you have already built earn more. **Stops** nothing. **Changes** where you put masts. **Noticed by** the radar console | Low: the console says when it last heard |
| OH14 | **When it fails.** Dawn and dusk, when the sky changes quickly. A solar flare, by day: minutes to an hour for the real one [BoM]; here for as long as the game's flare lasts, over the sunlit part of the quarter [C]. The quiet years of the sun. **Blind, not broken**: it comes back by itself | **Changes** whom you put on watch, and when. **Noticed by** the console, and an alert while raids are its job [A] | None |
| OH15 | **Pictures.** The sender: a row of tall masts of several heights. The receiver: a long line of small paired masts. **Put together from our own masts and dipoles first, which costs nothing.** Each stage adds to the picture, so what is paid for is seen | | Bought pictures only on the owner's word, with the price |
| OH16 | **Beside other mods.** The Dead Man's Switch - Expedition has an over-the-horizon warning radar of its own: one building, 5 by 5, 12,000 W, a flat 40 tiles, at any hour [D]. **It is left alone.** Theirs is sure, at home and shorter. Ours reaches farther, needs two far places, and depends on the sky. Both may run, and a raid is still held once | **Stops** nothing of theirs | None |

**What happens at the two sites with the setting on**, by the relay mast's own rule [C]: they wear out in about 60 days unless somebody comes or stays; below 10% they fall silent; hostile towns within 12 tiles may wreck one, on average after 20 days beside such a town and 120 at the edge. **A wrecked site leaves its foundations** [A]: [its first stage stays](#slices-1-and-2-as-built). A radar with one half lost is silent, and the other half is unharmed.

**An outpost beside a site is raided by the outposts mod's own rules**, whatever our setting says, as any outpost is. **The setting's name and words took in the radar's sites in 0.200.0.**

## What each lets, stops and changes, in short

| | |
| --- | --- |
| **Lets** | See 17 to 100 tiles in one quarter: a day's warning of raids from the air, ships at sea, storms coming, bands open |
| **Stops** | Quiet HF while it runs on any frequency; surprise from one side |
| **Changes** | Where you build, where caravans go, what you do with the day before a raid, and what your neighbours think of you |
| **Noticed by** | Every HF radio in its quarter, friends (by mail), hostile towns near the sites, the radar and radio watch, harbours and crews |

## Risks and settings

| Behaviour | What can be lost | Grade | Setting |
| --- | --- | --- | --- |
| A site is wrecked | Hundreds of steel and the components, at once | **High** | **Relay masts and radar sites wear and can be raided**, there already under a shorter name, **off** [O] |
| A site wears out | The radar, until it is serviced. Slow, and shown | Low | The same one |
| Its noise on HF | Worse calls and mail while it runs | Low | **Over-the-horizon radar fills HF with noise**, since 0.202.0, **on** [O, 28 Nov] |
| A raid is held for up to a day | Nothing | None | **Radar warns of drop and air raids**, there already, on. Its words name this radar's day since 0.200.0 |

## What it costs

**All [A], for the owner to revise.** Next to [the valley telescope](radio-huge-telescopes.md#what-they-cost-a), which is the greatest work there is, this is a little less in all.

| | The sender | The receiver |
| --- | --- | --- |
| 1. Founding: camp, clearing, ground wires | 150 steel, 8 components | 150 steel, 8 components |
| 2. The masts | 600 steel, 10 components | 500 steel, 10 components |
| 3. The set | 200 steel, 25 components, 6 advanced (the transmitters) | 100 steel, 15 components, 4 advanced (the receivers) |
| Work | About 2 days a stage for three people | The same |
| People needed | Construction 6 to lay out the masts | The same |

- **Together:** 1,700 steel, 76 components and 10 advanced, in six stages. The steel alone is 850 kg, so it asks for a lorry or a long string of pack animals.
- **Research:** `Over-the-horizon radar`, 4,000 points, after the long-range radar (3,000) and HF.
- **Service:** 2 components a site, for a relay mast's 1.
- **Electricity:** radioisotope generators carried there [O]: 1,000 to 3,600 W for the sender, 500 W for the receiver [A]. A receiving site of the American kind has a 500 kVA supply [FR], so this is a simplification. [Power lines](remote-power.md) are another way, since Radio 0.206.0.

### Cost in play

Radio's first rule is performance.

| Part | When | What |
| --- | --- | --- |
| What the sky allows | Once a game hour, and only while both sites work | A **fixed grid** over the quarter: 9 bearings by 8 distances by 9 bands, 648 looks in the tables. Kept for that hour |
| Air contacts | At the radar picture's own look, every 30 ticks, only while somebody or something is looking [C] | One cell for each thing already in the list |
| A raid | When the storyteller sends one | At most 24 cells of the hours ahead |
| Ships, the sea | Once an hour, on that job | Your ships; the sea at the grid's 72 places |
| Noise | When an HF path's noise is worked out, kept as today's is | One more sum for each such radar |
| None built | | One check of an empty list |

**A trap to avoid** [C]: `HfService.OpenLossDb` draws the day's luck for each pair of tiles. Asked for every tile a raid passes over, it would flicker from tile to tile and fill its store. **The radar asks by the cell of its grid**, so a patch of sky is open or shut for the whole day's draw. The exception is OH9, which must ask the very path a call would use, for the places you know.

**Between our nine bands:** the tables hold the amateur bands only [C]. A real radar works between them. Each table band stands for the stretch round it [A]. Polite or not changes who hears it, not what it sees beyond the 3 dB.

It is to be measured with `scripts/perf.py` before it is called cheap. That asks the owner first.

### Size of the work

| Part | Size | Leans on |
| --- | --- | --- |
| Sites, stages, quarter | Large | `WorldObject_PhobosRelayMast`, `ValleyTelescope` |
| The sum and the grid | Medium | `HfTable`, `PassiveRadarRule` |
| Into the radar picture | Medium: a contact with no height and a rough place is new | `RadarPicture` (its `AnyEyes`, `Contacts`, `OverMap`; this radar never answers the last) |
| Raids | Medium | `RadarWarning.TryHold`, whose 4 hours stay for every other radar |
| Noise and wear | Medium | `HfService.FloorWithAtmosphereDbm`, where contests add theirs; radio mail and radio friends |
| The bands, the sea | Small each | `HfForecast`, `UI/HfBandViews`, `SeaRule` |
| Ships | Medium: there is no ship contact today | [Working boats](../boats-and-submarines/working-boats.md) |

## An order of slices

| Slice | Rows | What it gives |
| --- | --- | --- |
| **1. The sites, the sum and air**: [built](#slices-1-and-2-as-built), 0.200.0 | OH1 to OH5, OH12 to OH16 | Two places on the map, and far contacts |
| **2. Raids**: [built](#slices-1-and-2-as-built), 0.200.0 | OH6 | A day's warning. **Test with slice 1** |
| **3. Noise and wear**: [built](#slice-3-as-built), 0.202.0 | OH10, OH11 | The switch, the complaints, the dots, the rust |
| **4. The bands**: [built](#slice-4-as-built), 0.205.0 | OH9, OH4 | Where HF truly comes down today |
| **5. The sea and ships** | OH7, OH8 | After the boats have been tried |

## Slices 1 and 2 as built

**Radio Framework 0.200.0 with D'thorga Framework 0.447.0, 4 Dec 2026**, on the owner's word: "Yes please, start on slices 1 and 2 together". of [the test pass](../in-game-test-pass.md)).

**What is there:** the research, the two sites in three stages each, the quarter chosen and shown before paying, generators, the three ways home, far contacts on the scope and the world map, and warnings up to a day ahead.

### What differs from the rows, and why

| Row | As designed | As built [A] |
| --- | --- | --- |
| Electricity | Open | **Radioisotope generators** [O], packed and carried there. The sender works from 1,000 W and is at its best with 3,600; the receiver needs 500. Room for 12 and for 6. They can be taken back. Rimatomics' own generator is taken too |
| OH2 | The sender offers tiles that fit | Two rings show where the other half may stand, for a site without one. Either half may come first. A tile that would not work is said before paying, and still allowed |
| OH4 | One job at a time, chosen at the console | **There was one job: air and raids.** The choice came with [the second](#slice-4-as-built). The sender needs no link to be told |
| OH5 | A heading and a rough speed | Neither: a place to about a tile, and no height. **Drop pods and shuttles in flight are now seen by every radar**, not only by this one |
| OH6 | A raid is seen at the first hour it can be | As designed. The letter says whether it is followed all the way, lost and found again, or lost for the last hours. **A raid more than 4 hours out has an ordinary alert, and wakes nobody** |
| OH10 | A switch | [With slice 3](#slice-3-as-built). Until then it was polite: 3 dB less, and no noise for anybody |
| OH12 | A wrecked site is founded again at half price | **The first stage stays** (camp and ground wires), and it is built up again from the second. Generators, dishes and masts are lost. The other half is unharmed |
| OH12 | Keepers | An outpost on the tile, a halted caravan, or the crew of a halted convoy. They stop the wear, **raiders go by a site with people in it** (and one with nothing but its foundations), they tell contacts apart twice as fast, and it is they who build |
| OH13 | Deaf while it sends by HF | **3 dB less** while HF is its only way home. After 12 hours with no way home, old contacts go |
| OH14 | An alert while it is blind | **No alert**: it would nag every night. The scope and the site itself say it |
| Cost in play | A fixed grid of 648 looks, once an hour | **Only the patches that something is in**, each once an hour. Nothing flying, nothing looked up |

### In code

- **`Physics/OverHorizonRule.cs`**: the sum, the patches and a raid followed hour by hour. Game-free, with tests.
- **`Services/OverHorizon/`**: `WorldObject_PhobosRadarSite` is a relay mast with more to it, so relays, dishes, wear, raids and the world map's lines came with it. `OverHorizon` holds the pairs and the pictures, `RadarSites` the founding and the people, `SitePowers` the [electricity from elsewhere](remote-power.md), `TravellingPodTargets` the pods.
- **`RadarPicture`**: a far picture is a `SentPicture`, whether another home's or this one's.
- **`RadarWarning.TryHold`**: the four hours stand for every other radar. One hold for a raid, as before.
- **Defs**: `OverHorizon/Defs/OverHorizonRules.xml` has every figure, `OverHorizonSites.xml` the research, stages and costs.
- **Pictures**: three for each half, so each stage paid for is seen, and four buttons. All drawn by `assets/phobos-radio/draw_radar_sites.py`, at no cost.

### Found while building

- **A convoy's crew is not counted as being in its caravan**: they sit in the vehicles. `RadarSites.Aboard` asked the vehicles for them; since Framework 0.455.0 `CaravanHands.All` does, for everything.
- **A day of a red flashing alert** would have been the price of a day's warning. Hence the second, ordinary alert.

## Slice 3 as built

**Radio Framework 0.202.0, 5 Dec 2026**, on the owner's card: "Radar noise first, then the lines". of [the test pass](../in-game-test-pass.md)).

**What is there:** the switch at either half, the noise on every HF link that meets it, rust that spreads it, the panel and marks on the HF bands tab, the sound as a call begins, letters from towns, and dots sent back.

| Row | As designed | As built [A] |
| --- | --- | --- |
| OH10, how loud | 12 dB in its quarter, 4 dB elsewhere, wherever the sky brings it | As designed, and **6 dB within 3 tiles of a polite one's sender**, on the bands it works by |
| OH10, which bands | Not said | **Those that bring the most back this hour**, along the middle of each view it serves. So they change with the day, as the real ones' did |
| OH10, whom it reaches | Every HF radio there, yours included | **Every HF link, at whichever end it is heard**: calls, data, mail, beacons, contests, towns' calls. The forecast stays the natural sky's, and the board says what is heard now |
| OH10, complaints | Through the mail there is | A letter from a town that truly hears it on an HF band of its own, about every 6 days while it is loud. **Promise clear channels** (+3 goodwill, and the switch turns off), or **say that it goes on** (−3). A promise not kept by the time it reaches them is −2 |
| OH10, dots | A roll, and a line in the logbook either way | About every 8 days. Half the time **it moves off**, and keeps to clear channels for 8 hours |
| OH11 | Under 60% into the bands beside, under 30% at twice its frequency | As designed, **at half the dB**. A town's letter is kind about it, and costs nothing |
| The setting off | No noise | **No switch either, and the radar sees its best**: without a price, the choice would be none |

**How a call shows it.** When somebody begins an HF call on a band it is heard on, the sweeps come from their set and **Radar noise on 20 m** stands over them, at most once an hour for each person. The HF bands tab marks the band, names the culprit, draws the sound as a receiver shows it, and has a button to hear it. **All that is heard is also seen** [O, a standing wish].

### In code

- **`Physics/RadarNoiseRule.cs`**: how a band is reached and by how many dB. Game-free, with tests.
- **`Services/OverHorizon/RadarNoise.cs`**: who hears what, the letters and the dots. `HfService.FloorWithAtmosphereDbm` is the one place where HF's noise is summed, so one line there reaches everything.
- **`UI/RadarNoiseView.cs`**: the switch, the marks and the panel.
- **Every figure is in `OverHorizonRules.xml`**, but for the rust's steps (60%, 30%, half) and the goodwill.
- **The sound** (S187 of [the catalogue](../art-and-sound/sound-catalogue.md)) is made by `assets/phobos-sounds/make_radar_sweeps.py`: falling sweeps, 12.0 a second, through an SSB receiver's passband, with a little fading and hiss. Nothing of the recording is in it.
- **The pictures**: two buttons, by the script that drew the others.

## Slice 4 as built

**Radio Framework 0.205.0, 5 Dec 2026**, on the owner's word: "Let's start on Slice #4, the bands". of [the test pass](../in-game-test-pass.md)).

**What is there:** the radar's job, given at the receiver, a radar console, its scope or the HF bands tab; and on the job of the HF bands, a page of the true sky on that tab, lines on the world map, and better HF through the sky it listens to.

| Row | As designed | As built [A] |
| --- | --- | --- |
| OH4 | One job at a time, set at the console; a change takes an hour | As designed, and **for 3 or 6 hours and then back to the air by itself**, so that nobody forgets it there. The job is the receiver's: two receivers of one sender may do different work. It can be given while a home reaches it or people are there |
| OH9, which paths | The places you know, in its quarter | **Those whose way is bent in the sky it looks through.** A radar hears its own signal come back by way of a stretch of sky half as far out as the ground it sees: 8 to 50 tiles. A path between two others goes through the sky at its middle, so if that lies there, the radar knows it. **Both ends may be anywhere** |
| OH9, what it tells | Which bands are open now, and where they come down | For each place and band: **open now for speech or Morse, for how many hours yet, or in how many it opens**, for 12 hours ahead. No flare is in it beforehand |
| OH9, whom it tells of | The places you know | Your other homes and caravans with HF first, then the nearest towns that have HF and talk to you: 24 at most |
| OH9, who notices | The radio watch, calls, mail by HF | **3 dB better on every HF link by the sky between that home and anybody through that sky**: the radar hears which channel is the clearest. The Australian one has such a part of its own, which listens across HF every two minutes and says which channels are clear [FM]. The 3 dB is ours [A] |
| Where it is seen | Not said | The HF bands tab, under the day's forecast. On the world map with the receiver selected: the sky it listens to in blue, and from home a line to each place open now in its band's colour |

**What it adds to what there was.** The beacon monitor tells what is open now to the beacons, and a letter from a town tells a week to four places. The radar tells twelve hours to everybody through its sky, every hour, with nobody to ask. **The price is the watch on the air.**

### In code

- **`Physics/SkyOpeningRule.cs`**: which paths go through the sky it hears, and what the hours say. Game-free, with tests.
- **`Services/OverHorizon/RadarJobs.cs`** has the jobs in words; `WorldObject_PhobosRadarSite.Take` gives one. **`RadarBands.cs`** has the page and the 3 dB, asked once in `LinkBudgetService` where a link goes by the sky.
- **`UI/RadarJobView.cs`**: the button, the page and the map's lines.
- **A picture that `Reaches` home** is one that works and gets there; one that is `Coming` also watches the air, and everything that looks for aircraft and raids asks for that.
- **Cost:** the page is worked out one place a frame while it is looked at, once an hour. The 3 dB is one sum for each link by the sky to or from that home, and only with a radar on this job.

### Not done yet

Slice 5 (the sea and ships), after the boats have been tried. **Each is one more job** in `RadarJob`.

**Realism on top** (the owner, 6 Dec 2026): a receiver beside a town hears its noise (GAT12), a coastal site gains from the sea in front of it (GAT13), and a surface-wave radar for the coast (GAT14, design only). They are in [three frameworks to gather](frameworks-to-gather-2026-12-06.md#realism-for-the-over-the-horizon-radar-gat12-to-gat14), slices 35 and 36 of its build order.

## Still open

Nothing. **Both questions were answered by the owner on 4 Dec 2026:**

| | Question | The options, as put | The agent's lean | The answer |
| --- | --- | --- | --- | --- |
| 1 | Is its sound made from your own recording? | Yes, the recording itself · A made sound with its 12 sweeps a second · No sound, only the noise figure | **A made sound, modelled on it**: it can loop cleanly, be as faint or strong as the path is, and is ours without question | **A made sound, modelled on it**: "The former". Built with slice 3 |
| 2 | What powers the sites? | Their own kit, always, as relay masts have · Chemfuel brought by caravan · Their own kit, or better with fuel | **Their own kit**: a simplification said plainly. A caravan for fuel every few days would make a chore of it | **None of these: our own radioisotope generators.** "Perhaps we can use our RTG design? It might need a few, but yeah. Or alternatively (or even as well), we can design a remote power solution and transmission towers." Built so; the power lines are [a record of their own](remote-power.md) |

## Links with other records

- **[Mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X39: weighed with HF among a device's ways home.
- **[A living region](../world/living-region.md)** says that traffic must pass within a few tiles of you to be seen, since radars reach no farther. **This radar changes that**: it would see flights 17 to 100 tiles away and none of the near ones. So a flight of that record (LR6 to LR9) should also be drawn for a radar's quarter, or the greatest radar there is will show an empty sky. Missiles between enemies (LR11) are mostly too small, except while their engine burns: a rising ballistic missile is about 10 m² for some 40 seconds [N].
- **[The radio station](../radio/radio-broadcast-station.md)**: broadcast bands are not in our HF tables, so nothing here spoils it. If it ever sends on HF, its listeners hear this radar.
- **[Radar and air defence](../signals-and-defence/radar-and-air-defence.md)**: RD32 is this record. Its rule of drop and air raids only, its 30 km to a tile, and its one hold for a raid all stand. The four hours stand for every other radar.
- **[Electronic warfare](../signals-and-defence/electronic-warfare.md)**: a sender this strong can be found by anybody. Enemies who hunt radars (RD17, behind its own setting, off) would find this one first. Nothing is added for it here.

## Limits and unknowns

- **Every cost, the 13 dB, the noise figures and the wear steps are the agent's**, and stand for revising in play.
- **Not found at any source:** how large ships' echoes are at HF, whether land vehicles can ever be seen, and the electricity of a whole system.
- **No aurora, no drifting patches, no second bounce, no targets in two places at once.** All are real and left out.
- **Clutter is not worked out.** What must move to be seen, and how fast, is a rule for each kind of target [A].
- **The path of a raid is a straight line at one speed**, from the faction's nearest town, as our other radars take it [C].
- **Real pods in the game fly far faster than 45 km an hour.** They go half round the planet in about 5 hours [C], so they cross the whole quarter in well under one; the raid's slow approach is a convention the radar warnings already use.
- **Whether a day's grace is too much** can only be found in play. The figure is one number in a Def.

## Who chose what

- **[O]** Both halves away, by caravan; the relay setting covering them; the three ways home; a day's warning; all four jobs, one at a time; the switch; people or nobody; wear that makes noise; the noise setting that starts on; radioisotope generators for its electricity; a made sound modelled on the recording.
- **[A]** The quarter and its width; stages and costs; the sum's losses and threshold; the grid; every noise and wear figure; keepers by way of outposts and halted caravans; foundations left after a loss; which boats are seen; the order; the two questions and their leans; everything in [what differs](#what-differs-from-the-rows-and-why), the watts and the room for generators among them; and of [slice 3](#slice-3-as-built) every figure, the letters' words, and that the setting takes the switch away; and of [slice 4](#slice-4-as-built) the rule of the sky in the middle, the 12 hours, the 24 places, the 3 dB, and the hours after which it goes back to the air.

## Sources

| Mark | What | How it was read |
| --- | --- | --- |
| [H] | J. M. Headrick, "HF Over-the-Horizon Radar", chapter 24 of M. Skolnik's *Radar Handbook*, 2nd ed., 1990 | Most of the chapter, from a copy on another site |
| [LP] | G. Lewis and T. Postol, [*Science & Global Security* 3, 1992](https://scienceandglobalsecurity.org/archive/sgs03lewis.pdf) | Appendix B and the notes |
| [EA] | Engineers Australia, [the Jindalee heritage nomination, 2016](https://portal.engineersaustralia.org.au/system/files/engineering-heritage-australia/nomination-title/Jindalee.Nomination.V14.June%202016.pdf) | In part |
| [N] | NATO, [RTO-MP-SET-125, paper 16](https://publications.sto.nato.int/publications/STO%20Meeting%20Proceedings/RTO-MP-SET-125/MP-SET-125-16.pdf) | Read |
| [T] | J. Thomason, US Naval Research Laboratory, [2003](https://www.sigidwiki.com/images/e/ea/Thomason_re_OTHR_0903.pdf) | Read |
| [FR] | US Federal Register, [17 Feb 1998, the Puerto Rico radar](https://www.govinfo.gov/content/pkg/FR-1998-02-17/html/98-3903.htm) | As a summary |
| [FAS] | Federation of American Scientists, pages on the AN/TPS-71 and AN/FPS-118 | In part |
| [HAER] | Historic American Engineering Record ME-98, the Maine radar | In part |
| [BoM] | Australian Bureau of Meteorology, [space weather for Defence](https://www.sws.bom.gov.au/Category/Educational/Pamphlets/Overview%20of%20space%20weather%20and%20potential%20impacts%20and%20mitigation%20for%20Defence.pdf) | The passages on HF radar |
| [RS] | Rohde & Schwarz, slides on over-the-horizon radar, 2023. A maker's own material | Mostly |
| [BR] | The waves' echo: strongest from waves half the radar's wavelength long, shifted by √(g/πλ) Hz. [Coastal Wiki on ground-based radar](https://www.marinespecies.org/introduced/wiki/Use_of_ground_based_radar_in_hydrography) | The formula as a search summary; the 4 m/s at 15 MHz is our own sum |
| [FM] | The Australian radar's frequency management: Earl and Ward, [*Radio Science* 22, 1987](https://zendy.io/title/10.1029/rs022i002p00275), and an Australian defence report on clear channels at Alice Springs, [ADA419439](https://apps.dtic.mil/sti/pdfs/ADA419439.pdf) | As a search summary; the report itself refused to open |
| [RB] | Wikipedia, [Rusty bolt effect](https://en.wikipedia.org/wiki/Rusty_bolt_effect) | As a search summary |
| [W] | Wikipedia on the Duga radar, on JORN and on over-the-horizon radar | In part |
| [ARRL] | ARRL, ["Surfin': Remembering the Woodpecker"](https://www.arrl.org/news/surfin-remembering-the-woodpecker) | As a search summary |
| [MH] | [Miami Herald, 7 July 1982](https://www.qsl.net/n1irz/woodpeck.html) | As a search summary |

**Could not be opened** (refused): G. Sales's 1992 report for the US Air Force, the Australian defence science page on Jindalee, and a 2017 paper on its history. **Each figure marked as a summary is read at its source before the row that uses it is built.**

**The sums** were run on the shipped tables (`mods/PhobosRadioFramework/Common/Data/HF/hf-propagation.bin`), taking a path as open when it is on at least half the days. They become the tests of OH1.

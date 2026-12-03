# The hydrogen line: radio astronomy in D'thorga Radio Framework (3 Dec 2026)

**Status (3 Dec 2026):** design only, for the owner to steer; each slice waits for the owner's word. Nothing here is tested in game.

**Where it came from:** the owner's own interest, recorded since the first radio design ("Radio astronomy", its Phase 4), then as RN41 of [life on the air](radio-life-on-the-air.md), RV20 of
[radio visuals](radio-visuals.md) and DL37 of [data over the radio](radio-data-links.md). The agent offered it as new ground on 3 Dec 2026; the owner: "Do the design records for other new ground you
suggested too!" **This record takes those three rows' place.** RN41 waited "with microwave"; microwave dishes are in the mod now.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]** read in our code; **[S]** a source read for this record;
**[S, summary]** read only as a search summary; **[C]** general knowledge, unsourced.

## Read this first

- **Hydrogen, everywhere in the galaxy, whispers on 1,420.4 MHz.** A wooden horn lined with foil can hear it.
- **It is spectroscopy of the sky**: where the line sits says how fast the gas is moving, and so which arm of the galaxy it is in.
- **The sky turns, and the picture fills in by itself**, a strip a night. Slow on purpose.
- **Your own colony is the enemy.** The noise of your machines, which the radio already works out, decides how long each strip takes. Quiet becomes something worth having.
- **Every world has its own galaxy**, made from the world's seed. Nobody has mapped yours.
- **No danger in it**, and almost no cost to run: one sum an hour.

## The real thing

| Fact | Figure | Source |
| --- | --- | --- |
| The line | 1,420.4058 MHz, about 21 cm | Condon and Ransom, "Essential Radio Astronomy", chapter 7 [S] |
| First heard | 1951, by Ewen and Purcell at Harvard, with a horn out of a window | Wikipedia [S]; the Harvard poster below shows the horn |
| Confirmed within months **from Sydney** | Christiansen and Hindman, at CSIRO's Potts Hill field station, who then surveyed the southern Milky Way and found signs of its spiral arms | Wikipedia [S]; Wendt and others [S, summary] |
| What it costs today | A horn 75 by 59 cm, about 20 dB of gain, a software radio, under 300 dollars, six weeks from cutting wood to the galaxy's rotation curve, by undergraduates | Patel and others, Harvard-Smithsonian Center for Astrophysics [S] |
| How long a look takes | Half a minute to a couple of minutes towards the galaxy's plane | The same and others [S, summary] |
| What the shift means | Speed along the line of sight ≈ speed of light × (rest frequency − heard) ÷ rest frequency | "Essential Radio Astronomy", chapter 7 [S] |
| What the speeds showed | Galaxies' rotation curves stay flat far out: some of the first evidence that **most of a galaxy is matter nobody can see** | The same [S] |
| Who may transmit there | Nobody: "all emissions are prohibited" from 1,400 to 1,427 MHz, by the ITU Radio Regulations, footnote 5.340 | ITU, as reproduced by several regulators [S, summary] |
| Keeping quiet, in earnest | Around the Murchison observatory in Western Australia, radio astronomy comes first within 70 km | WA Government; ACMA RALI MS32 [S, summary] |

## The sum that makes it play (HL1)

One equation, the radiometer equation, which [data over the radio](radio-data-links.md) already cites (its S25):

```text
smallest thing heard = system noise / square root (width x time)
```

- **Half the noise, a quarter of the time.** Twice as noisy, four times as long. The player feels it without seeing it.
- **System noise is the receiver's own, the ground's and sky's, and the colony's**: the last is our noise floor at the telescope's spot, which every machine, jammer and solar inverter
  already adds to [code]. A preamplifier helps only against the first.
- **An example** [worked out here]: a system noise of 150 K, looking 10 kHz wide (about 2 km/s of speed) for a minute, hears down to about 0.2 K. With colony noise as strong as the warm
  ground it is about 440 K, and the same strip takes **nearly nine times as long**.

**Machine noise at 1,420 MHz is not worked out today**: the microwave bands count none yet [code]. How much of a machine's noise reaches so high is a figure to source or author, per kind of noise (a
motor's sparks reach high, a transformer's hum does not [C]).

## The rows

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| HL2 | **The horn** | A plywood horn lined with foil on a stand in the open, joined by coax to a radio desk or a terminal. Cheap, and the first one any colony can build | **Lets** a poor colony do real science. **Changes** what a quiet corner of the map is for. **Noticed by** whoever stands beside it at night | One building; a receiver unit behind it, as the dishes have | None |
| HL3 | **The dish** | The same on a 3-metre dish: a finer beam, so a sharper map, and faint things | **Lets** the arms be told apart. **Noticed by** raiders, as any dish | Building, upgrades (cooled preamplifier, RU11 of the [upgrades review](radio-upgrades-review.md)) | None |
| HL4 | **The strip** | It points at a height and stays there; the turning sky draws one strip a day. The player picks the height, or "next empty strip" | **Lets** the night work for you. **Changes** nothing by day | One sum an hour a telescope; a strip is 180 small numbers | None |
| HL5 | **The map of the sky** | The strips, side by side, fill a picture of the galaxy from its own hydrogen, in false colour. Noisy nights leave a grainy strip to do again; a generator started at three in the morning leaves a scar | **Lets** something beautiful grow for a year. **Noticed by** the whole colony, once it hangs on the wall | A picture of 180 by 60, redrawn when a strip is finished | None |
| HL6 | **The line itself** | The desk shows the spectrum live: a flat grass, then a bump, then two or three bumps as the arms go by, each at its own speed | **Lets** the player watch a galaxy turn. **Noticed by** the operator, who may stay up | Drawn only while open | None |
| HL7 | **The galaxy is this world's own** | From the world's seed: how many arms, how tightly wound, where we sit in it, how fast it turns. The same for the whole save, different in the next | **Lets** it be a discovery, not a picture from a book | Made once, never saved: the seed makes it again | None |
| HL8 | **Findings** | Firsts with a name and a date: the first arm; the rotation curve; "there is more here than we can see"; a cloud nobody has listed, **which the finder names** | **Lets** a colonist leave a name in the sky. **Noticed by** the history, the news, the art they make later | Letters and a small list, saved | None |
| HL9 | **Research** | A finished strip gives a little progress to an Intellectual project [A], more for a better one; the three great findings give more. A trickle, not a mine | **Changes** a hobby into something the colony allows. **Noticed by** the research tab | The game's own research call | None |
| HL10 | **Those who love it** | Stargazing that works in cloud: recreation at the desk; a school lesson; a person with a passion for it goes by themself on a quiet night. The game has a telescope for the eye already [Defs]; this is its sister | **Lets** solitary, gentle people have their thing. **Noticed by** mood and memories | A joy giver with the same limits as the game's telescope | None |
| HL11 | **Quiet hours** | One switch, with hours: chosen noisy machines stop while a strip is being taken, and the desk names **the three worst offenders** | **Lets** quiet be made, not just wished for. **Stops** nothing unless set. **Changes** the rhythm of nights: the works sleep, the listeners wake. **Noticed by** the grid, the noisy | Rides on power switches; looked at on the hour | **Low**: a machine off when wanted. Only machines the player ticked, and never life support, freezers' coolers or medical equipment [A] |
| HL12 | **A quiet place** | A telescope on another tile, an island or an asteroid, where there is no colony: the strips come home over a [data link](radio-data-links.md) or by caravan. No atmosphere, no neighbours, the best sky there is | **Lets** an outpost exist for a lovely reason. **Noticed by** its crew, the link | As any station elsewhere | None beyond the outpost's own |
| HL13 | **Two ears are sharper** | A friendly town's telescope and yours, joined for one project: a map neither could make. This was DL75 of joint research, recorded only | **Lets** friendship be astronomy. **Noticed by** the town, its scientist | The [joint research](radio-data-links.md#group-i-joint-research-with-friendly-towns) that exists | None |
| HL14 | **The Sun's voice** | By day the same horn hears the Sun; a burst comes before some solar flares, so a telescope listening by day gives **an hour or two's warning** [A] | **Lets** the listeners save the freezer. **Noticed by** the space-weather bulletin, which neighbours give today | Rides on the radio's existing hold of a coming flare | None |
| HL15 | **The thing that was not hydrogen** | Once in a long while, a narrow line where nothing natural is narrow, on a band where everyone is forbidden to send. It comes round with the stars, or it does not | **Lets** a mystery begin: a strange signal of a new kind ([RN43](radio-life-on-the-air.md) has four). Three more nights tell which: a dead ship's beacon, a satellite of someone's, your own microwave oven, or **nobody ever knows** | **Noticed by** everyone who hears of it. Writing, in XML, and a world-map site for the ship | Low: a site to visit or not |

**HL15 in the owner's spirit:** one of the answers really should be the microwave oven. It happened at Parkes [C, to source before it is told as fact].

## How it looks

- **The map** is the thing: deep blue to gold, the player's own galaxy growing strip by strip, north at the top. Hung as a picture, its strips as they stood that day.
- **The spectrum** shares the look the station's waterfall has now ([radio visuals](radio-visuals.md)).
- **Plain, Operator and Engineer** as everywhere in the radio: "a quiet night, a good strip"; or the noise, the width, the time and the smallest thing heard.

## The four questions, for the whole

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Map a galaxy nobody has seen, from a paddock |
| **What it stops them doing** | Nothing |
| **How it changes the way they play** | Radio noise gets a meaning beyond calls; quiet ground and quiet hours are worth something |
| **Who else notices** | Dreamers, children, researchers; a friendly town's scientist; whoever sees the picture on the wall |

## Risk and settings

**None** but HL11's, which the player sets and ticks by hand. One switch for the rare signal (HL15), on, as the radio's other strange signals have theirs.

## Cost to run

The radio's first rule is performance, so this is stated before anything else; nothing is measured.

| Work | How often | Cost |
| --- | --- | --- |
| A strip's next part | Once a game hour for each telescope listening | The noise already worked out for that spot, one square root, a few numbers of the galaxy |
| The galaxy at a point | When a strip passes it | A dozen sums |
| The picture | When a strip is finished, or the page is opened | 10,800 pixels, once |
| The live spectrum | Only while open | One line of a few hundred points |
| **With no telescope built** | **Never** | **None** |

**Saved:** about 11 kB for a whole map of the sky, the findings, and each telescope's height and strip. **Removal** takes them with the mod; the research given stays.

## An order of slices (agent's default)

| Slice | Rows | Why |
| --- | --- | --- |
| **1. The horn** | HL1, HL2, HL4 to HL7, HL10 | A horn, a sky and a picture: the whole idea, small |
| **2. Findings** | HL8, HL9, HL11 | It matters to the colony, and quiet can be arranged |
| **3. Further out** | HL3, HL12, HL14 | The dish, the quiet place, the Sun |
| **4. Company** | HL13, HL15 | The town's ear, and the thing that was not hydrogen |

**Other sessions are working in the radio** (antennas and their drawing, the orbit gear, joint research). Slice 1 touches one new building, its rule and its page, so it can be made beside
them; claims are taken first all the same.

**Pictures:** the horn and, later, the dish: in the world, so bought. The map of the sky is drawn by the game itself, from the galaxy's own numbers: no art at all.

## Cards for the owner

Answered by card on 3 Dec 2026. The agent's lean is first in each row.

| # | Question | Options | Answer |
| --- | --- | --- | --- |
| 1 | Whose sky is it? | **This world's own galaxy, from its seed** · The real Milky Way, seen from elsewhere in it · A choice when a world begins | **This world's own** (the lean) |
| 2 | Does it give research? | **A trickle, and more for the great findings** · None: wonder and recreation only · A real source, as a research bench | **A trickle** (the lean) |

## Limits and unknowns

- **The game's lore puts the rim in our own galaxy** [C]. A galaxy from the world's seed is then "this world's view of it", its numbers our own: a liberty, and the point of card 1.
- **How far machines' noise reaches up the spectrum** is not sourced.
- **Rain and cloud hardly matter at 21 cm** [C], which is a pleasure: the one astronomy that works in the fog.
- **The turning sky** is taken as one turn a game day, at every latitude alike: the poles are not special [A].
- **Wendt and others' history of Potts Hill** was read only as a summary; the paper is listed below for the reader.

## Sources

- **James Condon and Scott Ransom** (NRAO), "Essential Radio Astronomy", [chapter 7](https://www.cv.nrao.edu/~sransom/web/Ch7.html): the line, its shift, rotation curves; [chapter 3](https://www.cv.nrao.edu/~sransom/web/Ch3.html): the radiometer equation.
- **N. A. Patel, R. N. Patel, R. S. Kimberk and others** (Harvard-Smithsonian Center for Astrophysics; MIT), ["A low-cost 21 cm horn-antenna radio telescope for education and outreach"](https://lweb.cfa.harvard.edu/%7Enpatel/hornAntennaAASposterPDF2.pdf), poster.
- **Arul Pandian B and others**, ["Galaxy rotation curve measurements with low cost 21 cm radio telescope"](https://arxiv.org/abs/2202.11039), 22 Feb 2022: a 70 by 60 cm horn, ten seconds a position.
- **Wikipedia**, ["Hydrogen line"](https://en.wikipedia.org/wiki/Hydrogen_line): its discovery and first confirmations (secondary).
- **Harry Wendt, Wayne Orchiston and Bruce Slee**, on the Christiansen and Hindman survey, Journal of Astronomical History and Heritage 11(3), 2008 [S, summary; title to be confirmed when read].
- **NASA**, [Radio JOVE](https://radiojove.gsfc.nasa.gov/): amateurs hearing the Sun, Jupiter and the galaxy, on far lower frequencies than ours.
- **Western Australian Government**, [radio quiet zone](https://www.jtsi.wa.gov.au/what-we-do/science-and-innovation/radio-astronomy/radio-quiet-in-the-mid-west/radio-quiet-zone); **ACMA**, RALI MS32 [both S, summary].

# Contests and DX expeditions (1 Dec 2026)

**Status (1 Dec 2026):** DX expeditions built (Radio 0.118.0) and contests built (Radio 0.119.0); neither yet tested in game.

The owner asked how to proceed, other than testing, and picked by card "Contests and DX expeditions" (1 Dec 2026), with four more
cards the same day. They build on [rare stations and listener cards](radio-qsl-in-play.md#4-rare-stations-and-listener-cards), the
[QSL bureau and awards](radio-qsl-in-play.md) and [the beacon chain](radio-hf-upgrades.md#beacons-round-the-world-radio-01120-30-nov-2026-o).
Every figure here is the agent's, authored [A], for the owner to revise, unless marked [O]. Not yet tested in game.

## Read this first

- **Two releases**: DX expeditions first (Radio 0.118.0), then contests.
- **Expeditions are announced, multi-day and worked through a pile-up**; rare stations stay as the small, sudden kind.
- **A contest can be entered (a colonist operates) or left alone (busy bands)**, chosen per contest.
- **Contest crowding raises HF's noise while it runs, with a setting to turn it off**; both events' rates are settings.

## The owner's answers (1 Dec 2026) [O]

| Card | Answer |
| --- | --- |
| Expeditions beside rare stations | A bigger, announced kind: a letter days ahead, on the air for days on every band, a pile-up, the card later through the bureau |
| How the colony takes part in contests | Both, chosen per contest |
| Contest noise | On, with a setting |
| How often | Settings, with the agent's defaults (a contest a season, an expedition a year) |

## DX expeditions (Radio 0.118.0)

Real basis, for the feel only: a DX expedition takes a team and its radios to a place with few or no radio amateurs, announces its
dates and callsign ahead, and works as many stations as it can for days on every band, through pile-ups of callers; its cards come
later through its QSL manager. Named, not read.

| Piece | As designed [A] |
| --- | --- |
| How often | A setting, **DX expeditions a year**: none, 1 (default), 2 or 4 (presets); a year is 60 days |
| The letter | Days ahead (3 to 5): where (the area's name), its callsign, when and for how long, and that HF stations can call it |
| Where | A land tile on the surface at least 34 tiles from home and 10 from any town: somewhere nobody keeps a radio |
| On the air | 3 to 7 days, on every HF band, as `PhobosRadio_Expedition`: 500 W into an upright antenna at 3 dBi on 10 m (authored; expeditions run amplifiers and verticals by the sea) |
| Calling it | Right-click an HF station with a colonist: **Call the expedition**, refused with a reason (not on the air yet, already worked, no power, no seat). The colonist sits up to four hours, trying every half hour |
| The pile-up | A try gets through when the link has 6 dB to spare over the callers and a roll comes up: 8% plus 2% for each level of Social, at most 40%. Four hours at Social 10 get through nine times in ten; at Social 0, about half the time. Each try teaches a little Social |
| Worked | An expedition card, kept for the bureau as every card; **the award "Worked a DX expedition"**; the operator's mood lifts (+6 for three days, a memory) |
| Off the air | A message when it starts and when it ends; the logbook notes both |

**The four questions** [A]:

| Question | Answer |
| --- | --- |
| What it lets the player do | Plan for a far, rare contact days ahead: the band, the antenna, the hour, the operator |
| What it stops them doing | Nothing; a colonist sitting the pile-up is away from other work for up to four hours |
| How it changes play | An expedition is an event to prepare for: the beacons and the forecast say when the band is right |
| What outside notices | The letter, the logbook, the operator's mood and Social skill, the QSL wall and album, the award's certificate |

**Risk**: none to the player's things or people. No setting beyond its rate (agent's grade, for the owner).

**Cost** [A]: once a game hour, one roll while no expedition is planned; while a colonist sits the pile-up, one link to the expedition
every half hour through the station's antennas. Nothing per tick.

## Contests (Radio 0.119.0)

| Piece | As designed [A] |
| --- | --- |
| How often | A setting, **Contest weekends a year**: none, 2, 4 (default) or 8 |
| The contests | `ContestDef`s, agent-authored for the owner's review: the **Rim DX Contest** (two days; 160, 80, 40, 20, 15 and 10 m, no WARC bands, as real contests), the **Long Night Sprint** (a day; 160, 80 and 40 m) |
| The letter | A few days ahead, naming the contest and how scoring works: each contact a point, each new area worked multiplies |
| Entering | Per contest [O]: right-click an HF station with a colonist, **Work the contest**, while it runs; they sit up to four hours. Each half hour four towns with radio are weighed in turn by the real link budget on the contest's bands, each worked once; while any of its bands is open, other contest stations too: 0 to 2 plus a quarter of the operator's Social. Each half hour teaches a little Social; any contacts lift the operator's mood (+3 for two days) |
| Score and placing | Contacts times named places worked (`ContestRule`); placed against the contest's field (200 or 120 entrants) round its middle score (60 or 30), the share ahead falling as 1 / (1 + (score / middle)^1.5). A letter with the result, and a framed certificate through the bureau |
| Busy bands | While a contest runs, HF's noise on its bands rises 3 dB (authored; the whole floor raised, a simplification) [O: on, with a setting **Contests crowd the HF bands**, default on; the letter warns] |
| Left alone | The busy bands only, and twice the usual look for listener cards each hour |

**The four questions** [A]:

| Question | Answer |
| --- | --- |
| What it lets the player do | Enter a planet-wide contest, with a score, a placing and a certificate to show for it |
| What it stops them doing | A colonist at the desk is away from other work; far calls on the contest's bands are a little harder while it runs |
| How it changes play | A contest weekend is planned for: who operates, which band at which hour; a colony with good antennas places higher |
| What outside notices | The letters, the logbook, the QSL wall's certificate, the operators' mood and Social skill, the listener cards |

**Risk**: low: the crowding makes HF calls on its bands a little harder for a day or two, announced ahead, and has its setting
(on, the owner's card).

**Cost** [A]: once a game hour, one roll while none is planned; while a colonist works it, four links every half hour. The crowding
is one lookup added to HF's noise. Nothing per tick.

## Sources

- Our records: [rare stations and listener cards](radio-qsl-in-play.md), [the beacon chain](radio-hf-upgrades.md), [HF](radio-hf.md).
- Named, not read: how DX expeditions and contests run (the ARRL's and the RSGB's pages on them).

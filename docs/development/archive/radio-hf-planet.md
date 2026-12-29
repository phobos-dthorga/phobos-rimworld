# HF across the planet, on the best antenna (2 Dec 2026)

**Status (2 Dec 2026):** built: the main plan in Radio Framework 0.136.3 and 0.137.0, the four extras (HP1 to HP4) in 0.138.0. Nothing is tested in game.

The owner, 2 Dec 2026: **"It looks as if HF is rarely used right now in the game? I want other factions to be contactable via HF and the
like ^ ^ Also, it appears right now that the closest antenna to the base station is only taken into account? We need to change that while
still baring performance in mind."** [O].

Every figure is the agent's, authored [A], unless marked [O] or sourced. The radio's rules apply (`src/PhobosRadio/AGENTS.md`):
performance first, and one link budget decides every contact.

## Read this first

- **Every faction with radio can be called over HF, anywhere on the planet** [O], when a band is open to them. Before, nothing looked past
  100 tiles (3,000 km), and in the owner's game only 30 of 473 settlements are that near.
- **Each call uses the best of all your antennas.** A search used to stop at the first one that reached at all, tallest first.
- **The Yagi's beam never turned.** It pointed north from the day it was added. It turns now, and it turns for a call before the call opens.
- **The call menu says how a call would go, or why it cannot**: the band, the antenna and the line; or what is missing, or when a band opens.
- **Morse carries a whole call** where speech is too weak: it needs a Morse key at an HF station and a colonist with a callsign.
- **Each faction's oldest town is its main station**, with a stronger transmitter and a bigger HF antenna.

## The owner's cards (2 Dec 2026)

| Card | Options offered | Chosen |
| --- | --- | --- |
| Go-ahead | **Record, then build all** (lean: the record with its cost first, then every part, for one install and one test list); rotator fix only for now; record only | **Record, then build all** |
| Far factions, beyond 100 tiles | **Talk far, neighbours near** (lean: calls, requests, check-ins, gossip, the trade net, friends, pictures and cards planet-wide; neighbours' requests, raid warnings and ambushes within 100 tiles); **everything planet-wide** ("Far factions also send warnings and ask for help. More radio traffic, and some of it about places you cannot get to in time."); calls and requests only | **Everything planet-wide** |
| Weak signals | **Morse and digital** (lean: Morse is about 14 dB better than voice and carries a whole call, slower, by a practised operator; digital is about 31 dB better and keeps to short requests); one strong station each (a main town with a bigger transmitter and antenna); both; leave it to the bands | **Both** |
| Extras, built after | **One call per antenna**; **scheduled calls**; **far factions call you**; **call hostile factions** | **All four** |

## What was wrong (read from the owner's autosave and the code)

| Finding | What it did |
| --- | --- |
| The Yagi's Def never ticked (its base says `tickerType` Never) | The rotator's code never ran: the beam stayed at 0°. Off to the side or behind, it is about 20 dB weaker, a hundred times less power |
| `factionSearchTiles` is 100 | No search looked further, on any band. 443 of 473 settlements were never considered |
| A search took the first antenna that reached | The tallest first, so a better antenna further along the list never got its turn |
| The station named one antenna | The strongest for hand-helds on the map, which reads as "only this one counts" |
| An amplifier claimed an output whatever the cable did | One on a longer loop of coax is in no antenna's cable and amplifies nothing |

**What HF would reach**, as estimated outside the game from the radio's own tables, 100 W by voice with the beam on target:

| Faction's nearest town | Distance | By voice |
| --- | --- | --- |
| Ryūmon | 477 km | Good |
| 688th | 2,002 km | Good most of the day |
| Hinistia | 2,675 km | Good most of the day |
| Moinmoil | 4,486 km | Rarely |
| Fallen Empire | 6,627 km | Good while the sun is active |
| Mil'Tannek | 7,789 km | Almost never |

The last rows are what Morse and the main stations are for. Two factions there are tribes and keep no radio.

## How a call finds its way

```mermaid
flowchart TD
    A["Who reaches this faction?"] --> B["Near home: VHF, UHF and relays<br/>within 100 tiles, from every antenna at once"]
    B -- "a clean line" --> Z["That line carries it"]
    B -- "no line, or not a clean one" --> C["HF, straight, over the whole planet:<br/>the best town and antenna"]
    C --> D{"Better than near?"}
    D -- "the better one" --> Z
    D -- "neither: a call from the menu only" --> E["Morse<br/>a key, and a caller with a callsign"]
    E -- "no" --> F["Weak-signal digital<br/>requests only"]
    F -- "no" --> G["A bounce off an object in orbit"]
    G -- "no" --> H["Greyed in the menu, with the reason"]
```

- **An ally comes first** whenever any faction will do, near or far.
- **A near, clean line is kept** [A] even when a far one is stronger: nothing sounds better than clean, and help from near comes sooner.
- **Signals are never added together.** Each call goes through the one antenna that serves it best, as before.
- **Relays carry only the near search.** They are VHF and UHF repeaters
  ([how relays work](../radio/radio-advice-and-relays.md#relays)); this needs nothing new of them, except that their search now starts from
  every antenna at once.

## The beam

- **For a call the colony makes or answers, the beam counts as turned to the other side** [A]: the operator swings it round. That includes
  calls that come in by themselves, a simplification.
- **Before a call opens, the beam really turns**, at its own pace: half a turn takes about 1,800 ticks (30 seconds at normal speed). The
  colonist waits, with a message saying so, and the call opens once the beam is within 15°. It then stays there for a game hour.
- **After that, the rotator's button rules again** (latest call, weakest call, or sweep).
- **Contacts nobody turns it for still depend on where it points**: convoys calling home, contests, the beacon chain.

## Morse and main stations

- **Morse** needs 3 dB in a 500 Hz filter where speech needs 10 dB in 2,400 Hz: about 14 dB less signal. A whole call goes through: the
  trader, military aid, the check-in. It takes **half a game hour to key** before the other side has answered [A]. It goes straight, never
  through a relay. Talk with friends, lessons and advice stay voice. A convoy's HF set with a key can do it too, without the wait.
- **A callsign is 12 hours on the air**, the rule colonists already earn one by.
- **A main station is the faction's oldest town still standing** [A]. If it falls, the next oldest takes over.

| Kit | Every town | The main station |
| --- | --- | --- |
| Industrial | 50 W, 3 dBi, 20 m up | 400 W, 8 dBi on 20 to 10 m, 3 dBi on 80 to 30 m, 30 m up |
| Spacer and beyond | 100 W, 6 dBi, 30 m up | 1,000 W, 9 dBi on 20 to 10 m, 3 dBi on 80 to 30 m, 40 m up |
| The Empire | 250 W, 6 dBi, 40 m up | 1,500 W, 10 dBi on 20 to 10 m, 4 dBi on 80 to 30 m, 45 m up |

The figures stand for an antenna that hears every way alike [A]: they turn it to whoever calls. A modder's kit takes a `mainRadio` too.

## What goes planet-wide, and what does not

- **Planet-wide by itself**, as it all asks the same search: calls, requests, check-ins, the gossip hour, the trade net, roll call with
  allies, radio friends, pictures, neighbours' requests, allies' raid warnings, another faction's doctor or mechanic, the logbook's list and
  the world map's arcs.
- **Planet-wide, changed on its own**: the beacon monitor's list of who is heard now, and listener's cards (which also used one antenna).
- **Still within 100 tiles** [A], for the owner to revise:
  - **Hostile listeners who ambush a trader you asked for.** They must be able to get to the road. Planet-wide, some town would almost
    always have heard.
  - **A prisoner's call to their people**, who then come as a raid: it goes out through your repeater to their three nearest towns.

## Cost

Stated before building, as the radio's rules ask. The look-ups were timed outside the game (2 Dec 2026, the owner's PC, a best case); **what
it takes in the game is still to be measured** with `scripts/perf.py`, when the owner says go.

| Work | How often | Cost |
| --- | --- | --- |
| One sky path on one band | Once a game hour a pair of tiles, then kept | About 1 µs |
| One faction of 50 towns, over 9 bands, every antenna | One faction every 200 ticks for each home with a station | About 0.5 ms with nothing kept; the near search as before |
| Every faction at once (the logbook, the trade net, the news) | As before, every hour | Reads the kept answers. Before, it worked them all out in one tick |
| The call menu's "opens in about…" | Once a game hour a faction out of reach, only when a menu opens | At most 4 towns x 3 antennas x 12 hours ahead: a few ms |
| The rotator | Every 250 ticks a Yagi | A few sums |

What keeps it cheap:

1. **The path first, antennas after.** What the sky does between two tiles is the same for every antenna, so it is looked up once and kept.
2. **A bound before a full sum** (`HfSearchRule`). For each town, the most that any antenna could have to spare is worked out from the kept
   path. Full sums run only from the highest bound down, until no bound left can beat the best found. The answer is the same as weighing
   everything; a test checks that on made-up planets.
3. **One faction at a time**, so nothing is worked out for the whole planet in one tick.
4. **The ground between two tiles is not walked past the horizon**, where it changes nothing, and the colony's noise at an antenna is kept
   until the noise changes. Both save work that was already being done.

**Nothing is saved** save the beam's own call (a bearing and a time).

## The four questions

- **What it lets the player do**: call, befriend and trade with factions across the planet; choose antennas, bands and power for the
  distances they want; find a use for a Morse key and a practised operator.
- **What it stops**: nothing that worked. A home with no HF station hears exactly what it did.
- **How it changes play**: more radio traffic, and some of it about places too far to help [O]. A trader asked for from afar takes the
  game's usual two days.
- **What outside notices**: other factions' goodwill, through more calls; a beam antenna turning on the map; nothing else.

**Risk: low.** No colony or save is put at risk, so there is no setting. The rules Def holds the reach (`hfSearchTiles`, 0 for the planet).

## The extras (chosen, built after)

Each as it was designed, then as it was built. Figures are the agent's [A].

### HP1. One call per antenna

- An antenna carries one transmission at a time: while a call, a contest, a broadcast or a picture is on one, the next call uses the
  next-best free antenna, and the menu says which is busy.
- **Lets**: a second antenna be worth having for more than its bands. **Stops**: two far calls at once on one antenna. **Changes**: antenna
  farms earn their place. **Outside**: nothing. **Risk: low.**
- Hand-helds and the colony's own VHF net are left alone: that is what a repeater's channels already count.
- **Cost**: one look in a short list when a call is looked for.
- **As built (0.138.0)**: calls to other factions, neighbours' calls accepted, contests and expeditions hold their HF antenna while they
  last. A call whose best antenna is taken goes through the best free one; with none, the menu names the antenna and who is on it. News,
  the trade net, pictures and a doctor's advice do not hold one [A], as nobody sits at them for long. Nothing is saved: a contest holds its
  antenna again at its next half hour. A second search runs only for a call whose antenna is taken, kept 250 ticks.

### HP2. Scheduled calls

- Agree a time of day with a far faction, every few days. At the hour a colonist on radio watch makes the call by themselves if a band
  allows it. Kept skeds slowly build goodwill; several missed in a row end it.
- **Lets**: friendship with factions too far to visit. **Stops**: nothing. **Changes**: the choice of hour matters, as bands open and
  shut. **Outside**: goodwill, slowly. **Risk: low.**
- The band outlook built here already says which hours open.
- **Cost**: one look an hour over the agreed calls.
- **As built (0.138.0)**: agreed on a call, for every 3 days at that hour. Whoever is listening takes it, on watch or on a hand-held; the
  selective call wakes the one on call, as for any call. Kept, it earns up to 2 goodwill, to the check-in's cap of 75. A band shut at the
  hour is tried for 3 hours more, and is nobody's fault. Three in a row with nobody listening end it, at no cost in goodwill. Not by
  weak-signal digital, which carries no talk.

### HP3. Far factions call you

- Now and then a faction with an open band calls, and only a colonist listening hears it: news, an offer of a trade, or a request. Nobody
  listening means a missed call in the logbook.
- **Lets**: someone on radio watch matter on HF as they do on VHF. **Stops**: nothing. **Changes**: more events by radio, never more than
  one a day. **Outside**: the calling faction. **Risk: low.** A setting for how often, with off among its values.
- **Cost**: one roll an hour; a search only when it succeeds, from kept answers.
- **As built (0.138.0)**: a town past 100 tiles whose HF line is open now. News (four in ten) is the hour, season and temperature there and
  1 goodwill. A trader (three in ten) costs nothing and may be ambushed as any asked for by radio. Help (three in ten) is the neighbours'
  hour on the radio, under their own setting. The setting is **Far factions call you**: never, or about every 5, 10 or 20 days; 10 to begin
  with. **Risk: low.**

### HP4. Call hostile factions

- A hostile faction with radio can be called: to ask for a ceasefire (a price, and the negotiator's skill), to pay off a raid, or to taunt
  them.
- **Lets**: talk where the only answer was turrets. **Stops**: nothing. **Changes**: a ceasefire is a real choice, and may be broken.
  **Outside**: that faction's goodwill, and its raids: **a taunt can bring one sooner.**
- **Risk: high for the taunt, medium for the rest.** A setting each, the taunt's off by default [A]. A permanent enemy never agrees to
  anything.
- **Cost**: a search when the menu opens, as for any faction.
- **As built (0.138.0)**, from a station's desk or a hand-held at home, never from a convoy [A]:

| Choice | What it costs | What happens |
| --- | --- | --- |
| **Ask for peace** | 20 silver for each point of goodwill below 0 (2,000 at the worst, at least 500), paid only on yes | Their goodwill comes up to 0 and they are neutral, by the game's own rules; it can fall again. Asked once in 5 days. Never from a faction that is everyone's enemy for good |
| **Pay their raiders to leave** | 3 silver for each point of their strength (at least 200), paid only on yes | Those on the map walk out, and fight back if shot at. Every faction takes it, pirates too. Offered once in 6 hours |
| **Dare them to attack** (its own setting) | Nothing | A raid of theirs within 6 to 24 hours, as strong as any the colony would meet now. Asked twice. Once in 5 days. No peace until that raid has come: the game would give it to another faction |

- The chance of a yes is 25% and 35% more for each point of the caller's negotiation ability: 60% for an ordinary one, never under 5% or over
  95%. One call in four on a marginal line is misheard, at no cost. Silver goes as the game's trades do, from near a powered orbital beacon.
- **Settings**: **Call hostile factions**, on; **Dare hostile factions to attack**, off.
- **Not checked**: raiders in other mods' vehicles. They are told to leave as anyone is; whether they drive out waits for play.

## Tests

- **Outside the game**: `HfSearchRuleTests` (the bound holds, the search misses nothing), `test_ticking_comps_tick.py` (nothing of ours
  waits for a tick it never gets; it also found the shower trailer's water heater, D'thorga Framework 0.402.1).
- **In the game**: rows 990 to 999 and, now that the beam turns, 893 of the [in-game list](../in-game-test-pass.md).

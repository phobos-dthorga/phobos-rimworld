# Every radio counts: vehicles, aircraft and satellites (3 Dec 2026)

**Status (3 Dec 2026):** RV1 (every radio on the road, Radio Framework 0.138.1), RV2 (aircraft in flight, 0.139.0), RV3 (aircraft by satellite, 0.139.0), RV4 (far towns by satellite, 0.139.0), RV5 (a satellite's panel, 0.139.0) and RV6 (parked vehicles, 0.139.0) are built. Nothing is tested in game.

The owner, 2 Dec 2026, with two pictures (a satellite, and an A-10 in flight, neither with anything to do by radio): **"When it comes to
satellites, certain vehicles, aircraft, etc. it looks as if all the radio features we have so carefully designed are not enabled for them?
Like, at all, even? Especially so when it comes to HF, across the board, I have noticed."** [O].

Every figure is the agent's, authored [A], unless marked [O] or sourced. The radio's rules apply (`src/PhobosRadio/AGENTS.md`): performance
first, and one link budget decides every contact.

## Read this first

- **The owner was right, and part of it was a fault**: on the road only the remote control kit's radio counted. The **dual-band radio** and
  the **marine radio** did nothing there, nor did a repeater kit beside them. In the owner's save that was most of the fleet.
- **Aircraft in flight** had a working aviation radio and no use for it. They get everything a convoy has.
- **Satellites** carried convoys' calls home and nothing more that a player could see. They reach far towns, they carry aircraft, and their
  panel says who they serve.
- **A vehicle's HF or dual-band set** becomes a small radio station for whoever is aboard or beside it.

## The owner's cards (2 Dec 2026)

| Card | Options offered | Chosen |
| --- | --- | --- |
| Go-ahead | **Record, then build all** (lean: the fault first, then this record, then everything chosen, each as its own commit with its own test rows); bug fix only for now, the rest written down; bug fix, then aircraft first, then stop so the owner can try it | **Record, then build all** |
| In flight: what the crew can do by radio | **Everything a convoy can** (lean: every working radio aboard counts, a Radio button with the link sheet, its reach home, calls to other factions, a very long reach from height); reach home only; HF only | **Everything a convoy can** |
| Satellites (several allowed) | **Far towns by satellite** (VHF and UHF calls to any town a satellite can reach, anywhere, while it is overhead; linked satellites reach further); **aircraft by satellite** (through the geostationary one on military UHF, as real military aircraft do); **show who it serves** (the panel lists who it hears and the calls through it, with the Radio button and link sheet) | **All three** |
| On a map: who can use a vehicle's HF set, home included | **Aboard and beside it** (lean: riders, and a colonist standing at it, call other factions through its HF or dual-band radio, useful in a power cut); only people aboard; only away from home | **Aboard and beside it** |

## What was wrong (read from the owner's save and the code)

| Finding | What it did |
| --- | --- |
| `ConvoyEnd` asked only for the remote control kit | Vehicles whose only radio is the dual-band one read as having no radio on the road: the Bradley, the Abrams, both JLTVs, four Roadrunners and the drill rig. The survey truck's repeater kit passed on nothing |
| A vehicle's Comms system asked only its own set | With the dual-band radio alone it read out of touch, at home beside the mast |
| A flight's radio was only its HF set's one line | The A-10, Harrier, Frogfoot, Cherokee and Mongoose carry no HF set, so nothing at all |
| `FactionDoctors.Search` drops towns beyond 100 tiles | A satellite over both ends was never asked about a far town |
| The geostationary transponder works 70 cm UHF alone | It shares no band with an aircraft's aviation radio |
| A relay takes two channels a call, and the FM satellite was given one (found while building RV4) | The first kind of satellite carried no call at all from Radio 0.106.0 to 0.138.1 |

## The parts

| Part | What | Version | Test rows |
| --- | --- | --- | --- |
| **RV1** | Every voice radio a vehicle carries counts on the road, at a depot and as a relay; a poor VHF way home is weighed against HF | 0.138.1 | 1000, 1001 |
| **RV2** | Aircraft in flight: reach home, the Radio button, calls to other factions | 0.139.0 | 1002, 1003 |
| **RV3** | Aircraft through the geostationary satellite | 0.139.0 | 1004 |
| **RV4** | Far towns by satellite | 0.139.0 | 1005 |
| **RV5** | A satellite's panel says who it serves | 0.139.0 | 1006 |
| **RV6** | A parked vehicle's HF or dual-band set as a small station | 0.139.0 | 1007, 1008 |

### RV1. Every radio on the road

- **One place says which voice radios a vehicle works** (`VehicleVoice`): its own set on the net (the kit's, an aircraft's aviation radio, a
  boat's marine radio) and the dual-band radio beside it, each fitted and powered.
- **A convoy calls from one of each kind at once** and the best chain takes whichever serves it best, as a colony's antennas do. A vehicle
  with the repeater kit is chosen among equals, and the kit passes on calls through every voice radio its vehicle works.
- **A poor way home is weighed against HF** [A]: under a clean line, the HF set is asked as well and the better carries the call. HF was
  asked only once VHF had failed.
- **The line says when no band is shared**: an aviation radio alone, with no station at home that works the air band.

### RV2. Aircraft in flight

- **Every radio aboard, from the aircraft's height.** The radio horizon from 3,000 m is over 200 km on the radio's scale, so VHF reaches far
  beyond a convoy's.
- **The Radio button** shows the way home with its bars, and the link sheet from the side. The world map draws the hops.
- **Call a faction**: the best talker aboard calls, as in a convoy. A trader or help goes to the nearest colony. Towns are looked for as far
  as the aircraft's horizon, no more than 400 tiles [A], the three nearest of each faction.
- **Home needs a station that works one of its bands**: the aviation transceiver and antennas for the aviation radio, any VHF station for the
  dual-band one, an HF station for HF. The line says so when there is none.
- **Left out** [A]: the cover picture for something that moves every second, and an HF set fitted at the factory (it stays the player's
  choice of fitting).

### RV3. Aircraft through the geostationary satellite

- The geostationary transponder works **military UHF** as well as 70 cm, with a 20 dBi antenna there [A]. At about 40,000 km an aircraft's
  10 W by AM then has about 10 dB to spare: workable, not clean. Real ones are used just so, with far bigger antennas in orbit than ours.
- **Home needs no aviation kit for it**: the satellite hears the aircraft on one band and home on the other.

### RV4. Far towns by satellite

- **Asked only where the ground has no clean line**, as HF is: for each satellite the place can hear, straight or through one other
  satellite, the town of that faction nearest beneath it. The better of it and HF carries the call, an ally before any other.
- **The menu names the satellite.** The call takes one of its channels while it lasts; a full satellite is passed over.
- **Answers are kept a tenth of a game hour**, not an hour, since a satellite moves on.

**As built (RV4):**

- **A town points a small beam at the satellite** (12 dBi, authored), as amateur operators do by hand. Without it an industrial town, with its
  3 dBi mast antenna, would hear the geostationary satellite too faintly to talk.
- **Any call with a far town books the channel** (a faction call, advice, a radio friend), once it is made, for the relays' game hour.
- **A satellite's number of conversations is now a channel in and a channel out each**: 1, 8 and 4 of them for the three kinds. Calls by voice take
  turns, five to a conversation, as at any relay.

### RV5. The satellite's panel

- **Who it hears now**: homes, convoys and aircraft in touch with it, each with its margin, and the calls through it.
- **The Radio button** opens the link sheet to the home it hears best.

### RV6. A parked vehicle as a small station

- **Aboard**: a vehicle of the player's on a map with a working HF or dual-band set, and somebody able to talk aboard, has **Call a faction**.
- **Beside it**: right-click the vehicle with a colonist selected. They walk over, set the call up and make it.
- **At home as anywhere**: the vehicle's own battery powers it, so it works in a power cut. Hostile factions can be called from home as from
  a desk.
- **It is no station**: it is not listened to, carries no hand-held's call, and agrees no regular calls.

**As built (RV6):**

- **Only the HF set and the dual-band radio**, as the card says: an aviation or marine radio alone gave a parked vehicle no calls. **Changed in
  Radio 0.196.1** (agent choice, after the owner's report of 4 Dec 2026 of a Mongoose with no radio button): every voice radio counts, as on the
  road and in flight, and a vehicle that left the factory with a radio and has none shows the button greyed out, saying so.
- **An HF set that needs an operator needs nobody aboard** when a colonist stands at it: they are the operator.
- **The vehicle must stand still** for the colonist beside it; people aboard may call on the move, where the antenna allows.
- **Where the vehicle stands counts now**: the machine noise at its own cell is heard, for these calls and for a hand-held's call it passes home.
- **From home the best talker aboard may parley** with a hostile faction. Paying them still takes a powered trade beacon, as at a desk.
- **Nothing is searched until the list is opened.** Its answers are kept as a convoy's are, and asked afresh when the vehicle's radio, antenna or
  map changes, or when it stops.

**As built (RV2):**

- **The way home is worked out when the aircraft's panel asks**, and once a tenth of a game hour with the in-touch mood on and people aboard.
  With the mood off and nothing selected it costs nothing.
- **On a refuel stop** the aircraft counts as a vehicle standing on that tile, with its hills and not its cruising height.
- **The reach ring is drawn as a plain circle.** The game's own ring would count through every tile inside it each time the aircraft crossed one.
- **Advice by radio** reaches the people aboard, which HF's record had left out.

## How a call finds its way

```mermaid
flowchart TD
    A["A caller: colony, convoy, aircraft,<br/>or someone at a parked vehicle"] --> B["Near: VHF and UHF from every radio at once,<br/>straight or through up to two relays, satellites among them"]
    B -- "a clean line" --> Z["That line carries it"]
    B -- "none, or not clean" --> C["HF, straight, over the planet"]
    B -- "none, or not clean" --> D["A satellite overhead to a far town,<br/>or through a second satellite"]
    C --> E["The best of the three"]
    D --> E
    E -- "none" --> F["Morse, then digital,<br/>where the set has them"]
```

This leans on relays: [how relays work](radio-advice-and-relays.md#relays). It needs nothing new of them but the booking of a satellite's
channel for a call that its search did not go through.

## Cost

Stated before building; **to be measured in the game** with `scripts/perf.py` when the owner says go.

| Work | How often | Cost |
| --- | --- | --- |
| A convoy's reach home | As before: at most once a tenth of a game hour a convoy | One more first hop for each extra kind of radio (three at most), and HF's look where the line is not clean |
| A vehicle's Comms reading by its dual-band radio at home | Once in ten seconds a vehicle with one | One link budget a station antenna |
| An aircraft's reach home | Once a tenth of a game hour a flight with a radio | As a convoy's |
| Far towns by satellite | When a reach is asked, at most once a tenth of a game hour a place and faction; nothing with no satellite | One look at the sky for each satellite, one sum of three products a town, then one link budget a satellite |
| A satellite's panel | Once in 250 ticks, only while it is selected | One link budget for each home antenna, convoy and flight |
| A parked vehicle's calls | When the button or the menu is opened | As a convoy's |

**Nothing is saved**, save a colonist's job on its way to a vehicle.

## The four questions

- **What it lets the player do**: use the radios already fitted, from the road, the air and beside a parked truck; reach a faction on the
  other side of the planet through a satellite they launched; find out what a satellite is doing for them.
- **What it stops them doing**: nothing.
- **How it changes the way they do things**: the dual-band radio is worth its bay on the road; a repeater kit works with any radio; an
  aircraft is a place to call from; where satellites are launched matters for who can be called; a truck is the radio in a power cut.
- **What outside notices**: the factions called, the logbook and QSL cards, the colonists' in-touch mood in the air and on the road, and
  advice by radio, which follows a person's way home.

**Risk: none.** Nothing here can lose a thing or a person, so it has no setting of its own. Calls to hostile factions keep theirs.

**Linked from [mail and data from anywhere](remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): RMD22 and RMD23: the pocket terminal on the move, with its button in the world view.

# Radio on the go: hand-held calls while working, and one route for every call (1 Dec 2026)

**Status (3 Dec 2026):** built in Radio Framework 0.135.0 (with D'thorga Framework 0.399.0's split attention), and the cross-band link and calls through home in 0.141.0 ([round three](#round-three-the-link-fitting-and-calls-through-home-radio-framework-01410-3-dec-2026)); not driving (OG11).

The owner, 1 Dec 2026: **"I want colonists to interact with their handheld radios simply while they're doing other tasks, just as you
would in real life. It's really easy to multitask and talk on a handheld all at the same time, even while driving. [...] when it comes
to handheld radios, most, if not all, radio interactions should be available to your pawns as they would at a base-station (given
correct signal conditions, available relays/channels, bandwidth, availability of SSTV camera kit, etc.)"** [O].

Every figure is the agent's, authored [A], unless marked [O] or sourced. The radio's rules apply (`src/PhobosRadio/AGENTS.md`): one link
budget decides every contact, channels are capacity, every row states its cost before it is built.

## Read this first

- **A call on the go is not a job.** The colonist keeps doing what they were doing (hauling, building, eating, walking) while the call
  runs beside it, as the chats of RN7 already did. Their hand-held's lamp shows it keyed, and its **Radio calls** button says who they
  are on the radio with.
- **Calls that need close attention slow the caller's own work a little** [O]: advising someone through their work, teaching a lesson
  by radio, and working a contest. While one lasts the caller has **split attention**, about 15% slower at all work [A]. Chats, evening
  calls, neighbours' calls, faction calls, broadcasts, expeditions and pictures cost nothing.
- **Long calls go through a station the hand-held reaches** [A, from the owner's question]: the station that serves the hand-held, or
  another station **in the same room** as it (a shack's radios are patched together, as a real remote base is). That station must be
  able to make the call (HF for a contest, the digital interface for pictures) and have a channel free for it.
- **Some radio work stays at the desk, because the work is the desk**: tuning a station up, keeping the logbook, printing a picture, the
  radar scope and sky watching, the orbit bounce (a big beam and weak-signal digital), the console that drives vehicles and turrets, and
  a guest's call home (guests carry none of our radios). Recreation on the radio (the gossip hour, listening to a broadcast, a chat with a
  radio friend) stays recreation: it is what a colonist does in their free time, where they are, on a hand-held or at a desk.
- **A desk still does everything it did.** A colonist with no hand-held in touch walks to a desk as before.

## The owner's cards (1 Dec 2026)

| Card | Options offered | Chosen |
| --- | --- | --- |
| Long calls from a hand-held | **Through the station** (lean: the hand-held reaches the home station, which carries the call on, as advice already does; an HF manpack calls HF directly); station with an upgrade (a cross-band link fitting to earn it); local only (long calls stay at the desk) | **The owner's question instead: "How can we make stations/relays some kind of genericized object so that without asking this kind of question every time, it is just inherently designed in the code for this to happen?"** Answered below by the route. |
| Does a call slow the caller's work? | **Small cut for close calls** (lean: chats free; advising, teaching and contests about 15% slower); free for everything; close calls stand still (stay a job, as now) | **Small cut for close calls** |
| SSTV from a hand-held | **Clip-on picture unit** (lean: a new small item); any hand-held, album only; stays at the desk | **The owner: "We have the kit already to design from! 'Slow-scan camera kit'"**: the kit of Radio 0.39.0, carried, is what lets a hand-held send pictures. |
| What next | **Record, then build all** (lean); record and the first slice; record only | **Record, then build all** |

## 1. One route for every call (the owner's question)

The answer is to stop asking "can a hand-held do this?" feature by feature. **Every radio activity says what it needs; one service says
how a colonist gets there now, or why not.**

```mermaid
flowchart LR
    C["Colonist"] -->|seated| D["Desk: the station itself"]
    C -->|on the go| H["Own radio:<br/>hand-held, manpack"]
    H -->|"served on a channel"| S["Station serving it"]
    S -->|"same room"| R["Other stations<br/>in that room"]
    D --> K{"Can it carry<br/>this call?"}
    S --> K
    R --> K
    K -->|"bands, modes, upgrades,<br/>a channel free"| F["Far end: settlement,<br/>contest, expedition"]
```

*Any station is a carrier by what it has, never by what it is. A new kind of station or relay that declares its bands and modes is a
carrier with no new code; a new kind of call that declares its needs is open to desks and hand-helds alike.*

- **`CallNeeds`** [A]: what a call asks of whatever carries it, as a rule that names the reason when it cannot (`Func<Thing, string?>`:
  "HF", "the digital interface", "a contest on the air"), whether it goes beyond the map (a channel free on the carrier for it), whether
  it needs close attention, and whether it needs the slow-scan camera kit at hand.
- **`RadioRoutes`** [A]: for a colonist, **at a desk** (the desk is the carrier: power, a seat, a channel free, as every desk menu
  checked by itself before) or **on the go** (their hand-held served by a station; that station, then the stations in its room, the first
  that can carry the call). It returns the carrier, or the reason, in the game's own words. Every desk menu and the hand-held's menu ask
  it, so the two can never disagree.
- **`RadioCallOnTheGo`** [A]: a call that runs beside the colonist's work, saved with the game: who, through what carrier, until when, and
  what it does as it begins, every so often, and as it ends. Each kind (evening call, neighbour call, advice, lesson, faction call,
  broadcast, contest, expedition, picture) is a small class calling the same service functions its desk job calls, so a desk call and a
  call on the go have one outcome. A call ends early when its route breaks: the hand-held out of touch, the carrier unpowered or full,
  the colonist downed, asleep, in a mental state or unable to talk.
- **The net counts a long call on the go as it counts a desk call**: one use of the carrier's local voice kind, so channels stay
  capacity, as the radio's rule says.

**Why same room** [A; the owner kept it on 3 Dec 2026 and added the fitting for any other room, round three below]: the owner's own relay examples (Hiddensoul works his
base radio from bed with a hand-held; the owner's Zastone set does the same, by cross-band repeat) are one radio passing a hand-held's
call into another. A VHF base station and an HF station in one room are wired together as a real shack's are. Anywhere on the map would be
simpler, with no physics behind it; a fitting to earn the patch was the card's middle option.

## 2. What moves on the go

| Row | What | Before | Now | Attention |
| --- | --- | --- | --- | --- |
| OG1 | **Evening call** (RN8) | A job: stood still on a hand-held | On the go | Free |
| OG2 | **A neighbour's call** (an hour, or half an hour passing traffic on) | A job: stood still on a hand-held | On the go | Free |
| OG3 | **Advice by radio**, the adviser (and a booked call) | A job: stood still on a hand-held | On the go, as advice from bed already was | Close |
| OG4 | **Teaching by radio**, the teacher | A job: stood still on a hand-held | On the go; the child still sits to learn (learning is the task) | Close |
| OG5 | **Call a faction** (the comms console's call) | Desk only | The hand-held's menu, through a carrier: the call window opens at once | Free |
| OG6 | **Go on the air for the colony** (the broadcast evening, RN12) | Desk only | The hand-held's menu, through a carrier | Free |
| OG7 | **Work the contest** | HF desk only | The hand-held's menu, through an HF carrier in reach | Close |
| OG8 | **Call the expedition** | HF desk only | The hand-held's menu, through an HF carrier in reach | Free |
| OG9 | **Send a picture (SSTV)** | Digital desk only | The hand-held's menu, **with the slow-scan camera kit at hand**, through a carrier with the digital interface | Free |
| OG10 | **Split attention** | (none) | A visible condition while a close call lasts: work 15% slower [A] | |
| OG11 | **Aboard a vehicle** (driving) | Riders are off the map in the game's eyes: no radio | **Not built yet** (see section 4): riders reach the net from the vehicle: the vehicle's own radio where fitted (a mobile rig), else their hand-held with the body's loss [A] | |

**The hand-held's menu** is one button on a worn or carried hand-held, **Radio calls**: everything it can reach now, each refused with its
reason when it cannot. It borrows an existing radio icon until its own is drawn (owed, paid art).

**What notices** (the fourth question): factions, settlements and contests answer as from a desk (goodwill, QSL cards, scores); the
colonist's work goes on, so the job queue no longer loses a hauler to every evening call; a station's channels fill with calls from
hand-helds, so a busy colony feels it at the desk; split attention shows in the health tab and in work speed; the radio log and
seen-in-play notes record a call on the go as such.

**Lets** colonists use the radio as people do, while working, walking and driving; **stops** nothing that worked; a close call now costs a
little work speed instead of all of it. **Changes** where the desk matters (hands-on work, high-gain work, colonists with no hand-held),
makes hand-held coverage and repeaters worth more (whoever is in touch can multitask), and makes a shack room with several stations a
remote base. **Risk**: none to the player's things or people, so no setting of its own.

**Relays** (the radio's rule of 28 Nov 2026): a call on the go leans on the hand-held being served by a station, which repeaters, relays and
cross-band vehicles extend ([Relays](../radio/radio-advice-and-relays.md#relays)). Where a colonist cannot be reached, the answer is a repeater or a
relay, not a setting.

## 3. Pictures from a hand-held (the slow-scan camera kit)

The kit of Radio 0.39.0 (a camera, a scan converter and a little monitor in a rugged case) is what lets a hand-held send pictures [O]: at
hand as for advice (worn, carried, or in the inventory). The picture is sent as from a desk (the same `RadioSstv.Swapped`), through a carrier
with the digital interface, the link's margin spoiling it as it does a desk's. The picture is the same kind a desk would send (a place, a
portrait, a map shot): the sender's map shot is taken while that map is on screen, as before.

## 4. Driving (not built yet)

**Why it waits** (the agent's call, 1 Dec 2026, reported to the owner): nearly every radio function reads a colonist's map and position
straight from the colonist, and a rider has neither; doing it properly touches the net, the talk pass, advice and the route at once, so it
is its own step rather than the tail of this batch. What it needs: a seam in the radio core for "riders on this map" (registered by the
vehicles tie-in, as `CarriedRadios` is), the net placing a rider's radio at the vehicle's cell with the loss below, and the services reading
a rider's held map and position.

Vehicle Framework keeps a vehicle's riders inside the vehicle, off the map's pawn list, so the net never saw them. The radio's vehicles
tie-in gives the net the riders of each of the colony's spawned vehicles on the map [A], at the vehicle's cell: **the vehicle's own radio**
when one is fitted and counted (a mobile rig: the owner's point that Australia's road rules allow a two-way radio, not a phone, while
driving [O, unverified by a primary source]), **else their own hand-held, with the body's loss** (the rules' `inVehicleLossDb`, 8 dB [A],
unverified). Riders take part in chats, evening calls and neighbours' calls on the go, and count as listeners on radio watch.

## Cost

- **Calls on the go** (as built: `RadioCallsOnTheGo`, looked at by `GameComponent_PhobosRadioOnTheGo`): one list, a handful at most, looked at every 250 ticks (the talk pass's interval): each call's route checked (a
  dictionary lookup for the serving station, a room comparison for the carrier, a channel count), its own step every so often (a contest
  try each `TryTicks`). Nothing per tick, nothing per cell. Cheaper than the jobs they replace, which pathed, reserved and ticked a toil.
- **The route**: asked when a call starts or a menu opens; one look over the map's stations (a few) and the colonist's gear.
- **The net**: one more short loop at its recompute (about once a second) adding the calls on the go that hold a carrier's channel.
- **Split attention**: one condition added and removed per close call; the game's stat cache does the rest.
- **Riders**: at the net's recompute, the colony's vehicles on the map (already looked at for their radios) and their riders' gear; nothing
  when no vehicle carries anyone.
- Not measured: to be recorded with `python scripts/perf.py` on the owner's colony (ask first), as for every radio slice.

## As built (Radio Framework 0.135.0, D'thorga Framework 0.399.0, 1 Dec 2026)


- **The route**: `CallNeeds` and `RadioRoutes` (`AtDesk`, `OnTheGo`, `StillHolds`); the five desk menus (faction call, contest, expedition,
  picture) ask `AtDesk`, so their reasons are the hand-held's. **One difference found while building** [A]: at a desk, a contest, an
  expedition and a picture never took a channel; only a faction call and a broadcast did. So `CallNeeds` keeps "goes through a station"
  (`Afar`) apart from "takes a channel there" (`TakesChannel`), and calls on the go follow the desk.
- **Calls on the go**: `RadioCallOnTheGo` and its kinds (evening, neighbour, lesson, booked advice, faction, broadcast, contest, expedition,
  picture, advice), saved under `PhobosRadioCallsOnTheGo`. Advice on a hand-held, live or booked, is one kind (`AdviceOnTheGo`) whose
  ending and advice's own call end each other. **The desk jobs are desk-only** (tidied the same day, the owner's card "tidy both now"): a
  job saved mid-call on a hand-held before 0.135.0 carries on as a call on the go (evening, neighbour, lesson), or ends (advice, whose
  calls were never saved). Endings shared with the desk jobs: `RadioContests.SittingEnded`, `RadioExpeditions.NoLuck`, `RadioSstv.SendDone`.
- **Spoken or not** (found tidying, the owner's card "one 'can talk' rule"): `CallNeeds.Voice`, true by default; the orbit bounce and
  pictures are weak-signal digital, typed and watched, so they need no voice, as their desk menus always had it. Who can use a radio at
  all is one rule, `RadioUsers.Able`, which every radio feature now asks.
- **Split attention** is D'thorga Framework's `SplitAttention` (core, `Phobos.Framework.Work`), held by key, so any mod may use it.
- **Recreation stays recreation** [A]: the gossip hour, listening to a broadcast and a radio friend's chat are free-time activities, and
  keep their jobs.
- **The button** borrows the shipped call-a-faction picture, so no new art is owed.

## Round two: one gate and who hears (Radio Framework 0.135.0, 1 Dec 2026)

From the code tidy's round two (`code-tidy-2026-12-01.md`, the owner's cards "who hears colony news", "free to take a call" and "one gate
for hand-held calls").

- **One gate**: `RadioRoutes.OnTheGo` is asked by the Radio calls button and by every automatic call (advice, lessons, neighbours' and
  evening calls), which pass on the carrier it names; `RadioCallsOnTheGo.CanTake` is gone. Its drafted and gathering refusals joined the
  gate, so the button now refuses a drafted colonist (the guard net). A call the gate let through earlier (advice going live, a call saved
  by an older version) takes `RadioRoutes.LocalCarrier`.
- **Cross-band only** [A; changed by the owner's answer of 3 Dec 2026, round three below]: a colonist in touch only through a vehicle's cross-band radio
  (no station here serves them) makes calls on the map through it, with no station as carrier, as `StillHolds` already allowed; a call
  afar is refused ("no station here can carry this call"). Relays: [Relays](../radio/radio-advice-and-relays.md#relays).
- **Free to take a call**: `RadioUsers.OnACall` (an over, advice either way, a lesson, a neighbour's call, a call on the go, a desk call)
  and `RadioUsers.FreeForCall`. The owner's rule on beds: in bed is free on a hand-held, never sent to a desk.
- **Who hears**: `RadioUsers.OnNet`, awake, able to hear, and in touch by hand-held (a full station still heard) or at a working desk.

## Round three: the link fitting and calls through home (Radio Framework 0.141.0, 3 Dec 2026)

The owner's answers on D'thorga Companion's Decisions page, 3 Dec 2026, with every option offered.

| Question | Options offered | Chosen |
| --- | --- | --- |
| Which stations can carry a long call on from a hand-held | The serving station, or one in its room (lean, as built); any station of ours on the map; **same room, or anywhere with a fitting** | **Same room, or anywhere with a fitting** |
| Which calls a colonist in touch only through a vehicle's cross-band radio may make | Calls on the map only (lean, as built); no calls on the go; **the home station carries calls afar too** | **The home station carries calls afar too** |

- **The cross-band link** is an upgrade of the radio desk and the terminal, the two stations hand-helds talk to (`crossBandLink`, read by
  `RadioRoutes.Carriers` and `PassesTo`). Fitted to the station that **serves** the hand-held, it passes calls to every working station on
  the map; stations in its room come first. **A simplification** [A]: no link is worked out between the two stations.
- **The menu says when it would help**: where a station elsewhere on the map could make the call, the refusal names the fitting.
- **Through home**: the station at the colony the vehicle's chain (or its HF set) reaches first stands in for the serving one
  (`RemoteReach.StationOf`), with the stations it passes calls to. Only calls that say so (`CallNeeds.ThroughHome`): **a faction call and a
  broadcast**, as the option described. Factions are looked for from that colony's antennas, what is asked for goes to that colony, and
  the call takes a channel there. A broadcast is that colony's evening, heard by its people.
- **It ends** when the vehicle no longer reaches that colony; a change of station within the colony does not end it.

**The four questions.** *Lets* a camp's hand-held do what a desk at home does; *stops* nothing; *changes* where stations are worth building
(an HF hut by its antenna, away from the workshop's noise, without losing calls on the go) and makes a dual-band vehicle worth bringing to a
site; *noticed by* the factions called, the colony's listeners, and the home station's channels, which fill with calls from afar.
**Risk**: none to anyone's things or people, so no setting. **Relays**: [Relays](../radio/radio-advice-and-relays.md#relays).

**Cost**: asked where the route already was (a menu opening, a call starting, each call every 250 ticks): one upgrade figure read for the
serving station, and the vehicle's way home as it is already kept (250 ticks). Nothing new runs on its own. Not measured.

## Not built

- **An HF manpack as its own carrier** (a contest or expedition straight from the manpack, no station): the contest and expedition services
  work out their links from a spawned station's antennas; a manpack worn by a colonist needs its own ends there. Next step if the owner
  wants it.
- **A picture of where the colonist stands**, wherever the screen is: the map shot reads the screen, so it can show only what is on it.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): RMD4 (voice at a networked desk) and RMD22 (text on the move): calls and text from wherever somebody is.

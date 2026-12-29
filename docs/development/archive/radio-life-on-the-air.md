# Life on the air: colonists who use the radio by themselves (28 Nov 2026)

**Status (29 Nov 2026):** slice 1, "the air is alive", is built in Radio Framework 0.63.0 with D'thorga Framework 0.379.0 (RN1, RN2 and
RN6 in part, RN7, RN8, RN9; [as built](#as-built-radio-framework-0630-28-nov-2026)). Slice 2, "the
operator decides" (RN4 with RN4b, RN5), is built in Radio Framework 0.73.0
([as built](#as-built-radio-framework-0730-28-nov-2026-slice-2-the-operator-decides)). Slice 3,
"acting on what is heard" (RN16, RN17, RN10, RN20, and RN6's urgent kind), is built in Radio Framework 0.76.0
([designed and built](#slice-3-acting-on-what-is-heard-radio-framework-0760-28-nov-2026)). Slice
4, "the world answers", is [designed](#slice-4-the-world-answers-radio-framework-0770-and-0800-29-nov-2026): RN32, each settlement's own
kit, is built in Radio Framework 0.77.0 (row 821); RN24, RN11, RN12, RN13 and RN14 in 0.80.0 (rows 822 to 826), with the first forms of
[word of mouth](#group-g-word-of-mouth-where-there-is-no-radio) (RN44, RN45; the owner's direction, row 832); the rest of word of mouth (RN45's held warning, RN46 to RN49) in Radio Framework 0.81.0 ([designed and built](#word-of-mouth-the-rest-of-group-g-radio-framework-0810-29-nov-2026), rows 835 to 839). Slice 5, "the network", is [designed](#slice-5-the-network-radio-framework-0820-and-0830-dthorga-framework-03870-29-nov-2026): RN3, RN28, RN29 and RN30 (with the least of EW17) are built in Radio Framework 0.82.0 (rows 840 to 842), RN18 and RN27 in Radio Framework 0.83.0 with D'thorga Framework 0.387.0 (rows 843 and 844). [Slice 6](#slice-6-the-owners-five-1-dec-2026),
the owner's five of 1 Dec 2026: RN19, a person as a relay, is built in Radio Framework 0.120.0 (row 914), RN25, the regional net, in 0.121.0 (row 915),
RN26, the trade net, in 0.122.0 (row 916), RN31, guests and prisoners, in 0.123.0 (row 917), and RN43, the signal that should not be there, in 0.124.0 (row 918). Every other
row is a proposal with the agent's lean. The owner chose by card which groups go deepest and first, and answered the record's four
questions the same day (below).

**A research record.** The owner, 28 November 2026: "Our handling of radios, their nets, and so much more are in desperate need of a
liven up. We REALLY need more gameplay that is emergent in nature, how the pawns act autonomously on their own, etc. This is strictly a
research and record purview."

**The owner's answers by card, the same day:**

- **Go deepest on, and put first: colonists talk on the air (group B), colonists act on what they hear (group C), and the world
  answers back (group D)** [O]. The harsh side (group E) is still recorded, after them. The fourth option offered, not chosen as a
  first group: "The harsh side: known only by radio" (orders, news and alarms reach only those in touch; a setting that starts off).
- **Ideas that come from real radio life are written as real practice, with no names** [O]. The other options offered: "Named as
  yours" (the record says plainly whose experience each comes from) and "Leave those ideas out".

How to read it:

- **[C]** read from code (ours, or the game's through `python scripts/query-code.py --in full`), **[D]** read from a Def,
  **[P]** read from `python scripts/query-patches.py` (which of the owner's mods patch the same method), **[inferred]** the agent's
  reading, **[authored]** a figure we would make up and label, **[not read]** a claim about code nobody has read for this record,
  **[unverified]** a real-world claim with no primary source read. **[O]** the owner's choice, **[A]** the agent's.
- Every row answers what it **lets** the player do, what it **stops**, how it **changes** play, and **who else notices**
  (`external/phobos-modkit/rules/designs.md`).
- **Kind**: **XML** (Defs and patches), **C#** (our code), **hook** (a Harmony patch on the game's or another mod's code).
- **Cost** is stated for every row, as the radio's rules require (`src/PhobosRadio/AGENTS.md`, "Performance first": what it touches,
  how often, what makes it run again). **No row with no cost is leaned towards building.** Every cost here is a reading of the code,
  not a measurement; each is measured with `python scripts/perf.py` before and after, on the owner's colony, asking first.
- **Risk** follows the shared rule: what the player can lose, how much at once, and whether they see it coming. A grade is the agent's
  proposal until the owner confirms it, and a setting's default follows it (on, unless high or higher).

## Read this first

- **Nobody talks on the net unless a feature asks them to.** A worn hand-held in touch holds a channel whether or not anyone speaks;
  the lamp, the needle and the waterfall's streaks are drawn from a duty cycle, not from speech [C]
  (`src/PhobosRadio/Services/RadioNet.cs`, `RadioKeyed` and `StationKeyed`: `Channels.KeyedNow` on a 600-tick cycle).
- **No colonist starts radio traffic unasked**, apart from two: the radio-friend chat chosen as recreation
  (`JoyGiver_PhobosRadioChat`, Radio 0.29.0) and a child's radio lessons (School of the Air, 0.35.0) [C]. Advice by radio, teaching,
  neighbours' calls and remote operation are all started by our systems; faction calls and check-ins only by the player.
- **A net is a calculation, not a group of people.** `RadioNet` is a map component that works out who reaches which station every 60
  ticks; it has no name, no members, no controller and no schedule [C].
- **Nothing is lost without a radio.** The owner's design (`radio-framework-design.md`, "What a contact buys") says scheduled check-ins
  earn goodwill "and missing them costs a little"; today check-ins only earn, and nobody is missed [C].
- **The world is one identical radio.** Every industrial-or-higher settlement is the same authored 50 W VHF/UHF set on a 20 m mast
  (`Radio/FactionDoctors.xml`) [D], so the HF station cannot reach any settlement [inferred]. A radio friend is a world pawn that never
  calls first and has no news of its own [C].
- **Little reaches the player's memory.** Every radio message is sent as not historical, so none stays in the message history; the
  station's Log tab is the only record, and the radio has no alerts at all [C].
- **The game's own social talk cannot cross the air.** Two pawns chat only when both are spawned on one map and a few cells apart
  (`Pawn_InteractionsTracker.CanInteractNowWith` asks `SocialInteractionUtility.IsGoodPositionForInteraction`) [C], and Hospitality
  replaces `TryInteractRandomly` with a prefix that may skip the original [P]. **Talk over the air must be our own pass**, as the
  vehicles' chat aboard already is (`LifeAboard.Chat`, Framework 0.292.0: it gives the game's own chit-chat memories and writes the
  game's own social-log line) [C]. No patch on the game's social code is proposed anywhere in this record.
- **The game tells every colonist everywhere, at once, when a colonist dies.** `PawnDiedOrDownedThoughtsUtility.AppendThoughts_ForHumanlike`
  walks `PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive` [C]: a colonist in a caravan three hundred kilometres away grieves
  in the same tick. Altered Carbon 2 prefixes the same method and may skip it [P].
- **Machines break with no warning.** `CompBreakdownable.CheckForBreakdown` rolls a mean time of 13,680,000 ticks (about 228 days)
  per machine, checked every 1,041 ticks [C]. Vanilla Expanded Framework's transpiler and Vanilla Gravship Expanded's prefix (which may
  skip it) already touch it [P].
- **Lightning does not seek masts.** `WeatherEvent_LightningStrike.DoStrike` picks any open standable cell and sets a 1.9-cell fire
  blast there [C]. Realistic Rain already prefixes `FireEvent` to pick the strike cell, and Quiet Wonders prefixes `DoStrike` [P].

### Already on record elsewhere (not repeated here)

| Record | Rows that touch this one |
| --- | --- |
| [The owner's radio design](../radio/radio-framework-design.md) | Check-ins that cost when missed, early raid warning by intercept, distress calls found by direction finding, space weather, operational security |
| [Electronic warfare](../signals-and-defence/electronic-warfare.md) | EW12 direction-finding set, EW15 "we can be found too" (high risk, off), EW17 raiders carry radios, EW25 spark ignition as noise |
| [Radar and air defence](../signals-and-defence/radar-and-air-defence.md) | RD7 early warning (one hold per raid), RD17 being found and switching off, RD28 weather radar |
| [Radio ties with other mods](../radio/radio-ties-with-other-mods.md) | RT11 other machines as colony noise, RT17 Vanilla Furniture Expanded's radios hear the net |
| [Radio friends, School of the Air, medevac](radio-friends-school-medevac.md) | The radio friend, lessons, neighbours' calls and medevac as built |
| [The radio as the comms console](radio-comms-console.md) | Trader calls, military aid, check-ins, the raid warning, hostile listeners (B1 to B6) |
| [Emergent play with vehicles](vehicle-emergent-play.md) | EM9 calls for help as quests, EM15 supply runs, EM16 snow forecast, EM44 ambush choices |
| [Autonomous vehicles](autonomous-vehicles.md) | Lost-link choice per vehicle (hold by default), loops and routes |
| [People use parked vehicles](vehicle-parked-use.md) | PV1 the cab stereo (music only, not the radio net), PV8 a chat aboard |

### Repeaters and relays: where each row leans on them

The owner, 28 Nov 2026: "We should be adding the appropriate 'cross-links' between repeaters and relays as we go." Several rows here
are answered by kit that already exists, and the owner's answer to question 3 makes repeaters and relays **the** remedy for a call
nobody hears. What is built, for every row below: relays between tiles (convoys, a relay mast, a vehicle with the repeater kit, an
aircraft holding station), a home station's **repeater** upgrade, the **radio relay post**, two channels a repeater held on leases, and
the **cross-band last hop** that carries a hand-held home through a vehicle (Radio 0.22.0 to 0.37.0).

| Row | What it needs from repeaters and relays | Where that is recorded |
| --- | --- | --- |
| RN2 nets | A net away from home (a work party, a convoy) stays one net through a repeater; each net held across a relay takes its channels | [Relays: the rules](../radio/radio-advice-and-relays.md#the-rules); [channels](radio-stations.md#channels-radio-070) |
| RN3 roll call | An away member answers through the relay chain; a worn-out or raided relay mast is how someone becomes "not heard from" | [What can be a relay between tiles](../radio/radio-advice-and-relays.md#what-can-be-a-relay-between-tiles-o); [masts that are lost](../radio/radio-advice-and-relays.md#as-built-radio-0370-27-nov-2026-reach-on-the-world-map-and-masts-that-are-lost) |
| RN4, RN4b radio watch | **The owner's remedy for a missed call** [O]: a repeater carries the home net to every hand-held, so anyone in touch counts as listening; the cross-band last hop does the same through a vehicle | [Two kinds, by physics](../radio/radio-advice-and-relays.md#two-kinds-by-physics-o); [the cross-band last hop](../radio/radio-advice-and-relays.md#as-built-radio-0250-27-nov-2026-the-cross-band-last-hop); [in touch through a vehicle](../radio/radio-advice-and-relays.md#as-built-radio-0340-27-nov-2026-in-touch-through-a-vehicle) |
| RN8 the evening call | A call home from a caravan holds a lease on each relay it crosses; two channels a repeater makes "couldn't get through" real on a busy evening | [Relays as built, 0.24.0](../radio/radio-advice-and-relays.md#as-built-radio-0240-27-nov-2026) |
| RN16 a call for help | A downed colonist's hand-held reaches home through a repeater or a vehicle's cross-band; an urgent over pre-empts chatter on the relay's channels too (RN6) | [the cross-band last hop](../radio/radio-advice-and-relays.md#as-built-radio-0250-27-nov-2026-the-cross-band-last-hop) |
| RN19 a person as a relay | The human relay is the fallback **only when no hardware chain answers**; a repeater makes it unneeded | [Relays: the rules](../radio/radio-advice-and-relays.md#the-rules) |
| RN25 the regional net | Today a home station relays only for a call aimed at one colony; relaying for two other factions widens that rule | [Relays as built, 0.24.0](../radio/radio-advice-and-relays.md#as-built-radio-0240-27-nov-2026) |
| RN27 the road channel | Other travellers are a second source beside the convoy's own chain home | [What can be a relay between tiles](../radio/radio-advice-and-relays.md#what-can-be-a-relay-between-tiles-o) |
| RN30, RN35 being heard | A repeater on a hill is loud: hostile listeners hear what it repeats (with EW15) | [Electronic warfare](../signals-and-defence/electronic-warfare.md) |
| RN33 orders by radio | Orders reach an away party only through the chain; a relay lost is orders lost | [What can be a relay between tiles](../radio/radio-advice-and-relays.md#what-can-be-a-relay-between-tiles-o) |

## The idea in one picture

Today a radio is a state (in touch or not). This record makes it a **place where things are said**: a colonist keys up, the people
on the same net hear it, and what they hear changes what they do.

```mermaid
flowchart LR
  A["A reason to talk<br/>(boredom, a sighting, a hurt friend,<br/>the evening call, a roll call)"] --> B["The talk pass<br/>(one capped look, rare ticks)"]
  B --> C{"A free channel<br/>on that net?"}
  C -- "no" --> W["Waits, or 'couldn't get through'<br/>(urgent traffic bumps chatter)"]
  C -- "yes" --> O["An over: who, which net, what kind,<br/>how long, how clear"]
  O --> L["Listeners: the radios that net's<br/>station already serves (cached)"]
  L --> M["Memories, opinions,<br/>the social log, the station's Log"]
  L --> J["Jobs the duty operator's<br/>standing orders allow"]
  O --> X["Who else hears: neighbours,<br/>hostile listeners (EW15)"]
  O --> V["The lamp, the needle and the waterfall<br/>show a real over"]
```

## Group A: the backbone

Four pieces the other rows hang from. None is play on its own; each makes the rows after it cheap.

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| RN1 | **Real traffic: an "over" is an event.** A transmission has a speaker, a net, a kind (chatter, call, report, broadcast, distress), a length and a clarity (from the link margin the link budget already gives). Listeners are the radios the same station serves at that moment | The channel ledger hands out channels and `RadioKeyed` invents turns from a duty cycle [C]. Change: the lamp, needle and waterfall show a real over when there is one and fall back to the duty cycle when there is none. Overs live in a short ring per map (the last 64 [authored]), never saved | **Lets** the player see who is talking and hear it in the Log. **Stops** the lamp lying. **Changes** nothing by itself. **Who notices:** everything below | C#. An over is made only by the talk pass (RN7 onwards) or a feature's own call; listeners are read from `RadioNet`'s existing `servedOn` cache, no new link sums. Nothing per tick | None. **Take, first**: every other row needs it |
| RN2 | **Nets are groups of people.** Each station's radios fall into named nets by what their people are doing: the home net, a work party far out on the map, a convoy, the guard (drafted colonists), a caravan. The player may rename a net and move a radio between nets | Kinds already split the ledger (`ChannelKindDef`: LocalVoice, VehicleControl with `preempts`, VehiclePicture) [D]. Change: the guard net is a kind that pre-empts chatter; the others are LocalVoice with a label. Membership is derived each recompute from drafted state, caravan and job; only the player's renames and moves are saved | **Lets** talk reach the right people (the guard hears the sighting first). **Stops** one undifferentiated channel pool. **Changes** what a second transceiver or a repeater buys: more nets at once. **Who notices:** the Net tab, RN3, RN6 | XML (kinds) + C# (membership). Rides the existing 60-tick recompute; a radio's net is one more field beside its channel | None. **Take, with RN1.** "Channels are capacity, never physics" holds: a net is a kind in the ledger, never a second system of frequencies |
| RN3 | **Net control and the roll call.** At set hours [authored: 08:00 and 20:00] the duty operator calls each member who is away (caravans, convoys, outposts, a work party out of sight). Each answers with a position report ("12 km north-east of home, all well"); one who does not answer is **not heard from** | Check-ins with allies exist and only earn (+2 goodwill every 5 days) [C]. The game's own alert covers a downed colonist on the home map; nothing covers one away [inferred]. Change: a roll call writes position reports to the Log (`WorldPlaces` already words a place), gives a small "checked in" mood to those reached, and raises an alert naming whoever was not heard from, with their last report. Ally check-ins join the same schedule, and a missed one costs a little goodwill, as the owner's design asked | **Lets** the player know where everyone is without opening each caravan. **Stops** a lost caravan going unnoticed. **Changes** the operator's day into a routine with a shape. **Who notices:** allies (goodwill both ways), the members (mood), the Log | C#. Twice a day per map: one look over the away members (a short list) using the reach answers the caravan code already caches. The alert reads a saved "last heard" per pawn | Low (a little goodwill at a missed ally check-in, seen coming). **Take, slice 5.** In the default game the gain is mostly knowledge and mood; with the harsh side (RN33) it becomes how orders reach people |
| RN4 | **Radio watch.** A station hears unscheduled calls (neighbours, strangers, friends, warnings) only while someone listens: an operator at the desk, anyone with a hand-held on the home net, or the on-call colonist woken by a **selective-call** tone (a cheap desk upgrade). A call that nobody hears goes in the Log as **missed**, and the caller may try again later | Neighbours' calls arrive as a letter whether or not anyone listens; the raid warning holds a raid if any ally is in reach [C]. Change: every call needs a listener, built ones too (RN4b), with no setting: the owner's remedy is kit, a repeater or the cross-band last hop carrying the home net to every hand-held ([relays](../radio/radio-advice-and-relays.md#two-kinds-by-physics-o)) [O] | **Lets** a night watch at the radio matter. **Stops** a silent, empty radio room hearing everything. **Changes** schedules: someone is on watch, or the selective call is bought. **Who notices:** the callers (a missed neighbour remembers, RN24), the Log | C# + XML (a work type "Radio watch", like Remote operation; the upgrade). A listener check is one look at the station's served radios when a call comes, never a scan | **Moderate** (a missed raid warning), seen coming in the station's inspect text. **Take, slice 2.** No setting [O]: the remedy is repeaters, relays and the selective call |
| RN5 | **Standing orders.** A small window on the station: what the duty operator may do unasked. Each is a tick box: answer neighbours' requests (no letter, the best colonist goes, as the letter's "yes" does today); pass a sighting to everyone (RN17); send help to a call for help (RN16); send the medevac to a convoy that reports a casualty; ask an allied trader in when silver is over a sum the player sets; keep the roll call (RN3) | The neighbour's letter, the medevac button and the trader call exist as player actions [C]. Change: the same service calls, made by the operator's job when the box is ticked, each logged with who did it | **Lets** the colony run itself while the player is elsewhere, which is the autonomy the owner asked for. **Stops** letters the player would always answer the same way. **Changes** the operator from a seat-filler into a person with judgement (their Social skill speeds each act). **Who notices:** the factions answered, the Log, the people sent | C# (UI presents, the service decides). No cost of its own: each box rides the event it answers | Each box carries the risk of what it does (RN16 moderate). **Take, slice 2, with RN4.** Boxes start ticked only where the act is low risk [A] |
| RN6 | **Priority: "break, break".** Urgent traffic (a call for help, a sighting, a distress call) takes a channel from chatter at once; chatter cut off waits. A full net with nothing to bump delays even urgent traffic, and the Log says so | `preempts` already lets vehicle control take channels from talk [D]. Change: urgent kinds pre-empt LocalVoice chatter the same way | **Lets** an emergency through a busy net. **Stops** chatter blocking a mayday. **Changes** the value of channels: a crowded net is now a danger, not just a lamp. **Who notices:** the cut-off chatterers (no mood cost [A]), the Log | XML (flags on kinds). The ledger's existing pre-emption path | None. **Take, with RN1** |

### The talk pass and its budget

Everything in groups B and C that starts an over goes through **one pass**, never a per-pawn tick:

- **What it touches:** the colonists already in touch on each map (the list `RadioNet` holds), and the away members the caravan code
  already caches. No cells, no link sums: margins are read from `RadioNet`'s cache.
- **How often:** every 250 ticks, looking at **at most 8 people per map per pass** [authored], chosen round-robin, so a colony of 40 in
  touch has each person considered about once every 1,250 ticks (half a game hour).
- **What makes it run again:** time only; nothing in it is recomputed on a change.
- **Rolls:** the owner's rule is that rolls are a last resort and each is named. Talk is driven first by **need and chance** (a bored
  colonist alone; two friends apart; an evening hour), and the one roll left is the gap between chats, as `LifeAboard`'s `chatGapHours`
  already is [C]. Each row below names any further roll.
- **Target:** under 0.05 ms per pass on the owner's colony [authored], measured with `perf.py` before anything ships.

## Group B: colonists talk on the air (deepest)

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| RN7 | **Chatter across the map.** Two colonists in touch on the same net, apart (more than the game's own talking distance), awake, with no urgent traffic: now and then one calls the other. They get the game's own chit-chat memories and its social-log line, and a little Social recreation if bored. A **lone worker** (a miner at the far edge, a hunter, a hauler on a long run) is the likeliest to call | `LifeAboard.Chat` does exactly this for riders [C]; it moves to the Framework core as a shared "talk at a distance" helper (the core rule: generic code goes there with its first second user). On a marginal link a chat may be misheard, as trader calls already are (25%) [C]: then it becomes the game's own slight (`Insult` memories) instead, one named roll | **Lets** social life reach big maps and lone jobs. **Stops** the lone miner's silence. **Changes** a hand-held from a status item into a social one; channel crowding becomes real (more chatter, more channels, a repeater earns its place). **Who notices:** the two, the social log, anyone else on the net (RN13), hostile listeners if EW15 is built | C#. Inside the talk pass; one chat makes one over and two memories | None (a slight now and then on a bad link: a mood blip). **Take, slice 1** |
| RN8 | **The evening call home.** Lovers, family and close friends who are apart (a caravan, a convoy, a camp, the relay post) call each other at the end of the day. At home the call is made from the desk, so several wanting to call make a **queue at the desk**; a call that finds no free channel or relay gives "couldn't get through" | Reach from caravans and convoys exists (`CaravanRadios`, `ConvoyReachSource`, relays with leases) [C]; desk seats exist (`RadioSeats`, `IRadioDeskCall`) [C]. Whether the game gives lovers apart a thought: [not read]. Change: a call gives both a "talked to my partner/family/friend" memory sized by relationship [authored], and "couldn't get through" a small negative one | **Lets** distance hurt less when the kit is there. **Stops** a caravan being a silent absence. **Changes** what a second seat, a second transceiver and relay channels buy: evenings without a queue. **Who notices:** the pair, the colonists waiting at the desk, the relay's channels (a call holds a lease) | C# + XML (memories). The talk pass marks "evening" once per map per day; each pair is checked once that evening | None. **Take, slice 1** |
| RN9 | **Company through the night.** A colonist confined to bed (sick, hurt, recovering) or on a lone night watch leaves a radio on with someone at the other end: a colonist awake at the desk, or the radio friend. Both may doze off on the air, the one at the desk asleep in the chair. A practice real operators know well | The radio-friend chat already works from bed (`TryGiveJobWhileInBed`) [C]. Change: an "on the air" companion state for the night: a "not alone tonight" mood for the one in bed [authored +3], and the one at the desk may fall asleep there (the game's own rest without a bed) | **Lets** a long recovery feel less grim. **Stops** nothing. **Changes** the night shift into a choice of who keeps whom company. **Who notices:** the pair, the doctor (a calmer patient is less likely to break, through mood only), the Log | C#. One look per evening for people in bed and people on watch, inside the talk pass | None. **Take, slice 1** (small, and close to the heart of what radio is for) |
| RN10 | **Habits from hours on the air.** Hours on the radio count (the Framework's `Practice` already counts hours at any kind of thing). With hours come a personal callsign (made as QSL callsigns already are), and a style from traits: the abrasive channel-hog who causes slights, the kind voice who calms a net. A practised operator's traffic is clearer: fewer mishearings on a marginal link | `Practice` and `PracticeRule` (half gain at 40 h) [C]; procedural callsigns (Radio 0.58.0) [C]. Change: a practised speaker's mishearing chance falls (a figure on an outcome, as the rules require: the UI only shows what changes something) | **Lets** an operator grow into the job. **Stops** every voice on the air being the same. **Changes** who the player puts on watch. **Who notices:** listeners (fewer slights from good operators), QSL cards and the Log (callsigns), RN14 | C#. One counter per over, written when the over ends | None. **Take, slice 3** |
| RN11 | **The gossip hour.** Once a day at a set hour the neighbours in reach open the air for news and chat, as the outback's flying-doctor radio network did after its working hours (the "galah session", named for the noisy cockatoo; one secondary source, below). Colonists free to listen gather at the speaker of a station; those away listen on hand-helds. They hear **news from the game's own world**: a settlement destroyed, a faction leader dead, a quest on offer, a trader on the road | The game's party is a joinable gathering (`GatheringWorker`, `LordJob_Joinable_Party`) [C]; where world news can be read from (letters archive, history events): [not read]. Change: a "radio evening" gathering at a station with a speaker: Social recreation for those there, a news line in the Log for each item heard, +1 goodwill per quadrum with each faction that took part [authored, capped] | **Lets** the world feel inhabited. **Stops** news only ever arriving as the player's own letters. **Changes** the station into a place people gather. **Who notices:** the neighbours (goodwill), the radio friend (often there, RN24), hostile listeners if EW15 is built | XML (gathering) + C#. One start per map per day; the news is a short list built once at the hour | None. **Take, slice 4** |
| RN12 | **Broadcast evenings.** A colonist with an instrument, a book or a speech goes on the air for the colony: those with a hand-held on recreation time can listen, a parked vehicle's cab stereo can tune to it (today it plays music only, PV1), and so can Vanilla Furniture Expanded's radios (RT17). A ceremony can be **heard by radio** from a caravan | The cab stereo visit is music only (`VisitWorker_Radio`, the `CabStereo` grant) [C]; rituals' participants and outcomes: [not read]. Change: a listen job as a joy giver (like `JoyGiver_ListenToMusic` patterns); a smaller "heard the ceremony on the radio" memory for those away [authored] | **Lets** people far out share in the colony's evenings. **Stops** a caravan missing every ceremony. **Changes** an artist's or speaker's value. **Who notices:** listeners; neighbours in reach (a good broadcast: goodwill, capped [authored]); a broadcast is loud, so hostile listeners hear it first (EW15) | C# + XML. One over held for the broadcast's length; listeners join through their own recreation pick, at no cost to anyone else | None. **Take, slice 4** |
| RN13 | **Breaks on the air.** Some mental breaks get a radio form when the colonist holds a radio: a **rant on the open channel** (everyone on the net gets a small negative memory); and **the lonely call into the dark**, where a very low colonist calls out to nobody, and **now and then someone answers**: a stranger who becomes a radio friend, or, rarely, asks to join (the game's own wanderer arriving, with that person) | Mental breaks are Defs with a worker and a weight [inferred from the game's `MentalBreakDef`; worker conditions not read]. Change: two breaks, each available only with a radio in touch: an XML break with our worker. The answer is one named roll | **Lets** a break become a story rather than a pause. **Stops** nothing. **Changes** a radio from a neutral item into one that can make a bad day better, or louder. **Who notices:** the net (the rant), a stranger (the call), the storyteller's own wanderer event | XML + C#. Only when a break starts, which is rare | Low (mood only). **Take, slice 4** |
| RN14 | **Silent key.** When a colonist with hours on the air dies, the Log marks them a silent key (radio operators' long-standing word for one who has died; also the Morse sign for the end of a contact), their callsign is retired, and the station may hold a **memorial net**: those who join, at home or away, get a memory that eases grief. Neighbours who worked them send condolences, a card in the Log | `KnowColonistDied` reaches every colonist at once [C]. Change: a memorial net as a gathering (RN11's) with a memory that offsets part of the grief [authored]; condolence cards reuse the QSL card painter (Radio 0.59.0) | **Lets** the colony mourn together across distance. **Stops** nothing. **Changes** a death into something the radio community notices. **Who notices:** the neighbours, the radio friend, the Log | XML + C#. Only on a death | None. **Take, slice 4** |
| RN15 | **Children listen in.** A child who finds a radio free plays at it: listens to the gossip hour, calls the children at a neighbour's settlement, imitates the operator. A little Social learning, a lot of joy | School of the Air and the game's own children's radio talk on our station are built [C]. Change: a child's recreation pick at a free radio | **Lets** children have a radio life of their own. **Stops** nothing. **Changes** little. **Who notices:** the neighbours' children (nothing modelled), the operator (a child hogging the desk) | XML + C#. A recreation pick | None. **Later**: small value |

## Group C: colonists act on what they hear (deepest)

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| RN16 | **A call for help.** A colonist with a hand-held who is downed, bleeding, trapped or under attack far from the others calls for help. Under the standing order "send help" (RN5), the operator sends the nearest able colonist with medicine at once (or a vehicle, if one is near), interrupting their work. Away from home, a convoy's casualty call offers the medevac at once | The game's rescue is a doctor's work scan plus the "needs rescuing" alert [inferred]; `SendNearest` already finds and orders the nearest free colonist [C]; Search and Rescue's jobs are registered through `PhobosSearchAndRescueRole` [C]; the medevac button exists (Framework 0.345.0) [C]. Change: the call makes a "help" over and, with the box ticked, one `SendNearest` | **Lets** a lone worker be saved quickly. **Stops** a downed colonist bleeding out at the edge while everyone hauls. **Changes** whether carrying a radio matters: it does. **Who notices:** the rescuer, the net (an urgent over pre-empts chatter, RN6), hostile listeners who may hear the mayday (EW15) | C#. Only when a colonist is downed or hurt with a radio, an event | **Moderate**: the rescuer may walk into the danger that downed the first. Setting "Colonists go to a call for help" on, the box in RN5 ticked [A]. **Take, slice 3** |
| RN17 | **Sighting reports.** A colonist far out who sees a threat arrive (raiders, a manhunter pack, a predator stalking) calls it in: what, how many, which side. Under the standing order "pass sightings to everyone", **colonists who do not fight stop work and go indoors**, and the guard net hears it first | Raids already arrive with the game's letter, so the player always knows [C]; what the game makes non-violent colonists do near enemies: [not read]. Change: the autonomy is the point: people react before the player does, which matters at speed 3 and on a big map. A report names the reporter, so the Log says who saw it | **Lets** the colony react by itself. **Stops** the cook walking into a raid on the way to the freezer. **Changes** where people work: posts with a view and a radio earn their place. **Who notices:** every colonist in touch; the reporter (they may now be seen) | C#. Once per threat's arrival, never per tick | **Low** (lost work time). Setting on [A]. **Take, slice 3** |
| RN18 | **A call for a lift or a load.** A colonist far out with a full load, or a work party at a far mining site, calls for a truck. A vehicle on a loop or under remote control nearby **diverts** to them, loads, and goes back to its loop | Loops, routes and remote control exist (Framework 0.281.0 onwards: `Remote/Route.cs`, `RouteRule`) [C]. Change: a "call-up" stop a loop may take, once, before resuming | **Lets** trucks serve people, not only stockpiles. **Stops** a miner walking 200 cells with one load. **Changes** how big maps are worked. **Who notices:** the truck's operator (if remote), the loop's timing | C#. Only on a call | Low (a loop runs late). **Take, slice 5** |
| RN19 | **A person as a relay.** When two colonists cannot hear each other (a hill, thick walls, distance) but a third hears both, the third passes the message on: slower, and on a poor link with mistakes. Directed nets work this way in practice: net control relays for stations that cannot hear each other (WICEN's procedures, below) | Relays today are hardware only (`RelayNodes`, `RelayLedger`) [C]. Change: one human relay at most, tried only for urgent traffic (RN16, RN17) when the direct link fails | **Lets** a well-placed colonist hold a spread-out party together. **Stops** an urgent call dying at a hill. **Changes** where a work party stands. **Who notices:** the relaying colonist (interrupted a moment) | C#. Only for an urgent over whose direct path failed: one look at the people already in touch | None. **Later** |
| RN20 | **Take a radio when you go.** Colonists leaving home for long (a caravan forming, a long haul, a far job) pick a hand-held off the shelf and put it back when home, as the game's inventory stock does for medicine | Hand-helds stack ten to a shelf and the Framework's `StackedApparel` takes one off when worn (Radio 0.60.0) [C]; hand-helds draw no power and have no battery [D]; whether the game's inventory stock groups can be extended by XML: [not read] | **Lets** radios go with the people who need them. **Stops** the forgotten radio. **Changes** how many sets a colony builds. **Who notices:** RN3 (only those carrying one answer the roll call) | XML first. No cost: a pick at departure | None. **Take, slice 3**. Batteries and a charging rack are a separate question (the vehicle rule "an accessory uses up something real" is about vehicles; the owner has not said it for hand-helds) |
| RN21 | **Storm drill** (the storm's static on HF is a thing apart, [built in Radio 0.564.0](radio-machine-noise.md#thunderstorms-on-hf)). Before a thunderstorm, a practised operator **unplugs the aerials** (the station goes off the air for the storm), as operators do to protect a station from lightning. A station left plugged in under a tall mast may take a strike, unless the player has built a **lightning arrestor**. After rain, a feedline connector not sealed lets water in: extra loss until someone reseals it | Lightning picks any open standable cell and sets a 1.9-cell fire blast [C]; Realistic Rain already picks the strike cell and Quiet Wonders prefixes the strike [P]. The owner's design lists "neglected feedline degrades" [C]. Change: a strike on the map within the mast's reach may move to the mast (one named roll, by height) by asking for the cell after Realistic Rain has chosen, never instead of it [inferred: needs a read of its prefix]; water in the coax is a loss figure on the feedline that a maintenance job clears | **Lets** weather reach the radio. **Stops** a mast being a free, riskless tower. **Changes** storm days: off the air, or a gamble. **Who notices:** the operator (the drill), the net (silence during the storm), the weather | hook + C#. One look per storm start; one per strike, which is rare | **Moderate** (a station can burn, in weather the player sees coming). Setting on, the arrestor cheap [A]. Water in the coax: **low**, on. **Ask** (it is a new burden) |
| RN22 | **A noise hunt.** A machine about to fail makes radio noise first: hash on the waterfall, a little lift in the noise floor. A practised operator notices, tracks it down, and a repair before it breaks saves the breakdown | Breakdowns are memoryless rolls with no warning [C]; Vanilla Expanded Framework transpiles and Vanilla Gravship Expanded may skip the same roll [P]. **A warning needs our own two-stage breakdown** (a "failing" state first, then the breakdown unless serviced) **in place of the game's roll**, with a skip prefix and a recorded reason; colony noise from a building already works through `RadioNoiseExtension` [C] | **Lets** a radio operator save a generator. **Stops** surprise breakdowns, for players who listen. **Changes** maintenance into something that can be got ahead of. **Who notices:** the operator, the waterfall, the machine's owner | hook (skips a vanilla roll) + C#. A check per machine per 1,041 ticks, as the game's own | **Changes a vanilla behaviour**: by the owner's "vanilla default stands", a setting that starts off [A]. **Record, ask**: the gain is real but it replaces a game rule two other mods touch |
| RN23 | **Tinkerers.** Colonists who love the radio (many hours on the air, a passion for Intellectual or Crafting) spend spare time tuning aerials, raising a wire antenna, or building a compact multi-band square aerial for HF on a small roof. An aerial's match drifts with weather and seasons; tuning brings it back | Antenna upgrades are player builds (`Radio/Upgrades.xml`) [D]. Change: an authored "match" loss on each aerial that drifts up [authored: about 1 dB a season] and a tinkering recreation that resets it | **Lets** enthusiasts improve the station by themselves. **Stops** nothing. **Changes** who the station is good for. **Who notices:** the link budget (a small margin), the Log | XML + C#. One drift step per aerial per season; tinkering is a recreation pick | None. **Later** (a figure players will barely feel unless margins are tight) |

## Group D: the world answers back (deepest)

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| RN24 | **Friends with lives.** A radio friend has a life: news of their settlement (raided, at war, a wedding), troubles, small requests (medicine, a part). They **call first**. They may visit with their faction's visitors, **flee to us** when their settlement falls (arriving at the gate as the game's own wanderer, the same person), or go quiet: "not heard from" before word of their death arrives | A radio friend is a world pawn with hours and a lost-friend memory; it never acts [C]. Requests can reuse the contracts' quest pattern (`QuestScriptDef PhobosVehicleContract`) [C]. Which world events the game records for a settlement: [not read]. Change: a weekly look per friend [authored] that picks one thing from their faction's real state | **Lets** a long radio friendship pay off in a story. **Stops** the friend being a mood number. **Changes** why a colonist keeps chatting. **Who notices:** the friend's faction (goodwill on a request met), the colonist, the colony (a refugee who is already a friend) | C# + XML. One look per friend per week; most do nothing | Low (a request turned down costs a little goodwill). **Take, slice 4** |
| RN25 | **The regional net.** When our station hears two factions that cannot hear each other, it can **relay for them**: a neighbour's call for help passed to an ally, a trade request passed on. Goodwill with both, at the price of an operator's time and channels | Our relays carry only our own traffic [C]; faction reach is cached (`FactionDoctors.ReachFor`, 2500 ticks) [C]. Change: a relayed call is a neighbour-call kind with two factions | **Lets** a well-placed station become a hub. **Stops** nothing. **Changes** where a station is worth building. **Who notices:** both factions, raiders who hear a busy hub (EW15) | C#. On an existing neighbour call only | None. **Later** |
| RN26 | **The trade net.** At a set hour, settlements in reach call out what they want and what they have too much of. Those listening log it; the player sees who has what without the comms console, and a standing order may ask a trader in | Trader calls exist (Radio 0.53.0) [C]; how a settlement's stock is made: [not read] | **Lets** the player plan a caravan. **Stops** blind trips. **Changes** what radio reach is worth: market knowledge. **Who notices:** the factions (a trader comes) | C#. Once a day per map | None. **Later** |
| RN27 | **The road channel.** Convoys hear oncoming travellers (other factions' caravans near on the world map, settlements on the route) on a common road channel, as Australian truckies use UHF CB channel 40 (below): an ambush ahead, a road snowed in, a bog | The ambush warning counts reach home (EM44, `RoadDangers`) [C]; the snow forecast (EM16) and bogging (EM43) exist [C]. Change: other travellers within reach are a second source for the same warnings | **Lets** a convoy far from home still hear of danger. **Stops** relying only on a home station. **Changes** the value of a convoy's own radio. **Who notices:** other factions' caravans | C#. On the convoy's existing road-work look (a tenth of a game hour) | None. **Take, slice 5** |
| RN28 | **The weather net.** Neighbours report the weather coming: a cold snap, a heat wave, a flare. The more neighbours in reach, the earlier the warning. A **space weather bulletin** warns of a solar flare before it starts | Our raid hold already holds a storyteller incident and re-queues it (`Patch_Storyteller_TryFire_RaidWarning`) [C]; Vanilla Expanded Framework also prefixes `Storyteller.TryFire` [P]. Change: the same hold for weather incidents, a few hours, with a letter. Links EM16 (snow forecast) and RD28 (weather radar) | **Lets** the player prepare. **Stops** nothing. **Changes** what a station is for in a harsh biome. **Who notices:** the neighbours who warned (a thank-you check-in) | C#. On an incident firing only | None. **Take, slice 5** |
| RN29 | **Distress calls and strangers.** Some of the game's own stranger events (a refugee chased by raiders, a pod crash, a traveller asking to join) are **heard on the radio first**, if someone is listening (RN4): an earlier choice, and with two stations or a direction-finding set (EW12), where they are | The owner's design: "overheard distress calls, located by direction finding" [C]. Which game quests and incidents carry a stranger: [not read]. Change: additive (heard earlier), never gating the game's event | **Lets** radio reach and a watch pay off in people. **Stops** nothing. **Changes** night watches. **Who notices:** the stranger, their pursuers | C#. On those events only | None. **Take, slice 5** |
| RN30 | **Overheard raiders.** When raiders with radios approach (industrial or higher, EW17), a colonist listening on a band they use hears their chatter: on a clear link their number and side; on a poor one "something is coming". **One hold per raid** (RD7's rule) | Raids carry no origin; the nearest settlement stands in (as EM5 does) [C]; listeners are already computed for traders (`RadioDiplomacy.Listeners`) [C]. Change: the reverse path, their radios heard by ours | **Lets** a watch at the radio give warning. **Stops** nothing. **Changes** the guard's day. **Who notices:** the raiders (with EW15, they hear us too) | C#. Once per raid | None for the player. **Take with EW17** |
| RN31 | **Guests and prisoners.** A guest calls home (goodwill with their faction). **A prisoner who gets hold of a radio calls their people**, who come sooner | Hospitality's guests and the game's prisoner code: [not read] | **Lets** guests' factions grow closer. **Stops** a careless armoury. **Changes** where radios are kept. **Who notices:** the guest's or prisoner's faction | C#. On a pick-up only | Guests: none. **Prisoners: high** (a raid). Setting off [A]. **Later** |
| RN32 | **Each settlement's own kit.** A faction's radio follows its tech level and kind: none for tribes and medieval towns; VHF, UHF and HF for industrial settlements; everything for spacers; the Empire's licensed bands. Outposts and mining sites carry less | One authored set for every industrial-or-higher settlement [D]. Change: a table by tech level and faction kind, in XML | **Lets** HF reach settlements (today it cannot) [inferred]. **Stops** one radio for the whole world. **Changes** every row in this group: who can be heard depends on who they are. **Who notices:** every faction | XML (a Def on the faction or its kind). The reach cache stays as it is | None. **Take, slice 4**: groups D's rows grow from it |

## Group E: the harsh side

The owner's view: balance sets the default, not the ceiling, and a punishing mode is welcome as a choice (19 Nov 2026). These rows
are for that mode. Each starts off.

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| RN33 | **Orders travel by radio.** Out of reach, a caravan or a work party does not get the player's new orders; it follows **standing orders** chosen when it left (carry on, come home, hold), as a remote vehicle does on a lost link | Lost-link choice per vehicle exists (hold by default) [C]. Which caravan and pawn orders would be held, and how a player is shown it: a large design, not read | **Lets** distance be a real thing. **Stops** the player steering every caravan from afar. **Changes** everything about caravans | hook + C#. Large | **High** (a caravan cannot be recalled). Setting off. **Record only** |
| RN34 | **News travels by radio.** A colonist away and out of touch hears of a death (or a wedding, a birth) only when back in touch or home | The game gives every colonist the thought at once, everywhere [C]; Altered Carbon 2 may skip the same method [P]. Change: our own hold of the thought for those out of touch, given on the first roll call that reaches them | **Lets** an away party carry on unknowing. **Stops** nothing. **Changes** when grief lands | hook + C#. Only on a death | Low, but it changes a vanilla behaviour: setting off [A]. **Later** |
| RN35 | **Radio silence.** An order on a station: no chatter, no broadcasts, short calls only. Colonists miss their chats (mood), and in return hostile listeners hear nothing | Being heard has no consequence until EW15 or RD17 is built [inferred]. Change: one switch that every over checks | **Lets** a colony hide. **Stops** nothing until listening raiders exist. **Changes** wartime life. **Who notices:** hostile listeners | C#. One flag | None. **Only with EW15** |

## Group F: wonder

Short entries, each for later. They give enthusiasts something to do by themselves.

| # | Row | Reads → changes | Kind and cost | Lean |
| --- | --- | --- | --- | --- |
| RN36 | **The band is open.** When the HF forecast shows a rare opening, radio lovers drop their recreation to work it: far contacts, QSL cards, awards | The forecast exists, in dev mode only (`HfForecast`) [C] | C#; hourly, as the forecast is | With skywave (HF slice 2) |
| RN37 | **Field day.** Once a year colonists set up portable stations on emergency power at a camp spot and count contacts for a day, as clubs do in the American Radio Relay League's Field Day (below). Tests the kit; mood and skill | Camps and portable kit exist [C] | XML (a gathering) + C#; once a year | Later |
| RN38 | **Fox hunt.** A hidden transmitter on the map; colonists find it for fun, and learn the direction finding they will use against raiders (EW12). Radio orienteering has international rules (IARU Region 1, below) **Built 30 Dec 2026** ([as built](../signals-and-defence/signals-intelligence-slices.md#the-fox-hunt-si-s43-rn38), Radio 0.611.0) | DF is EW12, not built [C] | C#; a recreation | With EW12 |
| RN39 | **A pass overhead.** An orbital trader or a gravship passes in reach for a few minutes; children ask it questions for a large learning boost, as school contacts with the International Space Station do in a ten-minute pass (ARISS, below) | Orbital traders come through the comms console [inferred] | C#; on the trader's arrival | **Built for trade ships** in 0.182.0 ([as built](radio-orbit-gear.md#slice-4-as-built-radio-framework-01820-4-dec-2026)); a gravship passing over is not |
| RN40 | **A beacon.** An unattended low-power beacon; colonists log who hears it, which maps the band | — | XML + C# | With skywave |
| RN41 | **The hydrogen line** ([its own record](radio-hydrogen-line.md) since 3 Dec 2026). A dish at a radio-quiet site listens to the galaxy at 1420 MHz; research is faster while the colony's own noise stays low | Noise is per map (`NoiseService`) [C]; microwave is Phase 3, not built | C#; on a change of noise only | With microwave |
| RN42 | **Tracking collars.** Collar a tame or wild animal; find it again by direction finding **Left out** by the owner, 30 Dec 2026 ([why](../signals-and-defence/signals-intelligence-slices.md#tracking-collars-si-s44-rn42)) | — | C# | With EW12 |
| RN43 | **The signal that should not be there.** With Anomaly only: a voice at night on a dead band, a numbers station, a call from someone who died | — | XML + C# | Later; Anomaly only, setting off |

## Risks and their settings

Grades are the agent's proposals until the owner confirms them; defaults follow them.

| Behaviour | What the player can lose | Grade | Its setting and default |
| --- | --- | --- | --- |
| RN3 missed ally check-in | A little goodwill, seen coming | Low | With the roll call; on |
| RN4b built calls need a listener | A raid warning or a neighbour's call | Moderate | **No setting** [O]: the remedy is kit (repeaters, relays, the selective call) |
| RN7, RN13 slights and rants | Mood | Low | None needed |
| RN16 colonists go to a call for help | A rescuer hurt by the same danger | Moderate | "Colonists go to a call for help", on |
| RN17 non-fighters take cover | Work time | Low | "Colonists take cover on a sighting", on |
| RN21 lightning on masts | A station damaged or burnt, in visible weather | Moderate | "Lightning finds tall masts", on, with a cheap arrestor |
| RN21 water in the coax | A little reach, slowly | Low | On |
| RN22 failing machines warn | Nothing lost; it changes a vanilla rule | (vanilla change) | Not built: record only [O] |
| RN31 prisoners call home | A raid | High | Off |
| RN33 orders by radio | A caravan out of reach of orders | High | Off |
| RN34 news by radio | Nothing; grief comes later | Low (vanilla change) | Off |

## Where the code would go (agent's default)

- **The talk pass and overs**: `src/PhobosRadio/Services/RadioTalk.cs`, ticked from the radio's existing game component hub
  (`GameComponent_RadioAdvice`, hourly and 60-tick branches) on its own 250-tick branch.
- **Reasons to talk as Defs**: a `RadioTalkDef` with a worker class, modelled on `PhobosVehicleVisitDef` and its `VisitWorker`, so
  other modders add a reason in XML. Chatter, the evening call, company at night, the gossip hour and the broadcast are each one Def.
- **Talk at a distance**: `LifeAboard.Chat` moves to the Framework core as one helper both mods call (the core rule: generic code goes
  there with its first second user).
- **Nets and urgency**: new `ChannelKindDef`s with `preempts`; membership in `RadioNet`'s recompute.
- **Standing orders**: saved on the station's comp; a window that presents, and one service call per box.
- **Reused as they are**: `RadioSeats`, `IRadioDeskCall`, `RadioAdvice.InTouch` and `NearestDesk`, `FactionDoctors.MakePerson` and
  `ReachToTalk`, `RadioLog.Add`, `RadioQsl.Worked`, `RadioDiplomacy.Listeners`; the Framework's `Practice`, `Logbook`, `SkillLifts`,
  `SendNearest`, `WorkTypeSeeding`, `WorldPlaces` and `PhobosSearchAndRescueRole`; the `Humanlike_PreMain` think-tree tag as D'thorga
  Medical's dosing uses it; the game's own gatherings for RN11, RN12 and RN14.
- **Seen in play**: every row built gets its `Seen.Note` key and test row, as the shared rules ask.
- **Other games**: talk at a distance, reasons as data and standing orders are not RimWorld ideas. A next game would need its own
  "who is in touch" answer and its own social memories; the rest is data.

## An order of slices (agent's lean)

1. **The air is alive**: RN1, RN2, RN6, the talk pass, RN7, RN8, RN9. Colonists talk, and the lamp shows it. Measured first.
2. **The operator decides**: RN4 and RN5. The autonomy lever. **Built, Radio 0.73.0.**
3. **Acting on what is heard**: RN16, RN17, RN10, RN20. **Built, Radio 0.76.0.**
4. **The world answers**: RN32 first, then RN24, RN11, RN12, RN13, RN14. **Built: RN32 in Radio 0.77.0, the rest in 0.80.0, with the first forms of word of mouth (RN44, RN45).**
5. **Word of mouth** (the owner's direction of 29 Nov 2026): RN45's held warning, RN46, RN47, RN48, RN49. **Built, Radio 0.81.0.**
6. **The network**: RN3, RN18, RN27, RN28, RN29; RN30 with EW17. **Built: RN3, RN28, RN29 and RN30 in Radio 0.82.0; RN18 and RN27 in Radio 0.83.0 with Framework 0.387.0.**
7. **The rest**, as the owner picks; group E and the vanilla changes only on the owner's word.

## As built (Radio Framework 0.63.0, 28 Nov 2026)

Slice 1, on the owner's word ("Shall we get started with Slice #1?"). Only what differs from the
rows above is written here; what the version delivered is in the radio's changelog.

- **One setting**, *Colonists talk on the radio by themselves*, on (no risk: mood and the social log only, the agent's grade). Off, the
  radio is as before, the lamp's rhythm included.
- **RN1, overs**: a short list of overs live now (`RadioAir`), pruned as each ends, rather than a ring of the last 64. **The lamp no longer
  falls back to the old rhythm for a colonist's hand-held** [A]: on the local voice net it is keyed only while its colonist really talks,
  in an over or in any radio job that was already a call (a radio friend's chat, a neighbour's call, a faction call, a lesson, advice), the
  two taking turns of 60 ticks. Orders, pictures and the guard net keep their mode's rhythm. A station's inspect text says who is on the
  air through it. This is a change from the row, which kept the rhythm as a fallback: the row's own "stops the lamp lying" asked for it.
- **RN2 and RN6, nets and urgency**: two nets only for now, home (local voice) and **guard**, a new channel kind for a drafted colonist's
  hand-held, served before home and pre-empting it. Named work-party and convoy nets, renaming and moving radios between nets are not
  built; nor are the urgent kinds, which come with slice 3's calls for help and sightings.
- **RN7, chatter**: as designed. The misheard chat gives the game's own slight memories ("Slight", the insult's if another mod removed it),
  through the Framework's new shared helper `Phobos.Framework.Mood.TalkApart`, which the vehicles' chat aboard now uses too. A chat gives
  each 0.02 Social recreation [A].
- **RN8, the evening call**: to colonists **in a caravan on the world map** only (on foot or in vehicles), through the existing reach home
  (`RemoteReach`), never by Morse; colonists on another map are not called yet. The caller is not in bed. **No queue at the desk**: a
  desk with no channel hangs up at once, which counts as "couldn't get through", as does a caravan with a hand-held but no reach.
- **RN9, company**: "in bed" means the game says they should rest (`HealthAIUtility.ShouldSeekMedicalRest`); "working alone at night"
  means a job from work, with nobody within 12 cells. The companion is the awake colonist, not in bed, whom they like best (both opinions at
  least 0); with none, the radio friend, whose hours grow by the night's company. **Dozing off at the desk is not built.**
- **Cost, as designed**: a look every 250 ticks at up to 8 colonists a map, reading the net's last pass; the evening calls search each
  caravan's reach home once a day. **Not yet measured with `perf.py`**; the owner's colony is to be measured, asking first.
- **Not saved** [A]: when each colonist last had company and when each one away was last called, so after a load someone may have company
  twice that night. A call in progress is saved with the caller's job.

## As built (Radio Framework 0.73.0, 28 Nov 2026): slice 2, the operator decides

RN4 (with RN4b) and RN5, on the owner's card of 28 Nov 2026 (slices for the night: "Life on the air, slice 2"). Test rows
804 and 805. Every choice below not in the rows is the agent's [A], for the owner to revise.

**What it lets, stops and changes, and who notices** (the four questions): it **lets** a night watch at the radio matter, and lets the
colony answer neighbours and ask a trader in while the player is elsewhere; it **stops** an empty radio room hearing every call; it
**changes** the colony's day (someone keeps watch, or the selective call is fitted); **who notices**: the neighbours and allies who called
(a missed neighbour tries once more; a missed ally's warning is a raid that comes unannounced), the on-call colonist (woken, with the game's
own "disturbed sleep"), and the Log.

**Cost, stated before building** (the radio's performance rule):

- **Who is listening** is one look over a map's free colonists (their job, whether awake, whether their radio is served: reads of what the
  net already holds, no link sums), kept 250 ticks and worked out only when something reads it: a station's inspect text while selected,
  the radio-watch work's look for work, or a call coming in (which always looks afresh). Nothing runs per tick, and a colony nobody
  selects and that no call reaches costs nothing.
- **Standing orders**: answering a neighbour rides the neighbour's call (about once a fortnight). The trader order looks once a game day
  per home map, at the map's 10:00, reading the colony's silver count (which the game keeps) and the allies in reach (the reach search
  already kept an hour).
- **The watch job** looks at whether it is still wanted every 250 ticks of the watcher's stint, from the same kept answer.
- **Not yet measured with `perf.py`**: owed with slice 1's measurement, asking first.

**RN4, radio watch, as built:**

- **Who listens** [A]: a colonist at a station's desk (on radio watch, working the console for vehicles, or on a call at the desk), awake;
  or an awake colonist, not drafted (a drafted colonist's hand-held is on the guard net), able to hear, whose hand-held is in touch with
  the colony's stations, directly or through a vehicle's cross-band ([the cross-band last hop](../radio/radio-advice-and-relays.md#as-built-radio-0250-27-nov-2026-the-cross-band-last-hop);
  [in touch through a vehicle](../radio/radio-advice-and-relays.md#as-built-radio-0340-27-nov-2026-in-touch-through-a-vehicle)). Colonists away
  from the map do not count. The owner's remedy for a missed call is kit [O]: a hand-held in touch anywhere the stations reach, through
  [a repeater or relay](../radio/radio-advice-and-relays.md#two-kinds-by-physics-o), makes its wearer a listener.
- **A new work type, Radio watch** [A]: a colonist with it keeps watch at a station's desk when nobody else is listening, for an hour at a
  time, and leaves when someone else is listening again or a vehicle needs the console. Low in the work list (below most work), and
  **not started for colonists already in a save** [A]: the player chooses who keeps watch. New colonists start it as the game starts any
  work type.
- **The selective-call upgrade** [A]: a cheap fitting for the base station and the radio terminal (5 steel, 1 component, Local radio
  research). With it, a call nobody hears wakes **the on-call colonist**: the one asleep on the map, able to hear, with Radio watch
  ticked, at its highest priority. They wake with the game's own "disturbed sleep" memory. With nobody on call, the call is missed.
  Real basis: selective calling (Selcall) on HF and VHF sets, which rings one radio by its code; common operating practice, **unverified
  here** (no primary source read for this record).
- **Calls that need a listener (RN4b, no setting [O])**: a neighbour asking for a colonist, and an ally's raid warning. A missed
  neighbour **tries once more after 3 hours** [A, authored]; a missed raid warning is a raid that comes as the game sends it. Each heard
  or missed call goes in the Log with who took it and how. **The raid warning's part lands with Radio 0.74.0**: its one line sits in
  a file another session (the radar's slices) was reworking in the same tree, so that session carries it in its commit; until then an
  ally's warning is heard as before.
- **Figures** [A, authored]: 3 hours before a missed neighbour tries again, a watch stint of an hour, and the trader order's look at
  10:00. They are named constants in `RadioWatch` for now, not rules-Def fields, because the rules file held the radar session's
  unfinished lines; they move into the rules Def when it is next touched.
- **The station's inspect text** names who is listening, or that nobody is and calls will be missed, or who the selective call would
  wake.

**RN5, standing orders, as built:**

- **A Standing orders button on each station** opens a small window of tick boxes, saved on the station; a box ticked on any working
  station of the map counts [A]. Each order is carried out by whoever is listening, and logged with their name.
- **Answer neighbours who ask for help**: on by default (low risk: an hour of a colonist's time, for goodwill). The best colonist goes on
  the radio at once, as the letter's "yes" sends them, with a message instead of the letter.
- **Ask an allied trader in when the colony's silver is over an amount** (the game's own number box, 2,000 to start, in steps of 100): off
  by default (moderate risk: goodwill each time, and a hostile listener may waylay the caravan). Once a day at the map's 10:00 the one
  listening asks the first ally in reach that can send one, with a caravan kind of theirs picked at random, through the same request the
  call menu makes. Never while a trader asked for by radio is still on its way.
- **Not built yet**: sending help to a call for help and passing a sighting on (they come with slice 3's calls, RN16 and RN17), sending the
  medevac to a convoy's casualty (convoys do not report casualties yet), and keeping the roll call (RN3, slice 5).
- **No new mod setting**: the orders are the station's own, as the owner's answer to RN4b leaves the listener rule without one.
- **Icon owed**: the Standing orders button borrows the radio's signal icon until one of its own is drawn.

## Slice 3, acting on what is heard (Radio Framework 0.76.0, 28 Nov 2026)

RN16, RN17, RN10 and RN20, with RN6's urgent kind, on the owner's card of 28 Nov 2026 (slices for the night: "Life on the air, slice
3"). Written before building, with its cost, as the radio's performance rule asks. Every choice below not in the rows is the agent's
[A], for the owner to revise.

**What it lets, stops and changes, and who notices** (the four questions): it **lets** a colonist alone at the edge of the map be saved
by their radio, and lets the colony react to a threat before the player does; it **stops** a downed miner bleeding out unheard and the
cook walking into a raid; it **changes** whether carrying a radio matters (it does) and who the player trusts on the air (the practised
voice); **who notices**: the rescuer, sent from their work; every colonist in touch, who hears a sighting and, if they do not fight, takes
cover; the net, where an urgent over takes a channel from chatter; the Log, which names who called, who heard and who went; and the radio's
QSL side, where a practised colonist gets a callsign of their own.

**Cost, stated before building** (the radio's performance rule):

- **The urgent look**: every 250 ticks [authored], offset from the talk pass, for each map with a working station. One walk over the
  map's free colonists reading flags the game already keeps (downed, the bleed rate it caches, the tick they were last hurt); nothing else
  unless one is in trouble. With nobody in trouble and no hostile on the map, that walk is all it costs.
- **A call for help**, only for a colonist in trouble with a radio: one look at whether anyone of the colony is near (the free colonists),
  one read of the net's last pass, then, when heard, one search for the nearest colonist who can help and for a bed (the game's own
  searches, once per call).
- **A sighting**, only while the game's own list of things hostile to the colony is not empty and holds a group not yet reported: the
  colonists in touch (from the net's last pass) against at most 30 members of each new group, a distance first and a line of sight only
  within 40 cells, stopping at the first who sees one. Once a group is reported it costs nothing more. Each colonist taking cover searches
  at most 200 regions of the map once for a room indoors; while sheltering, one look every 250 ticks at whether the threat is gone.
- **Hours on the air (RN10)**: one addition to the Framework's practice record when each over ends; the callsign is worked out from the
  colony's place when shown, never saved. The traits and practice change one figure in a chat's existing roll.
- **Take a radio (RN20)**: nothing of ours runs. The game's own inventory stock (its "carry medicine" rule) picks the set up, at its own
  look every 6,000 to 9,000 ticks per colonist.
- **Not yet measured with `perf.py`**: owed with slices 1 and 2, asking first.

**RN6, the urgent kind**: a new channel kind, **urgent**, served before the guard net and the home net, and taking a channel from colonists
talking at home when a station is full, as the guard net does. A colonist's hand-held is on it while they are in an urgent over (a call for
help, a sighting). A station full of the kinds it cannot take from (orders, the guard) makes the call wait: it goes when a channel frees,
and the Log says it waited; it is given up when its over ends unserved, and tried again an hour later if the trouble lasts.

**RN16, a call for help, as designed**:

- **Who calls** [A]: a colonist awake, able to talk, with a hand-held in touch with the colony's stations (worn or in the pack, directly or
  through [a repeater, relay or a vehicle's cross-band](../radio/radio-advice-and-relays.md#as-built-radio-0250-27-nov-2026-the-cross-band-last-hop)),
  with **no other able colonist within 12 cells**, who is **downed** (and not in a bed), **bleeding badly** (the game's bleed rate at
  least 0.3 a day [authored]) or **hurt in the last 250 ticks** (under attack). Trapped is not built. Once for each spell of trouble.
- **Who hears**: the call needs a listener, as every call does since slice 2: someone at a desk, an awake colonist on a hand-held, or the
  colonist the selective call wakes. Missed, it is logged as missed and tried again an hour later if the trouble lasts.
- **Who goes** [A]: with the setting **"Colonists go to a call for help"** (on: moderate risk, the rescuer may walk into the same danger)
  and the standing order **"Send help to a call for help"** ticked on a station (on), the nearest colonist who can doctor, is not drafted
  and is free to be ordered goes at once, putting their work aside: to carry a downed caller to a bed (the game's own rescue), or to tend a
  bleeding one with the best medicine to hand (the game's own tending). Nobody is sent to someone already being helped or in bed, nor
  for a colonist only under attack: that is the player's fight. A vehicle, and the medevac for a convoy's casualty, are not built.
- **Who notices**: the player by a message naming the caller, the listener and the rescuer; the Log; the net (the urgent over).

**RN17, sighting reports, as designed**:

- **What is seen** [A]: a group of the game's active threats to the colony arriving on the map: raiders (one group per raid, by the
  game's own grouping of them) or animals gone manhunting (one group while any are). A predator stalking someone is not built.
- **Who reports**: the first colonist in touch on a hand-held, awake and able to talk, who has a member of the group in sight within 40
  cells [authored]. Nobody with a radio sees it, nobody reports it. Once per group, not saved: after a load a group still on the map may
  be reported once more.
- **What they say**: how many, who, and which side of the map they are on (by the compass, from the map's middle). Heard by everyone in
  touch: a sighting is said to the whole net, so it needs no listener at the desk [A]. It is an urgent over (RN6).
- **What the colony does**: with the setting **"Colonists take cover on a sighting"** (on: low risk, lost work time) and the standing
  order **"Pass sightings to everyone"** ticked (on), each colonist in touch who does not fight (cannot do violence, or carries no weapon
  [A]), outdoors, not drafted and free to be interrupted goes to the nearest room indoors and stays an hour [authored], or until no threat
  is left on the map. The game's own letter for the raid still comes; this does not replace it.
- **The radar's warning is untouched**: a raid the radar holds is not on the map, so it cannot be sighted; a sighting never releases or
  shortens a hold (Radio 0.74.0, `RaidHolds`).

**RN10, habits from hours on the air, as designed**:

- **Hours**: each over a colonist is in (talking or answering) adds its length to their hours on the air, in the Framework's practice
  record, when it ends. Calls made at a desk by job (a neighbour's call, advice) are not counted yet [A].
- **A callsign of their own** at 12 hours on the air [authored; the Framework's "regular" figure], worked out as the colony's QSL
  callsigns are, from the colony's place and the colonist: shown beside their name in the radio's messages, its Log and a station's "on
  the air" line. The Log marks the day they earn it.
- **Style from traits** [A]: an **abrasive** colonist on a clear link still turns one chat in five into a slight (the channel-hog's named
  roll); a **kind** colonist in a chat makes a misheard one pass off as an ordinary chat, never a slight.
- **Practice**: the chance a chat on a faint link is misheard falls with the starter's hours, to 70% of the rules' figure at 40 hours
  and towards 40% with many more [authored].

**RN20, take a radio when you go, as designed**: XML first, as the row asks. A new **inventory stock group, the hand-held radio** (the VHF
and UHF sets; the HF manpack is left out, too heavy for it [A]), at most one, none by default [A], set per colonist in the Assign tab's new
**Carry radio** column beside the game's "Carry" medicine column (the game's column draws medicine alone, so the radio has its own). A
colonist set to carry one picks it off the shelf by the game's own rule and keeps it in their pack, where it works as a worn one (Radio
0.67.0), so it goes with them in a caravan. **Putting it back when home is not built**: the game's stock keeps it carried, as it keeps
medicine.

**As built, where it differs or adds** (Radio 0.76.0):

- **Built as designed above.** Two dev actions help the test rows: **Call for help now (selected)** (a colonist in no trouble calls as
  under attack, which sends nobody) and **Sightings: look again now** (forgets what this map has had reported).
- **The Carry radio column** is a picture of the chosen set (a menu of VHF and UHF) and a count button (a menu of 0 and 1), the radio's
  own way of drawing a choice, beside the game's own Carry column.
- **A missed call for help** goes in the Log as any missed call does, and is tried again an hour later if the trouble lasts. A colonist
  may call again sooner only for worse trouble (under attack, then bleeding, then downed).
- **Slice 2's three figures** (the retry, the watch's hour, the trader order's hour) moved into the rules Def, as slice 2 promised.
- **Icons**: nothing new needs one; the column reuses the hand-helds' own pictures.
- **Not yet measured with `perf.py`**: owed with slices 1 and 2, asking first.

## Slice 4, the world answers (Radio Framework 0.77.0 and 0.80.0, 29 Nov 2026)

RN32, then RN24, RN11, RN12, RN13 and RN14, on the owner's word of 29 Nov 2026 ("Yes, Life on the Air, Slice #4, please"). Written before
building, with its cost, as the radio's performance rule asks. Every choice below not in the rows is the agent's [A], for the owner to
revise. RN32 ships alone in 0.77.0, as it changes what is already built; the other five share their news and their evenings and ship
together in 0.80.0.

**What it lets, stops and changes, and who notices** (the four questions): it **lets** the world beyond the colony talk back: a friend
calls with news, the neighbours gather on the air in the evening, a colonist's broadcast reaches the caravan, a death is mourned across
the air; it **stops** one radio for every town, and a radio being only a tool; it **changes** who can be heard (by who they are) and why
colonists keep chatting; **who notices**: every faction (by its kit), the radio friend and their faction, the neighbours in reach
(goodwill), colonists at home and away (memories), and the Log.

### RN32, each settlement's own kit (built, Radio 0.77.0)

- **One answer** to "does this faction keep a radio, and which": `SettlementRadios`, read by every reach to a settlement: faction calls
  and the comms console's reach, other factions' doctors and mechanics, radio friends, neighbours' calls, the trader order, hostile
  listeners and rare stations. The kits are Defs (`SettlementRadioKitDef`, `SettlementKits.xml`), so a modder gives a faction its own. From Radio 0.137.0 a kit's
  `mainRadio` is the stronger set of the faction's [main station](radio-hf-planet.md#morse-and-main-stations).
- **The kits** [A, authored]: **none** for tribes and medieval towns (as before: they already had no doctors, friends or calls); the
  **industrial** base station as before (50 W, 20 m mast, VHF, UHF and the two HF bands); a **spacer** set for spacer, ultra and archotech
  towns (100 W, 30 m, a quieter receiver, 6 dBi, every band including the aviation bands); and the **Empire's** (with Royalty: 250 W, 40 m),
  for "the Empire's licensed bands". A kit naming a faction wins over its tech level. Outposts and mining sites are not settlements in the
  game, so "they carry less" is not built.
- **What may follow** [O, 4 Dec 2026]: each town with a mix of its own, not each kind of faction: [a living region](../world/living-region.md#a-each-town-its-own-mix). Design only.
- **What changes for a colony already playing**: a **hostile tribe or medieval town can no longer overhear** a trader request (before, any
  hostile settlement in reach could); **spacer and higher towns are heard further and hear further**, and the Empire's furthest. Tribes
  and medieval towns were already out of reach of every call, friend and doctor, so nothing they gave is taken away.
- **Risk** [A]: low. A colony loses only an ambush its tribal enemies could make, and gains reach to advanced towns. **No setting.**
- **Cost**: nothing each tick. A faction kind's kit is picked once and kept (Defs never change in play); each kind of set is made once.
  The reach searches are as before.

### RN24, friends with lives (0.80.0)

- **A weekly look per friendship** [A], spread over the week by colonist. With the friend's faction **defeated** (no settlement left), the
  friend **flees to the colony** half the time [A]: they arrive at a home map's edge and join, with a letter; otherwise the friendship is
  lost, as before. With the friend **dead**, the colonist first has **"not heard from"** them (a Log line and a message), and the loss two
  days later [A]. Otherwise, half the weeks [A], **the friend calls first** with news from their faction's real state: a new leader since
  their last call, a hostile faction with a settlement within 10 tiles of their nearest one [A] (troubles), or else a line of everyday news
  (`RadioFriendNewsDef`, agent-authored, for the owner to review). The call needs a listener (slice 2): the colonist on a hand-held in touch,
  else whoever is listening at home, who passes it on. Heard, it gives the colonist the chat's own memory at the friendship's stage.
- **Not built**: small requests (medicine, a part), and visits with their faction's visitors.
- **Cost**: the hourly friendship look already walks the friendships; one in 168 is looked at each hour. The news reads the faction's
  leader and the world's settlements within 10 tiles of one, once a week per friend.

### RN11, the gossip hour (0.80.0)

- **At 18:00** [A, authored] on each home map with a working station and at least one faction in reach (the reach kept an hour), the air
  opens for an hour. **The news is built once, at the opening** [A], up to three items from the game's own world: a quest on offer, a
  settlement gone since the last evening, a faction with a new leader, another faction's caravan within 10 tiles; with none, a line of
  everyday news. Each item is a Log line.
- **Who joins**: a colonist picking recreation in the hour goes to the nearest working station and listens there (a gathering at the
  station's speaker), or, with a hand-held in touch, listens where they stand [A]. It is the game's recreation, Social, not a gathering
  the game schedules (simpler than the game's party, which needs a spot and a lord [A]).
- **Goodwill**: each faction in reach at the opening gains 1 goodwill, once a quadrum at most [A, authored].
- **Cost**: one look per home map per game hour (the hourly hub); the news is one walk over the quests, the factions and the world's
  caravans, once a day. Listening is the game's own recreation pick.

### RN12, broadcast evenings (0.80.0)

- **A colonist with Artistic or Social at 6 or more** [A], on recreation between 17:00 and 22:00, at a working station's desk, may go on
  the air for the colony, once a day per map [A], for two hours [A]. While they are on, colonists with a hand-held in touch may pick
  **listening** as recreation where they stand; the broadcaster's skill sets how much it lifts them [A]. When it ends, colonists **in a
  caravan the colony's stations reach** get a small "heard the broadcast" memory [A].
- **Not built**: neighbours' goodwill for a good broadcast, ceremonies heard by radio, and the cab stereo or other mods' radios tuning in.
  All three are in the design of [a whole radio station](../radio/radio-broadcast-station.md), which has this evening as its first rung.
- **Cost**: the game's recreation pick asks two cheap questions (the hour, whether today's broadcast is done); the caravans' reach home is
  searched once when a broadcast ends.

### RN13, breaks on the air (0.80.0)

- **Two minor mental breaks** (the game's own breaks, as Defs), each only for a colonist with a hand-held in touch: **a rant on the open
  channel** (every other colonist in touch on the map gets a small bad memory [A]) and **the lonely call** (a very low colonist calls out
  to nobody). Each then wanders sadly, as the game's sad wander. The lonely call is answered one time in four [A]: by a new radio friend
  (when they have none and a faction is in reach); and one time in thirty [A] a stranger heard it and comes to join (the game's own
  wanderer joining).
- **Cost**: only when the game picks a break, which is rare.

### RN14, silent key (0.80.0)

- **When a colonist with a callsign of their own dies** (the rules' hours on the air, slice 3), the Log marks them a silent key, with
  their callsign. **The memorial net** is held at the next 18:00 on each home map with a working station [A]: every colonist then in touch,
  at home or in a caravan the stations reach, gets a memory that eases part of the grief [A, authored]. Up to three factions in reach send
  **condolences**, a Log line each [A].
- **Not built**: a condolence card painted as a QSL card is.
- **Cost**: the hourly hub looks at the colonists with hours on the air (the practice record's few) for a death not yet marked; the
  memorial is one walk at one hour.

### As built (Radio Framework 0.80.0, 29 Nov 2026)

RN24, RN11, RN12, RN13 and RN14 as designed above, with the first forms of RN44 and RN45 ([word of mouth](#group-g-word-of-mouth-where-there-is-no-radio),
the owner's direction of the same day). and 832. Shipped as **0.80.0**, not 0.78.0 as first
planned: the radar session's 0.79.0 landed first, and a later version keeps the history in order [A].

- **Figures** are named in `WorldRule` (game-free, tested), not the rules Def, because the rules file held another session's unfinished
  lines, as slice 2's did; they move into the Def when it is next free.
- **The gossip hour, broadcasts and breaks on the air** follow the setting *Colonists talk on the radio by themselves* (on): off, none of
  them happens. **No new setting**: none of these puts a thing or a person at risk (the agent's grade: mood, a little goodwill).
- **The gossip hour** is recreation (the game's own pick, Social), not a scheduled gathering. At a station the listeners stand round it and
  chat among themselves; on a hand-held each listens alone.
- **A broadcast** is a call at a desk (it takes a channel there, as any desk call does). After a load the broadcaster takes the air again by
  themselves (the live broadcast is never saved).
- **Reach leans on relays**: the gossip hour opens only with a faction in reach, friends call only from a town in reach, and condolences
  come from factions in reach, each through the same search as faction calls, [relays and repeaters](../radio/radio-advice-and-relays.md#relays)
  included; so a relay towards the neighbours is what brings them into the evening. Word of mouth needs no reach at all.
- **Friends' news** reaches only a colonist at home; one away in a caravan is not called yet. A call the colonist cannot hear themselves
  goes through the listener rule (slice 2), so the selective call may wake someone for it.
- **A friend who flees** joins the colony at once (as the game's own wanderer joining does), with a letter.
- **Silent key** looks only at colonists it has seen with a callsign in an hourly look, so a death in the first hour after a load is
  missed [A]. The memorial is held at the next gossip hour on a home map with a working station, whether or not a faction is in reach.
- **Word of mouth** listens to every group of a faction not hostile to the colony, with radio or without; an item already told (by radio or
  a group) is not told again for two days. With nothing new, the group says nothing.
- **Dev actions** (Phobos Radio): *Gossip hour now*, *Radio friend calls now (selected)*, *Silent key and memorial net now (selected)*
  (marks a living colonist, for testing) and *Word of mouth now (selected visitor)*. The breaks are tried with the game's own mental break
  dev tools.
- **Icons**: none needed; nothing new has a button.
- **Not yet measured with `perf.py`**: owed with slices 1 to 3, asking first.

## Group G: word of mouth, where there is no radio

**The owner's direction [O]** (29 Nov 2026, on RN32): "For colonies that 'lose features', these could be made up instead by learning social
cues through traders, word of mouth, etc. things like that." A faction with no radio (tribes, medieval towns) should not simply be silent:
what the radio gives reaches the colony by **slower, older ways**: trader caravans, visitors and travellers, a runner or messenger, and the
game's own visitor and caravan events. Each row below stands in for a radio feature, later and less sure, and needs no radio on either side.

**What RN32 actually took away** [C]: little. Tribes and medieval towns already had no radio doctors, friends, neighbours' calls, raid
warnings or trader requests before RN32 (each asked for a faction "with radio", which was industrial or more since Radio 0.26.0); RN32 took
away only a hostile tribe's chance to overhear a trader request. The rows below are what such neighbours can give **instead**, which they
never gave before.

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| RN44 | **News by word of mouth.** A group of another faction arriving on a home map (traders, visitors, travellers) tells the colony the world's news it carries: a town lost, a new leader, work going, a caravan on the road. Stands in for [the gossip hour](#group-b-colonists-talk-on-the-air-deepest) (RN11) and [friends' news](#group-d-the-world-answers-back-deepest) (RN24) | The game's groups on the map are lords, which the QSL bureau already walks hourly (`RadioQsl.Bureau`) [C]. Change: an hourly look at each new group, telling up to two items of `RadioWorldNews` not told in the last two days | **Lets** a colony with only tribal neighbours hear of the world. **Stops** news coming only by radio. **Changes** a trader's visit into news. **Who notices**: the visiting group, the Log | C#; once a game hour, a walk over each home map's lords (a handful); each group tells once | None. **Built, Radio 0.80.0** |
| RN45 | **Warnings by word of mouth.** Travellers warn of a hostile town near the colony. Later: a group that has seen a raiding party on the road warns of it, a few hours ahead, as [allies' raid warnings by radio](radio-comms-console.md) do, less often and less surely | First form: a hostile settlement within 8 tiles, told by an arriving group, once in two days [A]. Later: the raid hold (`RaidHolds`, Radio 0.68.1) with a smaller chance and a shorter hold | **Lets** a colony far from the radio still be warned. **Stops** a raid always coming unannounced without radio. **Changes** why a friendly visit matters. **Who notices**: the travellers, the Log; later the raid | C#; with RN44 | None for the first form, **built, Radio 0.80.0**; the held warning is none (the raid still comes), **built, Radio 0.81.0** |
| RN46 | **A runner with a request.** A tribal neighbour sends a runner on foot: "our healer is gone, can your doctor come?", answered by sending a colonist to the town as a caravan, for goodwill. Stands in for [neighbours' calls](radio-friends-school-medevac.md) (Radio 0.36.0) | Neighbours' calls ask only factions in radio reach [C]. Change: a small quest by the game's own quest machinery, from factions without radio, at the same rate | **Lets** tribal neighbours ask for help. **Stops** them being only traders. **Changes** what a doctor's skill is worth. **Who notices**: the runner, the town (goodwill) | XML (a quest) + C#; about once a fortnight, as neighbours' calls | Low: a colonist away for days. **Built, Radio 0.81.0** |
| RN47 | **Pen friends by caravan.** A colonist who chats with a visiting trader may keep up with them: each later caravan of that faction carries a letter, a small mood lift, and news of their life. Stands in for [the radio friend](radio-friends-school-medevac.md) (Radio 0.29.0) and RN24 | The radio friend is a world pawn of the faction [C]. Change: the same friendship, carried by the faction's caravans instead of the air; slower, a letter per visit | **Lets** a colonist befriend a tribe's trader. **Stops** friendship needing a radio. **Changes** what a caravan brings. **Who notices**: the trader, the colonist | C#; on a caravan's arrival only | None. **Built, Radio 0.81.0** |
| RN48 | **Ask the departing caravan.** As a trader caravan leaves, ask it to send another, or a particular kind, at the game's own price and wait. Stands in for [trader requests by radio](radio-comms-console.md) (B1, B2) | Trader requests go through the radio's call menu or the game's console [C]. Change: a button on a leaving caravan's trader, for a faction without radio | **Lets** a tribal neighbour be asked for trade. **Stops** the console being the only way. **Changes** nothing for a radio faction. **Who notices**: the faction (goodwill, as the console charges) | C#; a button, only while a caravan is on the map | Low (goodwill). **Built, Radio 0.81.0** |
| RN49 | **A visiting healer.** A tribal visitor with good Medicine may tend or advise while on the map, if asked, as a radio doctor would. Stands in for [other factions' doctors by radio](../radio/radio-advice-and-relays.md) (Radio 0.26.0) | Faction doctors are world pawns reached by radio [C]. Change: a visiting group's best healer, asked through a float menu, gives advice in person on the same terms (allies free, neutral goodwill) | **Lets** a colony far from radio towns get a doctor's help. **Stops** nothing. **Changes** a visit's value. **Who notices**: the healer's faction | C#; on the player's order only | Low. **Built, Radio 0.81.0** (medicine only) |

### Word of mouth, the rest of group G (Radio Framework 0.81.0, 29 Nov 2026)

RN45's held warning, RN46, RN47, RN48 and RN49, on the owner's word of 29 Nov 2026 ("Let's proceed", after slice 4). Written before
building, with its cost, as the radio's performance rule asks. Every choice not in the rows is the agent's [A], for the owner to revise.
They live in the Radio Framework [A], where group G is recorded, though none of them needs a radio: each stands in for a radio feature,
and the radio's own service decides where the radio can do it instead.

**One rule for all five: only where the radio cannot** [A]. A faction counts as out of the radio's reach when it keeps no radio (RN32's
kit: tribes and medieval towns) or when no station of the colony's reaches one of its settlements (the faction calls' own search, through
[relays and repeaters](../radio/radio-advice-and-relays.md#relays), kept a while as it is). So **a relay or repeater that brings a radio faction into
reach hands it back to the radio**, which is quicker and surer; word of mouth stays for the factions no kit can reach. A radio call that
was missed because nobody listened (slice 2) is not made up by word of mouth: the radio could, and the remedy is a listener.

**The four questions**: it **lets** a colony whose neighbours keep no radio be warned of raids, asked for help, befriended, asked for
trade and helped by a healer; it **stops** those neighbours being only traders who come and go; it **changes** what a visit, a caravan and
a colonist's company mean, and what Social and Medicine are worth away from the radio; **who notices**: the visiting group and its faction
(goodwill), the runner's town, the pen friend and their faction, the storyteller's raid (held a while), the Log.

#### RN45, the held warning by word of mouth

- **When the storyteller sends raiders against a home map** and neither a radar (RD7) nor an ally's radio (B4) has held the raid, a group
  on that map of a faction not hostile to the colony (visitors, traders, travellers) may have seen it on the road; failing that, a
  settlement of a faction not hostile, within the warning distance (8 tiles, as RN45's first form) and out of the radio's reach, may send
  word. **One time in three** [A, authored] the raid is held back for **half the radio's warning** [A] and a letter says who warned.
  It goes through the same queue and the same one-hold rule (`RaidHolds.MarkHeld`, Framework 0.383.0) as the radio's warning, so no other
  hold takes it again, and a raid already held, or being let go, is never touched. The raid's own faction never warns of itself.
- **Risk**: none (a benefit; the raid still comes). **A setting** all the same, *Travellers and neighbours warn of raids in person*, on,
  beside *Allies warn of raids by radio*: both change when the storyteller's raids arrive, and a player who turns one off for surprise
  raids will look for the other [A].
- **Cost**: nothing until the storyteller fires a raid at a home map, which is rare; then one walk over the map's groups (a handful) and
  over the world's settlements within 8 tiles (a few hundred tile distances at most), and a reach search only for a radio faction among
  them, which the faction calls keep a while.

#### RN46, a runner with a request

- **About once a fortnight**, at the neighbours' calls' own rate [A, as the row], a faction not hostile, with a settlement within **12
  tiles** [A, authored] and out of the radio's reach, sends a runner: a letter saying their healer, or their builder, is gone, and asking
  for the colony's best doctor or mechanic to come. **Yes** records the request: the colony has **ten days** [A] to bring a colonist with
  that skill at the neighbours' calls' minimum or better to the town, as a caravan the player forms and sends. **No** costs nothing.
- **Arrived**: the faction gains **12 goodwill** [A, authored: more than the radio's 5, as a journey of days costs more than an hour], the
  colonist learns a little of the skill, and a letter says so. A request whose ten days pass simply lapses, with a Log line.
- **The runner is told of in the letter**; no runner walks onto the map [A]: a pawn that arrives and leaves at once adds nothing the
  letter does not say.
- **Setting**: it follows *Neighbours ask for help by radio*, renamed *Neighbours ask for help (by radio, or by runner)* [A], one switch
  for one kind of request. **Risk**: low (a colonist away for days, by the player's own choice).
- **Cost**: one chance roll a game hour, shared with the neighbours' calls' own hour; a walk over the world's settlements within 12 tiles
  only when the roll asks; while a request waits, one look a game hour at the colony's caravans (a handful).

#### RN47, pen friends by caravan

- **While a group of a faction out of the radio's reach is on a home map**, a colonist and a member of the group who think well of each
  other (each's opinion of the other 20 or more [A, authored], which the game's own chats raise) become **pen friends**, once a colonist
  [A]. A message and a Log line say so.
- **Each later group of that faction** that arrives carries a **letter**: a small mood lift for the colonist and news of the friend's
  life (the same news as a radio friend's, RN24); if the friend is in the group themself, they meet, and the lift is larger. A friend who
  has died is told of by the next group, and mourned as a radio friend is. A friendship ends quietly when the faction turns hostile or is
  defeated, or the friend is lost from the world.
- **Kept in the world**: once the friend has left the map, they are kept among the world's people, as the radio's friends and doctors are
  (the game's own list of people kept), and let go when the friendship ends.
- **No setting**: no risk (mood only). **Cost**: once a game hour, while a group of such a faction is on a home map, its members' opinions
  of the colonists and back (a group of a few against the colonists, read from the game's kept opinions); on each new group, a look at the
  pen friendships (a few).

#### RN48, ask the departing caravan

- **A colonist may ask a trader** of a group on a home map, whose faction is out of the radio's reach, to have **another caravan sent**:
  a right-click on the trader, then the kind of trader, as the game's own console offers. The game's own terms apply: **an ally only**,
  the season's temperature, **15 goodwill** and the game's wait between requests; the caravan comes after **the game's own wait for a
  requested trader** (two days), never sooner, as the message must travel home first. The colonist walks to the trader to ask.
- **Who else notices**: the faction (its goodwill, as the console charges). **Risk**: low (goodwill, the player's own order); no setting.
  It matters most with *The comms console needs radio reach* on, which keeps the console from calling such a faction.
- **Cost**: nothing until the player right-clicks a trader; then the reach a faction call already keeps.

#### RN49, a visiting healer

- **A colonist may ask a visitor** of a faction out of the radio's reach, with **Medicine 6 or more** [A, authored], to stay by and
  advise the colony's doctors: a right-click on the visitor. The colonist walks over to ask. While that visitor stays on the map, awake and
  well, a colonist tending or operating whom no colonist can help is **talked through in person**, on the same terms as another faction's
  doctor by radio: allies free once a day, a neutral faction 3 goodwill a call, never below 0, the same share of the skill gap as a clean
  link (in person, nothing is lost to the air) [A]. Only medicine, as the row says; a mechanic stays the radio's.
- **No radio is needed on either side**, and a colony with no station at all is looked at for it.
- **Risk**: low (goodwill, the player's order); no setting. **Cost**: nothing until asked; then the advice look already made every 60
  ticks for colonists at work reads one more entry (is a healer asked on this map), and the healer's own state when a call is weighed.

#### As built (Radio Framework 0.81.0, 29 Nov 2026)

As designed above. Only what the design leaves open is written here.

- **One rule in code**: `WordOfMouth.StandsIn` (a faction keeps no radio, or the map's stations reach none of its towns) and
  `WorldRule.ByWordOfMouth`, tested; every row asks it. A visitor is another friendly faction's person in a group on the map, up and about.
- **RN45** sits third in the storyteller hook, after the radar's hold and an ally's radio warning, in `RadioNews`'s one prefix: no new
  Harmony patch. The roll is made only once someone could have seen the raid, so the one-in-three is of raids someone could warn of.
- **RN46**: the letter is the runner [A]; a request is answered by any caravan of the colony's standing on the town's tile with a colonist
  good enough, a look once a game hour. A town with a request waiting sends no second runner.
- **RN47**: a pen friend is made at most one a colonist, and a visitor is one colonist's pen friend. Word from them comes **at most once a
  day** [A], because the list of groups already heard is not saved and a load makes the groups on the map new again. Once home, the friend
  is put on the game's own list of people kept in the world, and taken off it when the friendship ends; back on a map, the game takes them
  off it and they are kept again when they leave.
- **RN48**: a caravan asked for in person goes in the radio's own list of caravans on their way, marked as asked in person, so its
  arrival is noted apart from a radio request's.
- **RN49**: a new place for advice, **in person**, beside in bed, in place, at a desk and afar. The healer is never given a job: they stay
  with their group. Their faction's terms are the radio doctors' (`FactionDoctors.Charge`), with words of their own. A healer asked to
  stay by is forgotten on a load [A], and asked again.
- **Dev actions** (Phobos Radio): *Runner with a request now* and *Pen friend letter now (selected colonist)*. Raids are tried with the
  game's own incident tools.
- **Icons**: none needed; the right-click orders are the game's float menu, which has none.
- **Not yet measured with `perf.py`**: owed with slices 1 to 4, asking first.

## Slice 5, the network (Radio Framework 0.82.0 and 0.83.0, D'thorga Framework 0.387.0, 29 Nov 2026)

RN3, RN18, RN27, RN28, RN29 and RN30, on the owner's word of 29 Nov 2026 ("Let's proceed", after word of mouth). Written before building,
with its cost, as the radio's performance rule asks. Every choice not in the rows is the agent's [A], for the owner to revise. Two
commits: the radio's own rows (RN3, RN28, RN29, RN30) in Radio 0.82.0; the two that need the vehicles' code (RN18, RN27) in D'thorga
Framework 0.387.0 with Radio 0.83.0.

### RN3, the roll call

- **When**: at 08:00 and 20:00 of each colony's own day [the row's authored hours], from each home map with a working station.
- **Who calls**: the colonist on watch (slice 2's listener: at a desk, then on a hand-held). With nobody on watch there is no roll call that
  hour, and the Log says so: **the remedy is a watch-keeper or the selective call, not a setting**, as for every missed call.
- **Who answers**: each of the player's caravans whose nearest home is this colony. A caravan is **heard** when one of its colonists reaches
  this colony (`RemoteReach`, the same search the evening call uses, [through relays and repeaters](../radio/radio-advice-and-relays.md#relays)):
  its position report goes in the Log ("Caravan, near Amber Anchorage, 14 tiles north-east of home: all well", or how many are hurt), and its
  colonists gain a small "checked in" mood. A caravan that **carries a radio but does not answer**, or one heard at an earlier roll call that
  no longer does, is **not heard from**: an alert names its colonists with their last report and when it was. A caravan that never carried
  a radio and was never heard is not called for [A]: there is nobody to expect an answer from. **A worn-out or raided relay mast is how a
  caravan becomes not heard from** (RN3's relay line above).
- **Ally check-ins join it**: each ally in reach checks in at the roll call, once the radio's own wait between check-ins (five days) is over,
  with the check-in's goodwill and Social as before (`RadioDiplomacy.CheckIn`). With nobody on watch that hour, an ally due a check-in
  **misses** it: 1 goodwill, at most once a wait [A]; the owner's design asked that a missed one cost a little.
- **Limit**: a caravan's reach home comes from the vehicles tie-in today (`ConvoyRemoteReach`, loaded with Vehicle Framework), as the evening
  call's does. Without Vehicle Framework no caravan answers, and none is listed as not heard from.
- **Cost**: twice a game day for each colony with a station; one reach search for each away caravan (a handful), kept as it is. The alert
  reads a list made at the roll call; it computes nothing.
- **Risk**: low (a little goodwill, seen coming: the station's line says when calls will be missed). Setting **"A roll call twice a day"**,
  on.

### RN28 and RN29, heard first on the radio

One generic hold for incidents that are not raids, as Defs (`RadioForewarningDef`), so another modder adds an incident in XML [A]:

| Def | Incidents | Who warns | How early |
| --- | --- | --- | --- |
| The weather net (RN28) | Cold snap, heat wave, toxic fallout, volcanic winter, flashstorm | A neighbour in reach (not hostile) | 2 hours, and 1 more for each further neighbour in reach, at most 6 [authored] |
| The space weather bulletin (RN28) | Solar flare | A neighbour in reach, or the colony's own HF station hearing the bulletin | As the weather net |
| Distress calls (RN29) | A wanderer joining, a refugee's pod crash, a stranger in black | The stranger themselves | 1 hour [authored]: an earlier choice, not a different one |

- **How**: in the radio's one storyteller hook (`RadioNews`'s prefix), a fresh storyteller incident of one of these kinds on a home map with a
  working station is held and queued again for later, as the raid warnings are, and a letter says what is coming and who said so. **Someone
  must be listening** (slice 2); a call nobody hears is missed and logged, and the incident comes as the game sends it. It never gates the
  game's event: a held incident that can no longer fire when it comes up is simply the game's own retry.
- **Not built** [A]: the neighbours' thank-you check-in, and finding where a stranger is (it waits for direction finding, EW12). Quests
  with strangers (a refugee chased by raiders) come through the game's quest system, which this hook does not see: left for later.
- **Cost**: one look at the incident each time the storyteller fires one; for a matching kind on a colony, the faction calls' own list of
  settlements in reach, kept a game hour.
- **Risk**: none (a benefit; the event is only later). One setting for both, **"Neighbours and strangers call ahead"**, on [A], so a
  player who wants the game's own timing keeps it.

### RN30, overheard raiders, with the least of EW17

- **EW17, raiders carry radios, as one figure** [A]: a raid's faction carries radios when its towns keep one (RN32's kit: industrial and
  later). Its net is one set, the rules' field set (the VHF hand-held), standing a few tiles out along the way the raid comes (the radar's
  own bearing: the faction's nearest town) [authored: 3 tiles]. Nothing is added to each raider.
- **RN30**: a fresh storyteller raid that walks in or comes by air on a colony is heard when the colony's best station hears that net,
  through the one link budget (jamming included: our own jammer deafens us too), **and someone is on watch**. On a clean or workable
  line the letter gives how many and from which side; on a marginal one, only that something is coming. The raid is held a while
  [authored: 2 hours] through the Framework's one-hold-per-raid rule (`RaidHolds.MarkHeld`). **Drop-pod raids stay the radar's** (RD7):
  nobody walks in chattering from orbit. It sits second in the hook, after the radar and before an ally's warning: hearing the raiders
  themselves is sooner and surer than hearing of them.
- **Not built**: the raiders hearing us (EW15, record only), and anything that changes the raiders on the map.
- **Cost**: once per raid: one budget for each of the colony's stations against one far end.
- **Risk**: none for the player. Setting **"Raiders' radios can be overheard"**, on [A].

### RN27, the road channel

- A convoy carrying a radio (the convoy's own end, as for its reach home) hears **other travellers** on the common road channel: another
  faction's caravan, or a town, within a few tiles [authored: 3], not hostile, whose faction carries radios (RN32), through the one link
  budget (the caravan's set is the rules' field set; a town's is its kit). One heard counts as **warned**, beside home in reach, for the
  ambush choice (EM44): the convoy sees the ambush coming either way. The choice's text names who warned.
- D'thorga Framework asks through its existing seam (`IConvoyReachSource`, a new member with a default answer), so the Framework still
  builds and runs without the radio, and the radio's tie-in answers. [What can be a relay between tiles](../radio/radio-advice-and-relays.md#what-can-be-a-relay-between-tiles-o):
  other travellers are a second source beside the convoy's own chain home.
- **Cost**: asked only when the ambush asks, at most once a tenth of a game hour for each convoy (kept beside its reach home): a pass over
  the world's caravans and towns by distance, and a budget for the few in range.
- **Risk**: none. No setting: it only adds a source to a warning that already has its own.

### RN18, a call for a lift or a load

- **The truck's side** (D'thorga Framework): a vehicle running a loop takes a **call-up**: one extra pick-up stop at the caller's place,
  driven to after the stop it is at, worked as a pick-up (its grab lifts what its "Gather what" allows; without a grab it waits out the
  stop's time for colonists), then back to the loop where it left off. One call-up at a time; it is saved with the loop.
- **The caller's side** (the radio's vehicles tie-in): once a game hour, a colonist in touch on a hand-held, awake and not drafted, with at
  least 4 stacks lying loose within 8 cells that the loop's "Gather what" would take, at least 60 cells from the loop's drop-off
  [authored], calls the nearest loop vehicle that has a grab and no call-up. At most once a day each. The Log and a message say so.
- **Cost**: once a game hour for each map with a loop vehicle: a look at the colonists on hand-helds (a few) and the cells round each (a few
  hundred). Nothing on any tick; the truck's own look is its loop's, once a second.
- **Risk**: low (a loop runs late). Setting **"Colonists call a loop vehicle for a load"**, on [A].

### As built (Radio Framework 0.82.0, 29 Nov 2026): RN3, RN28, RN29, RN30

As designed above. Only what the design leaves open is written here.

- **The code**: `RadioRollCall`, `RadioForewarnings`, `RadioOverheardRaiders` and the alert in `Services/RadioNetwork.cs`; the game-free
  rules in `Physics/NetworkRule.cs`, tested; the figures in the rules Def (`rollCall*`, `checkInMissedGoodwill`, `fieldSet`,
  `overheardRaid*`), now that it is free again. **The storyteller hook's order** is the radar, overheard raiders, an ally's warning, word of
  mouth, then calls ahead: one prefix, no new Harmony patch.
- **RN3**: a caravan counts as reached when **any** of its colonists reaches the colony (`RemoteReach`); a caravan's radio for "not heard
  from" is a hand-held it carries, or having been heard before [A] (a convoy's vehicle radio counts once it has answered once). The
  alert's list is made at each roll call and not saved: after a load it comes back at the next roll call [A]. A missed ally check-in
  restarts the ally's wait, as a check-in does, so it costs at most once a wait.
- **RN28, RN29**: the space weather bulletin's flare is a world event: the first colony with a working station hears of it. A call nobody
  hears is logged as a missed call, as every call is since slice 2.
- **RN30**: nobody on watch, nothing is logged [A]: a raiders' net is not a call to the colony, so no selective call wakes anyone for it
  either. The count is the radar's own (the raid's points over the rules' points a raider, with its blur).
- **Dev action** (Phobos Radio): *Roll call now (this map)*. Calls ahead and raids are tried with the game's own incident tools.
- **Icons**: none needed (no new button).
- **Not yet measured with `perf.py`**: owed with slices 1 to 4, asking first.

### As built (Radio Framework 0.83.0, D'thorga Framework 0.387.0, 29 Nov 2026): RN18, RN27

As designed above. Only what the design leaves open is written here.

- **RN27**: the Framework asks `ConvoyRadio.RoadChannel`, kept a tenth of a game hour beside the reach home; the radio's tie-in answers in
  `ConvoyReachSource.RoadChannel`, the best heard of the caravans and towns in range. It is asked only when home is **not** in reach, so
  home in reach reads as before. The ambush choice's line names who warned.
- **RN18**: the truck's side is `CompPhobosRoute.CallUp` (D'thorga Framework): a call-up is taken only by a vehicle running a loop on its
  map **with a loading grab and a gathering run** [A] (a tanker's pump and a tipper with no grab are left out: there is nothing for them to
  lift); a caller who leaves the map or dies before it arrives drops it. The caller's side is `RadioLoadCalls` in the radio's vehicles
  tie-in, a map component looking once a game hour; loose stacks are items, not forbidden, in no storage; the vehicle drives to the
  caller's own cell [A]. The day each colonist last called is not saved [A].
- **Not built**: a call by remote control (a vehicle driven from a station, not on a loop), and a lift for a person rather than a load.
- **Not yet measured with `perf.py`**: owed with slices 1 to 4, asking first.

### The four questions, for the slice

It **lets** the operator know where everyone is, hear raiders and the weather coming, and send a truck where the work is; it **stops** a
lost caravan going unnoticed and a miner carrying one load 200 cells; it **changes** the operator's day into a routine with a shape, and a
convoy's radio into a reason to drive with one; **who notices**: allies (check-ins, a missed one), the caravans (mood), the raiders and the
storyteller's incidents (held), other factions' travellers (heard), the loop's timing, the Log.

## Slice 6, the owner's five (1 Dec 2026)

The owner, 1 Dec 2026: "Let's get started on the following built, step-wise if necessary: RN19, RN25, RN26, RN31, RN43", with
authority to go as far as possible overnight and questions to D'thorga Companion's Decisions page [O]. One release each, in that order.
Every figure below is the agent's, authored [A], unless marked [O].

### Relays, a class at a time

The owner, the same night, while RN19 was being built: "We should probably start thinking about making relays a first-class
function/class, etc. and then as you go down from there, second-class, third-class" [O]. **The agent's reading**, for the owner to
correct: relays between world tiles are already one thing (`RelayNode`, every source behind `IRelaySource`, one chain rule, one channel
ledger: [relays](../radio/radio-advice-and-relays.md#relays)); what was not one thing is the map's end of a call. RN19 makes it one: `MapRelays`
decides a colonist's way home **class by class**, kit before people:

| Class | What carries the call | Since |
| --- | --- | --- |
| 1, Station | A station of the colony's, directly or through its repeater (served, or waiting for a channel) | Radio 0.1 |
| 2, Vehicle | A vehicle's cross-band radio on the map, on to a station between tiles | Radio 0.25.0 |
| 3, Person | Another colonist who hears the caller set to set and reaches home by class 1 or 2 (RN19): urgent traffic only, one at most | Radio 0.120.0 |

The agent leans against a deep tree of C# classes (a base relay class with a subclass per kind): the kinds come from tie-in assemblies
and differ in data (height, channels, who owns them), not in behaviour, so one record and a class rank serve better than inheritance.
How far to take the rank between tiles was put on the Decisions page the same night; **the owner's answer: "Class breaks ties"** [O]
(the other options: class first, then signal; leave between tiles as it is). Built in Radio Framework 0.125.0: the best chain is found
as before, then a chain through fixed kit alone (masts, relay posts, home repeaters, satellites) is used instead of one through a
vehicle or a convoy when its worst hop is within **3 dB** [A] of the best. A call is never made more than that much worse for it, and
vehicles and aircraft are left free for their own work. Cost: the extra search reads hop margins already worked out, never a new link
sum (`RelayRule.BestByClass`, tested).

### RN19, a person as a relay (Radio Framework 0.120.0)

- **When**: a colonist calls for help (RN16) or sees a threat (RN17) and **no kit carries their hand-held**: no station hears it and no
  cross-band vehicle takes it. Then the nearest colonists who reach home by kit themselves are tried, up to three within 80 cells, and
  the first whose own hand-held hears the caller's, set to set through the one link budget (walls, distance, noise), takes the call down.
- **Slower**: a relayed call for help is heard one urgent look later (250 ticks); a sighting is passed on at once [A], since it is
  news of something still arriving.
- **Mistakes**: over a faint hop, half the calls lose their detail [A]. A garbled call for help says who called, not what about, and
  **nobody is sent by the standing order** (the message still points at the caller, for the player); a garbled sighting loses which side.
- **One relay at most**, never a person through a person; **only urgent traffic**, never chatter, as the row says.
- **Who notices**: the relay stops what they are doing for three seconds to take it down (only if nothing ordered or urgent is put
  aside), keys up on their own channel, and the over counts towards their hours on the air; the Log says who passed what on.
- **Lets** a well-placed colonist hold a spread-out party together; **stops** an urgent call dying at a hill; **changes** where a work
  party stands (in earshot of someone in touch). **Risk**: none; no setting (the owner's answer of 28 Nov: kit is the remedy, and this
  is the last resort before it).
- **Cost**: by kit, two reads of what the net holds. A person is looked for only for an urgent call no kit carries: one walk over the
  map's free colonists (flags and positions), then at most three link sums; nobody to relay, the caller looks again only after 750
  ticks unless their trouble worsens, and a group seen only out of touch is retried on the same wait. Nothing is saved.
- **As built**: `Services/MapRelays.cs` (the classes, the person search, the pause), `RadioNet.HandheldLink` (set to set, against the
  map's noise snapshot), `RadioUrgent` (calls and sightings through it). Seen in play: `radio.person-relay`, cases help and sighting, with
  the hop's margin. Test row 914.

### RN25, the regional net (Radio Framework 0.121.0)

- **When**: once a game hour, a chance roll (on average every 8 days [A]) for each home map with a working station, while **neighbours'
  calls** are on (the setting this rides on). Of the settlements in reach (`RadioDiplomacy.InReach`, one a faction, kept an hour), a pair
  of two factions that talk, are not hostile to each other, and **do not hear each other**: their own kits' world link, worked out once
  for each pair, has no contact.
- **What**: one of them asks our station to pass traffic on to the other (a call for help to an ally, a trade request, news: flavour
  text [A]). Heard only if someone listens (RN4); missed, it is logged and not tried again.
- **Then**: a letter as for a neighbour's call (yes or no), or by the standing order **answer neighbours** at once: the colonist best at
  Social goes to a desk or a hand-held for half an hour, holding a channel. Done in full: **+2 goodwill with each** faction [A], and the
  two factions' own goodwill rises by 1 [A], since the hub brings them closer.
- **Lets** a well-placed station become a hub; **stops** nothing; **changes** where a station is worth building (between two
  neighbours who cannot hear each other). **Who notices**: both factions, and each other. Hostile listeners hearing a busy hub (EW15)
  are not built. **Risk**: none.
- **Cost**: one roll a game hour; on a hit, the reach list (already kept an hour) and one world link sum for each pair, at most 28
  pairs for eight factions [A], and a look over the colonists for the best at Social.
- **As built**: `Services/RadioRegionalNet.cs`; the call itself is a neighbour's call with a second faction (`RadioNeighbours.Accept`,
  saved under `PhobosRadioNeighbourRelayTo`; the letter keeps it as `PhobosRadioNeighbourPassTo`), with the same job, channel and
  standing order. The two factions' goodwill moves only where the game allows it (not for permanent enemies, nor under a quest's lock).
  Dev action "Regional net: neighbour asks us to relay now". Seen in play: `radio.regional-net`, cases closer and goodwill. Test row 915.

### RN26, the trade net (Radio Framework 0.122.0)

- **When**: once a game day at 18:00 [A] on each home map with a working station, if someone listens (missed, the Log says so).
- **What**: each settlement in reach calls out what it **has plenty of** (its trade stock's three costliest stacks, silver left out)
  and what it is **short of** (goods from a list in the rules Def that its trader deals in and holds none of: medicine, components,
  steel, chemfuel and the like [A]). The Log keeps one line a settlement; one quiet message says the net was heard.
- **And**: the standing order **ask an allied trader in** prefers a faction heard on that day's net.
- **Lets** the player plan a caravan; **stops** blind trips; **changes** what radio reach is worth: market knowledge. **Who notices**:
  the factions (a trader comes), the Log. **Risk**: none.
- **Cost**: once a game day a home map: the reach list (kept an hour); for each settlement in reach, its stock (the game makes it when
  first asked, as a visit would, and keeps it its usual 30 days) and one walk over it; the rules' goods list against its trader kind.
- **As built**: `Services/RadioTradeNet.cs`, its lines in the Log's "world" kind; the trader order (`RadioStandingOrders.TryAskTrader`)
  orders the factions in reach by whether they were heard in the last game day. **A side effect, labelled**: a settlement whose stock
  the net made first no longer shows the game's "restocked since your last visit" until its next restock, as if it had been visited.
  Who was heard is not saved [A]. Dev action "Trade net now". Seen in play: `radio.trade-net`, with the settlements counted. Test row 916.
- **What cannot be read is left out** (Radio 0.571.1): a stack whose price or name throws is passed over and the next takes its place
  (`TradeNetRule`, `Physics/`), and a town whose stock cannot be made is left out of that day's net. The first of each in a session is
  one red error, in full, with the town and the mod the stack is from. The fault of 27 Dec 2026 behind it was an empty antenna crate, mended in 0.559.1
  ([the mistakes page](../../modding/mistakes.md#an-empty-crate-in-a-traders-stock)). Since 0.572.2 the reading is D'thorga Framework's `SellerGoods`,
  shared with the price lists, the market circular, the paper's caravans and the credit unions.

### RN31, guests and prisoners (Radio Framework 0.123.0)

- **Guests** (the game's guests of the colony, Hospitality's among them): once a game day at 19:00 [A], a guest whose faction talks and
  is in reach of a station with a free desk goes to that desk and **calls home** for a few minutes. Done: **+1 goodwill** [A] and a mood
  memory for the guest. **Risk**: none.
- **Prisoners**: a prisoner whose faction is hostile and keeps radio, who **gets hold of a hand-held** (still wearing one from capture, or
  one left loose in their cell), can call their people **only the way physics allows**: their set must reach a home station of ours
  that has a **repeater**, and that repeater's chain must reach a settlement of their faction. Then their people come for them: a raid
  of that faction, sooner than the storyteller would send one (after the travel time from that settlement, at least six hours [A]). If
  someone was listening when the prisoner called, a letter warns the player; if not, the raid simply comes. A prisoner calls once.
- **Lets** guests' factions grow closer; **stops** a careless armoury; **changes** where radios are kept, and what a repeater costs in
  security. **Who notices**: the guest's or prisoner's faction, the colony's listener, the storyteller (a raid).
- **Risk**: prisoners' calls **high** (a raid, unseen unless someone listens): a setting **Prisoners can call their people**, **off** by
  default (the shared rule). Guests' calls: on, with no setting.
- **Cost**: guests once a game day a map (a walk over the map's guests and the reach list, kept an hour). Prisoners once a game hour a
  map, only with the setting on: a walk over the prisoners; for one holding a set, one link sum to each station and one relay chain
  search, once per prisoner.
- **As built**: `Services/RadioGuests.cs` and `Work/GuestCall.cs` (the guest's job at a desk, a channel there as every desk call). A
  guest is the game's guest of the colony (guest status Guest, the colony its host) from a faction that talks; Hospitality's guests are
  such guests, but the job is untried on them [inferred: their lord takes them back when it ends]. A loose set in a prisoner's room is one
  on the floor or a shelf of that room. A prisoner's set is tried **once** [A], whatever comes of it: their chance is the moment they get
  hold of a radio. The chain is searched look-only (`RelayNodes.OnwardMargin`: no channel booked) to the three nearest settlements of
  theirs within the doctors' search radius. Their people come as the game's own raid of that faction, queued for the travel time. The
  warning goes to the first listener at a desk or on a hand-held; nobody is woken for it, as it is not a call to us. Dev actions "Guests
  call home now" and "Prisoner calls their people now (selected)" (the second ignores the setting). Seen in play: `radio.guest-call`,
  `radio.prisoner-call` with the hours until they come. Test row 917.

### RN43, the signal that should not be there (Radio Framework 0.124.0)

- **When**: Anomaly active and its content on. Once a night at 02:00 [A] on each home map where someone is listening at a desk or on
  a hand-held (nobody is woken for it), a chance of 3% [A] for each step of the monolith's level, plus one (3% with no monolith yet).
- **What**: one of three, from Defs in XML [A]: **a numbers station** (a flat voice reading groups of five figures on a channel nobody
  uses); **a voice on a dead band** (a band the night has closed); **a call from one who died**: a colonist with a callsign who is now a
  silent key (RN14) calls the listener by name. The listener gets a mood memory (worse for the dead); the Log keeps it.
- **Lets** the radio carry Anomaly's dread; **stops** nothing; **changes** who sits the night watch. **Who notices**: the listener and
  the Log. **Risk**: low (mood only), but the owner's record set it **off** by default: the setting **Strange signals at night**.
- **Cost**: one roll a night a home map, reading the listening look already kept; on a hit, a walk over the silent keys.
- **As built**: `Services/RadioStrangeSignals.cs`; the kinds are `RadioStrangeSignalDef`s in `Defs/Radio/StrangeSignals.xml` (weight,
  the monolith level each needs, words, memory, letter or message), so writers can add more. **The numbers station needs no monolith**; a
  voice on a dead band and a call from the dead need level 1 [A], so a colony with Anomaly in ambient horror, where the monolith never
  wakes, hears only numbers. A dead band is one the HF forecast opens to no distance on any bearing tonight; a call from the dead picks
  the silent key the listener thought most of. Memories [A]: -3 for a day, -8 for three days for the dead, which comes as a letter. Dev
  action "Strange signal now" (ignores the setting and the roll, not Anomaly). Seen in play: `radio.strange-signal`, cases numbers,
  deadband and thedead. Test row 918.

## Questions for the owner

Asked by card on 28 Nov 2026. Each card as put: the owner's answer first and marked, then the other options.

1. **Which slice is built first, when the owner gives the word?**
   - **The air is alive** (RN1, RN2, RN6, the talk pass, RN7, RN8, RN9), measured with `perf.py` first. **[O] Chosen** (the
     agent's lean).
   - The operator decides (RN4, RN5).
   - Acting on what is heard (RN16, RN17, RN10, RN20).
   - The world answers (RN32, RN24, RN11, RN12, RN13, RN14).
2. **How often does a colonist chat with another over the radio, by themselves (RN7)?**
   - **Lone workers often**: someone working alone far from others calls about every few game hours [authored]; colonists near
     others rarely bother; chat follows need, not a flat chance. **[O] Chosen** (the agent's lean).
   - Everyone sometimes: any two in touch and apart, about as often as the game's own chit-chat.
   - Rarely: once or twice a day across the colony.
3. **Do the built calls (neighbours' calls, allies' raid warnings) need someone listening, as the new calls would (RN4b)?**
   - **The owner's own answer [O]:** "This is easily solved via relays and repeaters :) No extra settings needed! Just the right
     technology and upgrades." **The agent's reading, for the owner to correct:** yes, every call needs a listener, built ones too, with
     **no setting**; a colony that wants never to miss a call reaches its people with kit: a repeater or relay that carries the home net
     to every hand-held on the map and beyond, and the selective-call upgrade that wakes the on-call colonist. This is the owner's
     choice against the shared rule's default (a moderate risk would otherwise have its own setting).
   - Offered, not chosen: "Setting, starts off" (the agent's lean: built calls as now, a setting for the harsher game); "Yes, always";
     "No, never" (only new calls need a listener).
4. **Machines that warn before breaking (RN22) and lightning that finds masts (RN21)**, both game rules other mods also change:
   - **Masts yes, breakdowns record only**: lightning finds tall masts (moderate, on, a cheap lightning arrestor), working after Realistic
     Rain picks the strike spot; breakdown warnings stay a record, since they replace a game rule Vanilla Expanded Framework and Vanilla
     Gravship Expanded touch. **[O] Chosen** (the agent's lean).
   - Both, as settings (masts on, breakdown warnings off).
   - Neither for now.

## Who chose what

- **Owner [O]:** the scope ("strictly a research and record purview"); groups B, C and D deepest and first; real-life practice written
  without names; slice 1 "the air is alive" first; lone workers chat often; every call needs a listener, with kit as the remedy and no
  setting; lightning finds masts, breakdown warnings record only.
- **Agent [A]:** every row, its lean and its grade; the talk pass and its figures; the order of slices; the settings' defaults.

## Commands to run again

```text
python scripts/query-code.py --in full show Pawn_InteractionsTracker.CanInteractNowWith
python scripts/query-code.py --in full show PawnDiedOrDownedThoughtsUtility.AppendThoughts_ForHumanlike
python scripts/query-code.py --in full show CompBreakdownable.CheckForBreakdown
python scripts/query-code.py --in full show WeatherEvent_LightningStrike.DoStrike
python scripts/query-patches.py who "Pawn_InteractionsTracker.*"
python scripts/query-patches.py who "CompBreakdownable.*"
python scripts/query-patches.py who "WeatherEvent_LightningStrike.*"
python scripts/query-patches.py who "Storyteller.TryFire"
python scripts/query-patches.py who "PawnDiedOrDownedThoughtsUtility.*"
```

## Sources

Real-world practice behind the rows. Each is the source's account; what we make of it in play is ours.

- **Scheduled check-ins and position reports on HF** (RN3): the VKS-737 Radio Network, a division of the Australian National 4WD
  Radio Network, runs daily safety schedules with position reporting, road and weather reports and message handling
  ([VKS-737, mobile radios](https://vks737.radio/mobile-radios); [Wikipedia summary](https://en.wikipedia.org/wiki/VKS737), secondary).
- **Net control, directed nets and relaying** (RN2, RN3, RN19): the Wireless Institute Civil Emergency Network
  ([WICEN Australia](https://wicen.org.au); WICEN Victoria's
  [voice procedure](https://www.vic.wicen.org.au/wp-content/uploads/2011/05/VoiceProcedure.pdf)).
- **The flying doctor's radio network and the "galah session"** (RN11): the Royal Flying Doctor Service's own history of Alfred
  Traeger's pedal radio and the network ([RFDS history](https://www.flyingdoctor.org.au/about-the-rfds/history/));
  the after-hours "galah session" is from one secondary source only
  ([Western Plains App](https://westernplainsapp.com.au/NewsStory/the-worlds-oldest-aeromedical-service-turns-95/646add036a42e300287d9274)),
  **otherwise unverified**.
- **The road channel and emergency channels** (RN6, RN27): UHF CB channel 40 is Australia's road channel, and channels 5 and 35 are
  kept for emergencies under the ACMA's citizen band radio class licence
  ([the class licence, F2025L01088](https://www.legislation.gov.au/F2025L01088/asmade/2025-09-15/text/original/pdf);
  [ACMA consultation, 2025](https://www.acma.gov.au/sites/default/files/2025-05/Changes%20to%20CB%20radio%20arrangements_consultation%20paper.pdf)).
- **Silent key** (RN14): the American Radio Relay League lists departed operators as Silent Keys
  ([ARRL silent key guidelines](https://www.arrl.org/silent-key-submission-guidelines)).
- **Field Day** (RN37): [ARRL Field Day rules](https://www.arrl.org/field-day-rules).
- **Radio orienteering** (RN38): the IARU Region 1 ARDF working group's
  [rules (2025)](https://www.iaru-r1.org/wp-content/uploads/2025/01/ARDF-Rules_B_2025.pdf).
- **A school contact in a ten-minute pass** (RN39): Amateur Radio on the International Space Station
  ([ARISS, about contacts](https://ariss.org/about-ariss-contacts.html)).
- **Unplugging aerials before lightning, water in coax** (RN21): common operating practice; **unverified** here (no primary source read
  for this record).

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV57 and SV59: news of a death where a mind is kept; a known callsign in an unknown voice.

# Raiders and other people's radios (8 Dec 2026)

**Status (30 Dec 2026):** partly built. **Built:** a raid's net and our jamming of it (NR1 to NR3, NR5); raiders' talk, one radio
operator a group and the call home (NR4, NR6, NR7, NR10); the trader who calls ahead (NR9, NU12, NU16). **Not built:** captured
radios (NR8), raiders' jammers (NR11), sets in their vehicles, and most of NU01 to NU21. **Waits on:** `si-s16`, `si-s12`, and the
owner's word for the rest.

**Also in this file, each a record of its own until 30 Dec 2026:**

- [NPC radio uses and visible consequences](#npc-radio-uses-and-visible-consequences)

## The owner's word

Asked what our jammers should do to a raid's radios as it comes (question card, 8 Dec 2026), the owner chose all four offered: "They're held longer",
"Vehicles fall behind", "Our jammer deafens us too", "Chatter only, no effect" (chatter stays as it was, with the effects added), and added: "NPCs should
carry their own (vehicular) radios, manpacks, etc. too, perhaps in relation to our living towns system at that. We can then, if not now, expand on this
later in many, MANY, ways."

**Rules kept:** we may slow or disorganise a raid on its way in; we never cancel, resize or swap it (`src/AGENTS.md`, the storyteller). Radio
performance first (`src/PhobosRadio/AGENTS.md`): nothing ticks.

## What it builds on

- **RN30, overheard raiders** ([radio-life-on-the-air.md](../archive/radio-life-on-the-air.md)), with the least of **EW17** ([electronic-warfare.md](electronic-warfare.md)): a
  raid's net as one field set a few tiles out, heard through the one link budget.
- **EW3, jamming on links between tiles**: each end hears its own map's jammers and any jammer flying over its tile. So our own jamming already drowned
  our listening (NR3 only says so), and an aircraft with a jamming pod (EW10) or a Prowler (EW4) over the raiders' tile drowns theirs.
- **LR1, each town its own radios** ([living-region.md](../world/living-region.md)): `TownRadios.PartsOf(town)`, the bands each town works.
- **LM1, a raid's home town** ([location-matters-lessons.md](../archive/location-matters-lessons.md)), and VR14 (the overheard letter names it).

## The rows

| Row | What | State |
| --- | --- | --- |
| NR1 | **A raid's net is its home town's kit** [A, "as one figure"]: the bands of every part of its town's radios that sends (vehicle sets and manpacks are the town's kit). No home, or nothing that sends: the rules' call-out band | **Built** (Radio 0.335.0) |
| NR2 | **Our aircraft over them drown their net.** Every band they have drowned: they stop to regroup, a hold of its own, first in the one chain of raid holds, with a letter (bearing, bands, how long: 3 hours [A]). Some drowned: they move to what is left, and we hear it (a message, once) | **Built** |
| NR3 | **Our own jammer deafens us.** When no station of ours hears their net and our end's jamming held a link back, someone on watch is told, once | **Built** |
| NR4 | Their chatter as talk of its own: call-signs, a convoy net's orders overheard before they arrive, what VehicleRaid brings named | **Built in part** (Radio 0.609.0): talk on the road, their faction named; no call-signs |
| NR5 | **Vehicles fall behind.** Our map's jammers drowning every band of theirs where they come in: VehicleRaid Framework's vehicles for that raid hold in its own "hold, then assault" way, 1 hour [A], before going in. A by-name prefix on its group's graph; on the patch watch | **Built** (Framework 0.548.0, Radio 0.335.0) |
| NR6 | **Radios per raider and per vehicle**: a manpack on one in a squad, a set in each vehicle, hand-helds; killing the radioman or wrecking the command vehicle breaks the net, and jamming then matters per group | **Built in part** (Radio 0.609.0 and 0.612.0): one operator a group, and what the group loses with them; no sets in vehicles |
| NR7 | **What they carry is what the town has**: a town that buys an HF set (LR29) sends raiders who can reach home on HF; a beaten town's net is thinner | **Built** (Radio 0.335.0 for the net, 0.609.0 for the call home) |
| NR8 | **Captured radios**: their sets as loot, with their channels (a way into their net: listen, or send false orders) | Recorded |
| NR9 | **Traders and travellers carry radios too**: a caravan in trouble calls for help; a trader is heard before arriving | The trader call, [slice 1 of NPC radio uses](#slice-1-the-trader-call-designed-8-dec-2026) (owner's picks, 8 Dec 2026): **built**: 1a (Radio 0.339.0: call ahead, where to come in, answer from a station, unheard call mentioned on arrival), 1b and 1c (Radio 0.340.0: goods wanted, help on the road) |
| NR10 | **Their net calls home**: a raid going badly asks its town for help, and a jammed raid cannot | **Built** (Radio 0.609.0): it tells its town what stands here; no help is sent [O, 30 Dec 2026] |
| NR11 | **Jammers of theirs**: a raid from a town with the kit jams us back (EW16's Prowlers are the air form) | Recorded |
| NR12 | **Radar and air defence rows RD20 to RD23** ([radar-and-air-defence.md](radar-and-air-defence.md)) wait on this record (jam21's pointer) | Recorded |

## Physics, honestly

- **A jammer at home does not reach a convoy some tiles out** [labelled]: their own links are a few hundred metres to a few kilometres, ours
  tens of kilometres, so jamming-to-signal there is tiny. Only a jammer over them (an aircraft) slows them on the way; at home, our jammers act
  where they come in (NR5).
- **A band covered is a band drowned** while a jammer of ours over the tile sends on it, by EW3's rule (`RadioJamming.BandsIn`); its power
  against their short links is not summed in slice 1 [simplification, labelled].
- **NR3** reads the link budget's own "jamming holds this link back" at our end, so it is exactly as the physics says.

## Cost

- NR1: once per raid, its town's radio parts. NR2: once per raid, only while some jammer is in the air anywhere (`EmitterList.AnyOverhead`), the few
  jammers over one tile. NR3: inside the overheard check's existing loop, one flag. NR5: when a raid arrives with VehicleRaid on, one noise lookup per
  band of its net; then one list look when its vehicle group is made. Nothing ticks.

## Who chose what

- **[O]** all four effects; radios for NPCs, from the living towns; "expand on this later in many, MANY, ways".
- **[A]** a raid's net as its town's whole kit (NR1); 3 hours to regroup; 1 hour behind; the hold first in the chain; a band covered as a band drowned;
  rows NR4 and NR6 to NR11 as the ways forward.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X40: a town's own cells used by its leave; the town knows you are there.

**Linked from [signals intelligence](signals-intelligence.md)** (29 Dec 2026, design only): the ways forward are on a design list now: NR4, NR6, NR7 and NR10 in slice `si-s2`, NR11 in `si-s12` and NR8 in `si-s16`. NR9 is built and only read from. A raid party's set would be an emitter only while the ledger of traffic says it is sending (SI3).

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (30 Dec 2026):** NR4 (their talk on the road), NR6 (one raider carries the radio), NR7 and NR10 (the call home) are **built** in slice `si-s2`: [intercept files](signals-intelligence-slices.md#intercept-files-slice-si-s2-30-dec-2026)
(Signals and Society 0.609.0, Framework 0.1004.0). What a group loses when that raider falls is built in 0.612.0. Call-signs and a set in each raider's vehicle are not. Help sent on a call will not be: the owner's answer.

**Status (8 Dec 2026):** slice 1 (NR1, NR2, NR3 and NR5) is **built**, as VR6 of the [VehicleRaid tie-in](../archive/vehicleraid-tie-in.md): D'thorga Radio
Framework 0.335.0 with D'thorga Framework 0.548.0, test rows 2115 to 2118. NR4 and NR6 onward are recorded, not built. Each later slice waits for the
owner's word.

## NPC radio uses and visible consequences

**Status (8 Dec 2026):** the trader call (slice 1) is built: 1a in Radio 0.339.0 (rows 2124-2125), 1b and 1c in Radio 0.340.0 (rows 2126-2127). Every other use here is not built. The owner answered its three choices the same day (see [The owner's answers](#the-owners-answers-8-dec-2026)), picking the trader call first (see [Slice 1](#slice-1-the-trader-call-designed-8-dec-2026)). The existing raid-net baseline is recorded separately in [NPC radios](npc-radios.md).

### The owner's answers (8 Dec 2026)

The owner answered all three choices on D'thorga Companion's Decisions page, each the option the agent leaned to, with no further words:

| Choice | The owner's answer | What it means for this record |
| --- | --- | --- |
| Which use is built first | **Trader arrival/help call** | Slice 1 below opens for design; its details go to the owner before code. Squad reports and casualty handover stay in order behind it |
| What the player is shown | **Known facts in every player mode** | Plain, Operator and Engineer show only what the colony has heard, seen or been told. Full internal cause is for a developer view only; there is no full-information player option |
| Risk grades and defaults | **Judge each selected slice** | The table under "Risk and settings proposals" stays advisory. Each slice grades its own risk, and its setting's default, before it is built |

### Owner intent and scope

The owner asked for ways enemies, allies and other NPCs could use handhelds, manpacks and vehicle radios, especially through existing D'thorga mods and optional third-party connections. They then asked how a player would see measured effects that would otherwise be invisible or indistinguishable. Finally, they requested this record and a [Claude handoff](../archive/npc-radio-claude-handoff.md).

- **Owner direction:** explore both coordination and other uses; connect existing systems; make consequences legible.
- **Agent proposals:** every catalogue entry, equipment role, presentation example, implementation order and risk grade below. Asking to record the ideas does not select them for implementation.
- **Evidence boundary:** repository documentation describes delivered work; it is not a gameplay verdict. This conversation supplies no new gameplay verdict.
- **No gameplay change here:** no new setting, content, version, dependency or UI is delivered by this record.

### Starting point and related work

[NPC radios](npc-radios.md) records NR1-NR3 and NR5 as built in Radio 0.335.0 / Framework 0.548.0: a raid's net takes its home town's radio capabilities, airborne jamming can hold it, partial coverage can prompt a band change, our jamming can deafen our listeners, and VehicleRaid vehicles can be held on arrival. This is an aggregate raid net, not proof of individually carried NPC equipment. NR4 and NR6-NR12 remain proposals in that record.

Keep that record authoritative for its NR rows. This companion record expands the uses and presentation; it does not renumber them or replace their implementation status.

Related records and existing systems to consult before choosing a slice:

- [Living towns](../world/living-region.md), [advice and relays](../radio/radio-advice-and-relays.md#relays), [HF](../archive/radio-hf.md), [stations and channel capacity](../archive/radio-stations.md).
- [Electronic warfare](electronic-warfare.md), [radar and air defence](radar-and-air-defence.md), [radio links](../systems/radio-links.md), [radio on the go](../archive/radio-on-the-go.md).
- [Medical](../../../mods/PhobosMedical/README.md), [Vehicles](../../../mods/PhobosVehicles/README.md), [Weather](../../../mods/PhobosWeather/README.md), [Farming](../../../mods/PhobosFarming/README.md), [Chemistry](../../../mods/PhobosChemistry/README.md), [Factory Additions](../../../mods/PhobosFactoryAdditions/README.md).
- The radio's existing [mail](../../player-guide/radio-mail.md), [joint research](../../player-guide/joint-research.md), [friends](../../player-guide/friends-by-letter.md), and [care and tapes](../../player-guide/care-and-tapes.md) are foundations to reuse, not proposals to rebuild.

### Equipment roles: capabilities, not ranks

These are proposed jobs for equipment; no new hardware specifications are asserted. Capability must come from the actual set, antenna, power, band, mode and deployment requirements through the existing two-way link budget. A larger radio does not automatically do every smaller radio's job.

| Equipment | Proposed NPC role | Constraint and player choice |
| --- | --- | --- |
| Handheld | Nearby reports, guard coordination, local help requests, public listening | Shorter paths; placement and obstructions matter. Not every person needs one. |
| VHF/UHF manpack | Connect separated squads; a properly equipped carrier can occupy a useful relay position | Proposed equipment role, not a claim a dedicated NPC manpack is already shipped. Relaying needs an actual relay capability. |
| HF manpack | Scheduled calls home, expedition reports, negotiation and advice | Use existing HF conditions; not a substitute for every local link. |
| Vehicle set | Convoy coordination and a gateway for dismounted people | A stronger vehicle end cannot overcome a failed handheld hop; cross-band forwarding needs compatible kit. |
| Satellite manpack | An expedition's alternative route home | Appropriate satellite, view, pointing and stationary deployment requirements still apply. |
| Receiver/scanner | Weather, warnings, lessons and broadcasts for poorer travellers | Receive-only: cannot acknowledge, request help or send orders. |

**Relay dependency:** these roles use the existing [relay registry and chain](../radio/radio-advice-and-relays.md#relays), its equipment gates and channel rules. Do not create another pathfinder or let every radio forward traffic implicitly. Register a compatible NPC relay with ownership/access policy; preserve the capacity and weakest-hop checks.

### Behaviour catalogue

Each row answers the four design questions: what the player gains, what is constrained, what changes their decisions, and who outside the radio notices. All rows are proposals. IDs here identify ideas, not test rows.

| ID | Behaviour | Lets / constrains / changes play | Outside consequence and evidence |
| --- | --- | --- | --- |
| NU01 | A scout reports an actual sighting to connected groups | Lets interception or jamming affect information flow; prevents disconnected groups receiving that new report; changes scouting and flanking | Recipients can change orders; report, delivery and resulting order are linked. No automatic omniscience. |
| NU02 | Groups retain fallback orders during loss of contact | Lets the player exploit stale information; prevents radio loss meaning paralysis; makes rally points, local sight and runners matter | Groups continue, regroup or send a runner according to their orders/doctrine. Log the actual reason for a transition. |
| NU03 | Another NPC recovers a fallen operator's manpack | Lets the player capture, suppress or watch valuable equipment; prevents one operator being an automatic off switch for a raid | A physical recovery restores capability; visible recovery and a resumed callsign explain the change. |
| NU04 | An observer sends corrections to artillery already in the encounter | Lets either side disrupt corrections; constrains updates to a working communication path; changes observer positioning | Existing fire missions use current or older reports; expose report age and actual accuracy inputs, never promise a particular miss. |
| NU05 | Local negotiation reaches the people fighting | Lets ceasefires, wounded collection, ransom and surrender proceed through reachable participants; constrains detached groups to what they received | Acceptance and delivery to each relevant group are distinct; a ceasefire has visible progress. Never advertise safety before the rules can enforce it. |
| NU06 | Radio use reveals activity | Lets listeners notice increased traffic or locate an emitter; constrains careless transmission; makes silence and brief calls tactical | Use existing emitter/direction-finding rules; separate detected activity, a bearing and a fix. Do not expose an unobserved destination. |
| NU07 | Captured radios provide temporary intelligence | Lets the player hear compatible traffic; constrains access by security and changing procedures; makes capture useful | Reports show age, source and authentication. False orders are a separate capability; a set does not confer authority. |
| NU08 | A patrol requests medical help and hands over a casualty | Lets the player advise, prepare supplies or send responders; constrains decisions to the last report until assessed | D'thorga Medical owns care; patient, responders and faction see request, acknowledgement, assignment and collection as separate events. |
| NU09 | A damaged convoy requests repair and recovery | Lets a player choose a mechanic, supplies, transport or a combined team; constrains repairs to real access and stock | Vehicles and Medical own work/patient state. Show dispatch, arrival, work and restored mobility separately. |
| NU10 | Farms and crews exchange weather and harvest reports | Lets players schedule machinery, labour and collection; constrains certainty to Weather's forecast and real machine/stock state | Weather, Farming, a chaser bin or grain store and the crew notice. Record a decision caused by a warning separately from the later weather. |
| NU11 | Workers report an industrial emergency | Lets a specialist ask which vessel, readings and exposure, then recommend evacuation or isolation; prevents voice advice becoming remote physical repair | Chemistry owns equipment state and Medical owns injuries. Diagnostic simplifications are authored gameplay, not validated chemistry or medical advice. |
| NU12 | A trader requests goods ahead of arrival | Lets the player reserve real stock or change production; constrains fulfilment to actual goods; makes factory and fertiliser output useful to a caller | Factory Additions, Chemistry, stores, trader and trade task notice. Quantities reserved, made, delivered and paid are distinct. A missed call loses an opportunity. |
| NU13 | Town history changes its radio-equipped parties | Lets trade, aid and damage affect later capabilities; constrains equipment to the town's resources; makes familiar operators and town recovery meaningful | Living towns owns the source capability. Track equipment origin and avoid duplicating or awarding town stock when spawning loot. |
| NU14 | Expeditions send research observations | Lets researchers ask follow-up questions; constrains voice summaries versus data/pictures to the available path; changes expedition priorities | Joint research and mail receive actual observations, with provenance, age and delivery state. |
| NU15 | Familiar people call home or exchange tapes | Lets players recognise a future visitor or distress caller; constrains contact to reach and relationships; adds reasons to maintain civilian links | Existing friends, care letters and tapes own relationships and effects. Record contact and delivered effects rather than adding parallel friendship rules. |
| NU16 | Traders call about arrival and practical problems | Lets players pick an approach gate, offer escort or answer a medical request; constrains information to the caller's knowledge | Caravan guards, a missing animal, a patient or a reception task notice; the accepted request links to the actual action. |
| NU17 | Voluntary check-in schedules | Lets a missed expedition call prompt investigation; constrains certainty: a missed call is not proof of disaster | Schedule, attempted contact and missed appointment appear in the log. No automatic emergency or punitive incident on every miss. |
| NU18 | Independent witnesses report one event differently | Lets the player compare accounts; constrains trust by age, location and visibility; makes corroboration useful | Town news and mail preserve each account and later corroboration or contradiction; invented uncertainty must not overwrite observed facts. |
| NU19 | An emergency net crosses faction boundaries | Lets enemies exchange evacuation routes and casualty locations during fire or toxic release; constrains cooperation to agreed terms | Factions and rescue tasks notice; temporary cooperation does not silently erase hostility or guarantee safe passage. |
| NU20 | NPCs listen to public broadcasts | Lets requests, market news, lessons and familiar songs reach visitors; constrains participation by receiver and reach | Existing broadcast, education and relationship services own rewards. Recognition can recur on a later visit. |
| NU21 | Anomaly impersonates a known caller | Lets identity checks and remembered voices matter; constrains supernatural deception to an optional Anomaly feature | Suspicious messages and later corroboration form the evidence. Keep separate from ordinary reception failures and security rules. |

The first discussion also proposed an enemy calling home for help, complementing NR10. A successful transmission must not silently create another raid: coordinate forces already assigned to the encounter, or define an explicitly authorised quest/incident mechanism consistent with storyteller ownership. Do not cancel, swap, resize or add threats as an implicit radio reward or penalty.

### Third-party candidates and attribution

These are possible integration seams, not recommendations to install or compatibility claims.

- **Combat Extended, CE Team:** their [spotting definitions](https://github.com/CombatExtended-Continued/CombatExtended/blob/Development/Defs/ThingDefs_Misc/Weapons_Spotting.xml) describe binoculars with a portable radio and artillery marking. NU04 proposes a communication requirement for NPC corrections; it does not assert CE currently models our radio path. Before implementing, query the installed 1.7 code and existing D'thorga CE tie-in with repository tools. Do not copy the author's source into this repository.
- **Search and Rescue, CH4ACKO3:** the author's [compatibility documentation](https://github.com/CH4ACKO3/SearchAndRescue/blob/main/Docs/compatibility/README.md) describes treatment/rescue integration; [Workshop change notes](https://steamcommunity.com/sharedfiles/filedetails/changelog/3796056278) record 1.7 support. NU08 could supply a request to that responder system while D'thorga Medical supplies care context. NPC request ownership, hostile response and transport boundaries require inspection; neither source establishes this proposed integration.
- Fresh Workshop research on 8 Dec 2026 read 50 comments for each candidate. CE's returned metadata declared 1.6 and comments disagreed about 1.7; Search and Rescue declared 1.6/1.7 and had problem reports. These are dated source observations, not support verdicts. Refresh comments before recommending either mod to a player.
- VehicleRaid and other existing vehicle/jammer adapters are covered by [NPC radios](npc-radios.md) and [electronic warfare](electronic-warfare.md); reuse those boundaries instead of adding another adapter for the same service. Other third-party ideas require their own primary-source and current-comment review.

### The mail side

[Mail and data](../mail-and-data/mail-and-data-connections.md) (8 Dec 2026, record only) proposes MD1-MD16, the letter side of many NU rows here. **Its
[One request, two carriers](../mail-and-data/mail-and-data-connections.md#one-request-two-carriers) section is the shared design**: a request is one record
whether it comes by voice or by letter, and the steps below map onto mail's built shapes in Framework core (`MailPromise` for a
commitment, `MailResult` for what came of it; `src/PhobosFramework/Mail/`). The pairs: NU08 with MD8, NU09 with MD5 and MD11, NU10 with
MD7, NU11 with MD1 and MD9, NU12 with MD3 and MD12, NU01/NU14/NU18 with MD10, NU19 with MD11, NU20 with MD12. **Reuse those shapes before
adding the "shared causal history" proposed under Architecture below**; add a new one only for what they cannot hold.

### Visibility contract: message to consequence

**Every consequential feature should let the player identify what changed, why it changed, and what evidence they possess.** If that cannot be communicated clearly, simplify the behaviour before adding depth.

Model these distinct facts, where applicable:

1. Someone observed something or issued an order.
2. They attempted to transmit it through a particular route.
3. A recipient actually received it, or delivery failed for a recorded reason.
4. Acknowledgement was sent and received, or was absent/unknown.
5. Someone accepted the request or changed a decision because of it.
6. A task began, completed, failed or was superseded.
7. The colony learned some subset of those facts through observation, reception or later reports.

**Delivery, acknowledgement, acceptance and completion are never interchangeable.** Absence of an acknowledgement does not prove absence of delivery. Failed delivery of new information does not erase what the recipient already knows.

#### Immediate feedback

Use the existing radio log and relevant task/inspect surfaces first. These are illustrative English examples, not final localisation or delivered UI:

- With sufficient intelligence: "Enemy transmission interrupted. The western squad has not received the regroup order."
- With limited intelligence: "Enemy net disrupted. Their regroup transmission broke up; its outcome is unknown."
- Friendly response: "Evacuation request received. Mara is bringing the wounded trader to the east gate."

The first message needs evidence of failed receipt, not merely a local jammer being switched on. The third needs an accepted, assigned action, not receipt alone. Select names and locations only when actually known.

#### Concrete measurements by case

| Case | Surface and measurable fact | Honesty boundary |
| --- | --- | --- |
| Scout report | Intercept/report entry linked to a known group's new order; count known deliveries | Do not reveal hidden recipients or groups through a count. |
| Jammed order | Known net's contact history; confirmed failed deliveries, interval and reason | Interference detected and no acknowledgement heard are weaker claims than a proven failure. |
| Fallback orders | Observed group's rally/wait action; internal cause and start time | Player sees its cause only when learned; developer view can show the full reason. |
| Replacement operator | Visible retrieval, changed callsign and restored contact time | Hidden recovery is not announced to an enemy player. |
| Artillery correction | Known mission's last correction time, report age and actual accuracy inputs | Display the modifier actually read by firing logic; do not invent a predicted miss or a percentage of combat effectiveness. |
| Medical help | Reported, acknowledged, assigned, collected and assessed states with timestamps | Last reported condition and current assessed condition are labelled separately. |
| Repair | Requested, assigned, departed, arrived, work started and mobile again | Arrival is not a repair; a repair is not necessarily full recovery. |
| Weather response | Forecast issued, received and used in a decision; later actual weather | A forecast can be reasonable and wrong. Do not claim avoided deaths from a warning. |
| Trade/production | Real units requested, reserved, made, handed over; actual payment | Reservations are not output or delivery; explain expiry and cancellation. |
| Captured intelligence | Source, time, authentication and later corroboration | A captured device does not make its traffic truthful or authenticated. |
| Check-in | Due time, last heard, contact attempts and eventual response | A missed call alone does not reveal death, capture or map location. |
| Relationships/research | Actual message received, service outcome and later recognition/finding | Attribute the result to the existing service that applied it; no duplicate reward. |

#### A player can ask why

Expand an existing log entry or task card to see its known causal chain. Proposed friendly example:

| Time | Recorded fact |
| --- | --- |
| 14:02 | Trader reported an injured guard. |
| 14:03 | Request reached home through the convoy radio. |
| 14:05 | Lena accepted, carrying the required supplies. |
| 14:11 | Lena departed. |

Record cause when the service makes the transition. Do not reconstruct a story from timing alone: a squad moving after a broadcast is not proof it moved because of that broadcast. A request/order identifier connects actual transitions, including expiry, replacement and cancellation.

#### Information and display modes

Keep simulation truth separate from colony knowledge. A private developer view may show the whole causal record; player windows receive a filtered view. Interception, visual observation, acknowledgements and later reports grant different facts. Delayed reports retain both event time and time learned.

| Mode | Same known outcome, different detail |
| --- | --- |
| Plain | A plain explanation of the change and reason, if known. |
| Operator | Delivery/acknowledgement times, affected known groups and duration. |
| Engineer | Actual limiting direction, link margin, noise and delivery rule where measurable by the colony. |

Engineer mode does not reveal hidden enemy state. All modes keep the same mechanics. Do not recompute propagation in UI code.

#### Attention and fair measurement

- Put routine traffic in the existing log; use a deduplicated message for an actionable change and a letter/alert only when its severity warrants one. Group repeated failures by task/net rather than flood the screen.
- Show successful use too: reports delivered, orders accepted, recovery completed. A failure-only system makes functioning radios seem inert.
- Measure actual transitions: failed deliveries, time without contact, older reports used and tasks completed. Define each interval's start/end and denominator before showing a rate.
- Never label an internal failed-delivery counter as intelligence the colony possesses. A known-only count must say its scope and cannot leak hidden groups by subtraction.
- Do not claim "three lives saved" or "23% less effective" without a real rule establishing that quantity. The available evidence may support only "warning caused return" and "storm arrived later".

### Architecture and performance proposal

Use existing services and small working slices, not a new universal communications framework built ahead of consumers.

- Radio owns links, compatible routing, security and transmission outcome. Medical, Vehicles, Farming, Chemistry, Weather, trade and research own their decisions and effects. UI reads their records and delegates actions.
- A shared causal/task history useful beyond Radio belongs in D'thorga Framework core with its first consumer; radio-specific policy remains in Radio. Examine existing histories first and hold any new shared rule in a code guard.
- Keep stable source/order/task identifiers, event kind, event time, source and recipient references, delivery result/reason, resulting action reference and the evidence permitting player disclosure. Choose the smallest persisted schema the first slice actually needs.
- Save authoritative orders, pending requests and bounded history only where continuity requires them. Do not save derived links or duplicate patient, vehicle, faction or production state. Handle destroyed pawns/things and old saves without dangling references.
- No whole-map or per-pawn every-tick scan. Trigger on a real sighting, issued/changed order, radio equipment change, operator loss/recovery, delivery attempt, task transition or scheduled check-in. Coalesce movement/link refreshes through existing bounded caches; cap attempts and spread large batches.
- Per meaningful message: inspect the relevant group's known recipients and needed cached routes, not all pawns against all pawns. Logs append on transitions; count updates do not require a second simulation pass.
- Compute a filtered detail view only when opened/selected. Disabled pictures have no drawing work. Cheap textual states precede any new map overlay.
- Before implementing a slice, specify maximum groups/recipients/messages, refresh cadence, retry limits, retained events and invalidators. Current numerical budgets are deliberately unspecified; measure the chosen slice rather than invent a cost claim.
- Record performance before/after on the owner's colony only with permission and a save-first instruction. Synthetic checks are useful engineering evidence, not an owner gameplay verdict.

**Cross-game boundary:** causal records, disclosure rules and bounded histories can be game-free if another game needs them. RimWorld pawn groups, Lords/jobs, Scribe references, radio links and windows remain engine-specific. A later game needs adapters for actors, orders, clocks, delivery and observable events; do not add a cross-game runtime dependency for this design alone.

### Risk and settings proposals

Grades are agent proposals and stay advisory: the owner chose to judge each slice's risk and default when it is selected (8 Dec 2026). Each separately risky behaviour needs its own off switch under the shared design rule; high risk starts off. No settings are added here, and final labels/page placement must accompany any implementation delivery.

| Behaviour family | Proposed risk and default | Reason |
| --- | --- | --- |
| Civilian listening, ordinary calls, honest status/history | Low; on | Opportunity and explanation, without automatic loss or danger. |
| Enemy sharing sightings, hostile corrected artillery, acting on false orders | High; each off | Can cause deaths through stronger targeting or deception; do not bundle with harmless chatter. |
| Recovery missions, hazardous industrial response, emergency cooperation with enemies | High where dispatch exposes people; each off | A responder may die; keep advisory communication separate from automatic dispatch. |
| Disrupting enemy orders and recovering enemy equipment | Low to player when beneficial only; on | Reassess separately if symmetric enemy jamming puts player people or equipment at risk. |
| Existing emitter hunting and existing jammer effects | Existing settings remain authoritative | Do not reset defaults or add duplicate controls through this record. |
| Supernatural impersonation | High; off, Anomaly required | Deliberate deception can expose people; ordinary radio remains usable without it. |

Do not automatically add goodwill, mood, production, accuracy or research bonuses just because traffic exists. Any such outcome must be owned by a named existing rule or a separately designed effect.

### Suggested slices and acceptance

The owner chose the trader arrival/help call first (8 Dec 2026), then squad reporting, then casualty handover, as the agent proposed. This refines the discussion's three first picks (squad reports, casualty calls and trader arrival) into a small implementation order for the owner to revise in Decisions.

1. **Trader call plus visible task chain:** one actual report, one route, one acknowledgement/acceptance and one visible outcome; reuse the existing log. Establish evidence filtering with this consumer.
2. **Squad report plus fallback:** real sighting and recipient knowledge; a working path changes an order, a broken path leaves previous orders. Preserve local sight/shouts and storyteller choices.
3. **Casualty request:** reported versus assessed condition and responder ownership through Medical; a third-party responder adapter only if it earns its place.
4. **Physical NPC kit and recovery:** resolve town stock/loot rules and equipment generation before expanding NR6/NR7. Stages 1-3 must not claim this already exists.
5. **Interception, captured sets and later integrations:** security, artillery, civilian nets, research and deception in independently selected slices.

Each selected slice must demonstrate these acceptance cases with proportional rules/fixtures and an owner-facing gameplay row:

- Delivery and acknowledgement can differ; duplicate/retried messages do not repeat an order or reward.
- A broken path, expired report, changed order, absent operator and busy channel have distinct reasons where relevant.
- Restoring contact resumes or supersedes work deliberately; old orders cannot unexpectedly override newer ones.
- A hidden enemy action, recipient count or failure reason is absent from every player mode until learned.
- The displayed amount/modifier comes from the same rule the action reads; a UI never invents an effect.
- Save/load retains the chosen authoritative task/history, while links recompute; destroyed references degrade safely.
- Removing an optional integration leaves the core call valid or visibly unavailable, without an exception.
- Bounded history, retry limits and event-driven work stay within the slice's stated workload.

The owner's answers above settle the order, the visibility rule and how risk is judged. Only slice 1 is open; each later slice waits for the owner's word.

### Slice 1: the trader call (designed 8 Dec 2026)

**Status:** built: 1a (Radio 0.339.0, rows 2124-2125), 1b and 1c (Radio 0.340.0, rows 2126-2127). It is NR9's first part ([NPC radios](npc-radios.md): "a trader is heard before arriving"), and NU12 and NU16 here.

#### The owner's picks (question cards, 8 Dec 2026)

| Question | Options offered | The owner's pick |
| --- | --- | --- |
| Which land traders call ahead | Both kinds; only traders asked for by radio; only storyteller caravans | **Both kinds**: the storyteller's caravans from a town whose radios reach us (held a few hours, as trade ships heard coming already are) and traders asked for by radio |
| What the call lets the player answer | Where to come in; goods they want; help on the road; heads-up only | **All four** |
| Who sends the colony's answer | A colonist at a station; straight from the letter | **A colonist at a station**: the log shows sent, heard by the trader, and the change it made |
| A call nobody hears | They mention it on arrival; nothing at all | **They mention it on arrival**: the colony learns of the missed call only then |

#### What it does

- **Who calls.** A fresh storyteller trader caravan (not forced, not a quest's) on a player home, from a non-hostile faction that keeps
  radios (LR1, `TownRadios`): its set is one field set a few tiles out along its way in, as overheard raiders' is (RN30), heard through
  the one link budget. Heard by someone on watch (`RadioWatch.Hear`), it is held a few hours [A] and queued, one more link in the one
  hold chain on `Storyteller.TryFire`, never cancelled or changed. A trader **asked for by radio** (`RadioTraderOrder`) calls the same
  few hours before its saved arrival.
- **What the call says.** Always: who, what kind of trader, when (the heads-up). It may also carry, each from the authored rules:
  - **Where to come in**: the letter offers the map's edges and "your trade spot"; the caravan walks in at the answered spot.
  - **Goods they want**: up to three things from what their kind buys [A], each with a better price while they are on the map [A].
    The mechanism (a price factor on that trader only) is settled at build time, with the trade mods in the owner's list read first.
    **Build it once for letters too**: MD3 and MD12 of [Mail and data](../mail-and-data/mail-and-data-connections.md#one-request-two-carriers) ask for goods
    the same way, so the rule for what is wanted and at what price lives in one place.
  - **Help on the road**, now and then [A]: a guard hurt or a pack animal lame. Answered "we'll meet you", a colonist with medicine goes to
    where they come in when they arrive and treats them; a little goodwill [A] for help given, **nothing lost for none given**.
- **The answer.** The player picks in the letter; **a colonist at a working station sends it** (the next hour someone is on watch). The
  radio log then shows, as separate lines: the call heard, the answer sent (by whom), the answer heard by the trader (the same two-way
  link), and what they did. An answer not sent before they arrive: they come their own way, and the log says the answer never went out.
- **Unheard.** A call nobody hears (out of reach, jammed, nobody on watch): the caravan arrives as the game sends it, and **says on
  arrival** when it called and that nobody answered (a message and a log line). The colony learns nothing earlier.
- **Known facts only** (the owner's answer): every line says only what the colony heard, sent or saw.

#### The four questions

| Lets the player | Stops | Changes how they play | Who else notices |
| --- | --- | --- | --- |
| Choose where traders come in, ready goods they want, help a hurt caravan | Traders walking into a killbox or a fight unannounced, where a station hears them | Listening matters for trade, not only for threats; a station's reach decides who calls | The trader (enters where asked, better prices, goodwill), the colonist who answers and the one who goes to help, the radio log, the faction |

#### Risk, graded for this slice (the owner: judge each slice)

| Part | Risk | Why | Setting (agent's proposal) |
| --- | --- | --- | --- |
| Call ahead, where to come in, goods they want | **Low** | Nothing of the player's is at risk; a held trader comes later, the same caravan | "Traders call ahead by radio", **on** |
| Help on the road | **Moderate** | A colonist walks to the map's edge as the caravan comes in; the player sees the request and chooses | "Traders ask for help on the road", **on**, its own |

#### Cost

- **Storyteller caravans:** one look each time the storyteller fires an incident (the chain already looks); for a trader caravan only,
  one link evaluation from its field set to our best station, and the towns-in-reach list the faction calls keep for an hour.
- **Asked-for traders:** inside the existing 250-tick look over orders on their way (a handful at most).
- **Answers:** once a game hour, the open calls (a handful) look for someone on watch. Nothing per frame, nothing per pawn.
- **Saved:** one small record per caravan on its way (faction, map, kind, arrival, answer, state, times), removed when it arrives or
  goes; no links or prices are saved.

#### As built: 1a (Radio 0.339.0, 8 Dec 2026)

Code: `src/PhobosRadio/Services/TraderCalls.cs`. Agent choices, for the owner to revise:

- **"Your trade spot" is the edge nearest the caravan packing spot.** The game has no trade spot of its own, and the caravan's lord picks
  where it waits as it is made, so the answer decides only where they walk in. Greyed, with its reason, when no packing spot is placed.
- **An edge is greyed when no cell on it reaches the colony**, by the game's own edge finder.
- **The storyteller's faction is chosen early** by the game's own rule (as the raid warnings choose a raid's), so the call names who comes;
  its way in is put back so the game picks it again on arrival unless the answer was heard.
- **The answer is sent by whoever sits at a working desk** on the hourly look (`RadioWatch` desks), not by a new job: the colonist on watch
  is already at a station. Heard back when the link to the caravan is workable or better at the time it is sent.
- **A storyteller caravan nobody hears** is not held, so it arrives at once; its "we called and nobody answered" message comes as it does.
  An asked-for trader whose call is missed says so when it arrives, hours later.
- **Rules [A]:** `traderCallTiles` 3 (same as overheard raiders), `traderCallHours` 3 (same as the raid warning).
- Cost as written above; measured cost waits for a recording on the owner's colony.

#### As built: 1b and 1c (Radio 0.340.0, 8 Dec 2026)

- **Goods they want** come from the one rule in D'thorga Framework's core, `GoodsWanted` (Framework 0.550.0), which MD3 uses too and MD17
  will: up to three goods [A] the trader kind deals in, half of them [A] things some recipe makes, told in the call only when it is heard.
- **The price**, the owner's lean of 8 Dec 2026 ([trade price mods](../archive/trade-price-mods.md)): a postfix on `Tradeable.GetPriceFor`, run last,
  raising only the colony's sale of a wanted good to that trader's faction on that map by 1.25 [A], never above the trader's own selling
  price for it, never lowering it. It lasts 48 hours [A] from their arrival. Saved as a small `WantedVisit` record, dropped when its time is up.
- **Help on the road**: a 25% chance [A] per heard call, behind its own setting (on). The hurt pawn is wounded as it comes in (a cut or
  bruise or two [A]); a promise sent with the answer sends the nearest free colonist who can doctor with a tend job (the radio's urgent-call
  pattern). Any treatment, promised or not, is thanked with 4 goodwill [A] at the next hourly look; none costs nothing.
- **Cost**: the price postfix returns at once unless a visit is open and the colony is selling; then one list look and one nested price.
  The hurt look runs every 60 ticks only while a caravan with someone hurt is spawning (an hour at most); the thanks look once an hour.

#### Build order (agent's default)

1. **1a**: the call (both kinds), the heads-up, where to come in, the answer sent from a station, the unheard call mentioned on arrival.
2. **1b**: goods they want, after reading how the owner's trade mods price goods.
3. **1c**: help on the road, with its own setting.

### Example story

An allied trader reports a broken axle. A mechanic recognises their operator from the evening net. On the way, the colony intercepts a hostile scout reporting that convoy. The player can warn the guards, relay medical advice, send transport or jam the scout at the cost of their own contact. The log links actual messages, known deliveries, accepted tasks and outcomes. It never asserts that jamming saved the trader merely because the trader survived.

# Claude handoff: NPC radios and what the player sees of them

**Status (27 Dec 2026):** done: the trader call it handed over is built (Radio 0.339.0 and 0.340.0); every other use stays in the
design. As it stood on 8 Dec 2026: the owner answered its three choices, then four cards on the trader call: **the trader
call is designed** ([slice 1](../signals-and-defence/npc-radios.md#slice-1-the-trader-call-designed-8-dec-2026)) and **1a is next to build**;
nothing else is open. The design itself is [NPC radio uses and visible consequences](../signals-and-defence/npc-radios.md#npc-radio-uses-and-visible-consequences).

## Gotchas first

- **Only the trader call is open**, in the order 1a, 1b, 1c of its design. The owner's picks: both kinds of trader call ahead; the call
  offers where to come in, goods they want and help on the road; a colonist at a station sends the answer; an unheard call is mentioned
  on arrival. Every other NU idea and NR row waits for the owner's word.
- **The implementing session starts from `.local/handoff/2026-12-08-trader-call-and-md3.md`** (on the owner's machine): 1a, 1b, 1c, then
  mail's **MD3 production orders** and **MD17 ordering goods from towns**, as the owner chose (8 Dec 2026). **ChatGPT works beside it**
  on research and draft words only (`.local/handoff/2026-12-08-trader-call-chatgpt.md`): a study of Vanilla Trading Expanded's bank and
  contracts, the "wanted notice" mod, the trade mods that touch prices, and draft texts for the trader call. The trader call's "goods they want" and
  MD3 share one rule: see [One request, two carriers](../mail-and-data/mail-and-data-connections.md#one-request-two-carriers).
- **Two new settings come with it**, both proposed on: "Traders call ahead by radio" (low risk) and "Traders ask for help on the road"
  (moderate, its own). Tell the owner each one in the reply that delivers it.
- **[NPC radios](../signals-and-defence/npc-radios.md) owns the NR rows** and their state (NR1-NR3 and NR5 built in Radio 0.335.0 / Framework 0.548.0, rows
  2115-2118; NR4 and NR6-NR12 recorded). Never renumber them, and never mark one built from the new record. The new record's **NU01-NU21
  are idea numbers, not test rows.**
- **A raid's net today is "one figure"**: its home town's radio bands, shared by the whole raid (NR1). **No NPC carries a radio item
  yet.** Nothing may claim per-raider kit, radiomen or loot sets until NR6/NR7 are built.
- **Never add, cancel, resize or swap a raid as a radio effect.** An NPC calling home (NR10) coordinates forces already in the encounter,
  or goes through a quest or incident the owner has approved. The storyteller decides threats.
- **Radio performance comes first** (owner, 23 Nov 2026): nothing scans every pawn against every pawn, and nothing ticks that a real
  event could trigger instead. Read `src/PhobosRadio/AGENTS.md` before any radio work.
- **What the player is shown is what the colony has learned.** A hidden enemy group, recipient count or failed order never shows in any
  player mode, Engineer mode included, until heard, seen or reported.
- **Other work is waiting on this design** (see "Work that waits on it, or is close by" below): radar rows **RD20-RD23 are held until
  NPC radios settle how raiders talk** (the owner, 8 Dec 2026), and the VehicleRaid session's VR8 (town vehicles in town help, dispatches
  and scouting) builds beside it. **Message the open sessions before building** (`ListAgents`, then `SendMessage`).

## What the owner asked

On 8 Dec 2026, after the first NPC radio slice (the question card behind [NPC radios](../signals-and-defence/npc-radios.md), where the owner wrote: "NPCs should
carry their own (vehicular) radios, manpacks, etc. too, perhaps in relation to our living towns system at that. We can then, if not now,
expand on this later in many, MANY, ways"), the owner asked to:

1. Explore what enemies, allies and civilians could do with hand-helds, manpacks and vehicle radios, **especially links between
   D'thorga mods** and optional links to other authors' mods.
2. Work out **how the player sees an effect** that would otherwise be invisible, or look the same as no effect.
3. Save the whole discussion as a design record, with this handoff.

**Not asked:** building every idea. Every catalogue row, role, risk grade and order of work in the design record is the agent's proposal.

## The owner's answers (8 Dec 2026)

The three choices were answered on the Companion's Decisions page, each the agent's lean, with no further words, and removed from
`config/decisions.json`. They are recorded in [the design record](../signals-and-defence/npc-radios.md#the-owners-answers-8-dec-2026).

| Choice | The owner's answer | What it means |
| --- | --- | --- |
| Which use is built first | **Trader arrival or help call** | Slice 1 is open: **design its details with the owner by card first**, then build it. Squad reports and casualty handover wait behind it |
| What the player is shown | **Known facts in every player mode** | Plain, Operator and Engineer show only what the colony has heard, seen or been told. Full cause is for a developer view; **no full-information option for players** |
| Risk grades and defaults | **Judge each selected slice** | The design record's risk table is advice only. Each slice grades its own risk, and its setting's default, in its record before it is built |

## How the new ideas meet the existing rows

The design record's NU ideas widen the NR rows; where one matches, **build it under the NR row's number** and record it in
[NPC radios](../signals-and-defence/npc-radios.md).

| NR row (state) | NU ideas that extend it | Note |
| --- | --- | --- |
| NR4 chatter as talk of its own (recorded) | NU01 scout reports, NU06 radio use gives you away | NU06 reuses the emitter list and direction finding (RD17, EW23) |
| NR6 radios per raider and vehicle (recorded) | NU02 fallback orders, NU03 a fallen operator's set picked up | Needs real NPC kit first |
| NR7 the town's kit (recorded) | NU13 town history changes its radios | Living towns (LR1, LR29) own the kit; never duplicate town stock as loot |
| NR8 captured radios (recorded) | NU07 captured sets, NU21 Anomaly impersonation | False orders are a separate ability from listening |
| NR9 traders and travellers (recorded) | NU12 trader orders goods ahead, NU16 trader calls on arrival, NU08 casualty, NU09 repair | **The lean's first slice lives here** |
| NR10 calling home (recorded) | The storyteller boundary above | No new raid from a call |
| NR11 their jammers (recorded) | None new | EW16's Prowlers are the air form |
| No NR row | NU04 artillery corrections, NU05 talks with fighters, NU10 weather, NU11 industrial emergency, NU14 research, NU15 familiar callers, NU17 check-ins, NU18 differing witnesses, NU19 emergency net across factions, NU20 NPC listeners | A new NR row is added to [NPC radios](../signals-and-defence/npc-radios.md) when the owner picks one |

## Work that waits on it, or is close by

As of 8 Dec 2026 (latest commit `3ae24c258`, Radio 0.338.0). **Read the latest commits and the session handoffs in `.local/handoff/`
again before building**: this moves daily.

| Work | Where it stands | What it means here |
| --- | --- | --- |
| **RD20-RD23**: jamming scatters drop pods, blunts a siege's spotting, cuts calls for help, pauses beacons and drones ([radar and air defence](../signals-and-defence/radar-and-air-defence.md), Part 5) | Held by the owner: "flesh this out more before thinking about jamming more in this sense" | Once a slice settles how raiders talk (NR6, NR10), read each RD row again against it. RD22 (calls for help) and NR10 are the same call seen from two sides: build one mechanism, not two |
| **VR8, the rest**: a town's vehicles in town help, faction dispatches and scouting ([VehicleRaid tie-in](vehicleraid-tie-in.md); handoff `.local/handoff/2026-12-08-vehicleraid-vr8-npc-radios.md`) | Next on the VehicleRaid session's list; the owner picks its parts by card | Overlaps NU13 (town history changes its parties) and NU01/NU18 (reports and witnesses). Use the same "only what the colony could know" rule and `TownVehicles.Guess`; do not build a second scouting record |
| **RD17**: enemies find our running radars, jammers and stations (Radio 0.336.0, rows 2119-2121; setting "Enemies hunt our running radars and stations", off) | Built | **This is NU06 from the enemy side.** NU06 for our listeners reuses the same emitter list and direction finding; never a second one |
| **EW23**: frequency hopping, other factions' stations (Radio 0.328.0) and ours (Radio 0.338.0); hoppers are found at half the rate | Built | NU07 (captured sets) and NR8 meet this first: a hopping net is heard only by a hopper. Security for captured traffic starts from EW23's rule |
| **UA4**: a crewless aircraft keeps its round only while its radios reach home (Radio 0.333.0, Framework 0.545.0) | First slice built; step 3 in progress (`.local/handoff/2026-12-08-autonomous-aircraft-step3-on.md`) | The lost-link fallback (wait, loiter, home) is the pattern for NU02's fallback orders: keep the last order, record why |

## Where to begin: the trader call

**The seams already in Radio** (read them before designing anything new; `python scripts/query-code.py` finds the game's side):

| File | What it already does | Use for the slice |
| --- | --- | --- |
| `src/PhobosRadio/Services/RadioDiplomacy.cs` | A trader asked for by radio is saved until it arrives or is lost to an ambush (Radio 0.53.0); hostile listeners may ambush it (setting: "Hostile listeners can ambush a trader you ask for", on) | The trader's own call ahead hangs off this record; do not save a second copy of the trader |
| `src/PhobosRadio/Services/Coming.cs` | MA53: a list sent ahead of the colony's own caravans, with a promise kept or broken in MA13's ledger | The pattern for "expected, arrived, promise kept" |
| `src/PhobosRadio/Services/RadioLog.cs`, `UI/ITab_RadioLog.cs` | The station logbook and its entry kinds | **The surface for the call and its outcome**; no new window |
| `src/PhobosRadio/Services/WordOfMouth.cs` | RN45-RN49: word of mouth stands in where no radio reaches; `RadioAskCaravan` | A trader with no radio in reach stays word of mouth |
| `src/PhobosRadio/Services/TownRadios.cs` | LR1: the bands each town works | Whether the trader's town can call at all |
| `src/PhobosRadio/Services/RaidNets.cs` | NR1-NR5: one net per raid, from its town's kit | The model for an NPC net "as one figure" before real kit exists |

**The seams for a raid-side slice** (NR4, NR6-NR11, NU01-NU07), from the sessions that built them (d7 and jam21, 8 Dec 2026):

| Seam | What it is | The rule for the next slice |
| --- | --- | --- |
| `RaidNets.BandsOf(IncidentParms)` (`src/PhobosRadio/Services/RaidNets.cs`) | NR1: the town's whole kit as one band list | **NR6 (per-raider and per-vehicle kit) replaces this one function**, never a parallel path beside it |
| `RaidNets.TryHold(FiringIncident)` | NR2's hold, first in RadioNews' one chain of raid holds | Any new raid hold joins that chain |
| `RaidVehiclesBehind.Hold(map, faction, ticks)` (`src/PhobosFramework/Incidents/`) | NR5's hold, through a by-name prefix on VehicleRaid's `LordJob_VehicleRaid:CreateGraph` | On `config/patch-watch.json`; re-check after any VehicleRaid update (`python scripts/upstream.py`) |
| `JammedCalls.Jammed` and `RadioJamming` (`src/PhobosRadio/Services/RadioJamming.cs`) | Whether jamming drowns a call at a cell | **RD20-RD23 and every NPC slice read jamming only through these** |
| `RadioPropaganda.Hops(faction, rules)`, `RadioUpgrades.Hops(station)`, `RelayNode`'s hops flag | EW23: who hops | A hopping station is overheard only by a faction that hops; when raid nets listen to us or spot-jam us, use the same rule (a hopper gains about 22 dB against a spot jammer on 2 m: our own sum) |
| `EmitterHunt.cs`, `JammerHunters.cs`, `DirectionFinding.cs` | RD17: hostile towns take bearings on our running emitters (setting "Enemies hunt our running radars and stations", `emittersCanBeFound`, off) | Once raiders carry sets, their bearings go through this, behind the same setting; it may also be where NR11's enemy jammers get found |
| `Rules.xml` (Radio): `jammedRaidHoldHours` 3, `vehiclesBehindHours` 1 [A] | Rules, not settings | Change them there, not in code |

**The steps for any chosen slice:**

1. Take claims first: the Radio (and Framework, if touched) version, the new test rows, and any file being reworked
   (`python -m phobos_modkit claims list`, then `claims take ... --by <session>`).
2. Read the services above and their records; find the **smallest** extension. A shared history useful beyond Radio goes in D'thorga
   Framework core only with its first real user, held by a code guard.
3. Write down, before code: the most groups, recipients and messages; what triggers work; retries; how much history is kept; what is saved
   and what is worked out again on load; and what the player may be told.
4. Build one behaviour end to end, with its visible outcome in the radio log or the task it causes.
5. Add the acceptance checks (the design record's list: delivery and acknowledgement differ, no repeated reward from a repeated message,
   distinct failure reasons, newer orders win, nothing hidden leaks, save and load, optional mods missing, bounded work), a test row for the
   owner, the changelog entry, and the NR row's new state, all in one commit.
6. **Tell the owner every setting added, removed or given a new default** (`python scripts/mod-settings.py changes --since REV`), with its
   label, what it does, its default and where it sits.

## Design rules to keep

Restated from the design record so they are in front of you while building:

- **Delivery, acknowledgement, acceptance and completion are four different events.** No acknowledgement heard does not prove the message
  was lost; a lost new message does not erase what the recipient already knew.
- **Record a cause when the service changes behaviour.** Never work out a cause afterwards because something happened after a call.
- **Show success as well as failure.** Count real changes, amounts and times; never "lives saved" or "23% less effective".
- **One link budget and one relay chain decide reach**; channels are capacity. A radio is not a repeater unless it is registered as one in
  [the relay registry](../radio/radio-advice-and-relays.md#relays).
- **Each mod owns its outcome**: Medical the patient, Vehicles the repair, Farming, Chemistry, Weather, trade and research their own.
  Screens present and delegate.
- **A captured set gives no authority.** Listening, false orders and supernatural impersonation are three separate abilities.
- **High-risk additions each get their own off switch, starting off.** No setting was changed by this documentation work.
- Label every authored value **[A]**, and every simplification of radio or chemistry as a simplification.

## Other authors' mods

Both are possible links only, not recommendations or compatibility claims; links and dated notes are in the design record.

- **Combat Extended (CE Team)**: spotting gear for NU04. Read our existing CE tie-in and the installed 1.7 code with the tools first. On
  8 Dec 2026 its Workshop data said 1.6 and its comments disagreed about 1.7.
- **Search and Rescue (CH4ACKO3)**: a possible responder for NU08, with D'thorga Medical owning care. On 8 Dec 2026 it declared 1.6/1.7 and
  had problem reports.
- **Refresh comments first** (`python scripts/workshop-research.py`), keep every link optional, and use the existing tie-in assemblies.

## Tools for this work

| The question | The tool |
| --- | --- |
| What the owner decided | `python -m phobos_modkit decisions list --root ../../..` |
| Who holds a version, row or file | `python -m phobos_modkit claims list` |
| The game's or another mod's code | `python scripts/query-code.py` |
| A mod's Workshop comments | `python scripts/workshop-research.py` |
| What a raid or town holds in a save | `python scripts/query-save.py` |
| The test list | `python scripts/test-pass.py report` |
| Cost in the running game (**ask the owner first, and to save**) | `python scripts/perf.py` |

## Who wrote it

- The design record and the first draft of this handoff were written by a Codex session (`codex-npc-radio-design`) on 8 Dec 2026. A
  Claude session reworked this handoff the same evening, after reading the latest commits, the session handoffs and the claims board,
  and checking the code seams with the sessions that built them (d7, jam21). Both files were committed with the owner's answers.
- **No mod version, setting, code or player-guide change** came from the documentation. External links were not fetched again; their
  notes are from the discussion that day.

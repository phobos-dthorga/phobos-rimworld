# Hand-off: slice 4 of factions that plan their attacks (19 Dec 2026)

**The owner asked for this** (19 Dec 2026, card `fa-later-slices-go`: "They have my go"): slice `fa-s4`, "A town's real motor pool, and the
way in; means lost at the sending town shrink or slow a plan" (rows FA37, FA38, FA46, and FA29's and FA36's means lost) of
[factions that plan their attacks](../world/faction-attacks.md). Written by the session "fa-s4-motor-pool" before it started building, as the slice 3
one was, so a later session can pick up wherever this one stops.

**Status (20 Dec 2026):** all four steps built (Framework 0.799.0 to 0.802.0, Signals and Society 0.524.0); each step's line in the table below says which version.

## Read this first (gotchas)

- **The storyteller keeps the clock.** Nothing here makes, moves, resizes or cancels a raid. A town's vehicles decide **which** vehicles
  come with a raid the storyteller sent, and **whether a way in can be used** (our air assault); the raid's time, kind, size and sender stay
  the storyteller's, and VehicleRaid Framework's own chance of bringing vehicles stays its own (FA38). `RaidChoices` puts back what a look
  ahead chose (src/AGENTS.md).
- **VehicleRaid Framework stays optional** (src/AGENTS.md): every member is read by name, and without it a town's motor pool holds only our
  raider aircraft. Its build read is the 28 Nov 2026 one in `.local/decompiled/VehicleRaidFramework-1.7-2026-11-28/`.
- **Every saved key is pinned**: `tests/test_attack_plan_save_keys.py`. The motor pools and a plan's means get their keys there in the same
  commit. The plan's empty campaign and commander are never repurposed.
- **No new setting** [A]: the kept motor pool, and what it loses, sit under **A beaten raid weakens the town it came from** (`beatenRaidsWeaken`, on),
  which already sizes a town's vehicles by its losses (VR12, VR13); the way in from real means and means lost slowing a plan sit under
  **Enemies plan their raids** (`factionsPlanAttacks`, on), as the record's settings table says. Tell the owner if this changes.
- **Nothing per tick.** A pool's vehicles coming back are worked out from the time when the pool is read; a plan's means are looked at in the
  day's pass that already runs (`AttackPlans.Pass`).
- **Fewer air assaults is the point of FA46** ("Stops aircraft from nowhere"): a camp or a small town keeps no aircraft, so a raid from it
  can no longer arrive by our aircraft. Say so in the changelog.

## The steps

| Step | Rows | What it builds | Version |
| --- | --- | --- | --- |
| 1 | FA37 | **A town's motor pool is kept**: made once, the first time anything asks, from the same seeded roll VehicleRaid's settlement list gives today (`TownVehicles.Roll`, at the town's size, before losses), and our raider aircraft by the town's people and its faction's tech. Really lost when one of its vehicles is destroyed or taken: a raid vehicle of VehicleRaid's from that town (its home, `TownVehicles.HomeOf`), or one of the town's own on its map. Comes back one at a time over days. The town's card, its traders' vehicle on the road (LR38) and its truck (MD17) read what is at home | Framework 0.799.0, Signals and Society 0.524.0 |
| 2 | FA38 | **By road only with a pool**: a raid from a known town brings only vehicles that town has at home, as many as it has (VehicleRaid's own chance and list still decide when and from what; a pick the town lacks is refused, and VehicleRaid moves on to the next). A town's own map shows only what is at home. A raid from a town with none brings none | Framework 0.800.0 |
| 3 | FA46 | **By air only from a town with aircraft in range**: our air assault can be used only when the raid's home keeps a raider aircraft of ours at home that can fly there and back on a full tank; the aircraft sent are the town's, and one destroyed or taken comes off its pool | Framework 0.801.0 |
| 4 | FA29, FA36 | **Means lost shrink or slow a plan**: a plan notes its town's vehicles and fighters when it starts gathering. Each day's pass compares: losses since make it slip (a share of its gathering again; a ripe plan back to gathering), and a town left with less than half of what it gathered stands it down, told if known. The interim of slice 3 (the colony's people coming to the town stand every plan down) becomes a slip by itself; what is lost there decides the rest. A town's own fighters lost on its own map now count as its losses (LM3) | Framework 0.802.0 |

**Left out, and why** [A]: fuel bought up (FA29's "buy up the fuel") needs a town's fuel stock, which nothing keeps yet (the living economy
keeps prices, not stores); boats (the slice table's "and boats") wait for slice 5's sea side and FA55; vehicles out on a raid are not marked
away, so two raids at once may each bring the same vehicle (rare: one plan per faction, FA7); a pool's vehicles come back by time, not from
the town's savings, as Signals and Society's savings are for radios today.

## Figures (all [A], for the replay of slice 6 to set)

- One vehicle back every 15 days per town (`PhobosFramework_MotorPools`'s `replaceDays`).
- A raider aircraft for each 400 of a town's people, at most 3 (the air assault's own most per raid); none below 400.
- An aircraft's raid reach: half of what a full tank flies (there and back), by Vehicle Framework's own fuel sums (`ReachRule.FlightTiles`).
- A plan stands down below half of the means it gathered; each share lost slips it by that share of its gathering days.

## What done looks like

- Each step its own version, with `slice fa-s4` in its changelog's opening paragraph and its built mark in `config/designs/fa.json` (a piece
  per step), test rows claimed first, seen notes mapped in `config/test-evidence.json`, and the record's status line and an as-built section
  updated.
- The gate passed before each commit; named paths only; pushed; claims released.
- Send the fa-s6 session (the tools) the new save keys and their defaults once committed: its plans report and a check read them.
- Questions for the owner go to `config/decisions.json` with `slices: ["fa-s4"]`; the build goes on with the lean.

**Linked from [the F-35B in the air](../aircraft/vehicle-f35b.md#the-f-35b-in-the-air-against-aircraft-23-dec-2026)** (23 Dec 2026, design only): the motor pools this slice built are where enemy aircraft come from; nothing here changes.

# VehicleRaid Framework tie-in (NM15)

**Status (8 Dec 2026):** slice 1 built (Framework 0.533.0); slices 2 to 4 proposed, each on the owner's word.

**The owner's word:** "Switch on and build the tie-in" (Decisions page, 8 Dec 2026), and "Make it a soft-dep though" the same day. The study
behind it is in [new-mods-review-2026-12-07.md](new-mods-review-2026-12-07.md#vehicleraid-framework-studied-nm15-8-dec-2026).

## How it ties in

**A soft dependency** (owner): nothing of ours references VehicleRaid Framework's assembly or requires the mod. Every member is read by
name, in full (`"VehicleRaid.CompVehicleHover:IsAirborne"`), so `python scripts/check-targets.py` checks them; without the mod each
lookup is null and nothing changes. Read from our decompile of its 28 Nov 2026 build (`.local/decompiled/VehicleRaidFramework-1.7-2026-11-28/`):
its public source stops in May 2026, so after each of its updates the names are checked again.

## Slices

| # | What | State |
| --- | --- | --- |
| VR1 | **Its aircraft are in the air to us.** It keeps "airborne" on its own hover comp, not the vehicle's class, so our one reader of on-map flight (`OnMapFlight`) took them for parked. It now reads the comp too, so everything that asks (34 places: our radar's map picture, air defence, evasion, ground fire, landing and the rest) sees them flying, at their height | **Built** (Framework 0.533.0) |
| VR2 | Warning by radio: its convoys and air raids heard or seen coming, through ground listening and the living region | Proposed |
| VR3 | Its traders' vehicles in our town trade and contracts | Proposed |
| VR4 | What its raids leave: wrecks to our salvage, captured vehicles to our health and parts (mostly works already: our salvage takes any faction's vehicle) | Check in play first |

## VR1, the four questions (shared rule)

- **Lets the player:** see its raiders' aircraft on the radar scope and shoot them down with air defence, as any other aircraft.
- **Stops:** our rules that hold for an aircraft in the air no longer treat its flying raiders as parked (shot at by ground guns as if
  landed, for one).
- **Changes:** an air raid from it becomes a radar and air-defence fight rather than an unseen one.
- **What outside notices:** the radar watch (its bell and letters), the air defence batteries, and the raiders, who can now be shot down.

**Risk:** low. Nothing of the player's is put at risk by the reading itself; it is the raid, the storyteller's choice, that brings the
danger, and we change nothing about it (shared rule: never override the storyteller). No setting of its own.

**Cost:** one look through a vehicle's comps the first time its Def is asked about, then a dictionary read and a property read per
question; nothing new ticks. Without the mod, one failed type lookup at the first question.

**Other factions' vehicles** (vehicles rule): this is about them; it works for any faction's VehicleRaid aircraft, the player's included
if they capture one.

**Unconfirmed [I]:** whether our missiles' hits bring its aircraft down as its own crash code expects (its `HoverState.Crashing`). Only
play shows it; test row 2096.

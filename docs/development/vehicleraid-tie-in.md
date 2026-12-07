# VehicleRaid Framework tie-in (NM15)

**Status (8 Dec 2026):** VR1 built (Framework 0.533.0); VR2 built (Framework 0.534.0, Radio 0.324.0); VR3 and VR4 found to work through what we have already, by code reading, so no code for them (owner: "Continue with VR2, VR3, and VR4", 8 Dec 2026); VR5 built (Framework 0.535.0, Vehicles 0.144.0).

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
| VR2 | Warning by radio: its convoys and air raids heard or seen coming. Its raids are the game's own (below), so all five warnings already held them; what was missing is that they may bring vehicles, now said in the radar's identification and in overheard talk | **Built** (Framework 0.534.0, Radio 0.324.0) |
| VR3 | Its traders' vehicles in our town trade and contracts | **Works already** [code]: its traders are the game's trade caravans with vehicles added, so our trade postfix counts them in the towns' savings; a trade it refuses for weight counts nothing |
| VR4 | What its raids leave: wrecks to our salvage, captured vehicles to our health and parts | **Works already** [code]: its raid vehicles are ordinary Vehicle Framework vehicles of any Def, so our salvage, health and parts take them as any faction's; its hotwire job is its own way to capture one. Play shows the rest; nothing built |

| VR5 | **Our vehicles in its raids, on purpose only.** Its Auto-fill put every vehicle into every faction's raids, ours included (tractors, ploughs, trailers, the T400's rear half); a by-name postfix on its `CanAutoFillVehicle` now leaves out ours unless the Def carries `PhobosRaidVehicle`. A preset in Vehicles' `Mods/VehicleRaid/NaturalRaidPresets` adds the Osprey for outlanders and pirates | **Built** (Framework 0.535.0, Vehicles 0.144.0) |

## VR5, what it rests on (8 Dec 2026)

- **The owner's word:** "Ship our preset", then, told a preset cannot keep anything out, "Keep ours out + tiny preset" (question cards,
  8 Dec 2026). Prompted by the owner's screenshots of its settings.
- **What was found [code]:** its Auto-fill takes every `PawnKindDef` whose race is a vehicle, for every raidable faction, leaving out only
  sea vehicles, gravships and (by a setting) unarmed ones; with "Auto-fill transport vehicles" on, as the owner has it, that is every land
  vehicle. Mod presets (`NaturalRaidPresets/*.xml` in any loaded folder) are merged at start-up by `VRF_PresetMerger.AddMissing`: entries
  are only added, never changed, so a player's own choice stands, but a deleted entry returns at the next start (untick it instead). A
  raid entry with `helicopterMode` gives that one raid vehicle its hover comp (`VRF_VehiclePreparation`), so no Def patch is needed and
  the player's own Ospreys are unchanged.
- **Agent choices [A], for the owner to revise:** the Osprey only (the rest of our fleet is work vehicles); the game's outlanders
  (`OutlanderCivil`, `OutlanderRough`) and pirates (`Pirate`), not tribes or the Empire; raids only; 300 points of the raid; raids of
  1500 points or more. Our vehicles are kept out of Auto-fill by package ID (`PhobosDthorga.`), so a new vehicle of ours is out by default.
- **Four questions.** Lets: the player meet raiders who fly in by Osprey, on the radar (VR1). Stops: our work vehicles arriving with
  raiders. Changes: what Auto-fill writes into its lists. Outside notices: only its settings window and its raids.
- **Risk [I], the one to watch:** the Osprey flies on the map by our own flight, and a raid Osprey also gets VehicleRaid's hover comp.
  Whether the two fight over it (jerks, stalls, a vanish) only play shows: test row 2098.
- **Cost:** a look at one Def per vehicle when Auto-fill is pressed; the preset is read once at start-up by VehicleRaid. Nothing ticks.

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

## What VR2 to VR4 found (8 Dec 2026)

- **It ships no raid incidents of its own** [code]: its `IncidentWorker_VehicleRaid` and trader workers are for content mods to use, and
  the one that does (an Empire add-on) is 1.6 only. In play, its vehicles are added to the game's own raids as they arrive
  (`Patch_NaturalRaidVehicleInjector`, `Patch_PrepareResolvedVehicleRaid`), for a faction it has vehicles set for, at its chance
  (35% by default). So our radar, overheard radios, allies' warnings, town letters and word of mouth already held them.
- **VR2, the four questions.** Lets: the player know a raid may come with vehicles and ready air defence or anti-armour. Stops:
  nothing. Changes: two warning letters gain a line. Outside notices: only the letter. Risk: none to the player's things; the
  storyteller's choices are untouched (the vehicles are still rolled by it, after our hold). Cost: one search of its short faction
  list per warning. Soft dependency, read by name in `Phobos.Framework.Incidents.RaidVehicles`; a changed name logs once and goes quiet.
- **Simplification [A]:** the allies', town and word-of-mouth warnings do not add the line, since they hold the raid before its faction
  is chosen. Ground listening is not tied in: it hears what is on the map, and its vehicles there are ordinary vehicles already.
- **Inference [I]:** VR3 and VR4 rest on code reading; the owner's play has the last word.

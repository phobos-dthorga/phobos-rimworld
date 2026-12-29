# VehicleRaid Framework tie-in (NM15)

**Status (8 Dec 2026):** VR1 built (Framework 0.533.0); VR2 built (Framework 0.534.0, Radio 0.324.0); VR3 and VR4 found to work through what we have already, by code reading, so no code for them (owner: "Continue with VR2, VR3, and VR4", 8 Dec 2026); VR5 built (Framework 0.535.0, Vehicles 0.144.0). VR6 to VR9 chosen by the owner (question card, 8 Dec 2026, all four); VR9 built (Framework 0.537.0); VR7 built (Vehicles 0.145.0, by phobos-rimworld-2b, handed over by this session), and its Companion plugin (D'thorga VehicleRaid Lists, Companion 0.163.0); VR10 built (Vehicles 0.146.0); VR6 built (Framework 0.548.0, Radio 0.335.0, as NR1 to NR3 and NR5 of [npc-radios.md](../signals-and-defence/npc-radios.md)); VR8 next. Session phobos-rimworld-b9 held the tie-in and released it with its handoff; **phobos-rimworld-bc holds it from 8 Dec 2026**, on the owner's "Let's continue!". VR11 to VR15 (the living towns, [below](#with-the-living-towns-vr11-to-vr15-8-dec-2026)) are built (Framework 0.543.0, Radio 0.332.0; VR13 reworked in Framework 0.546.0).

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
| VR6 | **Raid radio chatter, and our jamming of it**: built as the first slice of [raiders' and other people's radios](../signals-and-defence/npc-radios.md) (NR1 to NR3, NR5): a raid's net is its home town's radios; our aircraft over them drown it (they regroup, or move bands); our own jammer deafens our listening; our map's jammers where they come in leave its vehicles behind its people | **Built** (Framework 0.548.0, Radio 0.335.0) |
| VR7 | **Our armed vehicles in all four of its lists, and templates for players**: the Talus, Busbar, Kelly, Ullage and C-27J join the Osprey for outlanders and pirates, in Raids, Settlements, Outposts and Ambush. Their guns and armour come from its own `upgradeLoadouts`, fitted at spawn, so no C# was needed. Six commented templates in `Mods/VehicleRaid/Templates` (never loaded) and a guide, `docs/modding/vehicleraid-lists.md` | **Built** (Vehicles 0.145.0); its Companion plugin built (D'thorga VehicleRaid Lists, Companion 0.163.0) |
| VR8 | **Its settlements and outposts** in our town help, dispatches and scouting | Next |
| VR9 | **Its Hover Config list shows only what can fly**: our vehicles that cannot fly are left out while that list is drawn (`Patch_VehicleRaid_HoverList` in `PhobosFramework.Vehicles/Service/VehicleRaidHoverList.cs`). The rule is `PhobosRaidVehicle.FitForRaids`, shared with VR5, or the Def is an aircraft. Its other readers of the list are none in its 28 Nov 2026 build, and the filter is on only during that draw. Cost: one filtered copy, kept while its list is the same | **Built** (Framework 0.537.0) |
| VR10 | **Every vehicle of the mods we tie into, in its lists too**: a second list based on ours, with each land and air vehicle of 19 tied vehicle mods (about 65 vehicles) for outlanders and pirates in all four lists, one preset per mod in `Mods/VehicleRaidTied/<Mod>/NaturalRaidPresets`, loaded only when that mod and VehicleRaid are both active. Boats, trains and mods we don't tie into are left out. Made with D'thorga VehicleRaid Lists' writer. Details below | **Built** (Vehicles 0.146.0) |
| VR11 | **A town's vehicles on its card** (VR8's first part): "Its vehicles" beside "Its fighters", as far as you know the town | **Built** (Radio 0.332.0) |
| VR12 | **A town's vehicles sized to the town**: its settlement and outpost vehicle budget scaled by the town's people and the losses it still feels | **Built** (Framework 0.543.0; one patch, on the patch watch) |
| VR13 | **A raid vehicle's crew count against their home town, each for themself**; those who go home alive count no more | **Built** (Framework 0.543.0; reworked in 0.546.0) |
| VR14 | **Convoy chatter names its town** (VR6 on LM1) | **Built** (Radio 0.332.0) |
| VR15 | **A town's aircraft named on our radar** [A, speculative] | **Built** (Radio 0.332.0) |
| (LR38) | **A town's vehicle rides with its traders on the road** ([living-region.md](../world/living-region.md#lr38-the-ties-as-built-radio-03570)): MD17's truck choice, at VehicleRaid's settlement chance; named on the party's panel, parked empty by the goods in a fight | **Built** (Framework 0.561.0, Radio 0.357.0) |

## With the living towns, VR11 to VR15 (8 Dec 2026)

**The owner asked** (8 Dec 2026): "What do we have, or could we have, regarding Vehicle Raids and our living towns system?", then to take
into account what is about to be built and to work with the other open sessions; then "Let's continue!". Agent's design [A] throughout,
for the owner to revise.

**What it rests on [code]:**
- **No town keeps a fleet in VehicleRaid.** A settlement's vehicles are rolled when its map is made (`Patch_SettlementVehicleInjector`,
  a postfix on `GenStep_Settlement.ScatterAt`), from the faction's list and a budget (`VRF_CaravanBudgetUtility.GetBudget`): a figure
  from its settings plus, where set, **the player's colony wealth ÷ 50** (capped). The town itself never enters it, so a metropolis and
  a vicus, or a town that just lost half its fighters, field the same.
- **What a town is already ours:** LM1 gives each raid a home town; LM3 and LM4 keep its losses (`TownLosses`) and thin its defenders
  (`TownLosses.DefenderShare`, `ThinDefenders`), which is Toxo's "Its fighters: 100% of its usual defenders"; LR28 gives its people.
- **An outpost's count can be known ahead [code]:** `VRF_OutpostVehicleCounter.CountExpectedVehicles(faction)` is seeded by the faction,
  so what a scout reports is what is met. Settlements have no such reader; VR11 would work theirs out the same way, from the same lists.

| # | What | How | Four questions | Cost |
| --- | --- | --- | --- | --- |
| VR11 | "Its vehicles" on a town's card (**built**, Radio 0.332.0) | Read its faction's settlement list by name (as VR2 reads its settings), the budget as VR12 would make it, shown by how well you know the town (a guess, a count, the kinds). Nothing is shown that nobody could know | Lets: plan an attack or a trade trip. Stops: nothing. Changes: nothing in play. Notices: you | Worked out when the card opens; nothing ticks |
| VR12 | A town-sized vehicle budget | A by-name postfix on `GetBudget` for the Settlement and Outpost contexts, scaling by the town's people against its kind's usual, and by `DefenderShare`. **A patch**: its lists cannot say this. Goes on the patch watch (`config/patch-watch.json`, b6's page) | Lets: a beaten town be weaker in armour too. Stops: a vicus fielding a metropolis's armour. Changes: vehicles at a town you visit, never a raid (storyteller untouched). Notices: whoever attacks a town | One sum when a map is made |
| VR13 | A vehicle's crew count | **As reworked (Framework 0.546.0; the owner, 8 Dec 2026: "Shouldn't a lost vehicle count as the vehicle's occupants that were present at the time, and only then, if they happened to die, or be captured")**: no flat figure for a vehicle. Each of its crew killed, downed or taken counts one fighter for the town their group's raid is from (`TownLosses.Left` with the group, `TownVehicles.HomeOfGroup`); a wrecked vehicle counts nothing by itself. Anyone counted as downed or taken who later goes back to the world alive with their own people (carried off, released, ransomed or exchanged: `WorldPawns.PassToWorld`) gives the town that fighter back, the raid's own people as well (`TownLossRule.Returned`) | Lets: losses be what was really lost. Changes: its savings and defenders, by LM3's rules | One look along a short list per person lost or passed to the world |
| VR14 | Convoy chatter names its town | VR6 built on `RaidVehicles.MayBring` and LM1's home town: "armour from Red Cut on the east road" | Lets: know who is coming and with what | When the raid is held for its warning |
| VR15 | A town's aircraft on our radar [speculative] | A raid's or trader's flier tagged with its home town, read through 1d's `AircraftSenses.Current` contacts, never a copy | Lets: "a Red Cut helicopter" | Per contact already worked out |

**Agreed with other sessions (8 Dec 2026):**
- **jam21 (phobos-rimworld-52), jammer-found raids:** its raid moves raiders to `LordJob_PhobosForJammer`. VehicleRaid's vehicles keep
  their own lord whose `naturalRaidLord` is the raid's infantry lord, and leave the map ("RaidNaturalExit") if that lord is gone. Told by
  this session; jam21's postfix now runs before VehicleRaid's (`HarmonyBefore("VRF.VehicleRaidFramework")`, `Priority.First`), so its new
  lord is the parent; vehicles are not steered to the jammer. Test row added by jam21. VR14 waits for that work to land.
- **phobos-rimworld-1d, autonomous aircraft:** no town work; VR15 reads `IAircraftSenses` and asks 1d for any new question on it.
- **phobos-rimworld-b6, patch watch:** VR12's patch, if built, is added to its watch.

## VR7, what it rests on (8 Dec 2026)

- **The owner's word** (question cards, 8 Dec 2026): all five vehicles offered (Talus, Busbar, Kelly and Ullage armed, C-27J with its
  gun kit); all four lists; outlanders and pirates; "Also a Companion page", then "The Companion page should be a plugin".
- **Armed at spawn by its own feature [code]:** each entry's `upgradeLoadouts` lists node keys; its `VRF_VehiclePreparation.ApplyUpgrades`
  picks one loadout at random and runs `FinishUnlock` in prerequisite order, skipping (with a warning) any node whose prerequisites
  are missing. So each loadout lists its prerequisites (the gun ring before a ring gun or the weapon station). This replaces the
  "fit kits in C#" path this record used to name.
- **No new raid marks.** Presets need no `PhobosRaidVehicle`; marking the trucks would put them back into Auto-fill and the Hover
  Config list (VR5, VR9). Only the Osprey stays marked.
- **Agent choices [A], for the owner to revise:** points and smallest raid (Talus 250 from 800, Busbar 200 from 800, Kelly and Ullage
  300 from 2000, C-27J 400 from 2500, Osprey 300 from 1500); the loadouts; the aircraft fly in on raids only and stand parked at
  settlements and outposts; neither aircraft lies in ambush.
- **A protected Spartan in richer raids** (Vehicles 0.190.0; [aircraft protection](../aircraft/aircraft-protection.md), GP23; the owner's card of 29 Dec 2026): a second entry in the raids list of the same
  three factions, 550 points from raids of 5,000 [A], with crew armour beside the gun kit and the defensive aids. **It has a pawn kind of its own**
  (`Phobos_C27J_Protected_PawnKind`, in `Mods/VehicleRaid/Defs`): VehicleRaid's preset merger keeps one entry for each kind and skips a second [code]. It is the same aircraft,
  and has a line of its own to untick in VehicleRaid's window.
- **The AC-130U Spooky II is in none of the lists, on purpose** (Vehicles 0.193.0): raiders bring her only if the player switches her on (the owner's card `gs-raiders-fly-her`, 29 Dec 2026;
  [her record](../aircraft/vehicle-ac130u.md), GS30). `tests/test_ac130u_not_raided.py` fails if she joins one. A template for that switch is slice `gs-s8`.
- **Four questions.** Lets: the player meet armed technicals and transports, and capture them with their fittings. Stops: nothing.
  Changes: raids and attacks on bases bring our trucks. Outside notices: VR1 and VR2 (radar, warnings) already see them.
- **Risk [I], to watch:** the C-27J gets VehicleRaid's airplane flight as a raider, as the Osprey does its hover (test row 2098);
  on-map, our own flight may fight it.
- **Cost:** read once at start-up; nothing ticks.
- **Next: a D'thorga Companion plugin** that builds such a list from picks (the owner: a plugin, not a built-in page). Handed off
  in `.local/handoff/2026-12-08-vehicleraid-lists-plugin.md`.

## Patches kept, and watched for retirement (owner, 8 Dec 2026)

**The owner asked why we patch a mod built on freely edited lists.** Its presets (`NaturalRaidPresets/*.xml`) can only add entries,
never remove or hide one, and two of its features ignore the lists and walk every vehicle in code: Auto-fill (VR5's guard) and the Hover
Config list (VR9). Neither has an exclusion list or a tag a Def can carry, so "leave ours out" cannot be said in its XML today.

**The owner's word** (question cards, 8 Dec 2026): VR9, "Keep the patch, and monitor the mod for the ability to add certain features as
this in the future. We actually might need a Companion page for this very ability"; VR5, "Similar to as before" (keep it, and watch).

- **What would retire each patch:** an exclusion its presets or a Def can express (a "never auto-fill" or "not in hover list" flag, a
  per-mod exclusion list, or Auto-fill skipping kinds a preset already holds as disabled). When one appears, the patch becomes XML.
- **How it is watched now:** `python scripts/upstream.py` already flags an update that changes the methods we patch
  (`VRF_SettingsUI.CanAutoFillVehicle`, `DrawHoverVehicleList`, `VRF_VehicleKindCache.AllVehicleDefs`); each such update is read for a
  new extension point as well. VR6 to VR8 add no patch to it: they read from our side, and VR7 is preset XML only.
- **The patch watch, built** (the owner's answer to `patch-retirement-watch`, "Build the page", 8 Dec 2026): both patches are watches in
  `config/patch-watch.json`, read by phobos-modkit's `patch-watch` (1.219.0) and D'thorga Companion's **Patch watch** page (0.164.0,
  D'thorga Patch Watch). Each names **signs** of the feature in VehicleRaid's own files (a field or type with "AutoFill" or "Exclu", or
  "HoverExclu"; words in its XML); what was there already on 8 Dec 2026 (its three Auto-fill settings) is ignored. Home says when a
  sign appears, or when VehicleRaid changes after a watch's `checked` date; read the update, then move `checked`. A sign is a lead,
  never a verdict.

## VR10, what it rests on (8 Dec 2026)

- **The owner's word** (question cards, 8 Dec 2026): "a second list that's based off the first, and includes all the other vehicles in our
  purview as well, even though it includes ones from third-party developers"; then "Every land and air vehicle", "Tiers like the first
  list" and "One file per mod, gated".
- **Why a file per mod [code]:** `VRF_PresetMerger.AddMissing` adds an entry by its PawnKind name without asking whether the PawnKind
  exists, and the player's settings keep it. One file naming every mod's vehicles would leave entries behind for vehicles the player
  doesn't have, so each file sits in a folder `LoadFolders.xml` loads only beside its mod (`IfModActiveAll`).
- **Which vehicles:** every land and air vehicle of the vehicle mods with a tie-in folder in D'thorga Vehicles: Vanilla Vehicles Expanded
  and its Tier 3, HUMVEE, RimThunder Core, Roaring Tiger and Desert Sabre, GTek's L-ATV and MaxxPro, Frontline Workshop, BMP-1, Harrier,
  Hind, Mongoose, Close Air Support, EA-6B Prowler, UH-60 Black Hawk, Transport Helicopters, C-17 Globemaster and RimArrow. Left out:
  boats (VehicleRaid leaves sea vehicles out of raids too), Trains of the Rim (they need rails), and vehicle mods we don't tie into.
  **Added 22 Dec 2026 (Vehicles 0.171.0):** the Apache and Alligator, the C-130 and C-295 (all heavy), and Progression: Waste's garbage
  truck (light, ambushes too). **Added 29 Dec 2026 (Vehicles 0.194.0):** the AH-1W SuperCobra (heavy, as her sisters).
- **Agent choices [A], for the owner to revise:** each vehicle's tier: light 250 points from 800-point raids (cars, bikes, MRAPs, the
  HUMVEE, VVE's light armed cars), medium 350 from 1500 (APCs, the HEMTT, helicopters, VVE's armoured cars and transport aircraft),
  heavy 500 from 2500 (tanks, the howitzer, attack jets, the Hind, the Goliath, the C-17); helicopter or aeroplane flight for each
  aircraft; the loadouts, from each vehicle's own upgrade tree (everything that fits together in tree order, then up to two more starting
  from a node the first left out). Upgrade nodes our own patches add (the MaxxPro's extra mounts, the transport helicopters'
  self-protection) are not in them, because the plugin reads the Defs as their mods wrote them.
- **Unconfirmed [I]:** the BMP-1 isn't in the owner's mod list, so its four PawnKinds are taken as each vehicle's `defName` plus
  `_PawnKind` (the BMP-1 might name its own); a wrong name only adds an entry that never spawns. Aircraft that fly by their own mod also
  get VehicleRaid's hover comp on a raid, the same risk as the Osprey (test row 2098).
- **Four questions.** Lets: the player meet raiders in the vehicles of the mods they have. Stops: nothing. Changes: what VehicleRaid's
  lists hold at start-up, only adding. Outside notices: only its settings window and its raids.
- **Cost:** VehicleRaid reads the files once at start-up. Nothing ticks.
- **A next game** would need its own raid-list mod's format as data in the plugin, and nothing here.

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

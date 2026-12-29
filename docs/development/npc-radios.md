# Raiders and other people's radios (8 Dec 2026)

**Status (30 Dec 2026):** NR4 (their talk on the road), NR6 (one raider carries the radio), NR7 and NR10 (the call home) are **built** in slice `si-s2`: [intercept files](signals-intelligence-files.md)
(Signals and Society 0.609.0, Framework 0.1004.0). What a group loses when that raider falls is built in 0.612.0. Call-signs and a set in each raider's vehicle are not. Help sent on a call will not be: the owner's answer.

**Status (8 Dec 2026):** slice 1 (NR1, NR2, NR3 and NR5) is **built**, as VR6 of the [VehicleRaid tie-in](vehicleraid-tie-in.md): D'thorga Radio
Framework 0.335.0 with D'thorga Framework 0.548.0, test rows 2115 to 2118. NR4 and NR6 onward are recorded, not built. Each later slice waits for the
owner's word.

## The owner's word

Asked what our jammers should do to a raid's radios as it comes (question card, 8 Dec 2026), the owner chose all four offered: "They're held longer",
"Vehicles fall behind", "Our jammer deafens us too", "Chatter only, no effect" (chatter stays as it was, with the effects added), and added: "NPCs should
carry their own (vehicular) radios, manpacks, etc. too, perhaps in relation to our living towns system at that. We can then, if not now, expand on this
later in many, MANY, ways."

**Rules kept:** we may slow or disorganise a raid on its way in; we never cancel, resize or swap it (`src/AGENTS.md`, the storyteller). Radio
performance first (`src/PhobosRadio/AGENTS.md`): nothing ticks.

## What it builds on

- **RN30, overheard raiders** ([radio-life-on-the-air.md](radio-life-on-the-air.md)), with the least of **EW17** ([electronic-warfare.md](electronic-warfare.md)): a
  raid's net as one field set a few tiles out, heard through the one link budget.
- **EW3, jamming on links between tiles**: each end hears its own map's jammers and any jammer flying over its tile. So our own jamming already drowned
  our listening (NR3 only says so), and an aircraft with a jamming pod (EW10) or a Prowler (EW4) over the raiders' tile drowns theirs.
- **LR1, each town its own radios** ([living-region.md](living-region.md)): `TownRadios.PartsOf(town)`, the bands each town works.
- **LM1, a raid's home town** ([location-matters-lessons.md](archive/location-matters-lessons.md)), and VR14 (the overheard letter names it).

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
| NR9 | **Traders and travellers carry radios too**: a caravan in trouble calls for help; a trader is heard before arriving | The trader call, [slice 1 of NPC radio uses](npc-radio-uses-and-evidence.md#slice-1-the-trader-call-designed-8-dec-2026) (owner's picks, 8 Dec 2026): **built**: 1a (Radio 0.339.0: call ahead, where to come in, answer from a station, unheard call mentioned on arrival), 1b and 1c (Radio 0.340.0: goods wanted, help on the road) |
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

**Linked from [mail and data from anywhere](remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X40: a town's own cells used by its leave; the town knows you are there.

**Linked from [signals intelligence](signals-intelligence.md)** (29 Dec 2026, design only): the ways forward are on a design list now: NR4, NR6, NR7 and NR10 in slice `si-s2`, NR11 in `si-s12` and NR8 in `si-s16`. NR9 is built and only read from. A raid party's set would be an emitter only while the ledger of traffic says it is sending (SI3).

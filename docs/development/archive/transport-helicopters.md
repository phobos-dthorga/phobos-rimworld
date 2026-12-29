# The Chinook and Caracal in the fold (1 Dec 2026)

**Status (1 Dec 2026):** built: D'thorga Vehicles 0.137.0 (their systems and figures, our dispensers on their
Self-Protection Suite), D'thorga Patches 0.53.0 (their build costs as parts bills; flare loading under Rearm and refuel). The owner's
answers of 1 Dec 2026 built in Vehicles 0.138.0 and Framework 0.398.0: whose hook and searchlight is a setting, ours only by default; the
Cherokee shares the T55. Test rows 906 and 907 (numbered 904 and 905 until 1 Dec 2026, when another change had used those numbers too),
908 and 909.

## Read this first

- **What it is:** Transport Helicopters: Chinook & Caracal by potemkinvillager (`potemkinvillager.transporthelicopters`, Workshop
  3847663436, updated 29 Nov 2026), the author of the Harrier, Hind, Mongoose, Close Air Support and the Prowler. It replaces the
  author's two earlier mods, `potemkinvillager.ch47chinook` and `potemkinvillager.caracalhelicopter`. The owner asked on 1 Dec 2026 to
  bring both helicopters into the fold.
- **Both fly on rabiosus's VTOL Vehicle**, as the Hind and Mongoose do. So they take our helicopter profile and are bound the Hind's way;
  until now they fell to the VTOL framework's catch-all, an authored turboshaft with no figures of their own.
- **Their author's features are left alone**: the rescue hoist, fast rope, medevac cabin, flares, Block II and armour kit. No rescue
  hoist, fast-rope bar or litter kit of ours is offered on them (their loadouts name no rope mount, hoist mount or cabin).
- **Hook and searchlight: ours by default, the player's choice** (owner, 1 Dec 2026: "Offer a setting in the main menu for the player to
  decide. By default, we offer ours ONLY", and the same for the searchlight). See [whose hook and searchlight](#whose-hook-and-searchlight).
- **The Cherokee shares the T55** (owner, 1 Dec 2026: "Share the T55"). Its authored 0.9 drive limit stays (agent's choice, for the owner
  to revise): the 7,500 shp found for the Chinook would raise it to 1.25.

## The judgement (agent's, 1 Dec 2026): well made, by an author whose aircraft we already carry, but busy

- **For it:** it ships its own `Source/` folder (read directly, no decompile) and its own field checks; its Defs are carefully commented
  with each change's reason; it keeps the old mods' save keys so their saves load; its parts cover every footprint cell, so Combat
  Extended hits land; Combat Extended and Vanilla Vehicles Expanded are both optional and handled.
- **Against it:** 38 Harmony patches (`query-patches.py mod "Transport Helicopters*"`), several prefixes able to skip the original, most
  on its own framework's damage and flight (low-tech armour, no self-blast while airborne, flight readouts); one postfix shares
  `CompUpgradeTree.NodeUnlocked` with our "needs any one of" links, both postfixes. 136 subscribers and one comment, no author reply
  yet. Each helicopter has only five parts (fuselage, cockpit, two engines, fuel tanks), so our rotor drive is appended.

## The four questions

| Question | Answer |
| --- | --- |
| What it lets the player do | Fly a Chinook and a Caracal whose engines and rotor drive wear, fail and are repaired like the fleet's; lift a vehicle on our hook (11.8 t on the Chinook, 4.75 t on the Caracal) |
| What it stops them doing | Building them from engine blocks and car parts; hovering heavier than the engines and gearbox allow |
| How it changes play | An engine lost is a reason to lighten the load and go home on the other's one-engine-out rating; the Chinook becomes the fleet's heavy lifter |
| What outside it notices | Another mod's air defence sees their real size and speed and, with the Self-Protection Suite, is fooled by our cartridges; armourers load their flares; a raider's helicopter runs the same systems |

## Figures

In the loadout file with their sources; the links are below. Read 1 Dec 2026 by a research agent.

| Figure | Chinook (CH-47D) | Caracal (EC725) |
| --- | --- | --- |
| Engines | 2 × T55-L-712: 3,000 shp continuous **[S]**, 3,750 for 10 min and 4,500 in emergency with one out **[P]**; 780 / 890 / 930 °C **[P]**; 15,066 rpm **[P]** | 2 × Makila 2A1: 1,303 kW with both running (torque-capped), 1,608 / 1,668 / 1,776 kW with one out (unlimited / 2 min / 30 s) **[P]**; 754 and 814 °C **[P]**, 830 and 845 °C **[A]**; 22,962 rpm **[P]** |
| Rotor drive limit | 1.25 of both engines' continuous: 7,500 shp **[S]** | 1.0: 2,600 kW **[S, weak]**, matching the engines' torque cap **[P]** |
| Empty mass, fuel | 10,615 kg **[S]**; 3,124 kg (1,028 US gal **[P]** at 6.7 lb/gal **[A]**) | 5,330 kg **[S]**; 2,277 kg **[P]** |
| Ceiling | 6,000 m (the F's 20,000 ft **[P]**; none found for the D) | 6,000 m (20,000 ft **[P]**) |
| Hook (ours) | 11,793 kg, the centre hook's 26,000 lb **[P]** | 4,750 kg **[P]** |
| Avionics | Full navigation (Doppler and GPS), autopilot (AFCS holds), APR-39 warning receiver **[P]** | Full navigation, four-axis autopilot **[P]**, radar warning receiver **[S]** |
| Cartridges (with the suite) | 120: four ALE-47 of 30 **[P]**, our sum | 60 **[A]**: no count found |
| Air track (DMS) | speed 8, size 2.5 **[A]** | speed 8, size 2.0 **[A]** |

**[P]** primary, **[S]** secondary, **[A]** authored. Power per tonne stays the Framework's 250 on both, as on every helicopter of ours,
so the hover margin reads as theirs; the real figures over maximum gross weight are 197 (Chinook) and 237 (Caracal). **Since 30 Dec 2026** each has
a hover figure from its own rotors and its real take-off weight ([their real weights](../vehicle-real-figures-design.md#helicopters-at-their-real-weights-30-dec-2026)). The T55's
30-minute rating (810 °C) is left out: no source gave its power. Airbus's 1,567 kW take-off figure for the Makila is above the engine
data sheet's torque cap and is not used. The research agent found no source for AN/AAR-60 or SAPHIR-M on the Caracal: the French fit
is Thales Sherloc-SF, MWS-20 and MBDA ELIPS-NG; export H225Ms carry Saab IDAS.

**Parts bills** (Patches): Chinook: 2 engines, 3 rotor drives (forward, aft and combining transmissions), 2 rotor sets, 6 actuators
**[A]**, 3 hydraulic pumps, 4 landing gear, 2 fuel tanks **[A]**, 2 generators, battery, wiring, avionics. Caracal: 2 engines, 2 rotor
drives, 2 rotor sets, 4 actuators **[A]**, 2 pumps, 3 landing gear, 2 tanks **[A]**, 2 generators, battery, wiring, avionics. Shells
**[A]**: Chinook 1,000 steel, 70 plasteel, 16 components; Caracal 600 steel, 40 plasteel, 12 components.

### Sources

- US Army, TM 1-1520-240-10, CH-47D Operator's Manual (primary), mirrored at
  [ch-47helicopters.tpub.com](https://ch-47helicopters.tpub.com/TM-1-1520-240-10/index.htm).
- US Army Aviation Warfighting Center, "CH-47D Power Plants" handout, Oct 2005 (primary), at
  [chinook-helicopter.com](http://www.chinook-helicopter.com/standards/Army_D_Model_AQC_Classes/Engine_712.pdf).
- Honeywell, T55 turboshaft brochure (primary), at
  [honeywellaerospace.com](https://www.honeywellaerospace.com/content/dam/aerobt/en/documents/landing-pages/brochures/Brochure_Honeywell_T55_Turboshaft_Engine.pdf).
- Boeing, [H-47 Chinook](https://www.boeing.com/defense/military-rotorcraft/h-47-chinook) (primary, CH-47F Block II).
- FAS, [CH-47 Chinook](https://man.fas.org/dod-101/sys/ac/h-47.htm) (secondary); aviastar.org (secondary, the transmission rating).
- EASA, engine type certificate data sheet E.006, Makila 2A/2A1, issue 08 (primary), at
  [easa.europa.eu](https://www.easa.europa.eu/de/downloads/7791/en).
- Airbus, [H225M technical information](https://www.airbus.com/en/products-services/helicopters/military-helicopters/h225m/h225m-technical-information)
  and its May 2022 brochure (primary).
- airforce-technology.com, [EC725](https://www.airforce-technology.com/projects/ec-725/) (secondary); Wikipedia,
  [Eurocopter EC725](https://en.wikipedia.org/wiki/Eurocopter_EC725) (secondary, the empty mass).

## Whose hook and searchlight

Two settings on D'thorga Framework's aircraft page, shown only with Transport Helicopters active, each **Ours only** (the default),
**Their author's only** or **Both**; each takes effect at the next start.

| Setting | Ours goes (their author's only) | Theirs goes (ours only, the default) |
| --- | --- | --- |
| Whose cargo hook | Our hook mount (dropped through the loadout's new `withoutRoles`) and the loadout's `sling` block | Their `CompProperties_CargoSling` on both helicopters, and the cargo nets from the build menu (a net already built stays, as storage) |
| Whose searchlight | Our searchlight turret part (`withoutRoles`) | Their searchlight turret (key `searchlight`) and `CompProperties_Searchlight` |

- **`withoutRoles`** (Framework 0.398.0) is a list on any loadout: roles whose added parts this design goes without, though a parent
  names them. The part is made in its place and taken out at the end with its place recorded, as a military vehicle's civilian bays are,
  so a saved vehicle that had it loads with every other part's wear where it was. A role a loadout does not add is a config error.
- **Their code copes with the missing comps** (read in their Source folder): FastRope, HeliUpgrades and CompHoist each look up the
  cargo sling and check for none.
- **Risks, each in the setting's text or here:** a net hanging under a helicopter when their hook is switched off is lost with the comp;
  a saved helicopter's searchlight turret is left in its save when theirs goes, which Vehicle Framework should drop at load (untested);
  their own description text still names a searchlight and a cargo hook. Their searchlight's share of the blueprint's cost (40 steel,
  4 components) stays in our shell whichever way the setting is.

## Our dispensers come with their Self-Protection Suite

Each loadout carries countermeasures only by upgrade (`countermeasuresByUpgrade`, as on the C-27J), and an XML patch adds the
`Phobos_Countermeasures` stat to the author's own suite node (`Chinook_SelfProtection`, `Caracal_FlareDispensers`). Nothing else in their
trees changes: no node is added, moved or relinked. **From Framework 0.480.0 (ACM16 in [aircraft countermeasures](aircraft-countermeasures.md),
the owner's card of 6 Dec 2026, "One stock: his")** a helicopter with the suite carries one stock, theirs: our magazine is not offered
once the suite is fitted, and our world-map side (the author has none) spends their flares, a salvo of theirs for each missile launched at
it. The node still raises `Phobos_Countermeasures`, which is what tells our world-map side the dispensers are there.

## The Griffon joins them (6 Dec 2026)

**ACM17 in [aircraft countermeasures](aircraft-countermeasures.md)** (the owner's go of 6 Dec 2026): the author's Griffon update added the
CH-146 Griffon to the same mod, outside our tie-in. Built in D'thorga Vehicles 0.141.0 and Patches 0.59.0 (row
1954): `PhobosVehicleLoadout_Griffon` with `PhobosDrivetrain_PT6T` (the Twin-Pac's two power sections as the two engines, on the mod's own
`EngineStarboard` and `EnginePort`), a main rotor gearbox appended, dispensers on the author's `Griffon_FlareDispensers` node, a parts bill
and a shell cost. Its figures are weaker than the Chinook's and Caracal's, and labelled so in its Defs: the engine ratings come from Bell's
412 specification as a search reported it, the temperatures and ceiling are authored, and the empty mass has one source.

**Its hook and searchlight follow the Chinook's and Caracal's two settings** (Vehicles 0.142.0, Framework 0.491.1; the owner's card of
6 Dec 2026, "Follow the Chinook and Caracal settings", against the agent's lean to keep its author's only): ours only by default, our
hook rated at about 2,000 kg (authored from its author's own note that the real Griffon's hook lifts about 2 t; no primary source read)
on a hook mount appended under the belly, and our searchlight fitting from the helicopters' shared loadout. The settings' labels name
the Griffon. A Griffon already built gains the two mounts at full health, as the Chinook and Caracal did; by default it loses its
author's hook (450 kg, cargo nets) and searchlight.

## Other factions' vehicles

A raider's or an enemy base's Chinook or Caracal gets the same systems; its parts can be shot out on the ground, and a captured one
keeps them. Our magazine is stocked once for another faction's aircraft only if its suite is fitted.

## Risk

Nothing new puts the player's things at risk. A Chinook or Caracal already built keeps working; its new rotor drive and hook mount are
appended at full health. **Finish or cancel a frame before installing D'thorga Patches**: a frame keeps what was delivered and then asks
for the new list. If the author renames a suite node, our patch does nothing and the helicopter simply has no magazine of ours.

# Decisions: radio links

**Status (8 Dec 2026):** living; started 8 Dec 2026 with the world-scale decisions read from the code's own notes
(`src/PhobosRadio/Defs/RadioDefs.cs`, `src/PhobosFramework/Rules/StoryRules.cs`) and the autonomous-aircraft cards. Older radio
decisions stay in their records' "Who chose what" until harvested. One row a decision. How it works now: [the system
page](../systems/radio-links.md). Dates are 2026. **Who**: owner; owner's card (a decision card answered); agent default or agent
choice (the owner may revise either). A later row that overturns an earlier one says so.

## The world scale: why VHF/UHF count 1 km a tile while everything else counts 30 km

**Read this before proposing to change any world scale.** The question came up again on 8 Dec 2026 with aircraft, and was settled as
below. Facts as of that day:

| What | Scale per world tile | Set by |
| --- | --- | --- |
| The world (distances shown to players, descents, the warning receiver) | 30 km | `WorldScaleRule.KilometresPerTile` (owner, 18 Nov) |
| HF | 30 km | `hfMetresPerWorldTile` (owner's card, 28 Nov) |
| Every radar: stations, carried, enemy sites, over-the-horizon, passive | 30 km | `radarMetresPerWorldTile` (owner's card 1, 28 Nov) |
| VHF, UHF and microwave links | **1 km** | `metresPerWorldTile` (owner, 26 Nov) |

**Why the squeeze exists (26 Nov):** at 30 km a tile, VHF would never leave home's tile. The owner: "We'll have to make adjustments
for the sake of gameplay. Sometimes it's not always about realism but more about gameplay", then "I'd even treat it as 1 tile = 1 km
for the sake of radios". At 1 km a convoy's VHF reaches home from about 20 tiles, 26 with a 10 m mast.

**Why it was kept for aircraft (8 Dec, owner's card, "Keep the squeeze"):** heights are real metres, so an aircraft at 3,000 m has a
radio horizon of about 240 km. On the radio's scale that is about 240 tiles; on the radar's, about 8. Three ways were offered:

1. **Keep the squeeze (chosen).** No change to built radio; one link-budget service with no special case, as the radio's own rules
   require. Accepted cost: airborne links reach far (about 240 tiles high, about 54 at 100 m), so relays and satellites matter mostly
   for low flight, terrain, jamming and distance beyond that; an aircraft's radar (8 tiles) and radio (240 tiles) disagree.
2. **Real 30 km for everything** (not chosen): fully consistent, but every ground VHF/UHF reach drops about 30 times (a convoy would
   reach home from under one tile), so trading by radio, crewless trucks and convoys would lean on relays, HF and satellites: a large
   rework of built and liked features.
3. **Real 30 km whenever an aircraft is an end** (not chosen): consistent between an aircraft's radar and radio, but an aircraft high
   up would reach home from about 8 tiles while a truck on the ground reaches from about 20, which turns the physics upside down.

The earlier research on what a cell and a tile measure is [map scale research](../archive/map-scale-research.md). The owner first asked
whether 30 km should apply to all radar; it already does (every radar reads `radarMetresPerWorldTile`). The
whole-scale question can get its own record if the owner wants to revisit it; until then, **do not add a second scale inside the link
service**.

## Decisions

| Date | Decision | Who | Why | Source |
| --- | --- | --- | --- | --- |
| 18 Nov | A world tile is 30 km for everything but radio | owner | The planet's own size | `WorldScaleRule` |
| 26 Nov | VHF/UHF links count 1 km a tile | owner | VHF would never leave home's tile at 30 km | `RadioDefs.metresPerWorldTile` |
| 28 Nov | HF counts 30 km a tile | owner's card | A planet about 40,000 km round for skywave | `RadioDefs.hfMetresPerWorldTile` |
| 8 Dec | The squeeze stays for aircraft links | owner's card | See "The world scale" above | [autonomous aircraft](../aircraft/autonomous-aircraft.md) |
| 8 Dec | A crewless aircraft's control link may be VHF or military UHF, the player's choice of radio | owner's card | VHF shares the trucks' stations; military UHF reaches the geostationary satellite | [autonomous aircraft](../aircraft/autonomous-aircraft.md) |
| 8 Dec | Signal delay is modelled as physics dictates, fixing the code where it is not | owner's card: "It should be as physics dictates. If that's an issue with the underlying code, then fix it so the simulation is more life-like" | Life-like simulation | [autonomous aircraft](../aircraft/autonomous-aircraft.md) UA24 |
| 8 Dec | HF data carries orders and other high-priority traffic to crewless aircraft, only where HF gear is fitted | owner's card | A last reach when line of sight and satellites are gone | [autonomous aircraft](../aircraft/autonomous-aircraft.md) UA23 |
| 10 Dec | A recon satellite gives both dated pictures as data and, on top, a live view; a poor link shows on screen as old or bad | owner's card, and the owner's addition | The data and bit-rate layers do real work, and the player can judge what they see | [recon satellites](../space/recon-satellites.md) RS5 to RS18 |
| 10 Dec | The orbit core (orbits, passes, kinds, launch) moves to D'thorga Framework as a kit; Radio keeps what is radio; saved names stay | owner's card | Other authors can add a satellite without the radio | [the satellite kit](../archive/satellite-kit.md) |
| 10 Dec | A colony's machines talk by data cable, wireless and the power net, each with gains and drawbacks; wireless speed is the radio's own link sum, and power-line adapters are HF noise | owner's own answer to a card | "All with their advantages and disadvantages" | [the computers kit](../mail-and-data/computers-kit.md) CK19 to CK28 |
| 13 Dec | Marine MF: a coast station of its own sends on 518 kHz and 2 MHz; any radio station hears them by an MF receiver upgrade | owner's card ("Own mast + MF set upgrade") | Physics sets the kit: a quarter wave at 518 kHz is about 145 m, so sending takes a tall mast, while hearing needs only a small aerial | [living region, LR51](../world/living-region.md#lr51-marine-mf-as-built-radio-04570) |
| 13 Dec | MF's night sky wave is modelled, by ITU-R P.1147 for 518 kHz and VOACAP for 2182 kHz | owner's card ("Model night sky wave"), not the agent's lean | At night a coast station's signal also comes down from the sky, far past its ground wave | [living region, LR51](../world/living-region.md#lr51-marine-mf-as-built-radio-04570) |
| 14 Dec | AIS ships are shown on the world map and the radar's scope, found by the ordinary link sum one way, with no radar and nobody listening | owner's card 5 ("World map and radar scope") | As real ships lay AIS over radar; a receiver decodes by itself | [living region, LR53](../world/living-region.md#lr53-ships-on-a-chart-as-built-radio-04600) |
| 14 Dec | AIS counts VHF's 1 km a tile, so it reaches some tens of tiles, far past a real 20 to 30 nautical miles | agent default, from the settled VHF scale | One scale for every VHF link between tiles | [living region, LR53](../world/living-region.md#lr53-ships-on-a-chart-as-built-radio-04600) |
| 13 Dec | The MF receiver hears by a ferrite rod in its case, with no antenna outside | agent default, for the owner to revise (`config/decisions.json`, `mf-receiver-aerial`) | At MF outside noise limits a receiver, so a weak aerial loses signal and noise alike | [living region, LR51](../world/living-region.md#lr51-marine-mf-as-built-radio-04570) |
| 27 Dec | Running petrol engines in vehicles are radio noise, whoever's they are | owner's card ("Yes, everyone's petrol engines") | Noise is noise (EW5); only petrol has a spark | [machine noise](../archive/radio-machine-noise.md#ignition) |
| 27 Dec | A thunderstorm's static on HF, during it, as it moves off, and before it where a weather station holds the coming weather; a setting, on | owner's cards ("Also before, with a weather station"; "A setting, on by default") | The game's own storms, never a roll; the agent leaned to leaving out the hours before | [machine noise](../archive/radio-machine-noise.md#thunderstorms-on-hf) |
| 27 Dec | A microwave dish's own gear is shielded, and an amplifier or a laser on it is heard | owner's card ("Shielded, but its amplifier isn't") | What listens is built quiet; a large sender is still placed with care | [machine noise](../archive/radio-machine-noise.md#the-rows-1) |

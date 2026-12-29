# Radio between the ground and orbit, and satellites (30 Nov 2026)

**Status (30 Nov 2026):** step 1 built in Radio 0.100.0 (links between the ground and orbit; row 885); steps 2 and 3 built in
Radio 0.101.0 (satellites from a launch silo relaying calls, and crosslinks between them; rows 886 and 887). None tested in game.
**Since then (3 Dec 2026):** a satellite may carry mail as data, and the passes window draws the sky, both in Radio 0.144.0
([data over the radio, slice 2](radio-data-links.md#slice-2-as-built-radio-framework-01440-3-dec-2026)).
**Antennas that look at the sky**, with antennas that hear by height, are in the game since Radio 0.163.0; sets for the road since
0.169.0; a bigger satellite follows ([talking to orbit](radio-orbit-gear.md)).

The owner asked, the night of 30 Nov 2026, whether radio between stations in space and on the ground is possible at all, wanting
satellites "with realistic RF transmissions and the ability to relay between them over great distances, from the ground even", and
then: "let's get started on #1 through #3, step-wise if necessary", with "missile silos similar to that of IRBM for now". It is the
first answer to the radio design's tie-ins "IRBM: its satellites double as communications relays" and "Odyssey: orbital contacts"
([radio framework design](../radio/radio-framework-design.md)), and it follows Radio 0.97.1, whose stop-gap said no link crossed layers.

## Read this first

- **It is real radio.** Amateurs talk through satellites every day: the ISS on 2 m FM, FM "repeater birds" (SO-50, AO-91), linear
  transponders (RS-44, FO-29), AO-7 (1974) with its 10 m downlink, and Iridium's 66 satellites each linked to four neighbours on
  ~23 GHz. Ground to orbit is a clean line of sight: no hills, no horizon in between.
- **HF mostly cannot.** Below the ionosphere's critical frequency (foF2, about 3 to 12 MHz) a signal bounces back; above it, it
  passes, which is why AO-7's 10 m works. The rule here is one fixed limit, 12 MHz [approximation]: 20 m and up pass, 40 m and down never.
- **One height for everything in orbit**: the rules' 400 km [authored], as orbital surveillance already uses. An orbital place
  (Odyssey's platform, a station) stays over the same ground, as the game keeps it [simplification: a real low orbit circles in 90 minutes].
- **Performance first** (the radio's rule): nothing here runs every tick. A link is decided when a call or a search asks, a
  satellite's place is worked out from the clock when asked, and passes are listed only while their window is open.

## The figures

All from [SpaceSightRule](../../../src/PhobosFramework/Space/Rules/SpaceSightRule.cs) (the Radio's OrbitRule until Framework 0.593.0): the planet is Earth's mean radius, 6,371 km.

| Figure | Value |
| --- | --- |
| Horizon at 400 km | 19.8° of arc from the point beneath, about 2,290 km slant |
| Minimum elevation [authored] | 5° (a common amateur station's mask), about 15° of arc |
| Free-space loss on 2 m (145.8 MHz), overhead → mask | about 128 → 141 dB |
| Doppler on 2 m / 70 cm (modelled since 0.105.0) | about ±3.4 kHz / ±10 kHz; the built rule gives 3.7 and 11.1 at the horizon, as it takes the whole orbital speed there |

## What each step lets, stops and changes (the three questions, and a fourth)

| Step | Lets | Stops | Changes | Noticed by |
| --- | --- | --- | --- | --- |
| 1. Ground ↔ orbit links (built, 0.100.0) | An orbital home talks to the ground on VHF, UHF and high HF; convoys reach it straight up; it calls factions beneath it | Low HF to or from orbit; a call to orbit from too far out (below 5° of elevation) | An orbital platform becomes a relay over its region, not a radio island | Faction calls and advice, convoys' reach home, relay chains, the link sheet |
| 2. Satellites as relays | A satellite launched from a silo carries calls between stations it can both see, as an FM repeater | Nothing new; a satellite out of sight relays nothing | Reach becomes a matter of passes: when a satellite comes over, far stations meet | Relay chains, convoys, faction calls, IRBM's satellites (an optional tie-in, later) |
| 3. Crosslinks | Satellites in sight of each other pass a call on, so a call goes round the world | Nothing | A constellation earns its cost: more satellites, wider reach | The same |

**Risk** (shared rule `designs.md`): low. Nothing of the player's is lost; a satellite can be lost only to another mod's weapons
(IRBM's interceptors can shoot satellites they can target; ours are not exposed to them yet). A launch spends the satellite and its fuel.

## Step 1: the space path (built, Radio 0.100.0)

- `SpacePath` (`src/PhobosRadio/Space/SpacePath.cs`): between a tile on the surface and one in orbit, the angle at the planet's
  centre from the two tiles' centres, then `OrbitRule.Reaches` (the minimum elevation) and `OrbitRule.SlantMetres`.
- `LinkBudgetService.EvaluateWorld` with tiles: across layers, the slant through **free space only** (no ground wave, no plane
  earth, no hills, no horizon loss), HF only from `orbitIonosphereMHz` up. Every relay hop and contact between tiles goes through it.
- Searches by distance (faction doctors, diplomacy) measure from the ground beneath an orbital home (`GroundTilesApart`), in the
  surface's own tiles; the link budget then says whether the slant reaches.
- A convoy's reach home seeks orbital homes too; with every home in orbit and none high enough in its sky it says so.
- **Rare HF stations stay ground-only** (Radio 0.97.1): they are heard by skywave, which a station above the ionosphere cannot use.
- **Cost**: a cross-layer pair costs two tile centres and a few trigonometric calls more than before, only when a search or call asks.

## Step 2: satellites and the silo (built, Radio 0.101.0)

- **The launch silo** (3 × 3, power, Architect → D'thorga → Radio after the research "Satellites"): colonists load a satellite
  into it as fuel (one at a time); a **Launch satellite** button puts it in orbit. Owner's choice: "missile silos similar to that of
  IRBM for now". Paid art: the silo seen from above, doors closed (two tries, US$0.12).
- **The satellite** (an item, made at the fabrication bench): an FM repeater, VHF up and UHF down, a few watts and small aerials
  [authored, after AO-91's class]. Paid art: the packed satellite on its cradle (two tries, US$0.11).
- **Its orbit** (`SatelliteOrbit`, game-free, tested): a great circle through the silo's ground at a random heading, one lap in
  15,000 ticks (6 in-game hours) [gameplay: a real low orbit is 90 minutes, too quick to use]; its place is worked out from the clock,
  never stepped tick by tick. Shown on the world map in orbit, with an icon from tonight's local run.
- **Relaying**: each satellite is a relay node (`IRelaySource`), a repeater with the rules' channels, at its exact place now; the link
  budget's space path decides each hop. **Passes**: the satellite's inspect text says when it next stands over each home and for how long.
- **Cost**: a node per satellite in a relay search; its place is a few multiplications from the clock; a pass list is 360 samples of
  one lap, worked out only while its inspect text shows.
- **Relays record**: the satellites join `radio-advice-and-relays.md`'s relays as their own kind (cross-link rule).

### As built, where it differs from the design above

- **No Odyssey needed** (agent's choice while building): a satellite stands over the surface tile beneath it, and its relay node
  carries its exact place (`ISpaceNode`), so every hop to it is measured from where it really is, not from a tile.
- The satellite's repeater is `PhobosRadio_SatelliteTransponder` (VHF and UHF, 5 W, 2 dBi) [authored]; a crosslink uses the same
  bands [simplification: real crosslinks use microwave or lasers].
- The launch shows a rocket rising straight up from the silo (Radio 0.104.0), with smoke, a flash and a letter.
- Pictures: the owner's picks, silo try 1 and satellite try 2 (Radio 0.101.1); the button and map icon borrow them until the night
  run's icons (`night-19-satellite-icons.json`) ship.

## Second night, slices 1 to 5 (the owner's go of 30 Nov 2026: "Do everything up to Slice #5")

- **Slice 1, Show passes** (Radio 0.103.0): a window of every satellite's next pass over each home.
- **Slice 2, a launch you can watch** (Radio 0.104.0): a rocket skyfaller rising straight up from the silo. **Since Radio 0.107.2 the
  game draws its flame and smoke** (the owner, on the Picks page of 30 Nov 2026: "The plume (smoke and flames) need to be rendered as
  SFX by the game instead; not drawn"): `PhobosRocketLeaving` throws a fire glow under the nozzle each tick, smoke every second tick
  and sparks every fifth, and the picture is the bare rocket (paid redraw, `paid-icons-30nov.json`). **Cost**: one skyfaller for its
  60-tick climb, at most three flecks a tick, only where the game would show flecks at all (`ShouldSpawnMotesAt`: on screen); nothing
  saved. Not measured (a launch is a rare, one-minute event); figures authored.
- **Slice 3, Doppler and satellite tracking** (Radio 0.105.0): `DopplerRule` (shift f·v·cos e / c at the real 7.67 km/s, loss
  20 log10(1 + shift / half the channel), capped at 10 dB [authored]) on ground-to-satellite hops whose ground station lacks the
  tracking upgrade. Orbital homes stay put; crosslinks leave the shift out [simplification].
- **Slice 4, more kinds** (Radio 0.106.0): `PhobosSatellitePayload` on each satellite item (repeater, height, geostationary,
  channels). FM 1 conversation (as real FM birds; given one channel, which carried nothing, until Radio 0.139.0 made each a channel in and one out); linear 8 [authored; every mode relayed, a simplification]; geostationary at
  35,786 km over the equator at the silo's longitude, UHF, 50 W, 13 dBi [authored], 4 channels, no Doppler. The silo learns the
  kind loaded through a prefix on `CompRefuelable.Refuel(List<Thing>)` (nobody else patches it).
- **Slice 5, satellites age** (Radio 0.107.0; the setting **Satellites age**, on by default, as the owner's "real consequences"
  view suggests; agent's default, for the owner to revise): the battery wears 1/240 a day; below half it is worn and the satellite
  is silent while the ground beneath it is dark (sun glow under 0.05); a worn one dies about every 60 days on average, and a dead
  one comes back in sunlight only about every 300 days [all authored, after AO-7]. **Risk** (shared rule): low to medium, one
  satellite at a time and its cost, never people; its own setting turns it off.

## Step 3: crosslinks (built, Radio 0.101.0)

- Two satellites see each other when the straight line between them stays at least 100 km above the ground [authored: the dense
  atmosphere]; the hop is free space on UHF between them. With step 2's relay search, a call can hop ground → satellite → satellite →
  ground with no new system. The rules' most hops a chain may take still caps it.

## Sources (unverified: named from memory on 30 Nov 2026, links not yet checked)

- Amateur satellites in service (SO-50, AO-91, RS-44, FO-29, AO-7's revival in 2002): AMSAT (the Radio Amateur Satellite
  Corporation) and AMSAT-UK's satellite status pages [unverified].
- Contacts with the ISS on 2 m: ARISS, Amateur Radio on the International Space Station [unverified].
- Iridium's crosslinks to four neighbours on about 23 GHz: Iridium's and the ITU's published system descriptions [unverified].
- Free-space loss: ITU-R Recommendation P.525, the formula the link budget already uses. The F2 layer's critical frequency, 3 to 12
  MHz: ITU-R P.1239 and the ionosonde record generally [unverified]; the 12 MHz limit itself is our approximation.
- Our inference: one height for all of orbit, the lap time, the mask and the grazing height are authored for play.

## Choices

Owner's: steps 1 to 3, IRBM-like silos for launching, paid art for the silo and the satellite (owner picks), icons in the local night
run. Agent's defaults, for the owner to revise: the 5° mask, the 12 MHz ionosphere limit, one 400 km height for all of orbit, the
6-hour lap, the FM repeater as the first payload, the 100 km grazing height. **The owner's answers** (30 Nov 2026, Decisions page): the lap is **a setting, 6 hours by default** (built in Radio 0.102.0: 1½, 3,
6 or 12 hours); satellites are **not yet** targets for interceptors (RD34 or an IRBM tie-in later); Doppler comes **later, as a
tracking upgrade** for the radio desk.

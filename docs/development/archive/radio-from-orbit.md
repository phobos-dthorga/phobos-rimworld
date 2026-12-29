# Radio from a home in orbit (6 Dec 2026)

**Status (6 Dec 2026):** **slice 1 (OH1, OH2) is built** in Radio Framework 0.249.0, and
**slice 2 (OH4) in 0.251.0** (row 1984), and **slice 3 (OH3, OH5) in 0.258.0** (rows 2010, 2011), and
**slice 4 (OH10) in 0.260.0** (rows 2012, 2013), and
**slice 5 (OH6) in 0.261.0** (rows 2014, 2015), and
**slice 6 (OH9) in 0.264.0** (rows 2016, 2017); OH7 and OH8 are designed, not built (OH10 added on the owner's "Yes, add OH10", 6 Dec 2026, after a review of what still
worked from the ground only). The owner chose by card what to build (all of them) and how; the order of slices below is the agent's, for the
owner to revise. Each slice is built on the owner's word (slice 1: "Go ahead with slice 1"; slice 2: "Go ahead with slice 2", both 6 Dec 2026).

**Beside Hard Burn (added 29 Dec 2026).** OH6's circling disagrees with Hard Burn's fixed places in orbit: the radio can put the ship over the far
side while she lies docked above the colony. [The Hard Burn review](hard-burn-review-2026-12-29.md) (HB3) has the reading. **The owner chose "Stay
still with Hard Burn"** (card `hb-orbit-circling`, 29 Dec 2026): while Hard Burn is active a home in orbit stays over its tile whatever the setting
says, and the setting is greyed and says why (slice `hb-s1`, **built** in Signals and Society 0.598.0: `HeldSettings`, which `OrbitalHomes.On` asks). **OH7 and OH8 may
be planned now**: with Hard Burn active a deployer on the ship gives a satellite the station's height and no plane of its own to copy.

**Where it came from.** The owner, 6 Dec 2026, with a home in orbit (the gravship Audeamus): "Currently, mail, and likely other
radio-related things, work from the ground only. How do we rectify this and not only that, make it more realistic as well?" The
mail window said so in plain words: **"Mail works from the ground only."**

## Read this first

- **It is a shortcut, not physics.** Ground ↔ orbit links have been real in the radio since Radio 0.100.0
  ([radio to orbit](radio-orbit-and-satellites.md#step-1-the-space-path-built-radio-01000)): an orbital home talks to the ground on VHF,
  UHF and high HF while it stands 5° above the far end's horizon. What stops it is two kinds of check written before that, or
  without it in mind:
  - **A blanket refusal**: the mail (`SatelliteMail.GroundRefusal`), the satellite launch, the radio telescope and contests refuse
    any home off the ground.
  - **"Same layer" lists**: about forty searches for towns or homes keep only those on the home's own layer of the world
    (`WorldPlaces.SameLayer`), so a home in orbit finds **no town and no home at all**, even the ones straight beneath it. Radio
    0.247.2 (today) made the nearest-first lists put another layer last, to stop 332 errors a minute; that was right for the errors,
    and is the same blind spot.
- **The fix is one rule, used everywhere**: *can these two places see each other by radio?* On one layer, yes (the link budget then
  decides, as now). Between the ground and orbit, yes inside the station's **footprint**: about 15° of arc round the point beneath it
  at 400 km and the 5° mask, roughly 3,400 km across [from `OrbitRule`'s figures in the orbit record]. Between two things in orbit,
  yes while the line between them clears the planet and its air (the crosslink rule, built in 0.101.0).
- **Aircraft are already right**: `FlightRadio` gives a flight's radios its cruising height, and its letters go home by road post
  (`RoadSource`). Nothing here changes them.
- **Some things stay on the ground, by physics**, and say why in their greyed-out button (the shared rule: never hide what is
  possible). They are listed in [what stays on the ground](#what-stays-on-the-ground).
- **Performance first** (the radio's rule): nothing here runs every tick. The footprint test is one dot product of two tile centres,
  cheaper than the game's tile distance it replaces. Costs are per row below.

## The owner's choices (cards of 6 Dec 2026)

Every card as it was put, the chosen option first and marked [O].

**1. Where an orbital home stands.** The owner answered with a question: "I think a proper orbital mode was implemented recently? Or was
planned to be done soon, anyway ^ ^ We might need to move it up in priority." Nothing circling had been built or planned for
homes; what was built today is the [satellite planner](satellite-planner.md)'s turning planet under **satellites'** orbits (SPL1 to
SPL4, Radio 0.235.0). The options put:
- Stays put; circling later as a setting (the agent's lean).
- Stays put, never circling.
- A circling setting now, in the same round, off by default.

**1b. The follow-up card.** **[O] "Setting, on by default, but otherwise configured by the player in the first time setup wizard
when first playing with our mods."** The options put:
- Setting, off by default (the agent's lean: realism sets the ceiling, play the default).
- **Setting, on by default** [O], with the wizard as the place to choose it.
- Always circling, no setting.

The wizard exists (Framework 0.362.0, `src/PhobosFramework/Setup/`, test rows 732 to 734 not yet seen in play); the owner thought it
was not built yet. It opens on the main menu once a page is new or changed, and at any time from **Options > Mod settings > D'thorga
Framework > Setup and introduction**. OH6 adds its setting to the Radio's page and raises the page's version, so the wizard opens by
itself again.

**2. What to build.** **[O] all four options**, multi-select:
- **O1 to O4, the core** [O] (here OH1 to OH5).
- **Deploy satellites from orbit** [O] (OH7).
- **A space radio telescope** [O] (OH8).
- **Contests from orbit** [O] (OH9).

**3. The rest works from orbit** [O] (OH10; "Yes, add OH10 and go ahead with OH3 + OH5", 6 Dec 2026), after a review of the code
with the other sessions: four things no other row covered.

**3. The ionosphere.** **[O] "Live limit from the HF sky"** (the agent's lean). The options put:
- **The live limit from the HF model's own sky** [O].
- Keep the fixed 12 MHz.
- The live limit behind a setting, on by default.

**4. Who reads plain mail from orbit**, while the setting "raiders read plain mail" is on (it starts off). **[O] "Anyone under the
footprint"** (the agent's lean). The options put:
- **Anyone under the footprint** [O]: a signal from orbit falls on everyone below, so code books matter more for an orbital home.
- Only near the end it lands at, as a ground link.

## The rows

[O] the owner's choice, [A] the agent's default, for the owner to revise.

| Row | What | How [A unless marked] | Cost |
| --- | --- | --- | --- |
| **OH1** | **One rule: in view by radio** | `SpacePath.InView(a, b, rules)`: one layer → true; ground ↔ orbit → inside the footprint (the mask's arc, a dot product against its cosine, the cosine kept per rules); orbit ↔ orbit → the crosslink's clear line. Every radio search that asks "which towns or homes could this place talk to" uses it instead of `SameLayer`, and sorts nearest first by `SpacePath.GroundTilesApart` (from the point beneath), so the towns under a station come first. [Which checks change](#which-checks-change) is the list | Cheaper than now: a dot product per town where the game's tile distance was |
| **OH2** | **Mail from orbit** | The ground refusal goes. A home in orbit sends and takes mail by every way physics gives it: **data radio straight down** to towns and homes in its footprint (VHF and UHF, the link budget as now); **by steps** through a mail holder in view (`MailSteps`), the station's first step a downlink to it, the rest of the way as today; **by satellite** (OH3). Other homes list it, and it lists them; towns under it write to it ([world letters](radio-mail.md)); mail left for a home that flew up follows it. The button greys out with the real reason: "No town or home of ours is in view below" | As today's mail: what a search finds is kept as now |
| **OH3** | **Satellites reach an orbital home by crosslink** | A satellite "serves" an orbital home while the line between them clears the planet and the 100 km grazing height (`SatelliteOrbitRule.CrosslinkMetres`, built), so its windows are worked out as a ground place's passes are, and kept the same way (`SatelliteSky`'s day of tracks). A **geostationary** satellite sees a low station most of each lap: nearly constant mail, as the real space station's mail goes by NASA's TDRS relays [unverified]. The passes window and the planner show the station's windows | One more track per (satellite, home), kept a day, as a ground place's |
| **OH4** | **The ionosphere's limit follows the sky** [O] | In place of the fixed 12 MHz: the F2 layer's critical frequency where the path crosses it, from the HF model's own table (its MUF over the shortest distance it holds, 50 km: a hop that short is nearly straight up and down, so its MUF is within about half a per cent of foF2 [approximation]), times the secant of the angle the path meets the layer at (a layer 300 km up [authored]). So 20 m gets through at night, and overhead by day, but not near the horizon at midday; 10 m nearly always; 40 m only on a quiet night, straight up. The rules' 12 MHz stays as the fallback with no table | One table look per whole degree of latitude and longitude where a path pierces the layer, kept for as long as the HF paths are (`HfService.CriticalMHz`); HF bands only, a slerp for each end on the ground |
| **OH5** | **The station holds mail** (a mailbox in orbit) | An orbital home is a mail holder for the colony's homes and friendly towns in its footprint, with no caravan needed to fit a mailbox: what they leave with it goes on by whatever the station reaches. Real: amateur store-and-forward satellites (PACSATs) did just this, up for about 14 minutes four or five times a day ([radio-data-links S12](radio-data-links.md#sources)); Mir and the space station carried packet mailboxes [unverified] | As a holder today |
| **OH6** | **A circling orbital home** [O: a setting, on by default, in the wizard] | Setting **Orbital homes circle the planet** (Radio Framework settings, and the Radio's wizard page). On: the home has an orbit as a satellite has (`SatelliteOrbit`): a great circle through the tile it parked over, at a heading from its map's ID, one lap at the satellites' own lap setting (6 hours by default), turning from the tick it parked; a new orbit when it moves. Its contacts with the ground become **passes**: mail, calls, faction calls and the convoy's reach wait for them, and Doppler applies (the tracking upgrade). Off: it stays over its tile, as today. The world map still draws the ship where the game parked it [simplification]; its inspect line says what it is over now and its next pass. Real: the space station laps in 90 to 93 minutes, and a contact lasts about 10 ([S14, S15](radio-data-links.md#sources)) | Its place from the clock when asked; passes found once a day and kept, as satellites' (SPL3) |
| **OH7** | **Deploy satellites from orbit** [O] | A small **satellite deployer** built on an orbital home: a satellite loaded in it is pushed out with no rocket and no silo. It takes the station's height and, with OH6 on, its plane; it cannot reach geostationary orbit (that stays the silo's, with its rocket). Real: CubeSats are pushed out of the space station [unverified]. **Needs a picture** (paid art, the owner's pick) | As a launch today |
| **OH8** | **A space radio telescope** [O] | A radio telescope may stand on an orbital home: no air above it, and the station's own machines still count as noise. With one of the colony's ground telescopes also working, the two are **one telescope as wide as the distance between them** (space VLBI: Japan's HALCA, 1997, and Russia's RadioAstron, 2011 [unverified]): the pair counts as the next size up for what it can make out [A: the exact gain is to be fitted to the [huge telescopes](radio-huge-telescopes.md)' rules before it is built] | One check of the pair when a strip is worked |
| **OH9** | **Contests from orbit** [O] | An orbital home takes part in a contest on VHF and UHF, scoring the stations in its footprint (or in its passes, with OH6). HF contests stay on the ground: they are skywave. Real: satellite contacts, and the space station's school contacts (ARISS) [unverified] | As a contest today |
| **OH10** | **The rest works from orbit** [O] | Four places still assumed the ground (review of 6 Dec 2026, with the other sessions): (1) **a dish link of the backbone, and a link dish's aim, reach a home in orbit** while it is in view, as a ground station tracks a space station (`Backbone`, `CompLinkBeam`'s refusal); with OH6 on, only during its passes; (2) **a Yagi may be aimed at it** the same way (`CompYagi`); (3) **a jammer in orbit drowns the towns in its footprint** (`Jammers`' allies, by `SpacePath.InView` in place of tiles apart); (4) **a pirate station speaks to a home in orbit on VHF** when the home is in view above it (`RadioPropaganda.AirOf`), since HF mostly cannot reach it (OH4). With them, **a place is described as above the town beneath it** rather than far from every one (`WorldDistance`). Warnings of hostile towns "near" stay the ground's: nothing on the ground is near a station 400 km up [A] | As each is today: one more in-view check where a layer check stood |

## Which checks change

By OH1, the searches that ask **"could this place talk to that one"**: the mail's (`SatelliteMail` homes, `HomeOf`, its towns;
`MailPlaces`; `WorldPost`; `WorldLetters`; `WorldMeetings`; `RadioCarrier`; `MailEyes`, by the owner's card 4), the post's people
(`PenPalWorker`), joint research's net (`JointNet`) and propaganda (`RadioPropaganda`). Each was read before it was changed.

**As built (Radio Framework 0.249.0):**
- Those use `SpacePath.InView`, and put places nearest first by `SpacePath.Apart` (from the ground beneath an orbital home).
- **"The nearest town of a faction"** lists drop the layer test and only measure: `RoadLetters`, `PenPalWorker.PlaceOf`, `TownRadios`,
  `TownSavings`, `TownHappenings`, `CareWriters`, `CodeBooks` and the radio log's distance.
- **Homes in orbit now count** in `HomeReports`, `HomePrinting` and `JointInitiative`.
- **HF mail says a home in orbit has none** (`HfMail`): it crosses by the sky.
- **Left as they were:** `TownNews` (between two towns on the ground) and `TownLeads` (a quest's site). The convoy's way home
  (`HomeReach`) already took orbital homes through the relay chain; its two same-layer loops in `ConvoyReachSource` are its HF fallbacks
  (Morse and digital), which stay on the ground with the rest of HF by the sky.
- **The mail window from orbit** says what a home up there needs (`PhobosRadioMail_FromOrbit`), and never the HF line a ground home
  gets.

## What stays on the ground

Each says so where the player meets it, greyed out with its reason.

| What | Why |
| --- | --- |
| HF by the sky: the HF week, forecast and outlook, rare HF stations, beacons, the over-the-horizon radar and its noise | They are heard by skywave, which bounces off the layer a station in orbit is above. Upper HF straight down is still a link (OH4) |
| Roads and journeys (`JointJourneys.ByRoad`), power lines, crash sites | They are about the ground itself |
| Microwave backbone towers and link beams | They are aimed along the ground; a dish to orbit is the satellite dish's work |
| The valley telescope, radar sites | They are dug or built into land |
| The ground's weather on a link (rain fade) | Unchanged: an end on the ground still has its weather; one in orbit has none |

## The four questions

| | |
| --- | --- |
| **Lets** | A home in orbit write and read mail, hear towns' news and prices, take part in contests, deploy satellites and listen as a telescope's far half; the ground under it uses it as a mailbox |
| **Stops** | HF by the sky from orbit; mail to places outside the footprint with no relay, holder or satellite; with OH6 on, contact outside passes |
| **Changes** | An orbital home becomes a **relay and mailbox over its region** instead of a radio island; with OH6 the colony plans around passes, or puts up a geostationary satellite to stay in touch, as the real station leans on TDRS |
| **Noticed by** | Towns under the footprint (they write, and are written to), enemies under it (they read plain mail while that setting is on: [O] card 4), the passes window and planner, the convoy's reach home, contests' tables, the hydrogen map (OH8) |

**Risk** (shared rule `designs.md`): **low**. Nothing of the player's is lost; with OH6 on, mail and calls wait for a pass, which the
player sees coming in the passes window. OH6's setting starts on, as the owner chose; the risk grade agrees.

## As built: slice 3 (OH3, OH5) [A]

- **The crosslink track** (`SkyTrack.CirclingFromOrbit`, `FixedFromOrbit`): the home kept over its tile, at the rules' orbit height, turning
  with the planet; a satellite in view while the line clears the rules' grazing height (100 km). Two at 400 km: 34.2 degrees of arc
  either side; a geostationary one: 98.3. Tested in `SkyFromOrbitTests`.
- **The link is worked out across the gap between the orbits**, never less than 500 km [A, authored], and farther costs as a pass does.
  Two orbits that cross are taken never to come nearer than 10 km [A, authored]. A crosslink reads no ionosphere below the fixed limit
  and no antenna pattern by height [simplification].
- **A home in orbit holds mail by itself** (OH5) [A]: one of the holders while its station has power, outside the three the player
  chooses (`MailPlaces.Holders`; the chosen are `MailPlaces.Chosen`). Its Remove button is greyed out with the reason.
- **Fixed with it:** slice 2 had let every HF band through on a link worked out as if a satellite stood overhead (no tile); the fixed
  limit stands there again.

## As built: slice 4 (OH10) [A]

- **Two rules in `SpacePath`**: `Pairs` (two places could ever talk: one layer, or the ground and orbit) and `Heading` (a bearing along
  the ground, a place in orbit taken at the ground beneath it). The link budget's antenna aim, the backbone, the link dish and the Yagi use
  them. Whether two can talk now stays `InView`'s to say.
- **The backbone**: a ground-orbit dish link is worked out as any space link (`EvaluateWorld`), while in view; a troposcatter band across
  layers is refused (Horizon). The places a dish can be aimed at are those in view, nearest first by `SpacePath.Apart`.
- **A jammer in orbit** falls on every town in its footprint, on bands above HF only [simplification: the ionosphere screens HF most
  hours]; the town-to-town reach rules on the ground are unchanged.
- **A pirate station** broadcasts on 2 m (the rules' call-out band) to a home in orbit in view above it, rather than on HF.
- **"In orbit above X"**: `WorldDistance.Where` names a place in orbit by the nearest settlement within 40 tiles of the ground beneath it;
  `WorldDistance.Km` measures by `SpacePath.Apart`. Hostile "near" warnings stay on the ground [A].

## As built: slice 5 (OH6) [A]

- **Setting** `orbitalHomesCircle`, **Homes in orbit circle the planet** [O: on by default], in the Satellites section of the Radio
  Framework's settings and on the wizard's Radio page (its version raised to 3, so the page shows again).
- **One rule, `SpacePath.Centre`**: where a place is now. A circling home (`OrbitalHomes`) stands on a great circle through its tile,
  heading a way taken from its map's ID [A], one lap at the satellites' lap setting, from the tick its map was made there
  (`Map.generationTick`), over a planet turning once a day (`SatelliteOrbitRule`, as a satellite's). `InView`, `AngleRadians`, `Apart`,
  `Heading`, the ionosphere's piercing point and a relay node in orbit all read it, so every contact with the ground becomes a pass with
  no change to its callers. Only the player's homes circle [A]: other things in orbit stay over their tiles.
- **Doppler**: a ground station without the tracking upgrade loses what `DopplerRule` says, at the rules' satellite speed, as with a
  satellite.
- **Inspect pane** (a postfix on `MapParent.GetInspectString`): "Circling the planet, now in orbit above X", and the pass over the
  colony's first home on the ground, now or next (`SatelliteSky.TrackFor` on the home's orbit, kept a day).
- **Simplifications**: the world map draws the ship where it parked; a satellite's crosslink to it is still worked out from its parked
  tile; lists kept by distance (nearest towns of a faction) are sorted by where it was when kept. The passes window does not list it yet.
- **Cost**: the setting off, one flag. On, a tile in orbit is looked up once a tick (a walk over the maps) and its place is a few
  trigonometric functions; a tile on the ground reads one flag on its layer. Not yet measured with `perf.py`.

## As built: slice 6 (OH9) [A]

- **A new contest, the Sky Pass Contest** (`PhobosRadio_ContestSkyPass`): VHF and UHF, one day, field 60, middle score 12, no crowding
  (the crowd's noise is HF's) [A, authored]. `ContestDef.onlyWithHomeInOrbit` [A]: announced only while a home in orbit has a station
  on its bands, so ground play is unchanged.
- **Which contest is announced**: one some home could enter, a station on its bands at a home it could be worked from (before, any HF
  station let every contest in).
- **Worked from orbit** (`RadioContests.Try`): the bands above HF, to towns with a radio on them in view below
  (`SpacePath.InView`, so only during passes with OH6), each link by `EvaluateWorld`'s space path. The contest stations no town stands
  for come only while a town is worked [A]: no HF forecast reaches up there.
- **An HF contest stays the ground's**: from orbit its station is refused with the reason (HF bounces off the sky beneath it, OH4).

## Order of building [A]

Each its own commit, its changelog entry with it:

1. **OH1 and OH2**: the fix. They make no sense apart: the rule is what the mail needs.
2. **OH4**: the live ionosphere, on its own, as it changes built behaviour.
3. **OH3 and OH5**: satellites and the mailbox in orbit, with the satellite lists that skipped a home in orbit (the passes window, the
   planner's needs, a space telescope's tapes).
4. **OH10**: the rest works from orbit, before OH6, so that OH6 changes one rule rather than finds new gaps.
5. **OH6** alone: it changes built behaviour for every orbital home, so it is tested alone. The setting, the wizard row and the
   page's new version go with it.
6. **OH9** (built in 0.264.0), then **OH7** (its picture first, by the owner's pick), then **OH8**.

## Relays

Leans on the relays ([radio advice and relays, Relays](../radio/radio-advice-and-relays.md#relays)): an orbital home **is** a relay over its
region since 0.100.0, and mail held at it (OH5) goes on through the relays and holders the ground has; it needs nothing new of
them. With OH6 on, a chain through the station stands only during its passes. OH10 lets the backbone's dish links reach the station while it
is in view, so it joins the backbone as a node like any home; nothing new is asked of the relays.

## Sources

The figures in Defs and rules come from the [orbit record](radio-orbit-and-satellites.md#the-figures) and
[radio-data-links' sources](radio-data-links.md#sources). Facts marked [unverified] above (TDRS, packet mailboxes on Mir and the space
station, CubeSat deployment, HALCA and RadioAstron, ARISS) are for scale only, and go through
[the reference checks](../radio/radio-reference-checks.md) before any figure from them is used. The secant law for oblique incidence is a
textbook approximation [unverified here]. As built (agent's correction, slice 2): the record first divided the table's MUF by an
M-factor of 3, which belongs to a 3,000 km hop; at the table's 50 km the MUF is foF2 itself, so nothing is divided.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X38: satellites as one of a device's ways home.

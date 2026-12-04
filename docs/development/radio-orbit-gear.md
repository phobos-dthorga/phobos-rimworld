# Talking to orbit: antennas, sets and satellites (3 Dec 2026)

**Status (4 Dec 2026):** all five slices are built. slice 1 (SG1 to SG5) is **in the game since Radio Framework 0.163.0**
([as built](#slice-1-as-built-radio-framework-01550-and-01630-3-dec-2026)), with the sky antenna and the tracking beam in two models each. **Slice 2 (SG6 to SG8) is built in 0.169.0**, the manpack and the dome in the game since 0.170.0 ([as built](#slice-2-as-built-radio-framework-01690-framework-04180-vehicles-01400-3-dec-2026)).
**Slice 3 (SG9 and SG11) is in the game since 0.172.0** ([as built](#slice-3-as-built-radio-framework-01720-3-dec-2026)); SG10, better coax, was built in 0.157.0 in three grades
([machine noise](radio-machine-noise.md)). **Slice 4 (SG14 and SG15), the people in orbit, is built in 0.182.0** ([as built](#slice-4-as-built-radio-framework-01820-4-dec-2026)). **Slice 5 (SG12 and SG13), the big-dish satellite, with the flat vehicle antenna, is built in 0.183.0** ([as built](#slice-5-as-built-radio-framework-01830-framework-04360-4-dec-2026)). Nothing is tested in game.

The owner, 3 Dec 2026: **"We need gear/upgrades/equipment/etc that makes it easier to talk with orbital bodies!"** Then, to the agent's ten
suggestions and its question whether antennas should hear differently overhead: **"I want all of these built! Regarding your question on
whether antennas hear differently overhead, I only want the more realistic option, whatever that would be, especially if the player has opted
for such in their settings. But please record all of these as something to be built, and soon at that"** [O].

Marks: [O] the owner's words; [A] authored by the agent, for the owner to revise; [C] read in our code; [G] read in the game's code; [S] from
a source, listed at the end. The rules of the radio apply (`src/PhobosRadio/AGENTS.md`): performance first, and one link budget decides every
contact.

## Read this first

- **Before slice 1 the colony had no antenna it could point at the sky.** Every VHF and UHF antenna looks along the ground, and the only Yagi is for HF.
- **Real antennas of that kind hear poorly overhead**, and the more gain they have along the ground, the worse it gets. Our sums ignore that
  today. The owner wants it real.
- **So the overhead rule (SG1) and the first sky antennas (SG2 to SG4) ship in the same version.** SG1 alone would take the geostationary
  satellite away from every home.
- **The geostationary satellite is the hard one**, about 38,000 km off. In low orbit the 2 m band is easy already; 70 cm is not.
- **Orbit bounce needs more than gear**: the towns must turn their beams up as well (SG5).

## What was found

Worked out by the agent on 3 Dec 2026 from the shipped figures [C], outside the game. **Nothing here was tested in play.** Each figure is the
decibels to spare for FM voice, the worse of the two directions, with 20 m of today's coax, no local noise, and the satellites as shipped.
**6 is the least that counts as in touch, and 15 is clean** [C].

| Set | 2 m, low orbit, overhead | 2 m, low orbit, 5° up | 70 cm, low orbit, overhead | 70 cm, low orbit, 5° up | 70 cm, geostationary, 40° up |
| --- | --- | --- | --- | --- | --- |
| **As built today** | | | | | |
| Hand-held | 24 | 7 | 15 | −7 | −7.7 |
| VHF desk, mast with the longer collinear | 31 | 14 | 20 | −2 | 1.5 |
| The best today: radio terminal, tracking, 100 W amplifier, that mast | 34 | 21 | 24 | 10 | **5.0** |
| **The same sets with SG1** | | | | | |
| Hand-held, tilted at the satellite by hand | 21 | 4 | 12 | −10 | −10.7 |
| VHF desk, mast with the longer collinear | 12 | 10 | 1 | −5 | −15.5 |
| The best today | 16 | 18 | 5 | 7 | **−12.0** |
| **New gear, with SG1** (a desk with its preamplifier and tracking) | | | | | |
| Sky antenna (SG4) | 31 | 18 | 20 | 7 | −0.5 |
| Tracking beam (SG2) | 40 | 27 | 29 | 16 | **8.5** |
| Tracking beam, antenna preamplifier (SG3), 100 W amplifier | 43 | 30 | 34 | 21 | **14.5** |
| Satellite dish (SG9), antenna preamplifier, the desk's own 25 W | 51 | 38 | 42 | 29 | **16.5** |
| Hand-held with the hand-pointed beam (SG8) | 31 | 14 | 22 | 0 | −0.7 |
| Satellite manpack (SG6), a 70 cm set | none | none | 31 | 18 | **10.0** |
| Satellite dome on a vehicle (SG7) | 38 | 25 | 28 | 15 | **8.0** |

- **A correction to what the owner was first told**: the best set today was given as about 6 dB, just in touch. Coax loses more on 70 cm than
  that sum took (2.8 dB for 20 m, not 1.6), so it is **5, just short**. A shorter cable run brings it back to 6.
- **A short whip beats a tall collinear for the sky.** With SG1 a desk on its plain whip has 13 to spare overhead on 2 m, and on the mast that
  is 6 dB better along the ground it has 12.
- **The bounce** [C: `EmeRule`, 1,000 m² at 400 km; an ordinary industrial town's 50 W and 3 dBi; weak-signal digital on 2 m; out / back, 6
  needed both ways]:

| The object's height at both ends | Today: 400 W and the mast | Tracking beam, SG3, 400 W, and the town's beam turned up (SG5) | The bounce array (SG11) instead of the beam |
| --- | --- | --- | --- |
| 75° | −3 / −10 | 12 / 10 | 18 / 16 |
| 60° | −5 / −12 | 10 / 8 | 16 / 14 |
| 45° | −8 / −15 | 7 / 5 | 13 / 11 |
| 30° | −13 / −20 | 2 / −1 | 8 / 5 |

So today a bounce with an ordinary town does not open on 2 m. Stronger towns (spacer, the Empire, a faction's main station) were not worked
out. These figures leave out any polarisation loss and what the sky's noise costs on 2 m.

## What gets built

Each row answers the four questions of the shared rule on designs: what it **lets** the player do, what it **stops**, how it **changes** what
they do, and what **notices**.

### The rule

| Row | What | Lets, stops, changes, notices |
| --- | --- | --- |
| **SG1** | **Antennas hear by direction, up as well as round** [O: the realistic option, except on the simplest setting]. Three parts, below: the shape of an antenna's gain in height, its polarisation, and the quiet of the sky | **Lets** a sky antenna be worth building. **Stops** a mast reaching satellites high overhead on 70 cm, and any home reaching the geostationary one without a sky antenna. **Changes** what is built: one antenna for the ground, another for the sky. **Notices**: every link to and from orbit, satellite mail, the passes window, the link sheet |

- **The shape.** For an upright antenna, the form of Recommendation ITU-R F.1336-5: its average side-lobe pattern for antennas that are alike
  all round [S1]. The half-power width in height is 107.6° × 10^(−gain ÷ 10): 108° at 0 dBi, 54° at 3 dBi, 27° at 6 dBi. Inside it the gain
  falls by 12 × (angle ÷ width)² dB; outside it follows the recommendation's side-lobe line, with its k of 0.7 for ordinary antennas. **It is
  stated for 400 MHz to 70 GHz; using it on 2 m is ours** [A].
- **Antennas that are pointed** (the beam, the dish, the array, the manpack's, the dome, a town's beam) have their full gain where they point.
  Off it, `BeamRule`'s shape [C], as the HF Yagi has.
- **A hand-held is tilted by whoever holds it**, as real operators do, so it loses nothing to the shape [A].
- **HF dipoles** use the rule they already have toward a height (`Skywave.ElevationDb` [C]), on 20 m and up, where HF crosses to orbit.
- **Polarisation.** Our satellites send circular [A], as many real ones do, so that their tumbling matters less. A straight (linear) antenna
  catches half of it: **3 dB lost** [S2]. The sky antenna, the beam, the dish, the array, the manpack's and the dome are circular and lose
  nothing. The hand-pointed beam is linear, as the common real one is.
- **The quiet sky.** A receiver's floor is taken at 290 K, the warm ground's [C]. An antenna looking up hears the sky instead. Recommendation
  ITU-R P.372 maps it at 408 MHz and has it fall as the frequency to the power 2.75 [S3], so on 2 m it is about 17 times as hot as at 408 MHz.
  **A quiet preamplifier therefore pays on 70 cm, and hardly on 2 m.** To be set from the maps when built; until then 70 K on 70 cm for an
  antenna pointed up, as some warm ground always leaks in, and 400 K on 2 m [A]. **The sums above leave this out**: receiving is a little
  better than they say on 70 cm, and a little worse on 2 m. Satellites look down at a warm planet, so theirs stays 290 K.
- **Realistic, except on the simplest setting** [O: the Decisions page, 3 Dec 2026, "Yes, on the simplest setting only"]. With **How fast a data
  link runs** on **One speed**, every antenna reaches satellites as it does today. The two other choices are realistic. That setting is the
  one the radio's rules let change how a link is worked out (`src/PhobosRadio/AGENTS.md`).
- **Where it is told**: the link sheet gains a line for the antenna's gain toward that height, and one for polarisation. The passes window says
  when a station's antenna looks only along the ground and a sky antenna would hear the pass better.
- **What must still work afterwards** [A]: **aircraft through the geostationary satellite** (RV3 [C], about 10 dB to spare today). Real
  aircraft carry an antenna of its own on their back for this, so the aviation radio gets a separate gain toward the sky, 2 dBi circular, and
  keeps what it has. **An orbital home** is taken to aim its antennas at the planet, as satellites do.

### At home

| Row | What | Figures [A unless marked] | Lets, stops, changes, notices |
| --- | --- | --- | --- |
| **SG2** | **The tracking beam**: two crossed Yagis (2 m and 70 cm) on a mount that turns and tilts, on a low mast. It follows a pass across the sky, and rests on the geostationary satellite between passes | 12 dBi circular, about 45° wide, both bands. A real folding crossed Yagi for UHF satellites is 12 dBic [S4] | **Lets** a home hold the geostationary satellite, and 70 cm from horizon to horizon. **Stops** nothing: the ground antenna beside it goes on, as a station already takes its best. **Changes** a pass from a figure into something to watch. **Notices**: anyone on the map; its station's pane |
| **SG3** | **The antenna preamplifier**: an upgrade for the tracking beam, the sky antenna, the dish and the array. It boosts what arrives before the cable weakens it | Noise figure 1 dB, gain 20 dB, so on receive the cable and the station's own receiver hardly matter. Sending is unchanged. It takes the place of the desk's preamplifier, never added to it | **Lets** the antenna stand far from the desk. **Changes** where it is put: far from the generators. **Notices**: the coax view's figures |
| **SG4** | **The sky antenna** (an "eggbeater"): two crossed loops on a short pole, no moving parts, cheap | 3 dBi circular toward the whole sky, both bands. The fall toward the horizon is to be set when built; the sums take none | **Lets** an early colony use every low satellite well. **Stops** short of the geostationary one. **Notices**: the passes window |
| **SG9** | **The satellite dish**, 3 m across, on a mount that turns and tilts. 3 × 3 cells | By the aperture formula at 55%: 20 dBi on 70 cm, 10.6 on 2 m | **Lets** a clean geostationary line on the desk's own 25 W, and the most mail in a pass. **Changes** where a colony puts its best radio site. **Notices**: the map. It is DL20 of [data over the radio](radio-data-links.md), with DL54's turning |
| **SG10** | **Low-loss coax**: a second, dearer cable, laid as the first is | 2.67 dB a 100 m at 150 MHz, from a common half-inch cable's data sheet [S5], against today's 8 at 146 [C]. It saves 1.9 dB in 20 m on 70 cm | **Lets** long runs, for every antenna. **Changes** upgrading: the cable is a choice again. **Notices**: every link through it |
| **SG11** | **The bounce array**: four long beams on one mount, for 2 m | 18 dBi, about 22° wide | **Lets** bounces hold when the object is lower, so far more of the planet is open. **Stops** nothing. **Notices**: far towns, whose cards and requests come by it |

**SG5. Towns turn their beams up for a bounce** [A]. A town already points a 12 dBi beam at a satellite (`SettlementRadios.EndTowardSky` [C]),
but a bounce asks for its ground antenna (`RadioEme` calls `FactionDoctors.EndOf` [C]). It takes the sky end too. **The player guide says of
bounces that "a Yagi and an amplifier help a great deal"**, and today there is no Yagi for VHF or UHF: that line is put right in the same change.

### On the road

| Row | What | Figures [A unless marked] | Lets, stops, changes, notices |
| --- | --- | --- | --- |
| **SG6** | **The satellite manpack**: a 70 cm set carried on the back, with a folding crossed Yagi on a tripod. Worn in the belt slot, as the HF manpack is. It works only at rest: in a caravan that has stopped, or for a wearer standing still | 20 W, noise figure 3 dB, 12 dBi circular (the real folding antenna's [S4]) | **Lets** a caravan call home from a third of the planet, at any hour. **Stops** being used on the move. **Changes** how far a caravan dares to go. **Notices**: calls to factions, advice and evening calls home, which already ask what a caravan's radio reaches |
| **SG7** | **The satellite dome**: a fitting for land vehicles and boats, steadied so that it stays aimed while moving. Beside the dual-band radio, which it needs | 9 dBi circular, noise figure 3 dB, the dual-band radio's 25 W. About a metre across, so it takes a roof or a mast | **Lets** a convoy or a boat use the geostationary satellite while moving. **Stops** small vehicles with no room for it. **Changes** what a command vehicle is. **Notices**: reach home, and crewless trucks driven through relays |
| **SG8** | **The hand-pointed beam**: a light folding Yagi held in the hand, for a hand-held | 10 dBi, linear, both bands. Its user does nothing else meanwhile | **Lets** a 70 cm hand-held work most of a pass. **Stops** short of the geostationary satellite, until SG12. **Changes** what a lone traveller carries. **Notices**: a caravan's radio |

**A flat vehicle antenna was weighed and set aside as the main one.** A real low-profile one for vehicles on the move is 3 dBic straight up,
−0.5 at 45° and −3.5 at 20° [S6]. By the same sums that is about −2 to our geostationary satellite, and about 15 to SG12's. So it belongs
**with SG12**, as the small vehicles' choice.

### In orbit, and who is up there

| Row | What | Figures [A unless marked] | Lets, stops, changes, notices |
| --- | --- | --- | --- |
| **SG12** | **The big-antenna geostationary satellite**: a late-game payload whose dish unfolds in orbit like an umbrella | 30 dBi (a dish of about 10 m on 70 cm; a real one for telephones held in the hand is 22 m [S7]), 50 W. A dish that size lights only a small spot, so real ones throw many spots at once. Ours covers the same third of the world as the first one | **Lets** a plain 70 cm hand-held reach it with about 6 dB, and with about 16 through the hand-pointed beam. **Stops** nothing. **Changes** every traveller's reach: the far end of the radio's road. **Notices**: every UHF set in view |
| **SG13** | **The big dish may not open fully at first**, as a real one did not [S7] | One launch in ten. It works as an ordinary geostationary one until it opens, always within 15 days | **Changes** a launch into a story. **Notices**: a letter each way |
| **SG14** | **Hail a passing trade ship from your own station.** Right-click a station, then **Hail** and the ship's name. The link budget decides, the ship standing overhead at the orbit's height | The ship: 50 W, 6 dBi circular, on 2 m and 70 cm. In touch, you trade as at the console. **A station that looks at the sky hears a ship coming first**: up to 6 hours before, by how much it has to spare, with what kind of trader it is | **Lets** a colony trade with ships with no comms console, and get its goods ready. **Stops** nothing: the console works as before. **Changes** what a sky antenna is for, besides satellites. **Notices**: a letter, the Log tab, a QSL card from the ship's operator |
| **SG15** | **Children talk to the crew** (RN39 of [life on the air](radio-life-on-the-air.md); needs Biotech). While a ship is in touch, a child asks it questions, as schools do with the International Space Station in a pass of about ten minutes | Once a ship; a large boost to learning | **Lets** a pass be an event for children. **Notices**: the child's learning and memory, the Log tab |

**What the game does for SG14** [G]: `TradeShip.TryOpenComms` opens the trade window for a negotiator and asks nothing of the console itself, so
a station may call it. Goods still come from near a trade beacon, as today. Holding an arrival back for the early word would follow the raid
warning's way (`Patch_Storyteller_TryFire_RaidWarning` [C]); the arrival's own code was not read.

## The order

**Soon** [O: "and soon at that"]. Each slice is its own commit with its own test rows; the cut into slices is the agent's [A].

| Slice | What | Why there |
| --- | --- | --- |
| **1** | SG1 with SG2, SG3, SG4 and SG5 | The realistic rule and what answers it, together. **Never SG1 alone** |
| **2** | SG6, SG7, SG8 | Changes play the most for convoys and boats |
| **3** | SG9, SG10, SG11 | The dish can share its mount, its turning and its art with the microwave dishes of [data over the radio](radio-data-links.md), slice 4, so it follows them |
| **4** | SG14, SG15 | People in orbit to talk to |
| **5** | SG12, SG13, with the flat vehicle antenna | The late game |

**It meets work under way.** The microwave slice of data over the radio is being built now, in some of the same code. Slice 1 starts once that
is committed, or by agreement with its session.

## Slice 1 as built (Radio Framework 0.155.0 and 0.163.0, 3 Dec 2026)

**The antennas' Defs are in `mods/PhobosRadioFramework/SkyGear/`**, a folder of their own that `LoadFolders.xml` lists since 0.163.0, when their pictures were in. The rule looks for a Def
that looks up, so **SG1 came on with that folder**. SG5 and the aircraft's antenna have worked since 0.155.0.

**Two models of each** [O: the owner's notes on the Picks page, 3 Dec 2026]. Of the sky antenna: "One can be smaller and the other can be larger, in some sense?" Of the tracking beam's stand
and beams: "One can be the lighter-duty model and the other a more, heavy-duty, upgraded, one?" So both tries of every picture are used. Which try is which model, and every figure, is the
agent's [A]:

| Building | Toward the sky | Size, power | Cost | Needs | What it is for |
| --- | --- | --- | --- | --- | --- |
| Sky antenna (try 1) | 2 dBi overhead, −2 at the horizon | 1 cell, none | 15 steel, 1 component | Local radio | An early colony's satellites |
| Large sky antenna (try 2) | 3 dBi overhead, 2 at the horizon | 1 cell, none | 40 steel, 2 components | Local radio | 4 dB more low down, where a pass spends most of its time, so more mail in each |
| Tracking beam (try 1) | 12 dBi, followed | 2 × 2, 30 W | 100 steel, 4 components | Software radio | The least that holds a geostationary satellite: 8.5 dB to spare in the table above, 6 needed |
| Heavy tracking beam (try 2) | 15 dBi, followed | 3 × 3, 60 W | 220 steel, 8 components | Communications satellites | 3 dB more both ways: 11.5 there, and about 17 with the preamplifier and 100 W, which is clean. It is RU10 of [the upgrades reassessed](radio-upgrades-review.md) |

- **Why a bigger sky antenna is not simply stronger**: the sky is half of all directions, so an antenna that hears the whole of it can average 3.01 dBi over it and no more, whatever its
  size. So the large one is better low down, not overhead. A test holds both to that.
- **One figure for both bands**: a real pair on 5.7 m booms has 14.4 dBic on 2 m and 18.9 on 70 cm [S8]; the heavy beam's 15 keeps to the lower of the two, about.
- **SG11, the bounce array, keeps its place**: 18 dBi, on 2 m only. The heavy beam is half way there.

| Part | Where | How it works |
| --- | --- | --- |
| The rule (SG1) | `Physics/SkyAntennaRule.cs` (`SkyPattern`, `SkyShape`); tests in `SkyAntennaRuleTests` | The recommendation's average side-lobe pattern with k 0.7: 108°, 54° and 27° wide at 0, 3 and 6 dBi. The 6 dBi mast loses 15.6 dB overhead |
| Where links read it | `Services/SkyAntennas.cs`, called only from the branch of `LinkBudgetService` for a hop to or from orbit | Gain by height, polarisation (3 dB, shown on the link sheet in the place of what stands in the way), the quiet sky and the preamplifier. Links along the ground never come here |
| A pass (SG1) | `SkyLink.Pattern`; `SatelliteSky` | The antenna's fall is taken along the arc by the same rule, so the mail, the passes window and calls agree. A home's best station is the one that runs fastest over three moments of a pass, no longer the one that is best overhead |
| The sky's temperature | `RadioRulesDef`: `skyKelvinAt408MHz` 21, `skyGroundLeakKelvin` 45 [A] | About 65 K on 70 cm and 400 K on 2 m. The maps' own values were not read off |
| The tracking beam (SG2), the lighter of two | `Comps/CompSkyMount.cs`, `Services/SkyMounts.cs`, `Physics/SkyAim.cs` | 12 dBi, 30 W, 2 × 2, after software radio. It follows the satellite with the home's mail, then the highest, then a geostationary one, else waits where the next one rises |
| The preamplifier (SG3) | The figure `antennaPreampDb`; Friis's formula in `SkyAntennaRule.NoiseFigureDb` | 20 dB and a 1 dB noise figure. The desk's own preamplifier then counts for nothing |
| The sky antenna (SG4), the smaller of two | Defs only | 2 dBi overhead, 4 dB less at the horizon, most of the fall low down (3 and 3 before its pictures were in). After local radio |
| Towns' beams (SG5) | `RadioEme` takes `SettlementRadios.EndTowardSky` beside the ground end | The better of the two carries the bounce |
| Advice | `PhobosRadio_Sky.xml` | The passes window, the mail window and a link's reason say when an antenna that looks along the ground is what costs it |

**Simplifications** [A], for the owner to revise: a tracking beam counts as pointed at whichever satellite a link asks about, so one beam serves several at once; its turning is for
looks. Along the ground both antennas have −6 dBi. Satellites and everything in orbit aim at the planet. HF to orbit keeps its floor and loses nothing to polarisation.

**Cost** (not measured; a recording waits for the folder to load and for the owner's yes): a few logarithms more for each end and band of a hop to orbit, when one is worked out. A
pass sums the pattern once more at each of its steps. The mount asks what to follow once a rare tick for a map, and while it is on screen works a few sines and draws one mesh a
frame. **Nothing runs every tick, and links along the ground cost what they did.**

**Pictures**: `assets/phobos-radio/requests/orbit-gear-paid.json`, three pictures at two tries each [O: "Yes, you may spend that", up to US$0.61]; about US$0.32 was spent. All six are used.
Each beam turns about its hub's place in its own try (`turns_about`), and their build-menu icons are laid together from the shipped parts by `scripts/art/stack_icon.py`.

**Tests in game**: rows 1057 to 1061, 1087 and 1088 of the [test pass](in-game-test-pass.md).

## Slice 2 as built (Radio Framework 0.169.0, Framework 0.418.0, Vehicles 0.140.0, 3 Dec 2026)

**The manpack's and the dome's Defs are in folders of their own, `RoadSky` and `Mods/VehicleFramework/RoadSky`, loaded since 0.170.0 with the owner's picks of their pictures [O]: the manpack's second try and the dome's first.** The beam came in 0.169.0.

The owner: **"Go for Slice 2, and the US$0.24 is okay"** [O]. The figures are the table's above; a test holds the shipped Defs to the geostationary satellite 40° up: the manpack 9 to 11 dB to
spare, the dome 7 to 9, the hand-held's beam short of 6 (`CarriedSkyGearTests`).

| Part | Where | How it works |
| --- | --- | --- |
| What is pointed | `Services/SkyGear.cs`: `SkyGear`, `SkyGearExtension`, `HandSkyGear`; `RadioEndpoint.PointAtSky` | An end is told it points an antenna at the sky. Only links to and from orbit read it (`SkyAntennas`) |
| The manpack (SG6) | `RoadSky/Defs/SatelliteManpack.xml`; `skyAtRest` on the radio | 20 W, 12 dBi circular at rest; a short whip of 0 dBi always |
| The hand-pointed beam (SG8) | `SkyGear/Defs/HandSkyGear.xml`; `SkyGearExtension` on the item | 10 dBi, linear, for the caravan's most powerful VHF or UHF hand-held. One beam serves one hand-held |
| A caravan on foot | `CaravanRadios.Ends` | One of each kind of radio worn or packed, a kind another outdoes left out. At rest, with the gear above. Before it only the most powerful counted |
| Somebody on a map (SG6, SG8) | `StandingSets` in `PhobosRadio.Vehicles` | On a map no station serves, a colonist with the gear is a gateway of their own, as a dual-band vehicle is for others. `ConvoyRemoteReach.GatewayOf` chooses |
| The dome (SG7) | `SatelliteDome`; `PhobosFitting_SatelliteDome` | Fitted, standing and powered, it is added to the dual-band radio's end wherever one is made (`VehicleVoice.EndOf`): reach home, relays, crewless trucks, a parked vehicle |
| Its mount | `SatelliteDomeMount`, VS19 of [the vehicle standard](vehicle-standard.md) | One part after all others. **`lastOrder` is new**: a part added last to a loadout others build on would have moved the trawler's own last parts in a save |

**Where it differs from the table above** [A], for the owner to revise:

- **The manpack works on the move as an ordinary 70 cm radio** on its short whip. The table says it works only at rest; that holds for its antenna.
- **On a map the manpack serves somebody at work in one place**, so tending by advice works. The beam serves only somebody idle, drafted or not. Neither works under a roof.
- **The dome has a mount of its own**, not the roof mount, which boats and military vehicles lack. It asks for 2,000 kg and up.
- **An HF manpack no longer silences the hand-held beside it** in a caravan. It did so before because only the most powerful radio counted.
- **Without Vehicle Framework** a caravan's own line home is not worked out, as before; its calls to factions are.

**Costs, weights, work, skills and research** are all [A]: manpack 50 steel, 5 components, 7 kg, Crafting 7, software radio; beam 20 steel, 1 kg, Crafting 4, local radio; dome 40 steel, 4
components, 30 kg, 5 A at 12 V, skill 6, software radio.

**Cost to run** (by reading the code; not measured): a caravan's ends are gathered when its reach is asked, as before, and each more kind of radio is one more end in the relay search. On a map of
the player's that is no home, each colonist's gear is looked over every 250 ticks, and the search runs for those who have any. The dome is a few lookups when its radio's end is made.
**Nothing runs every tick.**

**Other factions' vehicles**: a raider's vehicle has the mount, empty, and no dome is ever made for it. A captured one takes a dome like any other.

**Risk**: none beyond the gear's own cost, and no setting. **No setting was added.**

**Pictures**: `assets/phobos-radio/requests/orbit-gear-2-paid.json`, the manpack and the dome at two tries each; US$0.218 of the US$0.24 was spent. The beam's was put together for nothing from the
picked tracking beam (`compose_hand_beam.py`).

**The dome is drawn on any vehicle it is fitted to** [O: the owner's rule of the same day, that an upgrade and the picture agree]. `PhobosFittingPictureExtension` (D'thorga Framework) gives every design
that can take the fitting one small picture of it, turned with the vehicle. Its places on 52 vehicles of the owner's game were read from each one's own picture [A]: the cab or car roof, the trawler's
foredeck, the deck behind a turret. Any other vehicle has it on its middle line, ahead of the middle, or behind it where there is a turret. It stays on the middle line because many vehicles face west
by a mirror image. Not looked at yet: the dome over a roof tent or cab armour, and under a tank's gun turned to the rear. **The fittings window shows the dome itself, not the vehicle with it on**; a
picture of the vehicle there is still open.

**Tests in game**: rows 1132 to 1137 of the [test pass](in-game-test-pass.md).

## Slice 3 as built (Radio Framework 0.172.0, 3 Dec 2026)

The owner: **"Go, pictures included"** [O]. **SG10 was already there**: low-loss coax and two hardlines came in 0.157.0.

| Part | Where | How it works |
| --- | --- | --- |
| The satellite dish (SG9) | `SkyGear/Defs/SkyGear.xml`, `PhobosRadio_SatelliteDish` | 3 × 3, 60 W, 260 steel, 10 components, after communications satellites. 20 dBi on 70 cm and 10.6 on 2 m; a test holds both to the formula for 3 m at 55% |
| The bounce array (SG11) | `PhobosRadio_BounceArray` | 3 × 3, 80 W, 320 steel, 10 components, same research. 18 dBi, 2 m only |
| A gain toward the sky by band | `skyGainByBand` on the antenna; `RadioEndpoint.PatternOn` | Read in the one place every link to orbit reads a gain by height |
| A head seen as a solid thing | `Physics/SkySolid.cs`; `SkyPart` and `CompSkyMount.DrawParts` | Discs and rods with places of their own on the head. Each is turned, tilted and laid on the map's slant (`SkyAim.Slant`), the nearer over the farther. A disc shows its face or its back; one seen edge-on keeps an eighth of its width |
| What the array follows | `SkyMounts.Target`, `followsBounces` | What the best open bounce comes off (`RadioEme.Open`); with none, a satellite that works 2 m |
| What any mount follows | `SkyMounts.Works` | Only a satellite with a band its antenna has, so the array never rests on one it cannot hear |

- **With an antenna preamplifier the dish has 15 to 19 dB to spare** to the geostationary satellite 40° up on a desk's 25 W through 20 m of ordinary coax, by a test on the shipped Defs. 15 is clean.
- **On 2 m the dish is weaker than either tracking beam**, as a real one of its size is. That is the dish's price, beside its cost.
- **Costs, work, weights, power, paces and the research** are all [A], and so is one stand for both buildings.

**Cost to run** (by reading the code; not measured): while on screen, one mesh and a few sums a frame for each part: **seven for the dish, eight for the array**. What to follow, once a rare tick
for a map and a kind of mount. The array asks for the open bounces, which are worked out once a game hour for a home, whether or not its pane is open. **Nothing runs every tick.**

**Pictures** [O: about US$0.24]: `assets/phobos-radio/requests/orbit-gear-3-paid.json`; **US$0.148 was spent**. The dish's face and back are two halves of one picture, so they match, at two tries.
The stand had one try, as the run stopped at its cap. The array's beams are put together from the picked heavy tracking beam, and the tubes and the dish's feed are drawn by script
(`assets/phobos-radio/compose_sky_heads.py`), for nothing. The script also draws both heads as the game does (`--preview`).
**The owner's answers, 3 Dec 2026, by card** [O]. Which dish? **Try 1 (the agent's lean)**; try 2. The array as it looks? **Yes, use it (the agent's lean)**; yes, but with a stand of its own, for about
US$0.06 more; a note on the Picks page.

**Risk**: none beyond their own cost. **No setting was added.**

**Tests in game**: rows 1161 to 1163 of the [test pass](in-game-test-pass.md).

## Slice 4 as built (Radio Framework 0.182.0, 4 Dec 2026)

**SG14 and SG15.** The owner, 4 Dec 2026: "Go ahead with people in orbit, please!" [O]. Test rows 1204 to 1209. **Not yet tested in game.**

**What the game does** [G]: the storyteller fires `IncidentWorker_OrbitalTraderArrival`, which picks a kind of trader and adds a `TradeShip` to the map's list. A letter comes, and later a message
that it is leaving, only where a comms console stands. `TradeShip.TryOpenComms` opens the trade window and asks nothing of a console; what it asks of the colonist is `CanCommunicateWith`.

| Part | As built | Note |
| --- | --- | --- |
| The ship's radio | `PhobosRadio_ShipSet` (50 W, 6 dBi, 2 m and 70 cm) | Circular and straight overhead, by `LinkBudgetService.EvaluateOverhead`, as a satellite is. The best of each station's antennas, kept a rare tick (`OrbitShips.Links`) |
| How early she is heard | `PassingShipRule`, game-free and tested on the shipped Defs | A signal falls with the square of the distance, so what a station has to spare says how far out it first hears her; she comes in at 10 km/s |
| Holding her back | The last in the chain of `Storyteller.TryFire`, with the raid warnings ([comms console](radio-comms-console.md)) | Her kind is picked by the game's own rule when she is heard, and kept, so **the ship announced is the ship that comes**. Never a quest's, a forced or an already queued one |
| No console | Once a game hour, a ship nobody announced, if somebody listens at a station that hears her | The game's own words. A prefix on `PassingShip.Depart` says that she left; it never skips the original |
| Hailing | `JobDriver_PhobosHailShip`, and `HailShipOnTheGo` from a hand-held on the same map | About 3 seconds, and more on a weak line by the words that get through. **A powered orbital trade beacon is needed**, as at the console |
| Proof | The Log, and one card a ship, with a picture from her name (`QslShipArt`), a callsign ending in /S and an award of its own | She has no tile, so her card counts toward no grid or distance award |
| Children | `ShipTalk`: an hour at the desk, 4 questions of 13 subjects, put together by the game's grammar (`PhobosRadio_ShipTalk`) | Once a ship. The child learns 0.6 of the whole need, each child listening in the room 0.3; a memory of +8 or +4 for 8 days. They choose it by themselves in place of radio school |
| Turning mounts | `SkyMounts`, when no satellite is up | Looks, and the pane names the ship |

**With the shipped figures** (worked out by tests, not in play): a ground mast gives no early word; a sky antenna 1 to 3 hours; the tracking beam 3 to 6; the heavy beam the full 6.

**Choices** [A], for the owner to revise: her 10 km/s (about what a craft from another planet has); at least an hour's notice or nothing is said; somebody must be listening and **nobody is woken**, and a
ship nobody hears comes as the game sends her; a home in orbit is as far from her as one on the ground; a hand-held reaches her only on the station's own map, not from a convoy; the trade beacon for
trade but not for the children; every word said, her callsign, card and award, and the children's figures.

**Cost to run** (by reading the code; not measured): one link for each station antenna when a ship comes and when somebody asks or looks, kept a rare tick. Once a game hour a look at each home's list of
ships, nearly always empty. **Nothing runs every tick.** Saved: which of the ships still overhead children have asked.

**Pictures**: none; the cards are painted by script in the game. **Risk**: none. **No setting was added.**

## Slice 5 as built (Radio Framework 0.183.0, Framework 0.436.0, 4 Dec 2026)

**SG12, SG13 and the flat vehicle antenna.** The owner, 4 Dec 2026: "Go ahead with the big satellite, picture included!" [O]. Test rows 1210 to 1213. **Not yet tested in game.**

| Part | Where | How it works |
| --- | --- | --- |
| The satellite (SG12) | `PhobosRadio_SatelliteBigDish`, with a repeater and a mail radio of its own | 50 W, 30 dBi on 70 cm, 12 conversations, 1,024 MB of mail. Military UHF for aircraft at 27 dBi, as the same dish gains less on longer waves (the aperture formula at 55%, 10 m) |
| A hand-held on the road | `CaravanRadios.Ends`, unchanged | The link budget alone decides. **6 to 8 dB to spare on a plain UHF hand-held, 15 to 18 through the hand-pointed beam**, by a test on the shipped Defs with the satellite 40° up |
| A hand-held at a camp | `StandingSets`, asked only while `Satellites.HandheldBands` has a band | On a map no station serves, somebody with a UHF hand-held is a gateway of their own in the open: standing, walking or at work. A vehicle with the dual-band radio that gets home comes first, then a manpack or a beam that can be used now |
| The dish sticks (SG13) | `UnfoldingDish` on the payload; `WorldObject_PhobosSatellite.StickDish` and `OpenDish` | One launch in ten, for 3 to 15 days. Meanwhile it has the first geostationary satellite's repeater, mail radio and 4 conversations (`Transponder`, `MailRadio`, `RelayChannels`, which every reader asks now). A letter each way. After SkyTerra 1 [S7] |
| The flat antenna | `PhobosFitting_SatelliteFlat`, on the satellite dome mount; `SkyShape.Flat` | 3 dBi straight up, 8 dB less at the horizon, so much a degree: within 0.6 dB of the real one at its three measured heights [S6]. **12 to 18 dB to spare to the big dish, and too little for the first geostationary one**, by the same test |
| Where it is drawn | `placesOf` on D'thorga Framework's `PhobosFittingPictureExtension` (0.436.0) | It takes the dome's places on the vehicles the dome has one on, so the list is written once |

**Choices** [A], for the owner to revise: the name; the research (**unfolding dishes**, 6,000, after geostationary satellites); 250 plasteel, 60 gold, 16 components, 12 advanced components, 900 chemfuel,
Crafting 14; 12 conversations and 1,024 MB; 3 days as the soonest a stuck dish opens; nothing the player can do to free it sooner; the flat antenna's 15 steel, 2 components, 6 kg, 1 A, skill 4, software radio
and no least weight; one convoy with both antennas calling by the better one; a roof stopping a hand-held toward a satellite.

**Risk**: some days of a satellite's best, seen coming by letter: **low**. Under the built setting **Satellites age**: with it off a dish never sticks, and a stuck one opens at once. **No setting was added.**

**Cost to run** (by reading the code; not measured): a comparison for each satellite every 250 ticks. Which bands a great dish hears is looked up at most every 250 ticks, and only where somebody asks. While one
works, each colonist with a UHF hand-held on a map that is no home is asked as one with a manpack is. **Nothing runs every tick.**

**Put right on the way**: the launch letter and the launch button told of a satellite that comes back every lap, for geostationary ones too, which never move.

**Pictures**: `assets/phobos-radio/requests/orbit-gear-5-paid.json`, two tries, **US$0.113**. Which one, by card? **Try 1 (the agent's lean)**; try 2; neither. The owner, 4 Dec 2026: "#1? Though maybe we can still
use the other for something else." [O]. **Try 2 is kept for that** on the `art-references` branch as `sat-big-item-2`. The agent's idea for it [A]: a small radio telescope in orbit for the
[hydrogen line](radio-hydrogen-line.md#the-telescope-in-orbit-as-built-radio-framework-01850-4-dec-2026), above every machine's noise; a dish folded for launch is just what one needs. **Built in 0.185.0**, on the owner's "I also
like your idea, let's go ahead with that" [O]. The flat antenna's picture is drawn by script
(`assets/phobos-radio/draw_flat_antenna.py`), to match the dome's, for nothing.

## Where it goes in the code

| Part | Where | Note |
| --- | --- | --- |
| The shape in height, polarisation, sky noise | A new game-free rule in `src/PhobosRadio/Physics/`, with tests against the recommendation's own figures | One place, read by every link |
| The height of the far end | `SpacePath.NodeMetres` gives it for a moving satellite only | The geostationary one, an orbital home and a trade ship need it too |
| A pass's take | `SatelliteSky` works a link out as if overhead, and `SkyPass` shifts it by distance along the arc. With SG1 the gain changes along the arc as well | **The mail, the passes window and the sky arc must use the same rule**, or they will disagree with calls |
| Which antenna a station uses | `FactionDoctors.StationEnds`, whose callers take the best of a station's antennas for each link | A sky antenna counts for little along the ground |
| The turning mount | `CompYagi` turns round. The sky needs a tilt as well | Shared by the beam, the dish and the array |
| Towns' beams | `SettlementRadios.EndTowardSky` | SG5 |
| Away from home | `VehicleRadios`, `CaravanRadios`, `HomeReach`, `FlightRadio` | SG6 to SG8, and the aircraft's own sky gain |

## Cost

| What | When it runs | Cost |
| --- | --- | --- |
| SG1 | When a link to orbit is worked out, as now | A few logarithms more for each. Links along the ground: none |
| A pass's take (SG1) | As now: once, and again when the link, the lap or the setting changes | About twice today's few hundred sums |
| The turning mounts | The aim once a rare tick, from the clock; drawn each frame only while on screen | One sum and one picture, as the HF Yagi |
| SG6 to SG8 | When a caravan's or a vehicle's reach is asked, as now | One more set to weigh |
| SG14, SG15 | When a ship comes, and when somebody asks | One link budget for each station antenna |

**Nothing runs every tick.** Slice 1 is measured with `python scripts/perf.py` before and after (ask the owner first).

## Risk

| What | What can be lost | Grade | Setting |
| --- | --- | --- | --- |
| SG1 | Reach a colony has now: satellites high overhead on 70 cm, and the geostationary one. Nothing is destroyed, and SG2 or SG4 gives it back. **The changelog must say so at the top** | Low | None of its own: **How fast a data link runs** on **One speed** keeps today's reach |
| SG13 | Some days of a satellite's best | Low | Under the built **Satellites age** |
| The rest | Nothing beyond its own cost | None | None |

## Art

**The tracking beam's and the sky antenna's pictures are made and in the game** (0.163.0). In-world art is paid, on the owner's word. The manpack's and the dome's are made
(slice 2). The dish's and the array's are made (slice 3). The big satellite's is made (slice 5).

## Choices

- **The owner's** [O]: all of it built, and soon; the realistic way for antennas overhead, and only that.
- **The agent's, for the owner to revise** [A]: every figure so marked; the slices and their order; satellites sending circular; the hand-held
  tilted; the sky's temperatures; the aircraft's own sky gain; the manpack only at rest; the dome needing the dual-band radio; the big satellite
  covering what the first one does; SG13 altogether; the console going on beside SG14.
- **The owner's, on the Decisions page, 3 Dec 2026** [O]. Should players on the simplest radio setting keep antennas that hear alike in every
  direction? Offered: no, realistic for everybody (the agent's lean); **yes, on the simplest setting only (picked)**. Should a station that looks
  at the sky hear a trade ship coming before it arrives? Offered: **yes, up to 6 hours before (picked; the agent's lean)**; no, only when it arrives.

## Sources

Read on 3 Dec 2026. What they say is theirs; every use made of it here is ours, and none of them endorses it.

- **S1.** ITU-R, [Recommendation F.1336-5](https://www.itu.int/dms_pubrec/itu-r/rec/f/R-REC-F.1336-5-201901-I!!PDF-E.pdf) (January 2019),
  recommends 2.2 and 2.3: the average side-lobe pattern of omnidirectional antennas, its half-power width, and k.
- **S2.** AMSAT (the Radio Amateur Satellite Corporation), ["For Beginners"](https://www.amsat.org/wordpress/xtra/Getting%20Started%203.pdf):
  circular against linear, about 3 dB. Read as a search result's extract only.
- **S3.** ITU-R, [Recommendation P.372-15](https://www.itu.int/dms_pubrec/itu-r/rec/p/R-REC-P.372-15-202109-I!!PDF-E.pdf) (September 2021),
  section 4.1: the 408 MHz sky maps and equation 14. The maps' own values were not read off.
- **S4.** L3Harris, [RF-3081-AT001 antenna](https://www.l3harris.com/sites/default/files/2020-07/cs_tc_datasheet_rf-3081-at001_data_sheet.pdf):
  a folding crossed Yagi, 240 to 380 MHz, 12.0 dBic, 2.95 kg.
- **S5.** CommScope, [LDF4-50A data sheet](https://zh.commscope.com/globalassets/digizuite/115611-p360-ldf4-50a-external.pdf): 2.67 dB a 100 m
  at 150 MHz and 4.75 at 450. Read as a search result's extract only.
- **S6.** L3Harris, [12006-9096-0X vehicular antenna](https://www.l3harris.com/sites/default/files/2020-11/cs-tcom-12006-9096-0x-vehicular-satcom-antenna-spec-sheet.pdf):
  its gain at three heights, for use on the move.
- **S7.** SatNews on SkyTerra 1, [6 December 2010](https://satnews.com/2010/12/06/boeing-skyterra-deployment-delay-satellite/) and
  [14 December 2010](https://satnews.com/2010/12/14/boeing-harris-skyterra-a-delightful-deployment-satellite/): the 22 m reflector that had not
  fully opened, and then did. Read as search results' extracts only.
- **S8.** M2 Antenna Systems, the manuals of the [2MCP22](https://www.manualslib.com/manual/1414366/M2-Antenna-Systems-2mcp22.html) (144 to 148 MHz, 14.39 dBic, 38° wide,
  an 18 ft 7 in boom) and the [436CP42UG](https://www.m2inc.com/content/PDF%20MANUALS/70CMANTS/FGMAN436CP42UG.A.pdf) (430 to 438 MHz, 18.9 dBic, 21° wide, 18 ft 10 in), sold as a
  pair for satellites. Read as search results' extracts only.
- **Unverified**: the aperture formula at 55% (the usual one, no source read); schools' contacts with the International Space Station in about
  ten minutes, as [life on the air](radio-life-on-the-air.md) cites them.

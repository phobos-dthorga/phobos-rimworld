# Depth, being found and being hit: Part F of the strategic submarine (15 Dec 2026)

**Status (24 Dec 2026):** **her machines are in the sums since Framework 0.899.0** (piece `sub-s7.3`, SH24), so slice `sub-s7` is built. Its recording (SF23) is taken once the strategic submarine is at sea with a listening array (the owner, 27 Dec 2026), and nothing waits on it. **Built in Framework 0.729.0:** the depth ladder in data (SF1 to SF3), and finding any vessel by sums as a world
service (SF8, SF11, SF12, SF17), with the layer (SF4), the crew's own-noise estimate (SF14) and the dice gone from on-map spotting and a
hunter's ping (SF9, SF10); SF22 is counted. **Built in Framework 0.731.0:** what a crew is told on a map (SF14's map side), speed by a slider on the map and the world map (SF5's slider), under the ice and loud moments (SF15, SF16, with SF21's ice setting), and the coasters as vessels and one picture of contacts (SF11's coasters, SF13, SF17's coasters; with Signals and Society 0.499.0). **Built in Framework 0.734.0, with her plant** ([its record](strategic-submarine-plant.md), SP13 to SP18): the reserve from real batteries
as a hook a host registers, shedding, rising to charge and rig for quiet (SF5 to SF7), and the vehicle standard's line VS22 (SF24); until
her rooms' host registers, a hull keeps its endurance stat. **Built in Framework 0.833.0, with Submarines 0.20.0:** being hit and
its setting (SF18 to SF21, slice sub-s13; [what it became](#what-is-built)); her loss when the hull fails is the loss slice's
([its record](../boats-and-submarines/strategic-submarine-loss.md)). The measurement (SF23) was answered "once the coasters are vessels" (card `sf-measure`, 16 Dec 2026), which they are since Framework 0.731.0, and then "once your submarine is at sea" (card `sf-measure-when`, 27 Dec 2026). [What is built](#what-is-built) says what each row became. The owner
opened the strategic submarine for building toward feature-complete on 16 Dec 2026 ("I really wish to get my Typhoon-like submarine mod
as feature-complete as soon as possible"). It is Part F (SB38 to SB42) of [the strategic submarine](../boats-and-submarines/strategic-submarine.md) and two of
its slices: **"Depth as a ladder; the reserve from real batteries"** and **"Finding a vessel by sums; one picture of contacts"**. Rows
SF1 to SF24. **The owner answered all seven design cards on 16 Dec 2026** ([the cards](#the-cards)): five as the agent leaned, and two
not: **flooding starts on**, and **speed is a slider**.

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today (the
game's 1.7 build from the decompile in `.local/`, or our own `src/`), **[S]** a source says so ([sources](#sources)), **[I]** the agent's
inference.

**The owner's brief, 15 Dec 2026 [O]:** write Part F's record before any build; the go for the whole boat came on 16 Dec 2026. "Kits built as we go": finding a
vessel as **a game-free world service for any vessel** (ours, other factions' boats, generation 2's deep-diving hull), and **depth as a
ladder in data**, both on the existing submersibles code, the machine model's batteries and the radar's picture of contacts. Every
mechanic works for enemy boats.

## Read this first

- **The game's sea is never deeper than 500 metres** [C: `WorldGenStep_Terrain.ElevationRange` is −500 to 5,000; a tile is sea when
  its `elevation` is 0 or below, `SurfaceTile.WaterCovered`]. Every sea tile saves its depth, and **the world map's Terrain tab
  already shows it to players** as the tile's elevation [C: `WITab_Terrain`]. So depth is honest data on every tile, at no cost.
- **That bites generation 2.** The deep-diving hull's 1,000-metre rung [S: Komsomolets] is deeper than any sea the game makes. Read as
  the game gives it, her gift becomes "she reaches the floor of every sea, and lies beneath every hunter's limit", not "she goes where
  no sea is". **That is the first card** (`sf-sea-depth`); the agent's lean keeps the game's depths, because players can read them on the
  Terrain tab.
- **Half the owner's sea is deeper than 233 metres** [C: counted on 16 Dec 2026 from the owner's save PG2, SF22; table in
  [what is built](#what-is-built)]. The inference before it (most deep sea between 150 and 500 m) was near: a quarter is shallower than
  121 m, a tenth deeper than 422 m. The Typhoon-inspired boat's 400-metre test depth [S] fits the deeper tiles
  only. `query-save.py` should count a real world's sea depths before any figure is fixed (SF22).
- **No dice anywhere** (the shared rule, "honest data, not dice"). The submersibles code rolls today: on-map spotting is
  `Rand.Chance` each look [C: `CompPhobosSubmersible.Watch`], and a hunting boat's ping is a roll [C: `SonarRule.CrewPingsNow`]. Both
  are replaced when this part is built (SF9, SF10), as the rule says for existing dice when next touched.
- **Never a fourth model of "what we know is where"** (SB41). Contacts go into the existing knowledge kit (who knows what, how they
  learned it, until when, how sure) [C: `KnowledgeRule`, `GameComponent_PhobosKnowledge`], and the player sees them on the radar's
  existing plot [C: `RadarContact`, which already has a `Vessel` kind].
- **Two bearings already make a fix** [C: `BearingRule.Cross` in the Radio, for direction finding]. Sonar's bearings use the same rule,
  so the rule moves to the Framework's `Rules/` (SF13); the Radio keeps calling it.
- **The other session's Part G owns signal reach.** VLF and ELF reach are worked out there as metres of seawater (skin depth); this
  record gives each rung its metres so the two compare by number, never by a yes or no per rung. Agreed by message, 15 Dec 2026.
- **Nothing is measured.** The cost figures below are the agent's estimates.

## The four questions, for the part

| | |
| --- | --- |
| **What it lets the player do** | Choose how deep each hour of a patrol is spent, and so what she can do and who can hear her; trade speed and comfort for silence; see why she was found, and have avoided it; hunt the other side's boats by the same sums; plot a bearing from her and one from home into a place |
| **What it stops them doing** | Sending, snorkelling or launching from deep; hiding at periscope depth; going deeper than the hull or the sea allows; staying down on a flat battery without knowing it; making a floating factory into a quiet boat; wiping damage away by closing her |
| **How it changes the way they play** | A patrol becomes a rhythm of going up and down: deep and slow between tasks, up to the masts for a fix, mail and a charge, then down again. The sea itself matters: a storm hides her, a shipping lane hides her, shallow water and calm seas give her away |
| **Who else notices** | Every listener within reach, ours and theirs: boats, coastal posts, patrol aircraft later; the knowledge kit and so each faction's plans ([faction attacks](../world/faction-attacks.md)); the radar plot; the colony's coasters, whose noise is part of the sea; her own crew, who hear a ping and feel a hit; the sick bay; the trim budget when water comes in |

## What there is already

| What | Where | What this part does with it |
| --- | --- | --- |
| Four phases (surfaced, diving, submerged, surfacing); a reserve as one number in hours; forced up when empty; the stay-down order | `DiveRule`, `CompPhobosSubmersible` [C] | The phases become rungs of a ladder (SF1); the reserve becomes the batteries' charge where a hull has batteries (SF5) |
| Spotting on a map: a roll each rare tick, scaled by closeness, movement, light and the hull's `noise` | `CompPhobosSubmersible.Watch` [C] | Replaced by the same sums as the world map, at map scale (SF9) |
| A listening array: range times the best listener's hearing, less on the move; hears a hidden boat by her `noise`; gives an eight-point bearing | `ListeningRule`, `CompPhobosListening` [C] | Becomes one listener of the finding service, its range from the sums instead of a fitted cell figure (SF8) |
| Active sonar: finds anything in the water within range, and is heard twice as far away; a hunting boat pings by a roll | `SonarRule`, `CompPhobosSonar` [C] | Kept; its ping becomes a loud moment in the sums (SF7), and a hunter pings by a rule, not a roll (SF10) |
| Stored charge never flattened by surprise: loads shed in rank order toward a floor | `ChargeReserveRule`, `MachineShedding` [C]; the shared rule | Runs a boat's loads before she is flat (SF6) |
| Vehicles' batteries in ampere-hours, with shedding of their loads | `SystemDefs.cs` [C] | The charge her reserve reads (SF5) |
| The sea at any tile and hour: wind and wave height | `SeaRule.WaveHeight` [C] | The sea's own noise (SF4) and the layer's depth (SF3) |
| Coasters at sea, found when a coast home or a caravan is within a tile | `GameComponent_PhobosSeaTraffic`, `WorldObject_PhobosShip` [C] | Each is a vessel of the service: she is found by the same sums, and her noise is part of the sea (SF4, SF11) |
| The radar's contacts, with a `Vessel` kind, identity, bearing, range, age and an exact place where known | `RadarContact` [C] | The one picture: sonar contacts are drawn there (SF13) |
| The knowledge kit: knower, subject, way of learning, learned, until, how sure | `KnowledgeRule`, `PhobosWayOfLearningDef` [C] | Where every finding is kept (SF12) |
| Each tile's depth, its biome (sea ice among them), its temperature by season | the game's `Tile` [C] | The ladder's floor (SF2), under ice (SF15), the layer (SF3) |

## Part one: depth as a ladder (SB38; the hub's slice "Depth as a ladder; the reserve from real batteries")

**The idea [A]:** a hull is always at one rung of a ladder, or moving between two. A rung is data: its depth in metres, and what can be
done there. Today's yes-or-no dive is a ladder of two rungs, so every boat built so far keeps working unchanged.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SF1 | **The ladder, in data** [A] | A `PhobosDepthLadderDef` lists rungs. Each rung has a key, a label, its **depth in metres**, and what it allows: masts up (send, take a fix, snorkel, be seen by radar), launch, hidden from sight. A hull's comp names its ladder. **The default ladder is two rungs, surfaced (0 m) and under** (its depth the hull's own figure), so the Crawler and the test hull behave as now. Moving between rungs takes the metres between them divided by the hull's **dive rate** in metres a second [A: a new comp field; the old `diveSeconds` and `surfaceSeconds` give it for the old two rungs] | **Lets** each thing she does have a depth it is done at, and a deep-diving hull be one more rung with no new code. **Stops** nothing new for existing boats. **Changes** the dive button into a rung picker: up a rung, down a rung, or straight to one. **Noticed by** every other row here | None |
| SF2 | **The strategic boat's ladder** [A; S for the reasons] | **Surfaced, 0 m.** **Periscope depth, 18 m**: masts up, snorkel (SB24), satellite and HF (SB44). **Launch depth, 50 m**: tubes (SB49). **Deep, 200 m**: her working depth, quiet, below the layer on most tiles. Her **test depth is 400 m** [S: the Typhoon's], the hull's own limit. Generation 2's deep-diving hull adds **Very deep, at her limit** [O for the hull; S: Komsomolets reached 1,020 m] (`sf-sea-depth`). Every figure authored except the test depths; 18 and 50 are near what is commonly said of periscope and launch depth, and no source for either was opened | **Lets** the hub's rhythm exist: the patrol goes up and down. **Stops** a launch from deep and a message sent from deep. **Changes** a patrol into choices of rung. **Noticed by** Part G (its signals compare their reach in metres with the rung's), SB40's finders, SB49's launch | None |
| SF3 | **The sea decides which rungs exist here** [A; C for the data] | A rung can be used only where the floor is deeper than the rung by a **keel clearance** [A: 20 m]. The floor is the tile's depth on the world map; on a colony map, deep-water cells take their tile's depth and chest-deep cells allow only surfaced and periscope depth [A]. A hull's limit is its test depth times the **health of its pressure hull part** [A], so a damaged hull's ladder is shorter. Where the floor is shallower than her limit she may **settle on the bottom**, as the Crawler already may [C] | **Lets** shallow seas be dangerous and deep seas a refuge, from the map the player can read. **Stops** a boat diving deeper than the sea, or deeper than her damaged hull should. **Changes** where she patrols. **Noticed by** the player on the Terrain tab, and by hunters, who know the same floor | None by itself; going past the limit is SF19 |
| SF4 | **The layer** [A; S for the effect] | Sound bends at the bottom of the warm, mixed surface water, so a boat below that **layer** is much harder to hear from above it [S: FAS]. Each sea tile gets a **layer depth** from what the game holds: deeper with a rougher sea and in its cold season, from `SeaRule`'s wave height and the tile's temperature for the day [A: 30 m plus 10 m for each metre of wave height, plus 30 m in winter, capped at 150 m; all authored]. **No layer where the floor is shallower**. A listener on one side of the layer hears a boat on the other side with a fixed loss [A: 15 dB] | **Lets** "below the layer" be a real place to go, and a towed array or a deep hunter a real answer to it. **Stops** a surface ship hearing a deep boat as easily as a shallow one. **Changes** which rung is safest: it moves with the weather and season. **Noticed by** every listener, by its own depth | None |
| SF5 | **The reserve is her real batteries** [A; the hub's SB23] | Where a hull has a battery system of the machine model, the reserve **is its stored charge**, and hours left are charge divided by her draw: her hotel load (what is switched on) plus propulsion, which **rises with the cube of speed** [I: the usual rule for a hull's resistance at these speeds; no source opened]. A hull with no battery system (the Crawler) keeps the `Phobos_DiveEndurance` stat as now. Charging comes from her plant: surfaced, or snorkelling at periscope depth for a plant that burns fuel (SB24); a plant that needs no air charges at any rung. Her window shows the real boats' **indiscretion ratio**: the share of hours spent at periscope depth charging [S] | **Lets** a bigger battery well buy a longer silence, and a slow speed buy a much longer one. **Stops** a boat with no batteries and a burning plant staying down. **Changes** speed into a choice: **a slider** up to her best speed [O, card `sf-speeds`], showing as it moves the noise (SF7) and the draw each speed brings [A]. **Noticed by** the reserve bar, the shedding (SF6), and every listener when she snorkels | None |
| SF6 | **Shedding before flat, for a boat** [A; the shared rule] | Her loads carry ranks, read by `ChargeReserveRule` as on land: **1 comforts** (galley, laundry, sauna, pool heating), **2 work** (benches, the active sonar set), **3 speed above creep**. **Kept to the last**: what blows her ballast and starts her plant. **Never shed while in use**: the air plant and scrubbers with anyone aboard, pumps while she floods. Each shed load says why on its own line, with one message; it comes back once she charges. At the floor she rises to charge: to periscope depth to snorkel if her plant burns fuel, else to the surface. **The stay-down order still overrides** [O, 10 Nov 2026], with its price | **Lets** her never be flattened by surprise. **Stops** the crew losing the means to surface. **Noticed by** the crew's comforts and moods, her window | None: protective |
| SF7 | **Rig for quiet** [A; the hub's SB16] | An order that sheds by **noise** instead of by charge: the same ranked loads, a second rank on each, its **quiet rank**, so the workshop, galley and laundry stop first and the plant is held low. It also holds her to creep speed. Comes off by the same order | **Lets** comfort be traded for not being found, in one press. **Stops** nothing. **Noticed by** the sums (SF8): her source level falls; and by the crew, who eat cold food | None |

### Which rung allows what, for the strategic boat [A]

| Rung | Depth | Masts, snorkel, send, fix | Launch | Seen from the air and by radar | Notes |
| --- | --- | --- | --- | --- | --- |
| Surfaced | 0 m | Yes | No | Yes: radar, recon satellites, eyes | Ashore by boat; loud in a sea |
| Periscope depth | 18 m | Yes, each minute of mast counted (SB44) | No | Masts only: a small radar target | Charging here is the indiscretion |
| Launch depth | 50 m | No | Yes (SB49) | No | Above the layer on most tiles |
| Deep | 200 m | No | No | No | Below the layer on most tiles; VLF only by a trailed wire or buoy, and ELF by its reach in metres, both Part G's |
| Very deep (generation 2 only) | the hull's limit | No | No | No | Beyond the ELF bell's reach if Part G's figure says so (SB73) |

## Part two: finding a vessel by sums (SB40, SB41; the hub's slice "Finding a vessel by sums; one picture of contacts")

**The idea [A]:** a world service of the Framework, game-free in its sums, that once a game hour asks of each **listener** whether it
hears each **vessel** within its reach. It is the **sonar equation** in decibels, in its passive form: DOSITS gives the active form
(an echo, so twice the loss and the target's strength) and says passive sonar uses a slightly different version [S]; the form below
drops the echo and adds the listener's array gain [I]:

> **signal excess = source level − transmission loss − (noise − array gain) − detection threshold**

A vessel is heard while the excess is above 0 [S: DOSITS's rule for deciding a target is there]. Nothing is rolled: the same sea, the same boat and the same listener give the same
answer, and the player can see every term.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SF8 | **The sums, game-free** [A; S for the form] | A `FindingRule` in the Framework's `Rules/`, with tests. **Source level**: the vessel's noise at her speed and rung, the loudest of her sources added as powers, not as numbers [S: decibels add so]. **Transmission loss**: spreading like a sphere out to the water's depth, then like a cylinder beyond [S: DOSITS, 20 log r then 10 log r]; the layer's loss where listener and vessel are on opposite sides (SF4); absorption ignored at these low frequencies [A]. **Noise**: the sea's own (SF11) plus the listener's own at its speed. **Array gain**: the listener's set. **Detection threshold**: the set and the person at it: the best listener's hearing [C: as `ListeningRule` reads it now] and their skill [A: a figure per skill level]. Distances in metres, at **30 km a world tile**, the radar's own figure [C: `radarMetresPerWorldTile`], so sonar and radar draw on one plot at one scale | **Lets** the player see why she was found: "heard at 40 km: you were at standard speed above the layer in a calm sea". **Stops** hiding while doing everything. **Noticed by** every hunter and every listener of ours | None: honest data |
| SF9 | **On a map, the same sums** [A; replaces the dice] | On a colony or encounter map the old roll each rare tick [C] becomes the same sums at the map's scale for sound, and a **seen** sum for sight: eyes find a hull at periscope depth or shallower, by closeness, light and her wake, as an exposure that builds each look and fades when she is quiet [A], never a chance. Someone who sees her go down still follows her under (as now [C]) | **Lets** a player learn the rule from one fight. **Stops** a lucky roll finding a still boat. **Noticed by** the watchers on the map | None |
| SF10 | **A hunter pings by a rule** [A; replaces the dice] | A boat not the player's pings when it **holds a bearing it cannot turn into a place** for a set number of looks, and something hostile is within its set's reach [A: three looks]. The ping is then a loud moment in the sums (SF16), so it is heard much further away than it finds, as now [C: `SonarRule.HeardWithin`] | **Lets** the player read a hunter's pings as its doubt. **Stops** pings at random. **Noticed by** the player's boats, who hear it with or without a set (as now) | None |
| SF11 | **The sea's own noise, from what the world holds** [A; S for what makes it] | **Wind and waves**: the noise rises with the wind and the sea [S: DOSITS, citing Wenz, 1962], read from `SeaRule`'s wave height for that tile and hour [C]. **Shipping**: distant ships make most of the background noise in many places [S: DOSITS], so each of the world's vessels within a few tiles adds its own, and a busy lane is a place to hide [A]. **Rain**: louder in heavy rain [S], where the game knows the tile's weather (a map's, or the backbone's rain [C]; elsewhere left out, the rule's own exception). **Under ice**: the ice cracking [S] (SF15). Each figure in dB is authored, not read from a published curve | **Lets** a storm, a shipping lane or the ice hide a boat, as they did. **Stops** nothing. **Changes** when to cross a strait: at night in a gale, behind a coaster. **Noticed by** every listener; the coasters, who never know they were a screen | None |
| SF12 | **Being heard is knowledge** [A; C for the kit] | A hearing is written to the knowledge kit: the **knower** is the listener's faction, the **subject** the vessel (a thing on a map, or a world object at sea), the **way** a new way of learning, "Heard at sea" [A], with its own lasting hours; its **detail** holds the bearing, its error, the range if a ping or a fix gave one, and the hour. A vessel is **held** while she keeps being heard; once she is not, the fact lasts its hours, then goes [A: 6 hours]. Each faction acts only on its own facts. Other ways feed the same kit: radar (a mast, a surfaced hull, as a `Vessel` contact already [C]), a recon picture, direction finding on a transmission (SB44) | **Lets** "the other side knows where we were three hours ago" be true, and visible to code that plans attacks ([faction attacks](../world/faction-attacks.md)). **Stops** a faction knowing what it never heard. **Noticed by** the plans of every faction, and SB52 | None |
| SF13 | **One picture of contacts** [A; C for the plot] | What sonar hears is drawn on **the radar's existing plot** as a contact of kind `Vessel`, with a new flag for **bearing only** [A]: a line from the listener, its width the bearing's error. **Two bearings crossing at 30 degrees or more make a place**, by direction finding's rule [C: `BearingRule.Cross`], moved to the Framework's `Rules/` so the Framework's service can call it, and the Radio keeps calling it there. The Framework holds the contacts; Signals and Society registers to draw them, as `SkySight.Register` already works [C]; without Signals and Society a boat's own window shows its own bearings, as the listening array's messages do now | **Lets** a bearing from her and a bearing from home make a place (the hub's words). **Stops** a fourth model. **Changes** what a listening post is worth: it is the other end of a fix. **Noticed by** the radar console, her window (SB8), the world-map marks | None |
| SF14 | **The crew knows only what a crew could know** [O, 10 Nov 2026: never show the player what their own crew could not know; the form A] | A silent listener that hears her gives her crew no sign. What the crew does know: **a ping** (heard, with its bearing), **a hunter's own noise** (by the same sums, the other way), **a weapon in the water**, and **their own noise**: her window shows "a typical array would hear us within about N km" from her own source level and the sea now [A: boats monitor their own noise; no source opened]. The old message "has been spotted", sent to a boat's own side whenever she is spotted [C], stays only for what the crew could see: someone watching as she dived, a hit, a ping (`sf-crew-knows`) | **Lets** being hunted feel like it: an estimate, a ping, silence. **Stops** the player knowing for certain they were found. **Noticed by** the player, by inference | None |
| SF15 | **Under the ice** [A; S; the hub's SB39] | On a tile whose biome is **sea ice** [C: `BiomeDefOf.SeaIce`], nothing in the air finds her: no radar, satellite or eyes. The sea's noise is the **ice cracking** [S], loud and changing with the cold [A: louder as the tile cools through the day]. She cannot raise a mast or launch until she comes up through it. The ice's **thickness** comes from the tile's temperature over the season [A: Stefan's law, thickness growing with the square root of the cold summed over the days; the law is a standard one and no source was opened]; her sail breaks ice up to her **ice-breaking figure** [A; S for the reinforced sail, FAS; the often-quoted 2.5 metres for the Typhoon is unverified]. Coming up takes time and is a loud moment | **Lets** the safest patrol there is. **Stops** a quick answer from under ice. **Changes** a strike into a search for thin ice. **Noticed by** hunters, who must come under too; the crew, if no thin ice is near | Moderate: a boat in trouble under ice cannot simply surface. Its own setting, on (SF21) |
| SF16 | **Loud moments** [A] | Some things are loud for a moment, not an hour: **a launch** (the loudest; also seen on radar [C]), **a ping**, **breaking ice**, **blowing ballast**, **a torpedo** later, **a transmission** (heard by radio, not sonar: direction finding's [C]). Each adds a short spike to her source level in the next look, and tells the listener what it heard [A] | **Lets** "she must be gone from where she fired" (SB49) follow from the sums. **Noticed by** every listener in reach, the knowledge kit | None |
| SF17 | **Any vessel, through two small interfaces** [A] | **A vessel** says where it is (a cell, or a world position), its rung's metres, its speed, its source level now, masts up or not, and whose it is. **A listener** says where it is, its depth, its array gain, its threshold, its own noise and whose it is. Hosts: a submersible or any sea vehicle on a map; our caravans at sea; the coasters [C: `WorldObject_PhobosShip`]; a closed boat's ledger (SB7), which is how **other factions' boats** are held; generation 2's hulls, which differ only in data; later, a coastal listening post, a seabed array, a buoy from a patrol aircraft (generation 3). **Nothing in the service names a submarine**: a surface ship is a vessel at rung 0 | **Lets** every boat, ours and theirs, be found and find by the one rule. **Stops** a second finding model for ships. **Changes** the coasters' "found within a tile" into the same sums [C: their current rule] | None |

### Worked example (the sums with authored figures, to show the size of things) [A]

A boat with a source level of 140 dB, heard by an array with 15 dB of gain and a 10 dB threshold, in a moderate sea of 70 dB, can
lose 75 dB on the way. In water 200 metres deep that is 46 dB of spreading to 200 m, then 29 dB more as a cylinder: **about 160 km,
some five tiles**. The same boat rigged for quiet at 115 dB can lose only 50 dB: **about half a kilometre**. Below the layer from a
surface listener, 15 dB more is lost, and she is not heard at all. **Every figure here is authored for the example**; no published
source level of any real boat was opened, and none is to be quoted.

## Part three: being hit (SB42)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SF18 | **Hull parts map to compartments** [A] | Each compartment of her plan (a Def of rooms that close) names the hull parts outside it, by Vehicle Framework's component keys. A hit on a part outside lands, **closed**, on the things the ledger lists in that compartment [the ledger: [rooms that close](rooms-that-close.md)]; **open**, on the real things there at once (SB74). Only explosions reach a hull that is under, at half strength [C: as now] | **Lets** a fight at sea leave marks the crew lives with. **Stops** closing her wiping damage away. **Noticed by** the sick bay, the repair crews, her window's cutaway | With SB63 |
| SF19 | **Flooding, deeper is worse** [A; I for the law] | A hit that breaks the pressure hull lets water in at a rate that grows with the **square root of her depth** [I: flow through a hole grows with the square root of the pressure; standard physics, no source opened]. Water is heavy: it goes onto her **trim budget** (SB15), and past it she cannot hold her rung and sinks unless she blows ballast (a loud moment, SF16). Below her damaged limit (SF3) the hull fails | **Lets** depth be a defence that turns into a danger once hit. **Stops** a holed boat staying deep. **Changes** the first order after a hit: up. **Noticed by** the trim figure, the crew | **High**: the boat and those aboard. Its own setting, **on** by the owner's answer (SF21, `sf-flood-risk`) |
| SF20 | **Watertight doors** [A] | A compartment can be **shut off**. The order first calls everyone out and waits [A]; **"shut now"** shuts it with anyone still inside, with a warning, as an extreme decision [O, 10 Nov 2026: extreme decisions have their full price]. A shut compartment floods by itself and stops adding to her trim beyond its own volume | **Lets** a crew save their boat at a cost. **Stops** one hole sinking her. **Changes** who is sent where in a fight. **Noticed by** moods (a shipmate left behind), the log | Part of SF19's setting |

**Komsomolets is the lesson for the chain** [S]: a fire in her after compartments in 1989; she surfaced and stayed afloat about five
hours before sinking; 42 of 69 died. A hit or a fire need not sink a boat at once, and the hours between are where the player's
choices live. That matches [a sinking of our own](../boats-and-submarines/working-boats.md#part-four-a-sinking-of-our-own-wb40-to-wb44), which the chain reuses.

## Settings with their risk

Grades are the agent's proposals until the owner confirms them (the shared rule on riskier behaviours). Both settings are built: the
ice's in Framework 0.731.0, flooding's in Framework 0.833.0 (vehicles.hullsFlood, saved as PhobosVehicleSystems_HullsFlood, asked in the
setup wizard's "How dangerous should a hit or burning vehicle be?", whose Lighter answer turns it off).

| # | Setting (as the settings window would say) | What can be lost, and how it is seen coming | Grade [A] | Starts |
| --- | --- | --- | --- | --- |
| SF21 | "Boats can be trapped under ice" | Air and charge while no thin ice is in reach; warned by the window's ice figure and the reserve | Moderate | On |
| SF21 | "Hulls can flood and be lost below their depth" | The boat and those aboard, at once if past the limit; warned by the hull's health and the trim figure | High | **On** [O, card `sf-flood-risk`: "On by default, but the player can disable if they so choose, especially within the setup wizard"]. So it is asked in [the setup wizard](welcome-kit.md#a-setup-wizard-on-first-load-9-nov-2026-designed-28-nov-2026) too, where a mod brings submarines, as the computers kit's heat setting is |
| | Finding by sums, the ladder, shedding | Nothing of themselves: they decide who knows, not what is lost | None | No switch |

## Other factions' boats, by the vehicle rule

The rule (10 and 11 Nov 2026): what each mechanic does on a vessel in a raid on us, at a base we attack, and on one we capture; it works
for any faction, costs little with several, and never shows the player what their crew could not know.

| Mechanic | In a raid on us, or hunting at sea | At a base we attack | Captured |
| --- | --- | --- | --- |
| The ladder (SF1 to SF3) | Hers, from her Def: the same rungs and limits. Which rung she chooses is her own decision-making, not designed (SB58) | At her berth, surfaced | Ours, with her damage |
| The reserve and shedding (SF5, SF6) | Sums on her ledger: she too must come up to charge, and is heard snorkelling | Charging at her berth | As found, perhaps low |
| Being found (SF8 to SF12) | **The same sums both ways**: the player's listeners hear her; her listeners hear ours. Only the player's facts are drawn | Seen at her berth by recon and radar | Her knowledge is not ours: the kit's facts stay with her faction |
| Rig for quiet (SF7) | Hers when hunted, by her own decision-making | No | Ours |
| Under ice (SF15) | Hers too: a faction that holds sea ice can hide there | No | |
| Being hit (SF18 to SF20) | Her ledger takes it; she may flood and sink by the same chain | Wrecked at her berth, if hit there | Repairs needed |
| Cost with several about | One sum for each listener in reach, each hour: a few dozen a boat | Nothing while at her berth | A second boat of ours |

## Cost to run

**Nothing here is measured** [A: estimates].

| Work | How often |
| --- | --- |
| The finding service | **Once a game hour**: for each vessel at sea, each listener whose **greatest possible reach** covers her (worked out once from its best case, so most pairs are never summed). A few logarithms each. With the region's eight coasters [C: `SeaTraffic.Most`], a boat of ours and a few hunters: under a hundred sums an hour |
| Nobody at sea | **Nothing at all**: no vessel registered, no look |
| On a map (SF9) | As today: once a rare tick for each submerged hull, against its watchers; the line of sight only for one who would have found it [C: as now] |
| The ladder | Nothing between moves; a move is a timer |
| The reserve and shedding | Once a rare tick for each hull with a battery, as vehicles' shedding is now |
| The plot | Drawn only while someone looks, as the radar's carried pictures are [C] |
| Knowledge facts | One fact per listener's faction per vessel, replaced each hour while she is held; the kit caps each knower [C: `capPerKnower`] |

## Saves and removal

- **Safe to add.** The default ladder of two rungs is today's behaviour; no existing hull changes until its Def names a ladder.
- **New saved keys** on the comp [A]: `PhobosDiveRung` (the rung, or the two rungs it moves between) and the move's start. On loading a
  save without them, the rung comes from the old phase (`PhobosDivePhase`): surfaced is rung 0, submerged the last rung. The old keys stay
  read and written for the two-rung ladder, so going back a version keeps working [A].
- **Facts are the knowledge kit's**, saved there under its own keys [C]; a removed way of learning drops its facts.
- **Contacts on the plot are derived, never saved.**
- **Removing the ladder's Def**: a hull whose ladder is gone falls back to the two-rung default, surfaced if it was on a rung the
  default lacks [A], with one log line.
- **Removing D'thorga Submarines**: the service stays in the Framework and simply has fewer vessels.

## The order of building

Each slice gives players something by itself, and both kits are built first on what exists: the Crawler, the coasters and the colony's
own listeners [A].

```mermaid
flowchart TD
    L1["1. The ladder in data, the two-rung default, the Crawler unchanged (SF1, SF3)"]
    L2["2. The reserve from batteries, shedding, rig for quiet (SF5 to SF7)"]
    F1["3. FindingRule with tests, and the service on the world map, the coasters as first vessels (SF8, SF11, SF12, SF17)"]
    F2["4. The plot: bearings, fixes, BearingRule moved (SF13, SF14)"]
    F3["5. On a map: the sums replace the dice (SF9, SF10)"]
    I1["6. Under ice, loud moments, the layer (SF4, SF15, SF16)"]
    H1["7. Being hit: compartments, flooding, doors (SF18 to SF20), after rooms that close have a boat host"]
    L1 --> L2
    L1 --> F1 --> F2 --> F3
    F1 --> I1
    L2 --> H1
    I1 --> H1
```

**The ladder goes first** [O, card `sf-first`, the agent's lean]: it is small, changes nothing for existing boats, and the finding sums
need a rung's metres for the layer. It still waits for the owner's go.

## Generations ahead

| Generation | What this part gives it |
| --- | --- |
| **2. The deep-diving hull** [O] | One more rung and a stronger hull limit, in data. Under ice and below the layer she is the quietest thing in the sea. Her worth depends on `sf-sea-depth` |
| **2. Hunters and an attack boat** | Listeners and vessels in the same service; a towed array is a listener whose depth differs from its boat's |
| **3. The sea as a theatre** | A seabed array and a patrol aircraft's buoys are listeners of the same service, placed on the world map [S: SOSUS, sonobuoys]; convergence zones need water far deeper than the game's sea, so they stay out unless `sf-sea-depth` deepens it [S: FAS] |
| **5. Other games** | `FindingRule` needs only positions in metres, depths, decibel figures and a sea's noise; a game's adapter supplies them. The ladder is data in any game with depth |

**For another game** (the shared rule on building for every game): `FindingRule`, the ladder's arithmetic and `BearingRule` are
game-free; a game needs a list of vessels and listeners and a sea's noise for a place and hour. What is RimWorld's own: reading
tile depths, sea ice and weather, and the knowledge kit's adapter.

## What is built

| Slice | Version | Rows | What it is, and what differs from the design |
| --- | --- | --- | --- |
| 1. The ladder | Framework 0.729.0 | SF1, SF2, SF3 | `DepthLadderRule` (game-free, tested) and `PhobosDepthLadderDef` in the Framework's core; `SeaFloor.AtTile` reads a tile's depth from its elevation, and for a tile of land (a coast) the deepest sea beside it (`DepthLadderRule.CoastFloor`, since the owner's answer to `sub-inland-floor`, Framework 0.736.0; it was the shallowest), else 30 m for a lake [A]. `CompPhobosSubmersible` reads the ladder: a Depth button for a hull of more than two rungs, a dive rate in metres a second, a test depth times the pressure hull's health, and a hull that rises by itself when the floor or its damage no longer allow its rung. **Differs:** chest-deep water allows the first `chestDeepRungs` rungs (2: the surface and the first under), since the game holds no depth for it [A]; a move broken off part way starts again from its deeper rung going up and its shallower going down, so it never arrives early [A]. `Phobos_DepthLadder_Patrol` is SF2's ladder; no hull names it yet (the strategic hull will, with a test depth of 400 m). **The inland rule (the fault-read of 16 Dec 2026, C8; the owner's answer to `sub-inland-floor`, 16 Dec 2026: "A coast map takes its deepest neighbouring sea"):** a coast map's floor is the deepest sea tile beside it, as the sea off that coast reaches that deep somewhere [owner choice]; a map with no sea beside it keeps 30 m [A], so a hull whose first rung under needs more water than that (the patrol ladder's first rung with its keel clearance needs 38 m) still cannot dive on an inland map, which has no sea to dive in. Off a coast whose deepest neighbouring sea is shallower than 38 m she stays on the surface, honestly |
| 2. Finding by sums | Framework 0.729.0 | SF4, SF8, SF11, SF12, SF17 | `FindingRule` (game-free, tested; its authored figures in `FindingFigures`) and the world service `SeaFinding`, run once a game hour by `GameComponent_PhobosSeaFinding`. Hosts add vessels, listeners and hearers; the first host (`SeaFindingHosts`, in the vehicles part) gives every vehicle caravan on a sea tile, of any faction, as a vessel (a submersible by its depth and `sourceLevelDb`, 130 dB [A]; any other boat at 150 dB [A]), and every vehicle with a listening array and someone awake as a listener (`arrayGainDb` 15, `thresholdDb` 14 [A], its own noise 40 dB below its source level [A]). The sea's noise is its waves (`TileSea`), the ice cracking on sea ice, and every vessel within 6 tiles [A]. A hearing is a fact "heard at sea" (`PhobosFramework_WayHeardAtSea`, six hours), its detail the bearing and the excess. **Differs:** distances on one tile are half a tile, 15 km [A]; the listener's skill is not read yet (0), since no skill is a sonar operator's; rain is left out on the world map, by the rule's own exception; the coasters are not vessels yet (`sf-radio-rows`) |
| 2. The crew's own noise | Framework 0.729.0 | SF14 (world map) | A submarine's caravan line reads "a typical listening array would hear it within about N km now" (15 dB, 10 dB [A]); a crew that hears a vessel is told its direction only; a side that hears ours tells the player nothing |
| 2. No dice | Framework 0.729.0 | SF9, SF10 | On a map, spotting is an exposure: each look, each watcher who can see the hull adds `exposurePerLook` (0.1 right above it [A]) times closeness, sight and movement, a look with none fades it by `exposureFade` (a quarter [A]), and 1 spots it. A hull with a ladder is seen only to `seenToMetres` (20 m [A]); one without, at any depth, as before. Another side's hunter pings after `crewPingLooks` (6 [A]) looks in a row with something hostile within reach. **Differs:** SF10's "a bearing it cannot turn into a place" is read as "something hostile within reach", since a hunter on a map has no bearings to hold yet; SF9's sums for sound on a map wait with the plot |
| 3. What a crew is told on a map | Framework 0.731.0 | SF14 (maps) | The owner's answer to `sf-map-told`: a hull's crew is told "has been spotted" only for a way a crew could know (`FindingRule.CrewKnows`): seen going down, hit, found by another's ping, or given away by its own. Eyes that build an exposure and a silent listener follow it without a word, and the inspect line's "being followed" and the full shadow on the water come only once the crew knows. Another side's hull the player's people follow still shows as followed |
| 3. Speed by a slider | Framework 0.731.0 | SF5 (its slider) | The owner's answers to `sf-speeds` and `sf-speed-hold`: a hull with a depth ladder has a Speed button opening the game's own slider, from `slowestSpeedShare` (10% [A], the sums' creep speed) to its best, showing a typical array's hearing range at each speed where it is. The order is saved and read by the sums' source level and by the drivetrain's existing speed caps on a map (`SpeedCapPatch`) and the world map (`CaravanSpeedCapPatch`), so no new patch was needed. **Differs:** the draw each speed brings waits with the batteries (with her plant); the Crawler and the test hull, with no ladder, keep their one speed |
| 3. Under the ice; loud moments | Framework 0.731.0 | SF15, SF16, SF21 (ice) | The owner's answer to `sf-ice-and-moments`, for any submersible on the world map: `SeaFinding.IceThicknessAt` sums each day's mean temperature by the season back to the last thaw (`FindingRule.FreezingDegreeDays`, at most `iceLongestDays`, 360 [A]) and applies Stefan's law (`iceMetresPerRootDegreeDay`, 0.034 [A]), kept for the day per tile. Under it, the surface and any rung with masts or launch are refused unless the hull's `iceBreakingMetres` (0 [A] for every hull of ours today) breaks it; a boat forced up stays down instead, breathing stale air once its reserve is gone, as the stay-down order does, and is lost with all hands if its crew is. Its caravan line shows the ice overhead. Coming up through ice, blowing the tanks when forced up, and a ping are loud moments (`MakeLoud`: 160, 155 and 170 dB [A], a launch 180 dB, for the next hour of the sums). The setting **"Boats can be trapped under ice"** (on, Moderate) turns the trap off. **Differs:** nothing in the air finds a boat on the world map at all yet, so SF15's "no radar, satellite or eyes" holds by itself; on a map, ice is the map's own terrain and is left to it; a launch is a loud moment with no caller until the strategic hull's tubes (Part H). **Into the pack (the fault-read of 16 Dec 2026, C1):** Vehicle Framework's sea vehicles find every biome but Ocean and Lake impassable, and allow sea ice only on a tile beside the ocean [C: `WorldVehiclePathGrid.CalculatedMovementDifficultyAt`, `CoastalTravel`], so a boat could only ever be trapped under the first row of ice. A diving hull now carries a sea-ice cost in its `customBiomeCosts` (the measuring hull: 2, twice open sea's [A]). **Vehicle Framework plans a route by the Def and does not know whether the boat is dived**: a surfaced boat may be routed across the pack too. **On the surface (the owner's answer to `sub-surfaced-over-ice`, 16 Dec 2026: "Refuse to sail onto thick ice surfaced"; Framework 0.736.0):** a caravan with a boat that is not under (on the surface, or on its way up) stops at the edge of a sea-ice tile whose ice is thicker than that boat's `iceBreakingMetres`, and the player is told why, once for the step refused; dived and ordered on, it passes beneath (`SubmersibleStopsAtIce`, a postfix on Vehicle Framework's `VehicleCaravan_PathFollower.SetupMoveIntoNextTile`, the step start way-finding already reads; one look at the next tile's biome a step, nothing per tick). The setting "Boats can be trapped under ice" off lets it sail on, as it turns the trap off. Any faction's caravan stops; only the player's is told [agent default]. **Differs:** the route is still planned across the ice, so the caravan stops at the first thick tile rather than being routed round it [agent default: a route round would mean patching Vehicle Framework's path costs per caravan, every search] |
| 3. The coasters; one picture of contacts | Framework 0.731.0, Signals and Society 0.499.0 | SF11 (coasters), SF13, SF17 (coasters) | The owner's answers to `sf-coasters` and `sf-radio-rows`. `SeaFindingShips` gives every ship of the living sea out at sea as a vessel at 150 dB [A: at her best speed while out]. Each hearing keeps a bearing for its side for the hearing's six hours (`SeaFinding.Bearings`, in memory), its error `BearingError` at no skill (12 degrees [A]); a new bearing crossing a held one on the same vessel from another tile at 30 degrees or more (direction finding's figure) is a fix (`SeaFinding.Fixes`; the fact "fixed at sea"), told once for the player's. `BearingRule` moved to the Framework's rules, and the Radio calls it there. In Signals and Society the radar scope's sky scale draws the player's bearings as wedges and fixes as diamonds, only while open; a coaster the player's side heard is found (`FoundSonar`), and "seen within a tile" became `SeaFinding.Sees`, a lookout's 10 m or a deck's 2 m and her 15 m mast [A] over the horizon (3.57 km a root metre [S: the usual rule]), so about the same tile. **Differs:** bearings are true, so a fix lands on the vessel's tile when the newer was taken [A]; a fix's place is her tile, not the lines' crossing, since the world map holds no finer place; nothing is saved, so a load starts the bearings again, as direction finding's; a distress call's "seen" keeps its tile rule (`seaTrafficSeenTiles`), being no finding of a vessel |
| 4. The reserve, shedding, rig for quiet | Framework 0.734.0 | SF5, SF6, SF7, SF24 | The owner's answer to `sf-batteries-host`, "with her plant" ([her plant's record](strategic-submarine-plant.md), SP13 to SP18). `DiveReserves.Register` lets a host read a hull's real batteries; with a reading the hull's capacity and reserve are hours of charge. `BoatReserveRule` (game-free, tested): propulsion by the cube of speed, ranks shed by `ChargeReserveRule` with a tenth kept back, speed capped at creep when rank 3 is out or rigged for quiet, rising to charge at the floor unless told to stay down, and the indiscretion ratio. **Rig for quiet** is a saved order on any hull with a ladder: creep speed, the sums' quieter source level, and every host told; on a map `QuietOrders` switches off machines of ours with a `quietRank`. VS22 in the vehicle standard. **Differs:** no host registers yet, since her rooms wait for her deck |
| fx-s3. The feather is what watchers see | Framework 0.807.0 | SF9 (her wake) | The owner's card `fx-feather-seen` on [more effects](more-effects.md#what-fx-s3-became) (FX21, FX23): for a hull with a ladder, the "movement" in the sight sum is her masts' feather, counted only while her masts are up and she moves (`WakeRule.SeenFactor`), so a hull moving between periscope and launch depth, masts down, is seen as if still. Snorkelling (charging under with masts up, by a plant that burns air: `DiveReserveReading.BurnsAir`) multiplies a look by `snorkelSpotFactor` (2 [A]). A hull without a ladder is seen as before. The feather and the haze are drawn too. **Differs:** snorkelling shows only once a host reads her batteries, which none does yet |
| 2. Her machines in the sums | Framework 0.899.0, Submarines 0.27.0 | SF7, SF8, SH24 | A hull's rooms add the noise of the machines running in them to her source level, as power, less what her hull keeps in ([as built](strategic-submarine-hull.md#as-built-her-quiet-24-dec-2026)). Neither speed, rigging for quiet nor the bottom takes anything off it. Her own array hears it too, 40 dB down. **Rig for quiet reaches her rooms**: nothing had been registered with `DiveReserves.RegisterQuiet`, so her rooms' machines ran on. Her plant is held by the order since the next row |
| 2. Rig for quiet stops her plant | Framework 0.906.0 | SF7, SH24 | The owner's answer to `sub-quiet-plant`: her generators, presses and other loud machines stop with the order, unless her charge is low ([as built](strategic-submarine-hull.md#as-built-rig-for-quiet-stops-her-plant-27-dec-2026)). `QuietPlantRule` is game-free and tested |
| 5. Being hit | Framework 0.833.0, Submarines 0.20.0 | SF18, SF19, SF20, SF21 (flooding), SB42 | `HullHitRule` (game-free, tested) and `HullHits` with `CompPhobosHullHits`, which her two boats take by a patch (`BeingHit.xml`). A prefix and postfix on Vehicle Framework's `ApplyDamage` read each part's health before and after a hit, so it works whichever weapon framework applied it. **Where it lands** [A]: the hit cell (from her middle, bow toward +z) is stretched onto each plan of hers; the compartment answering to the part that lost health, nearest the cell, takes it. Half the health the part lost (`InsideShare`) is shared among the things within 1.5 cells inside (`ReachCells`): real things with the hit's own damage on an open deck; on a closed deck, the ledger's things, as blunt damage (it starts no fire on a thing off every map), a destroyed thing leaving the ledger and a body taking its owner's place. **Holes and water** [A for the figures, I for the law]: only a hit on her pressure hull holes, 5 cm² for each point of health lost, to at most a square metre; water comes in by Torricelli (0.6 of the hole, at the speed of the sea's pressure at her rung's depth), none on the surface. Every compartment whose doors are open is one pool, filled by volume (floor cells times a 2.5 m deck), and her pumps (0.07 m³ a second, about 250 m³ an hour, working at any depth: a pump's lift lessening with depth is not counted) work on that pool. A hole closes in step with the hull part's mending. **The blow**: with more water than her lift less the census's mass, or deeper than her damaged limit (SF3), she surfaces with `Surface(blown)`, the loud moment of SF16; when she cannot (lost, or held under ice), one letter says so. **Differs from the design:** the water is not yet in her census, so it moves no trim or list and the dive refusal does not see it (the blow at the next look stands in); `HullRooms.cs` was held by her plant's lane, and adding it is a small follow-up. A hull deeper than its limit was not crushed until [the loss slice](../boats-and-submarines/strategic-submarine-loss.md#as-built-sub-ls-s1-23-dec-2026) (Framework 0.880.0), past one and a half times that limit. **Doors** (SF20): one button, a menu of her compartments; "shut off" calls everyone out (on an open deck each walks to the nearest floor outside, on a closed one each is set there, as a closed room does not tick) and shuts once nobody is inside; "shut now" asks, then shuts with them in, and a letter names them. On an open deck a shut compartment's doors are forbidden. A shut compartment full of water drowns those inside [O, 10 Nov 2026: extreme decisions have their full price]; everyone still aboard who knew them (a direct tie, any opinion of them, or the same faction) gains the mood "left (name) behind", one line for each drowned [O, 20 Dec 2026, card hh-shut-in-drown: "they drown, and the crew mourn them"; Framework 0.839.0; the figures, -6 for ten days, five at most, are A]. **The blow stays her crew's own** [O, 20 Dec 2026, card hh-blow-by-herself: "her crew blows by themselves", as built]. Rows 2911 to 2913 and 2921 |

**SF22, the owner's sea by depth** [C: PG2, 16 Dec 2026, counted through the kit's own reader of the save index, read-only]: 218,379
sea tiles of 590,492.

| Floor | Tiles | Share | What the patrol ladder may hold there (20 m under the keel) |
| --- | --- | --- | --- |
| Under 38 m | 16,296 | 7.5% | The surface only |
| 38 to 70 m | 13,844 | 6.3% | Periscope depth |
| 70 to 220 m | 72,281 | 33.1% | Launch depth |
| 220 to 300 m | 40,033 | 18.3% | Deep (200 m) |
| 300 to 420 m | 53,258 | 24.4% | Deep |
| 420 to 500 m | 22,667 | 10.4% | Deep, and the floor is beyond a 400 m test depth: she cannot settle there |

So the deep rung is open on about half the sea, and a hull's 400 m limit matters only on the deepest tenth. **No figure of the ladder
changes for it** [A]: 200 m stays the working depth.

## The cards for what waits

Rows not built are each a card in `config/decisions.json` (16 Dec 2026), with every option kept here as offered.

| Card | Rows | Question | Options | The agent's lean |
| --- | --- | --- | --- | --- |
| `sf-measure` | SF23 | Measure the finding service's hour on your world with a recording (asked first, after a save)? | Once the coasters are vessels; now; not needed (under a hundred sums an hour) | **Once the coasters are vessels**: until then there are almost no vessels to sum. **The owner's answer, 16 Dec 2026: the same**; the coasters are vessels since Framework 0.731.0, so the recording is asked now |
| `sf-measure-when` (24 Dec 2026) | SF23 | When should the finding recording be taken? | Once she sails with a listening array; as soon as a coaster and a listener are at sea; drop it | **Once she sails**: in the newest save (PG9) no ship, boat or listener is at sea, so the hourly look ends at its first check and a recording would measure nothing. **The owner's answer, 27 Dec 2026: the same.** A session asks first, after a save; nothing waits on it |
| `sub-quiet-plant` (24 Dec 2026) | SF7, SH24 | Should rigging for quiet also stop her generators and presses? | Yes, unless her charge is low; yes, always; no | **Yes, unless her charge is low**: they are the loudest things aboard, only computers stop today, and SF7 says her plant is held low; a flat battery must not follow from it. **The owner's answer, 27 Dec 2026: the same**: slice `sub-s14`, built in Framework 0.906.0 |


## The cards

**All seven were answered by the owner on the Decisions page, 16 Dec 2026**, and removed from `config/decisions.json`. Every option
offered is kept here.

| Card | Options | The agent's lean | The owner chose [O] |
| --- | --- | --- | --- |
| **`sf-sea-depth`**: the game's sea is at most 500 m deep | Use the game's depths as the Terrain tab shows them; scale them to real oceans (×8, so 4,000 m at most); depth from distance to the coast instead | **The game's depths**: players can already read them, and any rescale would contradict the tab | **"The game's depths, as the Terrain tab shows them"** |
| **`sf-first`**: which kit first | The ladder and the batteries; finding by sums; both together | **The ladder** | **"The depth ladder and batteries first"** |
| **`sf-finding-detail`**: how much of the sonar equation | Decibels with sea, shipping, layer and ice; decibels with the sea only; a simple noise-times-closeness meter | **Decibels in full**: each term is a choice a player can make | **"Decibels in full: sea, shipping, rain, ice and the layer"** |
| **`sf-crew-knows`**: what the player is told of being found | Only what a crew could know, plus an estimate of their own noise; tell the player whenever she is found | **Only what a crew could know** | **"Only what a crew could know, plus their own noise"** |
| **`sf-flood-risk`**: flooding and the hull limit | Off by default, as the rule for high risks says; on, as the owner chose for the sea on 4 Dec 2026 | **Off**, by the rule | **"On by default, but the player can disable if they so choose, especially within the setup wizard."** Against the lean |
| **`sf-coasters`**: the coasters found by the same sums | Yes, replacing "within a tile"; no, they keep their rule | **Yes**: one rule for every vessel | **"Yes, one rule for every vessel"** |
| **`sf-map-told`**: on a map, the "has been spotted" message (16 Dec 2026, second set) | Only what a crew could know: seen going down, a hit, a ping; keep it, since on a map the crew can see the watchers turn on them | **Only what a crew could know** | **Only what a crew could know**: built in 0.731.0 |
| **`sf-batteries-host`**: when the reserve from real batteries, shedding and rig for quiet are built (second set) | With her plant (Part C); now, on the test hull given a battery system; now, on the Seabed Crawler | **With her plant** | **With her plant**: SF5 to SF7 and SF24 wait for Part C |
| **`sf-being-hit-host`**: when being hit and its two settings are built (second set) | With her rooms; now, with the whole hull as one compartment | **With her rooms** | **With her rooms**: SF18 to SF21 wait for her compartments |
| **`sf-speed-hold`**: how the slider reaches the world map (second set) | A small patch on the caravan's speed, for a boat with a slider; the slider on maps only, best speed on the world map; three steps on the world map and the slider on maps | **The patch** | **A small patch on the caravan's speed**: built in 0.731.0 through the caravan speed cap we already patch |
| **`sf-ice-and-moments`**: under the ice and loud moments (second set) | Next, for any submersible, with the setting "Boats can be trapped under ice" (on); with her tubes and plant | **Next, for any submersible** | **Next, for any submersible**: built in 0.731.0 |
| **`sf-radio-rows`**: the coasters as vessels and sonar's bearings on the radar's plot (second set) | Next, in Signals and Society once Part G's work is in, moving BearingRule to the Framework; with her window (SB8) | **Next** | **Next, once Part G's work is in**: built in Framework 0.731.0 and Signals and Society 0.499.0 |
| **`sf-speeds`**: speed as an order at sea | Three speeds (creep, standard, flank); a slider; none, speed stays Vehicle Framework's | **Three speeds** | **"A slider"**: against the lean |

## Who chose what

- **The owner (15 Dec 2026):** this record first, building after; the two kits, built as we go; finding as a world service for any
  vessel; depth as a ladder in data; built on the existing submersibles code, the machine model's batteries and the radar's picture;
  every mechanic for enemy boats. **Earlier, kept here:** design every submarine mechanic for enemy submarines and never show what the
  crew could not know (10 Nov 2026); extreme decisions have their full price (10 Nov); honest data, not dice (9 Dec); stored charge never
  flattened by surprise (9 Dec); a deep-diving hull like Komsomolets among the generations (15 Dec). **By card, 16 Dec 2026:** the
  game's depths; the ladder first; decibels in full; only what a crew could know; flooding on, and in the setup wizard; the coasters by
  the same sums; speed by a slider.
- **The agent's, for the owner to revise:** everything marked [A]: the rung figures (18, 50, 200 m; 20 m keel clearance); the dive rate;
  the layer's formula and its 15 dB; the cube law for propulsion; the shed and quiet ranks; every decibel figure; 30 km a tile for sonar;
  six hours of lasting; three looks before a ping; the seven cards' leans; the order of building.
- **Agreed with the Part G session by message (15 Dec 2026):** rungs carry metres; signal reach is Part G's, compared by number.

## Limits and unknowns

- **One world's sea depths were counted** (SF22, the owner's PG2); another seed will differ.
- **Her machines' noise is a sum of authored figures**: 40 dB of hull, 10 dB of rafting, and a generator's level from its watts. Pitch is left out, though a
  real hull passes low notes more easily than high ones.
- **Decibel figures are authored.** No published source level, array gain or threshold of a real boat was opened, and none is quoted.
- **Spherical-then-cylindrical spreading is a rough approximation** [S: DOSITS says so]; it ignores refraction, the bottom's kind and
  the surface's bounce.
- **The world map has no currents, temperature with depth or salinity**: the layer is a stand-in from wind and season.
- **How another faction's boat decides** (which rung, when to quiet, when to ping beyond SF10) is not designed (SB58).
- **Vehicle Framework caravans have one speed**: the slider at sea (`sf-speeds`) needs our own hold on a caravan's speed, which no
  code of ours has done yet.
- **Ice thickness by Stefan's law** has not been tried against the game's temperatures.
- **The game's weather far from loaded maps** is only the backbone's rain [C]; elsewhere rain is left out, by the rule's own exception.

## Rows still to do before a build

| # | What |
| --- | --- |
| SF22 | **Done** 16 Dec 2026: [the owner's sea by depth](#what-is-built). The kit's terrain report leaves water out; a sea section there would answer it for any save |
| SF23 | Measure the finding service's hour on the owner's world, with the coasters (cards `sf-measure`, `sf-measure-when`). Taken once she is at sea with a listening array [O, 27 Dec 2026]; ask first, after a save |

## Sources

Read on 15 Dec 2026 unless marked. Nothing here implies any of these authors endorses our design. "Wikipedia" is a secondary source
and is named as such. Figures in our design are authored unless a row says otherwise.

**Sound in the sea.** The sonar equation in its active form, signal excess, and that passive sonar uses a slightly different version: [Discovery of Sound in the Sea (DOSITS), University of
Rhode Island, "Detection threshold for sonar"](https://dosits.org/science/advanced-topics/detection-threshold-for-sonar/). Spherical and
cylindrical spreading, and that both are rough approximations: [DOSITS, "Cylindrical vs. spherical spreading"](https://dosits.org/science/advanced-topics/cylindrical-vs-spherical-spreading);
the 20 log r and 10 log r forms: [University of Washington, Ocean 285, "Geometrical attenuation"](https://uw.pressbooks.pub/ocean285/chapter/geometrical-attenuation/).
Ambient noise: rising with the wind, distant ships dominating the background in many places, heavy rain adding up to 35 dB, with Wenz (1962) among its references (the page read through a summary past its first part; a 20 to 500 Hz band for shipping was **not confirmed**):
[DOSITS, "Ocean noise variability and noise budgets"](https://dosits.org/science/advanced-topics/ocean-noise-variability-and-noise-budgets),
[DOSITS, "How does shipping affect ocean sound levels?"](https://dosits.org/science/sounds-in-the-sea/how-does-shipping-affect-ocean-sound-levels/).
The layer, hiding below it, and convergence zones needing deep water: [Federation of American Scientists, "Deep water acoustics"](https://man.fas.org/dod-101/sys/ship/deep.htm)
(an educational page of 1998; its "layer depth plus 100 metres" is a rule of thumb; it gives no depth for convergence zones, only "deep enough"). Under-ice noise from ice cracking, varying with the cold:
[Kinda and others, Journal of the Acoustical Society of America, 2015 (open copy)](https://hal.archives-ouvertes.fr/hal-01199284/file/2015_JASA_Kinda.pdf)
(a search result's summary only: **unverified**), and [Physics Today, "Ocean acoustics in the changing Arctic"](https://physicstoday.aip.org/features/ocean-acoustics-in-the-changing-arctic)
(not opened beyond the search summary: **unverified**).

**Boats and batteries.** The indiscretion ratio (time snorkelling to charge, as a share of time at sea): [Marine Insight, "Different
systems on a naval submarine"](https://www.marineinsight.com/different-systems-on-a-naval-submarine/) (a trade site; its 0.2 to 0.3
for boats without air-independent power is **unverified**) and [European Security and Defence, 2024, lithium-ion batteries and
air-independent propulsion](https://euro-sd.com/2024/11/articles/41351/propelling-the-future-submarine-countering-new-asw-challenges-with-lithium-ion-batteries-and-air-independent-propulsion/).
The Typhoon's reinforced sail for breaking ice: [FAS, Project 941](https://nuke.fas.org/guide/russia/slbm/941.htm); "2.5 metres of
ice" is found only on a general-interest site and is **unverified**. Komsomolets: 1,020 m on 4 August 1984; the fire of 1989, about five
hours afloat (the article's own times give nearer four), 42 of 69 lost; a safe test depth of 1,000 m: [Wikipedia, Soviet submarine K-278 Komsomolets](https://en.wikipedia.org/wiki/Soviet_submarine_K-278_Komsomolets).
The cube law for propulsion, flow through a hole, Stefan's law for ice and boats' own-noise monitoring are standard and **no source was
opened** for them: they are marked [I] or [A] where used.

**Code.** The game's 1.7 build, read from the decompile kept in `.local/` and never committed, described in our own words:
`WorldGenStep_Terrain` (the elevation range and its cubing), `SurfaceTile.WaterCovered`, `Tile.elevation` (saved), `WITab_Terrain`
(shows it), `BiomeWorker_SeaIce`. Ours: `DiveRule`, `ListeningRule`, `SonarRule`, `CompPhobosSubmersible`, `ChargeReserveRule`,
`MachineShedding`, `SeaRule`, `GameComponent_PhobosSeaTraffic`, `RadarContact`, `BearingRule`, `KnowledgeRule`.

**Linked from [the F-35B's signature and sensors](../aircraft/vehicle-f35b-signature-sensors.md)** (23 Dec 2026, design only): JS12: her sensors feed the one picture of contacts slice `sub-s7` builds, never a second; whichever of `sub-s7` and `f35-s5` is built first builds it for both. A weapon against vessels comes later, with other factions' boats at sea (the owner's answer of 23 Dec 2026).

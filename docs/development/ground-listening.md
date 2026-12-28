# Listening to the ground: seismographs and geophones (5 Dec 2026)

**Status (5 Dec 2026):** design only, nothing built. The owner has answered its three questions, below. The weather station's first slice, which this was to follow, is built.

**Where it came from:** the agent's suggestion of brand new ground, after the huge telescopes. The owner: "write the ground-listening design for now and do the weather as
well, all step-wise if necessary ^ ^".

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]** read in RimWorld 1.7's code, the
mods' Defs or ours on 5 Dec 2026; **[S]** a source read for this record; **[S, summary]** read only as a search summary; **[C]** general knowledge, unsourced.

## What the owner chose

On Companion's Decisions page, 5 Dec 2026. The agent's lean is marked.

| Question | Offered | Chosen [O] |
| --- | --- | --- |
| **Where do the instruments live?** | A small mod, D'thorga Underground (the lean); in D'thorga Weather; in D'thorga Radio Framework | **In D'thorga Weather.** "I feel it's still a part of forecasting in general plus a lot of these sciences are quite related in real life. If necessary later on, we can make certain settings available for players who wish to tune things more precisely." |
| **How long are insects heard digging?** | 6 to 24 hours; 2 to 6 hours; a setting, starting at 6 to 24 (the lean) | **A setting, starting at 6 to 24** |
| **When is the first slice built?** | After the weather station's first slice (the lean); later; not at all | **After the weather station's first slice** |

## Read this first

- **The telescopes' idea, pointed down.** An instrument that feels the ground tells of things nobody can see yet: digging below, feet in the dark, a bomb on the far side of the world.
- **Insects can be heard digging hours before they break through**, and the place they will come up grows clearer as they come nearer.
- **One instrument says how far. Three say where.** The player places them, and where they stand matters.
- **A busy base is a noisy base.** Quiet ground hears farther, so there is a reason to switch things off, and to put an instrument well away from the workshops.
- **Everything is seen, never only heard:** pens on a turning drum, a lamp that blinks, rings on the map. Nobody needs sound to play it.
- **It adds no danger unless the player asks for it.** The shakes, the bugs and the bombs are already in the game.

## How the game does it now

| What | How it works [code] | What it means for us |
| --- | --- | --- |
| **An infestation** | The storyteller fires it, a place under thick roof is picked by score, and a letter comes as the tunnel opens. The insects are out **26 to 30 seconds** later at normal speed (1,560 to 1,800 ticks) | There is no digging to hear today. The event must be **held before it fires**, with its place picked early |
| **Where it comes up** | `InfestationUtility.SpawnTunnels` takes a place given to it (`overrideLoc`) and the insects' points | The place we heard can be the place they come, by the game's own method |
| **Insects at a deep drill** | One tunnel of 200 to 1,000 points beside a drill picked at random | The same holding works, and the place is known at once: the drill |
| **Insects from waste packs and from jelly rites** | Incidents of their own in Biotech and Ideology | A rite calls them on purpose, so it is left alone. Waste packs: to be read before building |
| **A pit gate** (Anomaly) | Opens by itself after a wait given in its Def | Heard as something that is not insects. The station says only that it does not know the shape |
| **A meteorite** | One falls, and the ground shows nothing | The huge telescopes' radar already holds meteorites and sees them coming |
| **Lava, volcanic winter, ash, tremors by drilling** | Odyssey's and the base game's; the tremors are Rimefeller's, for too much oil drilling | Each can have a shape on the drum. Tremors can be seen building |
| **Missiles that go off on the world map** | InterRim Ballistic Missile's. Ours already tells other mods of a large blast on a map (`LargeBlasts`) | Which of its methods knows of a far detonation is to be read before building |

**Ours already there:** meteorites and ships held by a telescope's radar until their warning has run (`SkyRocks`, `OrbitShips`), raids held by radar (`RadarWarning`), the survey
truck's geophone array, machines that make radio noise by how they are built, and stations that share findings over radio links.

**Nobody else does it:** no active mod of the owner's says "seismo" or "geophone". The Workshop was not searched through.

## The real science, short

- **Two kinds of wave leave the same shake.** The first is quicker, the second slower and larger, so **the gap between them says how far away it was**
  (Michigan Technological University [S]; its worked example is 24 seconds apart, 215 km away). A rule of thumb is 8 km for every second of gap ([a USGS slide set][usgs-slides] [S, summary]).
- **One station gives a circle, three give a place:** "the point where the three circles intersect is the epicenter" (the same page [S]).
- **Each whole step of magnitude is ten times the movement** on the drum, and about 32 times the energy (USGS [S]).
- **A bomb does not look like an earthquake.** A blast pushes outwards all round, so its first wave is large beside its second. An earthquake tears along a surface and shakes sideways
  (National Academies [S, summary]). It is not certain every time, and **shaking alone cannot tell a nuclear blast from an ordinary one of the same size**: that takes radioactive dust (Bowers and Selby [S, summary]).
- **The sea never stops drumming.** Ocean waves shake the ground everywhere, in slow beats of about 4 to 30 seconds, and winter storms make it stronger (Wikipedia, "Microseism" [S]). A seismograph feels a storm far out at sea.
- **In the First World War, miners on both sides listened for each other.** The geophone was the best way to find enemy workings (NZHistory [S, summary]). The 1st Australian Tunnelling
  Company held the mines under Hill 60 from November 1916 until they were fired on 7 June 1917 (Wikipedia and the Australian War Memorial [S, summary]). Miners kept still and silent to hear,
  because the scrape of a shovel gave a party away (Sydney Jewish Museum [S, summary]). **How far off they could hear was not found in a source**, so every distance below is authored.

## The four questions, for the whole

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Be ready where insects will come up, know of feet outside the walls at night, learn what went off beyond the horizon, find ore with a hammer and a string of geophones |
| **What it stops them doing** | Nothing. A base with every machine running simply hears less |
| **How it changes the way they play** | Mountain bases get hours instead of half a minute. Instruments go out to quiet corners, and have to be reached and kept |
| **Who or what outside notices** | Neighbours who trade readings, towns that want to know what that shake was, and an enemy whose missile test was not as secret as they hoped |

## The instruments

| # | What | How it works | The four questions, in short |
| --- | --- | --- | --- |
| GL1 | **Geophone string** | Five spikes and a wire, put down in soil or on rock like a conduit's end. Cheap, needs no power, and must be joined to a recorder by wire or stand within a few cells of one. Hears near things: digging, feet, engines | **Lets** a wall of rock be listened to. **Stops** nothing. **Changes** where one walks and builds: traffic beside it blinds it. **Noticed** by raiders, who may break what they find |
| GL2 | **Recorder** | A bench with a turning drum and pens, one pen for each string. A little power. Somebody reads it, or a lamp blinks when a pen jumps | **Lets** the strings speak. **Stops** nothing. **Changes** who looks at what each morning. **Noticed** by whoever passes: people stop to watch it |
| GL3 | **Seismograph pier** | A heavy block set on rock in a small closed room or a cave, with a slow pendulum. Feels the whole world, and nothing near. Wants to stand away from machines | **Lets** far shakes be felt and measured. **Stops** nothing. **Changes** what a deep, quiet cave is good for. **Noticed** by astronomers and towns, who ask for its readings |
| GL4 | **Satellite station** | The same block at another home, a camp or a harbour, its readings sent by radio links | **Lets** a place be found and not only a distance. **Stops** nothing. **Changes** why one holds a second site. **Noticed** by the faction whose land it stands on |

## What it finds

| # | What | How it works | The four questions, in short |
| --- | --- | --- | --- |
| GL5 | **Digging below** | While a string listens, an infestation the storyteller sends is **held**. Its place is picked at once by the game's own method. The insects then dig for 6 to 24 hours at first, or as the setting says [O], by their number and how deep they start. Nearer is louder, and the strings hear it once it is louder than the base's own noise | **Lets** the player wall off, arm or empty the place, or wake everybody. **Stops** nothing. **Changes** an ambush into a siege. **Noticed** by the insects: see GL8 |
| GL6 | **Where it is** | One string: a circle, "within 40 cells". Two: two places. Three or more: one ring that tightens as they come nearer, from about 15 cells across to 4 [A]. The ring is honest: the true place is inside it nine times in ten, and a test must show that | **Lets** the guns go in the right hall. **Stops** nothing. **Changes** where strings are laid: spread out, not in a row. **Noticed** by nobody |
| GL7 | **Holding still** | A button on the recorder: for ten minutes, nobody walks near the strings and the heavy machines stand idle. Hearing is at its best | **Lets** one last look be had. **Stops** work nearby while it runs. **Changes** a noisy evening to a silent one. **Noticed** by the whole base, some of whom find it frightening |
| GL8 | **Meeting them underground** | A bore hole and a charge, as the tunnellers did. Well placed, it kills a share of the insects before they come up. Badly placed, it does nothing, or brings the roof down on one's own people | **Lets** a fight be thinned. **Stops** nothing. **Changes** what the ring is worth. **Noticed** by the insects: those left come up early, and angry. **High risk: its own setting, off at first** |
| GL9 | **Feet in the dark** | A string near the walls tells walking people, a herd and a heavy vehicle apart by their beat, and says how many, roughly. A vehicle is heard farthest | **Lets** a night watch be a wire. **Stops** nothing. **Changes** what is worth burying outside the gate. **Noticed** by our own patrols, which set it off too |
| GL10 | **The far shake** | The pier feels big things anywhere: a large missile, a huge rock, a mountain waking. It writes how big and how far. With two more stations it writes where, and the place is marked on the world map | **Lets** the colony know what nobody told it. **Stops** nothing. **Changes** an empty planet into one where things happen. **Noticed** by factions: naming a secret test aloud is a choice with a price and a reward |
| GL11 | **Bomb or earthquake?** | The page shows the trace, with its first and second wave marked, and says how sure it is: "a blast, four chances in five". Never "nuclear" by shaking alone. The analyser or a dosimeter settles that | **Lets** an Intellectual colonist be right about something that matters. **Stops** nothing. **Changes** what a radio call to an ally can say. **Noticed** as GL10 |
| GL12 | **The sea's drumming** | The slow beat of far storms on the pier's trace, stronger as one grows. By the coast it adds a little to the weather station's sight of the days ahead | **Lets** the two stations help each other. **Stops** nothing. **Changes** little: it is a lovely thing to know. **Noticed** by sailors, who ask before a voyage |
| GL13 | **Ore by hammer** | Lay the strings, strike a plate or fire a small charge, and read the echoes: whether something heavy lies under this patch, and how deep. Needs no ground-penetrating scanner, but a patch at a time, and by hand | **Lets** a poor colony find deep ore. **Stops** nothing. **Changes** who goes out with a sledge. **Noticed** by the insects below, a little |
| GL14 | **Shaking by drilling** | Where another mod makes the ground tremble for too much drilling, the pier sees small shakes first and says that they are growing | **Lets** the pumps be eased in time. **Stops** nothing. **Changes** how hard an oil field is worked. **Noticed** by nobody |
| GL15 | **Earthquakes of our own** | A rare quake: lamps swing, people stumble, shelves spill. At the harsh setting, weak walls crack and unsupported roof falls. The pier feels small shakes first, some of the time | **Lets** the planet itself be a character. **Stops** nothing. **Changes** how wide a hall one dares to dig. **Noticed** by every town near, who may need help. **High risk: its own setting, off at first** |

**Linked from [bombs from the ramp](ramp-bombs.md)** (29 Dec 2026, design only): a very large bomb is a real blast for GL11 to tell from an earthquake (RB33).

## What the player sees

- **The drum.** Dark paper on a slowly turning cylinder, with a pale line for each pen. A quiet night is a faint tremble. Digging is a comb of short strokes that grows. Steps are beats. A far blast is one tall spike and a long tail.
- **The page: the whole day at a glance.** Twenty-four lines, one for each hour, as real stations draw it [C]. Pointing at a mark says what it was taken for and how surely.
- **On the map:** a dim amber ring where digging is heard, drawn only while it is heard, with the hours left as a range ("7 to 11 hours"). Strings that hear it pulse.
- **On the world map:** circles from each station, meeting at the place. They draw themselves one after another, so the player sees why three are needed.
- **By eye first:** a lamp on the recorder, a small card at the top of the screen, the ring. A sound is an extra, never the only sign.
- **In words,** for example: "Digging, north-west of the granary. Most likely insects. Seven to eleven hours."

## The heart of it: one rule

One game-free rule for everything heard near, so it can be tested without the game:

```mermaid
flowchart LR
    Dig["Digging, feet, engines:<br/>how strong at the source"] --> Fall["Weaker with distance,<br/>and by what lies between"]
    Fall --> Ear{"Louder than the<br/>ground's own noise here?"}
    Base["Machines, footsteps,<br/>wind, rain, the sea"] --> Ear
    Ear -->|"by three strings or more"| Ring["A ring, tighter<br/>the clearer it is"]
    Ear -->|"by one or two"| Circle["A circle, or two places"]
    Ear -->|no| Quiet["Nothing but a tremble"]
```

- **Strength falls with distance**, faster in soil than in solid rock [A]. Rock carries it, and an empty hall between stops it.
- **The noise at a string** is what moves near it, the weather and the base. It is worked out when something near changes, and at most once an hour otherwise.
- **The ring's size** follows from how far above the noise each string is and how widely the strings are spread.

## Risk and settings

| Setting | Grade | At first |
| --- | --- | --- |
| **Insects are heard digging** (GL5, GL6): held for some hours while a string listens. With no string, they come as the game sends them | None: it only helps | On |
| **How long insects are heard digging** (GL5): a few preset lengths, such as 2 to 6 hours [A] and 6 to 24 hours [O] | None: it only helps | 6 to 24 hours [O] |
| **Far shakes are told of** (GL10, GL11) | None | On |
| **Charges underground** (GL8) | **High**: a roof can fall on one's own people, and the insects left come early | Off |
| **Earthquakes** (GL15): none, mild or harsh | **High** at harsh: walls and roofs | None |

**Removed from a save:** an infestation being held comes up at its time or is lost with the mod, and the instruments go. Nothing else is touched [A]. To be shown in a test save.

## Where it lives

- **The rule, the rings and the holding** go into D'thorga Framework, beside the other held events. A far shake told by a radar, a telescope or a missile then has one place to go.
- **The instruments** go into **D'thorga Weather** [O], beside the barometer and the weather screen. It still needs only D'thorga Framework. Its About, README and Workshop draft then say that it listens to the ground too.
- **Finer settings** for players who want to tune it come later, if they prove to be wanted [O].
- **Ties, all optional:** D'thorga Radio Framework for the sites that send by radio and for talking about it; D'thorga Vehicles for the survey truck's geophones as a string on wheels.

## Cost to run

- **Holding:** one look each time the storyteller fires an incident, as the radar does today. Any storyteller's: only what it sends is read, never which one it is.
- **Listening:** once an hour for each string, and once every few seconds only while something digs or walks near. Never each tick, and never over every pawn: feet are looked for near a string, among those not of the colony.
- **The drum** is drawn only when seen, from a few hundred numbers kept for the day. Its faint tremble is drawn from the clock and not stored.

## An order of slices (agent's default)

| Slice | Rows | What the player has |
| --- | --- | --- |
| **1. Digging below** | GL1, GL2, GL5, GL6, GL7 | Insects heard hours before, a ring that tightens, a drum to watch |
| **2. The far shake** | GL3, GL4, GL10, GL11, GL12 | Bombs and rocks anywhere, three circles on the world map, the sea |
| **3. Feet and ore** | GL9, GL13, GL14 | A wire for a night watch, and a poor colony's way to deep ore |
| **4. The harsh half** | GL8, GL15 | Charges underground and earthquakes, both off until asked for |

**Pictures, bought one card each** ([paid rules](paid-image-generation-rules.md)): the string, the recorder, the pier. The drum, the pens and the rings are drawn by code.

## Limits and unknowns

- **The game has no underground.** Insects do not dig from anywhere: the digging, its depth and its hours are ours, told truthfully against a place picked early.
- **The place may be spoiled while they dig:** a floor laid, a wall built, the roof gone. Then the game picks afresh near it, and the station says that they turned aside. To be worked out with slice 1.
- **Other mods that fire infestations their own way** are not held, unless the storyteller fires them. Vanilla Gravship Expanded's in space, and Deep And Deeper's caves, are left alone: no soil, no strings.
- **Every distance and hour here is authored.** None is from a source.
- **Far detonations by InterRim Ballistic Missile** need its code read before GL10 is promised for them.

## Sources

- **Michigan Technological University**, ["How Can I Locate the Earthquake Epicenter?"](https://www.mtu.edu/geo/community/seismology/learn/earthquake-epicenter/) [S].
- **U.S. Geological Survey**, ["Earthquake Magnitude, Energy Release, and Shaking Intensity"](https://www.usgs.gov/programs/earthquake-hazards/earthquake-magnitude-energy-release-and-shaking-intensity) [S].
- **U.S. Geological Survey slides**, held by NOAA: [locating earthquakes][usgs-slides] [S, summary].
- **National Academies**, ["Research Required to Support Comprehensive Nuclear Test Ban Treaty Monitoring"](https://www.nationalacademies.org/read/5875/chapter/12) (1997) [S, summary].
- **D. Bowers and N. D. Selby**, "Forensic Seismology and the Comprehensive Nuclear-Test-Ban Treaty" (Annual Review of Earth and Planetary Sciences, 2009) [S, summary].
- **Wikipedia**, ["Microseism"](https://en.wikipedia.org/wiki/Microseism) [S] and ["1st Australian Tunnelling Company"](https://en.wikipedia.org/wiki/1st_Australian_Tunnelling_Company) [S, summary].
- **NZHistory**, ["Listening with a geophone"](https://nzhistory.govt.nz/media/photo/listening-with-a-geophone) [S, summary: the page refuses automated reading].
- **Australian War Memorial**, ["Messines: tunnellers and mines"](https://www.awm.gov.au/articles/blog/messines-tunnellers-and-mines) [S, summary].
- **Sydney Jewish Museum**, on the tunnellers: [a page read only as a search summary](https://sjmc.gov.au/?p=1461) [S, summary].
- **RimWorld 1.7's code** (Ludeon Studios), summarised in our own words: `IncidentWorker_Infestation`, `IncidentWorker_DeepDrillInfestation`, `IncidentWorker_PitGate`, `InfestationUtility`, `GroundSpawner`.

[usgs-slides]: https://nctr.pmel.noaa.gov/education/ITTI/seismic/EQ_location_USGS.pdf

**Linked from [mail and data from anywhere](remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X41: a device that sends can be found.

**Linked from [research, letters and payback](research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): GL10's far shake may bring a town's letter asking what the colony felt. Such a letter draws on the one budget (RW28), and readings a town asks for are a kind of ask in joint research (RW1).

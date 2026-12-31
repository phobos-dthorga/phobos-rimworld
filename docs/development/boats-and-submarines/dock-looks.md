# A livelier dock: hulls that grow, water that runs, and what comes after (1 Jan 2027)

**Status (1 Jan 2027):** all built. A build in stages grows ring by ring, with welding (`dl-s1`), and the dry dock's water runs in and out (`dl-s2`), both in Framework 0.1051.0; the
dock's sounds (`dl-s3`) and launch day (`dl-s4`), in Framework 0.1052.0; the gantry crane over the dock (`dl-s5`), in Framework 0.1054.0, Chemistry 0.48.0 and Submarines 0.50.0.

**The answer first.** Weeks of work on a hull showed nothing until a stage ended, and the dock filled in blocks. Now both move as the work does, the yard is
heard, and the day a hull first floats can be a gathering. No setting is added, and no picture was drawn: it is code, the pictures there were, and the game's own flecks.

Labels: **[O]** the owner's words, **[A]** the agent's choice, for the owner to revise, **[code]** read in our code or the game's on 31 Dec 2026 and 1 Jan 2027.

## What the owner asked

On 31 Dec 2026: "Design, then build, livelier looks for the dry dock and hulls built in stages." Parts 1 and 2 had their go with it; parts 3 to 5 were to be
"designed only, each waiting for its own go". Three rules came with it [O]:

- **Every sound has a visible sign**, since the owner is hearing impaired.
- **The Building effects setting rules all of it**, on screen only, and nothing is saved.
- **The game's own water and flecks**, so a graphics overhaul restyles ours as well.

It carries on from [more effects](../archive/more-effects.md) (FX14, the gate's beacons; FX31, a mechanic's welding) and
[the yard](../archive/strategic-submarine-yard.md) (YD3, YD7, YD8 and YD10).

### The owner's answers of 1 Jan 2027

All by card [O]. The first three were on the Decisions page, the rest in the session; each row gives what was offered, the choice in bold.

| Question | Offered | What follows |
| --- | --- | --- |
| Shall the dock and the builders get their sounds? | **Yes, all five** (the lean) · The dock's three only · Not now | `dl-s3` has its go |
| Shall the day a hull first floats be a gathering? | **Yes, with guests** (the lean) · Your own people only · Only the looks · Not now | `dl-s4` has its go, DL27 with it |
| Which crane shall stand over the dock? | **The gantry crane** (the lean) · A small crane of the dock's own · No crane | DL30 stands; DL31 is not built |
| May the gantry be built, and its pictures bought? | **Yes, up to US$2** (the lean) · Up to US$4 · Code now, pictures later · Not yet | `hm-s5.1` and `hm-s5.2` have their go, with that cap |
| What does the gantry do for a submarine's hull? | **Heavy for new boats** (the lean) · It only speeds a build · Looks only | Ring stages of boats begun from then on are heavy (HM246 to HM248). A boat under way keeps its terms |
| When may the graphics card make the sounds? | **Any time today** (the lean) · Only when I say go · On the processor | On 1 Jan 2027, with RimWorld closed |
| What is a launch day worth? | **Modest** (the lean) · A great day · Mood only | The figures in DL25 and DL27 |

## The four questions

| | Parts 1 and 2 | Parts 3 to 5 |
| --- | --- | --- |
| **What it lets the player do** | See from across the map how far a hull is, where her builders are, and how long the dock has to run | Hear the yard, mark the day she floats, and set great pieces with a crane |
| **What it stops them doing** | Nothing | Nothing. A launch party takes its guests from their work for some hours |
| **How it changes the way they play** | A ring lost to a raid is seen, so a hull under fire is defended sooner | A launch becomes a day to plan for: weather, guests, who is watching |
| **Who else notices** | Nobody new: a hull on the slip is noticed as before (YD29) | Launch day: guests from other factions see her afloat, and go home with word of her |

## Part 1: the hull grows (`dl-s1`, built)

| Row | What | Why |
| --- | --- | --- |
| DL1 | **A stage's picture comes in rings as its work is done**, one for each 3 cells of its length [A]: fifteen on the strategic submarine. The last comes as the stage ends | A stage is weeks of work, and showed nothing until it was over |
| DL2 | **She grows from the foot of her picture to its top**: from her stern to her bow [A] | A hull is lengthened from what stands already |
| DL3 | **The map's mesh is made again once a ring**, never once a tick: fifteen times in a stage | A mesh printed again each tick, with twelve builders at work, would cost for weeks |
| DL4 | **Where no ring stands yet, the last stage's picture still does**, cut at the same place. On the first stage it is the bare ground of a frame, and the game's tiles go once the first ring comes | The two pictures never lie over one another, so none shows through |
| DL5 | **A hit that takes enough work back takes a ring with it** (YD10) | The picture stays true |
| DL6 | **A picture laid out from parts** brings the stage's parts one by one along its long side, each as its share of the work is done. A stage of one part shows it at the end | The rotary kiln is drawn that way |
| DL7 | **An arc and sparks where each builder meets the work**, while they work. Also round a hull whose last stages are worked once she is a vehicle, and in an overhaul | They stood there with a sound and no light |
| DL8 | **As a ring or a part comes, arcs run along its seam**, one after another, for about two seconds | So the change is an event, not a jump |
| DL9 | **One look of welding for everything**: a mechanic's at a vehicle (FX31) and a builder's here. A stage of brick or timber says `welded` false | Two copies would drift apart |

- **Rings show whatever the setting says**: they are how far she is. The setting rules the welding. Light keeps the arcs and thins the sparks; Off shows neither.
- **A picture that does not turn with its frame, or has one for each facing, comes whole** as before.
- **Not done:** the kiln's brick lining and the furnace's foundation still show sparks, since their stages do not say `welded` false yet. They are
  D'thorga Chemistry's files, and another session was at work in them.

## Part 2: the dock's water (`dl-s2`, built)

About 18 cells turn to water at each of the gate's looks, every 250 ticks (about 4 seconds at normal speed). The map must keep that: which cells are water decides who
drowns and who sails. What changed is what the eye follows between two looks.

```mermaid
flowchart LR
    A["The gate's look: a lot of cells turns to water"] --> B["The front moves on, smoothly, over a film of shallow water"]
    B --> C["The next lot turns to water under the film"]
    C --> B
```

| Row | What | Why |
| --- | --- | --- |
| DL10 | **Each row fills from its middle outward**, and empties the other way round. From one side to the other until now | Water runs ahead down the middle of a channel |
| DL11 | **The front is a tongue that moves with every tick**, over a film of dark shallow water. Filling, it runs on to where the next lot will be; emptying, it follows the last lot in | The lots change under the film |
| DL12 | **A line of foam on the front**, and puffs that break from it | |
| DL13 | **White water at the gate as the sea comes in**, and rings on the water behind it. As strong as the pumps' pace | |
| DL14 | **Two whirls just inside the gate as the pumps draw it out**, until the water is too low to turn | The pumps are in the gate's steel box |
| DL15 | **A wet floor behind the water, that dries.** Half a millimetre of water, by the air's warmth and the wind [A for the depth]; none dries in rain or snow. About five hours in a mild room with no wind, two in a breeze, a day in frost | The air decides, never dice |
| DL16 | **All of it shows while any part of the basin is on screen.** Our emitter asked only for a thing's own cell, and the head of the dock is 48 cells from its gate | |
| DL17 | **Held or stopped, the water lies still.** Building effects Off shows none of it; Light thins the puffs and rings | A dock that waits for power should look like one |

The drying is Penman's formula for evaporation over open water: 0.26 mm a day for each hPa the air is short of full, and 0.54 more for each metre a second of wind
[general knowledge, no source opened], with the air 60 % full [A]. It uses the paper rack's own drying rule. **Simplifications**: the walls give no shelter, the sun is
left out, and one temperature stands for the whole basin. **A floor that was wet when the game was saved is dry after a load**, since looks are never saved.

### Beside graphics overhauls, and Quiet Wonders

- **Every fleck is the game's own** or its dust puff laid as a line, and the water is the game's deep water. A mod that restyles those restyles ours.
- **Quiet Wonders** [code, its build of Dec 2026] draws flecks and floor meshes of its own and changes none of the game's. Its surf and wet sand want a terrain with "Ocean"
  in its name, and ours is dock water, so neither comes to a dock. Its rings of rain on water do, and look right there.
- **Our wet floor lies lower than its meshes**, on the layer of floors and not of dirt, so the two cannot flicker over one another.

## Part 3: sounds, each with its sign (`dl-s3`, built)

| Row | Sound | When | Its visible sign | Sound to make |
| --- | --- | --- | --- | --- |
| DL18 | **The dock's horn**: two long, low notes | As the gate opens or the drain begins, and once at a launch | The gate's amber beacons (FX14), which flash together for as long as it sounds | New |
| DL19 | **Rushing water**, a loop | While she fills; louder with the pumps' pace | White water at the gate (DL13) | New |
| DL20 | **Dock pumps**, a deep loop, with a gurgle as the last rows go | While she empties | The whirls (DL14) | New |
| DL21 | **Welding**, a crackling loop | While anybody welds at a build in stages; one loop a build, never one a builder | The arcs (DL7) | New |
| DL22 | **A ring set**: one deep clang | As a ring or part comes | The seam (DL8) | New |

- **Quiet, under the one volume setting, and heard only near** [A]. A yard at work for weeks must not wear anybody down: the welding is the quietest of the five.
- **Made on this PC** with Stable Audio 3, each from three or four tries, levelled against a sound of the game's, and chosen by the agent from its measured level, hiss and clicks [A]; the owner took those by card, 1 Jan 2027: "Take your leans now". The other tries are kept. Nothing is bought.
- **Cost**: two loops at most at a dock, and one at each build on screen.
- **Building effects Off takes the signs away and leaves the sounds.** The setting's own words say so.

**As built (Framework 0.1052.0).** RimWorld was running that day, so the sounds were made on the processor beside it, by the owner's card [O]: "Yes, now, on the processor".

- **The gurgle is a sound of its own** [A], heard once as the last three rows of water go. Its sign is rings on the water by the gate, on the whirls' place.
- **While the horn sounds the two beacons flash together**, larger and slower; then they take turns again. The horn is told by real seconds, so it is seen as long as it is heard at any speed.
- **Rush and pumps follow the water's true pace** (`PhobosDockFlow`, 1 for the dock's own), so a dock with warm oil or a weak pump is quieter. Held, it is silent.
- **The welding loop is one for each work**, three on a map at most, and ends by itself soon after the last builder stops.

## Part 4: launch day (`dl-s4`, built)

**The day a hull first floats, if you choose to mark it.** Flooding the dock under a new hull works as it does today, with no party.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| DL23 | **A button on the gate, "Launch her with a gathering"**, beside Open the gate, once a hull built there has never floated. It says who would come and what it needs | **Lets** the player pick the day. **Stops** nothing | None |
| DL24 | **The gathering is the game's own kind**, at the dock's side: free colonists come as to a party. It is over once the dock is full, about 3 hours | **Changes** the day's work: for those hours they do no other | None |
| DL25 | **Her builders think well of it**: a good memory for some days for everybody there, and a better one for whoever built her: +5 for 5 days, and +10 for 10 days for her builders [O] | **Changes** a hard season's end | None |
| DL26 | **She lifts off the floor as the water reaches her length**: a line of foam round her waterline, a slow rise in her size of about 1 %, the horn, the beacons | Looks only, by the setting | None |
| DL27 | **Guests.** Friendly visitors on the map come too. They have seen her afloat, and go home with word of her, as anybody does who sees her (YD29) | **Lets** a launch win a little goodwill: +3 for each friendly faction with guests there, once a boat [O]. **Noticed by** their factions, so a secret boat is launched with nobody there | Low |
| DL28 | **Bad weather, a raid or a fire ends it**, as it ends the game's parties. The flood goes on | **Stops** a party in a storm | None |
| DL29 | **It is told**: a line in the gazette and in her own log, with the date | **Noticed by** readers, once D'thorga Signals and Society is there | None |

- **Real life**: launches are ceremonies the world over, with a sponsor, a crowd and a bottle. From a dry dock a ship is floated out, not slid down a slip [general knowledge].
- **Storyteller**: nothing comes to the colony because of it but what the guests carry home. No raid is made or moved by it.
- **Not in it** [A]: a bottle broken on her bow, and a chosen sponsor. Either can come later as an upgrade of the day.

**As built (Framework 0.1052.0)**, every line of it [A] but the figures in DL25 and DL27:

- **What counts is being there as she floats.** The memories and the goodwill are given at that moment to whoever stands at the dockside. Called off before it, the day gives
  nothing, and she may still have one later, if she has not floated.
- **A builder has the better memory only**, not both. Who built her is kept from this version on: those who worked at her before it are not known.
- **They stay half an hour after she floats**, and ten hours in all at most, if the pumps are held.
- **The visitors who come are those who only stand about at the colony**, as the game's visitors do. Traders stay with their goods, and another mod's guests go their
  own way; near the dock, they count all the same. Afterwards each group goes back to where it stood.
- **It is told in the colony's paper and its art**, by a tale. She has no log of her own to write in, so that half of DL29 is not built.
- **The lift** (DL26) is drawn, 1 % larger as the water passes her, and settles over 1,500 ticks. Any boat on the floor does it, not only a new one.
- **A hull of an older save** is asked about once if she lies in a drained dock with no trial begun, though she may have been out before.

## Part 5: a crane over the dock (`dl-s5`, built)

**Read this first: a crane that spans the dock is designed already.** The gantry crane of [heavy lifts](../machines-and-chemistry/heavy-lifts.md) (`hm-s5.2`, HM234 to HM239)
is 15 cells wide "enough for the dry dock's basin of 11", and sets heavy stages. A second crane that does the same work would be a
second price for one thing.

| Row | What | Notes |
| --- | --- | --- |
| DL30 | **The gantry is the dock's crane** [O]. This slice then adds only what a dock asks of it: it stands over a hull in the dock, hangs the next ring over the seam while the builders work, and sets it down as the ring comes (DL1, DL8) | No picture beyond the gantry's own |
| DL31 | **Not chosen, not built: a smaller crane of the dock's own**: a jib crane on a 4 by 4 portal beside one wall, reaching 12 cells. It answers as a crane does (`IPhobosHeavyCrane`), so heavy stages in its reach take their written work | Cheaper and sooner, and it covers a third of the hull |
| DL32 | **Its sign and its sound together**: an amber lamp on the jib while it moves | As the gate's beacons |

Picture budget for DL31 (picture-budget, kit 1.387.0, RimWorld's rule): 2 pieces, 2 files; 2.67 MiB packed, 10.7 MiB unpacked. Arithmetic, not read from a graphics card. DL30 costs none
of its own.

**As built (Framework 0.1054.0, Chemistry 0.48.0, Submarines 0.50.0)**, [A] but where it says otherwise:

- **The rails run outside the dock's walls**, one along each: 13 clear cells between them hold the basin and both walls.
- **The next ring hangs a little above its place**, cut from the stage's own picture, and comes down as the builders' work on it goes on. The bridge stands 2.8 cells aside, so it hides
  neither the ring nor the welding. When the ring is set, with its knock and its bright seam (DL8), the crane goes to the next.
- **Only while people work.** An hour after the last of them stops it lets the ring be, and any heavy part to lift comes first.
- **It does it over any build that grows by rings**, in a dock or not.
- **A dock under a roof has no crane** [O]: hide her or lift her.
- **DL32's lamps are on the carriages**, one at each end, with the sound.

## Risks and settings

- **No setting is added** [A]. Parts 1 and 2 follow Building effects, which is on the wizard already. Nothing in the five parts is a moderate risk or worse.
- **Safe to update mid-game.** Parts 1 to 3 save nothing. A dock saved half full goes on from where it is: the order of the cells passes over those already done [code]. Part 4 keeps who built a
  hull and whether she has floated; going back, end a launch day first.
- **Speed.** At rest it costs nothing: the dock's look leaves the emitter once the floor is dry. At work it is one or two small meshes a frame while on screen, and at most about
  thirty flecks a pass, inside the emitter's cap of 120. A weld is two glows a frame for each builder.

## Checked against the other designs

| Design | What it says | What changes there |
| --- | --- | --- |
| [More effects](../archive/more-effects.md), FX14 and FX31 | The gate's beacons; a mechanic's welding | FX31 is drawn by the shared look (DL9). Its figures stay its own |
| [Heavy lifts](../machines-and-chemistry/heavy-lifts.md), HM234 to HM239 | A gantry that spans the dock | Nothing. DL30 leans on it |
| [The yard](../archive/strategic-submarine-yard.md), YD29 | Who learns that she is being built | Nothing until launch day's guests (DL27) |
| [Picture layouts](../machines-and-chemistry/huge-pictures.md), HM82 to HM86 | Pieces that wait for a stage | They come one at a time now (DL6); the finished picture is the same |

## Slices

| Slice | What | Waits for |
| --- | --- | --- |
| `dl-s1` | The hull grows, with welding | Built: Framework 0.1051.0 |
| `dl-s2` | The dock's water | Built: Framework 0.1051.0 |
| `dl-s3` | Sounds | Built: Framework 0.1052.0 |
| `dl-s4` | Launch day | Built: Framework 0.1052.0 |
| `dl-s5` | The crane | Built: Framework 0.1054.0, with `hm-s5.1` and `hm-s5.2` |

The list with its go and versions is `config/designs/dl.json`.

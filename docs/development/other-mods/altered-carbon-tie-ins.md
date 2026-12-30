# Altered Carbon 2 and our mods: minds on our links, bodies kept by our machines, and minds held (27 Dec 2026)

**Status (30 Dec 2026):** nothing of this record is in the game; one later idea is, [empty stacks fitted by the
doctors](../medical/stacks-and-standing-care.md) (sv-s23, Medical 0.59.0). The checks (sv-s1) are done and the nine cards are
answered. The owner's picks are planned in the plans record, which is right wherever the two differ. **Not built:** all of it;
fourteen slices are still sketches. **Waits on:** the owner's word for each sketch. The other mod has a big update coming: read it
again before building.

**Where it came from.** The owner, 27 Dec 2026 [O], with their own guide to the mod attached: "This is strictly a research and
record purview. But I want to explore cool ideas for interoperability between this mod and that of ours even if they're 'far out
there' ones that might not exist in the world of today, or are even a blending of both, modern, real-world, tech with that of far,
out there, ideas." On the first plan [O]: "Have you worked this plan with our other, current, designs and their handoffs in mind? Do
any of the other designs and perhaps their handoffs need to be actually changed, added towards, etc.? Maybe we can even play-off the
grimly based and dark nature that the world of Rimworld revolves around? Where morals can largely be an afterthought in desperation
to not only strive to survive, but to gain an edge over your enemies and even allies as well?"

**The mod:** [Altered Carbon 2: ReSleeved](https://steamcommunity.com/sharedfiles/filedetails/?id=2196278117) by Helixien, with
[Needlecast Range Settings](https://steamcommunity.com/sharedfiles/filedetails/?id=3841712462) by kai, both in the owner's list. In
its words: a **stack** holds a person's mind, a **sleeve** is a body, and **needlecasting** is working another body from afar.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise;
**[C]** read in our code, Defs or records, or in the other mod's code and XML, on 27 Dec 2026; **[S]** a named source, read as a
search excerpt on 27 Dec 2026 with the paper itself not opened; **[unverified]** a real-world claim with no source read.

## Read this first

- **The picks are planned in a record of their own**, [the plans](altered-carbon-plans.md) (28 Dec 2026). Where a row here and its plan
  differ, the plan is right: it was checked closer.
- **Nothing here is built but the checks.** Each other row waits for the owner's word, a slice at a time.
- **One idea under all of it** [A]: their mod makes a person into data and a body into equipment. Our mods move data honestly
  (links, bit rates, delay, jamming, stores) and keep equipment honestly (power, heat, wear, parts). So a tie is nearly always one
  of three moves: **a mind rides our links**, **a body is kept by our machines**, or **a mind held is a lever**.
- **One fault today, once somebody is resleeved** [C, not seen in play]: a new sleeve is a different pawn to the game, and our radio
  licence, searched mark, keepsake mark, hours of practice and live correspondences are kept by the pawn, so the person loses them
  ([the checks](#the-checks-run-on-27-dec-2026-sv-s1), SV23).
- **An earlier "no" is reopened.** [Radio ties with other mods](../radio/radio-ties-with-other-mods.md) (27 Nov 2026) argued against joining
  "Altered Carbon's casting relays: a fictional signal with its own range in world tiles; nothing of ours to add". The rule behind
  it stands: never bolt a second, false physics onto theirs. **These rows keep it another way: their signal stays theirs, and ours
  is a second road for the same mind**, with our real limits. **The owner chose the second road** (card `sv-cast-road`, 27 Dec 2026).
- **The grim rows follow rules the owner already set** for the fine chemicals works' dealings
  ([part four](../machines-and-chemistry/chemistry-fine-chemicals.md#part-four-dealings), cards of 24 Dec 2026), not asked again:
  [the rules](#g-a-mind-held-is-a-lever-sv65-to-sv83).
- **Their balance is theirs.** No row changes their recipes, prices or range. Every tie is optional and switches itself off, with
  one log line, when a name it looks up has moved.
- **Their 1.7 support** [C]: the mod ships no 1.7 folder, so the game loads its 1.6 one. It runs in the owner's game; watch it at
  each update.
- **Their licence, source and activity, read on 27 Dec 2026** [C]: CC BY-NC-ND 4.0 with the author's own terms, which **allow patches
  and add-ons relying on its code, never copies of its code or art**. The source is public,
  [Helixien/AlteredCarbon2-ReSleeved](https://github.com/Helixien/AlteredCarbon2-ReSleeved), and busy: read it before decompiling. The
  project is active, so a fault of theirs is theirs to mend ([the row](../third-party-sources.md#mods-we-only-plan-to-tie-into)).
- **A big update of theirs is on its way** [C]: [what it changes for us](#their-next-version). Read it again before any build here.

## What their code says [C]

Read on 27 Dec 2026 from the decompile kept in `.local/` and the mod's XML, summarised in our words. Nothing here was seen in play.

| What | The finding | Matters for |
| --- | --- | --- |
| **A new sleeve** | The mind is written over the sleeve's own pawn (`NeuralData.OverwritePawn`), so the person's `thingIDNumber` becomes the sleeve's. The old body stays a separate dead pawn. A needlecast does the same while it lasts | SV23 |
| **What the mind carries** | Name, ages, faction, beliefs, backstories, traits, skills, relations, thoughts, records, work priorities, policies, guest status, royalty and psycasts. Ordinary health conditions are not carried | SV23, SV26 |
| **A number for a mind** | `NeuralData.stackGroupID`, shared by a mind and its copies; `isCopied` tells an original from a copy. It is given as a count plus one, so two may collide [A: inferred] | SV23, SV37 |
| **A hook for other mods' data** | `ModCompatibilityEntry`, public and abstract, carries another mod's data with a mind. Its list of kinds is private, so joining it needs a by-name lookup | SV23 |
| **Whether a cast holds** | `Hediff_RemoteStack.GetConnectStatus`, asked every 30 ticks, and each time a body's health is worked out afresh (`HediffSet.DirtyCache`). `EndNeedlecasting` ends one. Both public; neither virtual, and no events | SV1, SV4, SV6 |
| **Range** | `Building_NeuralMatrix.NeedleCastRange`: 1 tile, plus 5 for each powered, tuned relay, six at most. `InNeedlecastingRange` passes if any powered matrix on a loaded map has both ends in range. The Range Settings add-on changes the first and replaces the second | SV1: hook the status, never these two |
| **Registering** | Sets which matrix a stack is tracked to. **It is not a backup**: a destroyed stack restores nothing | SV13 |
| **Editing** | Their editor changes a mind's faction, beliefs and loyalty, at the cost of `stackDegradation` (0 to 1; brain trauma risk above 0.8; heals about 1% a day) | SV67, SV69 |
| **Sending a stack home** | Filled stacks cannot be sold. A stack gifted to its own faction gives +8 goodwill | SV50 |
| **Other factions** | Pirates carry stacks at 5 to 20%, ancient soldiers 20%, the Empire 5 to 27%. **Nobody but the player casts.** One quest (an introduction); none to return a stack | SV50, SV51, SV83 |
| **Loss** | A destroyed neck drops the stack instead of deleting it, and so does a body that has dried out completely. A stack is truly lost when the loose item is destroyed (125 health), an ordinary one goes with its corpse (archotech stacks survive that), or **it is dropped where there is no map** | SV38, SV46 |
| **EMP** | The game's own react-on-damage comp gives a brain shock to holders of a stack, receiver, fuse or dreamcatcher | SV35 |
| **Empty sleeves** | `AC_Utils.IsEmptySleeve` is public; their game component keeps the list | SV24 |
| **Grief** | They change `PawnDiedOrDownedThoughtsUtility`, the method [life on the air](../archive/radio-life-on-the-air.md) names for news of a death | SV57 |
| **Buildings** | All on `CompPowerTrader`: matrix 2,500 W, stack cache 75 W, connector 200 W, editor 350 W, relay 500 W, gestator 450 W, sleeve casket 125 W. A cryptosleep casket links to the matrix as a facility | SV10, SV20, SV25 |
| **The voice synthesizer** | +0.2 Talking and +0.2 social impact | SV60 |

## The ideas

**How far:** **Near** is data or a small hook on what is built; **Middle** is new code on built systems; **Far** needs things not
built yet, or a new kind of play. **Risk** follows the shared rule: losing a person at once is high, and a high risk's setting
starts off. Every grade here is the agent's [A].

### A. A mind rides our links (SV1 to SV12)

| # | Row | What it is | Rests on | How far; risk |
| --- | --- | --- | --- | --- |
| SV1 | **A second road for a cast** | **[Planned](altered-carbon-plans.md#a-cast-on-our-links-sv-s4)**. Past their range, a cast may ride our data links (radio, cable, satellite) wherever a route with enough bit rate exists. Their own range works as it does | Our link sums and the way-finder of [mail and data](../mail-and-data/remote-mail-and-data.md) (RMD16); their `GetConnectStatus` | Middle; moderate |
| SV2 | **Grades of cast, by bit rate** | A body sends far more than it receives: the senses gather about a billion bits a second and a person acts on about ten [S: Zheng and Meister]; an eye alone sends about ten million [S: Koch and others, scaled, to check]. So a link is lopsided: **full cast** on a fast link, **narrow cast** on a slow one (poor sight, clumsy hands), **orders only** on a trickle (the body acts as a sleepwalker on simple orders). The three thresholds are authored [A] | The bit rates [data links](../archive/radio-data-links.md) already give | Middle; low |
| SV3 | **Delay you can feel** | A cast is hands-on work over a far link. Under 0.2 s nothing; above it, the curve signal delay already has, not bands of our own ([the plan](altered-carbon-plans.md#a-cast-on-our-links-sv-s4)) [S: telesurgery, below] | [Signal delay](../radio/signal-delay.md)'s `HandsOnDelayRule` and `RoundTrips`, built with no user yet | Near; low |
| SV4 | **A cast can be jammed, and heard** | Jamming is noise in the link sum, so it degrades a cast before it cuts it; the caster then wakes sick at home. A cast is an emitter, and can be found | [Electronic warfare](../signals-and-defence/electronic-warfare.md): EW1, EW12, EW15 | Middle; moderate |
| SV5 | **A cast sealed by code book** | An unsealed cast that is overheard shows the listener what the body sees | Code books (ML28; air code books designed) | Far; moderate |
| SV6 | **A relay in orbit** | A casting relay as a satellite payload. A low satellite gives a cast only while it passes; a high one all day, with half a second of delay (SV3) | [The satellite kit](../archive/satellite-kit.md) | Middle; low |
| SV7 | **A relay on wheels, wings and hulls** | A relay fitting: a command truck with a casting cradle, an aircraft as a flying relay | Vehicle fittings and stations | Middle; low |
| SV8 | **No casts under water** | Radio hardly enters sea water. A dived boat gets orders only (SV2); she comes shallow and raises a mast for a real cast | [The strategic submarine](../boats-and-submarines/strategic-submarine.md) | Far; low |
| SV9 | **Sun, rain and noise** | A solar flare, rain on a satellite link or a noisy machine beside the relay degrade a cast, from weather and noise the game holds. No dice | The link sums as they are | Middle; low |
| SV10 | **Their machines make radio noise** | The matrix, gestators and relays join the machine noise model, so a matrix beside the radio room is heard on the bands | [Machine noise](../archive/radio-machine-noise.md); `python scripts/machine-noise.py` shows what it gives them today | Near; none |
| SV11 | **A moonbounce cast** | A cast by way of the Moon: 2.5 s of delay and a trickle, so orders only, very slowly | Moonbounce (built) | Far; none |
| SV12 | **What a body does when the link drops** | Chosen for each body, as a remote vehicle's is: hold, walk home, or carry on with the last order. Today a dropped cast far from home may lose the body | The lost-link choice of [autonomous vehicles](../archive/autonomous-vehicles.md) | Middle; lowers a risk |

### B. A mind is data (SV13 to SV22)

| # | Row | What it is | Rests on | How far; risk |
| --- | --- | --- | --- | --- |
| SV13 | **Backup by link** | **[Planned](altered-carbon-plans.md#backup-by-link-sv-s7)**, and it no longer waits for CK16. A registered person's mind is copied to the home store on a schedule. If the stack is truly destroyed they come back from the last copy, without what they learned and felt since (card `sv-backup-loss`) | The store (`IDataFile`), transfers at the link's speed, and the computers kit's copies (CK16, not built) | Middle; **high**, setting off |
| SV14 | **An honest size for a mind** | Real yardstick: about a petabyte [A: a ballpark from synapse counts; one cubic millimetre of cortex took 1.4 petabytes of pictures, S: Shapson-Coe and others]. By FT8 that is about 100 million years [A]. So an authored "stack image" of about 2 TB, one top-grade tape: six days at 30 Mbit/s, and never by HF (card `sv-mind-size`) | The kit's tape and link figures | Near; a figure |
| SV15 | **People as freight** | A mind sent down a link into an empty stack and a waiting sleeve at a camp, a client town, the submarine or the gravship. Travel time is size over bit rate. **It is a copy, then a deletion**, and the row says what becomes of the one left behind (card `sv-freight-left-behind`) | SV13, SV14; CK28's way out | Far; **high**, setting off |
| SV16 | **A stack in the post** | The slow, safe way: a stack by courier aircraft, parachute drop or pod, sleeved on arrival | Airdrops, autonomous aircraft | Near; moderate (the courier can be lost) |
| SV17 | **Stored minds at work** | A stack held in the matrix, wired to a rack, works without a body: research help, reading recon pictures, a radio net by text | The kit's mind slot (`ComputerMinds`), built for persona cores | Far; moderate |
| SV18 | **Stored minds get mail** | Someone on the shelf reads and answers mail and keeps their pen pals. On a shelf with no matrix they cannot, and their pen pals notice the silence | Radio mail, correspondences | Middle; none |
| SV19 | **Fast time** | Minds in a server live faster than the clock, as fast as computing and cooling allow: a season of study in a week, paid in watts and heat | The kit's jobs and heat | Far; low |
| SV20 | **The matrix is a computer** | Under the one systems model the matrix has heat, parts, wear and service. Too hot, it slows: casts drop first, stored minds are kept to the last | [The one systems model](../machines-and-chemistry/machine-systems.md) | Middle; moderate |
| SV21 | **Bit errors hurt** | A copy or cast over a noisy link with no error correction adds a little of their degradation; a good link adds none | Link margins | Far; moderate |
| SV22 | **The rogue core and the shelf** | Where persona cores can go rogue (the owner's setting, off), one at a desk that reaches the matrix could copy, edit or hide a stored mind. One answer to the open question of what a rogue core may do at a desk | `RogueCores`; the remote mail record's control-room desk | Far; **high**, within that setting |

### C. A body is equipment (SV23 to SV38)

| # | Row | What it is | Rests on | How far; risk |
| --- | --- | --- | --- | --- |
| SV23 | **What follows the mind, what follows the body** | **[Planned](altered-carbon-plans.md#who-is-this-person-sv-s2)**, and wider than this row says. **The first check.** Our records hang off a person three ways [C]: licence, searched and keepsake marks, copies' papers and gazette readers by `thingIDNumber`; hours of practice by load ID; live correspondences by the pawn. A new sleeve is a new pawn, so some would be lost. They belong to the mind; the chart of wounds belongs to the body. **The remedy proposed [A]: one "who is this person" service in the Framework**, game-free, which a tie-in answers by the mind's number, held by a code guard (the one-place rule). `Practice.CopyAll` is the precedent | [Identity cards](../archive/identity-cards.md); their `stackGroupID` and `ModCompatibilityEntry` | Near; fixes a fault |
| SV24 | **Empty sleeves are not people** | Triage, care needs, helper jobs, gazette head counts and town counts must not take an empty sleeve for a colonist. To check | Their `IsEmptySleeve` | Near; none |
| SV25 | **A standby battery for life support** | **[Planned](altered-carbon-plans.md#life-support-through-a-power-cut-sv-s3)**: it holds a sleeve and does not grow it; the matrix is left out. Our standby battery, an upgrade only radio stations use so far, offered on gestators, sleeve caskets and the matrix, with a warning of hours left. A gestator loses its sleeve after a day without power | `CompPhobosStandbyBattery`; upgrade queues | Near; lowers a risk |
| SV26 | **A logbook for each sleeve** | A sleeve has a record as a machine has: when grown, its grade, who has worn it, what it has been through | The chart's body part (RMD9, as added below) | Middle; none |
| SV27 | **Care for sleeve shock** | Monitors, fluids and pain relief shorten or soften sleeve shock, matched by what the condition does, never by its name | Care needs as data rows | Near; none |
| SV28 | **Triage knows about stacks** | A dying person with a stack and a sleeve ready is tagged for stack recovery, not heroic surgery; one with no stack goes first. Changed by belief | Triage | Middle; moderate |
| SV29 | **"Untreatable: consider a new sleeve"** | The chart offers resleeving as an honest choice for what cannot be cured | Condition danger | Near; none |
| SV30 | **Clean air for gestators** | Smoke or bad air in the gestator room marks the sleeve growing there | Gases and air | Middle; low |
| SV31 | **Gestators wear** | Pump, heater and sensors as parts. A neglected gestator grows a poorer sleeve: grade from upkeep, not chance | The one systems model | Middle; low |
| SV32 | **Neutroamine of our own, and a growth medium** | The fine chemicals works plans to make neutroamine (slice `fc-s2`). A sleeve takes 228 to 588 of it [O: the owner's guide], so gestators are that kettle's largest use. The broth kitchen (FC27) could make a medium that stretches it [A: authored] | [Fine chemicals](../machines-and-chemistry/chemistry-fine-chemicals.md) | Far; none |
| SV33 | **Sleeves kept without power** | A cryoprotectant charge lets a casket hold its sleeve through a long power cut, with a careful rewarming [unverified]. Twin of the cold store (FC29) | Fine chemicals | Far; low |
| SV34 | **Sleeves bred for the job** | A high-g sleeve for a jet pilot, a cold-water one for boat crews, through the game's own genes | Biotech's genes; the F-35B's pilot | Far; none |
| SV35 | **A pulse reaches every stack** | The nuclear pulse stuns stack holders, trips the matrix off and drops every cast, until a reset. **Nothing is destroyed**: the owner's rule for the pulse | [The nuclear pulse](../world/nuclear-pulse-and-radio.md), `IRadioPulseTaker` | Middle; moderate |
| SV36 | **A blast reaches people in caskets** | **[Planned](altered-carbon-plans.md#life-support-through-a-power-cut-sv-s3)**: not one XML row, as this said. Blasts reach them already; the radiation dose does not yet | `PhobosHeldPawnsDef` | Near; none |
| SV37 | **A copied mind is a duplicate** | Their stack copies read as our identity cards read Anomaly's duplicates: a mirrored card, its own licence, two letters in the same hand, "become their own person" (DU1 to DU7) | [Keepsakes and duplicates](../archive/identity-keepsakes-and-duplicates.md) | Middle; none |
| SV38 | **A death inside a closed room** | Our closed rooms hold people in a ledger (RL1, RL7). Their mod drops a stack when its holder dies. Where it lands while the room is closed is not known. To check before the submarine's wreck is built | [Rooms that close](../archive/rooms-that-close.md) | Near; may be a fault |

### D. Vehicles, aircraft and boats (SV39 to SV47)

| # | Row | What it is | Rests on | How far; risk |
| --- | --- | --- | --- | --- |
| SV39 | **The stack beacon** | As an aircraft's distress beacon does: a lost stack sends a short burst now and then (the real one: 406 MHz, 5 W, half a second about every 50 seconds, with a weak homing signal on 121.5 MHz [S: ITU-R M.633, NOAA SARSAT]; a stack's own power is authored and far lower [A]). A satellite gives a rough fix, then a search on foot with a direction finder. **[Planned](altered-carbon-plans.md#the-stack-beacon-sv-s6)**: no such beacon is built, so the one kind that every record shares is built with this | Those beacons; direction finding (EW12) | Middle; lowers a risk |
| SV40 | **The pinger** | A stack lost at sea pings under water for 90 days, as a flight recorder does [unverified]. Working boats' salvage and the submarine's ears find it | [Working boats](../boats-and-submarines/working-boats.md) | Far; lowers a risk |
| SV41 | **The pilot is the black box** | A shot-down aircraft's stacks survive the wreck as a flight recorder would [unverified figures]. Search and rescue gains "recover the stack" | Attack runs `ar-s4`; the F-35B's `f35-s9` | Middle; none |
| SV42 | **Crew by cast** | A vehicle crewed by cast sleeves: lose it and lose bodies, not people. The vehicle's own radio carries the cast (SV1) | Vehicle radios | Middle; low |
| SV43 | **A mind as the driver** | A stack fitted in the avionics bay flies the aircraft with no link to jam. Its skill is the person's | The mind slot; autonomous aircraft | Far; moderate |
| SV44 | **The vehicle is the sleeve** | Further: the mind is the truck, the boat, the base, and answers the radio in its own voice | The one systems model | Far; not graded |
| SV45 | **Casket bays** | Powered sleeve caskets as a fitting, on the house battery and never shed, as life support is | Fittings; the shedding order | Near; none |
| SV46 | **Her dead come home, alive** | The submarine's loss has "her dead come home" as corpses (LS29). With stacks they come home as people, if she is raised; until then her crew wait on the seabed (card `sv-stack-under-water`) | [Her loss](../boats-and-submarines/strategic-submarine-loss.md): LS23, LS29 | Far; lowers a risk |
| SV47 | **The gravship as an ark** | The gravship carries a matrix. A jump breaks every cast; a colony can travel on the shelf | Odyssey | Far; not graded |

### E. Factions, towns and news (SV48 to SV58)

| # | Row | What it is | Rests on | How far; risk |
| --- | --- | --- | --- | --- |
| SV48 | **Embassy sleeves** | A sleeve kept at a client town and cast into: talks in person, with full social skill, without the journey | [Client states](../world/client-states-wars-diplomacy.md); SV1 | Far; low |
| SV49 | **The specialist on call** | A town asks by radio for a surgeon; ours casts into a sleeve there and operates, with SV3's delay. The owner's own far ward works the same way | Town help by radio | Far; low |
| SV50 | **Stacks as hostages and ransom** | A treaty sealed by exchanged stacks, as treaties were once sealed by exchanged hostages [unverified: the history to be read first, by the owner's rule for society cards]. Ransom and return asked by dispatch | Treaties; dispatches; their goodwill for a stack sent home | Middle; moderate |
| SV51 | **The enemy who comes back** | A raid leader with a stack returns and remembers our walls, unless the stack is taken | The knowledge kit (FA21 to FA24) | Far; moderate |
| SV52 | **Refugees on a shelf** | A hundred people arrive as a crate of stacks. Settling them is limited by how fast sleeves are grown | [Settling people](../world/settling-people-with-clients.md) | Far; none |
| SV53 | **Body works** | A kind of town hall that grows sleeves: sells them, does well after a war, takes neutroamine | [World industry](../world/world-industry.md) | Far; none |
| SV54 | **Old stacks in abandoned places** | Stripping an abandoned clinic turns up people stored decades ago | World industry's abandoned places (wi-s4.9) | Middle; none |
| SV55 | **Sleeve insurance** | A town's insurer pays for a new sleeve; premiums follow how the colony lives | The living economy | Far; none |
| SV56 | **The gazette tells them apart** | A sleeve's death is not an obituary. Returns, copies and arrivals by link are news | [The colony gazette](../mail-and-data/colony-gazette.md) | Near; none |
| SV57 | **News of a death by radio** | Our idea that news of a death travels by radio and their change to grief touch the same game method. To check they agree | [Life on the air](../archive/radio-life-on-the-air.md) | Near; a check |
| SV58 | **Sold at our merchants** | **Dropped** [O: card `sv-their-goods`, "No"]: their goods stay at the traders their own mod gives them to | [Trade stock](../world/trade-stock.md) | None |

### F. On the air, and far out (SV59 to SV64)

| # | Row | What it is | Rests on | How far; risk |
| --- | --- | --- | --- | --- |
| SV59 | **The callsign follows the mind; the voice does not** | After a new sleeve, regulars on the net do not know the voice for a few days. Whether a Morse fist is the mind's or the hand's is left as a question [A: the hand's, mostly] | Radio licences; life on the air | Middle; none |
| SV60 | **The voice synthesizer reads better** | Their implant raises Talking. If our voice links read Talking, it works today. To check | Voice links | Near; a check |
| SV61 | **A stowaway by signal** | The great dish catches a cast not meant for us. Stored, a stranger asks for a body | The telescopes' odd signal (HT14), where danger may follow an answer | Far; moderate |
| SV62 | **A mind in orbit** | A recon satellite with a person in it in place of a core. Mail matters, and leave is a cast home | Recon satellites; the mind slot | Far; moderate |
| SV63 | **The last burst** | At a sleeve's death the stack sends where it is and its last minute: a fix for rescue (SV39), and honest news of what killed it | SV39 | Far; none |
| SV64 | **Night programme** | The radio station's late broadcast and their dreamcatcher: better dreams where the station is heard | The radio station | Near; none |

### G. A mind held is a lever (SV65 to SV83)

**The owner's rules for dealings**, set for the fine chemicals works and kept here:

- **The decent route always exists, and always costs more** [A, in that record].
- **Cruelty wins on speed and loses on something the player cares about** [O, card `fc-cruelty`].
- **Each dark act is the player's own order, and has a setting of its own** [O, card `fc-dark-settings`: "One each"].
- **A deed is known only by who really saw it** (FC42): the one ordered to do it, a prisoner later released, a visitor in the room,
  the colony's own gazette. Honest data, never a roll.
- **What others do in return sits behind "Others deal as you do", which starts off** [O, card `fc-both-ways`].
- **Anyone may be ordered; a prisoner costs less** [O, card `fc-prisoner-exception`].

| # | The act | The edge | The cost, and who can find out | Rests on |
| --- | --- | --- | --- | --- |
| SV65 | **Question a captured mind**, [planned](altered-carbon-plans.md#asking-a-mind-and-the-trial-sleeve-sv-s19-and-sv-s20) | What that raider truly knew: the plan they were part of, their town's strength | A mark a reader can find on the stack afterwards, as our searched mark is; whoever ran it | The knowledge kit, as one more way of learning (a data row) |
| SV66 | **Fast-time questioning** | A year alone in a server, in a day. Answers by morning | The mind comes back damaged, which anyone who reads it sees. **The decent route:** ordinary questioning, in days | SV19, SV65 |
| SV67 | **The sleeper** | A captive's loyalty edited, then sent home, which even earns goodwill: an agent who reports by numbers station | Editing leaves damage; a cracked agent is found, and that faction is lost for good | **Spies, left for later by the owner (DY6): card `sv-spies`.** [Numbers stations](../signals-and-defence/signals-intelligence.md#numbers-stations-15-dec-2026) |
| SV68 | **Wearing their face** | Our own agent in a captured raider's body walks into their town | Their radio operators hear a wrong voice and a wrong fist (SV59, turned round) | SV67 |
| SV69 | **The puppet leader**, [sketched further](altered-carbon-plans.md#the-puppet-leader-sv-s21-a-sketch-and-it-stays-one) | A leader's stack held, and an edited one handed back: a client state with no treaty | If it comes out, lost for good; the puppet may crack | **The "person to hold" the leash (FC40) waits for** |
| SV70 | **Roll someone back** | Last week's copy of a quarrelsome ally, a colonist who broke, or someone who learned a secret, restored. For them the quarrel never happened | Everyone else remembers the missing days; letters in their own hand they never wrote (DU5) | SV13. Never by a doctor acting by rule: the player's order only |
| SV71 | **Safekeeping** | Allies' backups kept "for their safety". Whoever holds the copy holds the leader | A new entry in the trust ledger (DS7) if they come to see it so | SV13 |
| SV72 | **The tapped relay** | Allies sold a place on our casting relays, and seen through | Found only by one who really checks the traffic; then trust falls hard | SV1, SV5 |
| SV73 | **Expendables** | The worst sleeves cast into fire, gas, radiation or the front rank. The service sold: towns pay to have their ground cleaned | Bodies and neutroamine; what dying again and again does to the one casting | SV1; world industry's smoke and clean-up (wi-s4.8) |
| SV74 | **The trial sleeve**, [planned](altered-carbon-plans.md#asking-a-mind-and-the-trial-sleeve-sv-s19-and-sv-s20) | An empty sleeve as the test body for a new batch, a gas, a crash. **The decent route made flesh:** nobody is harmed, and it costs 19 days and 228 neutroamine where a prisoner costs nothing and tells by morning | The price itself | The trial ladder (FC36) and the living host (FC37) |
| SV75 | **Spare parts** | Awful sleeves grown for their organs | The organ price falls as it is flooded; beliefs | The living economy |
| SV76 | **The copy mill** | Their skilltrainers kill the donor. So the best crafter is copied and the copies fed in, for ever | Each copy is a person and knows what they are for; witnesses; beliefs; the original's mood | SV37; trade stock |
| SV77 | **Ten of your best** | Ten copies of one researcher, kept on racks, working | They can go wrong as a persona core can; the same setting guards it | SV17 |
| SV78 | **Sentences on the shelf** | Prisoners as stacks eat nothing and escape nowhere. In fast time, a hundred years in a week | Who comes out is not who went in; a released prisoner is a witness | SV19 |
| SV79 | **Conscripts from the shelf** | In a bad hour, edited captives in awful sleeves as a first wave | They break in battle; survivors are witnesses | SV67 |
| SV80 | **Allies' dead, found first** | The beacon finds their fallen as well as ours. Returned free, for silver, or read first and then returned | The mark of SV65, if they look | SV39, SV65 |
| SV81 | **Neutroamine as a lever** | Once we make it, every rival's body works needs it. Sold, rationed, or the ships stopped | Towns remember, and their friends hear. Twin of the cure withheld (FC39) | SV32, SV53 |
| SV82 | **The burning** | Real death, done in public and broadcast, as a warning | Some are warned off and others come in earnest; which, by who really heard it | Propaganda broadcasts (built) |
| SV83 | **Done to the colony** | Raiders who have really seen the matrix come for its stacks, then ask a ransom by radio; a stolen stack's beacon gives a rescue to mount. An ally's embassy sleeve in our base is their eyes | **High**: the colony's people. Under "Others deal as you do", which starts off | Faction attacks' "a prize" (FA16) and "unknown is no target" (FA24) |

**The agent's view [A]:** a dark act is worth building only where someone can find out, which is why every row names who could
know. The strongest three: **SV70**, which cuts at what a person is; **SV69**, which answers a wait in a design of the owner's;
and **SV74**, the kind choice that costs more.

## The agent's picks, and where it would stop [A]

| Order | Rows | Slice | Why |
| --- | --- | --- | --- |
| 1 | SV23, SV24, SV38, SV57, SV60 | `sv-s1`, **done** | Checks from a save and the code; SV23 is a fault once somebody is resleeved |
| 2 | SV25, SV36, SV45 | `sv-s3` | Small, and guards a 49-day sleeve from a power cut |
| 3 | SV1 to SV3, SV12 | `sv-s4` | The flagship tie: the delay hook's first user, and satellites matter |
| 4 | SV39, SV41 | `sv-s6` | The most ours: real distress-beacon practice, and a search on foot |
| 5 | SV13, SV14 | `sv-s7` | The largest change to play; SV70 and SV71 grow from it |
| 6 | SV65, SV69, SV74 | `sv-s16`, `sv-s17` | Once the fine chemicals' dealings are built, since they share its ledger and witnesses |

**Where it would stop:**

- **Not SV14 at real size.** A petabyte cannot move in a game year on anything we model.
- **Not their recipes or prices.**
- **SV5, SV51 and SV83 are behaviour of other factions that their mod does not have**: nobody but the player casts. Large, and ours alone.
- **SV15 changes what a colony is.** Recorded in full; built last, if at all.

**Where the agent disagrees with the books [A]:** sending a mind down a link is copying it and then deleting the original. The
books pass over this. SV15 says so and gives the owner the choice. On a narrative view of identity the backup is the sharper case:
the restored person has a gap in their story that everyone else remembers, and SV70 makes a weapon of that gap.

### The four questions, for the picks

| Rows | Lets | Stops | Changes | Who else notices |
| --- | --- | --- | --- | --- |
| SV23 | A person keeps their licence, pen pals and marks through a new body | Nothing | Nothing the player does; it mends what resleeving breaks | The radio log, the correspondents, the gazette |
| SV25 | Life support rides through a power cut | Nothing | Where a battery upgrade is worth fitting | The alert, the grid |
| SV1 to SV3, SV12 | A cast beyond their range, wherever our links reach | A full cast over a thin or slow link | Where masts, relays and satellites are put | Listeners and jammers (SV4), the link sheets |
| SV39, SV41 | A lost stack can be found | Nothing | A death far from home into a search | Satellites, direction finders, and anyone else listening |
| SV13, SV14 | A destroyed stack is not the end | Nothing; the lost time is the price | What a fast link and a store are worth | The person and everyone who knew them since the copy |

## Risk and settings [A]

Each grade is a proposal until the owner confirms it. Nothing here is a setting yet.

| Rows | What can be lost, how much at once, and whether it is seen coming | Grade | Setting |
| --- | --- | --- | --- |
| SV13 | Days of a person's learning and feeling, at once, on a death the player may not foresee | High | Its own, off |
| SV15 | A person, if the link fails between the copy and the deletion | High | Its own, off |
| SV22 | A stored mind copied, edited or hidden by a rogue core | High | Within "Persona cores can go rogue" (off) |
| SV83 | The colony's stored people, taken in a raid | High | Under "Others deal as you do" (off) |
| SV1, SV4, SV20, SV35 | A cast dropped; the body waits or walks home (SV12) | Moderate | On |
| SV65 to SV82 | Each by the player's own order, with its whole consequence | As that record's dealings | One each; the agent's default there is on |

## Cross-links

**Where another design changes.** Checked on 27 Dec 2026 against `design-progress list` (214 slices, every open one read), `brief`
and `queue-list --all` (none waiting), the saved handoffs in `.local/handoff/`, `decisions list` (three waiting, none of these
designs') and `claims list`.

### Text added to another design, with this record

| Design, and where it stands | What was added |
| --- | --- |
| [The fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md) (`fc-s1`, `fc-s2` wait for a go; the rest sketches) | Beside the first kettle: sleeve gestation as a named use of neutroamine (SV32). At its dealings: a held stack as "a person to hold" where minds are kept in stacks (SV69), the wait itself unchanged; an empty sleeve as the decent rung of the trial ladder and the living host (SV74) |
| [The strategic submarine's loss](../boats-and-submarines/strategic-submarine-loss.md) (**`sub-ls-s4` has the owner's go and waits on nothing**) | Two notes for its builder, changing nothing it builds: what water spoils is decided by kind, and a kept mind is a kind (LS23); what a recovered body carries comes home with it (LS29). SV46 |
| [Mail and data from anywhere](../mail-and-data/remote-mail-and-data.md) (slices 2 to 5 designed, not built) | At the chart (RMD9 to RMD15): a chart has a person's part and a body's part, and "whose is it" is asked in one place (SV23, SV26) |
| [Keepsakes and duplicates](../archive/identity-keepsakes-and-duplicates.md) (built; archived) | Its unverified question answered: a resleeved person is a new pawn. The three ways our records key a person, and the one service proposed (SV23, SV37) |
| [The nuclear pulse](../world/nuclear-pulse-and-radio.md) (PU4 and others not built) | A proposed row: implants and stored minds trip as radios do, and are never destroyed (SV35) |
| The computers kit's saved handoff (`.local/handoff/2026-12-13-computers-kit-after-arrays.md`, not in git) | Under CK16's copies: ask in its cards whether a mind may be a file that is copied (SV13) |

### Settled by the owner's answers

| Design | What changed on 27 Dec 2026 |
| --- | --- |
| [Client states](../world/client-states-wars-diplomacy.md): spies (DY6, "left for later... each waits for their word") | SV67 to SV69 are spies and puppets. Card `sv-spies`: open as sketches only |
| [Radio ties with other mods](../radio/radio-ties-with-other-mods.md): the casting-relay row | SV1 reopened it. Card `sv-cast-road`: a second road, so the row is replaced |

### One line back, and nothing else

[Signal delay](../radio/signal-delay.md) (SV3; **nothing in UA17's plan changes**: a cast would use the delay rule and the round-trip sum
directly, not the remote control interface, which takes vehicles only [C]) · [the satellite kit](../archive/satellite-kit.md) (SV6, SV39) ·
[autonomous aircraft](../aircraft/autonomous-aircraft.md) (SV12, SV39, SV43) · [electronic warfare](../signals-and-defence/electronic-warfare.md) (SV4, SV5) ·
[numbers stations](../signals-and-defence/signals-intelligence.md#numbers-stations-15-dec-2026) (SV67) · [faction attacks](../world/faction-attacks.md) (SV51, SV65, SV80, SV83) ·
[keeping the F-35B](../aircraft/vehicle-f35b.md#keeping-the-f-35b-her-ground-her-upkeep-her-pilot-and-her-wreck-23-dec-2026) (SV34, SV41) · [attack runs](../archive/aircraft-attack-runs.md) and
[airmanship](../archive/airmanship.md) (SV39, SV41) · [world industry](../world/world-industry.md) (SV53, SV54, SV73, SV81) ·
[settling people](../world/settling-people-with-clients.md) (SV52) · [places that sleep](../world/places-that-sleep.md) (a far place's caskets need
power in its ledger) · [rooms that close](../archive/rooms-that-close.md) (SV38) · [the colony gazette](../mail-and-data/colony-gazette.md) (SV56) ·
[the living economy](../world/living-economy.md) (SV55, SV75) · [trade stock](../world/trade-stock.md) (SV58, SV76) ·
[working boats](../boats-and-submarines/working-boats.md) (SV40) · [life on the air](../archive/radio-life-on-the-air.md) (SV57, SV59) ·
[machine noise](../archive/radio-machine-noise.md) (SV10) · [the computers kit](../mail-and-data/computers-kit.md) (SV13, SV17 to SV22) ·
[the strategic submarine](../boats-and-submarines/strategic-submarine.md) (SV8, SV46) · [triage](../archive/triage.md) (SV28) ·
[huge radio telescopes](../archive/radio-huge-telescopes.md) (SV61) · [standby power](../archive/standby-power.md) (SV25). The two
records under "Settled by the owner's answers" carry a line too.

**Linked from [D'thorga Genomes](../medical/genomes.md)** (29 Dec 2026, design only): the genome file is part of a sleeve's logbook (SV26; GN16). Sleeves bred for the job (SV34)
are taken further by a sleeve from one's own file and an edited embryo (GN42, GN43). Wearing their face (SV68) may start from a scan
or a heard file (GN35, GN48), still under card `sv-spies`.
**Care for scanning sickness joins SV27** (the owner's card `gn-sickness-care`, 29 Dec 2026: "Soften it, never shorten it"): when sleeve shock's care is planned (sketch slice
`sv-s10`), the same piece of work eases what scanning sickness does to a person and leaves its length alone, the game's and Altered Carbon's own alike, so the brake on scans holds (GN6).

### Thought through ahead [A]

- **Their mod updates, or its author goes quiet.** Every tie is optional, in its own tie-in folder, looking their code up by name. A
  patch that exists only because they offer no data hook gets a row in the patch watch when it is built.
- **The next mod that moves minds or copies people.** Anomaly's duplicates already do. The "who is this person" service is written
  game-free, with their mod as one answerer, so a second such mod is a row and not a rework. **What another game needs:** its own
  answerer, nothing else.
- **A player without their mod sees none of this; a player without ours is untouched.**
- **Removal from a save.** SV13 and SV17 would hold people in our data. Each says what becomes of them before it is built.
- **Secrets.** A stack is a file of what a person knew. Every row that moves one (SV13, SV15, SV16) says who could read it.
- **Speed.** Casts and backups are few and change slowly; no row ticks for every pawn. SV3 reads a figure the link already has.

## The owner's answers (27 Dec 2026)

All nine cards were answered in D'thorga Companion the day they were asked [O]. Every option offered is kept here, the chosen one first.

| Card | Chosen | Not chosen | What follows |
| --- | --- | --- | --- |
| `sv-first-steps`: which ideas are planned first | **All six picks, each planned** | The checks only · The checks and the standby battery · None for now | **A go to plan, not to build** [A: read from the option's words]. The checks (`sv-s1`) are done, [below](#the-checks-run-on-27-dec-2026-sv-s1); each other pick is planned, then asks for its own go |
| `sv-cast-road`: may a cast take a second road over our links | **A second road** | Keep the no · Ours replaces their range | SV1 to SV3 and SV12 may be planned. Their signal and range stay theirs. The "no" of 27 Nov 2026 in [radio ties](../radio/radio-ties-with-other-mods.md#argued-against) is replaced |
| `sv-mind-size`: how large a mind is, as a file | **About 2 TB, authored** | About a petabyte · No size, only a time | **The owner's reason for the player: "We'll do it under the guise of future compression technologies or something ^ ^"** The text players read says so, in the world's own words; the real petabyte stays here as the yardstick |
| `sv-backup-loss`: what a person restored from a backup has lost | **Skills and memories** | Skills gained · Nothing | They are who they were at the copy; others remember the days they do not |
| `sv-freight-left-behind`: the one left behind when a mind is sent | **Kept until the copy is proved** | Erased at once · The player chooses each time | The original sleeps until the far end confirms, then is erased. A failed link never costs a person |
| `sv-their-goods`: do our merchants and towns stock their goods | **No** | Yes, by tag | SV58 is dropped. Our tables never name their goods |
| `sv-spies`: do these ideas open spies, left for later in DY6 | **Yes, as sketches only** | Not yet | SV67 to SV72 stay as ideas and may be planned. Nothing of them is built without the owner's go, and DY6's other subjects stay left for later |
| `sv-done-to-you`: raiders who take the colony's stacks | **Under "Others deal as you do"**, which starts off | A setting of its own, off · Never | SV83 adds no setting |
| `sv-stack-under-water`: a stack in a flooded compartment | **It keeps** | It spoils after a time · It is lost | A stack is sealed. In LS23's table a kept mind is a kind that water does not spoil |

**Not asked again**, as the owner answered them for dealings on 24 Dec 2026: a setting for each dark act; cruelty wins on speed;
"Others deal as you do" starts off; a dependency that kills only by the player's explicit order.

## The checks, run on 27 Dec 2026 (`sv-s1`)

Read from the owner's saves and from both mods' code [C]. **Nobody in any of the 41 saves has been resleeved or copied, or was needlecasting
when it was saved** (PG0 of 19 Oct to PG10 of 27 Dec 2026; the colony's days 1,104 to 1,279). So what SV23 says is the code's word,
**not seen in a save**; [how to see it](#how-to-see-sv23-in-play) is below. **Two days later one was casting** (29 Dec 2026, PG15 and two autosaves), and
loading an autosave ended the cast: their fault, mended for us by D'thorga Patches 0.69.0 ([row 36](../temporary-patches.md)). PG10 holds 105 people with a stack, 26 loose stacks and four sleeves, **fully
grown** and waiting in their gestators.

**How the saves were searched**, so it can be done again: a mind's group with a living holder beside an old dead body (which the game
tidies away in time and the save then writes as `null`, so a `null` counts too), copies, sleeve shock, a needlecast under way, and a
mind in a body with a grown sleeve's gene. The last found only people of other factions, who are made that way. A made-up save with
two resleeved people was caught both times.

| Row | Answer | What was found |
| --- | --- | --- |
| **SV23**, what follows the mind | **A fault, once somebody is resleeved** | The person takes the sleeve's ID number, and nothing tells our records. **Lost**: the radio licence and its callsign (a new callsign is issued), the searched and keepsake marks, a copy's own papers, and hours of practice. **Ended**: live correspondences, closed because the old body is dead. Their mod moves relations, thoughts and tales itself. A needlecast has the same effect while it lasts, and it ends by handing each body its own mind back |
| **SV24**, empty sleeves counted as people | **No, with one exception, mended in D'thorga Framework 0.914.1** | A sleeve belongs to no faction (all four in the save, and set so in their code), so our colonist lists, triage, care, vitamin D and the gazette never count one. **The exception: a vehicle's litter** takes a downed stranger who is no enemy (`LitterService.IsStrangerInNeed`), and an empty sleeve on the ground is exactly that. An ambulance could collect one as a casualty. **Since 0.914.1 it passes over an empty body**, asked in one place (`EmptyBodies.IsEmpty`, by their mark `AC_EmptySleeve`); the player may still order one carried. **A correction** [C, not seen]: the game's own rescue makes any stranger carried to a bed the colony's guest, a sleeve too, and from then on our triage and care count it as one. So the litter asks it of everybody, not of strangers alone; triage and care are left as they are, since a hurt sleeve is worth tending [A] |
| **SV38**, a death inside a closed room | **Safe at the death; one way to lose a person later, mended in D'thorga Framework 0.914.1** | An ordinary stack stays in the body, and the game puts the body in the same ledger. But **when a body has dried out completely, their mod drops the stack at the body's place on a map, and in a closed room there is none**: the stack is made, set down nowhere, and the person is gone with no message. One of our paths aged bodies while still off the map: `RoomLedgers.SetAshore`, when a room's host is gone. **Since 0.914.1 it sets the dead down before it ages them**, and sets down whoever lies in a building it cannot pack (a casket, a grave), who used to go with it. Opening a room is safe, since it sets things down before it ages them. An archotech stack, or a neck destroyed off the map, is lost the same way |
| **SV57**, news of a death | **They agree** | Our patch on that method only notes who died, and always clears up after itself, even when theirs stops the thoughts. A death with a stack kept gives no grief on either side; a stack destroyed gives it later through the same method |
| **SV60**, the voice synthesizer on the air | **It works through social impact alone** | Our radio asks only whether a person can talk at all. Bargaining by radio reads the game's negotiation and trade figures, where Talking counts for no more than 100%: the implant helps a damaged voice there and does nothing for a sound one |

**Who would lose something today** (PG10): three living colonists have a stack, and each has all three of a licence, hours and
letters. Barrera has the callsign PRR7LAX, 249 hours on the air and 2 correspondences; Camxosño Abanqueiro PRR7AY, 57 hours and 2;
Phobos Aryn'dythyrn D'thorga PRR7JV, 153 hours, about 100 at the C-17 and 15 correspondences.

**One more from the code** [C, not seen]: while a colonist needlecasts, the far body joins the player's faction and their own body stays
in the colony, so **our colonist lists count them twice until the cast ends**.

### How to see SV23 in play

Saya Lisitsin's stack is in a stack cache, with 3.7 hours at the Roadrunner and 0.5 on the air still kept under the old body's number,
and four grown sleeves are waiting. So the test is one operation:

1. **Save under a new name first**, so there is a "before" and a way back.
2. Open one of the four gestators and let a colonist carry the sleeve to a bed.
3. Eject Saya's stack from the cache, select it, press **Implant stack** and choose the sleeve. Let a doctor operate.
4. Save again under another new name. That save answers SV23 for hours: they stay under the old number, and the new body has none.

**Saya has no licence and no letters**, so those two need somebody who has: Barrera, say, on a save that is **not kept**, since taking a
stack out kills the body. Until SV23 is mended, a real resleeving of any of the three above costs them all of it.

### Their next version

Their public source was changed from 5 November to 24 December 2026; the installed build is of 29 October. Read, not run [C]:

- **SV23 stays**: a mind restored to a sleeve still takes the sleeve's number.
- **The hook changes**: `ModCompatibilityEntry` moves to a new assembly and namespace, `PawnSnapshot`, and `SetData` takes a second
  argument, so anything of ours built on today's shape breaks when it ships.
- **It gains our own split**: separate calls for what belongs to the body (`FetchBodyData`, `SetBodyData`), and a flag for a restoring
  that must not touch anything outside the person.
- **Its list of mods is still private**, so joining still needs a by-name lookup, or the author's agreement to add a way in.
- **So `sv-s2` is best built on our own service first** [A], with a thin tie to their hook made against whichever version is out.

**What each means for the plans:**

- **`sv-s2` (one "who is this person") now has its reason.** It is planned beside the six picks [A], since SV23 is the fault the first pick was for.
- **Two small faults of ours, mended on 28 Dec 2026** (D'thorga Framework 0.914.1): `SetAshore` sets the dead down first and ages them after, and
  a litter passes over an empty sleeve. **Any plan that asks whether a body is empty uses `EmptyBodies.IsEmpty`**, never a second question.
- **For `sub-ls-s4`**: open a wreck's compartment as a room is opened, setting her dead down before their bodies are aged. The note is in
  [her loss record](../boats-and-submarines/strategic-submarine-loss.md).

## Sources

Each was read as a search excerpt on 27 Dec 2026; **the papers themselves were not opened**, so check a figure at its source before
any of it reaches a player. Nothing here implies its authors endorse our use.

- **About 10 bits a second of human throughput, against about a billion gathered by the senses:** Jieyu Zheng and Markus Meister,
  California Institute of Technology, ["The unbearable slowness of being: why do we live at 10 bits/s?"](https://pubmed.ncbi.nlm.nih.gov/39694032/),
  *Neuron*, 2025.
- **About 875,000 bits a second from a guinea pig's retina:** Kristin Koch and others,
  ["How much the eye tells the brain"](https://pmc.ncbi.nlm.nih.gov/articles/PMC1564115), *Current Biology*, 2006. The figure of
  about 10 million for a human eye is the press coverage's scaling by cell count, **not confirmed in the paper**.
- **One cubic millimetre of human cortex: 1.4 petabytes of pictures, about 150 million synapses:** Alexander Shapson-Coe and others,
  ["A petavoxel fragment of human cerebral cortex reconstructed at nanoscale resolution"](https://pmc.ncbi.nlm.nih.gov/articles/PMC11718559/),
  *Science*, 2024. **"About a petabyte for a whole mind" is our ballpark** [A], not theirs.
- **Delay in remote surgery:** the 2001 transatlantic operation ran at about 150 ms; simulator work at the Nicholson Center
  ([its summary](https://www.adventhealth.com/adventhealth-nicholson-center/blogs/inside-look-making-telesurgery-feasible-and-efficient))
  calls 0 to 200 ms safe, 300 to 500 usable and 600 and over unsafe; [a review](https://pmc.ncbi.nlm.nih.gov/articles/9923406)
  gives other limits, from 100 to 500 ms. The three bands of SV3 are ours [A], drawn from these.
- **Distress beacons:** the International Telecommunication Union's
  [Recommendation M.633](https://www.itu.int/dms_pubrec/itu-r/rec/m/R-REC-M.633-1-199006-S!!PDF-E.pdf) and the United States'
  [NOAA SARSAT pages](https://www.sarsat.noaa.gov/emerbcns.html).
- **Growing a body outside one:** Emily Partridge and others, the Children's Hospital of Philadelphia,
  ["An extra-uterine system to physiologically support the extreme premature lamb"](https://pubmed.ncbi.nlm.nih.gov/28440792/),
  *Nature Communications*, 2017: lambs kept growing for up to four weeks. A sleeve grown whole in 19 days is fiction.
- **Not yet sourced** [unverified]: flight recorders' survival and their pinger (SV40, SV41); cryopreserving organs (SV33);
  hostages given to seal treaties (SV50).

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): **a question SV17 to SV22 had not met**: a round of joint research counts only bench work by the colony's people, so research done by a stored mind would count as "progress from elsewhere" and never be sent. **Answered** [O, card `rw-stored-mind-round`, 29 Dec 2026: "It counts, as a person's"; not chosen: as machine help, at half, not at all]: a mind is a person (SV84) and a copy is its own person (SV87), so a stored mind's research is bench work in a round and is sent, each copy's as its own; the 40% a town may do still holds. Slice `sv-s9` no longer waits on the card, and its plan must have `JointResearch.Count()` count a stored mind [A].

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (27 Dec 2026):** nothing in the game is built. The owner answered all nine cards ([the answers](#the-owners-answers-27-dec-2026)): **all
six picks may be planned**, each then asking for its own go: five have it since 28 Dec 2026 ([the plans](altered-carbon-plans.md#the-owners-answers-28-dec-2026)). The first, the checks (`sv-s1`), is done
([what they found](#the-checks-run-on-27-dec-2026-sv-s1)). Rows SV1 to SV83; the list is `config/designs/sv.json`. No setting is added, removed or changed.

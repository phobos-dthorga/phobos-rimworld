# Electronic warfare for every aircraft and vehicle: the Prowler's jamming meets the radio (27 Nov 2026)

**Status (30 Dec 2026):** mostly built. **Built:** jamming as radio noise, pods, the Prowler's bands, jammed calls, flying relays,
direction finding, hopping and spark noise (EW1 to EW7, EW9 to EW12, EW18, EW23, EW25). EW13, EW15, EW17 and EW24 in part. **Not
built:** EW8, EW14, EW16 and EW19 to EW22. **Waits on:** the owner's word; what is left of EW15 on `si-s12`.

**A research record.** The owner, 27 November 2026: "I would especially like to make the Prowler aircraft and any knock on effects
that come from it a part of all other aircraft and perhaps vehicles too", as "strictly a research and record purview"; and, on
reading the plan, of a detailed radar simulation: it "doesn't have to be planned in detail yet, just that it exists as a possibility
in the next several slices away".

It is one of two records written together; the other is [radio ties with the game's and other mods' things](../radio/radio-ties-with-other-mods.md)
(rows RT1 to RT18). It builds on [the EA-6B Prowler in the fold](../archive/ea6b-prowler.md), [air-defence tie-ins](air-defence-tie-ins.md),
[autonomous vehicles by radio](../archive/autonomous-vehicles.md) and [radio visuals](../archive/radio-visuals.md).

How to read it: **[C]** read from code, **[D]** from a Def as patched, **[d]** from a description only, **[inferred]** the agent's
reading, **[authored]** a figure we would make up and label, **[unverified]** a real-world claim with no source read for this record.
**Kind**, **risk** and the four questions are as in the other record.

## Read this first

- **Jamming never reaches a radio today.** The Prowler's field and the Busbar's jammer mast live in `JamFields`
  (`src/PhobosFramework.Vehicles/Service/JamFields.cs`), and blind two things only: a vehicle's `radar` and `warningReceiver`
  (`Rules_VehicleSystems.xml:396-399`). The radio has no jamming, direction finding, interception or decoys anywhere in its code.
- **An enemy Prowler never jams.** The only code that gives a Prowler a spot to jam is the player's own targeting button
  (`EA6BProwler.Jammer.BeginJamTargeting`, decompile line 3486 [C]); nothing does it for another faction's jet. So "their fields jam
  the player's systems", as our Framework 0.225.0 built it, has nothing to set it off but a Busbar mast in other hands.
- **The Prowler's own field and ours disagree on whom they hit.** Its field hits everything that is not its own faction, allies and
  neutrals included [C]; `JamFields.Covering` hits hostile factions only [C]. Neither is wrong; a design must say which it follows.
- **Aircraft have no radio bays.** The voice radio, repeater, Morse key and remote kit bays exist only on land vehicles
  (`Loadouts_Default.xml:362-442`). Every aircraft with our systems does get a radio comp at start-up, switched off for want of a
  kit to fit (`VehicleRadios.cs:60-67` [C]).
- **A correction to the Prowler record.** It says "a radar jammer floods radar frequencies". The real pods are fitted by band, and
  **their three lowest bands cover our radio bands**: band 1 is 64 to 150 MHz (our 2 m band is at its top) and band 3 is 270 to
  500 MHz (our 70 cm band is inside it) (Wikipedia, "AN/ALQ-99", citing Teal Group, 2022). So the honest split is by which bands a
  jet carries, not "radar jammer" against "radio jammer" (row EW4).
- **Local noise is not scaled to a mode's bandwidth** (`NoiseFloor.cs` [C]): Morse's narrow filter earns it nothing against a nearby
  noise source today. Jamming as noise needs that put right first (row EW2).
- **A link between world tiles hears no local noise at all** (`LinkBudgetService.EvaluateWorld` [C]: a quiet floor at each end). A
  jammer on a map would not touch a call leaving it (row EW3).
- **No public figure was found for a jamming pod's radiated power.** Every power figure for a jammer in this record is authored.
- **The Dead Man's Switch Expedition has its own electronic warfare**: a jammer station with a world-map ring, a control component
  with rules of engagement, and a rule that switches off the player's own comms console while their jammer runs
  (`DMSE.MapComponent_EWControl`, `DMSE.CompJammer.BlocksCommsNow` [C]). Ours must sit beside it.

## What exists today

| Piece | What it does | Where |
| --- | --- | --- |
| The Prowler's field (the author's) | Sent to circle a spot, the player's jet jams up to 44 cells: automated turrets shut down (one in four) or fire badly and cannot aim at aircraft; shields drop; powered buildings flicker; mechanoids slow and are stunned now and then. Only fuel is spent | `EA6BProwler.Jammer`, `MapComponent_ProwlerJammer` [C] |
| Jam fields (ours) | Any registered field blinds the radar and warning receiver of hostile vehicles inside it; read at most once a second per map | `JamFields.cs`, `JamFieldRule.cs` |
| ICAP II and III | Widen the Prowler's field by 10 % and 25 % | `Fittings_EA6BProwler.xml` |
| Self-protection pod | Automated turrets miss the carrying aircraft 30 % of the time; world-map air defences hit less and lock more slowly | `EcmPod.cs`, `Fittings_EcmPod.xml` |
| Busbar jammer mast | A field of 18 cells for 800 W of the set's output, whenever it is set up and running; no switch | `UpgradeTree_GeneratorSet.xml`, `CompPhobosGeneratorSet.cs` |

All of it is built (rows 342 to 345 of the test pass).

## The main idea: jamming is noise

Every contact the radio makes is one sum (`LinkSheet.cs`): **margin = received signal − noise floor − what the mode needs**. A jammer
is one more thing in the noise floor at the receiving end:

```mermaid
flowchart LR
  J["A jammer: its power, its bands, its place"] --> N["Noise at each radio's place"]
  G["Colony machines"] --> N
  T["Thermal noise"] --> N
  N --> L["The link budget: one sum for every contact"]
  L --> P["Picture link: falls first"]
  L --> V["Voice"]
  L --> C["Vehicle control"]
  L --> M["Morse: falls last"]
```

Because one service decides every contact, **nothing that rides a link needs code of its own to be jammed**. That is the knock-on
the owner asked for, and it costs one term.

**It also settles an older note.** [Radio stations](../archive/radio-stations.md) says jamming "would take channels away". The radio's rule is
that channels are capacity, never physics; so jamming is noise in the link budget, and the ledger is left alone.

### A worked example

All four jammer figures are **authored**, chosen to show the shape; the sums are the radio's own free-space rule.

| Step | Figure |
| --- | --- |
| A jammer of 100 W, spread evenly over the whole 2 m band (4 MHz) | 50 dBm in all; **24.9 dBm in one 12.5 kHz voice channel** |
| At a station 500 m away, on 146 MHz (path loss 69.7 dB) | Jamming arrives at **−44.8 dBm** |
| The station's floor with no jamming (thermal, noise figure 8 dB) | −125.0 dBm: the jammer raises it by 80 dB |
| A 5 W hand-held 50 m from that station (path loss 49.7 dB) | Arrives at −12.7 dBm: 32 dB over the jamming. **Voice needs 12: it gets through** |
| The farthest that hand-held can be and still be heard | **About 500 m: as far as the jammer itself is** |
| The same by Morse, once row EW2 is built (23 dB better) | About 7 km |

The rule of thumb that falls out, for a jammer and a radio of like power: **you get through to anyone nearer than the jammer is**.
A stronger jammer shrinks that circle and an amplifier grows it. This is what "burn-through" means, and it needs no rule of its own.

### What falls first

From the modes the radio ships (`Modes.xml`), against wideband noise and with EW2 built:

| Mode | Carries | Against voice |
| --- | --- | --- |
| Picture (50 kHz, needs 15 dB) | A remote vehicle's camera; remote guns | 9 dB worse: **falls first** |
| Voice (12.5 kHz, needs 12 dB) | Hand-helds, advice, calls | The yardstick |
| Control data (12.5 kHz, needs 6 dB) | Driving a vehicle from a station | 6 dB better |
| Morse (500 Hz, needs 3 dB) | The Morse key | 23 dB better: **falls last** |

So a jammed remote truck loses its picture, and with it its guns, before it loses its steering; and a station with a key still
reaches a convoy that voice has lost.

## Part 1: jamming reaches the radio

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| EW1 | **A jam field is a noise source** | Each field gains a power, a spread and a list of bands, beside the radius it keeps for turrets and radar → the radio's noise snapshot takes it in at every radio's place | **Lets** a jammer cut what an enemy's links carry, and a strong, close link ride through. **Stops** remote driving, pictures, calls and relays inside a strong field. **Changes** where stations, relays and cable go. **Noticed by** everything in the table under Part 2, the lost-link letter (a new reason: jammed), the link sheet (a "jamming" line) and the waterfall picture (a bright band) | C#. The join is the open question below. Jammers are few (none to three on a map); each is one more source per radio end per pass | **Moderate**: links fail, a truck may be stranded; nobody is lost, and the link sheet shows it coming. A setting, on. **Take first** |
| EW2 | **Local noise scaled to each mode's bandwidth** | A source's level becomes a level per hertz → Morse hears 14 dB less of it than voice, a picture 6 dB more | **Lets** the Morse key ride through noise as it should. **Stops** nothing. **Changes built behaviour**: Morse near a generator gets better, a picture near one gets worse. **Noticed by** every link near a noise source | C# in the physics library, with its rule tests. No cost at run time | Low. **Chosen by the owner (card 3): yes, scale it.** Take with EW1 |
| EW3 | **Jamming on links between world tiles** | Each end's quiet floor gains the jamming at that end: a jammer on its map, a world-map jammer ring over its tile, an aircraft jamming overhead | **Lets** a base be cut off from the world, ours or theirs. **Stops** calls out of a jammed place. **Changes** the worth of a relay outside the jammed ground. **Noticed by** convoys, advice, medevac | C#. Worked out only when world reach is, never per tick | Moderate, under EW1's setting. **Take after EW1** |
| EW4 | **Which bands a jammer covers** | The Prowler's pods by band. The simple form: a choice on the player's jet between radar, radio, or both at half strength each [authored]. The ICAP III suite adds radio jamming without giving up a pod: the real jet carried a separate communications jammer, the AN/USQ-113 (FAS; its bands and what it jammed were not on the page read, so the detail is **[unverified]**) | **Lets** the player choose what to blind. **Stops** having both at full strength. **Changes** a sortie's plan. **Noticed by** the defenders | A button on another author's jet, from our tie-in (`PhobosPatches.Prowler`), and a grant on the ICAP III fitting. Read on each field refresh | Low. **Take with EW10** |
| EW5 | **Does our own jamming drown our own radios?** | The noise either reaches every radio in its bands, or only hostile ones as fields do today | **Lets**, if it does, a real cost: a mast running beside our own remote trucks cuts them too. **Stops** leaving a jammer on without thought. **Changes** the mast and the jet into things to switch. **Noticed by** our own net | None beyond EW1 | **Chosen by the owner (card 2): yes, noise is noise.** Our own radios in its bands suffer too, so the mast and the jet need a switch (EW11, EW4). The Dead Man's Switch Expedition already does this to its owner's comms console |

**The join (agent's default, for the owner to revise).** `JamFields` lives in the vehicle framework's assembly, which needs Vehicle
Framework; the radio's core must not name it. Two ways:

| Way | What moves | For | Against |
| --- | --- | --- | --- |
| **A noise seam in the radio's core** (the agent's lean) | The radio gains one registration point for noise that is not a colony building; the `PhobosRadio.Vehicles` tie-in feeds it from `JamFields` | `JamFields` stays put; the same seam serves vehicles' engine noise (EW25) and other factions' buildings | One more seam to keep stable |
| The field list moves to the Framework's core | `JamField` and its registry leave the vehicle part | Any mod of ours can read fields | The list holds vehicles today; it would have to stop naming them |

## Part 2: what follows with no code of its own

Each of these already rides the link budget, so EW1 reaches it at once:

| What | What jamming does to it | What already handles it |
| --- | --- | --- |
| A vehicle driven from a station | The link is lost | Its lost-link choice (hold, by default) and letter |
| Its picture, and its remote guns | Lost first, 15 dB before control | Guns fall silent with no picture, unless "Remote guns fire on their own" is on |
| A base turret linked by its own radio | It stops firing | The same rule. **A turret linked by coax is untouched**: cable earns its cost |
| The mech control link fitting | The link is lost | The fitting's own lost-link text |
| A convoy's reach home; advice, the Elmer, medevac, radio friends | No call (with EW3) | Each already explains why there is no contact |
| A relay chain | The worst hop decides, so one jammed relay breaks it | The chain search tries another route |
| Morse | Gets through where voice cannot (with EW2) | The Morse fall-back |
| Marking for artillery | Refused to an aircraft that marks (RT4 of the other record, Radio 0.601.0). A spotter on the ground asks no link | "Its radio is jammed", on the greyed button and in its pane |

Each needs only its "why" to gain a line for jamming, so the player is told the cause and never left to guess.

## Part 3: aircraft carry radios

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| EW6 | **Radio bays on aircraft** | The aircraft loadout gains the voice radio and repeater bays the land base has; the fittings accept aircraft | **Lets** a crew stay in touch and an aircraft carry the kits. **Stops** nothing. **Changes** little by itself; it is the door for EW7 to EW9. **Noticed by** the net and the ledger | XML: part roles on the aircraft base, `kinds` on four fittings. One more radio per fitted aircraft in the pass | None. **Take: everything else in this part needs it.** Real aircraft radios work other bands; ours would keep the radio's two (an authored simplification, to be labelled) |
| EW7 | **An aircraft is a flying relay** | An aircraft with the repeater kit is a relay node while it circles a map, flies between tiles, or holds over a tile on the world map | **Lets** one aircraft do the work of a chain of masts, over mountains, for as long as its fuel lasts. **Stops** nothing. **Changes** aircraft into peacetime workers, and fuel into radio cover. **Noticed by** convoys, medevac, every link it carries, and anyone hunting it | C#: a relay source in the vehicle tie-in (`RelayNodes.Register` exists). World reach is worked out again when the aircraft changes tile, not each tick; one holding over a tile is as cheap as a mast | Low: the risks are the aircraft's own (fuel, air defence). **Take second in this part** |
| EW8 | **Height, roofs and rock** | An airborne radio or jammer is above every wall, so only the roof over the other end counts; a ground jammer's noise is cut by the walls and rock in its way | **Lets** a cave base shrug off a ground jammer, and a jet reach what a truck cannot. **Stops** nothing. **Changes** the choice between a jamming truck and a jamming aircraft. **Noticed by** the coverage picture | C#. **The costly part**: a walk across the map per ground jammer per radio end per pass. The cheaper form, and the agent's lean: for an airborne source read only the receiver's roof; for a ground one walk only inside its radius | Low. **Take with EW1 in its cheap form**, and measure |
| EW9 | **A crewless aircraft asks a real link** | The optionally piloted kit's "data links" are words only today → a round flown with no crew needs a control link, through a station or a relay chain | **Lets** radio cover decide how far a crewless aircraft may go. **Stops** flying one beyond it. **Changes** relays into its road. **Noticed by** the fleet board, the letter on a lost link | C#, in the round's rule; asked at each leg | **Moderate**: with its autopilot it holds its course to the next stop rather than falling. A setting, on. **Ask** |

**How far a flying relay sees.** The radio's own horizon rule is 4.12 km times the sum of the square roots of the two heights in
metres (`Propagation.cs`). A 20 m mast sees 18 km over flat ground. An aircraft at 3,000 m sees **226 km**, and 239 km to a 10 m
mast: at the rules' 1,000 m to a world tile, about 240 tiles. At 200 km a 25 W vehicle radio still has more than 30 dB to spare on
voice (path loss 122.5 dB). **So the horizon, not power, is what an aircraft buys.** Radio amateurs know the effect from repeaters
flown on balloons and the cross-band repeater on the International Space Station **[unverified: from the agent's memory]**.

## Part 4: every aircraft and vehicle as a carrier

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| EW10 | **A radio jamming pod for any aircraft** | A fitting on the pylon the self-protection pod uses (one or the other), with a power, its bands and an electrical load while airborne | **Lets** any aircraft jam radios, not only the Prowler. **Stops** carrying it with the self-protection pod. **Changes** a strike's escort. **Noticed by** whoever is under it | XML for the fitting, C# for the field source. It must grant something or the fitting's own check refuses it (`FittingDefs.cs:182-184` does not count a jam figure alone) | Low. **Take after EW1** |
| EW11 | **The Busbar mast: bands, a switch, and watts that mean something** | The mast's 800 W becomes radiated power through the radio's own rule (draw = power ÷ efficiency × duty); it gains radar, radio or both, and an off switch | **Lets** the truck choose what to jam and when. **Stops** jamming with nobody deciding. **Changes** the mast from scenery into a tool. **Noticed by** our own net if EW5 says so | C# and XML in the vehicle framework. The 18-cell radius stays for radar; for radios the sums decide | Low. **Take with EW1**: it is the jammer the player already owns |
| EW12 | **A direction-finding set** | A fitting for any aircraft or vehicle, and a station upgrade: it gives a bearing to each emitter in reach; two bearings from two places make a fix, which lifts the fog on that spot | **Lets** the player find the jammer, radar or uplink to kill first. **Stops** nothing. **Changes** scouting before an assault. **Noticed by** the map (fog lifted), a letter, and [radio visuals](../archive/radio-visuals.md) RV14 | C#. Runs only while a set is on and something emits: one bearing per emitter per set per pass | None. **Take: it gives every emitter in this record a reason to matter** |
| EW13 | **Anti-radiation missiles seek real emitters** | The Prowler's missile picks any enemy turret nobody mans (`IsEnemyTurret` [C]), emitting or not → emitters also count: a running radar, a jammer, an uplink | **Lets** the missile do what its name says. **Stops** nothing if we only add targets. **Noticed by** the defenders | A hook into another author's targeting | None to the player. **Ask**, as AD5 was: it changes his targeting. The agent's lean: add targets, never take any away |
| EW14 | **Jamming kit for any truck** | The Busbar's mast as a fitting, for any vehicle with our systems and a generator to feed it | **Lets** other authors' vehicles jam. **Stops** nothing. **Noticed by** other factions, who may field it (the three cases below) | XML and overlay art | Low. **Later**: it needs art, and the Busbar is enough to learn from |
| EW15 | **We can be found too** (jammers built in Radio 0.327.0; radars and stations in Radio 0.336.0, as RD17) | Our stations, radars and jammers are emitters; the stronger and the longer on air, the easier to find. The player's answers: a radio-silence switch, low power, a decoy (The Dead Man's Switch's decoy transmitters could stand in as false emitters) | **Lets** silence be a tactic. **Stops** transmitting at full power for nothing. **Changes** when to talk. **Noticed by** raiders with the means to hunt a signal | C#, and enemy behaviour that does not exist yet | **High**: a station or its operator lost. Off by default. **Record only for now**: it is the design's "operational security", and wants its own record |

**What emits, for EW12, EW13 and EW15:**

| Emitter | Whose | Read from |
| --- | --- | --- |
| A jam field's source | The Prowler; a Busbar mast; other mods' jammers (EW21) | `JamFields`, which already knows each field's source |
| A fire-control or search radar | The Dead Man's Switch Expedition | Its public list (`MapComponent_BVRCombat.fireControlRadars`, per [air-defence tie-ins](air-defence-tie-ins.md)) |
| A vehicle's radar | Any vehicle with our systems, raiders' included | Our avionics |
| A radar building | Ours, a town's battery's, a hostile radar station's | `SendingBuildings`, in the one list of emitters (Framework 0.944.0) |
| An uplink, while it calls | The Dead Man's Switch | EW18 |
| A station or a relay, while it transmits | Ours | The net's last pass |

## Part 5: the other side

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| EW16 | **Raiders' Prowlers jam** | A hostile Prowler over the map is given a spot to circle (the jam spot is a public field, and the orbit a public method [C]); the author's whole effect then falls on the player, with our radio noise on top | **Lets** a Prowler in a raid be the threat its name promises. **Stops** trusting automated defences under one. **Changes** air defence from optional to wanted. **Noticed by** the colony's turrets, shields, power and radios | A tie-in beside the author's code, in `PhobosPatches.Prowler`. One choice of spot when the jet arrives | **High**: turrets shut down and power flickers in the middle of a raid. A setting, **off** by default: **chosen by the owner (card 4)**. It is an addition to the author's design, not a fix; whether Prowlers come in raids at all was not checked |
| EW17 | Raiders carry radios | A raid from an industrial faction or later has a net, as one figure, not as radios on each raider | **Lets** our jammer do something to a ground raid. **Stops** nothing. **Changes** little unless the effect can be seen | C# against the game's raid behaviour | Low. **Weak as it stands**: without a visible effect it is depth nobody sees. EW18 to EW22 are the concrete forms |
| EW18 | **Jam the call** | The Dead Man's Switch's reinforcement uplink and fire support uplink (`CompAlertEffector_CallBattleGroup`, `_MortarStrike` [C]; since its update of 10 Dec 2026, Fortified's `CompAlertEffector_RaidWave` and `_AirSupport`, Radio 0.395.0) → inside our radio jamming, the call does not go out | **Lets** a jammer earn its place on an assault: jam the uplink, or kill it, before the alarm. **Stops** nothing of the player's. **Changes** how a defended base is taken. **Noticed by** that base's faction: no battle group, no mortars | A postfix on `Fortified.CompAlertEffector.CanFire`, narrowed to the two kinds that call out; nobody else patches it (`query-patches.py who`, 27 Nov). One lookup when an alarm fires | None to the player. **Take: the best row here for the world noticing.** Their own text already lets the call be stopped by cutting power or by EMP, so it fits their design |
| EW19 | Mech drop beacons and ammo beacons | Royalty's `MechDropBeacon` and Combat Extended's ammo beacon → a jammed beacon's delivery waits | **Lets** a jammer buy time against a cluster. **Stops** nothing. **Noticed by** the cluster | Hooks on two comps | None. **Maybe, small** |
| EW20 | Mech command under jamming | A hostile field over the player's mechs → command falls back to the game's 24.9 cells (only if row RT15 widened it) | **Stops** command at a distance under a field | None beyond RT15 | Moderate. **Only with RT15** |
| EW21 | **Other mods' jammers feed our fields and our noise** | Vanilla Gravship Expanded's enemy and mechanoid signal jammers (55.9 cells [C]) and ancient signal jammer; The Dead Man's Switch Expedition's jammer station (a world ring of 8 tiles) and its comms-jammed rule; Royalty's EMI dynamo → each registers a field and a noise source | **Lets** an enemy base with a jammer blind our radar and radios, and gives EW12 something to find. **Stops** easy radio use beside one. **Changes** which building to destroy first. **Noticed by** our whole net on that map | C# by name in a tie-in, one small source each | Moderate, under EW1's setting. **Take after EW1**, one mod at a time |
| EW22 | Drones lose their link | The Dead Man's Switch's drones and platforms, Odyssey's drones → inside hostile radio jamming a remotely flown drone idles or falls | **Lets** a jammer answer a drone swarm. **Stops** our own drones under theirs. **Noticed by** both sides | Hooks; their drone code was not read | Moderate. **Ask, and read first**: strong flavour, unknown cost |

### Other factions' vehicles

The vehicle rules ask every mechanic what it does in three cases:

| Mechanic | In a raid on us | Parked at a base we attack | Captured |
| --- | --- | --- | --- |
| Jam noise (EW1) | Their jammer raises our noise; ours raises theirs if they have radios (EW17) | A set-up Busbar with a mast jams us already, for radar; it would for radios too | Ours, with its fittings |
| A jam pod or mast (EW10, EW14) | Fitted by tech level, as the ICAP suites are | Parked with its fittings | Kept |
| Radio bays and the flying relay (EW6, EW7) | Nothing: they join no net of ours | Nothing | Usable once fitted |
| A direction-finding set (EW12) | Nothing until EW15 gives them a use for it | Nothing | Usable |

Cost with several on a map: a vehicle with no jammer running adds nothing; each running jammer is one field and one noise source.

## Part 6: resisting jamming

| # | Row | What it is | Lean |
| --- | --- | --- | --- |
| EW23 | **Frequency hopping** (other factions' stations in Radio 0.328.0; ours in Radio 0.338.0) | A research and an upgrade. The real SINCGARS hops about 100 times a second over 2,320 channels of 25 kHz between 30 and 88 MHz (Wikipedia; a US Army lesson plan on FAS). A hopper forces a jammer to spread over the whole band, as our worked example already does, so against that jammer it gains nothing. It matters only once a jammer may sit on one channel: then the gain is the ratio of band to channel, about 22 dB on our 2 m band (**our own sum; no published figure was found**) | **Built for other factions' stations** in Radio 0.328.0 (slice 23 in [radio jammers](../archive/radio-jammers.md#slice-23-as-built-frequency-hopping-8-dec-2026)): pirate and propaganda stations hop, and a follower rides them. Our own nets hopping waits until some enemy jams with a spot |
| EW24 | Directional antennas | A beam hears less from its sides, so jamming off its line is weaker. It needs the antenna patterns the design leaves to Phase 3 | **Later**, with antenna patterns |

Three answers need no row: **cable** (a coax-linked turret is never jammed), **Morse** (with EW2) and **nearness and power** (the
worked example). An amplifier gains a wartime use.

## Part 7: ordinary noise from vehicles

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| EW25 | Spark ignition is radio noise | Our drivetrains already say petrol or diesel (seven petrol, eight diesel Defs) → a running petrol engine is a small noise source; a diesel is not; a suppression kit removes it | **Lets** a diesel fleet be the quiet one. **Stops** nothing. **Changes** where trucks idle. **Noticed by** a station beside the vehicle yard | C#, through EW1's noise seam. One source per running petrol vehicle; a moving source would redraw the coverage picture each pass, so its place is rounded to a coarse grid | Low. **Maybe**: a true touch, and a small one. ITU-R P.372 lists engine ignition among man-made noise; a 2010 URSI bulletin found it a large part of VHF noise in the 1970s and no longer significant with modern ignition (as a search summary gave it; the paper was not opened). **Built in Radio 0.564.0** for everyone's vehicles, on the owner's card of 27 Dec 2026, without the kit: [as built](../archive/radio-machine-noise.md#ignition) |

## A detailed radar simulation: a sketch, several slices away

**Not a design.** It has no rows, no figures and no steps, by the owner's word.

**It has its own record now** (owner, 28 Nov 2026): [radar and air defence](radar-and-air-defence.md), rows RD1 to RD32. This sketch
stays as it was written; that record is where radar is designed.

**The owner's wish, 28 Nov 2026: realistic aerial warfare of our own.** "Introducing a more realistic type of aerial warfare into the
game with SAM sites, a properly simulated RADAR, etc. is something I kind of want to undertake myself anyway." So the scope grows from
a radar model beside other mods' defences to **our own air defence**: SAM sites, the radar that finds and guides for them, and the
aircraft they shoot at, on the radio's one physics. It is still a sketch: it gets its own record, with rows, figures and slices,
when the owner asks for one. What it changes in the table below: "who would use it" gains our own SAM sites; the open question of how
it sits beside DMS Expedition becomes how our model and Fortified Features Framework's air-defence network (where DMS Expedition's
system has lived since that day) see each other's tracks. The air-defence record keeps the [watch on that
network](air-defence-tie-ins.md#watch-when-the-tie-in-should-wait-for-fortified-features-framework-instead-28-nov-2026).

| The sketch says | In short |
| --- | --- |
| What it would share with the radio | The same decibel sums, radio horizon, ground between tiles and noise floor; and jamming as noise, so burn-through close to a radar falls out of the sums |
| What it would add | A two-way path: the echo goes out and back, so it falls with the fourth power of distance where a radio signal falls with the square; a target size for each vehicle; a warning receiver that listens one way and so hears a radar from farther than the radar can see it |
| Who would use it | Our aircraft's radar and warning receiver, the `RadarMount` fittings, air tracks, and by tie-in other mods' radars (The Dead Man's Switch Expedition, Rimatomics, and InterRim Ballistic Missile if it returns) |
| What it would replace | Today's flat rule: inside a field's radius, radar "does not work" |
| What stays open | Its cost; where it lives (the radio's physics library is the natural home); and how it sits beside The Dead Man's Switch Expedition's own radar and jammer rules, which are already in play |

**The real sum it would rest on.** For a jammer carried by the target itself, a US Navy handbook gives jamming-to-signal as rising
with 20 log of the range: the jamming travels one way, the echo two (the "Electronic Warfare and Radar Systems Engineering Handbook",
Naval Air Warfare Center Weapons Division, as transcribed by RF Cafe). The handbook calls the range where the echo first shows
through the jamming the burn-through range. So a jammed radar sees nothing far away and sees again close in: the same shape as the
radio's worked example, with a steeper slope.

**Where it sits in the order:** after EW1 and EW6, which it builds on.

**A correction to the plan.** The plan said a warning receiver hears a radar "from about twice as far". That is not a general
figure: how much farther depends on the receiver's sensitivity. The table above says only "from farther".

**Why the agent's lean changed, and what still argues for the simple rule.** The first lean was against radar depth: the radius rule
plays well enough. It changed because a radar model would reuse nearly all of the radio's physics, and because jamming as noise makes
burn-through cost nothing extra. What still argues for the simple rule: another mod already owns radar in the owner's game, a second
model beside it could confuse more than it adds, and performance is the radio's first concern.

## The four questions, for the rows that add a behaviour

| Row | Lets | Stops | Changes | Who else notices |
| --- | --- | --- | --- | --- |
| EW1, jamming as noise | Cut an enemy's links; ride through with a close, strong link | Remote driving, pictures and calls under a strong field | Where stations, relays and cable go | Every link, the letters, the link sheet, the waterfall |
| EW7, the flying relay | One aircraft in place of a chain of masts | Nothing | Aircraft work in peacetime; fuel buys cover | Convoys, medevac, hunters |
| EW12, direction finding | Find the emitter to kill first | Nothing | Scouting before an assault | The map's fog, a letter |
| EW16, raiders' Prowlers | A Prowler raid worth fearing | Trusting automated defences under one | Air defence becomes wanted | Turrets, shields, power, radios |
| EW18, jam the call | A jammer's place on an assault | Nothing of the player's | How a defended base is taken | That base's faction |

## Risks, and their settings

All grades are the agent's, for the owner to confirm.

| Behaviour | What the player can lose | Grade | Its setting |
| --- | --- | --- | --- |
| Jamming reaches radios (EW1, EW3, EW21) | A link at a bad moment: a truck stranded, a call not made. Never a person directly; the link sheet shows it | **Moderate** | "Jamming reaches radios", on |
| A crewless aircraft needs a link (EW9) | A round broken off | **Moderate** | Its own, on |
| Raiders' Prowlers jam (EW16) | Automated defences and power, in the middle of a raid | **High** | Its own, **off** |
| We can be found (EW15) | A station, or its operator | **High** | Its own, **off** |
| Everything else here | Nothing of the player's | None or low | None needed |

Each setting, when built, is reported to the owner in the reply that delivers it, as the repository's rule asks.

## Its cost (the radio's performance rule)

- **What EW1 touches:** the noise snapshot, which the net retakes on its own pass (about once a second). Each jammer adds one source
  to the sum at each radio end, and at each cell the coverage picture paints.
- **What makes it run again:** a jammer starting, stopping or moving. The Prowler's field is centred on its fixed spot, not on the
  jet, and a set-up Busbar does not move, so both leave the snapshot's signature alone between changes.
- **A moving jammer** (a pod on an aircraft crossing the map) would change the signature every pass, and so redraw the coverage
  picture every second while it is shown. Its place is therefore rounded to a coarse grid **[authored: to be measured]**.
- **Walks:** EW8's cheap form adds no walk for an airborne source, and one walk per radio end inside a ground jammer's radius.
- **Nothing per tick or per frame for a whole map.** Direction finding runs only while a set is on and something emits.
- **Measured, never assumed:** each built row is recorded with `python scripts/perf.py` on the owner's colony, asking first, before
  and after, and its figures are kept here.

## Where the code would go (agent's default)

| What | Where |
| --- | --- |
| The noise seam, bandwidth scaling, world-link jamming | The radio's core and its physics library (`src/PhobosRadio`), with rule tests |
| Feeding jam fields into the seam; aircraft as relay sources | The radio's Vehicle Framework tie-in (`src/PhobosRadio.Vehicles`) |
| A field's power and bands; the mast's switch; pods; direction-finding sets | The vehicle framework (`src/PhobosFramework.Vehicles`), as fittings and upgrade nodes |
| The Prowler's band choice; raiders' Prowlers | `src/PhobosPatches.Prowler` |
| Other mods' jammers and uplinks | A tie-in folder per mod, each with its row in [the tie-in register](../tie-in-register.md) |

## An order of slices (agent's default; the owner chose slice 1 as the first, card 7)

| Slice | Rows | Why here |
| --- | --- | --- |
| 1 | EW2, EW1, EW11 | The term itself, with the jammer the player already owns. **Built 27 Nov 2026** |
| 2 | EW18 | The first thing outside our mods to notice. **Built 27 Nov 2026** |
| 3 | EW6, EW7 | Radios on aircraft, and the flying relay. **Built 27 Nov 2026**: EW6 with the aviation bands (the vehicle standard's batch 1), then EW7 |
| 4 | EW10, EW4, EW3 | Pods for other aircraft; the Prowler's bands; world links. **Built 28 Nov 2026** ([as built](#slice-4-as-built)) |
| 5 | EW12 | Direction finding, once there are emitters worth finding |
| 6 | EW21, EW22 | Other mods' jammers and drones, one mod at a time |
| 7 | EW16 | Raiders' Prowlers, behind its setting |
| Later | The radar sketch, EW15, EW23, EW24 | Each wants its own record first. The radar sketch has one since 28 Nov 2026: [radar and air defence](radar-and-air-defence.md), which also takes up EW15 as RD17 |

## Built: slice 1 (27 Nov 2026)

The owner opened Phase 3 and asked for this slice the same day ("Open Phase 3 and start the jamming-as-noise slice"). Built in Radio
Framework 0.45.0, D'thorga Framework 0.355.0 and D'thorga Vehicles 0.130.1. of the
[test pass](../in-game-test-pass.md). What differs from, or adds to, the rows above:

| Row | As built |
| --- | --- |
| EW2 | `NoiseFloor.TotalDbm` scales local noise, quoted in 12.5 kHz, to the mode's bandwidth (`BandwidthScaleDb`). One line, so every caller follows: links, the coverage picture, the cover map for driven vehicles, the waterfall |
| EW1, the join | **The noise seam, as leaned**: `RadioJamming.Register` in the radio's core (`Services/RadioJamming.cs`), fed by the Vehicle Framework tie-in from D'thorga Framework's jam fields (`VehicleRadios.JammersFromFields`). A `JamField` gained `radioWatts`; the Prowler's stays 0 until EW4 |
| EW1, the sum | `Physics/Jamming.cs`: a jammer's power spread evenly over the bands it covers (all of the radio's bands for the mast: 24 MHz), the receiver's share by its bandwidth, free space at the band's centre, then **through the receiver's own antenna gain and cable** (`LinkBudgetService.JammingAtInputDbm`), so jamming meets a signal on the same terms. **No radius and no walls** (labelled simplifications; EW8 is the walls) |
| EW1, what the player sees | Plain reason **"jamming drowns the signal"** when jamming raises the limiting receiver's floor by more than 6 dB (`jammingRaisesFloorDb`, authored, the plain reason's figure for noise); a line on the Engineer sheet; the lost-link letter of a vehicle driven by radio says it is jammed. Setting **Jamming reaches radios**, on |
| EW5 | As the owner chose: noise is noise. Every radio of the colony in a jammed band hears it, from the colony's own jammer too |
| EW11 | A **Jammer** button on the Busbar with the mast fitted: radar, radios, radar and radios, off. **Radios are offered only with the Radio Framework installed**. Radios: 400 W sent out (`groundJammerRadioEfficiency` 0.5 of the 800 W drawn, authored). Both: half each, radar to 18 × √0.5 ≈ 13 cells (`groundJammerBothRadarShare`, authored). Off draws nothing. **A set built before keeps jamming radar** (agent default) |

**What the mast does to a 5 W hand-held**, the jammer 100 m from the station, figures from the radio's own sums (VHF, 0 dBi, 8 dB
noise figure):

| Mode | Jamming at the station | Farthest the hand-held is still heard |
| --- | --- | --- |
| Picture (a remote truck's video) | −26.5 dBm | about 44 m |
| Voice | −32.5 dBm | about 120 m |
| Vehicle control | −32.5 dBm | about 250 m |
| Morse | −46.5 dBm | about 1.7 km |

**Not built in this slice:** the waterfall's bright band (EW1 named it); the waterfall's floor when a station serves nobody yet reads
local noise only; jamming between world tiles (EW3); walls and rock (EW8); the Prowler's bands (EW4).

**Cost.** The snapshot asks each registered source once a pass (about once a second); the mast's comes from `JamFields.On`, which reads
the map at most once a second already. Each jammer is one more term per receiving end per band of each link, and per painted cell of
the coverage picture: no walk, nothing per tick of its own. The coverage picture redraws when a jammer starts, stops or moves (the noise
signature), and a set-up Busbar does not move. **Not yet measured**: a `scripts/perf.py` recording on the owner's colony, asked for
first, with a station selected and the mast on radios.

## Built: slice 2 (27 Nov 2026)

The owner's word the same day ("Start slice 2"). Built in Radio Framework 0.46.0. of the
[test pass](../in-game-test-pass.md). What differs from, or adds to, EW18 above:

| Piece | As built |
| --- | --- |
| The rule | `Jamming.Drowns` (physics, tested): a call is jammed when jamming at the caller, added to the floor it hears anyway, leaves the far end's reply less than the mode's margin above it. A call off the map is two-way, and only its near end can be jammed |
| Its figures | `callOutBand` VHF, `callOutMode` control data (12.5 kHz, needs 6 dB), `callOutReplyDbm` -90, `callOutNoiseFigureDb` 8: all **authored**. With the Busbar's mast on radios anywhere on the same map the call is drowned (at 1 km the jamming is about 37 dB above the reply): the figures decide only for weaker or more distant jammers, when there are some |
| The service | `JammedCalls.Jammed(map, cell, out jamming)` in the radio's core, reading the net's last noise snapshot; any mod's call-out building may ask it |
| The hook | A postfix on Fortified Features Framework's `CompAlertEffector.CanFire`, narrowed to The Dead Man's Switch's `CompAlertEffector_CallBattleGroup` (the reinforcement uplink, `DMS_Building_AlertCaller_BattleGroup`) and `CompAlertEffector_MortarStrike` (the fire support uplink, `DMS_Building_AlertCaller_Mortar`). Since The Dead Man's Switch's update of 10 Dec 2026 the two uplinks use Fortified's `CompAlertEffector_RaidWave` and `CompAlertEffector_AirSupport`, which no other installed mod uses, and the hook names those (Radio 0.395.0). Neither overrides the check; nobody else patches it. Its own assembly, `src/PhobosRadio.DeadMansSwitch`, loaded only with `Aoba.DeadManSwitch.Core` |
| What the player sees | A message, at most once an hour per uplink and only where the map is not fogged: an enemy uplink "tried to call for help, but the radio noise drowned its call" (good news), or ours could not get its call out (bad) |
| Not spent | The building's one-shot is not used up: its call goes out at the next alarm once the jamming stops, as its author's text says of cutting its power |
| Its setting | **Jamming reaches radios** (on): off, nothing is jammed. No setting of its own: it puts nothing of the player's at risk unless the player owns such an uplink and jams it themselves (agent's grade: none to low) |

**Who notices:** that base's faction, whose drop pods and mortar fire never come; the player, by the message. **Other factions'
vehicles:** none; it is about buildings. **Cost:** one lookup in the noise snapshot each time one of the two answers an alarm, nothing
per tick; on a map with no jammer it returns at once.

**Not built:** the other alarm responses (gas vents, the infrasonic emitter, drones) stay as they were: they are wired, not radio.

## Built: slice 3, the flying relay (27 Nov 2026)

The owner's card of the same day: "Both a 'hold station' order and in transit". Built in D'thorga Framework 0.357.0 and Radio Framework
0.50.0. of the [test pass](../in-game-test-pass.md).

| Piece | As built |
| --- | --- |
| Hold station | A new world-map order on an aircraft in flight, **Hold station over...** (`Flight/HoldStation.cs`, an arrival action). It flies to the tile, then circles its neighbours: a lap of plain path nodes kept topped up by the flight's rare look, so the path never empties and nothing depends on Vehicle Framework's own circling, which stops after one node unless in recon and is lost on a load. It turns for home when the fuel left is the way home's need with the return margin (1.15) and two tiles in hand (authored), or ends at **End hold**. Home is the player's colony nearest the tile; it lands there as a caravan (the cell it took off from is not known in flight). Refused with the reason when the fuel cannot get there, hold a little and get home |
| Its fuel | Holding burns as cruising does, per tick (Vehicle Framework's rule): a simplification, as a real aircraft loiters on less |
| The relay | `AircraftRelaySource` in the radio's Vehicle Framework tie-in: every player aircraft in flight with the **repeater kit** working relays, through its **dual-band radio** when fitted (convoys' VHF and UHF) or else its **aviation radio** (aviation-band calls). Owner: the vehicle, which outlives each flight's world object |
| Its height | The height it cruises at (`AirCombat.TrackCruiseMetres`: the leg's, or the track's 3,000 m), less the ground under it (`TileAir.ElevationMetres`), as the radio's heights are over the tile's plain; marked `Airborne` |
| Its place | Holding: the held tile, fixed, so the network picture draws it as a relay. In transit: the tile under it, marked `Moving`, so the network picture and planner leave it out and name it (the world-coverage session's Radio 0.49.1) while calls pass through it |

**What outside notices:** convoys whose calls now reach home through it; the network picture. **Other factions:** none: only the player's
aircraft count, as another faction's flight is never updated. **Cost:** the relay source is one pass over the world's objects when a chain
is searched, as the convoy source makes; the hold, one path count and one fuel sum per holding aircraft each rare tick.

**Not built:** a hold ordered from the ground before take-off (launch toward the place, then order it in flight); a lower loiter burn; a
crewless aircraft asking a real control link (EW9). EW9 is taken up as UA4 in [autonomous aircraft](../aircraft/autonomous-aircraft.md)
(8 Dec 2026), with EW22 as UA25.

## Slice 4: pods, the Prowler's bands and world links (28 Nov 2026)

On the owner's card of 28 Nov 2026 (the nap list: "Electronic warfare, slice 4"). Written before it was built, as the radio's performance
rule asks; what differs once built is under [as built](#slice-4-as-built). The radar session's jamming by the sum (RD5, its slice 3) is
not built: this slice keeps today's flat radius for radar, and RD5 will build on it ([radar and air defence](radar-and-air-defence.md)).

| Row | As designed [A] |
| --- | --- |
| EW10, the pod | A **radio jamming pod**, a fitting for any aircraft on the self-protection pod's pylon (one or the other). It jams only in the air and only while its **switch** is on: a toggle load that starts **off**, as our own jamming drowns our own radios too (the owner's card 2). It sends **150 W** across **30 to 512 MHz** [authored]: the VHF and UHF bands, low military VHF, the air band and military UHF; **never HF**, as a pod's aerial is far too short for HF's wavelengths (physics sets the kit). It lives in the radio's Vehicle Framework folder: without the radio it would jam nothing |
| EW4, the Prowler's bands | A **Jamming** button on the player's Prowler while the radio is installed: **radar** (as before, the default), **radios**, or **both**. Radios: its pods send **1,000 W** [authored] over the real pods' **band 1 (64 to 150 MHz) and band 3 (270 to 500 MHz)** (Wikipedia, "AN/ALQ-99", citing Teal Group); its radar field shrinks to nothing, so the author's turret and shield effects stop. Both: half each, the radar field to √0.5 of its reach (as the Busbar's). **ICAP III** adds the communications jammer (AN/USQ-113): **300 W** [authored; its bands **unverified**: 30 to 500 MHz assumed], so with it "both" keeps the pods at full strength on radar and the radio jammer takes the radios |
| EW3, world links | A link between two world tiles hears the **jamming at each end**: for an end on a map, its map's jammers as a call on the map would (the noise snapshot, through its antenna and cable); for any end, an **aircraft jamming overhead**: one with a pod switched on, in flight on the world map over that tile (holding station, or passing), at its cruising height as the distance. Under **Jamming reaches radios**, as everything else here |

**The four questions.** **Lets** the player jam a raid's radios from any aircraft, choose what the Prowler blinds, and cut a base off from
the world from overhead. **Stops** jamming both at full strength without ICAP III, and calls out of a jammed place. **Changes** a strike's
escort, and the worth of a relay outside the jammed ground. **Noticed by** whoever is under it: every link on the map and between tiles
(convoys, advice, medevac, faction calls), the link sheet's "jamming drowns the signal", and the defenders under the Prowler.

**Risk** (the agent's grade): moderate, as for EW1: a link lost at a bad moment, our own included, seen on the link sheet; nobody lost.
Under the existing setting **Jamming reaches radios** (on); the pod's own switch starts off. No new setting.

**Its cost, before building** [A]:

- **The pod on a map**: one more source in the noise snapshot, which already runs about once a second: one pass over the map's pawns,
  a type check and a grant lookup each. Its place is rounded to an **8-cell grid** [authored], so the noise signature, and with it a shown
  coverage picture, changes only when it crosses a grid line, never every pass. Nothing per tick or frame.
- **The Prowler**: no new pass. Its field gains watts and a band list, read where its field already is (at most once a second); its
  button only while it is selected.
- **World links**: per link and per band, one map lookup at each end with a map (nothing more where the map has no jammer: the snapshot
  says so at once), and one look at a list of jammers overhead, read again at most every **250 ticks** [authored] by one pass over the
  world's objects, and empty in almost every game. A relay search evaluates many links; each pays this, nothing else.
- **Measured, never assumed**: a `scripts/perf.py` recording on the owner's colony, asked for first, with a coverage picture shown and a
  pod overhead.

### Slice 4, as built

Built in Radio Framework 0.75.0, D'thorga Framework 0.385.0, D'thorga Patches 0.51.0 and D'thorga Vehicles 0.135.1, as designed above.
of the [test pass](../in-game-test-pass.md). Only what the design leaves open is written here.

| Piece | As built [A] |
| --- | --- |
| The choice (EW4) | Saved on the vehicle's systems (`AircraftJamChoice`, key `PhobosJam_AircraftChoice`), read through D'thorga Framework's `AircraftJamming`, which treats it as radar while the radio is not installed, so a jet set to radios before the radio was removed keeps jamming radar. The split is a tested rule, `JamFieldRule.Share` and `RadarReach` |
| How the Prowler follows it | D'thorga Patches' existing postfix on the author's `Jammer.EffectiveRadius` takes the radar share as well as the ICAP factor, so his own turret, shield and power effects shrink with it (on radios alone his radius is 0, which every distance check of his reads as covering nothing); `ProwlerJamFields` yields the radio fields beside it, the communications jammer's as a second field with no radar reach. **The button** comes through D'thorga Framework's pawn commands (no patch on the author's buttons), on the player's Prowler while the radio is installed. **Off is not offered**: the author's own targeting decides when it jams |
| The communications jammer | A grant, `CommsJammer`, on the ICAP III fitting, powered as its suite is; D'thorga Framework's rules hold its watts and its assumed bands |
| Bands from frequencies | A jam field names the frequencies its watts cover; the radio turns them into bands once per list of ranges (`RadioJamming.BandsIn`): a band whose centre lies in a range is covered whole (a labelled simplification) |
| The pod (EW10) | A toggle load (`radioJammerPod`, off), with its own switch button on the aircraft from the vehicle systems' switched loads, drawing only in the air (`When_Airborne`); it works while its feed is met (`Feeds.Works`) and the aircraft is in the air on the map (`OnMapFlight.Airborne`): our flight, the Hind's or the Harrier's. **It borrows the self-protection pod's picture** until its own is drawn |
| World links (EW3) | `LinkBudgetService.EvaluateWorld` adds each end's jamming on each band before the sum, so every caller (relay chains, convoys, advice, medevac, faction and trade calls, the world map's picture) follows; the link sheet's figures carry it, so the plain reason reads **jamming drowns the signal**. An end on a map reads its map's last noise snapshot at its own cell; any end reads the jammers over its tile at their height, free space at the band's centre |

**Relays.** A call between tiles is weighed hop by hop, so **a relay outside the jammed ground is the way round**: only the hops whose
ends are jammed suffer, and a relay inside it is jammed as any end is ([relays](../radio/radio-advice-and-relays.md#relays), which links back here).

**Other factions' vehicles.** A raid: no faction fields the pod yet, and another faction's Prowler keeps its default, radar, until EW16
(raiders' Prowlers, behind its setting, off) chooses for it; another faction's pod, were one fitted, would always have power, as Feeds never
refuses another faction. A base we attack: the same. One we capture: a captured Prowler keeps its saved choice, radar by default; a
captured aircraft with a pod has its switch off until the player turns it on.

**Not built:** a world-map ring of another mod's jammer over a tile (EW21, The Dead Man's Switch Expedition's jammer station, with its own
tie-in); the Prowler jamming over the world map; the Busbar's mast covering every band, HF included, is left as it was (a barrage jammer
that names no bands), which the radar record's jamming by the sum (RD5) may revisit.

## Slice 5: direction finding, as built

Radio Framework 0.262.0, D'thorga Framework 0.503.0 and D'thorga Vehicles (6 Dec 2026), on the owner's card "Direction finding, then the
follower" (`direction-finding-next`, step 4 of the 6 Dec 2026 handoff). Every figure is authored [A].

- **A fitting, not yet a station upgrade** [A]. The direction-finding set (`PhobosFitting_DirectionFinder`, the Radio Framework's vehicle
  defs) goes in a new **direction finder mount** on every land vehicle, boat and aircraft base, the generator set and the trains
  ([vehicle standard](../vehicles/vehicle-standard.md) VS20), appended last so no saved vehicle's parts move. A ring of short aerials on the roof is too
  small to draw at the game's scale, as the warning receiver's are [A]. **The station's own set waits for its picture** (a DF aerial array
  is plainly seen; the shared rule that an upgrade and its picture agree), bought on the owner's card of 6 Dec 2026 ("Buy them, up to
  US$5") with the round's other pictures. A truck with the set parked at home serves as a station meanwhile.
- **Switched on like the carried radars**: its load (2 A at 12 V) starts on standby; on, and powered, it works (`VehicleDevices.Works`).
  Research: software radio. It only listens: it adds no emitter, so nothing hears it.
- **What it hears** (`DirectionFinding`, every 250 ticks, from the one walk of the player's vehicles the radars use):
  - **On a map**: every emitter of other people on D'thorga Framework's list (GAT5) that talks, sends radar or jams and is switched on,
    heard by the radar's one-way sum (`RadarRule.HeardRangeMetres`, the set's aerial 0 dBi, its floor -110 dBm). A radar jammer of no stated
    watts is always heard on its map.
  - **Over the world**: another faction's radar site not yet known, heard as the warning receiver hears one (`SkyRule.HeardTiles`,
    `SkySight.HeardAloft`), from wherever the set is: a map's tile, a flight's or a convoy's.
- **Bearings and fixes** (`BearingRule`, game-free, with tests): each bearing is read off by up to 3 degrees either way, a new draw at each
  look. Two bearings on one emitter that cross at 20 degrees or more fix it: from two vehicles, or one that has moved. On a map the fog
  lifts in a 6-cell circle round **where the lines cross**, so a set's error shows, once per emitter, with a message; only an emitter still
  in fog is fixed. Over the world the crossing angle alone decides, a labelled simplification (a site is put on the map whole), and the
  skies' own learning puts the site on the world map with its message ("fixed").
- **Kept in memory only** [A]: bearings are let go after 2 game hours on a map and a day over the world, and a load starts again.
- **Drawn while selected**: a vehicle's own bearings on its map as orange lines (RV14's first form in [radio visuals](../archive/radio-visuals.md); the
  shrinking diamond is not built).
- **The four questions**: it **lets** the player find the jammer, radar or transmitter to kill first, and the enemy's hidden radar sites
  before they fly near; it **stops** nothing; it **changes** scouting: two vehicles spread out, or one that drives a leg, before an assault.
  **Outside it**: the map's fog, the world map (a site appears), and a message.
- **Other factions' vehicles**: in a raid on us and parked at a base we attack, nothing (they have no use for it until EW15); captured, it
  works for us. No enemy fit set carries it.
- **Risk**: none to the player; no setting.
- **Cost**: as the class says. Nothing while no set is on. Then every 250 ticks: the shared walk of the player's vehicles, and per working set
  one read of its map's emitter list (kept a second) with a distance each, and one distance per unknown hostile site, the high ground only
  within hearing. Lines drawn only while selected. **A `perf.py` recording is owed** with the round's others (ask the owner first).
- **The station upgrade, as built (Radio 0.331.0)**: the direction-finding array on the radio mast
  (`PhobosRadio_UpgradeMastDirectionFinder`, after Software radio; the picture the owner picked on 8 Dec 2026, an Adcock array cut as an
  overlay from an edit of the mast's master). `DirectionFinding` moved into the Radio core, so the array works without Vehicle Framework; the
  vehicle part adds its sets through `AddFinders`, and both share one list of bearings, so a mast's and a vehicle's cross. Masts carrying it
  are kept in a list as the upgrade is fitted or taken off and the mast is built, loaded or lost (`CompAntenna`), never searched for. It
  needs no power of its own [A: a labelled simplification, fed up the coax], and its height is the mast's. A mast alone never fixes: its
  bearings all start from one place. Cost, work and skill are agent proposals for the owner to revise.
- **Not built**: raiders hunting our emitters (EW15); the follower jammer (slice 19 in [radio jammers](../archive/radio-jammers.md), Radio 0.263.0) is
  built beside it and listens on its own aerials, so it does not read these bearings [A].

## Questions for the owner

Put as cards on 27 Nov 2026, and all seven answered that day. Each is recorded as it was put: every option, the agent's recommendation
marked, then the owner's answer. **The owner chose the recommended option on every card.** An answer sets the design; it starts no work.

| # | Question | Options, as put | Answer |
| --- | --- | --- | --- |
| 1 | **The radio pack's band** (RT1) | **Its real band, military low VHF, 30 to 76 MHz** (recommended): a new band; a station needs an antenna for it; it cannot talk straight to our hand-helds · Our 2 m band: simple, talks to everything today, a labelled simplification · Both bands in one pack: easiest in play, least real | **Its real band** |
| 2 | **Does our own jamming drown our own radios?** (EW5) | **Yes, noise is noise** (recommended): every radio in its bands nearby, ours included; the mast and the jet gain a switch · No, hostile radios only, as jam fields work today · Yes, with a later research that leaves a gap for our own channels, at the cost of weaker jamming | **Yes, noise is noise** |
| 3 | **Local noise scaled to a mode's bandwidth** (EW2) | **Yes** (recommended): Morse gains 14 dB near a noise source and a picture loses 6; it changes behaviour already built · No, keep the single figure | **Yes, scale it** |
| 4 | **Raiders' Prowlers** (EW16) | **They jam, behind a setting that starts off** (recommended; graded high) · They jam, on by default · Leave the jet as its author made it | **They jam, behind a setting that starts off** |
| 5 | **The comms console as a long-range station** (RT6) | **Later, with HF, and off by default** (recommended) · Now, on VHF and relays, off by default · Never | **Later, with HF** |
| 6 | **Hand-helds in a solar flare** (RT18) | **They keep working** (recommended): a real flare leaves VHF line of sight largely alone, and it gives a hand-held its hour · They go dark with everything else · A setting, working by default | **They keep working** |
| 7 | **Which slice first, when building opens** | **Jamming as noise, with the Busbar mast** (recommended; EW1, EW2, EW11) · Jam the call (EW18) · Radios on aircraft and the flying relay (EW6, EW7) · The third-party batch (RT1, RT10, RT11) | **Jamming as noise, with the Busbar mast** |

## Who chose what

- **Owner (27 Nov 2026):** the scope: the Prowler and its knock-on effects for all aircraft and perhaps vehicles; research and record
  only; a detailed radar simulation as a possibility several slices away, not planned in detail.
- **Owner (27 Nov 2026, by card):** the radio pack on its real band; our own jamming drowns our own radios too; local noise scaled to a
  mode's bandwidth; raiders' Prowlers jam, behind a setting that starts off; the comms console later, with HF; hand-helds keep working
  in a solar flare; jamming as noise, with the Busbar mast, as the first slice when building opens.
- **Owner (22 Nov 2026), carried over:** jam fields jam our systems, a self-protection pod, a jamming truck (the Busbar).
- **Agent:** every row, lean, risk grade, figure, the join, the order of slices and the radar sketch, for the owner to revise.

## Commands to run again

```text
python scripts/query-code.py refs jamCell --in EA6BProwler-1.7-2026-11-26
python scripts/query-code.py show EA6BProwler.Jammer.BeginJamOrbit --in EA6BProwler-1.7-2026-11-26
python scripts/query-code.py show Fortified.CompAlertEffector.CanFire --in Fortified-1.7-2026-11-23
python scripts/query-code.py show DMS.CompAlertEffector_CallBattleGroup.DoEffect --in DMS-1.7-2026-11-12
python scripts/query-code.py find "*Jammer*" --in VGE2
python scripts/query-code.py show DMSE.MapComponent_EWControl.CommsJammed --in DMSE-1.7-2026-11-23
python scripts/query-patches.py who "CompAlertEffector.*"
python scripts/vehicle-bindings.py
```

## Sources

- The EA-6B Prowler mod's code (`potemkinvillager.ea6bprowler`), read from a decompile of its 26 Nov 2026 build and summarised in our
  own words; it also ships its own source. Fortified Features Framework, The Dead Man's Switch family and Vanilla Gravship Expanded -
  Chapter 2, read the same way.
- Wikipedia, "AN/ALQ-99" (secondary): the ten bands, citing Teal Group Corporation, "EA-6B & EA-18G EW" (March 2022); "a maximum power
  output of 10.8 kW in its older versions and of 6.8 kW in its newer versions", citing a US defence research paper on the pod's cooling,
  without saying whether that is per pod or radiated. en.wikipedia.org/wiki/AN/ALQ-99. Read 27 Nov 2026.
- Federation of American Scientists, "AN/USQ-113 Communications Jammer" (secondary, 1999): that it is a stand-alone communications
  jammer on the EA-6B. man.fas.org/dod-101/sys/ac/equip/an-usq-113.htm. Read 27 Nov 2026.
- Naval Air Warfare Center Weapons Division, "Electronic Warfare and Radar Systems Engineering Handbook" (primary), its section on
  jamming-to-signal ratio, read as transcribed by RF Cafe:
  rfcafe.com/references/electrical/ew-radar-handbook/jamming-to-signal-ratio-constant-power.htm. The handbook itself was not opened.
- Wikipedia, "SINCGARS", and a US Army lesson plan hosted by FAS (irp.fas.org/doddir/army/miobc/lp-sincg.htm) (secondary), from
  search results on 27 Nov 2026; the pages themselves were not opened.
- ITU-R Recommendation P.372, "Radio noise" (primary), and a 2010 URSI Radio Science Bulletin paper, "Man-Made Noise in Our Living
  Environments", from search results on 27 Nov 2026; the documents themselves were not opened.
- The US Navy's own fact file on the AN/ALQ-99 refused an automated read (27 Nov 2026).
- Every sum in the worked example and the flying relay is ours, from the radio's own rules (`src/PhobosRadio/Physics`).

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X42: devices are links like any other under jamming.

**Linked from [the F-35B's signature and sensors](../aircraft/vehicle-f35b-signature-sensors.md)** (designed 23 Dec 2026, built 28 Dec 2026, Framework 0.943.0): JS17 to JS19: her radar jams one other radar at a time (`AimedJamming`); every emitter of hers but her voice radio is declared, so EW4's and EW10's listeners hear her; EW13's missile is flown by attack runs' AR25, and homes on radar buildings too since Framework 0.944.0. The Prowler's own missile is unchanged.

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV4 and SV5: a cast is a link under jamming and an emitter that can be found; an unsealed one can be read.

**Linked from [signals intelligence](signals-intelligence.md)** (29 Dec 2026; the net of far finders is built since 30 Dec 2026, Radio 0.611.0, [as built](signals-intelligence-slices.md#where-they-send-from-slice-si-s4-30-dec-2026)): over the world EW12's direction finding hears only radar sites; ordinary radios would join the emitter list while they send (SI3), and a net of far finders is SI10 (slice `si-s4`). What is left of EW15, raiders hunting our emitters, is held by slice `si-s12`, with "what we leak" as one page (SI44, slice `si-s11`) and decoys that look and sound right (SI51, slice `si-s16`). Enemy listening stays high risk and off, behind "Others deal as you do". The jam message would name the jammer's faction and bearing, which `JamFields.Covering` already knows (SI20).

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (28 Nov 2026):** the owner opened the radio's Phase 3 the same day. **Slice 1 is built**: EW2 (noise by bandwidth), EW1
(jamming as noise) and EW11 (the Busbar mast's switch), in Radio Framework 0.45.0, D'thorga Framework 0.355.0 and D'thorga Vehicles
0.130.1 ([as built](#built-slice-1-27-nov-2026)). **Slice 2 is built**: EW18 (jam the
call), in Radio Framework 0.46.0 ([as built](#built-slice-2-27-nov-2026)). **Slice 3 is begun**: EW6
(radio bays on aircraft) is built as batch 1 of [the vehicle standard](../vehicles/vehicle-standard.md#built-batch-1-27-nov-2026), with the real
aviation bands the owner chose, in Radio Framework 0.49.0 and D'thorga Framework 0.356.0 (rows 710 and 711). **EW7 is built** (the flying
relay, holding station and in transit, the owner's card), in Radio Framework 0.50.0 and D'thorga Framework 0.357.0 ([as
built](#built-slice-3-the-flying-relay-27-nov-2026); row 715). **Slice 4 is built** (28 Nov 2026, the owner's card): EW10 (a radio
jamming pod for any aircraft), EW4 (the Prowler's choice of radar, radios or both) and EW3 (jamming on links between tiles), in Radio
Framework 0.75.0, D'thorga Framework 0.385.0, D'thorga Patches 0.51.0 and D'thorga Vehicles 0.135.1 ([as built](#slice-4-as-built));
**Slice 5 is built** (6 Dec 2026, the owner's card "Direction finding, then the follower"):
EW12, a direction-finding set for any vehicle, in Radio Framework 0.262.0, D'thorga Framework 0.503.0 and D'thorga Vehicles
([as built](#slice-5-direction-finding-as-built)). Every other row is a
proposal; the radar simulation is a sketch only. The owner answered seven questions by card ([below](#questions-for-the-owner)).
**Amended 6 Dec 2026** ([radio jammers](../archive/radio-jammers.md)): EW5's "noise is noise" now holds below the top tier of jammer, which may leave
a gap for our own nets (the owner's card); and an all-bands jammer spreads over about 227.5 MHz since the aviation, military and marine
bands came, not EW1's 24 MHz.

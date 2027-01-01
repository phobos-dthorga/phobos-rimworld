# Tall things have height: the design of slice hm-s12 (30 Dec 2026)

**Status (31 Dec 2026):** rows HM410 to HM431 and HM500 to HM503, slice hm-s12 in five pieces. **Built:** hm-s12.1, a height in metres and red lights from
30 m (Framework 0.1020.0, Signals and Society 0.618.0, Chemistry 0.32.0); hm-s12.3, pilots who steer round and a plume others learn from
(Framework 0.1021.0); hm-s12.2, stacks, haze and scrubbers (Framework 0.1046.0, Chemistry 0.43.0, Industry 0.19.0); hm-s12.5, smoke that makes
people ill, off by default (Framework 0.1048.0); an aerial on
a stack (hm-s12.4: Framework 0.1063.0, Signals and Society 0.634.0), without the microwave dish.

**What this is:** the full design of "Tall things have height" in
[Huge machines and process machinery](huge-machines-and-process-machinery.md) (rows HM45 to HM49 there).

**The marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** a
named source, in [Sources](#sources); **[code]** read in our code, Defs or records on 30 Dec 2026; **[C]** general knowledge,
unsourced; **[mine]** the agent's arithmetic.

## Read this first

- **Pilots always steer round** [O, by card]: "I've found the AI for aircraft in the game to be rather terrible when it comes to
  pathfinding." So nothing here asks an aircraft to find a path, and nothing is ever struck (HM417).
- **Others may learn that a works is running from its plume** [O, by card]. It is knowledge, which ages; it never sizes or starts a raid.
- **No building of ours had a height before hm-s12.1** [code], but for radio masts and radars, which kept theirs for radio alone.
- **Our plants' smoke is only a picture** [code: "nothing in play reads it"]. World pollution carried downwind exists, for towns' halls
  only.
- **No aerial can be mounted on another building today** [code]. HM424 is new, and was found in no radio record.

## Height (hm-s12.1; HM410 to HM412)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM410 | **A Def says how tall it is**, in metres, in one small extension of the core's. Ours [A]: a plant's own flue 8; a brick stack 30; a great stack 60, raised by an upgrade to 90; crude column 25; blast furnace 35; cooling tower 60; gantry crane 40. For scale: Hazelwood's eight stood 137 m [S] | The ground of every row below | None |
| HM411 | **A mast's own height stays where it is**: the radio reads its own figure, and the extension reads that, so no thing has two heights | **Stops** two truths | None |
| HM412 | **Red lights from 30 m** [O, already the rule for radars], by the same lamps [code, `ObstructionLights`]. They are for looks and for those who see the works by night (HM421) | **Noticed by** the night | None |

**As built (hm-s12.1, 30 Dec 2026; the choices are the agent's [A]):**

- **The height is one line on a Def, a comp**, `CompProperties_PhobosHeight` (`docs/framework-modding.md`), not a bare extension: it joins the
  map's list of tall things, lights its own lamps, and takes the figure `heightMetres` from an upgrade, as a mast's taller tower does.
- **Radio masts, dishes, radars and stations answer for themselves** (`IPhobosTall`), by the figure their radio works by. A Def that has one
  of them and the comp too is a config error, so nothing has two heights. The hills under a radar are not counted: this is height above
  its own ground.
- **Only the lime kiln has a figure today**, 8 m. The stacks, the column, the furnace, the tower and the crane take theirs with their pieces.
- **The coast station's mast is 30 m and had no lights**; it has one now, on the lamp its picture always showed.
- **The information card says the height.** Nothing else about a low thing changes.

## A stack (hm-s12.2; HM413 to HM416)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM413 | **A stack is a building that serves the smoky units near it**, 2 x 2 for the brick one, 3 x 3 for the great one [A]: within 12 cells, by a flue drawn on the ground. **No duct is laid by hand**: it is not another pipe | **Lets** one stack serve a yard. **Stops** a chore | None |
| HM414 | **What smoke does at home**, new and small [A]: a smoky unit with no stack leaves haze within 10 cells, outdoors; people who sleep or eat in it are a little unhappy, and clean rooms with a window on it dirty faster. Nobody falls ill of it, unless the player asks for that (HM500) | **Changes** where the kitchen goes. **Stops** nothing. A small works with a lime kiln is as it is today: only units our Defs call smoky, all of them new or large, make haze | Low |
| HM415 | **A stack lifts it away.** What reaches the ground falls with the square of the height the smoke reaches, a relation Bosanquet and Pearson showed in 1936 [S]: a stack twice as tall leaves a quarter [mine]. Hot smoke rises further by itself [S] | **Lets** a dirty unit stand near people | None |
| HM416 | **It does not vanish: it lands on somebody else.** With D'thorga Industry loaded and world pollution in the game, a works at home joins the smoke that is already carried downwind for towns' halls [code], by the wind and the height: a tall stack spreads it thinner and further. **A filter or a scrubber stops it instead**, at a cost: the decent route | **Changes** a stack from a cure into a choice. **Noticed by** the land downwind and those who live on it, as their own halls' smoke is | Low |

**As built (hm-s12.2, 31 Dec 2026; the choices are the agent's [A]):**

- **Smoky** are the boiler house, the works boiler, the arc furnace and the bone works. The lime kiln is not: a small works stays as it was.
  A stack serves anything that smokes, the kiln too.
- **Haze** goes by the puffs a unit makes: 480 an hour is full haze, and it thins to nothing at 10 cells. Under 12 parts in 100 nobody minds it.
  Sleeping in it costs 3 mood and eating 2, outdoors only. Soot is one speck at a door, up to three a day.
- **A stack's share** is the square of the unit's own height over the stack's. The boiler house has 20 m of its own, so a brick stack leaves
  nearly half of its smoke and the great one a ninth.
- **The scrubber** lets a tenth through, both at home and downwind, and halves how high the plume stands.
- **For the land**: a unit at full smoke for a quadrum is 0.002 of a tile, as pollution is counted. It is carried by the wind that carries the halls'
  smoke, once a quadrum. What stays lies down beside the works, with no letter.
- **Pictures** are drawn standing, 4 cells tall for the brick stack, 6.4 for the great one and 8 for the taller, and never turn. The flue on the ground
  is drawn by script, `assets/phobos-chemistry/draw_flue.py`.

## Smoke that makes people ill (hm-s12.5; HM500 to HM503)

**Asked for by the owner, 31 Dec 2026** [O]: "Add the harsher version behind a setting ^ ^ Your people might be unhappier but the Amortis execs couldn't be
anymore otherwise." Everything else here is the agent's [A], authored.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM500 | **A setting, off by default**: "Works' smoke at home makes people ill". Off, HM414 stands as it was, so no older save begins to cough by surprise | **Lets** a player who wants it have it | High when on |
| HM501 | **Counted, never rolled.** Every hour out of doors in haze puts smoke on the chest, by how thick it is: a whole day in whole haze is a fifth of the way. Lungs clear a fiftieth of the way a day. So a meal outdoors never does it. Half of each day beside a boiler is a cough within about a week and lasting harm in about three; a bed in thin haze takes weeks to give a cough | **Changes** where people sleep and work, and what a stack is worth. Bystanders, not only sleepers, count | - |
| HM502 | **A warning long before the harm**: a cough from three tenths (breathing 5 points down, mood 4), a bad one from six tenths (15 points, mood 8). An alert names each person who coughs and is still in it, and every way out. A cough clears in clean air in at most about five weeks | **Lets** the player act in time | - |
| HM503 | **The end of it is the game's own asthma**, in each lung, with one letter: doctors know it already, and new lungs or a healer's serum cure it. No lung illness of our own is added. **Spared**: whoever wears a gas mask, by how much it stops; a detoxifier lung, or any that lung rot cannot touch; those who do not breathe; anybody under a roof | **Stops** nothing. **Noticed by** the people themselves; the neighbours downwind have HM416 | - |

**The decent way** is the one there was: a stack, a scrubber, or a bed further off. **Prisoners breathe it as colonists do**; animals and visitors
are left out. **With D'thorga Medical** the cough is heard, by Medical's own setting; without it, it is only read.

## Aircraft (hm-s12.3; HM417 to HM419)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM417 | **Passing over, they simply fly higher.** An aircraft crossing the map is drawn and counted at a stack's height and 20 m more while it is over one. It turns nowhere, and no path is looked for | **Stops** a stack being a trap | None |
| HM418 | **A low run is checked before it is ordered.** An attack run is a straight line at 15 to 60 m [code]. If a taller thing stands on it, the order stays in view, greyed: "the brick stack stands on this line, 30 m; turn the run". Turning the line a few degrees is the player's, or the plan's own next choice for an enemy | **Changes** how a run over a works is laid. **Lets** stacks guard a yard a little, by standing in the way | None |
| HM419 | **A landing place warns**: building a stack within 15 cells of a landing pad, or a pad near a stack, is allowed and says what it costs: a steeper, slower approach [A] | **Changes** where a pad goes. Aircraft of other mods are left alone: they know nothing of it, and nothing happens to them | None |

**Not built, and why** [O]: an aircraft striking a stack. The card offered it with its setting off; the owner chose against it.

**As built (hm-s12.3, 30 Dec 2026; the choices are the agent's [A]):**

- **HM417 asks only for what is missing.** Our aircraft fly at 60 m, so a 30 m mast changes nothing and a 60 m radar tower takes them to
  80 m. She starts up in time to be there, at her own climb rate, and comes back down after. Her height, her shadow, what can reach her
  and what she lets fall all go by it. Every faction's aircraft on our flight does it.
- **On the last straight to a strip** she keeps the height of her approach, which HM419 makes steeper beside something tall.
- **HM418 looks at the whole low part**: coming down to the line, on it, and climbing away, half her width to each side. A thing within
  5 m under her stops the run. The placer says so in red and outlines it. **Another pass on the same line is laid, and so looked at, again.**
- **A load pulled out low** (the C-27J's) is looked at too, as it is ordered; its picker cannot say it sooner, since it asks with the way
  the aircraft faces and not the way picked.
- **What the player has not seen is not named** in a refusal: it would tell them of it.
- **HM419 counts things of 20 m and more** within 15 cells of the ground an aircraft stands on. One that rolls in begins its descent 30 %
  later and flies it 10 % slower, never under the speed it leaves a strip at; one that settles takes half as long again. The aircraft
  stand says it on its own text, at the pointer while it is placed, and in a message when something tall is built beside it; the landing
  placer says it too.
- **No enemy orders an attack run today** [code], so "the plan's own next choice" has nobody to serve yet. A plan that does will meet the
  same refusal.

## Seen from far (hm-s12.3; HM420 to HM423)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM420 | **A plume or a flare is one more way of learning**, a Def beside the scout, the radio fix and the returned visitor [code, `PhobosWayOfLearningDef`]. What is learnt: "a works is running there", and its kind once near | **Lets** a rival know. **Noticed by** other factions' plans, as one fact among theirs | Low |
| HM421 | **How far, by honest data**: the height the plume reaches, the light, and the map's weather. A 60 m stack with 140 m of plume above it shows for about 55 km over flat land [mine, from the usual 3.57 times the root of a height in metres, C]. Fog, rain and dark hide a plume; a flare and a tapped furnace show by night instead | **Changes** a dark, wet night into cover. Whoever has a town or a caravan within reach learns; nobody else | None |
| HM422 | **Clean units show less**: a filter, a well-kept fire and a cold flare each cut it. So does stopping | **Lets** a hidden works stay hidden, at a cost | None |
| HM423 | **What is done with the knowledge is not decided here.** By that design's rules, unknown is no target (FA24) and a prize is what they have seen (FA16). No raid gains size or date from a plume [O] | **Stops** a tax on building tall | None |

**As built (hm-s12.3, 30 Dec 2026; the choices are the agent's [A]):**

- **It is the way of learning "from its smoke or its light"** (`PhobosFramework_WayPlumeSeen`), asked once an hour at a home where
  something shows. It goes stale after ten days and is forgotten; a fresh look renews it.
- **Who looks**: towns, from a lookout 10 m up, and their parties on the road, from 2 m. A party tells its people at once. The record's
  55 km was for eyes at 1.7 m; from a town's lookout the same stack shows for 62 km.
- **A plume is as high as its unit and what its Def says it rises at full work**, 25 m unless it says otherwise, by how hard it works.
  **A lime kiln shows for about 32 km by day and 21 km by night**: a small works is seen by hardly anybody, a town being mostly further off.
- **By night** only light shows: a glow at a mouth, or red lights over a works that is running. Rain, snow and fog hide both.
- **Its kind is made out within half that distance** and named in what they know; further off they know only that something burns.
- **HM422 today**: a hot fire shows half the smoke of a cold one, a banked or idling unit less, and a stopped one nothing. A filter is an
  upgrade that a look names in `without`; no unit has one yet.
- **Flat land all round** is a simplification: no hill hides a works.
- **The player is told**, in one message naming who now knows, and each machine says from how far it is seen and by how many towns.
- **Nothing sizes or starts a raid from it** (HM423). A raid's own account may say how they came to know, as it does for every other way.
  **Since Framework 0.1034.0 a great works made out is a cause for those who live by raiding** ([HM485](works-grim-side.md)); it still sizes and starts none.

## An aerial on a stack (hm-s12.4; HM424 to HM428)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM424 | **A stack or tower takes an aerial as an upgrade**: a VHF ground-plane, a VHF or UHF beam, or a microwave link dish. It is drawn at the top once fitted, and the player sees that first. In Bridgeport, Connecticut, an FM aerial of six bays hangs on a power station's 500-foot smokestack [S] | **Lets** a works be a radio site. **Noticed by** every station that now hears it | None |
| HM425 | **What height is worth** [mine, by the horizon our radio already uses, 4.12 times the sum of the roots]: from a 15 m mast to another, about 32 km; from a 60 m stack, about 48; from 90 m, about 55 | **Changes** where the radio room goes. **HF gains nothing from it**, and says so | None |
| HM426 | **The feeder is long, and loses.** 60 m of coax at VHF costs a few decibels by its kind [C]: the better cable is the dearer fitting, or the radio sits at the stack's foot. The figure is taken from the radio's own table of cables when built, not from here | **Stops** height being free. True to a real station's sums | None |
| HM427 | **Soot and heat wear it** about twice as fast [A], and **it is mended only while the stack is cold** | **Changes** a turnaround into the day the aerial is seen to | None |
| HM428 | **The works is a noisy neighbour**: the arc furnace and rectifiers below are judged by the machine noise layers as ever (HM311). The best height may have the worst hearing | **Lets** a player find that out, and move one of them | None |

### The aerial as built (hm-s12.4, 1 Jan 2027)

**The go**: the owner's message of 1 Jan 2027, sent as they went out: "I want to get quite a number of parts of it done as rapidly as achievable", with questions to wait in
Companion. The session read that as the go for a finished design that costs no money. Every figure is [A] unless it says otherwise.

- **Three upgrades** on both stacks: the **stack aerial** (a full-size ground-plane, VHF and UHF, 2 dBi), the **hardline riser**, and the **stack link beam** (the mast's own, 10.5 dBi,
  aimed once). The last two need the first. They load only where D'thorga Chemistry is, from `mods/PhobosRadioFramework/Mods/PhobosChemistry`.
- **The link budget is untouched**: the aerial is one more antenna on the coax, at the stack's own height (30, 60 or 90 m). With no aerial the stack is not in the net at all.
- **The cable up it** is the radio's own coax or half-inch hardline. Plain coax costs 2.4, 4.8 and 7.2 dB at 146 MHz, and 4.2, 8.4 and 12.6 at 446; hardline a third of that [mine, from the
  radio's table]. So on UHF a tall stack with plain coax loses more than it gains near home, and the riser is what makes it pay.
- **HM427 is soot alone.** No antenna of ours wears today, so "twice as fast" had nothing to be twice of. Instead a coat grows with the smoke that leaves the stack: full after 40 days
  of one whole unit's, 3 dB at worst, a tenth as fast behind a scrubber. Builders wipe it off by themselves from a quarter on, with Construction 4, **only while nothing smokes into the stack**.
- **Repeaters**: a station with the repeater upgrade uses this aerial as it uses a mast's: see [Relays](../radio/radio-advice-and-relays.md).
- **Cost**: one sum over the units a stack serves each 250 ticks, and the links worked out again at each tenth of a coat, at most ten times in 40 days. Nothing each frame: its picture is
  printed into the map. Not measured.
- **Left out**: the microwave dish (its set, its bands and its aim are a building's own), other mods' tall buildings, and the cooling tower, which smokes nothing and has no ladder to its rim.

**A stack and lightning** [A]: "lightning finds tall masts" (RN21) is designed for masts, with an arrestor. When it is built, it reads
HM410's height, so stacks share it. Nothing is added here.

## The four questions, for the whole

- **Lets:** put a dirty works near people; talk further; hide a works, or not care.
- **Stops:** low runs straight through a yard of stacks.
- **Changes:** where kitchens, landing pads and radio rooms go; what a neighbour breathes.
- **Who notices:** people in the haze, the land downwind, other factions within sight, every radio in reach.

## Screens

No new window. A stack's pane names **Serves** (the units on it), **Lifts to** (metres, now), **Lands** ("a sixth at home, the rest to
the south-east"), **Seen from** (kilometres, by day and by night), **Aerial**. While a stack is being placed, its reach and what it would
serve are drawn. Seven lines: named parts (1); words beside marks (2); metres and kilometres written (3); no steps (4); "stack", "plume"
and "haze" are the one name each (5); no keys (6); a stack serving nothing says "stand it within 12 cells of a furnace, a boiler or a
kiln" (7). **The radio's own coverage view shows the aerial like any other.**

## Settings

**None** [A]. Haze is mild; knowledge alone harms nobody, by the owner's choice.

## Pictures

A brick stack, a great stack and its taller upgrade. **From straight above a stack is a small ring**, so each is drawn leaning a little,
as the masts are, with a long shadow; the flue on the ground is a strip. The aerials reuse the masts' own pictures. Budget by the tool
first (HM77).

## Checked against the other designs

| Record | How it meets this | What changed there |
| --- | --- | --- |
| `ventilation-and-hydrogen.md` | Vents and workstation fumes, put off; the record is behind the code in places | Nothing: HM414 is outdoors only, and touches no room gas |
| `world/faction-attacks.md` FA16, FA22, FA24 | Ways of learning; unknown is no target | Nothing: HM420 is a Def for that list |
| `world/world-industry.md` | Halls' smoke lands downwind | Nothing: HM416 adds the colony's works as a source |
| `radio/` records and `src/PhobosRadio/AGENTS.md` | No row on an aerial on a stack; performance first | Read again before it was built. The aerial is one more antenna at a greater height, with no new sum; `radio-advice-and-relays.md` links back |
| `archive/` RN21 | Lightning and masts | Nothing: told above |
| The aircraft records | Attack runs of 15 to 60 m; cruise at 60 m | Nothing: HM417 and HM418 add one check at the order |
| `works-heat.md` HM127, `blast-furnace.md` HM220, `cell-hall.md` | Plumes seen from far | Nothing: each is a user of HM420 |

## Thought through ahead

- **Speed.** Haze is one small list of places, looked at every 250 ticks; a run is checked once, as it is ordered; learning is looked at
  hourly, as visitors are now.
- **Libraries.** Height is the core's, since aircraft, radio and plants all read it. Haze and stacks start in the plants' part.
- **Strangers.** Another mod's tall building may be given a height in XML; without one it has none.
- **Other games.** The square of the height, the horizon and "it lands on somebody else" hold no game.
- **The game changing.** No patch.
- **Leaving a save.** Nothing is left behind but the buildings.

## Sources

- **Smoke and height.** [A study of stack height and buoyancy](https://www.osti.gov/servlets/purl/4743102), United States Office of
  Scientific and Technical Information (crediting Bosanquet and Pearson, 1936; hot plumes rise well above the stack). Read as a search
  summary.
- **An aerial on a stack.** [FM antenna mounted on the side of a smokestack](https://www.engineeringradio.us/blog/2010/08/fm-antenna-mounted-on-the-side-of-a-smokestack/),
  Engineering Radio.
- **Hazelwood's stacks.** [The New Daily, 25 May 2020](https://www.thenewdaily.com.au/news/state/vic/2020/05/25/hazelwood-power-station-chimneys/).
- **Tall things and aircraft in life.** [Hazardous objects and structures](https://www.casa.gov.au/operations-safety-and-travel/airspace/hazardous-objects-and-structures),
  Australia's Civil Aviation Safety Authority, which wants to hear of anything 100 m or taller. Ours are all lower.

Every height, reach and share in the game is authored for play unless marked. None of these sources endorses our mods.

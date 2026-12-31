# Huge machines and process machinery: how to have more of both (30 Dec 2026)

**Status (1 Jan 2027):** the survey and hub of list `hm`. **Designed in full, in twelve records of their own:** slices hm-s1 to hm-s15; what is built is in
each record and in `config/designs/hm.json`. **Has its go and is not built:** the cell hall (hm-s7), the last of the two waves [below](#the-order-to-build-in-31-dec-2026), and the gantry (hm-s5.1, s5.2). **Asks its own go still:** hm-s3.2,
hm-s5.3, hm-s5.5, hm-s9, hm-s10.6, hm-s12.4 and hm-s13.4. **Sketches:** hm-s16, and hm-s17 on the back bench.

## The order to build in (31 Dec 2026)

The owner asked for "quite a number of parts of it done as rapidly as achievable", with few sessions competing for the check, and gave these goes by card the same day [O].
The order and the split are the agent's [A]. **At most three sessions at once, each with its own mods; several pieces to one landing.**

| Wave | Session | Pieces, in order | Its own files | After |
| --- | --- | --- | --- | --- |
| 1 | Pictures | Every picture of both waves in one order, the trials hm-s15.4 and hm-s15.6, then the rule, hm-s15.7 | `assets/` | - |
| 1 | The yard | hm-s3.1, s3.3; hm-s8.1 to s8.4; hm-s12.2; hm-s13.1; then hm-s13.2 | D'thorga Chemistry, `PhobosFramework.Plants`, `PhobosFramework/Buildings` | Its pictures, but for heavy parts |
| 1 | Coal | hm-s10.4, hm-s10.7, then hm-s10.2 | D'thorga Industry, `PhobosFramework.World` | Heavy parts for hm-s10.2 alone |
| 2 | Cell hall | hm-s7.1 to s7.6 | D'thorga Chemistry, `PhobosFramework.Plants` | The yard |
| 2 | Hot metal | hm-s6.3 to s6.5, then hm-s14.1 to s14.9 | D'thorga Chemistry, `PhobosFramework.Plants` | The yard, and the owner's picks of both trials |

- **The second wave, in one session** (31 Dec 2026, by card [O]): "#1 along with Amortis names? I feel the two can work side-by-side." So: the kiln and the retort, then iron, then
  steel, then the cell hall, with the names of hm-s18 beside them. The owner asked for few sessions competing for the check, so one builds them all, in five landings.
- **The money** [O, by card]: "Up to US$8, all at once", for every picture of both waves. It replaces the US$5 for the three trials. The estimate was about 38 pictures at two tries
  each, roughly US$7 [mine].
- **The human dead** [O, by card] has its go, after the bone works. Its rules stand: a tick that is off on every bill, the witnesses, and its setting.
- **Everything huge or for a process is made by Amortis** [O], a company that sees life as one more source of profit. Every new machine takes its name and its
  description by [its record](amortis.md): a brochure whose every claim is true. The machines that exist are slice hm-s18; the company in play, a faction in orbit, and its
  letters are sketches to design, hm-s20 and hm-s19.
- **A good ships with its first use**: no billet before the arc furnace, no salt before the hall (card `hm-salt-first`), no heavy part before a stage that wants it.

## The twelve full designs (30 Dec 2026)

The owner asked for "some of the sketches" to be "turned into proper design files", and chose all four offered; then, the same day,
for more of them, and chose all ten that were left. Each record works out its rows below in full, with the owner's answers, and
**where it differs from a row here, the design stands**.

| Design | Slices | Rows here it works out | Its own rows |
| --- | --- | --- | --- |
| [Picturing gargantuan things](huge-pictures.md) | hm-s15 | HM1 to HM14 | HM75 to HM96 |
| [Steam and heat for a works](works-heat.md) | hm-s1, hm-s11 | HM15 to HM20, HM27, HM28 | HM100 to HM135 |
| [The cell hall](cell-hall.md) | hm-s7 | HM50 to HM61, HM72 | HM140 to HM179 |
| [The blast furnace chain](blast-furnace.md) | hm-s14 | HM65 to HM70, HM73 | HM180 to HM229 |
| [Cranes, heavy parts and the stockyard](heavy-lifts.md) | hm-s3, hm-s5 | HM23, HM24, HM29 to HM32 | HM230 to HM259 |
| [The rotary kiln and cement](kiln-and-cement.md) | hm-s6 | HM33 to HM36 | HM270 to HM297 |
| [The arc furnace and the forging press](arc-furnace-and-press.md) | hm-s8 | HM62 to HM64 | HM300 to HM325 |
| [Running a works](running-a-works.md) | hm-s2, hm-s4 | HM21, HM22, HM25, HM26 | HM330 to HM358 |
| [The open cut and its dredger](../world/open-cut.md) | hm-s10; hm-s16 as a sketch | HM41 to HM44 | HM370 to HM399 |
| [Tall things have height](tall-things.md) | hm-s12 | HM45 to HM49 | HM410 to HM431, HM500 to HM503 |
| [From a pilot plant to a world works](../world/scale-up.md) | hm-s9 | HM37 to HM40 | HM440 to HM459 |
| [The bone works, and the works as a prize](works-grim-side.md) | hm-s13 | HM71, HM74 | HM470 to HM488 |

**The next free row is HM504.**

**What the eight later records put right in the rows below:** the submarine has no `PhobosStagedBuildDef` and her dock's gate does not
move in the picture (HM23, HM30); the sling's drawing needs a vehicle, so a crane needs its own (HM29 to HM32); the lime kiln's oil burner is an upgrade
that needs Rimefeller (HM34); "a press" on the shared hydraulics is a line in a record's table, not code (HM63); a world works is not
counted in the cap of 40, which was asked of the owner for other factions' places, and it has no sleeping ledger to match (HM40).

**Where it came from:** the owner, 30 Dec 2026: "I absolutely love two things most of all when it comes to systems design: huge,
honking, machines, and process machinery. In what ways can we achieve these two goals in either a new way of doing things, or as
an adaptation of how we are sort of doing things already? Or maybe as a herein mix thereof?" And on the first plan: "Because of
the gargantuan size of some of the possible assets, we might need to research some new methods of how we are to do these."

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal, lean or figure, for the owner to
revise; **[S]** a named source, linked in [Sources](#sources); **[M]** measured or read with a tool in this session; **[code]**
read in our code, Defs or records; **[C]** general knowledge, unsourced; **[mine]** the agent's own arithmetic from a sourced
figure.

## Read this first

- **Size is nearly free to simulate, and dear to draw** [A, from measured figures]. A works is one look every 250 ticks
  (about 105 to 150 µs) whatever its footprint [code, `machine-systems.md`]. What size costs is picture memory, roofs and
  paths. So fewer, far larger units serve both loves.
- **How a gargantuan thing is pictured comes first** [O]. Part one (hm-s15) is about that, and every gargantuan unit waits on it.
- **The largest live in two places** [O: "Both, by kind"]: up to about the great bowl's size (25 x 25) on the home map; larger,
  or anything that creeps, is a place on the world map built in stages, with a map only on a visit.
- **Steam and heat are a ledger, never a flow model** [A]. This keeps the owner's choice for pipes, "Keep it: no rate"
  (20 Dec 2026, `chemistry.md` CH2).
- **Both furnaces are designed** [O: "Blast furnace chain too", against the agent's lean of the arc furnace alone].
- **No reactor, and no new mod** [O for the reactor, 15 Dec 2026, `walk-in-machines.md`; A for the mod]. Units belong to
  D'thorga Chemistry and world works to D'thorga Industry (`src/AGENTS.md`: a feature joins the mod for its audience).
- **The grim side follows the dealings rules the owner already set** (FC36 to FC45 in
  [the fine chemicals works](chemistry-fine-chemicals.md#part-four-dealings)): the decent route always exists and costs more; cruelty is
  faster; each dark act has its own setting; a deed is known only by who saw it. They are not asked again.

## The owner's answers in this session (30 Dec 2026, by card)

| Question | Options offered | The owner chose |
| --- | --- | --- |
| Which threads the record works out in depth | The works as one machine · Huge movers, not vehicles · Long machines, missing units · Scale-up to a world tile (any number) | **All four** |
| Where the very largest machines live | Both, by kind (the lean) · Home map first · World tile first | **Both, by kind** |
| The route for making metal at scale | Arc furnace and press (the lean) · Blast furnace chain too · Leave metals out | **Blast furnace chain too** |
| The unit taken furthest | The cell hall (the lean) · Steam and the powerhouse · The rotary kiln and cement · The gantry crane | **The cell hall** |
| A trial of the 3D method, which needs Blender installed | Research on paper first (the lean) · Yes, plan a trial now · No 3D | **Research on paper first** |

### The eleven cards, answered in D'thorga Companion (30 Dec 2026)

Each was in `config/decisions.json` and is taken out now that it is recorded here and acted on in the design named.

| Card | Asked | Options offered | The owner chose | Acted on in |
| --- | --- | --- | --- | --- |
| `hm-pixel-floor` | The rule for a picture past the services' reach | Judge by trial first (the lean) · A stated floor of detail · Always parts | **Judge by trial first** | `huge-pictures.md` HM91, HM95 |
| `hm-steam-grades` | Grades of heat | Three (the lean) · Two | **Three: high steam, low steam, warm water** | `works-heat.md` HM100 |
| `hm-crane-role` | What a gantry crane is for in a build in stages | Needed for heavy stages, with a dearer way round (the lean) · It only speeds a build · Needed for heavy stages | **Needed for heavy stages, with a dearer way round** | `blast-furnace.md` HM200; hm-s5 when it is designed |
| `hm-cell-kinds` | Kinds of cell | Membrane and mercury (the lean) · All three · Membrane only | **Membrane and mercury** | `cell-hall.md` |
| `hm-cell-salt` | Where the salt comes from | Our own brine and salt, and another mod's where loaded (the lean) · Ours only · Bought only | **Our own brine and salt, and another mod's salt where loaded** | `cell-hall.md` HM140 to HM146 |
| `hm-pilot-figures` | Which of the pilot's figures a world works takes | The average over its last working year (the lean) · Its best run · The average over its whole life | **The average over its last working year** | HM38 below; hm-s9 when it is designed |
| `hm-furnace-fuel` | The blast furnace's fuel | Charcoal (the lean) · Brown coal · Another mod's coal · All three, charcoal first | **All three, charcoal first**, with the note: "We could also use the asphalt (i.e. heavy fuel oil) from our D'thorga Chemistry mod and possibly the Bottled Gas all as supporting fuels." | `blast-furnace.md` HM185, HM205, HM222 |
| `hm-furnace-ore` | The blast furnace's ore | A world good (the lean) · Our own ore rock on maps · Mined steel counts as ore | In their own words: **"All three? ^ ^;;"** | `blast-furnace.md` HM191 to HM197 |
| `hm-cold-furnace` | What a furnace gone cold loses | Its lining, moderate, on at first (the lean) · Its lining, high, off at first · Nothing but time | **Its lining: moderate risk, on at first** | `blast-furnace.md` HM210, HM213 |
| `hm-home-size` | How large one thing may be on the home map | By picture budget, with about 625 cells as a guide (the lean) · 25 x 25 at most · Up to the dry dock's size | **By picture budget, with about 625 cells as a guide** | `huge-pictures.md` HM75 |
| `hm-next-unit` | Which unit is worked out next | Steam and heat as a ledger (the lean) · The rotary kiln · The blast furnace chain · The gantry crane | **Steam and heat as a ledger** | `works-heat.md` |

### Eight more, by card in the session that wrote the designs (30 Dec 2026)

| Question | Options offered | The owner chose |
| --- | --- | --- |
| Which sketches are written out as full designs | Steam and heat ledger · The cell hall · Picturing gargantuan things · The blast furnace chain (any number) | **All four** |
| How units are joined for sharing heat | One steam main (the lean) · A pipe for each grade · No pipe: neighbours share | **A pipe for each grade** |
| The powerhouse, since walk-in halls need Vehicle Framework | Plain building, inside later (the lean) · Walk-in from the start · Leave it a sketch | **Plain building, inside later** |
| How chlorine gets out | As ammonia and the tanks: always (the lean) · Leaks always, a burst behind a setting · Leaks only, never a burst | **As ammonia and the tanks: always** |
| How mined steel counts as ore | Same weight in, better grade out (the lean) · More steel out than in · Ore only: two ways, not three | **Same weight in, better grade out** |
| Which maps get our ore rock | By the world's seed (the lean) · On every new map, a little · Only where you turn it on | **By the world's seed** |
| What the mercury cell does until the ground model is built | Harm to its workers now, a tally for the ground (the lean) · It waits for the ground model · Workers only, for good | **Harm to its workers now, a tally for the ground** |
| The steelworks' process | Oxygen converter (the lean) · Open hearth · Both, by choice · Air-blown converter | **Both, by choice** |

### Twenty-one more, by card in the session that wrote the last eight records (30 Dec 2026)

| Question | Options offered | The owner chose |
| --- | --- | --- |
| Which home-map sketches are written out | Gantry crane and heavy lifts · Rotary kiln and cement · Arc furnace and forging press · Running a works (any number) | **All four** |
| Which that reach beyond the home map | The open cut and its dredger · Tall things have height · Scale-up · The grim side (any number) | **All four** |
| A gantry crane in a storm | It stops and pins itself; unpowered, it can run (the lean) · Pinning is your job · Wind only stops the work | **It stops and pins itself; unpowered, it can run**. Later the same day the running away was put on the back bench (hm-s17) |
| Heavy parts | A few true heavy parts (the lean) · Carried by hand as now · Everything over a weight | **A few true heavy parts**, with the note: "We could have possible third-party tie-ins and we also have that yet to be programmed low loader trailer." |
| A hot kiln that stops | It bends, with a small standby drive as the guard (the lean) · It bends, and hands can turn it · It only loses its heat | **It bends, with a small standby drive as the guard** |
| A town standing on the coal | Buy them out, or drive them out (the lean) · Only the decent way · No, pits only take empty land | **Buy them out, or drive them out** |
| What cement is for | A second way to build them (the lean) · Only new things use it · Replace the steel | **Replace the steel**: "because cement has MANY uses, especially if we move more towards heavy industry. It'd be a genuinely good gameplay loop in my mind as long as we handle it correctly and without making it a nuisance material." |
| What forgings are for | A better second way to the same part (the lean) · The greatest builds require them · New builds only | **Both** of the first two, "Although I feel with the latter, we might be reinventing factory floors all over again..." |
| The arc and the power net | It asks for headroom, and lights flicker (the lean) · It can trip the net · Just a heavy load | **It asks for headroom, and lights flicker** |
| How the stockyard keeps its heaps | One heap, counted in tonnes (the lean) · Real stacks on the ground | **One heap, counted in tonnes** |
| Care put off | Output falls, then a part fails (the lean) · Output only falls · It must stop when due | **Output falls, then a part fails** |
| Where the flow sheet opens | From any unit; the control room adds more (the lean) · Only from a control room | **From any unit; the control room adds more** |
| Tall stacks and low flyers | Pilots steer round it; an unlit one at night can be hit (the lean) · Pilots always steer round · Only enemies can hit it | **Pilots always steer round**: "I've found the AI for aircraft in the game to be rather terrible when it comes to pathfinding." |
| Whether others learn from a plume | Yes, they learn a works is running (the lean) · Yes, and it draws visitors and buyers too · No, looks only | **Yes, they learn a works is running** |
| How far a world works may jump past its pilot | Ten times a step (the lean) · Any size at once · Any size, no penalty | **Any size at once** |
| Bare coal on fire | Yes, and covering old faces is the guard (the lean) · Yes, with its own setting · No fires in the pit | **Yes, with its own setting**, on at first |
| When the pit's floor can be walked | Later, as a slice of its own (the lean) · From the very first version | **Later, as a slice of its own** |
| How the setting for the human dead starts | On (the lean) · Off · Never: animals only | **On** |
| How far the "no factory floors" test reaches | A shared rule for every game (the lean) · All our RimWorld mods · Only these designs | **A shared rule for every game**, "but as per the usual, I still believe in exceptions, however rare." |
| Which builds ask for forgings | The huge new ones, and the submarine's next hull (the lean) · Only the huge new ones · Every large build we have | **The huge new ones, and the submarine's next hull** |
| Cement with no kiln | Any stone, limestone gives more (the lean) · Limestone or marble only · Bought or kiln only | **Any stone, limestone gives more** |

## What stands already

Read from the records and the Defs, so that nothing below is an older row under a new name.

| What | Where | State |
| --- | --- | --- |
| Thirteen continuous works and tanks on the plant layer (moles, vessels, devices, heat); the largest is the 6 x 4 crude column | [Building systems](../archive/building-systems.md) BS1 to BS14, [chemistry](chemistry.md), [fractional distillation](chemistry.md#fractional-distillation-crude-oil-split-into-its-cuts-in-dthorga-chemistry-13-dec-2026), [the tank farm](../archive/tank-farm.md) | Built |
| Our own gas, liquid and heated pipes, with no rate or pressure | `chemistry.md` CH2, `tank-farm.md` TF3, TF8 | Built |
| Stepped work (a batch through named steps, with dirt) | [One systems model](machine-systems.md) MS21, ms-s11 | Built, with no user yet; the first is the leaching tank (fc-s20), then the kettle (fc-s2) |
| One model for every machine: wear, heat, the power-net ledger, shedding, breakdowns by use | `machine-systems.md` MS1 to MS24 | Built but the measuring (ms-s6) and two sketches |
| A build in stages as a Def any building may use, with a parts bill by role | [Her yard](../archive/strategic-submarine-yard.md) YD32 to YD34 | Built |
| A refit in stages | `strategic-submarine-yard.md` YD17 to YD23 | Built, for the submarine only |
| Walk-in generator halls, 6 x 4 and 9 x 6, with a real inside | [Walk-in machines](../archive/walk-in-machines.md) WR1 to WR19 | Built; what an open inside costs is read from an ordinary recording, and nothing waits for it (the owner, 30 Dec 2026) |
| The 25 x 25 great bowl, the valley telescope on its own world tile | `archive/radio-huge-telescopes.md` HT1 to HT17 | Built |
| Power places and radar sites built in stages on the world map | `archive/remote-power.md` RP11, [over the horizon](../archive/radio-over-the-horizon.md) | Built |
| Halls in towns and places on the world map, with no map and no tick, 40 at most | [World industry](../world/world-industry.md) IN1 to IN54 | Slices 1 to 4 built; your own halls (wi-s5) and visits (wi-s7) are sketches |
| Buried fuel and water lines, power lines, undersea cables | [World lines](../world/world-lines.md) WL1 to WL29 | Built; far wells and oil rigs are sketches |
| The vehicles' flow sheet | [Vehicle schematic](../archive/vehicle-schematic.md) SC1 | Built (Framework 0.363.0), for vehicles only |
| Shared hydraulics, wearing tools, the balance rule | [Working machines](../archive/vehicle-working-machines.md) | Built; "a fixed crane" and "a press" are named as buildings that could use them, and none does |

**Designed elsewhere and not repeated here:** the sulphur chain and contact acid (CH11), superphosphate (CH12), nitric acid
(CH13), soap, methanol and biodiesel (CH15), the deep crude column (FD7), hydrogen from naphtha (FD6), the soda pulp mill
(GZ26), the chlorate cell (SP21), the grain mill and its kin (FP5 to FP11), the kettle and the fine chemicals (FC rows), far
wells and oil rigs (WL22 to WL28), the Fossor's world quarries (F5).

**Found in no record before this one** [M, by search of `docs/` and `config/designs/`]: steam or process heat as a network, a
cooling tower, a flow sheet of a whole works, cement or a rotary kiln, a chlorine and caustic plant, a blast or arc furnace of
ours, a forging press, a gantry or travelling crane, a stockyard with a stacker, a bucket-wheel excavator, an overland
conveyor, scale-up from a pilot plant.

## Part one: picturing gargantuan things (hm-s15)

### What binds a huge picture today (HM1)

| Limit | The figure | From |
| --- | --- | --- |
| The paid services' largest picture | OpenAI: 3,840 px longest edge, 3 to 1 at most. fal: fixed shapes; the largest returned was 4,800 x 3,584 | `scripts/art/openai_images.py`, `fal_images.py`, `ac130u-paid-record.md` [code] |
| The "1.5 times drawn size" rule | At 128 px a cell it runs out at 20 cells (3,840 px) or 25 cells (4,800 px) | `assets/AGENTS.md`; the division is [mine] |
| What we ship past that | The submarine at about 83 px a cell on a 3,840 px master, enlarged about 1.5 times to 5,888 px; the AC-130U at 86; the C-27J at 120 | Their records and installed headers [M] |
| The largest texture | Our records say "4,096 pixels at most" with **no source**; no limit was found in the game's loader for packed pictures, and the engine states the card's own limit or 16,384, whichever is less (`huge-pictures.md`); the submarine ships at 5,888 | `vehicle-ac130u.md`, `vehicle-c27j.md` [code]. **Not measured in the game** |
| Memory | About 1.33 bytes a pixel with alpha (BC7 and its zoom chain) and 0.67 for an opaque mask (BC1), held whether drawn or not; four times that when a height down the zoom chain is not a multiple of four | The rates from installed `.dds` headers [M]; the packing rule from `external/phobos-modkit/docs/rimworld-textures.md` [code]. **Every figure is worked out; none is read from the card** |
| Canvas sides | In steps of 256 px, so the picture stays packed | `damage-marks.md` [code] |
| Facings | A building needs one picture and the game turns it; a paintable vehicle needs six | The Defs [code] |
| Moving parts | A part printed into the map mesh costs nothing a frame; a moving one costs a mesh a frame while on screen (the great bowl: nine, and twelve lamps by night) | `CompBowlReceiver.cs` [code] |
| Lifting | "an overlay can only turn flat": the Fossor's arm turns and never lifts | `vehicle-excavator.md` [code] |

**The owner has met this three times, and chose the whole picture at less detail each time** [O]: the submarine whole, over
sections joined or a local upscaler (card `sh-outside-drawing`, `strategic-submarine-hull.md`); the AC-130U at 86 px a cell,
over her wings as a second picture; and the C-27J in two halves was judged not worth it. Painted floors showed a grid, which is
why a surface that repeats is drawn by script (`drawn-patterns.md`). The local upscaler is marked "not for shipped art".

### The methods (HM2 to HM11)

| Row | Method | Ours already? | Good for | What is not known |
| --- | --- | --- | --- | --- |
| HM2 | **A kit of parts laid out by data, printed into the map mesh.** A vessel, a stack, a pipe run, a truss, a stair: each drawn once, alone on white, and shared by every unit. A layout says where each stands. **The same layout names the plant's vessels, so a works is drawn as it is piped** [A] | The wire dipoles ("about 160 MB" for a picture each, "under 1 MB" as parts; `radio-hf.md`), upgrade looks (`UpgradePicture.cs`), parts drawn alone on white (`assets/AGENTS.md`). **New** as the layout of a whole unit | Blast furnace, cell hall, column trains, pipe racks | Whether parts by different tries sit together as one painting; how light and shadow agree. The blast furnace trial (HM13) answers by eye |
| HM3 | **Sections that repeat, and stretched strips**, drawn by script from a generated picture's colours and grain | Drawn patterns (`draw_patterns.py`); the dipole's strip | A kiln's shell, a crane's girder, a conveyor; a kiln turning shown as a strip that slides | Whether a section with structure (rivets, tyres, girth gears) reads as painted |
| HM4 | **The body as terrain** | The dry dock: its basin, floor and water are terrain, and only the gate is a picture | The benches of an open cut, pits, basins, stockyards, foundations | Terrain's pixels a cell: our 64 is an inference |
| HM5 | **One works as several adjoining buildings**, drawn apart or cut from one master | The VLF great station (two buildings from one 1,024 x 2,048 master). Factorio's makers build their oil refinery from four models [S] | A furnace, its stoves, its cast house and its skip as separate things, which may also fail apart | Nothing; it is how we work now |
| HM6 | **A plan drawn by script that every part is drawn to** | The submarine's stage plans, the aircraft plans | Keeping a kit or a row of sections true to one whole | Nothing |
| HM7 | **A 3D model made by script and rendered flat, then painted in our look.** One model gives the plan, the shadow, every stage of a build and every height | **New.** `archive/image-routes-research.md` calls it "Later experiment: the biggest set-up"; a depth-guided picture was tried once (8 Nov 2026) and ships. Factorio's makers model in Blender and render in layers the game puts back together [S] | The crane, the dredger, the furnace | See [the 3D method on paper](#the-3d-method-on-paper-hm7) |
| HM8 | **Painting in overlapping tiles under one small master** | **New, and not leaned to** [A]. Tiled methods join their tiles "without explicit global coherence" [S], and our own painted floors showed a grid | Large plain surfaces only | Whether a guide picture holds the tiles together well enough to ship |
| HM9 | **Less detail for the hugest, as a stated rule** | Chosen three times [O], never written as a rule. The 1.5 times rule is written for vehicles | Anything past the services' reach | The floor, in pixels a cell. Card `hm-pixel-floor` |
| HM10 | **Booms and jibs that lift**, by projecting rods and discs as the great dish's head does | `CompSkyMount.cs` projects a tilting head; **new** for a crane's jib or a bucket wheel's boom | What a flat overlay cannot do | Its cost a frame for a long boom |
| HM11 | **A picture budget tool**, in phobos-modkit for every game: megabytes from pieces, facings, pixels and the packing rule, before a picture is paid for | **Built** (kit 1.361.0, `picture-budget`). Figures were worked out by hand in records before | Every design here states its budget before any art | Nothing; it is arithmetic the kit already holds in `textures.py` |

### Measuring, trials and stages (HM12 to HM14)

| Row | What | Detail |
| --- | --- | --- |
| HM12 | **Two measurements, asked of the owner when hm-s15 is planned** | The largest texture the game truly takes (a test picture at 8,192 and at 16,384 px on a copy of the game's mods), and graphics memory read from the card for one huge picture, packed and not. Nothing attaches to the owner's game without asking. Then the "4,096 at most" sentences are put right |
| HM13 | **Three trials, cheapest first, each on the owner's go** | **The rotary kiln** by sections and a strip (HM3): mostly script. **The cooling tower** as one picture: the control case, inside every limit. **The blast furnace both ways**: as a kit of parts (HM2) and as one whole picture at less detail (HM9), side by side on the owner's cards, because how a thing looks is only the owner's to judge. Paid pictures follow the paid rules (`--dry-run`, `--max-usd`); the graphics card only with the game closed |
| HM14 | **A stage's picture is the parts that stand so far** | With a kit (HM2) or a model (HM7), a build in stages needs no picture of its own for each stage: stage three shows the parts of stages one to three. Today each stage of the submarine is a whole picture (three at 1,280 x 5,888) |

### The 3D method on paper (HM7)

The owner chose **"Research on paper first"**: nothing is installed and no trial is planned. They decide on Blender after
seeing the kit of parts and the sections in their trials.

- **What it would be:** a script builds the unit from plain solids (a process unit is mostly cylinders, spheres, pipes,
  trusses and stairs), from the same layout as HM2. Blender renders it straight down, without perspective, at any size and in
  layers. A painting pass in our look follows, with the render as its guide, as the depth-guided picture of 8 Nov 2026 was made.
- **What it gains:** every stage of a build from one model (parts hidden by stage); true shadows and heights for tall things
  (HM45); a turning or lifting part rendered at each pose; the same model at a new size without a new painting of the whole.
- **What it costs:** a model for each unit, written and kept; a look to match by a painting pass that is itself unproven at
  size; one more program on the owner's PC (about 1 GB).
- **Its licence:** Blender is free under the GNU GPL. Blender's own answers say "the work you create in Blender is your sole
  property", and that scripts which are shared or published "have to be made available under the GNU GPL as well, if they use
  Blender Python API calls" [S]. So the pictures would be ours without condition, and **a modelling script of ours in this public
  repository would have to carry the GPL** [A, the agent's reading of that page; to be checked against
  `external/phobos-modkit/rules/licences.md` before any is written].
- **Lessons from those who work this way** [S]: Factorio's makers render each machine "in multiple layers" and put it together
  in the game; they found that rendering again at a higher resolution was not only more pixels, because "shaders and details
  start working differently"; and their largest building is four models, not one.

## Part two: the works as one machine

### Steam and heat as a ledger (hm-s1; HM15 to HM20)

Today each plant keeps its own heat, and one line shares it: the heated asphalt line takes the crude column's spare heat first
(TF8, built). A real works is joined by its heat far more than by its pipes.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM15 | **A heat ledger for a works.** Units on one steam main are one sum a look, as a power net is one sum (MS7). Heat comes in grades: high steam, low steam, warm water. **Heat passes only down the grades** [C: it is the second law] | **Lets** a hot unit pay for a cool one. **Stops** burning fuel to heat what another unit's waste could heat. **Changes** where units stand: beside each other. **Noticed by** every unit's lines and the works' screen (HM21) | None |
| HM16 | **Who gives and who takes.** Gives: the ammonia converter (built; it gives heat off), a contact acid plant (CH11, design), the crude column's spare heat (TF8). Takes: reboilers and the deep column's furnace (FD7), kettle jackets (FC7), the pulp digester (GZ26), the heated asphalt line and tank, room heat (TF9) | **Lets** an acid plant be worth building for its steam alone. A real double-contact plant of about 240,000 tonnes a year raises 30 tonnes of steam an hour at 40 bar and 400 °C from its excess heat [S] | None |
| HM17 | **A boiler** makes up what the givers lack, on fuel oil, bottled gas, wood gas or a works' off-gas | **Lets** a works start cold. **Noticed by** the fuel store | Low |
| HM18 | **A cooling tower** takes the heat nobody wants, and loses water as it does: 9 x 9, with a plume. Real natural-draught towers reach about 200 m tall and 100 m across; the warm air rises by itself, with no fan [S] | **Lets** a works run in summer. **Stops** running hot units with nowhere to shed. **Changes** water into a thing a works drinks. **Noticed by** the map (a plume seen from far), the water supply, HM48 | None |
| HM19 | **When heat is short**, takers are served in an order the player sets, and each one that goes without says so on its own line and in one message | **Stops** a silent slow-down. **Noticed by** the alert the machines share | Low: seen coming |
| HM20 | **The asphalt line joins the ledger as its first user**, and stays as built until then | None new | None |

**Engine and cost** [A]: one sum a works a look (every 250 ticks), never a rebuild of a net, as MS7's rule says. Grades are
named values in XML. hm-s1.1 to hm-s1.4 are built. **A next game would need** only its own list of
givers and takers: the rule holds no game in it.

### The works on one screen (hm-s2; HM21, HM22)

**Designed in full in [its own record](running-a-works.md).** These are the rows it began from.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM21 | **A flow sheet of the whole works**, drawn from the pipe net and the heat ledger: each unit a symbol coloured by its stage, each stream a line with its moles and its heat. It uses the vehicles' flow sheet drawing (SC1) | **Lets** the player see why the kettle is slow: the converter two units away is cold. **Changes** fault finding from walking round to reading. **Noticed by** nothing outside the colony: stated, not by accident | None |
| HM22 | **A control room**: a desk where the screen opens, and where a watch-keeper's skill shortens the time to notice a fault. X15 in `remote-mail-and-data.md` already designs a control room for far devices; this is its use at home | **Lets** a skilled person be worth a seat. **Noticed by** the work tab | None |

When it is designed, the screen says how it meets each of the seven lines for screens (`rules/designs.md`).

### Plants that go up in stages, with heavy lifts (hm-s3; HM23, HM24)

**Designed in full in [its own record](heavy-lifts.md).** These are the rows it began from.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM23 | **The largest units go up as a frame in stages**: foundations, steel, vessels, piping, lining, first heat. The mod extension `PhobosStagedBuildExtension` on the building's own Def, with the goods for each stage, as the submarine has (no `PhobosStagedBuildDef` exists: the name was wrong here until 30 Dec 2026) | **Lets** a works be a project, with many hands at once. **Stops** a furnace appearing in a day. **Noticed by** the region, as her building is (`NoticedWorks`) | None |
| HM24 | **A heavy part is a load.** A column's shell or a furnace's bell is made at a bench or bought, carried on the low loader (ll-s3 names a prime mover), and set in place by a crane. The mobile crane sketched beside the Fossor waits "until something heavy needs lifting" [code]: this is that | **Changes** a build into a move as well. **Noticed by** the road, the yard and whoever watches the road | Low |

### Turnarounds (hm-s4; HM25, HM26)

**Designed in full in [its own record](running-a-works.md).** These are the rows it began from.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM25 | **A works is taken down after so many working days**, opened, cleaned and re-lined as a refit in stages, as the submarine's overhaul is (YD17 to YD23) | **Lets** care be planned for a quiet season. **Stops** running a works for ever on small mends. **Noticed by** the works' output and its buyers | Low: planned by the player |
| HM26 | **Fouling is the dirt.** Coke in a furnace, scale in a boiler and salt on a membrane build with use and are cleaned away, by stepped work's own dirt (ms-s11) and breakdowns by use (ms-s10) | **Lets** a put-off turnaround show as falling output before it shows as a failure | Low |

### The powerhouse (hm-s11; HM27, HM28)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM27 | **A walk-in hall with a boiler and a steam turbine**: the steam main's home, making power from high steam and passing low steam on to the works | **Lets** a works make its own power from its own waste. **Noticed by** the power net | Low |
| HM28 | **Its fuels**: fuel oil, piped asphalt (as the hall already burns it, TF9), wood gas (the tune the owner kept, WR17), blast furnace gas (HM69) | **Changes** an off-gas from a thing flared into a thing worth piping | Low |

**Not a reactor** [O, 15 Dec 2026: "nuclear power in the modding community for Rimworld is already well accounted for"].
**It waited** on a recording of what an open inside costs; no more. Asked whether dropping the Osprey cabin's recording covers the
generator hall's too, the owner said "Yes, that covers the generator hall too, to an extent" [O, 30 Dec 2026]. The agent reads that as
[A]: nothing waits for it and nobody asks for it; if a hall stands open in an ordinary recording, its cost is read there, and a powerhouse
much larger than the hall is looked at the same way once it is built. **To settle when planned** [A]: the generator halls moved
to the vehicle part of the Framework (fh-s2.2), so they are on the build menu only with Vehicle Framework; a powerhouse for
Chemistry must not need vehicles.

## Part three: new ways to be huge

### Machines on rails (hm-s5; HM29 to HM32)

**Designed in full in [its own record](heavy-lifts.md).** These are the rows it began from.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM29 | **A carriage that travels one line.** A building with a track and a carriage whose place along it is one number. It is drawn moving by frame time, finds no path, and costs nothing at rest. Not a railcar, which the owner set aside (22 Nov 2026) | **Lets** a very large thing move without being a vehicle | None |
| HM30 | **A gantry crane over the dry dock and the yard.** Belfast's Samson and Goliath span 140 m, lift 840 tonnes each and run on an 800 m track across the dock and the assembly area [S] | **Lets** a heavy stage be set in one lift. **Changes** the yard's days (card `hm-crane-role`). **Noticed by** anyone who sees the yard: a crane that size says what is built there | Low |
| HM31 | **An overhead crane in a hall**, for the generator hall's large repairs (WR16) and the powerhouse | **Lets** a cracked head be lifted, not dragged | None |
| HM32 | **A stacker and reclaimer over a stockyard**, with the crusher that was parked (UH16) at its head | **Lets** bulk solids be kept by the heap. **Stops** a thousand hauling trips. The stockyard itself is built (hm-s5.4) | None |

It lifts by the hydraulics, the wearing tools and the balance rule that are already shared, and hangs its load by the sling's
drawing (`src/PhobosFramework.Vehicles/Sling/`) [code].

### Long machines by zone (hm-s6; HM33 to HM36)

**Designed in full in [its own record](kiln-and-cement.md).** These are the rows it began from.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM33 | **A machine whose length is its residence time.** Its zones are vessels in a row inside one plant, each at its own heat, with the charge moving down the row. The engine already holds several vessels in a plant [code, `ProcessPlant.Vessels`]; no built plant uses them as zones. It is the flow reactor beside the stirred tank | **Lets** a longer machine convert more, honestly. **Changes** a works' size from a number into a shape | None |
| HM34 | **The rotary kiln, first.** By material flow a real kiln has a preheating zone, a calcining zone, a burning zone and a discharge end; the burning zone reaches 1,400 to 1,450 °C [S]. Ours: 4 x 30 [A], turning, glowing at its hot end, fired by the oil burner the lime kiln already has | **Lets** lime become cement clinker. **Noticed by** the night: a kiln lights its yard (BS11) | Low |
| HM35 | **Cement, and what it is for**: the dry dock's basin, a dam, an airstrip, a road base, a silo. Limestone burnt to lime gives off carbon dioxide [C]; the mass balance is written when the unit is planned | **Changes** concrete from a recipe into a works | None |
| HM36 | **A tie to concrete that is already in the owner's game**: `VFEC_BlocksConcrete` and a concrete press, from Vanilla Factions Expanded - Classical [M, `query-defs.py`] | **Lets** our cement feed another author's blocks, optionally | None |

The deep column's trays (FD7) are the same thought for a column; it stays FD7's.

### Scale-up as play (hm-s9; HM37 to HM40)

**Designed in full in [its own record](../world/scale-up.md).** These are the rows it began from.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM37 | **Bench, pilot plant, works.** A process is proved small at home, then built huge on a world tile, and **the huge works runs as the pilot ran** | **Lets** a colony own a works too large for any map. **Stops** a far works being a number typed by us | None |
| HM38 | **What the pilot logs**: its yield, its heat and power for each tonne, its wear and its stoppages, from the machines' one log | **Changes** a home plant into a thing worth tuning before it is copied (card `hm-pilot-figures`) | None |
| HM39 | **Scale by real rules.** A plant's cost rises more slowly than its size: the "six-tenths" rule, by which twice the size costs about half as much again; the exponent runs from about 0.3 to 1 by the kind of plant [S, lecture notes; the 1947 article it is credited to was not read, so the credit is **unverified**]. Heat lost falls with size, as surface falls against volume [C] | **Lets** size pay, as it does in life | None |
| HM40 | **The works on a world tile** is one of your own halls (IN33, wi-s5): a ledger with no tick, inside the cap of 40 places, with a map only on a visit (wi-s7). Asleep it is a ledger of what it did awake, as [places that sleep](../world/places-that-sleep.md) has it | **Noticed by** the towns that buy from it, and by raiders (IN40, behind its setting) | Low |

### The open cut and its dredger (hm-s10; HM41 to HM44)

**Designed in full in [its own record](../world/open-cut.md).** These are the rows it began from.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM41 | **An open cut as a place on the world map**, built in stages: stripping, benches, the machine. Its body is terrain (HM4). It is the machine the Fossor's world quarries (F5) and world industry's mines lack | **Lets** a colony dig at a size no vehicle can | None |
| HM42 | **A bucket-wheel excavator as its last stage.** Bagger 288 is about 220 m long and 96 m high, weighs about 13,500 tonnes and moves about 240,000 cubic metres a day [S]. Ours is drawn far smaller than life [A]. A visit shows her at work | **Changes** the place's output by an order. **Noticed by** every traveller on the tile | None |
| HM43 | **An overland conveyor as a new kind of world line**, carrying solids from the cut to a works. World lines carry power, fuel, water and data today, never solids | **Stops** a road train a day. **Noticed by** raiders: a line is a thing to cut | Low |
| HM44 | **A briquette and gas works beside the pit.** The Latrobe Valley did this: the Gas and Fuel Corporation of Victoria was formed in 1950 to build a brown coal gasification plant at Morwell on the German Lurgi process, fed with briquettes from the State Electricity Commission, and its gas went to Melbourne by high-pressure pipeline from 1956 [S]. `world-industry.md` already takes that valley as its picture of wet coal burnt where it is dug | **Lets** town gas reach home by a world line of the kind already built | None |

### Tall things have height (hm-s12; HM45 to HM49)

**Designed in full in [its own record](tall-things.md).** These are the rows it began from.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM45 | **A stack, a flare, a column and a tower have a height** in metres, as aircraft in the air now have (gp-s5, built) | The ground of the four rows below | None |
| HM46 | **A stack lifts fumes off the yard**: what leaves at the top does not foul the rooms below. The four vents and the workstation fumes are designed and deferred (`ventilation-and-hydrogen.md`) | **Lets** a dirty unit stand near people. **Stops** building one with no stack | Low |
| HM47 | **A hazard to low flyers**, ours and others' | **Changes** where an airstrip may lie. **Noticed by** pilots, and by an attack run planned over a works | Moderate; follows the aircraft rules' own settings |
| HM48 | **Seen from far.** A plume by day and a flare by night tell others a works is here and running, by what they could truly see | **Noticed by** other factions' plans (`faction-attacks.md`), travellers, towns | Low |
| HM49 | **An aerial on a stack.** Height above ground is worth a great deal at VHF [C]. **Not found** in `systems/radio-links.md` or `radar-and-sensors.md` by search [M]: to be read in full, with the radio rules, before this is designed | **Lets** a works be a radio site | None |

## Part four: the missing units

### The cell hall (hm-s7; HM50 to HM61): written furthest

Four records already wait for it: the submarine's chlorate cell names its source only (SP21); the boron refining needs chlorine
and no plant makes it (FC62); the soda pulp mill needs caustic (GZ26); the soap kettle needs lye (FP10). Clean-up of water
(CH29) could use its bleach.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM50 | **A hall of cells that parts brine by electricity** into chlorine, caustic soda and hydrogen | **Lets** four waiting designs be supplied at home. **Changes** salt into a thing worth hauling | Low |
| HM51 | **The reaction, in balance**: 2 NaCl + 2 H2O → Cl2 + H2 + 2 NaOH. The process "yields equivalent amounts of chlorine and sodium hydroxide (two moles of sodium hydroxide per mole of chlorine)" [S]. For each tonne of chlorine: 1.65 t of salt and 0.51 t of water in; 1.13 t of caustic soda and 28 kg of hydrogen out [mine, from molar masses; in and out both come to 2.16 t] | **Stops** value from nothing: the three products always come together, wanted or not | None |
| HM52 | **Three kinds of cell.** Total energy for a tonne of chlorine: about 3.4 MWh for mercury cells, 3.3 for diaphragm cells, 2.8 for membrane cells [S, Royal Society of Chemistry]. The membrane cell is the European Union's best available technique [S] | Card `hm-cell-kinds` | See HM72 |
| HM53 | **Where the salt comes from.** The owner's game has `VCE_Salt` (Vanilla Cooking Expanded) and no chlorine good but three aircraft bombs [M, `query-defs.py`] | Card `hm-cell-salt` | None |
| HM54 | **In the plant model**: stores for brine, chlorine, hydrogen and caustic liquor; one vessel for the cells, driven by the device kind `cell` the layer already has (the hydrogen cell uses it) [code]. Whether its five substances exist in Chemistry's Defs is read when it is planned | None new: it is one plant, one look | None |
| HM55 | **Its power is its cost.** It is the heaviest steady load a works has, on direct current. It joins the power-net ledger and sheds by turning its cells down before a bank runs flat, as the shared rule on stored charge asks | **Changes** when a colony runs it: with spare power. **Noticed by** every other machine on the net | Low |
| HM56 | **Chlorine is the danger.** It leaks, vents and can burst as ammonia and the tanks do, **always, with no setting** [O, by card, 30 Dec 2026]; the design is HM158 to HM161 in `cell-hall.md` | **Stops** a hall beside bedrooms. **Noticed by** everyone downwind, the doctor | High [A], with no setting by the owner's word |
| HM57 | **Where each product goes**: chlorine to the boron refining (FC62), to bleach with caustic [C], and with hydrogen to hydrochloric acid [C]; caustic to the pulp mill (GZ26), and the soap kettle (FP10). The chlorate cell (SP21) starts from brine, so it shares the hall's brine works and takes none of its chlorine or caustic (`cell-hall.md`, HM166); hydrogen to the ammonia converter by our gas pipe, beside the hydrogen cell | **Lets** one hall feed five works | None |
| HM58 | **What it is built from**, by role: cells, a rectifier, busbars, brine pumps, a chlorine header. Intermediate parts, not a pile of steel, as the owner prefers (19 Nov 2026) | **Lets** the hall be a project | None |
| HM59 | **Its picture**: one cell drawn once and repeated in rows by script, with busbars as strips (HM2, HM3). It is the natural first use of the kit of parts | Paid art for one cell, a rectifier and the header; two tries each | None |
| HM60 | **Its size** [A]: two sizes, as the generator halls have, and not a bank for each few cells, because each building is a look and each look costs about 105 to 150 µs | Card `hm-home-size` touches it | None |
| HM61 | **Its radio noise** is judged by the four layers every machine goes through (`radio-machine-noise.md`), when its Def exists. Nothing is claimed for it here | **Noticed by** the colony's own receivers | None |

**Sold or not** (`rules/trade.md`): chlorine, caustic soda and bleach each need a row in `config/trade-stock.json` in the commit
that makes them. **Words:** the texts of SP21, FC62, GZ26 and FP10 are read again when the hall is built.

### The arc furnace and the forging press (hm-s8; HM62 to HM64)

**Designed in full in [its own record](arc-furnace-and-press.md).** These are the rows it began from.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM62 | **An electric arc furnace melts scrap.** It takes about 440 kWh for a tonne of steel, against a least possible of about 300 [S]; a modern heat takes about an hour from tap to tap [S, a patent]; its graphite electrodes are eaten as it works [S] | **Lets** wrecks, slag and mech hulks become clean steel by the tonne. **Changes** the power net: the heaviest sudden load a colony has. **Noticed by** every radio in range: it is judged by the machine noise layers, and nothing is claimed here | Low |
| HM63 | **A forging press**, on the shared hydraulics that already name "a press" [code] | **Lets** a hot billet become a heavy forging | Low |
| HM64 | **Heavy forgings as parts of other bills**: the submarine's hull rings, a hall's crankshaft (WR19), a gun's barrel. An intermediate part, as the owner prefers. `bills tree` is run before and after any bill changes | **Changes** what the largest builds wait for: a press, not more steel | None |

### The blast furnace chain (hm-s14; HM65 to HM70) [O]

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM65 | **The furnace and its stoves.** Three or four tall stoves heat the blast in turn, and the furnace's own gas is the fuel they burn [S] | **Lets** new iron be made from ore, where the arc furnace only melts what exists | None |
| HM66 | **A campaign of years.** The wear of the hearth's lining is what ends a campaign, and relining a large furnace takes two to three months [S] | **Changes** a furnace into a thing lit once and kept | See HM73 |
| HM67 | **Its fuel.** No coal, coke, peat or lignite good exists in the owner's game, only a decorative coal burner [M, `query-defs.py`]. Wood heated without air gives charcoal, a fuel gas, tar and a watery acid holding acetic acid and methanol: for a tonne of air-dry hardwood, about 50 kg of acetic acid, 16 kg of methanol and 190 kg of tars [S, the FAO]; charcoal came to about a fifth to two fifths of the wood in one study of 45 species [S] | Card `hm-furnace-fuel`. The retort's wood gas is the tune the owner kept for the hall (WR17), and its methanol is CH15's | None |
| HM68 | **Its ore.** The game mines steel ready-made, and no iron ore good exists in the owner's game [M] | Card `hm-furnace-ore` | None |
| HM69 | **Nothing is wasted.** Gas to the stoves and the powerhouse (HM28); slag to cement (HM35) and road base | **Lets** the furnace pay the works round it | None |
| HM70 | **A steelworks** turns the iron into steel, and joins the press (HM63). Written only when the furnace is planned | None yet | None |

**The game's smelter stays as it is** for small work: the owner's choice of it over a glass furnace of ours (22 Nov 2026) is
kept, and this chain sits beside it. **The agent's lean, recorded:** the arc furnace and press alone, because the game has no
coal and is a world of scrap; the owner chose the full chain.

## Part five: the grim side (hm-s13; HM71 to HM74)

**Designed in full in [its own record](works-grim-side.md).** These are the rows it began from.

HM73 is built with the blast furnace (hm-s14) and is told here with its kin. By the dealings rules (FC36 to FC45). Each dark act below is the player's own order, shows its consequence first, and has its
own setting.

| Row | What | The decent route | The grim route | Risk |
| --- | --- | --- | --- | --- |
| HM71 | **A rendering and bone works**: tallow for the soap kettle (FP10), bone meal as the phosphate the soil record still lacks (`farming-soil.md`), glycerol. John Bennet Lawes's process, "treating bones or mineral phosphates with sulphuric acid", was patented in November 1842 [S, Rothamsted]. Tallow as a rendered good is already an idea in `archive/vfe-factory-additions.md` | Carcasses and slaughter waste: it costs a herd | The dead after a raid: free, and at once. Known to those who saw it | Low to people; a setting, on by the owner's word only |
| HM72 | **The cheap cell.** A mercury cell makes strong caustic with no evaporator; older ones lost 100 to 200 g of mercury for each tonne of chlorine [S] | The membrane cell: dearer to build, cleaner | The mercury cell: cheaper, and it poisons the river (CH34) and the ground (CH19 to CH33) | Moderate: slow, and seen coming |
| HM73 | **A works that must never go cold.** BS13 is built: a plant keeps its heat and takes hours to warm. New here: a furnace that goes cold with its charge in it loses its lining, and its next campaign starts with a relining in stages | Standby power, shedding it last, a banked fire | Running it by people who may not leave it | Card `hm-cold-furnace` |
| HM74 | **The works as a prize and a target.** Pointers only: the works as a prize is fc-s14; raids on halls are IN40, behind a setting that starts off; plans of attack are `faction-attacks.md`. A plume and a flare tell others (HM48) | None new | None new | As those records grade it |

## The cards

All eleven are answered and recorded under [the owner's answers](#the-eleven-cards-answered-in-dthorga-companion-30-dec-2026).
None is open for this record.

## Checked against the other designs

Each record below gained the line named, in the commit that wrote this record.

| Record | What changed there |
| --- | --- |
| `tank-farm.md` | TF8: the heat ledger would take the asphalt line in as its first user (HM20) |
| `computers-kit.md` | MH5: the liquid loop is the foot of the heat ledger (HM15) |
| `building-systems.md` | BS14: "a boiler" is HM17 |
| `chemistry.md` | CH11 gives steam (HM16); CH12 may take bone meal (HM71); CH15's methanol also comes from the retort (HM67). CH34 (the river) and the plume rows were not changed: HM72 points to them from here |
| `strategic-submarine-plant.md`, `colony-gazette.md`, `farming-production.md` | SP21, GZ26, FP10: chlorine or caustic from the cell hall (HM57) |
| `chemistry-fine-chemicals.md` | FC62: chlorine is made by the cell hall or bought. **fc-s20 gains no `after`**: the owner's road to the first kettle is not made longer |
| `vehicle-excavator.md` | The crane sketch's heavy load is HM24; F5 points to the open cut (HM41) |
| `vehicle-low-loader.md` | Its record names HM24 ("a section of a pressure vessel as a load"): read there on 30 Dec 2026, so nothing is owed |
| `world-industry.md`, `places-that-sleep.md` | IN33 and the sleeping ledger: scale-up (HM37 to HM40) |
| `world-lines.md` | A solids line as a possible kind (HM43) |
| `vehicle-schematic.md`, `walk-in-machines.md`, `radio-machine-noise.md`, `universal-hoppers.md` | SC1 (HM21); WR17 (HM28, HM67); the arc furnace and the rectifier as machines to judge (HM61, HM62); UH16 (HM32) |
| `strategic-submarine-hull.md`, `vehicle-ac130u.md`, `vehicle-c27j.md`, `art-pipeline.md` | Pointers to part one; "4,096 pixels at most" is marked as having no source, to be measured (HM12) |

**On the list:** hm-s1 comes after ms-s6; hm-s9 after wi-s5 and hm-s2; hm-s11 after hm-s1 (nothing waits for a recording: the owner,
30 Dec 2026); hm-s14 after hm-s15 and hm-s1 (no longer after hm-s6: its slag has other uses until the kiln comes, `blast-furnace.md`
HM204); hm-s16 after hm-s10, wi-s7 and hm-s15; hm-s17 after hm-s5. **The rest wait on no other slice as a whole**: where one piece of theirs waits on something, the
list says so beside that piece. hm-s3 no longer waits for ll-s1, nor hm-s10 for fossor-s5 and wl-s6, nor hm-s13 for hm-s7, nor hm-s3,
hm-s5, hm-s6 and hm-s10 for the whole of hm-s15 (its parts by data are built); each record says why.
HM72 moved from hm-s13 to hm-s7. No other list changed. No saved handoff concerns these files.

**Earlier owner choices this record sits beside, none reversed:** no rate in pipes (20 Dec 2026); no reactor (15 Dec); the
game's smelter over a glass furnace of ours (22 Nov); other mods' and the game's buildings stay off the full machine model
(23 Dec); railcars set aside (22 Nov); hoppers into our own machines not chosen; the Seabed Crawler out of view; the whole
picture at less detail, three times (part one).

## Thought through ahead

- **Speed.** Every unit is one look; the heat ledger one sum a works; a world works has no tick. A budget is set from ms-s6's
  figures and read with `python scripts/perf.py sections`.
- **Pictures.** Part one. Every design states its picture budget before any art.
- **Power cuts.** Stored charge follows the shared rule; a works that must not go cold is shed last and said where the player
  looks (HM73).
- **Strangers.** Every unit works with our own pipes and no other mod; Rimefeller, Vanilla Cooking Expanded's salt and Vanilla
  Factions Expanded's concrete are optional ties.
- **Other games.** The heat ledger, the scale rule and the picture budget hold no game in them and belong in the kit or the
  model; a next game needs its own list of units and its own pictures.
- **The game changing.** Nothing here patches the game: plants, staged builds and world places are our own classes.
- **Leaving a save.** A works is buildings and goods; what a world works leaves behind when the mod goes is written when wi-s5
  is.

## Sources

- **Cell halls.** [Chloralkali process](https://en.wikipedia.org/wiki/Chloralkali_process), Wikipedia (the stoichiometry).
  ["Greener chlorine"](https://edu.rsc.org/feature/greener-chlorine/2020160.article), Royal Society of Chemistry (energy by
  kind of cell; mercury lost). [Best Available Techniques reference document for the production of chlor-alkali, 2014](https://en.prtr-es.miteco.gob.es/Data/images/BREF_Chlor_alkali_2014.pdf),
  European Commission, on a Spanish government host (membrane cells as the best technique).
- **Kilns.** [Cement kiln](https://en.wikipedia.org/wiki/Cement_kiln), Wikipedia (zones and the burning temperature).
  A length of 150 to 550 feet and a diameter of 10 to 15 feet were seen in a search summary and tied to no page: **unverified,
  not used**.
- **Blast furnaces.** [Hot blast](https://en.wikipedia.org/wiki/Hot_blast), Wikipedia (stoves heated by the furnace's waste
  gas). ["Operation practices and campaign life of a blast furnace"](https://www.ispatguru.com/?p=3102), IspatGuru, and a
  review in [Metallurgical Research and Technology, 2000](https://www.metallurgical-research.org/10.1051/metal/200097040493)
  (the hearth ends a campaign; two to three months to reline). Read as search summaries, not in full.
- **Arc furnaces.** [Electric arc furnace](https://en.wikipedia.org/wiki/Electric_arc_furnace), Wikipedia (440 and 300 kWh a
  tonne). The tap-to-tap time and electrode wear are from United States patents found by search; their numbers were not noted.
- **Wood heated without air.** [Simple technologies for charcoal making, chapter 11](https://www.fao.org/4/x5328E/x5328e0d.htm),
  Food and Agriculture Organization (yields for a tonne of wood). [A study of 45 Indonesian wood species](https://doaj.org/article/3084c45384e54c2c934c253895540324),
  Jurnal Penelitian Hasil Hutan (charcoal's share).
- **The dredger.** [Bagger 288](https://en.wikipedia.org/wiki/Bagger_288), Wikipedia. A German museum sheet gives 225 m and
  84 m: the sources differ.
- **The Latrobe Valley.** [Gas and Fuel Corporation of Victoria](https://en.wikipedia.org/wiki/Gas_and_Fuel_Corporation_of_Victoria),
  Wikipedia; [agency VA 1040](https://prov.vic.gov.au/archive/VA1040), Public Record Office Victoria. One source gives the
  plant's opening as 9 December 1956.
- **Cranes.** [Samson and Goliath](https://en.wikipedia.org/wiki/Samson_and_Goliath_(cranes)), Wikipedia;
  [the cranes' specification](https://theyard.info/cranes/specification.asp), a history site on Harland and Wolff.
- **Cooling towers.** [Cooling tower](https://en.wikipedia.org/wiki/Cooling_tower), Wikipedia.
- **Acid plant steam.** [Sulphuric acid production, a reference installation](https://www.umweltbundesamt.at/fileadmin/site/themen/industrie/sulphuric_acid_production-installation_1.pdf),
  Umweltbundesamt (Austria's environment agency).
- **The scale rule.** Lecture notes found by search (for example [Seoul National University's](https://ocw.snu.ac.kr/sites/default/files/NOTE/Lecture06_0.pdf)).
  They credit Roger Williams Jr., "Six-tenths factor aids in approximating costs", Chemical Engineering, December 1947, which
  was **not read**.
- **Superphosphate.** [The history of Rothamsted Research](https://www.rothamsted.ac.uk/history-rothamsted-research),
  Rothamsted Research (patent No. 9353, November 1842).
- **Pictures.** [Friday Facts 146, "The GFX workflow"](https://factorio.com/blog/post/fff-146) and
  [218, "Import bpy, export player"](https://factorio.com/blog/post/fff-218), Wube Software; the refinery's four models are
  from [a reply on Factorio's forum](https://forums.factorio.com/viewtopic.php?p=536979), a community account.
  [ComfyUI TiledDiffusion](https://github.com/shiimizu/ComfyUI-TiledDiffusion), shiimizu, and
  [a 2026 paper on fresco-sized pictures](https://arxiv.org/pdf/2603.17555v1) (tiles and coherence; its date is read from its
  number). [Blender's answers on its licence](https://www.blender.org/support/faq/), the Blender Foundation.
  [Texture handling](https://sites.google.com/view/void-archives/misc-info/texture-handling), the void archives, a community
  guide (the game loads DDS by itself since 1.6).

None of these sources endorses our mods. The game's own behaviour was read from our records and Defs, not from these pages.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (30 Dec 2026):** a record of research and ideas; what the ideas rest on is built already, and each row names it. Rows HM1 to HM74 are the ideas, on the list `config/designs/hm.json` as fifteen
sketches (hm-s1 to hm-s15; hm-s15, how a gargantuan thing is pictured, comes first in order); no slice has a go, and no code, Def or picture exists for any of them. The cell hall (hm-s7) is
written further than the rest, by the owner's choice.

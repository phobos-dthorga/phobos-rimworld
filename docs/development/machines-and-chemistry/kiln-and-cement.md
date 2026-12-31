# The rotary kiln and cement: the design of slice hm-s6 (30 Dec 2026)

**Status (1 Jan 2027):** built, every piece: cement and what takes it (hm-s6.1, hm-s6.2: D'thorga Framework 0.1024.0, D'thorga Vehicles 0.208.0,
Signals and Society 0.621.0); the rotary kiln in three lengths, its standby drive and the cement mill (hm-s6.3 to hm-s6.5: Framework
0.1050.0, D'thorga Chemistry 0.46.0); and slag in the mill (hm-s6.6: Chemistry 0.47.0), as [built](#as-built-1-jan-2027).

**What this is:** the full design of "Long machines by zone" in
[Huge machines and process machinery](huge-machines-and-process-machinery.md) (rows HM33 to HM36 there).

**The marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** a
named source, in [Sources](#sources); **[code]** read in our code, Defs or records on 30 Dec 2026; **[C]** general knowledge,
unsourced; **[mine]** the agent's arithmetic.

## Read this first

- **Cement replaces steel in what is really concrete** [O, by card in this session]: "Replace the steel because cement has MANY uses,
  especially if we move more towards heavy industry. It'd be a genuinely good gameplay loop in my mind as long as we handle it
  correctly and without making it a nuisance material."
- **So it is held to a test the owner chose for every game** [O]: "I fucking hate having to build factory floors."
  [The test](#the-no-factory-floors-test) comes before every row below.
- **Anybody can make some, from any stone, at a bench; limestone gives more** [O, by card].
- **A hot kiln that stops turning bends, and a small standby drive is the guard** [O, by card].
- **Nothing of ours cost concrete before this** [code]. The dock's floor, the dam and the silos were called concrete and paid for in steel.
- **Cement ships before the kiln.** The good, its bench and the swaps need no kiln and no new picture but one item's; the kiln
  then makes it worth making by the tonne.

## The "no factory floors" test

What is wrong with a factory floor [code, Vanilla Furniture Expanded - Factory]: it must be laid before any factory can stand, at 5
steel a cell; it does nothing by itself; it is slower to walk on, and ugly. It is a chore in front of the thing the player wants. **So
a new material passes five lines** [the lines A, the test O: "A shared rule for every game but as per the usual, I still believe in
exceptions, however rare"]:

| Line | Cement | How |
| --- | --- | --- |
| 1. It is in the thing's own bill, never a step laid first | Passes | No foundation, pad or floor is ever asked for under anything (HM275) |
| 2. It replaces a good on that bill, and never makes the bill longer | Passes | It takes most of the steel's place, about weight for weight |
| 3. Only big things ask for it, in round amounts | Passes | The least any bill asks is 40; no furniture, no small machine |
| 4. It can be bought, or made at a simple bench, from the first day | Passes | HM271, HM273 |
| 5. Nothing to babysit | Passes | No curing, no spoiling in the rain, no water to mix |

**An exception names its reason beside itself.** The dock's floor is one: it is laid cell by cell because it is a floor (HM276).

## Cement, for everybody (hm-s6.1; HM270 to HM274)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM270 | **One good, called cement**, half a kilogram a unit as steel is, stacking as steel does. One name for all of it, whatever made it: no lime cement, no grades | **Lets** steel go where only steel will do. **Stops** three goods where one will serve | None |
| HM271 | **At a bench, from any stone** [O]: a stone chunk gives 10, a limestone or marble chunk 20 [A], at the stonecutter's table with some fuel. The cement press of Vanilla Factions Expanded - Classical takes any chunk too [code] | **Stops** anybody being stuck on a granite map. **Said plainly:** real cement needs lime, so "any stone" is a simplification for play | None |
| HM272 | **It lives in D'thorga Framework**, as quicklime does [code], because the things that want it are in Vehicles and the Radio Framework, which must not need Chemistry | **Stops** a silo needing a chemistry mod | None |
| HM273 | **Sold by** bulk goods traders and outlander towns, in hundreds [A]. A row in `config/trade-stock.json` in its commit | **Lets** a colony buy its first silo's worth | None |
| HM274 | **The other mod's concrete counts**: where Vanilla Factions Expanded - Classical is loaded, its press may make our cement as well, by a tie-in [A]. Its concrete blocks stay its own | **Lets** a press the player owns serve | None |

## What takes it (hm-s6.2; HM275 to HM279)

| Row | Thing [code for today's cost] | Today | With cement [A] |
| --- | --- | --- | --- |
| HM275 | Strike silo, interceptor silo, satellite launch silo, the missile launcher's silo upgrade | 150 to 300 steel and more | A third of the steel stays, as the bars in the concrete and the hatch; cement takes the rest, one for one |
| HM276 | The dry dock's floor | 1 steel a cell | 1 cement a cell. The basin costs nothing today and still does |
| HM277 | The dam, a power place on the world map | 850 steel in its later stages | About 250 steel and 600 cement: no heavier for the caravans that bring it |
| HM278 | The bulk bunker (120 steel), the inspection pit (60 steel) | As said | 40 steel and 80 cement; 20 steel and 40 cement |
| HM279 | **Everything huge in this project**: the kiln's own piers, the furnace, stacks, the cooling tower, the gantry's rails, the turbine house | Not built | Cement in the first stage of each, in that stage's own bill |

- **What stands, stands.** Only a price changes: no building, blueprint half filled or save is touched. A dam under way asks for its
  next stage at the new price, and **steel already brought beyond that price is handed back** [A]: today it would stay in the place's
  store for nothing [code, `SiteBuild`].
- **The game's own concrete floor, and other mods' floors and roads, keep their prices** [A]. They are not ours.
- **The owner is told of every changed price** in the reply that delivers it, as a list.

### As built (30 Dec 2026)

- **Two bills, not one**: limestone and marble chunks have their own, so a player never gets half from a good stone by accident. Five logs each; brown
  coal and briquettes do as well with D'thorga Industry. 1,200 work a chunk [A].
- **1.2 silver a unit** [A], against steel's 1.9: a limestone chunk is worth 18 more as cement than its wood cost, the same as cut into blocks.
- **The dam's first stage kept its 100 steel**, so a caravan already on its way to found one is not caught out. Its wall takes 50 steel and
  400 cement, its turbine house 100 and 200.
- **Spare steel comes back by a button** on a caravan at the place, and the place's text names it. The radar sites and pits, whose prices did not
  change, can have the same button in a line of code.
- **The other mod's press** gives 20 for any chunk, in a day, with no wood and no hands. That mod was not in the owner's list when this was written.
- **A silo taken down gives back half its cement**, as the game gives back half of everything: a simplification, since concrete is not unmixed.

## The kiln (hm-s6.3; HM280 to HM288)

### The chemistry

| What | Figure | From |
| --- | --- | --- |
| What happens | Limestone parts to lime and carbon dioxide; the lime joins the clay's or slag's silica as clinker, at about 1,450 °C | [S] |
| Carbon dioxide from the stone alone | About 540 kg for a tonne of clinker | [S] |
| So the limestone | About 1.23 t for a tonne of clinker, and about 0.31 t of clay, sand or slag beside it | [mine, from that figure and molar masses: 1.54 t in, 1 t and 0.54 t out] |
| Heat | A world average of 3.69 GJ for a tonne of clinker; old wet kilns far more | [S] |
| Slag in cement | It replaces clinker one for one: 40 to 50% typically, up to 85%. It must be cooled fast, by water, or it does not set | [S] |
| Time in the kiln | t = 0.19 L / (N D s): for 45 m, 3 m across, one turn a minute and a slope of 3 in 100, about 95 minutes | [S for the form, mine for the sum] |

### The design

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM280 | **A kiln of 4 x 30** [A], built in stages: piers, shell, tyres (heavy parts, HM240), lining, first heat | **Lets** cement be made by the tonne. **Noticed by** the night: it lights its yard | Low |
| HM281 | **Four zones, four vessels in a row**: drying, calcining, burning, cooling. A vessel already hands its contents to the next by a mover, with their heat; no built plant does it with solids yet [code] | **Changes** a machine's size from a number into a shape | None |
| HM282 | **The fire's gas runs back up the row.** Today a burner heats one vessel and its flue goes to open air [code]. It gains one field: where its flue goes next. Each zone takes what heat it can on the way to the stack | **Lets** a long kiln burn less than a short one, honestly. **This is the one real addition to the plant engine**, and the furnace's stoves can use it | None |
| HM283 | **Its length is a choice** [A]: 18, 24 or 30 cells. Shorter, the charge comes out less burnt and the stack hotter: more fuel, less cement | **Lets** a small yard have a kiln | None |
| HM284 | **Its day** [A]: 300 kg of clinker from 370 kg of limestone and 95 kg of clay, sand or slag, at 6 GJ a tonne, about 21 kW of fire: some 42 kg of asphalt, or 60 kg of charcoal [mine] | **Changes** a dam from a season's steel into two days' cement | None |
| HM285 | **Fuels**: anything our fuel model burns hot enough: asphalt, bottled gas, charcoal, brown coal briquettes, furnace gas. Plain wood will not reach 1,450 °C [C], and its pane says so | **Lets** the pit, the retort and the oil works all sell to it. The lime kiln burns wood because it needs only about 1,065 °C [code] | None |
| HM286 | **It gives heat**: its cooler offers high steam to the heat ledger (HM102) | **Lets** a kiln warm a works | None |
| HM287 | **A long campaign**: its lining wears by the tonne, and relining is its turnaround ([running a works](running-a-works.md)) | **Changes** a kiln into a thing kept lit | Low |
| HM288 | **Quicklime too**: run cooler, by a control, it makes lime by the tonne for fields, steel and water | **Lets** one great kiln serve farming as well. The small lime kiln stays for small work | None |

**Its carbon dioxide goes up the stack**, mixed with flue gas, and is of no use to anybody [C]. So the small lime kiln stays the source for the
urea works and for the fine chemicals' leaching tank (fc-s20), and the limestone that tank gives back can feed either kiln.

## A hot kiln that stops (hm-s6.4; HM289 to HM291)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM289 | **Stopped hot, it bends** [O]. A maintenance guide calls it "imperative" to keep a hot kiln turning when the power fails, or its shell may warp [S]. Ours has four hours [A], counted on its pane and by the alert | **Stops** treating a kiln as a lamp. **Noticed by** whoever keeps the power | **Moderate** |
| HM290 | **The standby drive** [O]: a small engine with its own tank, that starts by itself and creeps the kiln round for a day on 15 chemfuel [A]. A fitting, drawn on the kiln once fitted. It tests itself each season and says if its tank is dry | **Lets** a siege or a storm be ridden out | None |
| HM291 | **Bent, it is straightened, not lost**: it cannot turn until a repair of a heavy kind, about a third of its shell's steel and ten person-days [A] | **Stops** a power cut costing the whole kiln | As HM289 |

## Clinker, slag and the mill (hm-s6.5; HM292 to HM294)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM292 | **A ball mill, 3 x 6** [A], grinds clinker to cement: loud, hungry for power, needing nobody | **Lets** power be turned into cement at night | None |
| HM293 | **Furnace slag goes in with it, up to half** [S for the share], if it was quenched at the cast house. So 300 kg of clinker makes 600 kg of cement with slag enough. **Slag is never needed**: the mill runs on clinker alone | **Lets** the blast furnace pay the kiln, and both pay the dock. **Changes** a waste nobody buys (HM183) into half a dam | None |
| HM294 | **Gypsum is left out**, and said so: real cement takes about 5% [S]. Asking for it would be a small good on every batch, which the test's second line refuses | **Stops** a nuisance | None |

**Clinker stays in the plant**: it is piped to nothing and hauled by nobody. The mill stands at the kiln's cool end and takes it
straight, or takes it from the stockyard, whose goods are a list in XML (`PhobosHeapGoodsDef`).

## As built (1 Jan 2027)

The owner's go is of 31 Dec 2026, by card. **Their card on the stone** [O]: "Sandstone, slate and sand (Recommended)", so the kiln's silica is chunks and
blocks of sandstone and slate, and our glass sand; no granite.

| Row | As built | Differs from the design |
| --- | --- | --- |
| HM280 | Five stages: piers, shell, tyres, brick lining and the two ends, then drive, fan and burner | No stage of its own for the first heat: lighting it is that |
| HM281 | Drying, calcining, burning and cooling, each fed from the one before | - |
| HM282 | `flueThrough` on a burner, and `airThrough` for the air it draws through the cooler: [kilns and zones](../../modding/kilns-and-zones.md) | The air's way was added: without it no kiln this short reaches white heat |
| HM283, HM284 | Clinker a day and heat a ton: RK-30 299 kg at 5.8 GJ, RK-24 234 kg at 6.8, RK-18 192 kg at 7.8 [measured in our own tests, not in play] | - |
| HM285 | Chemfuel, charcoal, wood tar and methanol; briquettes, char and town gas with D'thorga Industry; asphalt and bottled gas with Rimefeller | Furnace gas does not reach white heat, so the kiln never takes it |
| HM286 | Some 3 kW of high steam | - |
| HM287 | Due for relining after about three years; twice that, it makes a quarter less from a quarter more fuel, and the brick fails | - |
| HM289 | Four hours above 400 °C. Shut for a turnaround it is turned by hand, so it never bends then | - |
| HM290 | It tries itself each quadrum | - |
| HM291 | 150 steel and ten builder-days, for every length | A flat figure, not a third of each shell's steel |
| HM292 | 3 kW, 600 kg of cement a day; it takes clinker from any kiln it touches (`CompProperties_PhobosChute`) | No cutaway view, and nothing from the stockyard: clinker is not an item |
| HM293 | The mill grinds slag in with its clinker, up to half: each kilogram is two cement, about 100 cement more a day from one furnace | **In the mill alone.** Slag as the kiln's silica would save sand worth less than the slag |

**Two more, by the agent** [A]. **Fire set to out keeps it turning** until its burning zone is below 380 °C, and the chimney's draught cools it in about a day: a kiln
left still stayed hot for three. **Banked** burns about a tenth and takes no stone. **Clinker becomes cement kilogram for
kilogram**: a day's 300 kg is 600 cement, at half a kilogram each.

## The four questions, for the whole

- **Lets:** build docks, dams and silos from stone and fire, and keep steel for what must be steel.
- **Stops:** letting a hot kiln stand; paying steel for concrete.
- **Changes:** limestone country becomes worth settling, and slag worth keeping.
- **Who notices:** steel's own use, the towns that sell cement, the night sky, and the furnace whose slag now has a buyer.

## Screens

No new window. The kiln's pane, in the plant's own form: **Zones** (four, each with its heat and what is in it), **Turning** (turns an
hour, or "stopped: bends in 3 hours 20 minutes"), **Standby drive** (ready, running, "tank dry"), **Clinker** (kilograms a day), **Fuel**.
Seven lines: 1, 3 and 5 by those names and units; 2, a word beside each zone's glow; 4, lighting it says the fuel and the hours to first
clinker before the order; 6, no keys; 7, unlit says "not lit: it needs stone, clay or slag, and a fuel hotter than wood".

## Settings

| Setting [A for the words] | What it does | Default | Why |
| --- | --- | --- | --- |
| A hot kiln that stops turning bends | HM289; off, it only cools and takes a day to warm | On | The owner's card: moderate risk, on at first |

## Pictures

**Made on 31 Dec 2026**, under D'thorga Chemistry's `Phobos/Chemistry/`. The kiln was trial one (HM87 to HM89), and the owner picked it as parts:
`Things/RotaryKilnParts`, laid out by `assets/phobos-chemistry/layouts/RotaryKiln.xml`, with the whole as `Things/RotaryKiln` and its cutaway as
`Cutaways/RotaryKiln`. Its turning is `Things/TurningShine`, a pale band to slide over the shell. The mill is one ordinary picture, `Things/CementMill`
(3 by 6). Budgets: [huge-pictures.md](huge-pictures.md).

## Checked against the other designs

| Record | How it meets this | What changed there |
| --- | --- | --- |
| `blast-furnace.md` HM204, HM183 | Slag to road base now, to cement when the kiln comes; sold by nobody | Nothing: HM293 is that. Slag must be quenched to count, which its cast house gains when built |
| `huge-pictures.md` HM87 | 4 x 30 | Nothing |
| `chemistry.md`, the lime kiln | Wood fired, 15 kg of quicklime a day | Nothing: it stays for small work (HM288) |
| `archive/remote-power.md` | The dam's stages and steel | Nothing in the archive: HM277 changes the Defs and their living page when built |
| `archive/strategic-submarine-yard.md` | The dock floor's price | As above, HM276 |
| `world/world-industry.md` | A good is named only where a mod has it | Nothing: with cement in the Framework, a town's works may deal in it when next touched |
| `blast-furnace.md` HM185 to HM190 | Charcoal and the retort's by-products | The kiln burns charcoal, wood tar and methanol, and acetic acid cleans it |
| The hub, HM34 to HM36 | "the oil burner the lime kiln already has" | Mended: that burner is an upgrade that needs Rimefeller. HM36's concrete tie is HM274 |

**Earlier owner choices kept:** a vanilla price stands (the game's concrete floor is untouched); intermediate parts over raw cost.

## Thought through ahead

- **Speed.** The kiln is one look for four vessels; one strip a frame while on screen.
- **Balance.** `bills tree` is run on the dam, the dock and each silo before and after the swap; none may get dearer in market value.
- **Strangers.** Cement and its bench need the Framework alone. Rimefeller, the pit and the furnace only add fuels and slag.
- **Other games.** The test is for every game; the zones, the flue and the bending clock hold no game.
- **The game changing.** No patch.
- **Leaving a save.** Cement and the kiln go with the mods; what was built with cement stays, being only a building.

## Sources

- **Kilns that stop.** [Rotary kiln maintenance](https://www.911metallurgist.com/blog/rotary-kiln-maintenance), 911 Metallurgist
  (keep it turning, or the shell warps). [Rotary kiln](https://www.chemeurope.com/en/encyclopedia/Rotary_kiln.html), a mirror of
  Wikipedia's article (the small auxiliary drive on its own supply).
- **Time in a kiln.** [A calculator page](https://processconvert.pages.dev/calculators/kiln-residence-time) crediting Sullivan, Maier
  and Ralston, United States Bureau of Mines, 1927, which was **not read**.
- **Clinker.** The Global Cement and Concrete Association's figures for 2006 (3,690 MJ and 866 kg of carbon dioxide a tonne), and the
  540 kg from the stone, were read as search summaries, whose pages were not matched figure to figure.
  [Portland cement](https://en.wikipedia.org/wiki/Portland_cement), Wikipedia (1,450 °C, gypsum).
- **Slag.** [Ground granulated blast-furnace slag](https://en.wikipedia.org/wiki/Ground_granulated_blast-furnace_slag), Wikipedia.

Every size, rate and price in the game is authored for play. None of these sources endorses our mods.

# Running a works: the flow sheet, the control room and turnarounds: the design of slices hm-s2 and hm-s4 (30 Dec 2026)

**Status (30 Dec 2026):** the book (hm-s2.1, HM330 to HM333) is built in D'thorga Framework 0.1025.0; the flow sheet (hm-s2.2, HM334 to HM339) in 0.1026.0;
fouling and turnarounds (hm-s4, HM345 to HM353) in 0.1027.0, with Chemistry 0.35.0, on the owner's go of 30 Dec 2026: "Yup!". The sheet's heat lines came with them.
**Designed:** a control room (hm-s2.3, HM340 to HM344). **Waits on:** the owner's go for it.

**What this is:** the full design of "The works on one screen" and "Turnarounds" in
[Huge machines and process machinery](huge-machines-and-process-machinery.md) (rows HM21, HM22, HM25 and HM26 there). They are one
record because the sheet is where a works in need of a turnaround is first seen.

**The marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** a
named source, in [Sources](#sources); **[code]** read in our code, Defs or records on 30 Dec 2026; **[C]** general knowledge,
unsourced; **[mine]** the agent's arithmetic.

## Read this first

- **The sheet opens from any unit; the control room adds more** [O, by card].
- **Care put off: output falls, then a part fails** [O, by card]. Never an explosion from neglect alone, and no setting.
- **Nothing of ours remembered how much a plant made** [code]. A plant kept its readings for 48 hours, and its log has no quantities. A
  pipe net keeps no flow either: "pipes hold nothing". So **the book of the works came first** (HM330), and three designs need it: this
  one, [scale-up](../world/scale-up.md), and the turnaround's own clock.
- **The vehicles' flow sheet is drawn for vehicles only** [code]. Its rules (fitting, marks that drift along a line, tones) hold no
  vehicle and sit in the core already; its panel and its layout Def do not carry over.
- **No refit in stages on a building exists** [code]; the staged work beneath the submarine's is in the core and needs no vehicle.

## The book of the works (hm-s2.1; HM330 to HM333)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM330 | **Each plant keeps a book**: for each quadrum, the kilograms of each good in and out, power and fuel used, heat given and taken, hours worked, and hours stopped by cause (no feed, no power, broken, waiting for hands, full) | **Lets** a player see what a plant is worth. **Changes** tuning from a feeling into a figure | None |
| HM331 | **Six quadrums are kept** [A]: the last whole year, the one before it in part, and the one under way. Saved in a few numbers a good; a plant with none of a good writes nothing | **Stops** a save growing for ever | None |
| HM332 | **The pipes tell what passed**: each look already works out what every port gave and took [code, `SteadyLook`]; the sum for the last day is kept by run and by port, and is not saved | **Lets** the sheet name each stream | None |
| HM333 | **A book starts empty.** A works older than this feature says "since the 5th of Jugust", never a made-up year | **Stops** a false figure | None |

**As built (Framework 0.1025.0), where the rows left it open** [A]:

- **It is written by substance, not by item**: hydrogen by pipe and by flask is one line, and what goes in can be weighed against what comes out. Chemfuel
  shows as its cuts. Air drawn in, and what goes up a flue, is in no store and in no line.
- **What boiled off, leaked or was let out has a line of its own**, Lost, so a book that does not add up says why.
- **Working means making**: something came into a store its own devices make into. A converter kept hot with no hydrogen stands with nothing to work with.
- **Three causes beside the row's five**: switched off by the player, broken or stopped by a stage of its readings, and warming up or running out.
- **An empty hopper whose goods lie about the map waits for hands**, not for goods.
- **HM332 is kept by store, by way and by good**, hour by hour for a day (`PlantBook.Streams`), so a run's flow is its stores' together. A pipe laid anew
  forgets nothing. After a load the figures are worked out over the hours counted since.
- **What passes says how it came** (`Passage`): by pipe, by hand, from its well, from another mod's network, or used by the building itself. The flow sheet
  draws its lines from that.
- **It is in the plant's window**, under Book; the figures are drawn by `PlantBooks`, whose picture is the scene `plant-book-year`.

## The flow sheet (hm-s2.2; HM334 to HM339)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM334 | **One window for the whole works**: every unit that shares a pipe, a heat main or a stockyard, however many nets lie between | **Lets** the player see why the kettle is slow: the converter two units away is cold. **Noticed by** nothing outside the colony, by choice | None |
| HM335 | **It lays itself out from the map** [A]: units stand as they stand in the yard, drawn closer together; lines run square between them. No layout is written by hand, so another author's plant appears too | **Stops** a sheet per works. **Changes** nothing the player must learn: north is up on both | None |
| HM336 | **Each unit is a box with its name, its stage in a word, and one figure** (kilograms a day). Its edge is coloured by its state, with a mark beside the colour | Reads at a glance, and without colour | None |
| HM337 | **Each stream is a line with its good and its amount**, kilograms a day by default, moles by a switch: the owner asked for moles and heat in the sketch, and most players think in kilograms [A]. Heat mains are drawn beside them, in kilowatts, once hm-s1 is built | **Lets** a chemist check the balance | None |
| HM338 | **What holds the works back is said in one sentence** at the top: "The ammonia converter waits for hydrogen: the cells have been without power for 6 hours." It is found by walking up the lines from the unit that waits to the one that is not waiting for anything | **Changes** fault finding from walking round to reading | None |
| HM339 | **Click a unit** to jump to it on the map or open its own pane. The sheet itself starts and stops nothing (HM342 does) | **Stops** a second set of controls | None |

**As built (Framework 0.1026.0), where the rows left it open** [A]:

- **It opens from the title line of each plant's window**, under The works, not from a button on the command bar: the bar is crowded already. A gas holder has
  no window, so its works is opened from a neighbour.
- **"A stockyard" is goods people carry**: a line is drawn, dashed, where one plant's hatch gives a thing that another's hatch is set to take. Two tanks alone
  make no line. Its amount is the smaller of what was given and taken, as some may have gone to the stockpile.
- **Machines within five cells of each other share a column or a row**; empty ground is left out. Two of a kind are numbered from the top left.
- **The sentence names the last link**: the plant next to the one that stopped, however long the chain. Too little of a good, and a good nobody here makes, have
  sentences of their own. A plant switched off by the player is never blamed unless another waits for it.
- **Its figures are the book's**, over the last 24 hours, or the hours since a load. The sheet reads the works twice a second while it is open, and saves nothing.
- **The rules are game-free** (`WorksSheetRule`), and the drawing takes a made-up works (`WorksSheetView`): the scenes `works-held`, `works-moles`,
  `works-large` and `works-none`. Heat mains joined it in 0.1027.0, by the kilowatts of the last look.
- **The Open button on a box** is in words, so no icon was needed.

## The control room (hm-s2.3; HM340 to HM344)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM340 | **A control desk, 3 x 1** [A], with a wall panel as a fitting. It works as our radar console does: power, a chair, a person who watches while there is something to watch [code] | **Lets** a skilled person be worth a seat. **Noticed by** the work tab | None |
| HM341 | **A watch-keeper sees trouble before the alarm.** A reading drifting toward its limit is named hours ahead: two hours, and half an hour more for each level of Intellectual [A]. The alarm itself never needs anybody | **Lets** a fault be met early. **Stops** nothing if the chair is empty | None |
| HM342 | **From the desk, units are started and stopped**, one or the whole works in order. This is X15 at home, which the owner has chosen for desks on a network, with its own setting there | **Changes** a night fault from a walk in the dark into a word at the desk | As X15: moderate, its own setting, on |
| HM343 | **Stopping a whole works is an order of its own**, in the right order: feeds first, the hot units last, and any unit that must not go cold is banked, not stopped (HM211) | **Lets** a siege be met calmly. The desk says the order it will follow, and how long, before it is given | None |
| HM344 | **An enemy at the desk** is not designed here, as X15 leaves it too | None | None |

## Fouling and the turnaround (hm-s4.1, hm-s4.2; HM345 to HM353)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM345 | **Each unit names its own dirt**: coke in a furnace's tubes, scale in a boiler, salt on a membrane, tar in a retort, rings in a kiln. It is an ordinary reading that fills as the unit works, as stepped work keeps dirt [code] | **Lets** a put-off turnaround show as falling output before it shows as a failure | None |
| HM346 | **It builds by what passes, not by the calendar.** Clean feed fouls less: treated brine, soft water, a crusher's even stone | **Changes** care upstream into money downstream | None |
| HM347 | **Its cost is plain**: at full dirt a unit makes 30% less and burns 20% more [A], and its pane says today's share | **Noticed by** the works' output, its fuel and its buyers | None |
| HM348 | **The run between turnarounds** is about two years for a hot unit, three for a cold one [A]. Refineries go three to five years [S] | **Changes** a works into a thing with seasons | None |
| HM349 | **A turnaround is a refit in stages**: shut and cool, open, clean, mend and reline, close and test. The staged work of a build, kept by the building itself: this is also the blast furnace's relining (HM209), and **whichever is built first makes it for both** | **Lets** many hands be used at once. **Stops** running a works for ever on small mends | Low: planned by the player |
| HM350 | **Every part is made good at once**, for less than mending each alone would cost [A]: about 60% of it. That is the reason to wait for one | **Lets** a planned stop be the cheap way | None |
| HM351 | **Planned for a quiet time**: the order takes a date or "after the harvest", gathers its goods beforehand, and says the days without output. Units that share a stop are done together | **Changes** the works' year. **Noticed by** the colony's calendar and the towns that wait for goods | None |
| HM352 | **Put off to twice its run, the foulest part fails** [O], and that unit stops until it is mended. **Honest, not dice**: which part, and about when, is on the pane from the day it is due | **Stops** neglect being free. A letter a season before, then the machines' one alert | **Low** [A]: one part, seen coming for seasons; so no setting |
| HM353 | **Small plants are left alone** [A]: only units of 12 cells or more have a turnaround. The lime kiln, the hydrogen cell and their like keep today's mending | **Stops** a chore for a small works: the "no factory floors" test in another form | None |

**What does not foul at first** [A]: nothing built today changes in the update that brings this. Each of our large plants gains its dirt
in a change of its own, told to the owner, starting with the crude column, whose tubes already "coke up" in words.

**As built (Framework 0.1027.0, Chemistry 0.35.0), where the rows left it open** [A]:

- **Two plants foul**: the crude column by coke, and the works boiler by scale. The ammonia converter and the others keep today's mending.
- **Dirt is counted in runs.** One run is 120 days at full work, two of the game's years, and fewer at double firing. A turnaround is due at one run, at half its full
  dirt; at two runs the plant is fouled full and its foulest part fails: the column's furnace tubes, the boiler's fire tubes. Mended alone, the part fails again
  after each half run more.
- **What full dirt costs**, by the rule tests: the column makes 30% less and needs 20% more heat for each kilogram, the boiler 32% less and 22% more fuel.
- **The turnaround is mending in stages**, by the same builders' jobs: goods brought while the plant still works, then shut and cooled to 60 °C, opened, cleaned, made
  good and closed. Its goods are 60% of each worn part's own, and a few of the turnaround's (HM350).
- **It can be planned for now, for some days ahead, or for the day after the usual first frost** (HM351), and for every plant of the works together. A map with no
  winter, or less than a year old, offers no harvest day.
- **Called off, at any stage, its goods are laid beside it** and nothing is mended: they are used only as it is closed. No single part is mended meanwhile.
- **The letter comes a quadrum before the part fails** (HM352), and the machines' one alert says it from then on.
- **Scaffold stands on an open plant** [O, "Yes, about US$0.17 at most"; picked: Try 2]: walkways, an open hatch, a hoist, a tarpaulin and tools. A plant less than four
  cells deep has the front walkway alone, so most of it stays in sight.
- **A dev action, Plants: foul the selected by half a run**, for seeing it without waiting.

**Left open:** clean feed fouls no slower yet (the second half of HM346), since no plant treats its feed; and the colony's calendar does not show a planned stop
(HM351). A turnaround's stages are not in `config/works.json`, which reads only stages a Def names.

## The four questions, for the whole

- **Lets:** read a works in one look; run it from a chair; plan its care.
- **Stops:** walking round to find a cold unit; running for ever without care.
- **Changes:** a works has figures, seasons and a watch-keeper.
- **Who notices:** the work tab, the buyers who wait during a stop, the fuel store; and scale-up, which copies the book.

## Screens

| Line | The flow sheet | The control desk and the turnaround |
| --- | --- | --- |
| 1. Each part has a name | **Works**, **Holding it back**, **Streams**, **Key** | **Watch**, **Orders**, **Turnaround** |
| 2. Key, and no meaning by colour alone | A key is always shown; each state has a word and a mark | As the sheet |
| 3. Figures whole, with time and unit | "412 kg a day, last 24 hours" | "due in 1.3 years", "62% fouled" |
| 4. A step shows its answer | No steps | Starting a turnaround shows its days, hands, goods and lost output, then one sentence |
| 5. One name | "Turnaround", "fouled", "stream" everywhere | The same |
| 6. Keys shown | The game's own for closing and dragging, written at the foot | None |
| 7. Empty | "No works yet: join two plants with a pipe" | "Nothing drifting. The next turnaround is the crude column's, in 0.8 years" |

A scene of the sheet is drawn with `screen-preview` before it is built, and shown to the owner.

## Settings

**None is added** [A]. Starting and stopping from the desk uses X15's own.

## Pictures

The control desk and its wall panel: two ordinary pictures. The sheet is drawn by code. A unit open for its turnaround shows one shared
overlay of scaffold and open hatches, laid over its picture and never replacing it.

## Checked against the other designs

| Record | How it meets this | What changed there |
| --- | --- | --- |
| `mail-and-data/remote-mail-and-data.md` X15 | Any machine read from a desk on its network, and started and stopped | Nothing: HM342 is its use at home, and whichever is built first makes the shared part |
| `archive/vehicle-schematic.md` SC1 | The vehicles' sheet | Nothing: only its rules are shared |
| `machine-systems.md` MS10, MS20, MS21 | The log; breakdowns by use; stepped work's dirt | Nothing: the book is beside the log, not in it. With breakdowns by use switched on, a turnaround resets that part's days too |
| `blast-furnace.md` HM209 | The relining is this | Nothing: it says so already |
| `works-heat.md` | Each unit's heat lines | Nothing: the sheet reads the ledger |
| `cell-hall.md` | Membranes foul by poor brine | Nothing: HM346 is the same rule |

## Thought through ahead

- **Speed.** The book adds a few sums to a look that already has them; the sheet is worked out only while open, four times a second at
  most; finding what holds a works back is one walk over a few dozen units.
- **Libraries.** The book and staged care start in the plants' part. The desk's sitting job is in the Radio Framework today [code], and
  moves to the core in the change that gives it this second user.
- **Strangers.** Another author's plant on our pipes appears on the sheet by itself; it fouls only if its Def says so.
- **Other games.** The book, the walk to what holds a works back, and the dirt's rule hold no game.
- **The game changing.** No patch.
- **Leaving a save.** The book goes with the mod; the plants stay what they are without it.

## Sources

- **Turnarounds.** [Refinery turnarounds 101](https://afpm.org/newsroom/blog/refinery-turnarounds-101-what-are-turnarounds-and-why-do-we-need-them),
  American Fuel and Petrochemical Manufacturers (most run three to five years; weeks to months long). Read as a search summary.

Every interval, share and cost in the game is authored for play. The source does not endorse our mods.

# The arc furnace and the forging press: the design of slice hm-s8 (30 Dec 2026)

**Status (31 Dec 2026):** built, all four pieces of hm-s8 (Framework 0.1045.0, Chemistry 0.42.0, Submarines 0.49.0, Patches 0.74.0): billet and scrap, the arc
furnace, the press with its reheating furnace, and forgings in vehicles, generator halls, bomb cases and the strategic submarine. **What differs** from the design is
in [As built](#as-built-31-dec-2026). **Waits on:** a picture for the electrodes and sounds for both machines; the furnace's dust, with the stack (hm-s12.2).

**What this is:** the full design of "The arc furnace and the forging press" in
[Huge machines and process machinery](huge-machines-and-process-machinery.md) (rows HM62 to HM64 there).

**The marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** a
named source, in [Sources](#sources); **[code]** read in our code, Defs or records on 30 Dec 2026; **[C]** general knowledge,
unsourced; **[mine]** the agent's arithmetic.

## Read this first

- **Forgings come both ways** [O, by card in this session: "Both, 'A better second way to the same part', and, 'the greatest builds
  require them', too? Although I feel with the latter, we might be reinventing factory floors all over again..."].
- **So a required forging always takes the place of several smaller parts** [O, by card: "The huge new ones, and the submarine's next
  hull"]. A build that asks for forgings asks for fewer things than before, and they can be bought dear. That is the second line of
  [the "no factory floors" test](kiln-and-cement.md#the-no-factory-floors-test).
- **The arc asks for headroom, and lights flicker; nothing breaks** [O, by card].
- **It can be built before the blast furnace.** It melts what exists and needs no ore, so it is the first road to billet.
- **No press, forge, billet, forging or scrap good exists in our mods** [code]. A crankshaft does: the generator hall's, 40 steel at a
  machining table.

## Billet and scrap (hm-s8.1; HM300 to HM303)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM300 | **Steel billet**, the good the blast furnace's steelworks also makes (HM214): 25 kg a piece [A], hauled by hand. **Made by whichever is built first**, with one Def for both | **Stops** two kinds of heavy steel | None |
| HM301 | **What counts as scrap**: anything steel, by the steel in it: slag chunks, wrecks' salvaged parts, dead mechanoids, worn weapons and armour, a furnace's frozen charge (HM210), and plain steel | **Lets** a battlefield be melted. **No scrap good is made**: the furnace takes the things themselves | None |
| HM302 | **It gives about a quarter more than the smelter** [A], and **never more than nine tenths of the steel in a thing**, a rule a test holds, so nothing can be made and melted for gain. **Slag is the exception** [A, 30 Dec 2026]: the game's smelter already gives 15 steel (7.5 kg) from an 8 kg chunk, more than nine tenths, so slag gives the smelter's 15 and no more | **Stops** steel from nothing | None |
| HM303 | **The smelter stays as it is** [O, 22 Nov 2026] for small work and for steel by the bar | None | None |

## The arc furnace (hm-s8.2; HM304 to HM311)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM304 | **A furnace of 5 x 5** [A], built in stages. A heat is 250 kg of steel recovered [A], not of scrap put in, so that ten billets of 25 kg come out whole, charged by hands or a hoist, melted, tapped as ten billets | **Lets** wrecks become the heavy stock the largest builds want. **Noticed by** everyone near: it roars | Low |
| HM305 | **Its power is the real figure**: 440 kWh for a tonne [S], so about 110 kWh a heat, 27 kW over four hours, with 40 kW as it bites [mine, and A for the hours]. Our largest load today is the great VLF station at 30 kW; the large generator hall makes 12 [code] | **Changes** the power net: a furnace is a reason to build a dam | None |
| HM306 | **It will not strike without headroom** [O]: it reads what the net has to spare, and says "needs 40 kW to spare, has 22". Real furnaces short their arc as they bite, and the pull on the line swings wildly [S] | **Stops** a black-out by surprise | None |
| HM307 | **Lights on its net flicker while it melts** [O]. Drawn as a dimming over the lamp's own picture: the light on the ground is not worked out again, which would be dear [A] | **Noticed by** every lit room, which is the point | None |
| HM308 | **It backs off before batteries run flat**: it holds its melt on a trickle and carries on when the net recovers. The model sheds a machine only if its Def gives it a rank, and plants get none by themselves [code], so this one is given one: among the first off | **Stops** a flattened battery (the shared rule on stored charge) | None |
| HM309 | **Left without power, a melt sets in the hearth** in half a day [A]. It is melted again from there: time and power lost, no harm | **Stops** nothing for long | Low |
| HM310 | **Its electrodes are eaten**: 1 to 2.5 kg of graphite for a tonne [S], so about half a kilogram a heat. **No new good for it** [A]: it is a wearing part, replaced as a part, about every forty heats, made from charcoal or chemfuel at a bench, or bought. Carbon does not exist as a good today [code] | **Stops** a small nuisance on every heat | None |
| HM311 | **Its radio noise is the loudest thing a colony can own** [A]. Our layers give steady hash and clicks their most at 1 kW [code], so a furnace would read as a workshop motor; it is given a figure of its own, and an "arc" kind the layers lack | **Noticed by** every receiver near: melt while nobody listens, or build it far from the masts | None |

**Its dust** holds zinc and lead and counts as hazardous [S]. Ours goes to the stack ([tall things](tall-things.md)) with the rest of its
smoke; a bag filter that catches it is a fitting, drawn on it.

## The forging press (hm-s8.3; HM312 to HM317)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM312 | **A press of 4 x 5 with its reheating furnace beside it** [A], on the hydraulics our dock gate already runs [code]. Hydraulic presses do large work slowly, and the piece goes back to be heated several times [S] | **Lets** a billet become a great piece | Low |
| HM313 | **A forging is a bill of steps**: heat, press, heat again, press, cool. It is worked by one smith and one helper, or a hoist in the helper's place (HM250) | **Lets** a skilled smith be known for something. **Noticed by** the work tab, and the whole hall at each blow | None |
| HM314 | **Cooled slowly, or it cracks inside**: hydrogen in large forgings makes hairline cracks, called flakes [S]. Slow cooling is simply part of the bill's time in a covered pit; **nothing to watch, nothing to fail** [A] | **Changes** a forging into a thing planned a few days ahead | None |
| HM315 | **Skill decides quality, not whether it works** [A]: a good smith's shaft lasts longer | **Stops** a week's billet lost to a roll of the dice | None |
| HM316 | **One press, one size.** Pressing up to 500 kg [A]. No second, larger press is planned | **Stops** a ladder of presses | None |
| HM317 | **Sold or not**: billet by bulk goods traders; forgings by our parts trader, dear and few, brought to the map's edge if heavy (HM244). A row each in `config/trade-stock.json` | **Lets** a colony with no press still finish | None |

## Where forgings go (hm-s8.4; HM318 to HM323)

### The better second way

| Row | Part that exists [code for today's cost] | At the press [A] |
| --- | --- | --- |
| HM318 | The generator's crankshaft (40 steel), a drivetrain kit (120 steel), a reduction gearbox, a hydraulic actuator | The same part from billet: about a third less steel by weight, less work, and it wears a third slower. **It is the same item with a better quality mark**, never a second item |
| HM319 | Bomb cases (280 and 956 steel) | Forged: a quarter less steel and half the work. No other difference |

### What the greatest builds ask for

| Row | Build | What a forging stands in for [A] |
| --- | --- | --- |
| HM320 | **Huge new ones, from their first Def**: the blast furnace's shell rings and bell, the kiln's tyres, the gantry's wheels, the dredger's wheel shaft, the turbine's rotor | Each is one heavy part (HM240), where a plain bill would ask for hundreds of steel and dozens of components |
| HM321 | **The submarine's next hull** [O]: her 18 hull sections and 8 bulkhead rings become 12 sections and 4 forged hull rings; her shaft set, already one part, becomes a forged shaft | **26 pieces become 16.** Her steel and her person-days do not rise; `bills tree` is run before and after |
| HM322 | **A boat under way keeps her old bill** [O], and so does a frame laid down before the change: which bill it follows is saved with it | **Stops** a half-built boat asking for a press |
| HM323 | **The older bill stays reachable** [A]: a new boat may still be laid down on the old bill for a colony with neither press nor silver. It is dearer in days, as jacks and timber are | **Stops** a wall in front of the largest project in the game |

## As built (31 Dec 2026)

The go is the owner's card of 31 Dec 2026, "Heavy parts, arc furnace, press". Every figure is [A], to revise.

- **How a forged part differs** [O, by card, 31 Dec 2026: "All of it now"]: the mark, stacks of its own, and the memory of it in every vehicle and generator hall came in this
  landing, not later. It wears a third more slowly; by a smith of Crafting 15 or more, half as fast. A vehicle remembers each part by its place and names it on the Health tab; a
  vehicle built with forged kits takes the share of them that was forged. A hall takes the mean of its crankshafts, on its main bearings.
- **What it takes at first** (HM301): slag, dead mechanoids, and weapons and armour of poor quality or worse. Plain steel and anything else waits for a tick, so that no good
  rifle is melted by surprise. The colony's own dead mechanoids are never taken.
- **Headroom counts batteries** (HM306), by what they could give through four hours without falling to where machines turn themselves down. Short of power it eases to hold, a tenth of
  the arc, then goes out (HM308).
- **Electrodes** (HM310) are a made part, 60 chemfuel, about forty-five heats. Three rods wear to 4% and then there is nothing to strike.
- **Its own ring** (HM304): stage two sets a furnace shell ring of 300 kg, 600 steel at a machining table, the first heavy part and the first heavy stage.
- **Its noise** (HM311) is 10 dB above the Tesla coil's sparks, heard as clicks. No new kind was needed.
- **The press** (HM312, HM313) needs its furnace touching it. The pit takes a tonne; cooling is 6 hours and 0.12 more for each kilogram.
- **No windfall in the press's rows** (HM317): forgings are sold by the parts trader and the bulk traders, by the same tag as every vehicle part; hull rings by shipyards alone.
- **Two ways to build a stage** (HM321 to HM323): a boat laid down now starts on the forged way where her rings can be forged, and on the old way without D'thorga Chemistry. A button on her
  frame changes it until work on a stage begins, and sets down what was brought. A boat from an older save keeps the old way.
- **Ten sections and not twelve** (HM321), so that her steel does not rise. By `bills tree`, before and after:

| Her whole bill | The old way | With forged rings and shafts |
| --- | --- | --- |
| Person-days, all | 293 | 271 |
| Of those, at benches | 123 | 101 |
| Steel, billets counted as steel | 10,280 | 10,160 |
| Plasteel | 940 | 770 |
| Components | 315 | 295 |

- **Not here**: gantry wheels, kiln tyres and the turbine's rotor of HM320 come with what wants them. The great shaft is a good of the Framework's, since D'thorga Industry's dredger wants it too.

## The four questions, for the whole

- **Lets:** turn wrecks into heavy stock, and heavy stock into the pieces great machines turn on.
- **Stops:** melting without power to spare; great builds made of hundreds of small bits.
- **Changes:** a raid's leavings are worth hauling in; a dam and a smith come before a submarine.
- **Who notices:** the lights, the radios, the power net, the parts trader, and those who hear it from the road.

## Screens

No new window: both use the plant's pane and the game's own bills. The furnace's names **Charge** (kilograms, and what is in it), **Arc**
(striking, melting, holding, "waiting for power: needs 40 kW to spare, has 22"), **Electrodes** (heats left), **Next tap** (hours). The
press's bill shows its steps and the hours of cooling. Seven lines: named parts (1); words beside colours (2); kilowatts, kilograms
and hours written (3); the strike order says its power and its hours first (4); "billet", "forging" and "heat" are one name each (5);
no keys (6); empty says "bring 250 kg of steel things: wrecks, slag, old armour" (7).

## Settings

**None** [A]. Nothing here breaks or harms by surprise: the owner chose the arc that does not trip the net.

## Pictures

The furnace, the press and its reheating furnace are ordinary pictures, 640 px at 128 a cell for the largest side: inside every
limit. The arc's glare and the glow of a billet are light and a small drawn part. Forgings are item pictures. Two tries each, the owner
picks; the budget by the tool first (HM77).

## Checked against the other designs

| Record | How it meets this | What changed there |
| --- | --- | --- |
| `blast-furnace.md` HM195, HM196, HM214 | Billet is what its steelworks makes; "the smelter cannot make billet" | Nothing: HM300 is the same good, and its press now has a design |
| `archive/strategic-submarine-yard.md` | Her stages and parts by role (YD11, YD32) | Nothing in the archive. A stage's bill is filled by role [code, `StageBill.cs`], which is how HM321 offers a forged ring |
| `archive/walk-in-machines.md` WR19 | The hall's crankshaft | HM318 |
| `archive/radio-machine-noise.md` | Four layers; most at 1 kW | Nothing: HM311 names what the layers lack, for the change that builds it |
| `machine-systems.md` MS7, MS8 | The power sum; shedding by rank | Nothing: HM306 and HM308 use both as they are |
| `cell-hall.md` HM148 | Called 18 kW "the heaviest steady load we have" | Mended: the great VLF station draws 30 kW |
| The hub, HM63 | The hydraulics "already name 'a press'" as code | Mended: it is one line of a table in a record |

**Agent's lean not taken:** the better second way alone. **Kept:** the game's smelter; intermediate parts over raw cost.

## Thought through ahead

- **Speed.** One look each. The flicker draws only on lamps on screen and on that net.
- **Power cuts.** HM308, HM309.
- **Strangers.** Works with no other mod. Vehicle wrecks and halls join where Vehicle Framework is. RimThunder's heavy castings, which
  one recipe of ours already serves [code], may be pressed here later.
- **Other games.** The headroom rule, the scrap share and "a forging replaces several" hold no game.
- **The game changing.** No patch.
- **Leaving a save.** Billets and forgings go with the mod; a boat or furnace built from them stays or goes with its own.

## Sources

- **Arc furnaces.** [Electric arc furnace](https://en.wikipedia.org/wiki/Electric_arc_furnace), Wikipedia (440 kWh a tonne; sizes;
  dust). Electrode wear of 1 to 2.5 kg a tonne: [a United States patent](https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/11653426).
  Swings as the electrodes bite: [another](https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/4172234). Flicker complaints
  near a furnace: [a case study](https://restservice.epri.com/publicdownload/000000000001024467/0/Product), Electric Power Research
  Institute. The patents and the study were read as search summaries, and which patent holds which figure was **not checked**.
- **Forging.** [Forging](https://en.wikipedia.org/wiki/Forging), Wikipedia (hydraulic presses are slow, and the piece is reheated).
  Hydrogen flakes: [a case study at Ellwood Quality Steels](https://new.abb.com/metals/abb-in-metals/references/hydrogen-control-of-large-bottom-poured-forging-ingots-at-ellwood-quality-steels), ABB.

Every size, share and price in the game is authored for play, but the furnace's energy is the real figure. None of these sources
endorses our mods.

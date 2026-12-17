# The road paver and roller: vehicles that lay asphalt roads on the world map (17 Dec 2026)

**Status (17 Dec 2026):** designed, and **the owner answered its seven cards the same day** ([below](#the-owners-answers)): a paver and a
roller, two vehicles. The roller's card `rp-roller` is answered too: the paver's work counts in full only with the roller. Not built, and no art asked for. The owner's answer to the tank farm's card `tf9-asphalt-user` left paving to this record, with the generator hall and a
lime kiln burner as the other uses of piped asphalt ([TF9 options](tank-farm.md#tf9-options)).

**Where it came from** [O, 17 Dec 2026]: "a vehicle that did everything necessary to lay asphalt road in as few passes as possible,
really, and more importantly, do it capably on the world atlas at that where I figure is its real value." Before that the owner asked
whether real machines combine the paver and the roller.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]**
general knowledge, unsourced; **[S]** a named source, linked; **[code]** read in our code, or in another mod's decompiled code kept in
`.local/` and described in our own words.

## Read this first

- **Two vehicles, a paver and a roller** [O, card `rp-machines`]: the paver mixes, lays and gives a first pressing; the roller follows
  it and finishes the road. Each has its own picture.
- **It needs Rails and Roads of the Rim** (`mlie.railsandroadsoftherim`, on the owner's list [code]), the mod that builds roads on the
  world map from a caravan. Vanilla RimWorld builds no roads. The paver joins that mod's road crews and makes them faster; it never
  builds a road by itself.
- **Its asphalt comes from D'thorga Chemistry's crude column, which needs Rimefeller.** Without our asphalt it still works, paying
  the road's chemfuel as Rails and Roads asks [O, card `rp-without-asphalt`].
- **Two patches on Rails and Roads' code would be needed**, as its figures cannot be changed in XML [code]: one so the paver adds
  work, and one so asphalt stands in for the chemfuel. Each would need an entry in `config/patch-watch.json`.
- **Cargo inside a vehicle already counts for a road site** [code, not yet seen in game]: Rails and Roads takes a tile's materials from
  `CaravanInventoryUtility.AllInventoryItems`, the game's list of everything a caravan carries, which our convoy code already reads
  vehicle cargo through (`Stranding.ConvoyCargo`, `GarageService`). This answers the question the tipper's record and EM38 left open
  ([tipper](vehicle-tipper-hauler.md), "Decide (3)"), in code; the owner's test of 9 Nov 2026 would settle it in game.
- **Rails and Roads now declares 1.7** (updated 25 Nov 2026; the uploader last replied 15 Sep 2026; `workshop-research.py report`,
  17 Dec 2026). Our reading of its code is from its 1.6 folder (17 Nov 2026), so **its 1.7 code is to be read before building**.
- **The figures are gameplay figures.** A world tile stands for about 30 km [code, `project-direction.md`]. A real road that long
  needs hundreds of tonnes of asphalt [C]; Rails and Roads asks 300 chemfuel a tile, and the paver keeps to that scale.

## Real machines [S unless marked]

| Machine | What it does | What it gives this design |
| --- | --- | --- |
| A paver and rollers | The usual way: the paver spreads hot mix through its heated screed, and a steel-drum roller and a rubber-tyred roller press it after ([Wirtgen Group](https://www.wirtgen-group.com/en-lk/applications/road-construction/new-road-construction/asphalt-paving), [Wikipedia](https://en.wikipedia.com/wiki/Asphalt_paver)) | **The owner's choice**: a paver and a roller [O]; one roller stands for the real pair [A] |
| **Vögele's high-compaction screed** | Pressure bars pulse at about 68 times a second on the mat; Vögele's own claim is **up to 98 % compaction without rolling** ([Wirtgen Group](https://www.wirtgen-group.com/en-sk/products/voegele/technologies/screed-technology/high-compaction-technology/), [parts guide](https://parts.wirtgen-group.com/en-br/parts-guide/voegele/facts-voegele-screeds)) | One machine that lays and presses; offered as one machine, and not chosen [O] |
| **The Python 5000 pothole patcher** | One person cleans a hole, coats it, fills it with hot asphalt, rakes and rolls it, from the cab; the S5000 adds a generator to keep its asphalt warm overnight ([Roads & Bridges](https://www.roadsbridges.com/maintenance/pothole-patching/product/10592249/superiorroads-solutions-python-5000-pothole-patcher), [Equipment World](https://www.equipmentworld.com/roadbuilding/article/14960714/python-manufacturing-introduces-the-python-s5000)) | Everything in one machine, and a hopper kept hot |
| A paver with a roller built in | Patents only, no product found; they note the drum and the tyres do different jobs and the widths may not match ([US 7334964](https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/7334964), [paving machine](https://patents.justia.com/patent/20170260702)) | Why the roller is a vehicle of its own, not a roller underneath the paver |
| Bitumen in blocks | Bitumen was long shipped in blocks or drums and melted in kettles on site [C] | How a paver far from home melts our blocks [O, card `rp-supply`] |

## What they are [A unless marked]

**A tracked paver** with a heated hopper, a mixer and a tamping screed: it mixes, lays and gives the first pressing in one pass. **A
roller** follows it with a vibrating steel drum, front and back, and finishes the road [O: "A paver and a roller"]. A steel tandem
roller stands for the real breakdown and finishing rollers [A, a simplification: real crews add a rubber-tyred roller too [S, above]].

```mermaid
flowchart LR
    tank[Heated asphalt tank] -- heated pipe --> hopper[Paver's heated hopper]
    blocks[Asphalt blocks in the caravan] -. melted, card rp-supply .-> hopper
    stone[Stone blocks in the caravan] --> mixer[Mixer]
    hopper --> mixer --> screed[Tamping screed] --> roller[Roller] --> site[Rails and Roads' road site]
```

| Part | What it does in play |
| --- | --- |
| **Paver: heated hopper** | Holds hot asphalt, 1,000 kg [A]: about four road tiles. Filled at home from the heated asphalt tank by heated pipe, as the launch silo is fed by the liquid pipe (TF7) [code: a machine may take a heated line's good]. **Left cold, it sets, and is warmed again as the line is** [O, card `rp-hopper-sets`] |
| **Paver: mixer** (a pugmill) | Takes the road's stone blocks from the caravan, as Rails and Roads already does [code] |
| **Paver: tamping screed** | Lays and gives the first pressing; with its driver the paver adds the work of three colonists [O, card `rp-work`] |
| **Roller** | Finishes the road behind the paver. **The paver's work counts in full only with the roller** [O, card `rp-roller`]: without it the paver adds half its work, as an unrolled road is not finished. It needs a driver of its own, any colonist |
| **Paver: engine** | Drives it, and keeps the hopper hot while it runs, its spare heat first, as the heated line takes the crude column's (TF8) [A] |

## How it meets Rails and Roads [code, read in its 1.6 folder]

- **Work**: a caravan's work on a road site is the sum, over its healthy free colonists, of their construction speed times their
  construction success chance; pack animals add at most as much again. **A vehicle adds nothing.** Too few colonists at the road's
  minimum construction skill cut the whole.
- **Materials**: each tile costs work and up to eight materials, a fixed list in its code (wood, stone, steel, chemfuel, plasteel,
  uranium and two kinds of component). An asphalt road tile is 1,800 work, 3,600 stone blocks, 600 steel and 300 chemfuel, scaled by
  biome, hills and winter. They are taken from the caravan's inventory in step with the work, and a shortage slows the work and stops
  the caravan.
- **Its own machine is a precedent**: the ISR2G item lets a crew skip the wood and stone (the advanced one the steel too), at a quarter
  of the work. So a machine that changes a road's cost and its work is already part of that mod's design.
- **The two places a patch would go** [A]: a postfix on the caravan comp's public `AmountOfWork`, adding the paver's share; and, for
  asphalt in place of chemfuel, a postfix on its public static `GetInSituModifier`, which already tells the site a material is not
  needed, with our own code then drawing the asphalt from the hopper in step with the work. Both live in a tie-in assembly loaded only
  with Rails and Roads.

## Figures to argue with [A]

- **Asphalt a tile**: 240 kg, the mass of the 300 chemfuel it replaces (0.8 kg a unit [code]). One crude column at full firing (139 kg a
  day) supplies a tile about every two days; at triple (418 kg) about one and a half a day.
- **Work** [O, card `rp-work`; the figure A]: the paver adds the work of three colonists at construction speed 1.0, while a crew member
  with the road's minimum construction skill drives it. **Without the roller the paver adds half that, one and a half colonists** [O, card
  `rp-roller`; the half is A]; the roller adds nothing of its own, but needs any colonist to drive it. A crew that loses its roller slows
  rather than stops.
- **Heat**: the hopper holds 150 °C and runs from 100 °C, as the asphalt tank does [code]; lagged, it sets in about a day without heat,
  so a night's rest does not set it, as Rails and Roads stops crews at night [code].

## What it changes for the player (the four questions)

- **Lets**: pave the routes the colony's trucks use, and use the crude column's asphalt for something lasting.
- **Stops**: a road crew with no driver, no stone or a cold hopper getting the paver's speed.
- **Changes**: what a road crew is (colonists, a paver, a roller, a stone wagon such as the tipper), and makes the heated tank and pipe the start
  of a supply chain.
- **Noticed by**: Rails and Roads' road sites and their messages; every later caravan on the road, ours and others'; the world travel
  speeds, once built ([WT2](world-travel-speeds.md): an asphalt road keeps 80 % of a vehicle's road speed against 55 % for dirt); towns
  and client states reached by road; the crude column and the tank farm.

## Other factions' vehicles (the vehicles' rule)

- **In a raid on us**: no faction brings a paver, so nothing (agent's choice: pavers are not fighting vehicles).
- **Parked at a base we attack**: none stand there, as no faction is given one.
- **Captured or bought**: works as ours, as every vehicle mechanic does.
- **Cost with several**: nothing on a map; on the world map, one figure a road crew at its work, whether it has one machine or both.

## Upgrade tree (sketch) [A]

Each node moves a figure that changes an outcome, and each that can be seen is drawn on the paver (the shared rule on upgrades and
pictures). It is checked against the vehicle standard and `check-upgrade-trees.py` once it has Defs.

| Node | Link | What it moves | Drawn |
| --- | --- | --- | --- |
| Screed extensions | Free-standing | More work: a wider strip at a pass | Yes, at the screed's ends |
| Hopper lagging | Free-standing | Hours before a cold hopper sets | Yes |
| Melting kettle | Free-standing | Melts asphalt blocks from the caravan into the hopper [O, card `rp-supply`] | Yes, behind the cab |
| Roller: vibration | Free-standing, on the roller | More of the roller's share | No: inside the drums |
| Roller: water spray | Free-standing, on the roller | Keeps hot asphalt off its drums [C]; a water tank refilled by people (the accessory rule) | Yes, the tank |
| Work lights, on either | Free-standing | Paving at night, which Rails and Roads does not allow today: a third patch, and only if the owner wants it | Yes |

## Parts [A]

Ours first, other mods' as stand-ins (the vehicles' rule): the tracks, engine and hydraulics as on our heavy vehicles; new for the
paver, the screed plates (they wear as it works), the hopper's heater and the mixer's paddles; for the roller, its two drums and their
vibrators.

## Art [A]

The paid route, as for every vehicle in the game world (no stand-in art for vehicles): **two pictures**, the bare paver and the bare
roller, with each drawn node as its own overlay, planned before the first picture [O: two vehicles]. None is asked for until the build
has the owner's go.

## The owner's answers

The owner answered all seven cards on 17 Dec 2026 [O]; each took the agent's lean but the first. The eighth, `rp-roller`, asked after
the first answers, was answered the same day with the agent's lean [O].

| Card | Asked | The owner's answer |
| --- | --- | --- |
| `rp-machines` | One machine, a paver and a roller, or a train with a mixer trailer | **A paver and a roller** (the lean was one machine) |
| `rp-asphalt` | How our asphalt meets the road's chemfuel | **It stands in for the chemfuel** |
| `rp-work` | How much faster the paver makes a road crew | **The work of three colonists, with a skilled driver** |
| `rp-hopper-sets` | What a hopper that sets solid costs | **As the line: warm it again** |
| `rp-supply` | How a paver far from home gets more asphalt | **Melt blocks the caravan carries; a heated tanker later** |
| `rp-without-asphalt` | What it does in a game without our asphalt | **It pays the road's chemfuel, and adds its work** |
| `rp-home-map` | Whether it also lays asphalt floors on a map | **Later, after the world map** |
| `rp-roller` | What the roller adds to a road crew with the paver | **The paver's work counts in full only with the roller** |

**No card is open.** The answers above are carried into this record; the cards are gone from `config/decisions.json`. The build, and
any art, waits for the owner's go.

## Who chose what

- **The owner** [O]: a vehicle; every step of laying asphalt in as few passes as possible; its value on the world map; and the eight
  answers above, a paver and a roller among them.
- **The agent** [A]: everything else here, for the owner to revise: Rails and Roads as the road builder, the parts, the figures, the
  tree and the leans.

## Sources

- Rails and Roads of the Rim (Continued), Workshop 3271115410: Vampiresbane, continued by Mlie; original Roads of the Rim by Loconeko,
  RimRoads by Jecrell. Its 1.6 Defs and decompiled code, read 17 Nov and 17 Dec 2026, summarised in our own words
  ([Steam page](https://steamcommunity.com/sharedfiles/filedetails/?id=3271115410)).
- Vögele (Wirtgen Group): manufacturer's material; the 98 % is their own claim under ideal conditions.
- Python Manufacturing's Python 5000: trade press, and the
  [Caltrans report](https://dot.ca.gov/-/media/dot-media/programs/research-innovation-system-information/documents/f0016942-ca14-2338-finalreport.pdf),
  which tested one; the sources do not say why it was later taken out of service.

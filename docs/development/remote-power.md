# Power for far places: lines, towers and what feeds them (4 Dec 2026)

**Status (4 Dec 2026):** design only. **No line and no tower is built.** One small part exists already: the place in the code where such a line would plug in, and a tie with another author's power grid outposts, both made for [the over-the-horizon radar](radio-over-the-horizon.md#slices-1-and-2-as-built) (Radio 0.200.0). Building the rest waits for the owner's word.

**Where it came from:** the owner, 4 Dec 2026, asked what powers that radar's two sites: "Perhaps we can use our RTG design? It might need a few, but yeah. Or alternatively (or even as well), we can design a remote power solution and transmission towers. We can look to that Outpost mod and its code for inspiration."

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in code; **[sum]** worked out here; **[S]** read as a search summary on 4 Dec 2026, not at the page itself; **[unverified]** from memory, with no source read.

## Read this first

- **The generators came first** [O]. Our radioisotope generators, packed and carried to the sites, are built, and the radar needs nothing more.
- **A power line is worth building only if it feeds more than the radar.** For two sites of 3,600 W and 500 W alone, a caravan with four generators is cheaper and cannot be cut. **The agent's advice: build it when a second home, a mine, a harbour or a town would use it too.**
- **Australia already has the right kind of line**: one thin steel wire, with the ground itself as the way back. About 200,000 km of it feeds far farms [S].
- **The loss is honest arithmetic and it makes the game**: little power goes very far; much power does not.
- **It would be the first thing of yours that runs across the map.** That is what makes it interesting, and what an enemy can cut.

## What the outposts mod does

**Vanilla Outposts Expanded: Power Grid** (`MrHydralisk.VOEPowerGrid`, Workshop 2915686437), read for ideas only [C]. None of its code is used.

| It has | How it works |
| --- | --- |
| An outpost that makes power | From what is delivered to it, by kinds of generator |
| Transmission towers | A number kept by the outpost, not things on the map: each costs 200 steel and 1 component and adds one tile to how far it reaches |
| Loss | One part in a hundred for every 2 tiles |
| Where it goes | To one outlet building on one home map |

- **Good ideas in it:** the reach is bought tile by tile, the loss is simple and said, and one building at home stands for the end of the line.
- **What it leaves open:** nothing is drawn along the way, so nothing can be seen, met or cut; it runs one way, to a home; and nothing but a home can use it.
- **It lists the game to version 1.5.** Whether it runs in 1.7 is not known.
- **What is tied already** (Radio 0.200.0): one of its outposts that feeds no home, whose towers reach a radar site, gives that site what it makes, less its own loss. Two sites in reach share it.

## What a real one is

**Single-wire earth return** is how far farms in Australia and New Zealand have been fed since the 1920s [unverified, the date].

| | |
| --- | --- |
| Voltage | 12.7 or 19.1 kV, from one wire to the ground [S] |
| What feeds it | One transformer, up to about 300 kVA [S]; each farm has one of its own, of 10 or 25 kVA for instance [S] |
| The wire | Mostly galvanised steel: cheap and strong, and it can be strung on far fewer poles. It loses more than aluminium does [S] |
| When it pays | Seldom for less than 3 km [S] |
| Where it fails | Fire. After the fires of 2009 the Royal Commission asked that all such lines in Victoria be replaced in time, and that they should not switch themselves on again after a fault in the worst weeks of summer [S]. Victoria has about 30,000 km of them [S] |

**The loss, worked out** [sum]: `lost = power² × resistance ÷ voltage²`. With steel wire at about 10 ohms a kilometre [unverified] and 12.7 kV, along 300 km, which is 10 tiles as our radars count them:

| Sent | Lost |
| --- | --- |
| 500 W | about 1% |
| 3,600 W, the radar's sender at its best | about 7% |
| 10,000 W | about 19% |
| 20,000 W | about 37% |

**So one line carries a radar site for next to nothing, and struggles with a town.** A player who wants more strings a second wire, or a better one. No rule of ours is needed to make that so.

## The rows

| Row | What | Lets, stops, changes; who notices | Risk |
| --- | --- | --- | --- |
| RP1 | **A line across the world map**, tile by tile, laid by a caravan or a convoy as roads are. Drawn as a thin line with poles. About 50 steel a tile and 1 component for every 5 [A]; half a day's work a tile for three people [A]. Not over deep water or impassable mountains | **Lets** power go where no generator is. **Changes** the world map: something of yours is on it. **Noticed by** every faction whose land it crosses | None by itself |
| RP2 | **The line's end at home**: a transformer building of 2 by 2 that takes a set number of watts from the grid, or gives it. Its button says what arrives at the other end after the loss | **Lets** a colony with power to spare use it elsewhere. **Stops** nothing. **Changes** what surplus is for | Low: it takes no more than it is set to |
| RP3 | **The loss, by the real sum above**, for the wire chosen: steel, or aluminium at twice the price and a quarter of the loss [A]. Branches share what is sent | **Changes** where a line is worth it | None |
| RP4 | **Radar sites, relay posts and other far places take power from it.** The code has the place for this already: `SitePowers.Register` | **Lets** the sites do without generators, which go home again | None |
| RP5 | **Home to home**: one home's reactor feeds another's freezers | **Lets** a small outpost colony be small. **Changes** what it means to lose a home | Medium: cut, the far home goes dark. It gets what it can make itself |
| RP6 | **Towns buy power.** A friendly town the line reaches pays silver by the day, and thanks you. Cut off without a word, it is cross | **Lets** a reactor earn. **Noticed by** the town, every day | Low |
| RP7 | **The line carries a signal too.** Real ones do: a telephone and slow data on the same wire [unverified]. It counts as a slow data link between its ends that no weather touches and nobody overhears | **Lets** mail, books and radar pictures go by it | None |
| RP8 | **It hums on HF.** An old line is a well-known misery of radio amateurs [A, the owner will know]. A worn one adds noise to HF at every home and site it passes, until somebody sees to it | **Changes** where the HF station stands. **Noticed by** the radio watch | Low |
| RP9 | **Storms, age and fire.** Lightning or wind brings a span down: the line is dead until a caravan mends that tile. **In a hot dry summer a fallen wire may start a fire** on the tile or near a home, as they truly have | **Stops** the line being forgotten. **Changes** what a dry summer is. **Noticed by** whoever lives there, and they remember whose line it was | Medium: goodwill, and a fire |
| RP10 | **Enemies cut it, and may tap it.** A hostile town near it cuts a span now and then, or takes part of what it carries, which shows as a loss the sum does not explain | **Stops** a line across enemy land being free. **Changes** its route. **Noticed by** you, in the figures | High where a home depends on it: behind a setting, **off at first** |
| RP11 | **A place that only makes power**: a dam, a wind ridge, a geothermal field, found by a survey and built in stages as the radar's sites are | **Lets** good ground be worth holding | As the radar's sites |
| RP12 | **Pictures**: poles along the line, the transformer, the buttons. Poles and buttons drawn by script; the transformer stands in the world, so it is bought, on the owner's word, with the price | | |

## What each lets, stops and changes, in short

| | |
| --- | --- |
| **Lets** | Sites, posts and small homes live on one good power station; a reactor earn; a wire talk |
| **Stops** | Nothing you have now |
| **Changes** | Where you build, whom you stay friends with along the way, what a storm or a dry summer means |
| **Noticed by** | Towns on its way, enemies, HF operators, whoever lives at the far end |

## Risks and settings

| Behaviour | What can be lost | Grade | Setting |
| --- | --- | --- | --- |
| A span falls or wears | Power at the far end until it is mended | Low to medium | **Power lines wear and storms bring them down**, new, on [A] |
| A fallen wire starts a fire | Part of a map, goodwill | Medium | The same one, with the fire as its own tick, on [A] |
| Enemies cut or tap it | Power at the far end, at the worst time | High | **Enemies find power lines**, new, **off** [A] |

## What it costs to make

| Slice | Rows | Size |
| --- | --- | --- |
| **1. A line that works** | RP1 to RP4, RP12 | Large: a thing that lies across tiles is new for us. Roads in the Framework are the nearest ([road work](vehicle-road-work.md) lays them) |
| 2. Homes and towns | RP5, RP6 | Medium |
| 3. The wire talks and hums | RP7, RP8 | Small to medium |
| 4. What can happen to it | RP9, RP10 | Medium |
| 5. Places that make power | RP11 | Medium, with what the radar's sites already are |

**Cost in play:** the lines are a list of tiles. What each carries is worked out when something changes and once a game hour, never each tick. Drawing is one mesh, made again only when a line changes.

## Links with other records

- [The over-the-horizon radar](radio-over-the-horizon.md): the first thing that would use it.
- [Radioisotope power](rtg.md): the generators that do the work now.
- [Working boats](working-boats.md): a harbour far from home, and lighthouses.
- [A living region](living-region.md): towns that live beside the line.

## Still open

On D'thorga Companion's **Decisions** page (`config/decisions.json`).

| | Question | The options | The agent's lean |
| --- | --- | --- | --- |
| 1 | Shall the lines be built, and when? | With the next thing that would use one · Now, for the radar's sites · Not at all: generators are enough | **With the next thing that would use one** |
| 2 | Is the line on the map, or only a figure? | Laid tile by tile, seen and cut · Towers bought as a reach, as the outposts mod does | **Laid tile by tile**: it is most of what makes it worth having |
| 3 | What may it feed? | Far sites only · Homes too · Homes and towns | **Homes and towns** |

## Who chose what

- **[O]** Radioisotope generators for the radar's sites; that a remote power solution with transmission towers be designed, with the outposts mod for inspiration.
- **[A]** Everything else here: the kind of line, the rows, every price, the settings and their defaults, the order, the three leans.

## Sources

| What | How it was read |
| --- | --- |
| Vanilla Outposts Expanded: Power Grid, its public source and Defs | Read, for ideas only, 4 Dec 2026 |
| ESD News, ["SWER still going strong"](https://esdnews.com.au/swer-still-going-strong/): 200,000 km, 19.1 and 12.7 kV, 300 kVA | As a search summary |
| Western Power, [distribution design catalogue, transformers](https://www.westernpower.com.au/siteassets/documents/documents-and-policies/distribution-design-catalogue/distribution-design-catalogue-transformers.pdf): 10 and 25 kVA | As a search summary |
| Energy Safe Victoria, [Powerline Bushfire Safety Taskforce, final report, 2011](https://energysafe.vic.gov.au/sites/default/files/2022-12/PBST_final_report_30Sep2011.pdf), on recommendations 27 and 32 of the 2009 Royal Commission | As a search summary |
| Victorian Government, [powerline bushfire safety programme, progress report 2012 to 2019](https://www.energy.vic.gov.au/__data/assets/pdf_file/0029/590564/Powerline-bushfire-safety-program-Progress-report-2012-19.pdf): 30,000 km | As a search summary |

**Each figure marked [S] or [unverified] is read at a source before the row that uses it is built**, the wire's resistance first of all.

# Power for far places: lines, towers and what feeds them (4 Dec 2026)

**Status (5 Dec 2026):** **all of it is built.** [Part 1](#part-1-as-built) (Framework 0.455.0, Radio 0.206.0): RP1 to RP6, RP12 and the first half of RP9. [Part 2](#part-2-as-built) (Framework 0.457.0, Radio 0.210.0): RP7, RP8, the rest of RP9, RP10 and RP11. of [the test pass](../in-game-test-pass.md).

**Where it came from:** the owner, 4 Dec 2026, asked what powers that radar's two sites: "Perhaps we can use our RTG design? It might need a few, but yeah. Or alternatively (or even as well), we can design a remote power solution and transmission towers. We can look to that Outpost mod and its code for inspiration."

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in code; **[sum]** worked out here; **[S]** read as a search summary on 4 Dec 2026, not at the page itself; **[unverified]** from memory, with no source read.

## Read this first

- **The generators came first** [O]. Our radioisotope generators, packed and carried to the sites, are built, and the radar needs nothing more.
- **A power line earns its keep by feeding more than the radar.** For two sites of 3,600 W and 500 W alone, a caravan with four generators is cheaper and cannot be cut. The agent advised waiting for another use; **the owner chose to build it now, and to feed homes, towns and other factions too** [O], which is that use.
- **Australia already has the right kind of line**: one thin steel wire, with the ground itself as the way back. About 200,000 km of it feeds far farms [S].
- **The loss is honest arithmetic and it makes the game**: little power goes very far; much power does not.
- **It would be the first thing of yours that runs across the map.** That is what makes it interesting, and what an enemy can cut.

## Part 1 as built

Framework 0.455.0 and Radio 0.206.0, 5 Dec 2026. **Everything here that is not marked [O] is the agent's choice, for the owner to revise.** Every figure is in one Def, `Defs/Phobos/Framework/PowerLines.xml`.

### What differs from the design

| Design | As built | Why |
| --- | --- | --- |
| Steel wire at about 10 ohms a kilometre [unverified] | **11 ohms a kilometre at 20 °C**, galvanised steel of three strands of 2.75 mm | Read at [Olex's aerial catalogue](https://media.mmem.com.au/Datasheets/Olex/Olex_Aerial.pdf), 5 Dec 2026 |
| `lost = power² × resistance ÷ voltage²`, with what is sent: 37% of 20,000 W over 300 km | **The same law with what arrives**, as real lines hold their voltage up along the way with regulators: `arrives = sent ÷ (1 + sent × ohms ÷ volts²)`. 500 W loses 1%, 3,600 W 7%, 20,000 W 29% | The first form says a line can lose more than is put into it |
| No limit | **No place is brought more than `volts² ÷ (2 × ohms)`**, where half is lost | Beyond it a far user would take nearly all a near one lives on, for nearly nothing |
| RP2: its button says what arrives | The **window** says it for every line, and the transformer's own text what it sends or takes | A line has many ends |
| RP4: relay posts take power | **They want none**: a mast of ours runs on its own kit, by the owner's card. Only the radar's sites take it, and other mods' places may | Nothing of theirs has a use for it |
| RP6: agreed by radio or on a visit | Also **by a comms console**, unless the radio's setting says that the console needs reach | The base game has no radio |
| RP9: a storm brings it down | **A chance each day** for each tile, by its age, its rain and its trees, not the weather of the hour | A tile with no map has no weather |

### The agent's choices

| | |
| --- | --- |
| **Work** | 18 hours of one builder to lay a tile, 5 to mend, 1½ to go over, 6 to take down; up to 1.8 times as much in mountains |
| **When there is not enough** | Towns that pay, then far places, then homes that take: a home takes all it is set to, and would leave nothing |
| **What a town wants** | 12 W a person, 1,000 to 20,000 W; people of industry or later who are no enemies |
| **What it pays** | 8 silver for each 1,000 W and day, an ally a quarter more. 5,000 W is 40 silver a day, 600 a quadrum |
| **Notice** | 5 days |
| **Anger** | After 12 hours in the dark, or 72 where a fallen wire is why: 6 goodwill, and 1 more for each 10 days it was relied on, 20 at the most. After 8 days they end it and keep what they owe |
| **Their silver** | Every 15 days from 100 up, with 2 goodwill |
| **Leave to pass** | 15 silver for each tile near the town, 50 at the least. Not asked: 8 goodwill, once |
| **Falling** | 4 in 10,000 a day for a new tile with a metre of rain a year: a line of 20 falls about once in two years |
| **Also there** | Going over a line so that it counts as new; taking it down for 60% of its metal; forks and lines that join |

### In code

- **`Rules/PowerLineRule`, `PowerFlowRule`, `TileRouteRule`, `PowerContractRule`**: the loss, who gets what from whom, the route and the money. Game-free, with tests.
- **`PowerLines/WorldComponent_PhobosPowerLines`**: the stretches, jobs, leaves and contracts, all saved. `PowerLineWorks` is the line itself on the kit of [world lines](../world/world-lines.md): the caravans' work since 0.849.0, with vehicles and aircraft helping, and since 0.853.0 the planning, the wear, the saving and the picture too. `PowerTowns` is the towns, and `CompPhobosTransformer` the end at home.
- **`CaravanTravel`** asks whether a caravan or a convoy stands, and sends it on. The vehicles part fills it, as a convoy has a pather of its own. The radar sites use it now too.
- **Radio**: `WorldObject_PhobosRadarSite.WantsFromLine` is what its other sources leave it short of its best, never less for what the line brings.

**Cost in play:** nothing with no line and no transformer. Otherwise a look every 250 ticks at the caravans at work and the batteries; the whole sum when something changed and once a game hour; the drawing once when a line changes.

### Pictures

- **The poles, the planned and fallen lines and 11 buttons are drawn by script** (`assets/phobos-framework/draw_power_lines.py`), at no cost.
- **The transformer has a picture of its own since Framework 0.461.1**, bought on the owner's card of 5 Dec 2026 ("one try, because they've all been VERY similar lately") and picked by them. It cost US$0.059. It had a script-drawn one before.

### Found while building

- **The game counts a home's power sources by the sign of a Def's figure.** A far home fed by a line alone would have had none, so the transformer's figure is below 0 and the line sets what it truly does.
- **A transformer its home cannot feed must still show what it would draw**, or the home's net never switches it on again.
- **A far user that asked too much of the wire starved a near one** in the first form of the sum. Hence the limit above, and a test.

## Part 2 as built

Framework 0.457.0 and Radio 0.210.0, 5 Dec 2026. **Everything here that is not marked [O] is the agent's choice, for the owner to revise.** The figures are in `PowerLines.xml` and `PowerStations.xml` (Framework) and in `Rules.xml` (Radio).

### What lives along a line

| Row | As built | Its figures [A] |
| --- | --- | --- |
| **RP7, data on the wire** | Standing wire joins its ends for data, whether power flows or not. Ends: a home with a transformer that is not broken down, a finished radar site, a relay mast or post that works, a town whose contract has begun. It is a way of its own for mail (**power line**, a straight yellow line on the mail's map), for a radar site's picture and for another home's radar picture. Nobody reads mail on it | 1,200 bit/s, whatever the length. Real signals on power lines ran at tens to hundreds of kHz, from a few tens of bits a second to 2 Mbit/s today [S] |
| **RP8, the hum** | Every place the line ends at or passes has more noise on HF, if power flows and nobody has seen to that tile for long. The HF bands tab says which bands, how much, for how many years, and what stops it | Silent for half a year, then 3 dB a year, 12 dB at most. Whole up to 10 MHz, and half as much for each doubling above. Real line noise is also strongest on the lowest bands [S] |
| **RP9, fire** | When a live stretch falls, a chance by the hottest hour of the coming day and by the land's rain. Up to 3 more stretches come down with burning poles. Where one ends at a home of ours, fire starts at that side of its map, if no rain falls. The people of a town near it think less of us. **Setting off at first** [O] | No fire below 25 °C, 60% at 42 °C in dry land, less with rain; 4 spots; 15 goodwill |
| **RP10, cut** | A hostile town within reach cuts a stretch, or now and then pulls down a power place nobody is at. Never where a caravan or a map of ours is. **Off at first** [O] | 5 tiles; about once in 30 days for each town, times the storyteller's share; a place 1 time in 5 |
| **RP10, tap** | A hostile town takes power from a stretch that carries some, before anybody who was meant to have it. Nobody is told: the window shows the loss in the colour of a warning, with what the wire alone would lose. Going over or mending the tile finds it. **Off at first** [O] | 500 to 2,000 W; about once in 45 days for each town, times the storyteller's share; one tap a people |

**The storyteller has a say in cuts and taps since Framework 0.462.1** [O, 5 Dec 2026: "Have them follow the storyteller, please! ^ ^"]. The agent had leaned to leaving them at a steady pace. Each chance is multiplied by `StoryMercy.Share()`, and a cut or a tap that happens is told to `StoryMercy.Note()`, so one sort of trouble gives way to another: after a cut, no enemy missile hits an aircraft for as many days as the storyteller leaves between two large threats, and the other way round [A]. Falls and fires go by age, weather and country alone [A]. The dev actions ask nobody, and are not noted.

### The places that make power

| Place | Output | Where, in every game | Better ground, by defName | What it takes |
| --- | --- | --- | --- | --- |
| **Dam** | 12,000 W by the river (huge 1, large ¾, river ½, creek ¼) and the land's rain; two fifths in hard frost | A river in hills | Headwater, river confluence, valley, chasm | 200 wood, 850 steel, 14 components; 28 days of one person |
| **Wind ridge** | 10,000 W at most, about a third on average | Hills or mountains beside flat land or water; small hills make three quarters | Windy, cliffs, plateau | 600 steel, 12 components; 16 days |
| **Geothermal field** | 8,000 W, always | One tile in 100, by the planet itself | High geothermal activity, hot springs, lava crater, flow and lake | 900 steel, 20 components; 24 days |
| **Solar field** | 10,000 W at noon, by the sun's height; less where much rain falls | Flat land | Sunny, dry lake, dunes | 660 steel, 18 components; 13 days |

- **Each is built in three parts.** The wind ridge and the solar field make a third after the first and two thirds after the second. The other two make nothing until the last.
- **A third on average is real**: good Australian wind farms make 30 to 35% of their best over a year [S].
- **Hot ground is found by asking.** The caravan's menu says where the nearest lies, within 12 tiles. No survey was built: the menu does its work.
- **Upkeep**: all it can for 30 days with nobody there, then less, down to two fifths after 150 days. Two components put it right. It goes with the setting for wear.
- **What they make is used first**, before any home sends: it is there whether anybody takes it or not.
- **The price is near what the same power costs in the game's own generators**, and a line is wanted on top. What you gain is ground you do not have at home.

### In code

- **`Rules/PowerStationRule`, `PowerLineLifeRule`** and Radio's **`Physics/LineHumRule`**: game-free, with tests.
- **`WorldMap/SiteBuild`**: a place built in stages, taken out of the radar sites, which use it now with the same saved keys.
- **`PowerLines/PowerStations`** says where and how much, `WorldObject_PhobosPowerStation` is the place, `PowerLineDangers` the fires and the enemies.
- **Radio**: `WireWays` (who is joined, and how fast), `LineHum`, `LineHumView`.

**Cost in play:** nothing with no line and no power place. A power place under work is looked at once a game hour. With the dangers on, each hostile town is held against each stretch once a day. The hum is read once in 250 ticks for each place asked about.

### Pictures

- **The four places, a picture for each part, and their four buttons are drawn by script** (`assets/phobos-framework/draw_power_places.py`), at no cost.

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

## The owner's choices

All on 4 Dec 2026. Three were answered on the Decisions page, the rest as cards. Every option is recorded; **the first in each list was the agent's lean**.

| # | Question | Options, as put | Answer |
| --- | --- | --- | --- |
| 1 | Shall they be built, and when? | With the next thing that would use one · Now, for the radar's sites · Not at all | **Now, for the radar's sites** |
| 2 | Is a line really on the map? | Laid tile by tile · Towers as a reach, a number | **Laid tile by tile** |
| 3 | What may it feed? | Homes and towns · Far sites only · Your homes too | In their words: "Homes, towns, far sites, and other factions where they pay appropriately and are mad if you suddenly cut their connection ^ ^" |
| 4 | How is it laid? | Plan a route, then lay it · One tile at a time · Lay it while travelling (a switch on the caravan) | **Plan a route, then lay it**: the route shows its cost, its loss and whose land it crosses; a caravan works along it by itself, about half a day a tile for three people, and can stop and go on later |
| 5 | How does a town pay? | A contract, paid by the day · Silver dropped to you every quadrum · Goods or silver, your choice · Goodwill only | **A contract, paid by the day**: watts and price agreed by radio or on a visit; silver adds up at the town, for a caravan to collect or for them to send now and then. Cut off without notice costs goodwill; with notice it does not |
| 6 | Which dangers? (several) | Wear and storms (on) · Bushfire from a fallen wire (off) · Enemies cut it (off) · Enemies tap it (off) | **All four**, each with its own setting, and those defaults |
| 7 | Which extras? (several) | The wire carries data · An old line hums on HF · Places that only make power · Better wire (aluminium) | **All four** |
| 8 | What if home runs short? | You set it for each line · Home always comes first · It keeps sending | **You set it for each line**: "home first" lets go below a battery level you set, "always send" goes on until they are flat. Contracts start on "always send" |
| 9 | What does it take to cross land near a town? | Ask towns close by · Free everywhere · Rent by the year | **Ask towns close by**: within about 3 tiles, free from an ally, some silver from a neutral town, never from an enemy. It may be built without asking, and the town minds |
| 10 | Which places make power? (several) | Dam on a river · Wind ridge · Geothermal field · Solar field | **All four**, and in their words: "Many of these, if not all, can be provided for as geographical features that appear as landmarks on the world map we can use to state whether something can or should be there." See [RP11](#where-power-places-may-stand) |
| 11 | In what order? | Two parts, one after the other · Everything, then test once · Radar noise first, then the lines | **Radar noise first, then the lines** in two parts |

**Asked by the owner after the cards:** "We'll need to provide for players without Odyssey then, or simply disable this kind of thing for those without the right DLCs?" **Provide for them** [A]: the table below does, at little cost.

### Where power places may stand

**The landmarks are the game's own, from Odyssey** [C]: `LandmarkDef` names a place on the world map, and each tile may have features (`TileMutatorDef`), landmark or not. `WorldLandmarks` gives a tile's landmark and `Tile.Mutators` its features. Vanilla's base game has only a few features (river, coast, mountain, caves).

| Place | Every player: from the base game's own tile | With Odyssey, better ground |
| --- | --- | --- |
| **Dam** | A river tile in hills; stronger on a larger river and with more rain | Headwater, river confluence, valley, chasm |
| **Wind ridge** | Hills or mountains beside open land | **Windy** (`WindyMutator`), cliffs, plateau |
| **Geothermal field** | About 1 tile in 100, set by the tile's own number and found by a survey or on the spot: as rare as Odyssey's | **High geothermal activity** (`SteamGeysers_Increased`), hot springs, lava crater, lava flow, lava lake. Seen on the map without a survey |
| **Solar field** | Flat land with little rain; by latitude and season | **Sunny** (`SunnyMutator`), dry lake, dunes |

- **Which features count, and by how much, is data in our Defs**, by defName, so another mod's landmark is one line and a missing DLC is nothing.
- **Nothing is switched off without Odyssey.** Only the better ground is missing, and the map's marks for it.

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
| RP1 | **A line across the world map**, tile by tile, along a route planned first and then laid by a caravan or a convoy by itself [O]. Near a town, its leave is asked [O]. Drawn as a thin line with poles. About 50 steel a tile and 1 component for every 5 [A]; half a day's work a tile for three people [A]. Not over deep water or impassable mountains | **Lets** power go where no generator is. **Changes** the world map: something of yours is on it. **Noticed by** every faction whose land it crosses | None by itself |
| RP2 | **The line's end at home**: a transformer building of 2 by 2 that takes a set number of watts from the grid, or gives it. Its button says what arrives at the other end after the loss | **Lets** a colony with power to spare use it elsewhere. **Stops** nothing. **Changes** what surplus is for | Low: it takes no more than it is set to |
| RP3 | **The loss, by the real sum above**, for the wire chosen: steel, or aluminium at twice the price and a quarter of the loss [A]. Branches share what is sent. **Each line says whether home comes first** when the batteries run low, or it sends on [O] | **Changes** where a line is worth it | None |
| RP4 | **Radar sites, relay posts and other far places take power from it.** Built otherwise than through `SitePowers.Register`: what a line brings depends on what the others leave it short of | **Lets** the sites do without generators, which go home again | None |
| RP5 | **Home to home**: one home's reactor feeds another's freezers | **Lets** a small outpost colony be small. **Changes** what it means to lose a home | Medium: cut, the far home goes dark. It gets what it can make itself |
| RP6 | **Towns buy power**, by a contract [O]: watts and price agreed by radio or on a visit, silver by the day, kept at the town until fetched or sent. Cut off without notice, they are angry [O]: goodwill falls, more the longer they relied on it [A] | **Lets** a reactor earn. **Noticed by** the town, every day | Low |
| RP7 | **The line carries a signal too.** Real ones do: a telephone and slow data on the same wire [unverified]. It counts as a slow data link between its ends that no weather touches and nobody overhears | **Lets** mail, books and radar pictures go by it | None |
| RP8 | **It hums on HF.** An old line is a well-known misery of radio amateurs [A, the owner will know]. A worn one adds noise to HF at every home and site it passes, until somebody sees to it | **Changes** where the HF station stands. **Noticed by** the radio watch | Low |
| RP9 | **Storms, age and fire.** Lightning or wind brings a span down: the line is dead until a caravan mends that tile. **In a hot dry summer a fallen wire may start a fire** on the tile or near a home, as they truly have | **Stops** the line being forgotten. **Changes** what a dry summer is. **Noticed by** whoever lives there, and they remember whose line it was | Medium: goodwill, and a fire |
| RP10 | **Enemies cut it, and may tap it.** A hostile town near it cuts a span now and then, or takes part of what it carries, which shows as a loss the sum does not explain | **Stops** a line across enemy land being free. **Changes** its route. **Noticed by** you, in the figures | High where a home depends on it: behind a setting, **off at first** |
| RP11 | **Places that only make power**: a dam, a wind ridge, a geothermal field, a solar field [O], built in stages as the radar's sites are, [where the land allows](#where-power-places-may-stand) | **Lets** good ground be worth holding | As the radar's sites |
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
| A span falls or wears | Power at the far end until it is mended | Low to medium | **Power lines wear and storms bring them down**, new, on [O] |
| A fallen wire starts a fire | Part of a map, goodwill | Medium | **Fallen power lines start fires**, new, **off** [O] |
| Enemies cut it | Power at the far end, at the worst time | High | **Enemies cut power lines**, new, **off** [O] |
| Enemies tap it | Part of what is sent | Medium | **Enemies tap power lines**, new, **off** [O] |

## What it costs to make

**The order is the owner's** [O]: the over-the-horizon radar's noise first, then these two parts, the first playable while the second is built.

| Part | Rows | Size |
| --- | --- | --- |
| **1. The lines**: planned and laid, the loss, both wires, radar sites and posts, homes, towns with contracts, leave to cross, wear and storms | RP1 to RP6, RP12, the first half of RP9 | Large: a thing that lies across tiles is new for us. Roads in the Framework are the nearest ([road work](vehicle-road-work.md) lays them) |
| **2. What lives along them**: data on the wire, the hum, fires, enemies who cut and tap, the places that make power | RP7, RP8, the rest of RP9, RP10, RP11 | Large |

**Cost in play:** the lines are a list of tiles. What each carries is worked out when something changes and once a game hour, never each tick. Drawing is one mesh, made again only when a line changes.

## Links with other records

- **[Mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X36: phone base stations in the wild need the same power.
- [The over-the-horizon radar](radio-over-the-horizon.md): the first thing that would use it.
- [Radioisotope power](rtg.md): the generators that do the work now.
- [Working boats](../boats-and-submarines/working-boats.md): a harbour far from home, and lighthouses.
- [A living region](../world/living-region.md): towns that live beside the line.

## Still open

Nothing: the three questions of the Decisions page and eight cards [are answered](#the-owners-choices). Prices, watts and distances are the agent's, to be revised in play.

## Who chose what

- **[O]** Radioisotope generators for the radar's sites; that a remote power solution with transmission towers be designed, with the outposts mod for inspiration.
- **[O]** Everything in [the owner's choices](#the-owners-choices), the landmarks as ground for power places among them.
- **[A]** The kind of line, every price, watt and distance, which of the game's features suit which place, and that players without Odyssey lose nothing but the better ground.

## Sources

| What | How it was read |
| --- | --- |
| Vanilla Outposts Expanded: Power Grid, its public source and Defs | Read, for ideas only, 4 Dec 2026 |
| ESD News, ["SWER still going strong"](https://esdnews.com.au/swer-still-going-strong/): 200,000 km, 19.1 and 12.7 kV, 300 kVA | As a search summary |
| Western Power, [distribution design catalogue, transformers](https://www.westernpower.com.au/siteassets/documents/documents-and-policies/distribution-design-catalogue/distribution-design-catalogue-transformers.pdf): 10 and 25 kVA | As a search summary |
| Energy Safe Victoria, [Powerline Bushfire Safety Taskforce, final report, 2011](https://energysafe.vic.gov.au/sites/default/files/2022-12/PBST_final_report_30Sep2011.pdf), on recommendations 27 and 32 of the 2009 Royal Commission | As a search summary |
| Victorian Government, [powerline bushfire safety programme, progress report 2012 to 2019](https://www.energy.vic.gov.au/__data/assets/pdf_file/0029/590564/Powerline-bushfire-safety-program-Progress-report-2012-19.pdf): 30,000 km | As a search summary |
| Olex, [aerial catalogue](https://media.mmem.com.au/Datasheets/Olex/Olex_Aerial.pdf): galvanised steel conductor 3/2.75, 11 ohms a kilometre at 20 °C | **Read, 5 Dec 2026** |
| That one such line in central Queensland supplies about 100 kW and may run more than 300 km | As a search summary, 5 Dec 2026; used for nothing |

| ABB Review, [power line carrier](https://library.e.abb.com/public/e592d40970c750a8c12571930041e152/50-53%202M633_ENG72dpi.pdf), and Siemens, [PowerLink IP](https://www.siemens.com/en-gb/products/smart-communications/powerline-carrier-powerlink-ip/): signals on power lines at about 40 to 500 kHz, today up to 2 Mbit/s | As search summaries, 5 Dec 2026 |
| Thompson, [QST](https://www.arrl.org/files/file/RFI/Thompson%20Noise.pdf), and Foerster, [QST, Feb 2015](https://www.arrl.org/files/file/RFI/FOESTER.PDF), on noise from power lines | As search summaries, 5 Dec 2026 |
| [Wind power in Australia](https://www.wikipedia.org/wiki/Wind_power_in_Australia) and [Geoscience Australia](https://www.ga.gov.au/bigobj/GA17056.pdf): 30 to 35% over a year | As search summaries, 5 Dec 2026 |

**Each figure marked [S] or [unverified] is read at a source before the row that uses it is built.** The wire's resistance was.

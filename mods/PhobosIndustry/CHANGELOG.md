# D'thorga Industry changelog

Maintained from 20 December 2026. Draft entries record preparation, not Steam publication; nothing is published yet.

## [Unreleased]

## [0.31.0] - 2027-01-02 - Draft

A works built from plans, and run by them (slice hm-s9.2 and slice hm-s9.3, docs/development/world/scale-up.md, HM443, HM445 to HM457 and HM464 to HM469). They ship together, since a works that could be built and not run would stand idle. That any size may be built at once, and that size costs a hot process some of its yield, is the owner's; the places, the room, the wear, the refit's five days and the words are the agent's, for the owner to revise. It borrows a hall's mark on the world map. No setting is added, removed or given a new default.

### Added

- **Build a works from your plans.** Halt a caravan that carries a roll of plans on empty land, read the plans, choose a size and press Build it here. It goes up in five stages, from goods your caravans bring, and then makes what your plant at home made, as many times over as you chose.
- **It wants people, power and goods, like a hall of your own.** With half the people it does half its work. They need no special skill, and its page says how much of its work they do.
- **It wears out parts.** A works wants components each quadrum for what its work wears out, more in a larger one. Without them it stands still in the end, and says so.
- **It can sell what it makes and buy what it lacks by itself**, its by-products too. Towns near take only so much, so look at the market in the plans' window before you build large.
- **Refit it to newer plans.** Run your plant at home better for another year, draw new plans and take them to the works. It stands still for five days and then works by them.

### Changed

- The buttons and lines a hall shares with a works now say it or here in place of the hall.

### Save compatibility

- Safe to add mid-game. Halls you have go on as they were.
- Going back to an older version loses every works, with the people, goods and silver in it. Take them down with a caravan there first.

### For modders

- PhobosHallExtension has a new field, works: a world object whose stages give names, pictures and skill alone, and whose costs, places and room come from the plans it is built by.

## [0.30.0] - 2027-01-02 - Draft

Plans drawn from a plant that has run for a year (slice hm-s9.1, docs/development/world/scale-up.md, HM440 to HM449, HM452 and HM458 to HM463). That any plant may be copied at any size, by its own last year, less what size does to its heat, is the owner's; the figures, the roll, its price and the words are the agent's, for the owner to revise. Needs D'thorga Chemistry for a plant to draw. No setting is added, removed or given a new default.

### Added

- **Draw up the plans of a plant you have run well.** After four quadrums of work, any machine of D'thorga Chemistry that gives goods people can carry has a button, Draw up the plans. It sets down what the plant took and made in a day, standstills and all, on a roll of plans.
- **See what a works many times its size would be.** Read the plans and move the slider from twice to a thousand times as large: what it would take and make, its power, its people, its cost, and what a quadrum's goods are worth. Ten times the size costs about four times as much.
- **Size changes the heat.** A plant that makes its own heat yields a little less when it is huge, unless you choose extra cooling. One that must be heated burns less fuel.
- **Carry the plans to where a works would stand**, and they say what the towns near there would buy.
- **A roll of plans is a good**: keep it, give it away, or sell it to traders who buy computing goods.

### Save compatibility

- Safe to add mid-game. A plant's book has held what the plans need since D'thorga Framework 0.1063.0, so a year's work from then on counts.
- Going back to an older version loses every roll of plans, with a line in the log for each.

### For modders

- Every plant on D'thorga Framework's plants engine gains the button by itself. A Def with CompProperties_PhobosPlant needs nothing more.

## [0.29.0] - 2027-01-02 - Draft

Halls of your own inside other people's towns (slice wi-s5.5, docs/development/world/world-industry.md, IN35, IN68, IN69, IN71 and IN88 to IN95). That a client or a friend may house one, and take a share of its profit that you can raise, is the owner's; the stages, the numbers, the sale and the words are the agent's, for the owner to revise. Needs D'thorga Signals and Society 0.639.0. No setting is added, removed or given a new default.

### Added

- **Build a hall of your own in a friendly town.** Halt a caravan in a town that likes you, at 20 goodwill or better, and press Build a hall here. Its people build it from the goods you bring and then work in it for pay, so none of yours have to.
- **Order a hall in a client's town from home.** The order goes by radio where you reach its people, and by a rider where you do not. Then send a caravan with the goods.
- **The town takes a share of what each quadrum leaves.** A client takes a tenth. A friend takes a third at 20 goodwill and less the better it likes you, down to a tenth. In a bad quadrum it takes nothing.
- **Offer the town more, and it thanks you with goodwill**, half as much as a gift of the same silver. Choose it with The town's share, in the Ledger.
- **Sell a finished hall to its town.** It pays what such a hall costs, if it has the silver, and runs it as its own from then on.
- **A town with a hall of yours has a button, Your hall here**, which opens the Ledger at it, and its page says how the hall does.

### Changed

- **A hall of yours in a town takes one of the places the town has for halls**: one in a village, two in a town, three in a city.

### Save compatibility

- Safe to update mid-game. Halls that stand are as they were.
- **If a town is taken or destroyed, a hall of yours in it is lost** with its goods and silver. Your own people there set out as a caravan.
- **Before going back to an older version, or removing the mod, take down every hall, those in towns too.**

### For modders

- The fields inTown and townHands of PhobosHallExtension make a world object a hall in a town: PhobosIndustry_TownHall is the one the mod uses.

## [0.28.0] - 2027-01-02 - Draft

Halls of your own buy and sell by themselves (slice wi-s5.4, docs/development/world/world-industry.md, IN63 to IN66 and IN83 to IN87). That a hall may sell to towns and buy from them is the owner's; how, how much and when are the agent's choices, for the owner to revise. Needs D'thorga Signals and Society 0.638.0. No mod setting is added, removed or given a new default: each hall has switches of its own, off at first.

### Added

- **A hall can sell what it makes to towns by itself.** Press Buy and sell on the hall, or on its page in the Ledger. Each day it sells to towns within 60 tiles, the best paid first. A town buys no more than it lacks, pays from the silver in its shop, and carters take their pay off the price.
- **A hall can buy what it lacks**, for three days of work at a time, from towns with some to spare. It pays with the silver that lies there, and keeps back what the hired hands will need.
- **Its silver can go to your credit union account.** Once a quadrum, what is over a mark you set is paid into your nearest account. Five days' pay always stays.
- **The choice of what a hall makes says how many towns near would take.**
- **Its page shows what towns bought, what goods cost and what went home**, quadrum by quadrum.

### Changed

- **Most to keep means what stays for you to fetch**, on a hall that sells. The rest is sold, and the hall makes no more than towns would take.

### Save compatibility

- Safe to update mid-game. Halls that stand go on as they were, with buying and selling off.

## [0.27.0] - 2027-01-02 - Draft

Halls of your own on empty land (slice wi-s5.3, docs/development/world/world-industry.md, IN55 to IN82). That you choose each hall's good and run it from the Ledger, the modest pay and the setting that raises it are the owner's; every other figure, the stages, the words and the map mark are the agent's, for the owner to revise. Two settings are added, both on the settings page's new part Halls of your own: How well your own halls pay, 100% at first, and War shuts your halls, on at first. The setup wizard asks about both.

### Added

- **Build a foundry, a tailors' hall or any other hall of your own on the world map.** Halt a caravan on empty land and press Build a hall. It is built in three stages, and people can work in it after the second. Every kind of hall a town can have is yours, if your colony knows how to make something of its kind.
- **You choose what a hall makes**, from everything of its kind your colony has the research for. The list says what each good takes and how fast the people there now would make it. Change it at any time.
- **Bring it goods, and fetch dearer ones.** People who settle there and hired hands from towns nearby do the work. Somebody of middling skill adds 24 silver a day to the goods; a hired hand adds 20 and costs 15.
- **A page in the Ledger, Your halls**, lists every hall and pit of yours with what it does and why it stands still. What it makes, the most to keep, its hired hands and closing it can be set there.
- **A hall says the one thing it waits for**: food, pay, goods, room, power, or somebody skilled enough. With a radio or a power line it says so at once.
- **On somebody's land you need leave.** Neutral people ask 250 silver, allies nothing, and those who dislike you refuse. War with them shuts the hall until the peace: hired hands go home, your people leave as a caravan, and the goods stay.
- **Halls of yours smoke**, as a town's do, with the setting Halls and places pollute.
- **Take a hall down and half of what it was built from comes back**, with everybody and everything in it.
- **How well your own halls pay, a new setting**: from 100% to 350%. At 330% a day's work is worth about what it is at home.
- **War shuts your halls, a new setting**: turn it off and a quarrel over the land stops nothing.

### Save compatibility

- Safe to update mid-game. Halls appear only where you build one.
- **Before going back to an older version, or removing the mod, take down every hall**: people who live in one would be left without a place in your colony.

### For modders

- A kind of hall made with PhobosHallKindDef is the player's to build too, with nothing to add. Its stages, room, leave and hired hands are fields of PhobosHallExtension on the world object PhobosIndustry_OwnHall.

## [0.26.0] - 2027-01-02 - Draft

The people of a pit become code that halls of your own will share, and a town's hands are counted once for all your places (slice wi-s5.2, docs/development/world/world-industry.md, IN60 and IN61). That the nearer place is served first is the agent's choice, for the owner to revise. No setting is added, removed or given a new default.

### Changed

- **A town sends four hired hands in all, not four to each of your pits.** The nearer pit is served first. With two pits close to the same towns, some hands may be called home from the further one: a message says so, and the other pit has them.
- **Hire hands says when every town near enough is already working for you elsewhere.**

### Save compatibility

- Safe to update mid-game, and to go back. Everybody at a pit, their food and their silver stay as they are. The mod saves nothing new.

## [0.25.2] - 2027-01-02 - Draft

Groundwork for halls of your own: the sums they will go by, and what the towns near a home can take, measured (slice wi-s5.1, docs/development/world/world-industry.md, IN62 and IN64). Nothing in the game uses it yet. The figures are the agent's, on the owner's card of 1 Jan 2027, for the owner to revise. No setting is added, removed or given a new default.

### For modders

- **The sums of a colony's own hall are in place, without a hall to use them**: a day's work by skill, whole batches, selling where it pays best, buying where it is cheapest, and a friendly town's share.
- **The economy replay can run your own halls beside a home**, and a history can be made longer by repeating it. Set industry.own.halls to try it.

### Save compatibility

- Safe to update mid-game, and to go back. Nothing new is saved.

## [0.25.1] - 2027-01-01 - Draft

Older pictures cut out again from the same paintings: two of this mod's pictures, of 157 in nine mods, on the owner's yes of 1 Jan 2027 after seeing each before and after (scripts/art/recut.py). Nothing was painted again. No setting is added, removed or given a new default.

### Fixed

- **The conveyor's head and the dredger's wheel have clean edges.** The pale line round them is gone.

### Save compatibility

- Safe to update mid-game, and to go back. Every picture keeps its size and place.

## [0.25.0] - 2027-01-01 - Draft

Needs D'thorga Framework 0.1064.0 and D'thorga Signals and Society 0.635.0. Survey sheets in small, normal and full copies: this mod's part of slice df-s1 and slice df-s3 (docs/development/mail-and-data/files-and-sizes.md, DF1 and DF6), on the owner's cards of 1 Jan 2027. Sizes and prices are the agent's figures, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **Buy a town's survey sheet small**, at half the price. It only says poor, fair or rich for each tile.
- **Sell a town your own sheet in full**, with every lump drawn in, for a third more silver. It is four times as big, and a large one will not go by HF.
- **The survey desk says how big each sheet is** and when it would be done.

### Save compatibility

- Safe to update or go back mid-game.

## [0.24.0] - 2027-01-01 - Draft

Needs D'thorga Framework 0.1062.0. The survey desk shows rich ground and what is left of mined ground: this mod's part of slice pr-s10, slice pr-s11, slice pr-s12 and slice pr-s13 (docs/development/world/prospecting.md, PR20 to PR27), on the owner's cards of 1 Jan 2027. Words are the agent's, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **A surveyed tile says whether its ground is rich or lean**, and how many times the usual ore it holds.
- **Ground you mined says what is left of each ore**, in the tile's own text and in the desk's list. Its grade falls with it.
- **A tile says what is left deep underground** of what was found there.

### Changed

- **Poor, fair and rich now go by how rich the ground is too**, so a tile you surveyed before may change its grade once.
- **What an old survey halt read deep down shrinks as it is found and drilled.**

### Fixed

- **With Realistic Ore Generation, picking a resource at the desk no longer makes the world map stutter.** The first answer for each tile there goes over the whole world, so the desk now asks only about ground you know, a few tiles a second. Where to look needs no answer from it at all.

### Save compatibility

- Safe to update or go back mid-game.

## [0.23.0] - 2027-01-01 - Draft

Needs D'thorga Framework 0.1061.0 and D'thorga Signals and Society 0.633.0. The last of finding what the ground holds: slice pr-s6, slice pr-s7 and this mod's part of slice pr-s8 (docs/development/world/prospecting.md, PR12 to PR14), on the owner's cards of 1 Jan 2027: survey sheets, estimates, and the Datum's readings with the rest. Prices, hours and words are the agent's, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **Survey sheets, on a page of their own at the survey desk.** A town that likes you sells the exact survey of the land its people hold, and buys yours of the land around it that they do not. Both go by the mail. A sheet you bought cannot be sold on.
- **An Estimate button on Where to look.** Somebody at a research bench compares the ground you know and marks what probably lies next to it, as dots on the map. Several people can work on it at once. It is a guess, says how sure it is, and goes once somebody looks at the tile.
- **What a survey truck read deep underground** is in the desk's list, on the map and in the tile's own text.
- **Ore that only lies deep** can be picked at the desk too. It shows where a survey truck found it.

### Changed

- **A tile where a survey truck made a survey halt counts as surveyed**, those from before this version as well.

### Save compatibility

- Safe to update mid-game. After going back, estimates and what was sold to whom are forgotten, and a sheet on its way is lost with its silver: let it arrive first.

## [0.22.0] - 2027-01-01 - Draft

Needs D'thorga Framework 0.1059.0 and D'thorga Signals and Society 0.633.0. Surveying a whole area on one order: slice pr-s3 and this mod's part of slice pr-s4 and of slice pr-s5 (docs/development/world/prospecting.md, PR8, PR10 and PR11), on the owner's cards of 1 Jan 2027: all four wide orders. Figures and words are the agent's, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **A Send page on the survey desk.** Pick an area on the world map, then send a caravan, an aircraft or a recon satellite over it with one press. Beside each it says what it would take, or why it cannot go.
- **A caravan surveys an area by itself.** It picks its own way, best ground first when you have chosen what to look for, and one letter at the end says what it found. It turns back while it still has food and fuel for the way home, and comes home when done if you leave that on.
- **Survey an area is also a button on the caravan**, and Stop surveying takes the order back. What was learned is kept.
- **A button on each find and each place to look** that puts the middle of the area there.

### Save compatibility

- Safe to update mid-game. After going back, a caravan on such an order stops where it is.

## [0.21.0] - 2027-01-01 - Draft

Needs D'thorga Framework 0.1057.0 and D'thorga Signals and Society 0.632.0. Finding what the ground holds: slice pr-s1 and this mod's part of slice pr-s9 (docs/development/world/prospecting.md, PR1 to PR6, PR9 and PR17), on the owner's cards of 1 Jan 2027: two levels of detail, likely country shaded, one survey desk. The desk's button is a painted one the owner picked. Figures and words are the agent's, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **A survey desk on the world map**: a small button at the bottom right. Pick an ore or coal and see everywhere it was found, best or nearest first. Click a line to go there.
- **The world map shows one resource at a time**: solid colours where it is rich, fair or poor, and thin lines over country that could hold it but nobody has looked at.
- **Where to look**: a page that lists such country near your homes and caravans.
- **Every recon satellite's buttons in one place**, without hunting for it over the world: its memory, sweep, senses and close looks. Other factions' recon satellites you know of are listed too.
- **A flight looks two tiles either side of its way**, not only straight down, and tells you once it is down what new ground it saw and the best of it.
- **A caravan that surveys also looks at the six tiles around it.**

### Changed

- **Ground seen from the air or from orbit is known roughly from now on**: what is there, and whether it is poor, fair or rich. Exact figures, and opening a pit, want a caravan's survey. **All you surveyed before stays exact.**

### Save compatibility

- Safe to update mid-game. After going back, ground only seen from above is unknown again; what was surveyed is kept.

## [0.20.0] - 2027-01-01 - Draft

Needs D'thorga Framework 0.1053.0. Iron ore from towns' mines, and the pit works' names: this mod's part of slice hm-s14.3 (docs/development/machines-and-chemistry/blast-furnace.md, HM191 and HM192) and of slice hm-s18 (docs/development/machines-and-chemistry/amortis.md), on the owner's go of 31 Dec 2026. The names are drafts of the agent's that the owner took as they were on 1 Jan 2027; every other word is the agent's, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **A town's iron mine deals in iron ore as well as steel**, with D'thorga Chemistry loaded, for its blast furnace.

### Changed

- **The works beside a pit have their maker's name, Amortis, and new descriptions.** What they take and give is as it was.

### Save compatibility

- Safe to update or go back mid-game.

## [0.19.0] - 2026-12-31 - Draft

Needs D'thorga Framework 0.1046.0. Your own smoke lands on somebody: this mod's part of slice hm-s12.2 (docs/development/machines-and-chemistry/tall-things.md, HM416), on the owner's go of 31 Dec 2026. The shares are the agent's, authored, for the owner to revise. No setting is added, removed or given a new default: the one that covers it is Halls and places pollute.

### Added

- **Smoke from works at your home now counts for the land around it**, as the smoke of towns' halls does, with D'thorga Chemistry and pollution in the game. A tall stack sends more of it downwind to your neighbours, and a scrubber washes most of it out.

### Save compatibility

- Safe to update or go back mid-game.

## [0.18.0] - 2026-12-31 - Draft

Needs D'thorga Framework 0.1045.0. The bucket-wheel dredger: slice hm-s10.2 (docs/development/world/open-cut.md, HM376 to HM378), on the owner's go of 31 Dec 2026: "Coal: belt, town gas, dredger", and their two cards of the same day, "The dredger reaches deeper coal" and "The dredger wants 20 kW". Its pace, costs and wear are the agent's, authored, for the owner to revise. The bucket wheel and the pit's mark are painted ones the owner picked. No setting is added, removed or given a new default.

### Added

- **A bucket-wheel dredger digs ten times what its crew of six could by hand**, about 6 tonnes a day, once a pit is finished and has 20,000 watts to spare. The pit's own power station is enough for it.
- **It reaches deeper coal**: the field then holds three times what it began with. A pit that is dug out can still have one.
- **Its bucket wheel is a heavy part**, 600 kg, made at a machining table or bought. With two forged great shafts it goes to the pit in a vehicle.
- **Its teeth wear as it digs.** A button on the pit asks for new ones, and a caravan brings 200 steel and 2 components.

### Save compatibility

- Safe to update mid-game: finished pits stay finished. Before going back, know that a pit's dredger is lost, and that a pit with nothing left but deep coal keeps that coal for digging by hand.

## [0.17.0] - 2026-12-31 - Draft

Needs D'thorga Framework 0.1044.0. A conveyor from a pit to your home, and a gas works beside the pit: slice hm-s10.4 and slice hm-s10.7 (docs/development/world/open-cut.md, HM382 to HM386), on the owner's go of 31 Dec 2026: "Coal: belt, town gas, dredger", and their card of the same day, "Ship it now", for char. Every cost, rate and limit is the agent's, authored, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **A conveyor brings what your pit digs home by itself**, across up to 10 tiles of land, day and night. Build a tipping house at home, plan the conveyor to a finished pit, and send a caravan to lay it. It carries up to 8 tonnes a day, less over hills.
- **You choose what it brings.** At first that is the best the pit has: char, then briquettes, then coal nobody there wants. It always leaves the pit's power station and gas works what they need for a day.
- **A gas works beside the pit cooks briquettes into coal char or town gas.** Town gas goes home by pipe and heats your boilers, with D'thorga Chemistry. Without that mod it makes char.
- **Coal char burns as long as four pieces of wood**, for the weight of one briquette. Towns and bulk traders deal in it.

### Changed

- **A pit's power station feeds the works beside it first**, and your power lines get the rest. The pit says how much goes to each. A pit with no gas works gives your lines what it did before.

### For modders

- A pit's Def may have a **gas** work beside its press and power, and a pipe of yours may carry its gas: give it a gasLine.

### Save compatibility

- Safe to update mid-game: pits keep all they hold. Before going back, take up any conveyor, take down the tipping house, and use up or sell coal char.

## [0.16.0] - 2026-12-31 - Draft

This mod's part of the settings made plainer: slice wz-s3 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's card of 31 Dec 2026 ("Split and grey"). No setting is added, removed or given a new default. Needs D'thorga Framework 0.1039.0.

### Changed

- **What towns build is grey while the world has no industry**, and a line above it names the setting of D'thorga Signals and Society's that it needs.

### Save compatibility

- Safe to add to or take out of a save in progress: nothing it keeps has changed, and every setting holds what you chose.

## [0.15.1] - 2026-12-31 - Draft

The settings looked at whole: this mod's part of slice wz-s2 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's cards of 31 Dec 2026. No setting is added, removed or given a new default.

### Fixed

- **Two settings say all they do**: a pit on fire pollutes as well, and with RimPacts towns open no mines, farms or mills.

### Save compatibility

- Safe to update or go back mid-game.

## [0.15.0] - 2026-12-31 - Draft

The setup wizard, looked at whole: this mod's part of slice wz-s1 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's cards of 31 Dec 2026. No setting is added, removed or given a new default.

### Added

- **A first step for a new colony**: where brown coal hides, and what a pit is good for.

### Changed

- **The setup card tells of the pits and of mines, farms and mills**, and opens the guide's page on pits. It spoke of halls alone.
- **Whether bare coal catches fire is asked with fires**, and a gentle play style answers no.

### Fixed

- **The letter about smoke on your land is asked about only with Biotech**, which it needs.

### Save compatibility

- Safe to update or go back mid-game.

### Compatibility and limits

- Needs D'thorga Framework 0.1037.0 or newer.

## [0.14.1] - 2026-12-31 - Draft

Brown coal and briquettes on D'thorga Chemistry's stockyard, slice hm-s5.4 (docs/development/machines-and-chemistry/heavy-lifts.md, HM256). No setting is added, removed or given a new default; Bare coal can burn now covers heaps as well, as its design said, and its words say so.

### Changed

- **With D'thorga Chemistry, brown coal and briquettes can lie in a stockyard.** More than 10 tonnes of brown coal in one warms by itself, and builders turn it.
- **The setting Bare coal can burn covers those heaps too.** Off, coal never warms in one.

### Save compatibility

- Safe to update or go back mid-game.

## [0.14.0] - 2026-12-30 - Draft

Needs D'thorga Signals and Society 0.620.0. Coal left bare in a pit can catch fire: slice hm-s10.5 of docs/development/world/open-cut.md, the last of three pieces the owner approved on 30 Dec 2026. One setting is
added, Bare coal can burn, on at first by the owner's choice. Figures are agent-authored, after the fire at the Hazelwood mine in 2014.

### Added

- **Digging leaves coal faces bare, and bare coal can catch fire.** Weeks of hot, dry weather at the pit add up until it does, and a letter warns you at half way. A power line that falls burning, or a great explosion
  beside the pit, sets it alight at once. Nothing is left to chance.
- **Your people cover bare faces**, by a standing order on the pit: when it is dry, always, or never. The Pit page says how much lies bare.
- **A pit on fire digs nothing for 20 to 60 days**, by how much lay bare. More people there shorten it, and water from a river or a water line halves it.
- **Its smoke lies over the towns downwind.** Their farms yield less, their factions think less of you, and they send no hands until a caravan makes up for it with silver, or with medicine and a doctor.
- **A setting: Bare coal can burn**, under Your own pits. Off, nothing in a pit catches fire.
- **Pits, brown coal and briquettes have pictures of their own**, picked by the owner. A pit's mark on the world map grows with its stages, and changes once something stands beside it.

### For modders

- PhobosPitExtension takes a fire part, for a good that burns, a picture for each stage, and a worksPicture. A world line marked with PhobosPitWater brings water to a pit.

### Save compatibility

- Safe to add mid-game: a pit you have already starts with nothing bare.

## [0.13.0] - 2026-12-30 - Draft

Needs D'thorga Signals and Society 0.619.0. A pit can have a briquette works and a power station beside it: slice hm-s10.3 of docs/development/world/open-cut.md, the second of three pieces the owner approved on
30 Dec 2026. Costs, rates and prices are agent-authored; the heat of the briquettes and the coal they take are from named sources in the record. No setting is added, removed or given a new default.

### Added

- **A briquette works beside your pit**, where the seam's coal will press. Press Build beside the pit once the pit is finished. Once a day it dries and presses what was dug: 2.6 kg of coal for each briquette. A switch
  turns it off.
- **A power station beside your pit**, for any seam: up to 24,000 W for your power lines. It burns 22 kg of coal a day for each 1,000 W taken, never promises more than the store lasts a day for, and has a switch of its own.
- **Coal briquettes**, a new good. A piece weighs a kilogram and burns as three pieces of wood do, in campfires, stoves, wood generators and a generator hall. Outlander towns, bulk caravans and bulk ships trade them.

### Changed

- **The Pit page has a part for what stands beside the pit**, and Load the caravan offers briquettes too.
- **A pit's works and power station smoke**, onto their own ground and downwind, by the setting Halls and places pollute. A pit with neither does not.

### For modders

- PhobosPitExtension takes a press and a power part, each with its own stages, research and smoke. Leave either out for a pit without it.

### Save compatibility

- Safe to add mid-game: a pit you have already gets the new button.

## [0.12.0] - 2026-12-30 - Draft

Dig brown coal in a pit of your own on the world map: slice hm-s10.1 of docs/development/world/open-cut.md, the first of three pieces the owner approved on 30 Dec 2026, with all three
kinds of hands they asked for. Every cost, rate and price is agent-authored; the coal's heat is measured, and the record names the source. No setting is added, removed or given a new default.

### Added

- **Open a pit on the world map.** A caravan that has halted on surveyed ground with coal under it presses Open a pit, sees what the four stages take, and pays for the first. It is built as other far places are, and
  excavators, drill rigs and trucks in the caravan help.
- **Coal lies where the world's seed says**, in low, wet country, and the same world always says the same. A surveyed tile's text says how much there is and whether it presses into briquettes.
- **A camped caravan digs**, with its machines, by the game's own mining speed. Mechanoids that can mine dig too, and so do the people of an outpost next door, for half their time.
- **Your people can live at a pit.** Leave food, settle them, and call them out when you like. Out of food for two days, they pack up and stand beside it as a caravan. If nobody of yours is left anywhere
  else, they set out by themselves and the game goes on.
- **Hired hands dig for silver.** Friendly and neutral towns within 15 tiles send up to four each, twelve at most, for 15 silver a day each.
- **A Pit page on the world map**: what is dug, what waits, who is there and how much coal is left. Set up a radio, or bring a power line, to read it from home.
- **Brown coal**, a new good. A piece weighs a kilogram and burns as a piece of wood does, in campfires, stoves, wood generators and a generator hall. Outlander towns and bulk caravans trade it.
- **A letter warns you about a year before a seam ends**, at the pace you dig it.

### For modders

- A quarry or any other open pit is a world object Def with a PhobosPitExtension and no code; the README says how. PhobosBrownCoal gives its energy, 7 MJ, to anything that burns by energy.

### Save compatibility

- Safe to add mid-game. **Before removing the mod, give your pits up**: people who live in one set out as a caravan then, and would otherwise be left without a place in your colony.

## [0.11.3] - 2026-12-28 - Draft

Needs D'thorga Framework 0.957.0 and D'thorga Signals and Society 0.577.1. This is slice fh-s5.4 and slice fh-s6.1 of docs/development/framework-homes.md, on the owner's direction of 28 Dec 2026: the world code
this mod builds on (goods families, the ground sheet, where an industry may stand) moved from the Framework's core into its world part, the smoke book came here, and this mod is built again. No
setting is added, removed or given a new default.

### Changed

- **Built for D'thorga Framework 0.957.0**, which keeps its world code in a part that loads whenever this mod is active. Nothing changes in play.

### For modders

- SmokeBook, the rule that keeps each tile's smoke, ships in this mod's code file now, under the same name and namespace (Phobos.Framework.Rules). Its tests are in a project of this mod's own.
- A town shop's hallMaking is read as the goods family's Def name.

### Save compatibility

- Safe to update mid-game. Update D'thorga Framework to 0.957.0 and Signals and Society to 0.577.1 at the same time: with an older Framework this version would not load.

## [0.11.2] - 2026-12-28 - Draft

Needs D'thorga Framework 0.952.0 and D'thorga Signals and Society 0.575.0. Slice fh-s5.3 of docs/development/framework-homes.md, on the owner's direction of 28 Dec 2026: the gazette's rule moved from the
Framework's core into Signals and Society, and this mod is built again to find it there. No setting is added, removed or given a new default.

### Changed

- **Built for D'thorga Signals and Society 0.575.0**, which now carries the gazette's arithmetic. Nothing changes in play.

### Save compatibility

- Safe to update mid-game. Update D'thorga Framework and D'thorga Signals and Society at the same time: with older ones, this version's news of halls and places would not load.

## [0.11.1] - 2026-12-28 - Draft

Needs D'thorga Framework 0.950.0 and D'thorga Signals and Society 0.574.0. Slice fh-s3.1 of docs/development/framework-homes.md, on the owner's direction of 28 Dec 2026: the kit towns' choices are built
on moved from the Framework's core into Signals and Society, and this mod is built again to find it there. No setting is added, removed or given a new default.

### Changed

- **Built for D'thorga Signals and Society 0.574.0**, which now keeps the ledger of towns' own works. Nothing changes in play.

### Save compatibility

- Safe to update mid-game. Update D'thorga Framework and D'thorga Signals and Society at the same time: with older ones, this version's halls and places would not load.

## [0.11.0] - 2026-12-28 - Draft

Towns by the water may build shipyards (slice sub-yd-s6; docs/development/strategic-submarine-yard.md, YD25; the owner's card yd-sections-source). Needs D'thorga Framework 0.936.0. What a
shipyard costs, takes and makes is agent-authored. No setting is added, removed or given a new default.

### Added

- **A town by the sea, a lake or a river may build a shipyard.** It takes metal, timber, components and parts, and it sells a dock's gear and the great pieces of a hull. With D'thorga Vehicles.
- **The Industry page says when a hall has a shop of its own** for your caravans.

### For modders

- PhobosHallKindDef has needsWater: only a town by water builds that kind.

### Save compatibility

- Safe to update mid-game. Towns weigh the new kind at their next look, once a quadrum.

## [0.10.0] - 2026-12-27 - Draft

A caravan can buy at a place and strip an abandoned one, and wasters lean to salvage yards: slice wi-s4.9 (docs/development/world-industry-slice-4.md,
piece 9), on the owner's go of 23 Dec 2026 and their cards "See and trade" and that wasters take what lies on their own land (IN32, IN44). It is the last
of the nine pieces of the places' slice; their pictures are still being made. Every text and figure here is agent-authored, held for the owner's review. No setting is
added, removed or given a new default. Needs D'thorga Framework 0.913.0 and D'thorga Signals and Society 0.563.0.

### Added

- **A caravan can buy at a town's mine, farm, mill or salvage yard**, at that town's prices. How much there is goes by what the place gave its town last
  quadrum, and new goods come after 30 days. A mine sells what it digs, a salvage yard steel and components, a farm or a mill a few of its own goods. A place
  buys nothing from you, and people hostile to you do not sell.
- **A caravan can strip an abandoned place, once**, for steel, components and wood. On the day its people left there is about a third of what the place
  cost, and less each day until its year is out.
- **Wasters look for salvage first.** With Biotech, a town whose people live on pollution counts a salvage yard twice as much as others do. It also takes
  over abandoned places on its own land, unless you strip them first.
- **A place's text says what a caravan can do there.**

### Save compatibility

- Safe to update mid-game. A place's goods are saved with it, once a caravan has asked for them. Places and their goods go with this mod if it is removed.

### For modders

- **A place kind's works have a sells list**: what a caravan can buy there, each good with its share. On an abandoned kind it is what stripping gives.
- **PhobosPlaceKindDef has leanGenes and leanTimes**: towns of a faction at least half of whose people carry one of the genes count the kind so many times
  over, and take over abandoned places for it.
- **The rules Def for places has new figures**: stockShare, stockMost, stockKinds, stockDays, stripShare and leftSalvage.

## [0.9.0] - 2026-12-27 - Draft

Halls and places smoke, and the wind carries it (slice wi-s4.8; docs/development/world-industry-slice-4.md, piece 8), on the owner's go of 23 Dec 2026 and
their words: light, downwind, and the soot fades while the metals stay (IN42, IN43, IN45, card wi4-smoke-fades). Every text and other figure here is
agent-authored, held for the owner's review. **Two settings are new: Halls and places pollute (Light), and Smoke warns before reaching your home (On).** Needs
D'thorga Framework 0.912.0 and D'thorga Signals and Society 0.562.0.

### Added

- **Towns' halls, mines, mills and salvage yards smoke.** They pollute their own ground and what lies downwind, a little each quadrum, by how hard they
  worked. Farms do not. A polluted town harvests less, so a factory town can starve itself.
- **Soot fades over years, and metals stay.** A tenth of what metal mines and foundries put out is metals, which lie in the soil until somebody pays to
  clean it.
- **A town may clean its ground** once smoke costs it a tenth of its harvest. It takes a year and 400 silver, and half of the soot and metals go.
- **A letter comes a quadrum before smoke first falls on your home's ground**, and says whose it is and from which side. With Biotech, that side of
  your map is then polluted a little more each quadrum.
- **A letter when a mine, mill or yard is founded within 4 tiles of your home**, for pollution that near can bring noxious haze with Biotech.
- **A town's Industry page says what smoke costs its harvest.**
- **Two settings, under Smoke**: Halls and places pollute (Off, Light, or As the game's machines; Light), and Smoke warns before reaching your home (On).
  The setup wizard asks both.

### Save compatibility

- Safe to update mid-game. How much smoke lies on each tile is saved. Removing this mod leaves the pollution on the world map, as the game's own.

### For modders

- **A PhobosHallKindDef has smoke**, a figure for each size, and metalsShare. A kind that gives none is clean.
- **The rules Def for places has new figures**: cleanUpAt and smokeAsMachines.

## [0.8.0] - 2026-12-27 - Draft

You can survey the ground of the world map (slice wi-s4.7; docs/development/world-industry-slice-4.md, piece 7), on the owner's go of 23 Dec 2026 and their
word "roughly known; a survey gives figures" (IN28). Every text and figure here is agent-authored, held for the owner's review. No setting is added, removed
or given a new default. Needs D'thorga Framework 0.911.0 and D'thorga Signals and Society 0.562.0.

### Added

- **A tile says what is plain to see**: metal country, good farmland, open grazing, plenty of timber, or scrap lying about.
- **Survey the ground**, a button on your caravan: somebody with Mining 6 or more spends a day on the tile. You then know which ores lie there, how long a
  mine would last, and how good the land is for each kind of work. Ground once surveyed stays known.
- **A flight surveys what it passes over**, with somebody aboard who has Mining 6 or more.
- **A close look from a recon satellite surveys its tile** once somebody has read the picture.
- **A place on ground you have surveyed says how good its ground is**, and how long the work there will last.

### Compatibility

- **With Realistic Ore Generation its ore scanner does the surveying.** What it has scanned counts as surveyed, and the button is greyed and says so.

### Save compatibility

- Safe to update mid-game. The surveyed tiles are saved, and a survey under way is saved with its caravan.

### For modders

- **The rules Def for places has new figures**: surveyMining, surveyDays, plainAt, and plain, the words a tile earns for a yield.

## [0.7.0] - 2026-12-27 - Draft

Towns' places run down, close and are abandoned (slice wi-s4.6; docs/development/world-industry-slice-4.md, piece 6), on the owner's go of 23 Dec 2026 and
their word that a mine lasts 5 to 15 years and is warned of a year ahead (IN29). Every text and other figure here is agent-authored, held for the owner's
review. No setting is added, removed or given a new default. Needs D'thorga Framework 0.909.0 and D'thorga Signals and Society 0.561.0.

### Added

- **Mines and salvage yards run out.** A mine lasts 5 to 15 years and a salvage yard 3 to 8, longer on richer ground, and each gives a little less every
  year. The radio log tells you a year before the end, for a town you have heard from.
- **What is left stands for a year.** A place whose people have gone is an abandoned mine, farm, mill or yard on the world map until the weather has it. It
  says when they left and why.
- **A town closes a place that does it no good**: one it had nobody to spare for, or whose goods hardly anybody wanted, for six quadrums running.
- **When a town falls and nobody takes its land**, the people leave its places too.

### Save compatibility

- Safe to update mid-game. Places already open start using up their ground at the next quadrum. Each saves one more value, how long it has been of no use.

## [0.6.0] - 2026-12-27 - Draft

Towns' places give them goods (slice wi-s4.5; docs/development/world-industry-slice-4.md, piece 5), on the owner's go of 23 Dec 2026 and their answer to card
wi4-output: a place moves part of what its town makes, and adds nothing. The kinds have no pictures yet, so a place's mark still draws nothing. Every text
and figure here is agent-authored, held for the owner's review. No setting is added, removed or given a new default. Needs D'thorga Framework 0.907.0 and
D'thorga Signals and Society 0.560.0.

### Added

- **Mines, farms, mills and salvage yards now give their towns goods.** A town with a mine makes some of its own metal, so it is less short of it, has more
  to sell its neighbours, and buys and prices it to match.
- **A place takes from its town's other work, never from what its people need** or what the town has promised to others. A town with little to spare gets
  less from it.
- **You can read what each place gave.** Its text on the world map and its town's page on the Ledger's Industry page give last quadrum's worth, and say when
  the town could spare too little for more. You read it for towns you have heard from.

### Changed

- **A place that does its job keeps its worth.** When the world is full and the weakest place has to close, a place is weighed by how short its town would be
  without it.

### Save compatibility

- Safe to update mid-game. Places already open start giving at the next quadrum. Each saves two more values, what it gave last quadrum and what it could have.

## [0.5.0] - 2026-12-23 - Draft

Towns open places of their own (slice wi-s4.4; docs/development/world-industry-slice-4.md, piece 4), on the owner's go of 23 Dec 2026 and their answers to
cards wi4-land and wi4-land-lost. A place gives its town nothing yet: that comes next. The kinds have no pictures yet, so a place's mark draws nothing.
Every text and figure here is agent-authored, held for the owner's review. No setting is added, removed or given a new default; How busy towns are and
Places on the world map now govern the places towns open as well. Needs D'thorga Framework 0.875.0.

### Added

- **Towns open mines, farms, mills and salvage yards of their own**, on their own land and nowhere else, where the ground holds what they or a neighbour
  are short of. A town pays 600 silver from its own purse, and it is one of its works, as a hall is. Each says why.
- **You can read why a town opens none.** Its page on the Ledger's Industry page says what it would open and what stands in the way: the silver, no good
  ground, its good ground in use, or better places elsewhere in the world.
- **A place goes with its land.** When the land under it changes hands, the town that holds it now takes the place over. Where an enemy holds it, the place
  is shut until the peace. The radio log tells you, for a town you have heard from.
- **A town's page keeps the last place it lost**, and why, for a year.

### Changed

- **No one kind takes more than three in ten of the places**, so the world has mines, mills and yards as well as farms. Past that, a new farm opens only
  in place of a weaker one.

### For modders

- **A kind of place needs a choice before a town opens it**: a PhobosInitiativeDef with the worker OpenPlaceWorker and a PhobosPlaceChoice naming your
  kind; PlaceChoices.xml has four. Its stages are taken from the kind.

### Save compatibility

- Safe to update mid-game. A place saves two more values, why it is shut and whose land it is on, and a town's last lost place is saved for a year.

## [0.4.1] - 2026-12-23 - Draft

A fix to the halls of 0.2.0, found by reading the code while building the next piece of world industry's slice 4. No setting is added, removed or given a
new default.

### Fixed

- **Towns can build halls again.** Since halls came in (0.2.0) no town could start one: each was taken for a town under occupation, and an occupied town
  starts no works. Towns now begin at their next look, once a quadrum, as they were meant to. Only a town that really is occupied waits for the peace.

### Save compatibility

- Safe to update mid-game. Nothing saved changes.

## [0.4.0] - 2026-12-23 - Draft

The place on the world map, with the cap (slice wi-s4.3; docs/development/world-industry-slice-4.md, piece 3), on the owner's go of 23 Dec 2026 and their
answers to cards wi4-cap-full and wi4-near-share. No town opens a place by itself yet: that comes next. The kinds have no pictures yet (they are being
drawn, and the owner picks them), so a place's mark draws nothing; no other picture stands in. Every text and the rule's other figures are agent-authored,
held for the owner's review. One setting is new, under Places: Places on the world map (40). Needs D'thorga Framework 0.868.0.

### Added

- **A setting for how many mines, farms, mills and salvage yards the world may have.** Places on the world map, from 0 to 100 with buttons for 20, 40 and
  80, is 40 to begin with; find it in Options, Mod settings, D'thorga Industry, under Places, and in the setup wizard. Towns do not open places by
  themselves yet, so it changes nothing you see until they do.
- **When that many stand, the weakest makes way.** A new place then opens only if it is clearly better than the weakest, which closes; the radio log says
  so for a town you have heard from. A quarter of the places are kept for towns near your colony.
- **A place has a name of its own**, after its town and what it works, such as Bonna's steel mine. Select it on the world map to read how it does and why
  it was opened; its town's entry on the Ledger's Industry page lists it too.

### For modders

- **Places are kept in the mod's own record, never as saved world objects.** GameComponent_PhobosIndustryPlaces saves them and makes their marks on the
  world map again after a load, so a save holds no world object of this mod's. Its Open is the one call that founds a place: it asks the land, the tile
  and the cap, and answers with the place or the reason.
- **A kind with no texture draws nothing.** A PhobosPlaceKindDef's texture and expandingTexture are its pictures on the world map, near and far.
- **Two dev actions**: "Industry: open a place here" opens one on the selected tile for the town whose land it is, and "Industry: list places" lists
  every place in the log.

### Save compatibility

- Safe to update mid-game. Places are saved from this version on, in the mod's own record.
- Safe to remove: the places go with the mod, and the game says once that it dropped the record.

## [0.3.0] - 2026-12-23 - Draft

The kinds of place a town will open on the world map (slice wi-s4.2; docs/development/world-industry-slice-4.md, piece 2), on the owner's go of 23 Dec
2026. Nothing opens one yet: the place itself comes next. The kinds, their figures and every text are agent-authored, held for the owner's review. Their
pictures are not in: they are being drawn, and the owner picks them. No setting is added, removed or given a new default. Needs D'thorga Framework
0.867.0.

### For modders

- **A PhobosPlaceKindDef adds a kind of place** in XML alone: the goods it works for, the ground it wants, how long that ground lasts, its smoke, its
  stages and what it leaves behind. The mine, farm, mill, salvage yard and abandoned place are in PlaceKinds.xml, which says what each field does.
- **PhobosIndustryPlaceRulesDef** holds the figures every place goes by, for a pack of Defs to tune.
- **A dev action, "Industry: what places would suit the selected tile"**, lists in the log what a tile gives and which kinds it would do for.

### Save compatibility

- Safe to update mid-game: nothing new is saved.

## [0.2.0] - 2026-12-22 - Draft

Pieces 4 to 6 of world industry's slice 3 (slice wi-s3.4, slice wi-s3.5 and slice wi-s3.6; docs/development/world-industry-slice-3.md), on the
owner's go for the slice of 20 Dec 2026 and their answers of 18 Dec 2026. With them slice wi-s3 is whole. The kinds of hall, their
figures and every text are agent-authored, held for the owner's review. Two settings are new, both under Towns act: Towns build halls (on)
and How busy towns are (Ordinary).

### Added

- **Towns build halls of their own.** Other people's towns save up and build a tannery, a foundry, a gunsmith or one of fourteen other
  halls inside their walls, where they have the makings and somebody near wants the goods. The town then offers more of them and wants
  more of what they are made from. A village has room for one hall, a town for two and a city for three.
- **Halls grow, slow down and close.** One that does well for three quadrums is made larger, up to twice. One short of its makings works
  at a part of its strength. One that has too little to work with, or sells hardly anything, for three quadrums is closed.
- **Every reason can be read.** The Ledger's Industry page shows a town's halls, why each opened, what it is at work on and what it would
  build but cannot, with the silver it is short. The world map gives one line for the town you select. The radio log and your colony's
  newspaper tell of halls in towns you have heard from.
- **Your gifts help a town build.** A quarter of a gift's worth goes to its works. When it could not have paid without you, its reason
  names your colony.
- **Two settings**: Towns build halls (on), and How busy towns are (Ordinary: one work in two years at most for each town). The setup
  wizard asks both.

### For modders

- **A PhobosHallKindDef adds a kind of hall** in XML alone: the goods it makes, the least town for it, and what it turns out and costs at each size.

### Save compatibility

- **Safe to add to a running colony, and safe to remove.** Without the mod the halls are gone, the deals that hung on them end as nobody's
  fault, and their towns take that quadrum as usual, so none falls on hard times for it.

## [0.1.1] - 2026-12-22 - Draft

The owner's pick of 22 Dec 2026: the mod's painted scene, made locally. No setting is new or changed.

### Changed

- **D'thorga Industry has its own picture in the mod list**: a brick foundry hall glowing at dusk.

### Save compatibility

- Safe to add to a running save, and safe to remove.

## [0.1.0] - 2026-12-20 - Draft

The mod's first version, slice wi-s3.0: its frame only (docs/development/world-industry-slice-3.md, "Its setup (piece 0)"). The owner
gave the go for world industry's slice 3 on 20 Dec 2026; the mod's name, its description line and its two hard dependencies are the
owner's answers of 17 Dec 2026 (docs/development/world-industry.md). Its README and Workshop page are agent-authored, held for the
owner's review.

### Added

- **A new mod for manufacturing, trade and enterprise across the world, begun.** This first version is its frame: it loads, says so
  in the log, and adds nothing to a colony yet. Towns' own halls come in the versions after it.

### Dependencies

- **Needs D'thorga Framework and D'thorga Signals and Society.**

### Save compatibility

- **Safe to add to a running colony, and safe to remove**: this version saves nothing.

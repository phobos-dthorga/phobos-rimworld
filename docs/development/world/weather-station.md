# The weather station: a forecast with honest odds (3 Dec 2026)

**Status (30 Dec 2026):** the station's first slice is built; listening to the ground is not. **Built:** forecasts, frost
warnings, neighbours' readings and the chart by HF (WX1 to WX4, WX6, WX9, WX10, WX12). **Not built:** the automatic recorder,
balloons (WX5), radar (WX7), WX8's satellite picture, WX11, WX13 to WX17, and the seismographs (GL1 to GL15). **Waits on:** the
owner's go.

**Where it came from:** the agent's suggestion of 3 Dec 2026, as new ground after the radio. The owner: "Do the design records for other new ground you
suggested too!"

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]** read in RimWorld
1.7's code or ours on 3 Dec 2026; **[S]** a source read for this record; **[S, summary]** read only as a search summary; **[C]** general knowledge, unsourced.

**Also in this file, each a record of its own until 30 Dec 2026:**

- [Listening to the ground: seismographs and geophones (5 Dec 2026)](#listening-to-the-ground-seismographs-and-geophones-5-dec-2026)

## Read this first

- **The player reads the sky, and the odds are true.** When the station says 70%, it happens seven times in ten. A wrong forecast is bad luck, never a cheat.
- **Better instruments see further and surer**: a barometer, then a screen and gauges, then balloons, neighbours' readings, radar and satellites.
- **Temperature can be known properly.** The game's daily swings are fixed in advance, so a **frost warning** for the crops is real.
- **The weather itself is left alone.** The game chooses it, by its own odds, for the same reasons; we only let it choose a little early.
- **It gathers three rows already chosen or recorded** into one thing: the weather radar (RD28), the weather satellite (DL15) and the weather chart by HF (DL33).
- **No risk to anyone.** It only tells.

## How the game does weather

Read in the code on 3 Dec 2026 [code].

| What | How it works | What it means for us |
| --- | --- | --- |
| **The next weather** | Chosen only as the last one ends (`WeatherDecider.StartNextWeather`), at random by the biome's odds, the tile's rainfall, the temperature, running conditions and the place's features | There is no future weather to read. One must be **chosen early and held** |
| **How long it lasts** | Rolled as it starts, and saved. Cut to a quarter while a big fire burns or the temperature leaves that weather's range | Most of the time, when this weather ends is already known |
| **Rain on a fire** | While a large fire threatens, rain is fifteen times likelier | A held weather must **give way** then, or we would take away the game's mercy |
| **Temperature** | Season, plus time of day, plus a smooth random swing of some degrees **worked out from the tile and the time, not rolled** (`TileTemperaturesComp`) | It can be read for any future hour. Only a cold snap or a heat wave is not in it |
| **What kills a crop** | Each plant loses its leaves at 10 to 18 °C below its lowest growing temperature, a figure of its own (`Plant.LeaflessTemperatureThresh`) | "Your rice is safe tonight, your corn on the north side is not" can be said truthfully |
| **Other mods** | No active mod patches either class | Nobody to collide with. Atmosphere Overhaul (installed, switched off in the owner's game) keeps its own future weather: with it on, ours would read that |

**Ours already there:** the wind's direction (Combat Extended's where active), rain that soaks the ground, calls on the radio when a bad condition begins and
neighbours who warn of cold snaps, heat waves and flares hours ahead ([life on the air](../archive/radio-life-on-the-air.md)), the radar, satellites, and towns that ask for
**a weather log** as their share of joint research. That log is kept today with no weather station anywhere: this is the missing building.

## The four questions, for the whole

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Bring the harvest in before the storm, spread fertiliser before gentle rain and not before a downpour, cover a crop before a frost, fly between fronts, send a convoy on a dry road |
| **What it stops them doing** | Nothing |
| **How it changes the way they play** | Work is planned a day or two ahead. A quiet morning before a storm has a shape |
| **Who else notices** | Farmers, pilots, drivers and radio operators; neighbours who trade readings; people who remember the forecaster being wrong |

## Honest odds (WX1)

The heart of it, one game-free rule.

1. **The truth is chosen early.** The game's own method picks the next few weathers, enough to cover the furthest any station can see (about three days [A]), each with
   its length. They are held, then started in turn.
2. **The station reads them through fog.** It has a **skill** from 0 to 1 for each distance ahead. With that chance it sees the truth; otherwise it sees a weather drawn
   from the place's ordinary odds.
3. **The odds it states are worked out from its own skill**: the weather it saw gets `skill + (1 - skill) x its ordinary odds`, and every other gets `(1 - skill) x its own`.

**Why that is honest:** those are exactly the chances that each is the truth, given what the station saw. A test can play ten thousand forecasts and check that 70%
means 70%. A station that knows nothing just states the climate, which is also true.

**Real forecasts fade in the same way.** The US National Environmental Satellite, Data, and Information Service puts a five-day forecast at about 90%, a seven-day one at about 80%, and ten days or more at
about half [S]. Ours keeps the shape and squeezes the days: a RimWorld year is 60 of them [A].

| Station | The next change | A day ahead | Two days | Three days |
| --- | --- | --- | --- | --- |
| Nothing but a good eye (the weather-wise colonist) | 25% | Climate only | — | — |
| Barometer | 55% | 20% | — | — |
| The full station, read daily | 75% | 50% | 25% | — |
| And balloons | 85% | 70% | 50% | 25% |
| And neighbours' readings from upwind | 90% | 80% | 60% | 40% |
| And a satellite's picture | 95% | 90% | 75% | 55% |

Every figure is the station's **skill**, authored [A], never the odds shown.

**Giving way.** If a fire, a forced weather, a new condition or a sudden cold makes a held weather impossible, it is dropped and the game chooses afresh. **The forecast was
wrong, and says so afterwards**: "a change nobody saw coming".

**As built (5 Dec 2026): the odds are counted, not worked out from a formula.** The formula above was tested before anything was built on it, and it was not honest: the length of a held weather
gives it away, as only fair weather lasts a whole day, so days it called 6% never came. Step 3 is now what a weather service does with its [ensemble](#sources):

- The station sees the true weathers **up to some point**, and from there others that might as well have been. Its **skill** for a distance is the chance that it has not yet lost the thread
  so far ahead. Where it loses it is rolled once for each change of the weather, and moves further off as time brings the true ones nearer.
- **Two hundred plays**: each follows what the station sees until it loses the thread, and goes on from there by the place's own odds. The share with rain is the chance of rain.
- **Tested over thousands of forecasts**, mild and wintry, for a barometer, a full station and a poor one: what was said and what came agree within a few points in every band. The mix of
  weathers over 12,000 days is the same held early as chosen one by one. A better station is wrong less often.

**Giving way, as built:** what is held is dropped by whether the **choice** has changed (the place's odds by more than 5%, or which weathers the temperature allows), never by which weather is
held, so letting go favours none. A change of the odds lets go of all of it; a change of the temperature only of the first weather it touches and those after it.

**Found by a second reading of the code before anything shipped, and mended (5 Dec 2026):**

- **The game keeps rain out of droughts, out of the half day after a flashstorm, and storms out of a colony's first eight days.** Held weathers now keep to all three, also in what is foretold
  for after them.
- **A frost or a thaw ends a weather at a threshold**, and just below freezing it is too cold for rain and still too warm for snow. The end is now found to the tick: by the hour, about four in
  ten of such changes would have been called a surprise (a simulation outside the game), and the test now allows one in a hundred.
- **What was held outlives the instruments** until it has run out, so nobody can roll the weather again by taking a barometer down.
- **A forced weather** (a weather controller, an unnatural fog) has no forecast, and the station says why.

## The instruments

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost |
| --- | --- | --- | --- | --- |
| WX2 | **Barometer** | A small wall piece, indoors, with no power. It knows only "fair, changing, stormy": the next change and how soon | **Lets** even a tribe feel a storm coming. **Noticed by** whoever walks past it and taps the glass | XML and the rule |
| WX3 | **The instrument screen** | The white louvred box on legs, with a rain gauge and a wind vane beside it: temperature, damp, rain and wind. Must stand in the open, away from walls and hot machines, or it reads wrong and the station says so | **Lets** frost and wind be foretold. **Changes**: a patch of lawn is kept clear | One building, its place checked as it is built |
| WX4 | **The nine o'clock reading** | Somebody walks out each morning and writes it down: a few minutes, a little Intellectual learning, a calm task some people love. Missed days blunt the skill | **Lets** a gentle habit into the day. **Noticed by** the reader, the log, children doing lessons | One job a day. **An automatic recorder** is an upgrade |
| WX5 | **Balloons** | A shed, gas and a small instrument. It climbs, sends as it goes, bursts and comes down somewhere downwind. Real ones rise about 1,000 feet a minute to about 100,000 feet, are released twice a day, cost about 200 dollars each, and a label asks the finder to send it back [S] | **Lets** the station see days ahead. **Changes** what hydrogen is for: the [chemistry works](../machines-and-chemistry/chemistry.md) make it; traders sell helium. **Noticed by** anyone outdoors, who looks up; a neighbour who finds it and calls | A thing that rises and leaves; a small find later, on the map or by a town's letter |
| WX6 | **Neighbours' readings** | A station in radio reach that has weather of its own shares it. **The one upwind counts most**: weather comes from there | **Lets** friendship be worth a day's warning. **Changes** which towns to befriend. **Noticed by** towns, the radio log | Once a day, over links already worked out |
| WX7 | **Weather radar** (RD28 of [radar and air defence](../signals-and-defence/radar-and-air-defence.md)) | Sees rain already falling, coming: exact for a few hours, no use beyond | **Lets** a pilot wait twenty minutes instead of a day | As that record says, with this rule beneath it |
| WX8 | **The satellite's picture** (DL15) **and the chart by HF** (DL33 of [data over the radio](../archive/radio-data-links.md)) | More of the picture caught on a pass, more skill; the chart needs only a receiver | As that record says | The same rule beneath: three sources, one forecast |

## What the player sees

- **A card at the top of the screen** (WX9): three days as small pictures with their odds, and the low tonight with a frost mark. Small, dark, and off if the player likes.
- **The station's page** (WX10): the hours ahead as bands of likelihood, the temperature to come as a line with a shaded width, last week's forecasts against what came, and **how often
  this station has been right**. Trust is earned in sight.
- **The almanac** (WX11): every reading kept by month: the hottest day, the first frost, the wettest quadrum. A colony's own climate, in its own records, worth a book on the shelf or
  a trade with a town.

## What uses it

| # | Row | What it does | Four questions, short |
| --- | --- | --- | --- |
| WX12 | **Frost warning** | "Frost before dawn, -11 °C: 240 corn plants will lose their leaves, the rice will not." Told the evening before | **Lets** the crop be cut early, or heaters be lit. **Changes** autumn. **Noticed by** farmers. The Bureau of Meteorology says ground is near freezing when a screen reads about 2 °C [S, summary]; the game's own crop figures decide ours |
| WX13 | **Harvest before the storm** | A paddock nearly ripe with a storm due offers: start the combine now, for the yield it has | **Lets** the player choose a smaller certain harvest. **Noticed by** the [field run](../systems/farming.md) |
| WX14 | **Good spreading weather** | Fertiliser before gentle rain soaks in; before a torrent it washes away, into the ground of the [chemistry record](../machines-and-chemistry/chemistry.md#what-is-in-the-ground-ch19-to-ch23) | **Changes** when to spread. **Noticed by** the well, later |
| WX15 | **Flying and driving** | The helipad, the depot and the caravan window say the outlook: ice, fog, a bog on the way | **Lets** a trip wait a day. **Noticed by** [rough landings and grip](../archive/vehicle-world-map-design.md), as today |
| WX16 | **The morning on the radio** | Whoever listens gives the outlook after the band report, which is [there already](../archive/radio-everyday-and-radar.md) | **Noticed by** everyone in reach, towns too. Good forecasts earn a little goodwill |
| WX17 | **The forecaster's name** | Right often: people say so. Wrong before a wedding or a harvest: they say that too, for years | **Lets** a colonist have a reputation no one chose. **Noticed by** the social log. A tiny mood either way [A] |

**What stays the storyteller's:** raids, flashstorms, eclipses and flares are not weather and are not foretold here, beyond what the radio's neighbours do today.

## Risk and settings

**None of it can lose the player anything** (grade: none, the agent's, for the owner to confirm). Three switches of taste: the weather card (on), frost warnings (on), remarks on the
forecaster (on). **Holding the next weathers has no switch**: without an instrument nobody sees them, and the weather comes by the game's own odds either way.

**One honest difference:** a held weather was chosen up to three days before it starts, so its odds were those of three days before. It is checked again as it starts, and chosen afresh if it no
longer fits. Over a season the mix should come out the same; a test is to compare the two over a thousand simulated years.

## Where it lives

**A small mod of its own, D'thorga Weather** [O, by card, 3 Dec 2026], needing only D'thorga Framework, with the rule and the held weathers in the Framework.

- **Not in Farming**, which needs Vehicle Framework: a player with no vehicles wants a forecast too.
- **Not in the Radio**: a barometer needs no radio. The radio, Farming, Vehicles and Chemistry each add their part when present.
- **Against it:** the rule of 7 Nov 2026, "fewer, broader mods". The owner's card said so, and they chose the small mod. The other way was to put the instruments in **D'thorga Framework** itself, which is a library first. A [card](#cards-for-the-owner).

**What a next game would need:** the forecast rule is game-free (a list of outcomes, their odds, a skill). A game brings its own weather and its own instruments.

## Cost to run

Stated first; nothing is measured.

| Work | How often |
| --- | --- |
| Choosing a held weather | When one is used up: once or twice a game day a map |
| The station's skill and its forecast | Once a game hour a station, kept until the next |
| Temperature ahead | A few dozen sums, with the hourly forecast |
| Frost against the crops | Once an evening, by crop and not by plant: each plant's own figure is counted only when a warning is due |
| The card on the screen | Drawn from the kept forecast |

**Saved:** the held weathers, the almanac's monthly figures, and forecasts not yet judged. **Removal:** the game goes back to choosing as each weather ends.

## As built: slice 1 (Framework 0.451.0)

Agent choices, for the owner to revise.

| What | As built | Why |
| --- | --- | --- |
| **Where the code is** | All of it in D'thorga Framework (`Rules/ForecastRule`, `Forecasts/`). The small mod is Defs and pictures, as D'thorga Chemistry is | Another mod's instrument works the same, and farming, driving and radio can read the forecast later |
| **The barometer** | On a small wooden stand, anywhere, not on a wall | One picture instead of a view for each wall. 15 wood, 10 steel, no research |
| **The weather screen** | One cell, under the open sky; 60 wood, 20 steel, after Complex furniture. It reads by how open the ground is within four cells; something hot within six takes a third away and reads 2 °C too warm | Half the cells shut in is worth nothing, nearly all open is full |
| **The reading** | Research work, 8 to 12, ten seconds, a little Intellectual learning. Three mornings make a full record; a missed one costs one | A station that is left alone falls back to its barometer in three days |
| **The chance on a day** | Of rain, snow or thunder **at some time** in it | What a weather service means by it |
| **The frost warning** | At six in the evening, for three plants or more. By each kind's own lowest temperature and the game's spread of 8 °C | Told by kind with about how many, as the design asks. Only plants that die of it count: healroot and trees come back |
| **The weather card** | Four choices of place, one of them off | The owner's screen has its own layout |

**Not in it:** the automatic recorder (an upgrade, which must show in the picture), and the weather-wise colonist's good eye. Both wait for a later slice.

**Pictures:** the screen and the barometer, run on the owner's word on 5 Dec 2026 (two tries each, US$0.20 in all). They picked the **second screen** and the **first barometer**. The forecast's nine small
pictures are drawn by script, and so is the mod's preview, from the two picks.

## An order of slices (agent's default)

| Slice | Rows | Why |
| --- | --- | --- |
| **1. Look up** | WX1, WX2, WX3, WX4, WX9, WX10, WX12 | Barometer, screen, the odds and the frost warning: worth having alone |
| **2. The farm and the road** | WX13, WX14, WX15, WX16 | It starts to change plans |
| **3. Further** | WX5, WX6, WX11, WX17 | Balloons, neighbours, the almanac, the forecaster |
| **4. Radar and satellites** | WX7, WX8 | Three sources waiting in other records join one forecast |

**Pictures:** the barometer, the screen, the balloon shed and a balloon in flight: all in the world, so bought, one card each ([paid rules](../art-and-sound/paid-image-generation-rules.md)).

## Cards for the owner

Answered by card on 3 Dec 2026. The agent's lean is first in each row.

| # | Question | Options | Answer |
| --- | --- | --- | --- |
| 1 | Where does it live? | **A small mod, D'thorga Weather** · In D'thorga Framework · In D'thorga Farming | **A small mod, D'thorga Weather** (the lean) |
| 2 | Should a station ever be wrong? | **Yes, by honest odds** · Only vague, never wrong (it says less when unsure) · A setting for each | **Yes, by honest odds** (the lean) |

## Limits and unknowns

- **The game has no fronts.** Weather does not travel between tiles, so "from upwind" is a story we tell with the odds: two maps of the player's a tile apart would still have
  unrelated weather. Tying a neighbour's true weather to ours is a bigger design, not proposed here.
- **Falling pressure before bad weather** is general knowledge [C]: no page was read for it.
- **How far a balloon drifts** was not in the leaflet read.
- **Places with odd weather** (orbit, underground, Anomaly's skies) have no forecast: the station says it cannot.

## Sources

- **National Environmental Satellite, Data, and Information Service** (NOAA; text by NASA's Space Place team), ["How reliable are weather forecasts?"](https://www.nesdis.noaa.gov/about/k-12-education/weather-forecasting/how-reliable-are-weather-forecasts), 26 Aug 2025.
- **National Weather Service, Key West**, ["Weather balloons"](https://www.weather.gov/media/key/Weather-Balloons.pdf) leaflet: heights, rate, cost, the label.
- **National Weather Service, Atlanta**, ["What is the meaning of PoP?"](https://www.weather.gov/ffc/pop): what a chance of rain is a chance of (at least 0.01 inch at the point asked about).
- **Met Office**, ["What is an ensemble forecast?"](https://www.metoffice.gov.uk/research/weather/ensemble-forecasting/what-is-an-ensemble-forecast): many runs from slightly different starts, each equally likely; where real odds come from.
- **Bureau of Meteorology**, ["About frost"](https://www.bom.gov.au/climate/map/frost/what-is-frost.shtml) [S, summary: the page refuses automated reading].
- **RimWorld 1.7's code** (Ludeon Studios), summarised in our own words: `WeatherDecider`, `TileTemperaturesComp`, `Plant`.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X24, the farm office: the forecast and frost warning at a desk by the fields.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): WX5's balloon label, posted back by whoever finds it, is the same shape as the drift bottle (RW42): built as a long affair, never a mechanism of its own.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (7 Dec 2026):** slice 1 is built in D'thorga Framework 0.451.0, with its rule tested outside the game; its small mod, D'thorga Weather 0.1.0, is whole (rows 1641 to 1645
of [the test pass](../in-game-test-pass.md)). **WX6, neighbours' readings, and WX8's chart by HF are built by the radio** as MA33 of [mail that answers back](../archive/radio-mail-answers.md#step-3-as-built-radar-and-weather-by-mail)
(Radio 0.306.0, Framework 0.528.0), with a frost passed on downwind. The rest of slices 2 to 4 is not built. The owner, 5 Dec 2026: "do the weather as well, all step-wise if necessary ^ ^".

## Listening to the ground: seismographs and geophones (5 Dec 2026)

**Status (5 Dec 2026):** design only, nothing built. The owner has answered its three questions, below. The weather station's first slice, which this was to follow, is built.

**Where it came from:** the agent's suggestion of brand new ground, after the huge telescopes. The owner: "write the ground-listening design for now and do the weather as
well, all step-wise if necessary ^ ^".

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]** read in RimWorld 1.7's code, the
mods' Defs or ours on 5 Dec 2026; **[S]** a source read for this record; **[S, summary]** read only as a search summary; **[C]** general knowledge, unsourced.

### What the owner chose

On Companion's Decisions page, 5 Dec 2026. The agent's lean is marked.

| Question | Offered | Chosen [O] |
| --- | --- | --- |
| **Where do the instruments live?** | A small mod, D'thorga Underground (the lean); in D'thorga Weather; in D'thorga Radio Framework | **In D'thorga Weather.** "I feel it's still a part of forecasting in general plus a lot of these sciences are quite related in real life. If necessary later on, we can make certain settings available for players who wish to tune things more precisely." |
| **How long are insects heard digging?** | 6 to 24 hours; 2 to 6 hours; a setting, starting at 6 to 24 (the lean) | **A setting, starting at 6 to 24** |
| **When is the first slice built?** | After the weather station's first slice (the lean); later; not at all | **After the weather station's first slice** |

### Read this first

- **The telescopes' idea, pointed down.** An instrument that feels the ground tells of things nobody can see yet: digging below, feet in the dark, a bomb on the far side of the world.
- **Insects can be heard digging hours before they break through**, and the place they will come up grows clearer as they come nearer.
- **One instrument says how far. Three say where.** The player places them, and where they stand matters.
- **A busy base is a noisy base.** Quiet ground hears farther, so there is a reason to switch things off, and to put an instrument well away from the workshops.
- **Everything is seen, never only heard:** pens on a turning drum, a lamp that blinks, rings on the map. Nobody needs sound to play it.
- **It adds no danger unless the player asks for it.** The shakes, the bugs and the bombs are already in the game.

### How the game does it now

| What | How it works [code] | What it means for us |
| --- | --- | --- |
| **An infestation** | The storyteller fires it, a place under thick roof is picked by score, and a letter comes as the tunnel opens. The insects are out **26 to 30 seconds** later at normal speed (1,560 to 1,800 ticks) | There is no digging to hear today. The event must be **held before it fires**, with its place picked early |
| **Where it comes up** | `InfestationUtility.SpawnTunnels` takes a place given to it (`overrideLoc`) and the insects' points | The place we heard can be the place they come, by the game's own method |
| **Insects at a deep drill** | One tunnel of 200 to 1,000 points beside a drill picked at random | The same holding works, and the place is known at once: the drill |
| **Insects from waste packs and from jelly rites** | Incidents of their own in Biotech and Ideology | A rite calls them on purpose, so it is left alone. Waste packs: to be read before building |
| **A pit gate** (Anomaly) | Opens by itself after a wait given in its Def | Heard as something that is not insects. The station says only that it does not know the shape |
| **A meteorite** | One falls, and the ground shows nothing | The huge telescopes' radar already holds meteorites and sees them coming |
| **Lava, volcanic winter, ash, tremors by drilling** | Odyssey's and the base game's; the tremors are Rimefeller's, for too much oil drilling | Each can have a shape on the drum. Tremors can be seen building |
| **Missiles that go off on the world map** | InterRim Ballistic Missile's. Ours already tells other mods of a large blast on a map (`LargeBlasts`) | Which of its methods knows of a far detonation is to be read before building |

**Ours already there:** meteorites and ships held by a telescope's radar until their warning has run (`SkyRocks`, `OrbitShips`), raids held by radar (`RadarWarning`), the survey
truck's geophone array, machines that make radio noise by how they are built, and stations that share findings over radio links.

**Nobody else does it:** no active mod of the owner's says "seismo" or "geophone". The Workshop was not searched through.

### The real science, short

- **Two kinds of wave leave the same shake.** The first is quicker, the second slower and larger, so **the gap between them says how far away it was**
  (Michigan Technological University [S]; its worked example is 24 seconds apart, 215 km away). A rule of thumb is 8 km for every second of gap ([a USGS slide set][usgs-slides] [S, summary]).
- **One station gives a circle, three give a place:** "the point where the three circles intersect is the epicenter" (the same page [S]).
- **Each whole step of magnitude is ten times the movement** on the drum, and about 32 times the energy (USGS [S]).
- **A bomb does not look like an earthquake.** A blast pushes outwards all round, so its first wave is large beside its second. An earthquake tears along a surface and shakes sideways
  (National Academies [S, summary]). It is not certain every time, and **shaking alone cannot tell a nuclear blast from an ordinary one of the same size**: that takes radioactive dust (Bowers and Selby [S, summary]).
- **The sea never stops drumming.** Ocean waves shake the ground everywhere, in slow beats of about 4 to 30 seconds, and winter storms make it stronger (Wikipedia, "Microseism" [S]). A seismograph feels a storm far out at sea.
- **In the First World War, miners on both sides listened for each other.** The geophone was the best way to find enemy workings (NZHistory [S, summary]). The 1st Australian Tunnelling
  Company held the mines under Hill 60 from November 1916 until they were fired on 7 June 1917 (Wikipedia and the Australian War Memorial [S, summary]). Miners kept still and silent to hear,
  because the scrape of a shovel gave a party away (Sydney Jewish Museum [S, summary]). **How far off they could hear was not found in a source**, so every distance below is authored.

### The four questions, for the whole

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Be ready where insects will come up, know of feet outside the walls at night, learn what went off beyond the horizon, find ore with a hammer and a string of geophones |
| **What it stops them doing** | Nothing. A base with every machine running simply hears less |
| **How it changes the way they play** | Mountain bases get hours instead of half a minute. Instruments go out to quiet corners, and have to be reached and kept |
| **Who or what outside notices** | Neighbours who trade readings, towns that want to know what that shake was, and an enemy whose missile test was not as secret as they hoped |

### The instruments

| # | What | How it works | The four questions, in short |
| --- | --- | --- | --- |
| GL1 | **Geophone string** | Five spikes and a wire, put down in soil or on rock like a conduit's end. Cheap, needs no power, and must be joined to a recorder by wire or stand within a few cells of one. Hears near things: digging, feet, engines | **Lets** a wall of rock be listened to. **Stops** nothing. **Changes** where one walks and builds: traffic beside it blinds it. **Noticed** by raiders, who may break what they find |
| GL2 | **Recorder** | A bench with a turning drum and pens, one pen for each string. A little power. Somebody reads it, or a lamp blinks when a pen jumps | **Lets** the strings speak. **Stops** nothing. **Changes** who looks at what each morning. **Noticed** by whoever passes: people stop to watch it |
| GL3 | **Seismograph pier** | A heavy block set on rock in a small closed room or a cave, with a slow pendulum. Feels the whole world, and nothing near. Wants to stand away from machines | **Lets** far shakes be felt and measured. **Stops** nothing. **Changes** what a deep, quiet cave is good for. **Noticed** by astronomers and towns, who ask for its readings |
| GL4 | **Satellite station** | The same block at another home, a camp or a harbour, its readings sent by radio links | **Lets** a place be found and not only a distance. **Stops** nothing. **Changes** why one holds a second site. **Noticed** by the faction whose land it stands on |

### What it finds

| # | What | How it works | The four questions, in short |
| --- | --- | --- | --- |
| GL5 | **Digging below** | While a string listens, an infestation the storyteller sends is **held**. Its place is picked at once by the game's own method. The insects then dig for 6 to 24 hours at first, or as the setting says [O], by their number and how deep they start. Nearer is louder, and the strings hear it once it is louder than the base's own noise | **Lets** the player wall off, arm or empty the place, or wake everybody. **Stops** nothing. **Changes** an ambush into a siege. **Noticed** by the insects: see GL8 |
| GL6 | **Where it is** | One string: a circle, "within 40 cells". Two: two places. Three or more: one ring that tightens as they come nearer, from about 15 cells across to 4 [A]. The ring is honest: the true place is inside it nine times in ten, and a test must show that | **Lets** the guns go in the right hall. **Stops** nothing. **Changes** where strings are laid: spread out, not in a row. **Noticed** by nobody |
| GL7 | **Holding still** | A button on the recorder: for ten minutes, nobody walks near the strings and the heavy machines stand idle. Hearing is at its best | **Lets** one last look be had. **Stops** work nearby while it runs. **Changes** a noisy evening to a silent one. **Noticed** by the whole base, some of whom find it frightening |
| GL8 | **Meeting them underground** | A bore hole and a charge, as the tunnellers did. Well placed, it kills a share of the insects before they come up. Badly placed, it does nothing, or brings the roof down on one's own people | **Lets** a fight be thinned. **Stops** nothing. **Changes** what the ring is worth. **Noticed** by the insects: those left come up early, and angry. **High risk: its own setting, off at first** |
| GL9 | **Feet in the dark** | A string near the walls tells walking people, a herd and a heavy vehicle apart by their beat, and says how many, roughly. A vehicle is heard farthest | **Lets** a night watch be a wire. **Stops** nothing. **Changes** what is worth burying outside the gate. **Noticed** by our own patrols, which set it off too |
| GL10 | **The far shake** | The pier feels big things anywhere: a large missile, a huge rock, a mountain waking. It writes how big and how far. With two more stations it writes where, and the place is marked on the world map | **Lets** the colony know what nobody told it. **Stops** nothing. **Changes** an empty planet into one where things happen. **Noticed** by factions: naming a secret test aloud is a choice with a price and a reward |
| GL11 | **Bomb or earthquake?** | The page shows the trace, with its first and second wave marked, and says how sure it is: "a blast, four chances in five". Never "nuclear" by shaking alone. The analyser or a dosimeter settles that | **Lets** an Intellectual colonist be right about something that matters. **Stops** nothing. **Changes** what a radio call to an ally can say. **Noticed** as GL10 |
| GL12 | **The sea's drumming** | The slow beat of far storms on the pier's trace, stronger as one grows. By the coast it adds a little to the weather station's sight of the days ahead | **Lets** the two stations help each other. **Stops** nothing. **Changes** little: it is a lovely thing to know. **Noticed** by sailors, who ask before a voyage |
| GL13 | **Ore by hammer** | Lay the strings, strike a plate or fire a small charge, and read the echoes: whether something heavy lies under this patch, and how deep. Needs no ground-penetrating scanner, but a patch at a time, and by hand | **Lets** a poor colony find deep ore. **Stops** nothing. **Changes** who goes out with a sledge. **Noticed** by the insects below, a little |
| GL14 | **Shaking by drilling** | Where another mod makes the ground tremble for too much drilling, the pier sees small shakes first and says that they are growing | **Lets** the pumps be eased in time. **Stops** nothing. **Changes** how hard an oil field is worked. **Noticed** by nobody |
| GL15 | **Earthquakes of our own** | A rare quake: lamps swing, people stumble, shelves spill. At the harsh setting, weak walls crack and unsupported roof falls. The pier feels small shakes first, some of the time | **Lets** the planet itself be a character. **Stops** nothing. **Changes** how wide a hall one dares to dig. **Noticed** by every town near, who may need help. **High risk: its own setting, off at first** |

**Linked from [bombs from the ramp](../aircraft/ramp-bombs.md)** (29 Dec 2026, design only): a very large bomb is a real blast for GL11 to tell from an earthquake (RB33).

### What the player sees

- **The drum.** Dark paper on a slowly turning cylinder, with a pale line for each pen. A quiet night is a faint tremble. Digging is a comb of short strokes that grows. Steps are beats. A far blast is one tall spike and a long tail.
- **The page: the whole day at a glance.** Twenty-four lines, one for each hour, as real stations draw it [C]. Pointing at a mark says what it was taken for and how surely.
- **On the map:** a dim amber ring where digging is heard, drawn only while it is heard, with the hours left as a range ("7 to 11 hours"). Strings that hear it pulse.
- **On the world map:** circles from each station, meeting at the place. They draw themselves one after another, so the player sees why three are needed.
- **By eye first:** a lamp on the recorder, a small card at the top of the screen, the ring. A sound is an extra, never the only sign.
- **In words,** for example: "Digging, north-west of the granary. Most likely insects. Seven to eleven hours."

### The heart of it: one rule

One game-free rule for everything heard near, so it can be tested without the game:

```mermaid
flowchart LR
    Dig["Digging, feet, engines:<br/>how strong at the source"] --> Fall["Weaker with distance,<br/>and by what lies between"]
    Fall --> Ear{"Louder than the<br/>ground's own noise here?"}
    Base["Machines, footsteps,<br/>wind, rain, the sea"] --> Ear
    Ear -->|"by three strings or more"| Ring["A ring, tighter<br/>the clearer it is"]
    Ear -->|"by one or two"| Circle["A circle, or two places"]
    Ear -->|no| Quiet["Nothing but a tremble"]
```

- **Strength falls with distance**, faster in soil than in solid rock [A]. Rock carries it, and an empty hall between stops it.
- **The noise at a string** is what moves near it, the weather and the base. It is worked out when something near changes, and at most once an hour otherwise.
- **The ring's size** follows from how far above the noise each string is and how widely the strings are spread.

### Risk and settings

| Setting | Grade | At first |
| --- | --- | --- |
| **Insects are heard digging** (GL5, GL6): held for some hours while a string listens. With no string, they come as the game sends them | None: it only helps | On |
| **How long insects are heard digging** (GL5): a few preset lengths, such as 2 to 6 hours [A] and 6 to 24 hours [O] | None: it only helps | 6 to 24 hours [O] |
| **Far shakes are told of** (GL10, GL11) | None | On |
| **Charges underground** (GL8) | **High**: a roof can fall on one's own people, and the insects left come early | Off |
| **Earthquakes** (GL15): none, mild or harsh | **High** at harsh: walls and roofs | None |

**Removed from a save:** an infestation being held comes up at its time or is lost with the mod, and the instruments go. Nothing else is touched [A]. To be shown in a test save.

### Where it lives

- **The rule, the rings and the holding** go into D'thorga Framework, beside the other held events. A far shake told by a radar, a telescope or a missile then has one place to go.
- **The instruments** go into **D'thorga Weather** [O], beside the barometer and the weather screen. It still needs only D'thorga Framework. Its About, README and Workshop draft then say that it listens to the ground too.
- **Finer settings** for players who want to tune it come later, if they prove to be wanted [O].
- **Ties, all optional:** D'thorga Radio Framework for the sites that send by radio and for talking about it; D'thorga Vehicles for the survey truck's geophones as a string on wheels.

### Cost to run

- **Holding:** one look each time the storyteller fires an incident, as the radar does today. Any storyteller's: only what it sends is read, never which one it is.
- **Listening:** once an hour for each string, and once every few seconds only while something digs or walks near. Never each tick, and never over every pawn: feet are looked for near a string, among those not of the colony.
- **The drum** is drawn only when seen, from a few hundred numbers kept for the day. Its faint tremble is drawn from the clock and not stored.

### An order of slices (agent's default)

| Slice | Rows | What the player has |
| --- | --- | --- |
| **1. Digging below** | GL1, GL2, GL5, GL6, GL7 | Insects heard hours before, a ring that tightens, a drum to watch |
| **2. The far shake** | GL3, GL4, GL10, GL11, GL12 | Bombs and rocks anywhere, three circles on the world map, the sea |
| **3. Feet and ore** | GL9, GL13, GL14 | A wire for a night watch, and a poor colony's way to deep ore |
| **4. The harsh half** | GL8, GL15 | Charges underground and earthquakes, both off until asked for |

**Pictures, bought one card each** ([paid rules](../art-and-sound/paid-image-generation-rules.md)): the string, the recorder, the pier. The drum, the pens and the rings are drawn by code.

### Limits and unknowns

- **The game has no underground.** Insects do not dig from anywhere: the digging, its depth and its hours are ours, told truthfully against a place picked early.
- **The place may be spoiled while they dig:** a floor laid, a wall built, the roof gone. Then the game picks afresh near it, and the station says that they turned aside. To be worked out with slice 1.
- **Other mods that fire infestations their own way** are not held, unless the storyteller fires them. Vanilla Gravship Expanded's in space, and Deep And Deeper's caves, are left alone: no soil, no strings.
- **Every distance and hour here is authored.** None is from a source.
- **Far detonations by InterRim Ballistic Missile** need its code read before GL10 is promised for them.

### Sources

- **Michigan Technological University**, ["How Can I Locate the Earthquake Epicenter?"](https://www.mtu.edu/geo/community/seismology/learn/earthquake-epicenter/) [S].
- **U.S. Geological Survey**, ["Earthquake Magnitude, Energy Release, and Shaking Intensity"](https://www.usgs.gov/programs/earthquake-hazards/earthquake-magnitude-energy-release-and-shaking-intensity) [S].
- **U.S. Geological Survey slides**, held by NOAA: [locating earthquakes][usgs-slides] [S, summary].
- **National Academies**, ["Research Required to Support Comprehensive Nuclear Test Ban Treaty Monitoring"](https://www.nationalacademies.org/read/5875/chapter/12) (1997) [S, summary].
- **D. Bowers and N. D. Selby**, "Forensic Seismology and the Comprehensive Nuclear-Test-Ban Treaty" (Annual Review of Earth and Planetary Sciences, 2009) [S, summary].
- **Wikipedia**, ["Microseism"](https://en.wikipedia.org/wiki/Microseism) [S] and ["1st Australian Tunnelling Company"](https://en.wikipedia.org/wiki/1st_Australian_Tunnelling_Company) [S, summary].
- **NZHistory**, ["Listening with a geophone"](https://nzhistory.govt.nz/media/photo/listening-with-a-geophone) [S, summary: the page refuses automated reading].
- **Australian War Memorial**, ["Messines: tunnellers and mines"](https://www.awm.gov.au/articles/blog/messines-tunnellers-and-mines) [S, summary].
- **Sydney Jewish Museum**, on the tunnellers: [a page read only as a search summary](https://sjmc.gov.au/?p=1461) [S, summary].
- **RimWorld 1.7's code** (Ludeon Studios), summarised in our own words: `IncidentWorker_Infestation`, `IncidentWorker_DeepDrillInfestation`, `IncidentWorker_PitGate`, `InfestationUtility`, `GroundSpawner`.

[usgs-slides]: https://nctr.pmel.noaa.gov/education/ITTI/seismic/EQ_location_USGS.pdf

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X41: a device that sends can be found.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): GL10's far shake may bring a town's letter asking what the colony felt. Such a letter draws on the one budget (RW28), and readings a town asks for are a kind of ask in joint research (RW1).

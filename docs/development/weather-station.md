# The weather station: a forecast with honest odds (3 Dec 2026)

**Status (7 Dec 2026):** slice 1 is built in D'thorga Framework 0.451.0, with its rule tested outside the game; its small mod, D'thorga Weather 0.1.0, is whole (rows 1641 to 1645
of [the test pass](in-game-test-pass.md)). **WX6, neighbours' readings, and WX8's chart by HF are built by the radio** as MA33 of [mail that answers back](radio-mail-answers.md#step-3-as-built-radar-and-weather-by-mail)
(Radio 0.306.0, Framework 0.528.0), with a frost passed on downwind. The rest of slices 2 to 4 is not built. The owner, 5 Dec 2026: "do the weather as well, all step-wise if necessary ^ ^".

**Where it came from:** the agent's suggestion of 3 Dec 2026, as new ground after the radio. The owner: "Do the design records for other new ground you
suggested too!"

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]** read in RimWorld
1.7's code or ours on 3 Dec 2026; **[S]** a source read for this record; **[S, summary]** read only as a search summary; **[C]** general knowledge, unsourced.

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
neighbours who warn of cold snaps, heat waves and flares hours ahead ([life on the air](radio-life-on-the-air.md)), the radar, satellites, and towns that ask for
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
| WX5 | **Balloons** | A shed, gas and a small instrument. It climbs, sends as it goes, bursts and comes down somewhere downwind. Real ones rise about 1,000 feet a minute to about 100,000 feet, are released twice a day, cost about 200 dollars each, and a label asks the finder to send it back [S] | **Lets** the station see days ahead. **Changes** what hydrogen is for: the [chemistry works](chemistry.md) make it; traders sell helium. **Noticed by** anyone outdoors, who looks up; a neighbour who finds it and calls | A thing that rises and leaves; a small find later, on the map or by a town's letter |
| WX6 | **Neighbours' readings** | A station in radio reach that has weather of its own shares it. **The one upwind counts most**: weather comes from there | **Lets** friendship be worth a day's warning. **Changes** which towns to befriend. **Noticed by** towns, the radio log | Once a day, over links already worked out |
| WX7 | **Weather radar** (RD28 of [radar and air defence](radar-and-air-defence.md)) | Sees rain already falling, coming: exact for a few hours, no use beyond | **Lets** a pilot wait twenty minutes instead of a day | As that record says, with this rule beneath it |
| WX8 | **The satellite's picture** (DL15) **and the chart by HF** (DL33 of [data over the radio](radio-data-links.md)) | More of the picture caught on a pass, more skill; the chart needs only a receiver | As that record says | The same rule beneath: three sources, one forecast |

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
| WX13 | **Harvest before the storm** | A paddock nearly ripe with a storm due offers: start the combine now, for the yield it has | **Lets** the player choose a smaller certain harvest. **Noticed by** the [field run](systems/farming.md) |
| WX14 | **Good spreading weather** | Fertiliser before gentle rain soaks in; before a torrent it washes away, into the ground of the [chemistry record](chemistry.md#what-is-in-the-ground-ch19-to-ch23) | **Changes** when to spread. **Noticed by** the well, later |
| WX15 | **Flying and driving** | The helipad, the depot and the caravan window say the outlook: ice, fog, a bog on the way | **Lets** a trip wait a day. **Noticed by** [rough landings and grip](vehicle-world-map-design.md), as today |
| WX16 | **The morning on the radio** | Whoever listens gives the outlook after the band report, which is [there already](radio-everyday-and-radar.md) | **Noticed by** everyone in reach, towns too. Good forecasts earn a little goodwill |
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

**Pictures:** the barometer, the screen, the balloon shed and a balloon in flight: all in the world, so bought, one card each ([paid rules](paid-image-generation-rules.md)).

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

**Linked from [mail and data from anywhere](remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X24, the farm office: the forecast and frost warning at a desk by the fields.

**Linked from [research, letters and payback](research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): WX5's balloon label, posted back by whoever finds it, is the same shape as the drift bottle (RW42): built as a long affair, never a mechanism of its own.

# Weather

**D'thorga Weather** adds a small weather station: a barometer, and a weather screen that somebody reads each morning. It tells you the days ahead, with odds that are true.
[Back to the guide](README.md).

![A colonist opening a white slatted weather screen on its tall legs as a storm with lightning comes over the valley at dusk](../../mods/PhobosWeather/About/Preview.png)

## The five-minute version

**What it is**: a small weather station, a barometer and a weather screen that somebody reads each morning, which tells you the days
ahead with odds that are true.

1. **Build a barometer** (Architect, **D'thorga**; 15 wood, 10 steel). It needs no research and no power, and works indoors.
2. **Research Complex furniture, and build a weather screen** (60 wood, 20 steel) on open grass: no walls, roofs or big buildings for
   **4 cells** round it, and nothing hot within **6**.
3. **Give somebody Research work.** They read the screen between eight and noon, once a day.
4. **Click the card** at the top right for the station's page.

**What bites**: **it can be wrong, and that is meant**. Of all the days it gives 70%, about seven in ten are wet. **Each missed
morning takes one off its record of three.**

## Read this first (gotchas)

- **Needs D'thorga Framework.** RimWorld 1.7 only.
- **It can be wrong, and that is meant.** Of all the days it gives 70%, about seven in ten are wet. Plan for the other three.
- **The weather screen wants open ground.** Look at the words at your mouse before you click: they say how truly it would read there.
- **Put somebody on Research work.** They read the screen between eight and noon, once a day. Each missed morning takes one off its record of three.
- **It tells of weather only.** Raids, flashstorms, eclipses and solar flares come as they always did.

## Setting it up

![The barometer, one cell, and the weather screen on its legs, one cell](images/weather-instruments.png)

1. **Build a barometer** (Architect, **D'thorga**; 15 wood, 10 steel). It needs no research and no power, and works indoors. A card appears at the top right, with today and tomorrow.
2. **Research Complex furniture, and build a weather screen** (60 wood, 20 steel) on open grass: no walls, roofs or big buildings for **4 cells** round it, and nothing hot within **6**. Grass, crops and trees do no harm.
3. **Give somebody Research work.** After the first morning the card shows three days and tonight's low. After the third it sees as far as it can.

| Where the screen stands | What it is worth |
| --- | --- |
| Open ground all round | Reads true |
| Some walls, roofs or big buildings within 4 cells | Less, down to nothing once half of it is shut in |
| A campfire, torch, heater, cooler or hot machine within 6 cells | Sees a third less far, and **every temperature reads 2 °C too warm**, the frost warning's too |
| Under a roof | Cannot be built there; roofed later, it stops |

**One of each is enough.** Where there are more, the best one counts.

<!-- generated: table weather-mast -->
<!-- Made from the files by `python scripts/doc-tables.py --write`: change the thing's own files, or its group and sentence in config/doc-tables.json. -->

### Away from home: the weather mast

With Vehicle Framework.

| Picture | Fitting | What it does |
| --- | --- | --- |
| <img src="../../mods/PhobosWeather/Mods/VehicleFramework/Textures/Phobos/Weather/Fittings/WeatherMast.png" width="48" alt=""> | **Weather mast** | Wherever the vehicle stands, a camp, a stop on the road or a raid, it reads the air pressure as a barometer does, so the weather to come can be told there as at home |

<!-- end generated -->

- **Fit it from the fittings window** of a land vehicle or a boat, on its weather mast mount, after complex furniture research.
- **It counts as that place's barometer**, so the card appears there too.
- **On the road between places it tells nothing**: the weather only exists where a map is open.

### Help by radio

With D'thorga Signals and Society, help from afar makes the forecast see further, and the station's page names it.

- **The weather chart by HF.** With an HF station at home, the chart of the nearest industrial (or more advanced) town you can hear comes in
  by itself, once a day. **A chart alone is a forecast**: the card appears even with no barometer or screen, but without a screen it gives no
  temperatures and no frost warning. A chart sees further ahead than a barometer, and tells the hour of a change less well.
- **A neighbour's readings.** A friendly town with a radio, within about 25 world tiles, that knows your colony a little by letters, sends its
  readings. **The one upwind counts most**: weather comes with the prevailing wind, from the east near the equator and near the poles, from
  the west between 30° and 60° of latitude. Readings are best a day ahead.
- **A frost sent on.** When your forecast foresees a frost (from a screen), your operator passes it to the friendly towns downwind that
  know you, if your station sees that town's frost and your radio reaches it. A warned town loses half of what the frost would have
  taken; with the living economy on, at the quadrum's turn it thanks you for the silver it kept (+2 goodwill, and a good year in its news).
- **Forecasts for a fee.** A town your warnings helped may write to ask for your forecast every evening. Say yes and it pays a flat fee
  each year, by its size and means: silver into your account at its credit union, or goodwill where you have none. **A station warns only
  of a frost it sees far enough ahead**: a full station a day ahead for a town within 10 tiles, half that past 25; a barometer alone only
  a few hours. A night your radio can't reach the town, it hears nothing. The town keeps count: at the year's turn it stops after more
  wrong forecasts than right (three or more), or two years in which they saved it nothing. The Ledger's Economy page shows each such town's
  fee, savings and record.

## Reading the card

Each day is a picture of its likeliest sky, with **the chance of rain, snow or thunder at some time in it**. Under them is tonight's low, with a frost mark at 0 °C or below.

![The seven skies and the frost mark: fair, cloud, fog, blowing sand, rain, snow, thunder, frost](images/weather-skies.png)

**Click the card for the station's page.** Where the card stands, or whether it is shown, is the setting **Weather card**.

## The station's page

Open it by the card, or select an instrument and press **Forecast**.

- **The days**, as on the card, with their lowest and highest temperature.
- **The glass**: a dial with the outlook (fair, changing or stormy) and the hours in which the weather changes next. That stretch of hours is always true, unless something nobody could see hurries it.
- **The bands**: how likely each sky is, hour by hour. A wide blue band at four tomorrow afternoon is likely rain then. Rest the mouse on an hour for its figures.
- **The temperature to come**, with the part below freezing in blue. Your own crops' limits are in the frost warning.
- **The frost calendar**: when killing frost usually ends and returns at this home, as dates, how many days that
  leaves to grow in the open, and this year's frosts against it. See [the frost calendar](#the-frost-calendar) below. With D'thorga Signals and Society's
  living economy on, its **Almanac** button opens the Ledger's Almanac page.
- **The last 30 days**: a bar for the chance it gave the evening before, with what came under each, and how often it was right. **This is how you learn what it is worth.**

**Within the last day the weather changed in a way nobody could have seen coming** means that a fire, a drought, a forced weather or a sudden cold changed the sky. What was foretold before that counts for nothing, and the forecast is new.

## Frost, the evening before

At six in the evening, before a night that would kill three plants or more, a letter says **tonight's low, which crops, about how many, and which are safe**. Then you have the night:

- **Harvest what is ripe**: mark it with the **Harvest** order, and let the farmers stay up.
- **A closed roof and heat** save what stands in a small plot.
- **Trees and healroot are not counted.** They only drop their leaves, and come back.

It needs a weather screen that has been read. Switch it off with the setting **Warn of frost**.

## The frost calendar

Every home learns its own frost seasons, a day at a time, whether or not it has instruments. **It needs a whole year at the home, counted from its
midwinter**, before it says anything; until then the station's page says it is still learning.

- **What counts as a killing frost**: a night cold enough to start killing an ordinary crop in the open, about -10 °C, the game's own line for
  plants. A day of about -3 °C or colder brings one.
- **The usual dates** move a quarter of the way towards each new year's, so one odd year shifts them a little, and several in a row shift them
  for good. A southern home's spring is in Septober, as it should be.
- **Safe to sow**: once a spring, when the usual last frost has passed, none has come since, and the station sees no frost tonight, a letter
  says so, with the date frost usually returns. It needs a weather screen that is read. Switch it off with the setting **Say when it is safe to sow**.
- **In the almanac**: with D'thorga Signals and Society's living economy, each year the almanac tells keeps every home's last whole year of frosts
  against the usual.

## What it does to the weather

**Nothing.** The game chooses the next few weathers a few days early, by its own odds, and the station looks at them through a haze that thins as they come nearer. A large fire still makes rain likelier, a drought stays dry, and
a colony's first eight days still have no storms. Taking an instrument down and setting it up again does not change what comes.

**Something unnatural holds the weather as it is** means that something forces the sky, such as a weather controller. There is no forecast until it lets go.

## Different from vanilla

| With RimWorld | Here |
| --- | --- |
| The weather comes without warning | A morning's reading gives odds for the days ahead |
| What the game tells you is certain | A forecast can be wrong, about as often as it says |

<!-- guide covers: PhobosWeather_Barometer, PhobosWeather_Screen at setting-it-up -->

# D'thorga Weather

![A colonist opening a white slatted weather screen on its tall legs as a storm with lightning comes over the valley at dusk](About/Preview.png)

A small weather station that tells you the days ahead, with odds you can trust.

One of House D'thorga's mods (also spelt dthorga).

Version 0.2.0, built 6 December 2026 for House D'thorga. **Not yet tested in game.**

## Read this first (gotchas)

- **Not yet tested in game.** Its odds are checked over thousands of forecasts outside the game, but nobody has seen it in a colony
  yet.
- **Needs D'thorga Framework** (0.456.2 or later), loaded before it. **RimWorld 1.7 only.**
- **It can be wrong, on purpose.** Of all the days given 70%, about seven in ten are wet. The other three are bad luck, not a fault.
- **The weather screen must stand in the open.** Walls, roofs and big buildings within about 4 cells spoil it, and a fire,
  heater, cooler or hot machine within 6 makes it read 2 °C too warm. The words at your mouse say how truly it would read before you build.
- **Somebody must read it each morning**, between eight and noon. It is **Research** work: with nobody on it, the screen tells
  nothing.
- **Raids, flashstorms, eclipses and solar flares are not weather**, and it does not foretell them.
- **No forecast where the sky never changes**: in orbit, underground and on maps of that kind.
- **Another mod that chooses the weather itself** may make the forecast wrong. None has been tried with it.
- **Safe to add to a running colony.**
- **Removing it** takes its two buildings, and the weather mast off any vehicle, and nothing else. Every mod's steps are in
  [Removing a mod](../../docs/player-guide/getting-started.md#removing-a-mod).

## What it adds

How to set it up and read it is in the player guide's [Weather chapter](../../docs/player-guide/weather.md).

| Building | What it tells | Costs | Research |
| --- | --- | --- | --- |
| **Barometer** | What the weather does next and in about how many hours; the chance of rain or snow today and tomorrow | 15 wood, 10 steel | None |
| **Weather screen** | Three days, the temperature hour by hour, tonight's low, and frost | 60 wood, 20 steel | Complex furniture |

Both are in the Architect menu's **D'thorga** tab. Neither needs power.

**With Vehicle Framework, a weather mast for vehicles** (a fitting on any land vehicle's or boat's weather mast mount; complex furniture
research): wherever the vehicle stands, a camp, a stop on the road or a raid, it counts as that place's barometer. On the road between
places it tells nothing. It needs D'thorga Framework 0.495.0 or later.

**How far each sees.** This is the share of the time it has the true weather; the rest of the time it goes by what is usual at your
place, and the odds it gives allow for that. All of these figures are ours.

| | The next change, within 6 hours | A day ahead | Two days | Three days |
| --- | --- | --- | --- | --- |
| **Barometer alone** | 55% | 20% | None | None |
| **Both, the screen in the open and read three mornings running** | 75% | 50% | 25% | None |

## How it keeps the weather the game's own

With an instrument standing, the next few weathers are chosen a few days early, **by the game's own odds** for your biome,
rainfall, temperature and conditions. The station sees them truly up to a point, plays the days ahead 200 times from there, and
counts how many had rain. A fire, a drought or a sudden cold still changes the sky as it would without the mod: what was chosen
early is then dropped and chosen again. The whole of it, and how it was tested, is in
[the design record](../../docs/development/weather-station.md).

## Settings

This mod has none of its own. Two in **Options > Mod settings > D'thorga Framework > General**, under **Weather station**, are for
it:

| Setting | What it does | Default |
| --- | --- | --- |
| Weather card | Where the small card with the days ahead stands: top right, top left beside the list of goods, the right edge, or off | Top right |
| Warn of frost | The evening before a night cold enough to cost you crops, a letter says which, about how many, and which are safe | On |

## More

- [The player guide's Weather chapter](../../docs/player-guide/weather.md): setting it up, reading the card and the page.
- [The changelog](CHANGELOG.md): what changed in each version.
- [For modders](../../docs/framework-modding.md): an instrument of your own, in XML.

## Credits and licence

The two instruments' pictures and the weather mast's are AI-generated (OpenAI gpt-image-2.6-sunburst) and picked by the owner. The small sky pictures are
drawn by a script. The record of how each was made is kept in the repository. Code under the repository's licence.

Community-created content. Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

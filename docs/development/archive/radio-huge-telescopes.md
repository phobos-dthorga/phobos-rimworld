# Huge radio telescopes: a dish, a bowl and a valley (4 Dec 2026)

**Status (4 Dec 2026): built whole** in Radio Framework 0.193.0, its pictures with it. [As built](#as-built-radio-framework-01930-4-dec-2026) says what differs from the design below, which is kept as it was shown to the owner. The owner chose the three shapes, the benefits and the strength of the research by card.

**Where it came from.** The owner, after [a telescope in orbit](radio-hydrogen-line.md#the-telescope-in-orbit-as-built-radio-framework-01850-4-dec-2026) was built: "Maybe we can implement a really huge radio telescope with enhanced
research results and benefits?" Then, on its shape: "How about: A bowl in the ground, a giant dish that turns, a whole valley, off the map. And we can perhaps implement our radio sim code with these too". And on its screens: "This too should be
visually striking with its UIs as well, perhaps in more ways than one".

**The mock-up**: [Huge Radio Telescopes](https://claude.ai/artifact/79qQHMUEBWkn1aBz9HJTEz) (private to the owner). Seven working screens for the three telescopes, run by the sums in this record. Its galaxy comes from the released rule.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]** read in our code or the game's; **[Def]** read from the installed mods' Defs; **[S]** a source read for
this work, listed at the end; **[W]** worked out here; **[C]** general knowledge, unsourced.

## As built (Radio Framework 0.193.0, 4 Dec 2026)

**The owner's go, 4 Dec 2026**: "go ahead with all three, pictures included!", with three answers on the Decisions page: **all three, then one test**; a great find finishes **half the project in hand, to 2,000 points**; **danger may follow** an answered signal by default, with a warning first.

**All of HT1 to HT17 is in, with these differences from the design above. Each is the agent's, for the owner to revise.**

| Where | As built | Why |
| --- | --- | --- |
| **The desk** (HT1) | Any powered research bench, as the orbit telescope's strips use | One more building would do nothing a bench does not |
| **Stone in the dish and bowl** | Steel in its place: 700 and 1,300 | Stuff would tint the picture and change the building's work and health by stone |
| **A rock's way down** (HT10) | It closes at an even pace | Its page and its time left stay easy to read |
| **Where a rock lands** (HT10) | **Said exactly**, for the game's own meteorite: its landing place is chosen when it is seen. What other mods drop is held back with when and what, and no place | Only the game's own could be chosen early without touching another author's code |
| **What is seen falling** | The `SkyFallDef`s in `TelescopeSky.xml`, by name and by part of a name | So another author's meteorite is seen with nothing done for it |
| **The clock** (HT5, HT6) | The radar's doubt about numbers is halved, a pirate or propaganda station is found a night sooner, and a caravan in touch by radio travels 6% faster | Our satellites' orbits and a gravship's place have no such rule in play to change |
| **Ships** (HT11) | The dish doubles the longest warning of a ship | |
| **Quiet hours** (HL11) | Powered workbenches only: they are switched off, each once whoever is at it has finished | Switching generators and freezers by the clock would do harm |
| **Guests** (HT17) | A friendly faction asks for 12 hours, for 8 goodwill | |
| **The pulsars' lamp and sound** | Nothing beats more than twice a second on the screen; faster ones are shown and heard slowed, and it says by how much | Fast flashing can bring on a seizure |
| **Losing the valley** | **Nothing built is lost.** If its people leave or die, a deserted valley stays on the tile, and a new founding goes on with it | It is the greatest work a colony can do; an outpost ends when the last one leaves, and that would take all of it |
| **The valley's bounce** (HT12) | It needs the valley's data link home, and a kilowatt of its own | Somebody at home works it |

**Where things are**: the sums in `src/PhobosRadio/Physics` (`TelescopeRule`, `PulsarRule`, `SkyChemistryRule`, `FarGalaxyRule`, `SkyRockRule`, `OddMessageRule`, each with tests); what happens in `Services` (`Telescopes`, `TelescopeSky`, `TelescopeFinds`, `SkyRocks`, `OddSignal`, `QuietHours`, `TelescopeGuests`, `PulsarClock`, `ValleyTelescope`); the window in `UI/Window_Telescope*.cs`, its painters in `UI/SkyPainter.cs`; the Defs in the mod's `Telescopes` folder. Every figure of play is on one Def, `PhobosRadio_TelescopeRules`.

**The pictures**: eight bought from OpenAI gpt-image-2 at medium quality for **US$0.448** in all, against the US$0.30 to 0.60 asked for; each was good at its first try, so no second was bought. Their requests are `assets/phobos-radio/requests/huge-telescopes-paid.json` and `huge-telescopes-2-paid.json`, the originals are on the `art-masters` branch (`phobos-radio/huge-telescopes`), and `assets/phobos-radio/compose_telescopes.py` cuts them. The buttons, the tape case and the world icons are drawn by `assets/phobos-radio/draw_telescope_icons.py`.

**The ties of slice 7** came a version later: [the ties](#the-ties-as-built-radio-framework-01950-4-dec-2026). Already in 0.193.0: any quest tagged for Odyssey's orbital scanner, and what Vanilla Gravship Expanded, Vanilla Psycasts Expanded and Vanilla Events Expanded drop from the sky.

**Not established**: nothing has been run in the game. Rows 1331 to 1362 of the test list.

## The ties, as built (Radio Framework 0.195.0, 4 Dec 2026)

**The owner's go, 4 Dec 2026**: "go ahead with the remaining mod ties too". All of them are in but Save Our Ship 2. **It was left out by mistake**: only its Steam version was looked at, which stops at 1.6. Its maintained version on GitHub (`Bqr1s/SaveOurShip2`, the same packageId) has a 1.7 build, and its README says that it works on 1.7 and that the Steam one does not. [Its design](#save-our-ship-2-a-design-not-built) is below.

**How each is built.** Found by name, through `OptionalTie`: without the other mod it costs one check of a flag. With a version that lacks what the tie uses, or one that throws, the log says so once and that tie stays off until the game is started again; the telescopes go on. No assembly is linked. What is only data sits in three folders of the mod, loaded with the mod they are for.

| Mod | As built | The agent's choices, for the owner to revise |
| --- | --- | --- |
| **InterRim Ballistic Missile** | The sharpest telescope that works draws a ring on the world map round each hidden relay, 12 tiles out with the dish, 10 with the bowl and 3 with the valley. The relay is anywhere inside, and the ring stays put while the relay does, so waiting gives nothing more away | Always on, with no tape needed: they send, and it hears. Their quest still has to be done. A `SkySenderDef` names them, so any mod's hidden place can be heard |
| **Vanilla Gravship Expanded 2** | While a telescope's radar watches, their count of how visible the ship is rises each hour: 320 for the dish (as their own scanner), 480 for the bowl, 960 for the valley. It fades by 112 an hour by itself, and they attack at 800,000 | **A setting, on.** The telescope does not name the threat that is coming: their own letter does already |
| **Vanilla Gravship Expanded 1** | The pulsar clock gives a working black box 12 gravdata a day. Their navigators may study the stars at the dish and the bowl | Scales with the setting for research from telescopes. The real thing is a pulsar timing array, which did hear gravity's waves in 2023 [C]; one colony with four pulsars would not |
| **Research Commission** | A faction with an open commission is four times likelier to ask for hours. Saying yes brings 600 points for that project, never more than half of it | They pay in what they know, not in silver: that mod has its own payment, and it still comes at the end |
| **Vanilla Ideology Expanded: Memes** | Within 30 cells of a telescope that works, their rite to read the stars is no longer stopped by cloud, fog or rain | At a ritual spot, not at the telescope: the game counts who is there by who can reach the middle, and nobody can stand in the middle of one |
| **Real Ruins** | 1 tape of the sky in 20 holds an old beacon on the ground, and their own search gives its own quest | Nothing while one of theirs is being worked out, or while it knows too few ruins |
| **Vanilla Outposts Expanded** | A science outpost within 12 tiles of the valley works its tapes out, one an hour by day. The finder is one of its people | It takes the tapes even with a link home: whoever builds one there wants that. `astronomers` names such outposts, so another mod's can be added |
| **Vanilla Skills Expanded** | An expertise, radio astronomy: 10% faster with tapes for each level | Twice their usual 5%, as their expertise in research speeds tapes and all else. It works on a new stat of ours, which any mod may use |
| **Vanilla Trading Expanded** | A meteorite with any ore in it, of any mod, is news when radar sees it. The price of what is in it falls by about a sixth when it lands, and comes back 15 days later | Follows their own setting for how strongly news moves prices. The prices are moved when the rock lands, and what is to come back is kept in our save: a rock that never lands moves nothing, and their save holds only a line of text |
| **RimTalk** | What colonists say may be about the newest great find, for 3 days | It asks nothing of its own: the game's letter and the finder's mood already reach that mod |
| **Vanilla Achievements Expanded** | Eight, in a tab of their own, with our own pictures | Each hangs on an incident that does nothing. Records on colonists were refused: the game saves those by their place in a list, so adding some would move other mods' |
| **Vanilla Books Expanded** | A newspaper printed within 10 days of a great find opens with it | One line more in their text; without a find the paper reads as it did |

**What each lets, stops and changes for the player, and who notices.** The radar is the only one that can cost anything: whoever hunts gravships. Prices are the only one a player can play: sell before it lands. The rest add something to what was there.

**Read by a second agent before the commit**, which found nine faults. The worst: the rite was to be held at the telescope itself, where nobody would have been counted as present; and the rings on the world map would have been painted over. All nine are put right.

**Removing things.** Taking away one of these mods changes nothing of ours. Taking away our mod with Vanilla Achievements Expanded in the list leaves that mod eight empty cards in the save. Taking it away while a price is down leaves that price where it is, to move with the rest.

**Where things are**: `src/PhobosRadio/Services/TelescopeTies`, the figures on `PhobosRadio_TelescopeRules`, the folders `Mods/VanillaSkillsExpanded`, `Mods/VanillaAchievementsExpanded` and `Mods/VanillaBooksExpanded`.

## Read this first

- **Three telescopes, each best at something.** None replaces another, and a colony can stop at one.
- **They are part of the radio simulation**, not beside it: the same gain, noise, sky and satellites. When one is not listening to the stars, it is the best antenna on the planet.
- **Strong research** [O]: about as much as two good researchers while an astronomer keeps up with it, and great finds finish a good part of the project in hand at once.
- **Your own colony is still the enemy.** Noise at home makes a telescope deaf. The bowl's pit shields it; the valley is far away.
- **Where you settle decides which sky you get.** The tile's latitude sets what passes overhead.
- **Every find is a picture**, named by its finder, and can hang on a wall.
- **It costs nothing to run when none is built**, and one sum an hour when one is.

## The three

| | **The dish** | **The bowl** | **The valley** |
| --- | --- | --- | --- |
| After | Parkes (Murriyang), New South Wales | Arecibo, Puerto Rico | FAST, Guizhou, with Arecibo's radar |
| What it is | 13 m across, on a round tower; turns and tilts | 25 m across, sunk in the ground; three towers hold a receiver that slides along an arm | 300 m, in a natural hollow on its own world tile |
| Footprint [A] | 7 by 7 cells of building; the 13 by 13 under it stays unroofed and clear of tall things, as a wind turbine's ground does | 25 by 25, open sky, towers within it | A world site, with no map of its own unless attacked or visited |
| Lit at once | 13 m | 20 m | 200 m |
| Reaches from straight up | 59.5° | 20° | 40° |
| Of the whole sky, at 25° latitude [W] | 78% | 31% | 58% |
| Highest receiver [A] | 24.5 GHz | 5 GHz | 3.1 GHz |
| Beam at hydrogen [W] | 1.14° | 0.74° | 0.07° |
| **Best at** | **Chemistry**, following satellites and ships, nearly all the sky | **Pulsars, and the planet's nearest radar**; never stops for wind | **Everything faint or far**, the long radar, other galaxies sharply |
| **Weak at** | Wind: over 35 km/h it lies face up and waits | Sees only what passes nearly overhead | A journey away; it needs people and a link home |

**The real ones do exactly this** [S]. Parkes stows face up above 35 km/h. Arecibo's bowl never moved: 820 tonnes of platform hung 150 m over it and the receiver moved instead, reaching 20° from straight up. FAST lights 300 m of its 500.

### What they cost [A]

| | Dish | Bowl | Valley, in four stages |
| --- | --- | --- | --- |
| Steel | 600 | 900 | 300, 800, 1,000, 200 |
| Stone blocks | 150 | 600 | 400 (first stage) |
| Plasteel | 120 | 250 | 300 (panels), 200 (receiver) |
| Gold | 20 | 40 | 80 (receiver) |
| Components, advanced | 20, 6 | 30, 10 | 60, 20 (ring and receiver) |
| Work | About 5 days for one builder | About 9 days | About 6 days a stage for four people |
| Power | 600 W, 1,800 W with its radar sending | 800 W, 3,000 W with its radar sending | Its own, from the site's kit |
| Research | `Great telescopes`, 3,000 points, after the orbit telescope's | The same | `The valley telescope`, 5,000 points |

**The radar's power is a plain simplification**: 20 kW, 100 kW and 1 MW are what the sums use, and the game's grid is asked for far less. A shot lasts under two minutes of an hour, and a capacitor bank is the excuse [A].

### The valley is a site, like a relay post

`Outpost_PhobosRelayPost` already does most of this [code]: people live there, it has power, a mast and a place in the radio net.

1. **Survey.** Anyone with the research can look for a hollow on the world map: large hills or mountains, on land, within reach. Odyssey's landmarks `Basin` and `Hollow` [Def] are natural ones and **save the first stage's earthworks**.
2. **Four stages** by caravan, each with its own picture: camp and earthworks; ring and cables; panels; receiver. Work goes on while people stay, and stops without loss when they leave.
3. **A link home.** Findings travel as data on any of our links: microwave hops, HF, a satellite, or carried as tapes by caravan. No link means slower, never lost.
4. **It can be lost.** Raiders, or neglect, as with a relay post.

```mermaid
flowchart LR
  A[Survey: find a hollow] --> B[Camp and earthworks] --> C[Ring and cables] --> D[Panels] --> E[Receiver hung]
  E --> F[Listens day and night]
  F -->|microwave, HF, satellite or caravan| G[Tapes at the colony's desk]
  G --> H[An astronomer works them out]
  H --> I[Research, finds, warnings, pictures]
```

## What they do

| # | Row | What the player gets | Lets · Stops · Changes · Who notices | Best with |
| --- | --- | --- | --- | --- |
| HT1 | **Tapes and the astronomer's desk** | A listening telescope fills a tape every 6 hours; somebody works it out at the desk, half an hour or so. About 100 research points a tape, so **about 400 a day**, against about 200 for one good researcher [W]. Research speed and Intellectual both count | **Lets** one person do the work of three. **Changes** what your best mind does all day. **Noticed by** the research tab | All |
| HT2 | **Great finds** | A first of its kind finishes **half of the project in hand at once**, to 2,000 points [O]. Rare: perhaps eight to twelve in a colony's life, as each is a first | **Lets** a letter change the afternoon. **Noticed by** everybody: the finder's name, a mood, a print | All |
| HT3 | **Hydrogen, deeper** | It joins the map the orbit telescope began: weights add [code]. The faintest clouds, beyond the satellite for good, come in | **Lets** the map be finished | Dish, bowl |
| HT4 | **Pulsars** | Fifty a world, from the seed, each with its own beat, pulse and distance. Found by their ridge | See HT5 and HT6 | Bowl, valley |
| HT5 | **A clock nobody can jam** | Four pulsars timed: our satellites keep their orbits without ground help, radar and locating by radio measure finer, and jamming the colony's satellite time does nothing | **Stops** one kind of attack. **Changes** what electronic war costs you | Bowl, valley |
| HT6 | **Finding yourself** | The same four give caravans and gravships a fix anywhere. The real thing needs a large antenna [S], so the colony's telescope does the hard half and sends the timings out by radio [A] | **Lets** a lost gravship or convoy know its place | Valley |
| HT7 | **Chemistry between the stars** | Each world's clouds hold their own molecules. The comb lines up, and the molecule is named. Progress goes to a chemistry, drug or medicine project first, if one is open. Ammonia gives the cloud's warmth | **Lets** chemists care about the sky. **Noticed by** whoever makes the drugs | Dish |
| HT8 | **The book of finds** | A page for each: molecule, pulsar, cloud, galaxy, rock. Its picture is drawn from its own numbers. Any page can be printed and framed | **Lets** a wall tell the colony's story | All |
| HT9 | **Other galaxies** | A few a world. The dish and bowl see that one turns; the valley sees its arms. The turning curve stays flat: more is there than stars | One great find each, and the best pictures | Valley |
| HT10 | **Radar for rocks** | It searches, and a rock that will land is held back until its warning has run: about 75 minutes with the dish, 3 hours with the bowl, 2 days with the valley, for a rock 3 m across [W]. The letter says when, roughly where, and what it is made of | **Lets** you move people, or be there first. **Changes** a disaster into an appointment | Bowl, valley |
| HT11 | **Ships, early** | A trader's or raider's ship is heard from much further out than today's `OrbitShips` hears it [code], with a name and a load | **Lets** you get the silver ready | Dish |
| HT12 | **The voice round the planet** | A clear voice call bounced off anything big in orbit, with no satellite of yours. Only the valley makes it easy (the sums are below) | **Lets** a colony with nothing else talk to the other side of the world | Valley |
| HT13 | **The best ground station** | Any satellite of ours is heard from horizon to horizon at full speed; mail and strips come down faster | **Changes** data from minutes to seconds | Dish |
| HT14 | **The odd one** | Once in a long while, a thin line that drifts and is not ours. First rule out home (below), then point away and back, then lay out the pulses. Each world's message is composed afresh from its own seed, and its end is one of the game's own sites | **Lets** a mystery begin and end. **Noticed by** the whole colony | All |
| HT15 | **It was the oven** | A colonist opening a stove or microwave early makes a smudge that looks like a discovery. **It really happened at Parkes** [S]. Quiet hours (HL11) stop it | **Lets** the colony laugh at itself | Dish, bowl |
| HT16 | **The Sun by day** | HL14 of the hydrogen record: a burst some hours before a solar flare | **Lets** you save the freezer | All |
| HT17 | **Those who love it** | Recreation at the desk and under the dish; school lessons; a visitor who came to see it | Mood, and goodwill with those who ask for time on it | All |

**Passive listening gives nothing away. The radar does**: it is the loudest thing on the planet, so it counts with our radio's own "who can hear us" rules and the mods that track being noticed (below).

## Inside the radio simulation

**One antenna, three more rows of data.** Each telescope carries our `CompProperties_Antenna` with its gain by band, and a sky mount [code], so the calls, satellites and noise we have already built simply work with it.

| Piece | What happens |
| --- | --- |
| **Gain** | 65% of the perfect figure. The dish gives about 44 dBi at hydrogen, the bowl 47, the valley 68 [W] |
| **Noise** | The receiver's 25 K, plus the colony's own noise at the telescope's cell. **The colony's falls 27.7 dB a decade** by ITU-R P.372, which is given only to 250 MHz; we would carry it on up [A]. An ordinary home (−116 dBm on 2 metres) is then 26 K at hydrogen and **doubles the dish's noise**; a loud one (−106 dBm) is 263 K and makes it over ten times worse [W] |
| **The pit** | 10 dB off everything that comes from the side [A] |
| **The sky** | The tile's latitude and the hour. A target is in reach when it is within the telescope's circle |
| **Sharing** | One job at a time: stars, satellites, ships, radar or a bounce. A list on its tab, in the player's order, says which goes first |
| **Wind** | The dish stows over 35 km/h, taken from the game's own wind. Storms matter |

**The sums behind the rows** [W], with 65% efficiency and 25 K:

| | Dish, quiet | Dish, ordinary home | Bowl, ordinary home | Valley |
| --- | --- | --- | --- | --- |
| Faintest pulsar in an hour (8 times the noise, 300 MHz wide, 5% on) | 1.0 mJy | 2.0 mJy | 0.5 mJy | 0.004 mJy |
| Of a world's fifty (300 mJy, each 0.8 of the last) [A], before their place in the sky | 25 | 22 | 29 | 50 |
| Radar, how far it sees 1 m² (100 s of echo at 2,380 MHz) | about 47,000 km | 45,000 km | 109,000 km | 1.9 million km |
| That as warning, at 10 km/s | 1.3 h | 1.2 h | 3 h | 54 h |
| A 60 m rock | | 5.5 h | 13 h | 9.9 days |
| A voice bounced off 1,000 m² in orbit, 1 kW on 70 cm, to spare | | −6.5 dB: no | −2 dB: data only | +18 dB: clear |

**A bigger dish makes the galaxy's own hydrogen sharper, not brighter**, as the gas fills the beam. Single things (pulsars, other galaxies) gain with area, and the time they take falls with its square.

## The chemistry

The frequencies are the ITU's own list for radio astronomy, RA.314-11 [S], but for those marked, which are from the 2021 census of molecules [S].

| Molecule | Its notes | Heard by | What is nice about it |
| --- | --- | --- | --- |
| Hydroxyl | 1,612.231, 1,665.402, 1,667.359 and 1,720.530 MHz | All three | Four notes, so a comb that cannot be mistaken |
| Methylidyne | 3,263.794, 3,335.481 and 3,349.193 MHz | Dish, bowl | Carbon with one hydrogen |
| Formaldehyde | 4,829.660 MHz and 14.488 GHz | Dish, bowl | **Dark lines**: it is colder than the glow left by the Big Bang and absorbs it [C] |
| Methanol | 6,668.518 MHz and 12.178 GHz | Dish | A maser, where heavy stars are being born [C] |
| Cyanoacetylene | 9,098 MHz (census) | Dish | A rod of carbon |
| Propylene oxide | 12.1, 12.8 and 14.0 GHz (census) | Dish | **The first molecule with a left and a right hand found in space**, in 2016, by Green Bank and Parkes |
| Water | 22.235 GHz | Dish | A maser: a handful of needles |
| Ammonia | 23.694, 23.723 and 23.870 GHz | Dish | **A thermometer**: the heights of its notes give the cloud's warmth [C] |

Ethanol is real and near 90 GHz [S], out of reach of all three. A finer receiver for the dish's middle could be a late upgrade, and the first pint between the stars a fine find.

**Simplifications** [A]: line strengths are authored; each cloud has one speed and one warmth; beams are not worked out at each note.

## How it looks

**The mock-up is the proposal.** Seven screens, all drawn by the game from its own numbers, so none needs a painted picture.

| Screen | What makes it striking | What moves it |
| --- | --- | --- |
| On the map | The receiver sliding over the bowl, the dish following, the part in use ringed in gold; lamps round the rim at night | Real pointing |
| The sky | This world's own galaxy wheeling over the desk, with the telescope's circle bright in it | Latitude and hour |
| Pulsars | A ridge rising out of grass, leaning until the beat is right; the smear straightening; **the beat as a light, for those who cannot hear it** | Noise, time, size |
| Chemistry | A turning model that lights up when its notes line up, with both hands of the one that has two | Receivers, noise |
| Rocks | The echo of a tumbling rock, its shape forming beside it, and the time left | Radar, distance |
| Another galaxy | Blue coming, red going, flicked through by speed | Sharpness |
| The odd one | A thin line drifting; a scramble that becomes a picture at one width only | The world's seed |

- **The astronomer does it by themself.** A player who likes to can do the lining up by hand, and gets the same answer sooner, never a better one [A]. Nobody who skips it loses anything.
- **Keys work everywhere**: numbers for screens, arrows for dials.
- **Nothing is said by colour or sound alone.** Towards and away are labelled as well as blue and red.
- **Sound**: the beat of a pulsar is a click at its real rate, up to a rising hum for the fast ones; synthesised, so free.

## Other mods

Found by a research agent on 4 Dec 2026, from installed Defs, decompiled code and the authors' public source. **Nothing was run.** All would be optional, found by name, and off when the other mod is absent.

### In the owner's list

| Mod | What it offers | The tie |
| --- | --- | --- |
| **Odyssey** | Quests tagged for the orbital scanner: satellites, wrecks, asteroids, mechanoid signals [Def, code] | **HT14's ending.** The odd one is one of these quests, so any mod that tags its own joins in by itself |
| **InterRim Ballistic Missile** | Its Heisenberg quest begins with an unknown signal; three hidden relays then move about the ocean [Def, code] | The telescope narrows each relay to a patch of sea |
| **Vanilla Gravship Expanded 2** | "Visibility", which its orbital scanner raises [code] | Our **radar raises it, listening does not**. The telescope can name the threat that is coming |
| **Vanilla Gravship Expanded 1** | Asteroid showers, debris, comets; navigators who study the stars; gravdata [Def, code] | Warning for a ship in orbit; our desk serves as their telescope; pulsar timing gives gravdata |
| **Vanilla Psycasts Expanded** | Eltex meteorites [Def, source] | The radar says what is coming and where |
| **Research Commission** | Projects other factions pay for [Def, code] | They buy time on your telescope |
| **Vanilla Ideology Expanded: Memes** | An astrology meme and its rite [Def, code] | The dish as a place for it, even under cloud |
| **Vanilla Outposts Expanded** | Science outposts [Def, code] | One near the valley gives it astronomers |
| **Real Ruins** | A radio scan for ruins [Def] | A faint signal turns out to be one of its places |
| **Vanilla Skills Expanded** | Expertise, in XML [Def] | A radio astronomer |

### Popular, and not in it

| Mod | What it offers | The tie |
| --- | --- | --- |
| **Vanilla Events Expanded** (1.7) | Meteorite showers, battles in space, falling shuttles [source] | **The best fit of these**: seen before they land |
| **Vanilla Trading Expanded** (1.7) | News that moves prices [source] | A rich rock is announced, and gold falls: sell first |
| **RimTalk** (1.7) | A public way to add to what colonists talk about [source] | They talk about last night's signal |
| **Vanilla Achievements Expanded** (1.7) | Achievements in XML [source] | "First pulsar", "It was the oven" |
| **Vanilla Books Expanded** (1.7) | Newspapers [source] | Your find is in the paper. Its players report errors reading them, so last |
| **Save Our Ship 2** (1.7 on GitHub only, `Bqr1s/SaveOurShip2`; Steam's stops at 1.6; looked at again 4 Dec 2026) | Maydays, derelicts and ships in orbit [source] | Heard first by the dish. [A design, not built](#save-our-ship-2-a-design-not-built) |

### Save Our Ship 2: a design, not built

**On hold, by the owner (4 Dec 2026)**: "it might be better to just document the SoS2 tie-in for the moment". They cannot test it. Do not build it until they ask.

**Which version.** `Bqr1s/SaveOurShip2` on GitHub, branch `super_unstable`, read at commit `6b7bfeb04` (14 to 23 Nov 2026). **Steam's copy stops at 1.6 and does not work on 1.7**, by the maintainer's README. Both are `kentington.saveourship2`, so a player has one or the other. On 1.7 it asks for the **development** version of Vehicle Framework (Workshop 3522907382); our vehicle mods are built against the normal one, and nobody has tried the two together. Its licence is CC BY-NC-SA 4.0: read it, copy nothing.

**What is there to join** [source]. Its code is the namespace `SaveOurShip2`, in `ShipsHaveInsides.dll`.

| Theirs | What it is | The tie [A] |
| --- | --- | --- |
| `SoSMayday`, a `QuestScriptDef` | A distress call that leads to a site. The storyteller picks it by itself, at weight 1 | A tape of the sky now and then holds one: the quest is made as any quest is. It needs no ship of the player's |
| Incidents `ShipCombat` and `SpacePirates`, on maps tagged `Map_SpaceHome` | Somebody attacks the ship. Both refuse while a cloak is on, while a fight goes on, and for a time after one | A telescope's radar holds them back for its warning, by the storyteller's queue, as falling rocks are held |
| Incident `SpaceDebris`, on the same maps | A debris field: engage engines or brace | The same warning. **The best first step** |
| `CompShipScanner`, which finds derelicts, sites, traders and enemies | The ship's own scanner, worked by a person | A derelict heard first. The harder one: it makes them inside its own method, and nothing of its is made to be called |

**What to settle before building.**

1. **A ship is a map in orbit, and not `IsPlayerHome` for sure.** `SkyRocks.TryHold` asks for a home, and a telescope on the ground serves only its own map; the valley serves every home its radio reaches. So the debris and pirate warnings are first a rule about **which telescope watches over a ship**.
2. **`SpaceDebris` and the two attacks need only a `SkyFallDef`** once that rule is there: it names incidents by defName, so with the mod absent nothing happens. An attack is not a rock, so it wants a letter of its own.
3. **An attack held back must still be allowed when it comes**: the queue asks its worker again, and it may say no.
4. **Whether a telescope's radar makes attacks likelier**, as with gravships. Their own setting for how often ships attack (`ModSettings_SoS.frequencySoS`) must still be able to stop them all.

**An order** [A]: the distress call first, as it needs no rule about ships; then debris; then attacks; derelicts last, if at all. Tests need somebody with that mod and a ship in orbit.

### What to be careful of

- **Research goes in by `ResearchManager.AddProgress`**, with the storyteller's speed and the tech level's cost put on by us. `ResearchPerformed` is patched by three of the owner's mods, and logs an error with no project chosen [code].
- **Always pass the astronomer.** Research Papers makes a paper when a project ends, and drops it somewhere at random with no researcher given [code].
- **Great finds respect `CanStartNow`**, so a world held to a tech level stays there. **Gravtech projects** sit in their own slot: only gravdata feeds them [code].
- **Our own job, never the game's research work giver**: Research Reinvented switches that off [source].
- **Rocks come from several workers.** They share one falling thing, `MeteoriteIncoming`, but **choose their landing cell only at the last moment** [code]. To say where, we must choose it earlier, worker by worker. The first version says when, what and which side of the map [A].
- **Roofs**: Complementary Odyssey's vacuum roof is a real roof to our checks. The telescopes would call themselves covered; whether radio passes it is a question for that slice.
- **Refused** on underground and pocket maps.

## Risk and settings

| Setting | Grade | Default |
| --- | --- | --- |
| Great telescopes' research: off, a trickle, strong | 1, balance | Strong [O] |
| Rocks held back by radar (when off, they fall as the game has it) | 1 | On |
| Something may come after the odd one is answered | 3, dangerous | **On** [O], with a warning before the answer |
| A telescope's radar makes a gravship easier to find (0.195.0, with Vanilla Gravship Expanded 2) | 2, danger made likelier | **On** [A]: the radar starts off, and its button says so |

**Removing the mod** takes the telescopes, the valley and the finds with it. Research done stays.

## Cost to run

**With no telescope built: nothing.** A count of telescopes is kept, and everything below asks it first.

| Work | How often | Cost |
| --- | --- | --- |
| Pointing | Once a game hour; the drawn head eases between | One turn of the sky |
| A tape | Once a game hour a telescope | The noise already worked out for that cell, and a square root |
| The radar's search | When the storyteller picks a rock | One comparison |
| Heads drawn | Each frame in view | The sky mounts' discs and rods [code]; the bowl's floor is one still picture and one sliding arm |
| The screens | Only while open | Pulsars, rocks and the galaxy drawn into one small texture, 10 to 15 times a second |
| Saved | | Found things by number; their looks come from the seed. A few kB |

**A galaxy of speeds is the one heavy sum**: made once when its page opens, off the main thread, and thrown away when closed.

## An order of slices (agent's default)

| Slice | What | Why here |
| --- | --- | --- |
| **1. The dish and the desk** | The building, noise at high frequencies, pointing, tapes, HT1 to HT3, HT13, the sky screen, the book | Everything else stands on it |
| **2. Chemistry and the oven** | HT7, HT8, HT15, HL11 | The dish's own gift |
| **3. The bowl and pulsars** | HT4, HT5, HT17, its sliding receiver | The second shape, with the first great pictures |
| **4. Rocks** | HT10, HT11, with the mods that drop things | Radar, and the first real danger averted |
| **5. The valley** | The site and its stages, HT6, HT9, HT12 | The greatest work a colony can do |
| **6. The odd one** | HT14, with Odyssey's quests | The ending, when all three can hear it |
| **7. Others** | The remaining ties | Each small and separate |

**Pictures to buy** [A]: the dish's tower and base; the bowl with its towers; its platform and arm; the four stages of the valley, which can be one picture worked over. Seven or eight at about US$0.04 to 0.07 each, with a second try for some: **US$0.30 to
0.60 in all**. Nothing is bought before the owner says so. The dish's head is drawn by the sky mounts' own method.

## The owner's answers

Given on the Companion's Decisions page on 4 Dec 2026: **all three, then one test; half, to 2,000 points; danger may follow, on by default.** What was asked:

| Question | Options | The agent's lean |
| --- | --- | --- |
| How is it made? | All three before a first test · slice by slice · the dish only, then decide | **All three**, built in the order above and tested as one |
| How much does a great find give? | A quarter, to 1,000 points · half, to 2,000 · the whole project | **A quarter**: several a year still change the tree |
| What can come of the odd one? | Wonder and a quest; danger as a setting, off · danger may follow by default · a picture only | **Wonder and a quest** |

## Not established

- Nothing here has been run in the game. The costs are by eye, beside our own satellites and dishes.
- How much machine noise truly reaches 1.4 GHz and above is carried on from a rule given only to 250 MHz.
- Whether 25 by 25 fits the smallest space sites was not measured.
- The mods' comments were read only for those not in the owner's list. InterRim Ballistic Missile was read from its 1.6 code.

## Sources

- **Arecibo**: [Arecibo Telescope, Wikipedia](https://en.wikipedia.org/wiki/Arecibo_Telescope); [the white paper on its radar, arXiv 1907.06052](https://arxiv.org/abs/1907.06052)
- **FAST**: [arXiv 1105.3794](https://arxiv.org/abs/1105.3794) and [1210.5785](https://arxiv.org/abs/1210.5785); [Wikipedia](https://en.wikipedia.org/wiki/Five-hundred-meter_Aperture_Spherical_Telescope)
- **Parkes**: [CSIRO on Murriyang](https://www.csiro.au/en/about/facilities-collections/ATNF/Parkes-radio-telescope-Murriyang)
- **The oven**: Petroff and others, 2015, ["Identifying the source of perytons at the Parkes radio telescope", arXiv 1504.02165](https://arxiv.org/abs/1504.02165) (abstract)
- **Molecules**: McGuire, ["2021 Census of Interstellar, Circumstellar, Extragalactic, Protoplanetary Disk, and Exoplanetary Molecules", arXiv 2109.13848](https://arxiv.org/abs/2109.13848)
- **Frequencies**: [Recommendation ITU-R RA.314-11](https://www.itu.int/rec/R-REC-RA.314), "Preferred frequency bands for radio astronomical measurements below 1 THz", its table of lines
- **Pulsars**: [Pulsar, Wikipedia](https://en.wikipedia.org/wiki/Pulsar); ["Autonomous Spacecraft Navigation Based on Pulsar Timing Information", arXiv 1111.1138](https://arxiv.org/abs/1111.1138)
- **Machine noise**: Recommendation ITU-R P.372, as in [machine noise](radio-machine-noise.md)
- **A message as a picture**: [the Arecibo message, Wikipedia](https://en.wikipedia.org/wiki/Arecibo_message): 1,679 pulses, which only make sense as 73 rows of 23

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV61: a cast not meant for us, caught as the odd signal is.

**Linked from [D'thorga Genomes](../medical/genomes.md)** (29 Dec 2026, design only): GN79, a sketch: the odd signal (HT14) ending in a message that carries a genome.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): the book of telescope finds (HT8) is a paper of a kind already; RW24 would let kinds be added as data.

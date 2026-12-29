# A radioisotope generator that works where it is carried (15 Dec 2026)

**Status (23 Dec 2026):** the vehicle part (RC1 to RC8) is built, in Framework 0.707.0 ([as built](#as-built-the-vehicle-rc1-to-rc8)), and the mast's first two extras, in Signals and Society 0.488.0 ([as built](#as-built-the-mast-step-7-rc9-rc10)), with the cavity combiner the owner then asked for in Signals and Society 0.490.0; RC11, the listening post, is built, in Signals and Society 0.545.0 ([the plan](#the-listening-post-as-planned-rc11-slice-fa-s9), rows RC17 to RC24, slice `fa-s9`; [as built](#as-built-the-listening-post-rc11-rc17-to-rc24)), on the owner's go of 23 Dec 2026 ("You have permission to build afterwards too"); its one recording waits for the owner's word. RC12, the beacon, is built for convoys (Signals and Society 0.495.0). The caravan (RC14, RC15) is built, in Framework 0.708.0 ([as built](#as-built-the-caravan-rc14-rc15)); RC16 waits, as the owner chose. Rows RC1 to RC24. The owner answered all five cards the same day ([their answers](#the-owners-answers)): RC1 to RC15
are to be built as one piece of work, vehicle, then mast, then caravan; RC16 waits until after the rest. [The hand-off](rtg-carried-handoff.md) says where to begin.

**The owner's request**, 15 Dec 2026, with a picture of the relay mast at Crockett: "You should be given the option to setup an RTG of ours (provided it's in your vehicles' cargo for
instance) for various effects/boosts/etc without having to necessarily rely on an extraneous power line. What are your thoughts regarding this and do you have any ideas, suggestions, etc. of
your own?" On reading the answer: "Write down all of this, please, and give me the cards".

How to read it: **[O]** the owner's words or choice, **[A]** the agent's proposal or figure, for the owner to revise, **[C]** read in code, **[D]** from a Def, **[authored]** a figure we make
up and label, **[unverified]** from memory, with no source read. **RTG** is a radioisotope thermoelectric generator: something radioactive keeps itself hot, and thermocouples turn a little of
that heat into power. How ours are built is in [Radioisotope power](rtg.md).

## Read this first

- **The idea is good, and most of the engineering is there** [A]. Our four generators already pack up, and a packed one already powers the radar's far sites (`WattsNow`, Framework 0.447.0)
  [C: `RadarSites.cs`]. This record makes "a packed generator that does something" a general thing.
- **The gift is steady heat, not more watts** [A]. A real RTG turns about 5 to 7% of its heat into power ([rtg.md](rtg.md#what-the-real-ones-are), from Wikipedia's page): a "150 W" one sheds
  2 to 3 kW of heat all the time. That is why the people at Lia in 2001 were burned: they warmed themselves by a bare source. **So the design is built round cold, darkness and places nobody
  looks after.**
- **A relay mast needs no power, by the owner's card** (5 Dec 2026, [Power for far places](remote-power.md)): it runs on its own kit, and its ground station on its own solar panel [C:
  `GroundStations.cs`, a simplification]. **Anything an RTG adds at a mast is an extra, never a new need**, or every mast the owner already has would stop.
- **No speed or fighting boosts** [A]. A 150 W trickle cannot push a truck; calling it one would break the realism the owner cares about.
- **It goes through the one machine-systems model** ([machine systems](../machines-and-chemistry/machine-systems.md)): one input that reads what a carried generator makes, feeding the readings the vehicle already has.
  No second way for power to reach a machine.

## What is there today

| Piece | What it does now | Source |
| --- | --- | --- |
| Four generators: 150, 300, 600 and 1,200 W | Pack up; packed, they age but warm nothing and power nothing. In a vehicle's cargo one is a heavy box | [C: `CompPhobosRadioisotope.cs`] |
| The radar's far sites | Take what packed generators carried there still make | [C: `RadarSites.cs`] |
| Cracking | A capsule can crack below a third of its health and when destroyed; Mild, Realistic (default) or Harsh | [C: `RadioisotopeCapsule.cs`] |
| A vehicle's power | House battery (lead-acid or lithium), a 200 W solar panel, shore power, a power outlet, the 12-volt fridge, camp lights, frost on batteries | [house-battery.md](house-battery.md) |
| A relay mast | Needs no power. With a second radio, both share its antenna through a combiner, each sending at half its power | [D: `PhobosRadio_Data.xml`] |

Weights, from [rtg.md](rtg.md#the-four-authored-but-for-rimatomics-figure-of-120-plutonium-for-1200-w): the 150 W is 120 kg with uranium, 50 kg with plutonium; the 300 W 220 kg or 80 kg.

## The rows

### Aboard a vehicle

| Row | What | Notes |
| --- | --- | --- |
| RC1 | **One input: a steady supply from what is carried.** It reads `WattsNow` from a generator in the cradle or loose in the cargo [O: both] and gives the vehicle's charge and heat readings a watts figure and a heat figure | One number in the look the vehicle already takes every 250 ticks [A; not measured]. Nothing new saved: a packed generator already keeps its build tick and whether it cracked |
| RC2 | **An RTG cradle**, a vehicle fitting: a shielded, finned mount for one 1-by-1 generator (150 or 300 W) | By the shared rule an upgrade that shows from outside is drawn on the vehicle: **the cradle needs a picture on each vehicle that takes it**, or a mount inside a closed body that needs none. **Both work, the cradle better** [O]: loose in the cargo a generator gives power (RC3) only, and its heat goes into the cargo (RC6); the cradle adds the engine, battery and cab warmth (RC4, RC5) and the shielding (RC7) |
| RC3 | **It charges the house battery**, or the starting battery without one, night and day | Where it differs from the solar panel: night, polar winter, cloud, and a long stay parked. Both together are allowed [A] |
| RC4 | **In the cradle, it keeps the engine and batteries warm**: no frost on the batteries, no cold start; a lithium house battery can charge below freezing | The heat figure, not the watts |
| RC5 | **In the cradle, it warms the cab and the berths**: crew asleep aboard in a cold biome get no hypothermia | **In a hot biome it overheats the cab** [A]: the honest downside, and a choice to make |
| RC6 | **Loose, it warms the cargo**: water and medicine kept from freezing | Works against the 12-volt fridge; the fridge then draws more [A] |
| RC7 | **A small dose to people right beside a loose unit, and none through the cradle** [O] | Real sealed plutonium-238 gives a small real dose near it, mostly gamma and neutrons, not alpha [unverified; no figure is cited]. Our uranium fuel is a game simplification. The dose goes through the Framework's one door (`RadiationDoses`) to D'thorga Medical; without Medical, none |
| RC8 | **A wreck can crack it**: the existing crack rule, with the vehicle's hits in place of the building's. The dust lies in the cells round the wreck | Nothing new to set: the existing setting (Realistic by default) holds. **A vehicle wreck with an RTG becomes a place to clean up** |

### At a relay mast or a far site: extras, never needs

| Row | What | Notes |
| --- | --- | --- |
| RC9 | **An amplifier at the mast**, the first extra [O]: with an RTG left there, each relay radio runs a stronger amplifier, making up what it loses in the combiner, so calls reach as far as with one radio | A combiner that halves the power is a loss of about 3 dB [unverified]. **The honest alternative needs no power**: a low-loss cavity combiner, as real repeater sites use [unverified]. Both could be offered [A] |
| RC10 | **A weather station**: the mast's tile and its neighbours report real weather to home, sharpening forecasts there | Honest data: it reports what the game holds for those tiles, never dice. What a tile with no map holds is the question to answer first |
| RC11 | **A listening post**: hears raid and caravan traffic of factions within reach, an early warning | Ties into [factions that plan their attacks](../world/faction-attacks.md): what a post hears is knowledge the attacker gives away. [Planned](#the-listening-post-as-planned-rc11-slice-fa-s9) in rows RC17 to RC24 |
| RC12 | **A beacon**: convoys and aircraft near it find their way better (less lost time, a landing aid at night) | Real Soviet lighthouse RTGs did this ([rtg.md](rtg.md#what-the-real-ones-are)) |
| RC13 | **The ground station through the polar night** | Only if the ground station's own solar panel is ever made honest; today it is a simplification and never runs out, so this row does nothing yet [A] |

### In a caravan

| Row | What | Notes |
| --- | --- | --- |
| RC14 | **A warm camp at night**: fewer cold injuries on a long trip through tundra or ice | Read from the caravan's carried generators, by RC1's one input |
| RC15 | **Handhelds and radios charged on the road** | Ties into far devices (X49) in [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md) |

### Who comes for it

| Row | What | Notes |
| --- | --- | --- |
| RC16 | **People who come for an unguarded RTG**: a scavenger party heads for a mast or a far site with one; a raider may go for a parked vehicle's cradle. **A scavenger who opens a cracked one is hurt**, and a letter says so (Lia) | **Later, after the rest** [O]. Already an idea for later in [rtg.md](rtg.md#the-generators-as-built). **It follows the storyteller** as power-line cuts do (`StoryMercy`), and is honest data: only where a faction is near enough to know |

## The four questions

| | Aboard a vehicle | At a mast or site | In a caravan |
| --- | --- | --- | --- |
| **What does it let the player do?** | Stay parked for good in the cold or the dark, with warm crew and a charged battery | Add an amplifier, a weather station, a listening post or a beacon to a place nobody lives at | Cross cold land with less frostbite, with radios charged |
| **What does it stop?** | 50 to 220 kg of cargo; uranium or plutonium that is not armour or a warhead; a cool cab in a hot biome | A generator left where nobody guards it | The same weight on the pack animals or vehicles |
| **How does it change the way they play?** | A cradle is one more choice in the fittings window, against the solar panel and the fridge | Far sites become worth defending, and worth visiting | Cold routes become possible without a heater's fuel |
| **What outside notices?** | A wreck leaves dust a crew must clean; Medical's dose, if Medical is there | Factions near enough hear of it, and some come for it (RC16); the forecast and warnings at home | Nobody, by choice [A]: a caravan's camp warmth is its own |

## Risks and their settings

By the shared rule, a riskier behaviour has a setting of its own; it starts on unless its risk is high. **Each grade is the agent's proposal until the owner confirms it.**

| Behaviour | What the player can lose | Grade [A] | Setting |
| --- | --- | --- | --- |
| Hot cab in a hot biome (RC5) | Comfort, slowly, with the cab's warmth shown | Low | None: take the generator out |
| Dose beside a loose unit (RC7) | Health, slowly, and seen in Medical's readings | Moderate | Medical's own radiation settings; no new one |
| A wreck cracks it (RC8) | A generator and a clean-up | Moderate | The existing crack setting (Realistic by default) |
| People who come for it (RC16) | A whole generator at once, and perhaps a fight | **High** | **Its own setting, off at first**, when it is built (after the rest) |

## The owner's answers

All five on 15 Dec 2026, by card on the Decisions page. Every option offered is recorded; **the first in each list was the agent's lean**.

| Card | Question | Options, as put | Answer [O] |
| --- | --- | --- | --- |
| `rc-where-it-works` | A cradle fitting, or does it work from plain cargo? | A cradle fitting · Plain cargo is enough · Both, the cradle better | **Both, the cradle better**: loose, power only and its heat into the cargo; the cradle adds engine, battery and cab warmth and the shielding |
| `rc-crew-dose` | Does a loose unit give the crew a dose? | Small, and the cradle stops it · None while sealed · Small, even in the cradle | **Small, and the cradle stops it** |
| `rc-mast-extra` | Which extra at a mast comes first? | An amplifier · A weather station · A listening post · A beacon | **An amplifier** |
| `rc-scavengers` | People who come for an unguarded RTG: with this, or later? | Later, after the rest · With this, off at first · Not at all | **Later, after the rest** |
| `rc-first-slice` | What is built first? | The vehicle (RC1 to RC8) · The mast extra first · The caravan first · All of it in one piece of work | **All of it in one piece of work**: everything but RC16, in the order vehicle, mast, caravan |

Four more, asked as the work was built and answered on 15 Dec 2026, by card. Here **the agent's lean is named**, as it was not always first.

| Card | Question | Options, as put | Lean | Answer [O] |
| --- | --- | --- | --- | --- |
| `rc-cradle-picture` | Where does the cradle sit, and does it need a picture on each vehicle? | Under the body, no picture · On the vehicle, drawn on each · Inside the cargo bed, no picture | Under the body | **Under the body, no picture**: as built |
| `rc-cavity-combiner` | Should a mast also be offered a low-loss cavity combiner, which needs no power? | Not now · Offer a cavity combiner too · A cavity combiner behind research | Not now | **Offer a cavity combiner too**: built in Signals and Society 0.490.0 |
| `rc-listening-post` | How should a listening post (RC11) work? | An early raid warning · Wait for slice 3 of faction attacks · Not at all | Wait | **Wait for slice 3 of faction attacks**: built then, as a reader of a raid's stages |
| `rc-beacon` | A beacon (RC12) has nothing to act on: build what it would shorten, or drop it? | Drop it · A night landing aid only · Build way-finding first | A night landing aid | **Build way-finding first**: a design of its own, then the beacon |

Four on the listening post, asked 22 Dec 2026 and answered by card, recorded 23 Dec 2026:

| Card | Question | Options, as put | Lean | Answer [O] |
| --- | --- | --- | --- | --- |
| `rc-post-antenna` | What should a listening post at a repeater mast listen with? | The mast's own antenna · A taller antenna of its own · A long HF wire of its own | The mast's own antenna | **A taller antenna of its own, or a long HF wire of its own, as two options**, in the owner's words: "How about: * A taller antenna of its own * A long HF wire of its own So two options!" |
| `rc-post-stages` | Which stages of an enemy's plan should it tell you? | Gathering, then the quiet after it · Only the gathering · Every stage, the looking too | Gathering, then the quiet after it | **Gathering, then the quiet after it** |
| `rc-post-weakened` | Should it also hear a town that has lost many of its people? | Yes, both · No, attack plans only | Yes, both | **Yes, both** |
| `rc-post-recording` | When should its cost be recorded? | Once, after it is built · Before and after · No recording | Once, after it is built | **Once, after it is built** |

## As built: the vehicle (RC1 to RC8)

Framework 0.707.0, 15 Dec 2026. What the built code does, and where it differs from the rows above.

- **The figures in one place** [C: `CarriedRadioisotopeRule`, with its tests]: which generators fill the cradles, how warm the cargo air and the batteries are, and the dose. The vehicle's
  side is `CarriedGenerators` (one per vehicle, never saved), which reads the cargo again only when cargo comes or goes.
- **Which one goes in the cradle** [A]: the strongest 1-by-1 generator aboard that still gives anything, by its heat. More than one cradle takes the next strongest. Every other one is loose.
  A 2-by-2 one is loose, as the answer allows. There is no job to strap one in: carrying it is enough.
- **Charging** (RC3) [A]: the generator's own aged watts, at 85% to the battery. It charges the house battery (with its own taper as it fills: 0.8 for lead-acid, 0.95 for lithium,
  and a lithium battery needs above freezing), or the starting battery when there is no house battery and the engine is off.
- **Engine and battery warmth** (RC4) [A]: in the cradle, its heat holds the parked engine's coolant towards the engine heater's own target, at the engine heater's rate scaled by how hot
  the generator is (a 300 W one at full rate). **The batteries are kept up to 20 degrees**: 1.5 degrees above the air for each unit of heat, never above 20, and never cooled. So a lithium
  house battery charges below freezing, and lead-acid gets no frost, while the generator is warm enough.
- **The cab** (RC5) [A]: in the cradle, its heat goes into the cab at a new cab figure, `carriedCabHeat` 2.3. In hot country the cab grows hotter with it, as the row says: nothing turns it off
  but taking it out.
- **The cargo** (RC6) [A]: loose, each unit of heat warms the cargo air 1 degree, and the 12-volt fridge and the cargo's own temperature both read that warmed air.
- **The dose** (RC7) [A; unverified]: loose ones only, 0.0002 grays an hour for each 150 W, to everyone flesh aboard, through `RadiationDoses`; none with a cradle, none without D'thorga
  Medical. A figure made up to be small, not read from a source. **Aboard means the seats and the walk-in cabin alike** (owner's card `rtg-dose-cabin`, 16 Dec 2026, "Seats and cabin alike"; fault-read A13): the cabin's people, a closed cabin's held people included,
  take the same dose as the seated, as they count aboard for weight, air and the shared seats. No share for the distance or the bulkhead [owner's choice].
- **The wreck** (RC8) [C]: a vehicle killed (its kill, not a deconstruction) gives each generator it carried one chance to crack, by `RadioisotopeRule.CrackChance` and the capsule setting.
  It counts as a blast when the blow that killed it was one, this tick or the one before. **Realistic: one time in ten for a blast, none otherwise; Harsh: every wreck**. The dust lies round the
  generator where Vehicle Framework dropped it, which is round the wreck. **Why dice** [A]: the game holds nothing of a capsule's own flaws to decide it by; the owner chose the grades on 4 Dec 2026.
  Limit [A]: a blast is told by the hits our systems watch (a part bound to a system), so a blast that strikes only an unwatched part counts as a plain wreck.
- **The cradle fitting** [A]: 60 steel and 2 components, 45 kg, 3,000 work, Fabrication, Crafting 5; a new part, the radioisotope cradle mount, on road vehicles (vehicle standard VS21; the
  diesel shunter and the generator set are excused). **It is under the body, so nothing is drawn** [O: card `rc-cradle-picture`, "Under the body, no picture"]. Its icon is its own from
  Framework 0.713.1 [O: the owner's pick of night 33's tries, 15 Dec 2026].
- **Cost** [not measured]: one cached sum per vehicle a tick, and a cargo read only when cargo changes. Measured once the owner records, by `scripts/perf.py`.
- **Seen in play**: `vehicles.carried-charging` (cradle, loose), `vehicles.carried-dose`, `vehicles.carried-cracked` (blast, wreck).

## As built: the mast (step 7, RC9, RC10)

Signals and Society 0.488.0, 15 Dec 2026. What the built code does, and where it differs from the rows above.

- **Leaving a generator** (step 7) [C: `MastGenerators`]: a caravan of the colony's leaves packed generators at a relay mast and takes them back, by the buttons the radar
  sites had. **The radar sites' generators moved onto every mast** (one store, one set of buttons; a radar site keeps its own room, its other mods' generators and the
  name its generators were saved under, so a save keeps them). A mast holds two [A]; it takes ours only, while they still give power. Raiders who knock a mast down carry
  them off, and the letter says so; a mast cannot be taken down while it holds one.
- **The amplifier** (RC9) [C: `MastAmplifierRule`, with its tests]: with two relay radios, the combiner's loss (3 dB, from Sinclair's TJ2 and TJA2 VHF combiner sheets, 2.9
  to 3.5 dB, as the rules Def already said) is made up by driving each radio's amplifier harder. To give the antenna its full 25 W through 3 dB each radio must put out about
  twice that, 25 W more; at an amplifier's efficiency of 50% [authored; unverified] that is about 50 W of power each, **about 100 W for both**: a 150 W generator covers it. Short
  of it, each radio makes up that share of the power lost. With one radio there is no combiner, so nothing to make up, and the mast says so. The amplifier needs no kit [A]:
  the relay radios have one; the generator only lets it run harder.
- **The cavity combiner** [O: card `rc-cavity-combiner`, "Offer a cavity combiner too"; Signals and Society 0.490.0, C: `SecondRelayRadios`]: at a mast with two relay
  radios, a caravan fits a tuned cavity combiner in place of the plain one (30 steel, 4 components [authored: dearer, as cavities are large machined cans]). Each radio then
  loses **1.5 dB** in it, not 3, with no power. **The figure is a ballpark** from repeater builders: a cavity and isolator combiner loses about 1 to 1.5 dB on well spaced
  channels (KH6CQ's Ham Tip 19 build: 1.5 dB at most a leg; repeater-builder reports of about 1.6 dB with filters and isolators), and up to 3.5 dB on close channels (a
  maker's two-channel VHF sheet, 3.5 dB at 250 kHz spacing). **The two work together**: a generator there makes up what the cavity still loses, about 41 W for both radios
  rather than 100. The plain combiner stays in the cabinet, not given back [A]; nothing shows from outside.
- **The weather station** (RC10) [C: `WeatherByRadio.MastFor`]: a caravan fits it (15 steel, 2 components [authored]); it draws 5 W from the mast's generators [authored;
  unverified], before the amplifiers. Once a game day each home looks for the best placed mast upwind of it, within the reach a neighbour's readings have (25 tiles), with a
  station that runs and a way by radio from home; its readings help the forecast by the same rule as a neighbour town's (`ForecastRule.Neighbour`, scaled by how nearly
  the wind blows from mast to home). **Honest data**: a tile with no map holds no weather of its own in the game, only its climate; the forecast's own rule already says how
  much an upwind reading is worth, and the station gives exactly that, never a roll of its own.
- **RC11, the listening post, waits for slice 3 of [factions that plan their attacks](../world/faction-attacks.md)** [O: card `rc-listening-post`]: once raids have stages (scouting,
  gathering, setting off), a post in reach hears each and gives the player a chance to spoil it. It is then a small reader of those stages, not a warning system of its own.
  [The slice's hand-off](faction-attacks-slice-3-handoff.md) says so.
- **RC12, the beacon, is built for convoys** (Signals and Society 0.495.0) [O: card `rc-beacon`, "Build way-finding first"]: way-finding was designed first, in
  [a record of its own](way-finding.md), and its slice 1 made caravans lose time in the dark; the beacon, fitted at a mast and run by its generators, takes that loss away for
  a caravan of the colony's whose radio hears it ([as built](way-finding.md#as-built-slice-2-the-beacon)). Aircraft homing on it is way-finding's slice 3.
- **Cost** [not measured]: nothing each tick. A mast's generators are summed when a call works out its route (at most two); a home's weather looks at the colony's masts once
  a game day, and asks the way to the best one upwind.
- **Seen in play**: `radio.mast-generator` (amplified, one radio), `radio.mast-weather`, `radio.cavity-combiner` (with generator, alone).

## As built: the caravan (RC14, RC15)

Framework 0.708.0, 15 Dec 2026.

- **A warm camp** (RC14) [C: `CampGenerators`, `CarriedRadioisotopeRule.CampCelsius`, with its tests]: while a caravan of the colony's rests for the night, the people and
  animals in it feel the tile's air warmed by the heat of every generator it carries, through the held temperature registry (as a vehicle's cab is felt), so the
  game's own cold rules give fewer cold injuries. **Half a degree for each unit of heat** [A]: a 300 W one (a heater's heat) warms the camp about ten degrees; **at most
  fifteen degrees** however many are carried, since heat in the open goes up and away; **never above 20 degrees**, so a summer camp is no hotter. On the move, nothing:
  the game carries on as before. Those in a vehicle's closed cab feel the cab instead (part 1). The heat carried is summed once a game hour.
  Limit [A]: the registry is applied by the vehicles' Harmony postfix, so it works where Vehicle Framework is loaded; a game without it would need the postfix in the
  Framework.
- **Radios charged on the road** (RC15) [C]: far devices (X49 of [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md)) are not built, and our handheld radios hold no
  charge of their own yet, so the supply side is all there is to build: **a carried generator in a vehicle keeps the packs aboard charged** (the jump-starting booster
  pack today), as a running engine does. When X49 gives devices a carried battery, it reads the same supply (`CarriedGenerators.Supply`).
  Simplification [A]: the packs' small draw is not taken from the generator's charging of the batteries.
- **Cost** [not measured]: a camp's temperature ask is a weak-table lookup and the tile's temperature; the goods are walked once a game hour per resting caravan.
- **Seen in play**: `vehicles.camp-warmed`.

## The listening post, as planned (RC11, slice fa-s9)

**Planned 22 Dec 2026; reworked 23 Dec 2026 to the owner's four answers** ([below](#the-owners-answers)), with their go the same day: "You have permission to build afterwards too". Everything here is the agent's
proposal [A] unless marked. **The post is a small reader of a plan's stages**, as the owner chose [O: card `rc-listening-post`], never a warning system of its own.

**What the owner's save shows** [measured: autosave of 22 Dec 2026, `scripts/query-save.py plans` and `world`, distances by the kit's planet geometry]:

- **Home heard one plan of the ten that gathered.** The other nine came to nothing, or stand ready now, without the colony knowing. Why each went unheard is not recorded.
- **17 repeater masts stand, 16 to 208 tiles from home; two hold a generator** (150 W each). Three have a weather station and a beacon but no generator, so those stand idle.
- **One mast is 14 tiles from a town that gathered** (Lipusmepolis), and 42 from another that planned twice (Rekacheth).

| Row | What | Notes |
| --- | --- | --- |
| RC17 | **Two fittings, the player's choice** [O: card `rc-post-antenna`]: a **listening post with a tall antenna**, or a **listening post with a long HF wire**. A caravan fits either at a mast from its goods, by the same button and refusals as the weather station (`MastFittings`) | Tall: 50 steel, 3 components. Wire: 30 steel, 4 components [authored]. **A mast may have both** [A], as each hears what the other cannot. Never at a radar site. Each counts as a fitting at a service. **Two new saved keys**, false in an older save |
| RC18 | **Its draw: 10 W each** from the mast's generators [authored; unverified] | Fed after the weather station and before the beacon, then the amplifiers. Every extra together draws 50 W, so one 150 W generator runs them with power over. With too little it stands idle, and the mast says so. **The mast itself still needs no power** |
| RC19 | **What it hears: how busy a town's net is, never what is said** | Traffic analysis: a change in the amount of traffic can be a sign even when no word is read (Wikipedia's editors, [Chatter](https://en.wikipedia.org/wiki/Chatter_(signals_intelligence)) and [Traffic analysis](https://en.wikipedia.org/wiki/Traffic_analysis), read as search extracts). So it tells **who and where** (`PlanTold.Sender`), never the target, the cause or the size. A town with no radio is never heard |
| RC20 | **How far: the one link budget, one way**, from the town to the post, noise and jamming at the mast counted. Made out (workable or better), or nothing | One way because the post only listens, as the beacon is only heard (`MastBeacons.MarginAt`). **The tall antenna** stands 25 m up and hears VHF and UHF, so the horizon decides: with a 10 m aerial at the town and a kilometre a tile, **about 34 tiles over flat ground, 44 from small hills, 59 from large hills and 87 from a mountain** [worked out from `RadioHorizonMetres` and `SiteHeightMetres`]; a town on a taller mast or a hill is heard further. Towns past 150 tiles are not looked at, as two mountains see each other at about 148. **The HF wire** has the figures of the long wire a colony builds (-3 dBi, 6 m up, flat), and hears by the sky: far-off towns that work HF, **wherever the mast stands**, while a band is open between them. It listens round the clock, so a day's look weighs four hours of that day, six hours apart. **It is poor at a town nearby**, whose ground wave is soon lost and whose sky wave passes over: the two antennas fill each other's gap |
| RC21 | **Which stages** [O: card `rc-post-stages`]: gathering (the net far busier than usual), then the lull after it (ready) | The lull is told only by a post that heard the gathering and still makes the net out, and its words say it may mean ready or given up: Grabo's "apparent lull" ([part D](../world/faction-attacks.md#part-d-plans-you-can-find-and-spoil-fa29-to-fa36)). The first word of a plan was a quiet notice until Radio 0.610.0; since then it is the letter that says their orders were counted as far busier than usual ([the intercept desk](../signals-and-defence/signals-intelligence-slices.md#the-intercept-desk-slice-si-s3-30-dec-2026)). The lull changes its row in **Threats you know of** and the radio log, with no second notice |
| RC22 | **How word gets home**: by radio through the repeaters (`RelayNodes.BestChain`), as the weather station's readings do, to a home where somebody or a subpersona is listening (`RadioWatch.Reaches`) | No way home or nobody listening: nothing is told, and it tries again the next day. A plan gathers for three days or more, so a short gap costs little. Nothing is kept at the mast [a simplification] |
| RC23 | **One place that hears towns**: the home stations' look in `PlanSigns.Listen` and `TownLossNews`, and the posts, ask one shared place, homes first | No copy of the rule. **A post hears a weakened town too** [O: card `rc-post-weakened`], and it can later take the hunters' listening posts ([SB58](../boats-and-submarines/strategic-submarine.md), OB11) and, once `fa-s5` is built, a column passing near a mast |
| RC24 | **A way of learning of its own**, "their net heard by a listening post", in the knowledge kit | Shown in the threat's tooltip. No other store. **D'thorga Framework needs no change**: `PlanKnowledge.DayLooked` already calls once a day for every plan afoot, ready ones too |

**The four questions**:

- **Lets**: learn of an attack gathering far from home, by choosing where a mast stands and what it listens with.
- **Stops**: a generator and a caravan's trip go to it, and that generator stands unguarded.
- **Changes**: masts are placed near enemies, on high ground, and not only along the road home; and the HF wire is worth having where no hill is near an enemy.
- **What outside notices**: home, by a notice, the threats list and the radio log. **The enemy does not, by choice**: a receiver sends nothing. Raiders who knock the mast down take
  the post with it, by the existing setting.

**Risk: low** [A]. It adds, moves and resizes no raid. **No new setting**: it sits under **Enemies plan their raids**.

**Cost, stated before it is built** [not measured]: nothing each tick. Once a game day, for each plan gathering or ready (a dozen at most afoot): one link sum for each running
tall antenna within 150 tiles of its town, and up to four for each running wire (four hours of the day), stopping at the first that makes it out; then one search for a way home. A stage
already known is skipped. Once a game hour, for each weakened town whose news is not yet told (most often none): one link sum for each running post, and one search for a way home.

**The picture**: both antennas can be seen from outside, so the mast's picture on the world map shows whichever is fitted, or both, and so does the button that fits it (the shared rule: an
upgrade and the picture agree). They are composed by script from our own shipped art (the repeater mast, the telescopic mast, the long wire's tuner), so nothing is generated or paid for.

**The recording**: the owner's recording of 22 Dec 2026, 14:14, caught none of the plans' code (`perf.py callers`, `AttackPlans` and `PlanSigns`), though that day's save held four
plans afoot. A pass that runs once a game day is easily missed by a 60-second sample, so this is no proof that it is cheap. **One recording is made once it is built**, running past a day's
change with plans afoot [O: card `rc-post-recording`]; a session asks the owner first.

**What building it touches**: a new `MastListening.cs` beside `MastBeacons.cs`; `PlanSigns.cs`; the mast in `RelayNodes.cs`; the rules (`RadioDefs.cs`, `Rules.xml`); the way of learning
(`KnowledgeDefs.cs`, `Knowledge.xml`); the words; the player guide; and test rows for fitted, no power, gathering heard, the lull heard, and no way home.

**What a next game would need** [A]: the sum of which place hears which net is the radio's own. The knowledge kit it notes to is the shared part, already free of this feature.

## As built: the listening post (RC11, RC17 to RC24)

**Signals and Society 0.545.0, 23 Dec 2026.** Built as the rows say. D'thorga Framework did not change.

- **Where it lives** [C]: `MastListening.cs` holds the fitting, the reach and the mast's line, and `TownEars`, the one place that says which of the colony's
  places hears a town (homes first, then posts). `PlanSigns` asks it once a game day for each plan, `TownLossNews` once a game hour for each weakened town not
  yet told of. `ListeningPostRule.cs` is the rule for what is new to tell, with tests of its own.
- **One way** [C]: `LinkBudgetService.EvaluateOneWay` works out the town's sending and the post's hearing only, by the same sum as every other link.
- **Its antennas are Defs** [D]: `PhobosRadio_ListeningTallUnit` and `PhobosRadio_ListeningWireUnit` in `Relays.xml`, never sold, bought or built.
- **The figures** are in `Rules.xml` [authored]: both costs, 10 W, 150 tiles, four looks a day.
- **The mast's picture** follows its antennas on the world map, close up and far off, and on the buttons
  (`assets/phobos-radio/compose_listening_masts.py`).
- **The lull** is remembered by the knowledge kit's fact, so nothing new is saved for it. The only new saved things are the mast's two flags.
- **Seen in play**: `radio.mast-listening` (fitted, busy and lull by each antenna, no way home) and `radio.town-loss-news`, "by a listening post".
  Test rows 2998 to 3003.
- **Left**: the one recording [O: card `rc-post-recording`], which a session asks the owner for first.

## The agent's remaining choices, for the owner to revise

- **Only the 1-by-1 sizes go in a cradle** [A]: a 2-by-2 is 170 to 850 kg and the size of a shed; it stays a far site's generator. A 2-by-2 loose in a large cargo bed still gives power, as the answer to `rc-where-it-works` allows.
- **The mast's other extras** (RC10 weather station, RC11 listening post, RC12 beacon) come after the amplifier within the same piece of work [A], since the owner chose all of it at once.
- **Cost** [not measured]: one number in a look that already runs. Measured once built, by `scripts/perf.py`.

## Questions for the owner

None is open. The nine of 15 Dec 2026 and the four of 22 Dec 2026 are answered ([their answers](#the-owners-answers)).

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026, design only): RC19 and RC22 are built and are not changed now. Planned there: the listening post's "busy" and "quiet" would come from a ledger of real traffic, where today they are read from a plan's stage (SI1, SI28); and since Signals and Society 0.609.0 the mast's receivers pass what they hear to a home, which files it ([intercept files](../signals-and-defence/signals-intelligence-slices.md#intercept-files-slice-si-s2-30-dec-2026), SI8): still nothing is kept at the mast. RC19's "never what is said" stays true at the post; a desk may give words, by work, on the owner's answer of 29 Dec 2026 (card `si-words`).

# Work on the road: surveys, bores, test holes, depots, ambushes and trailer faults (26 Nov 2026)

**Status (26 Nov 2026):** the running survey (EM30) and the water bore (EM34) are built in D'thorga Framework 0.317.0
([as built](#as-built-framework-03170)), not yet tested in game (rows 565 to 567 of [the test pass](in-game-test-pass.md)); the
reverse-osmosis kit is built in Framework 0.318.0 and Vehicles 0.124.0 ([as built](#the-reverse-osmosis-kit-as-built-framework-03180-vehicles-01240)); the survey halt (EM31), the test hole (EM35), tipping into a depot (EM37), ambush choices (EM44) and wrecked
trailers (EM42) are built in Framework 0.322.0 ([the third round](#the-third-round-the-survey-halt-the-test-hole-tipping-ambushes-and-trailer-faults-framework-03220)),
to 586); paying ambushers is built in Framework 0.415.0 (row 1099); ground already read (EM32), the quarry halt (EM36), drop and hook (EM41), the
ambush's hits, bogging (EM43) and grit (EM39) are built in Framework 0.324.0 ([the fourth round](#the-fourth-round-read-ground-quarries-drop-and-hook-gauntlets-bogging-and-grit-framework-03240)),
to 599); the radio mast (EM33) is built in Framework 0.325.0 and Radio 0.21.0
([the radio mast](#the-radio-mast-em33-framework-03250-radio-0210)); the Fleet board's road lines, relays and crewless supply runs (EM15) are built in Framework
0.328.0 and Radio 0.22.0 ([the next round](#the-fleet-board-relays-and-supply-runs-framework-03280-radio-0220)).

Rows EM30 and EM34 of [emergent play](vehicle-emergent-play.md#h-work-on-the-road-26-nov-2026), the second round of group H after
[contracts](vehicle-contracts.md). The owner, 26 Nov 2026: "Build the running survey and water bore next", then, on the cards' options
left unpicked, "Document the other possibilities before they are lost". **This record keeps every option offered, chosen or not**, so a
later change of mind starts from the same list.

## Read this first

- **The running survey**: a Datum with its long-range kit, tuned to an ore, in a **moving** convoy, with someone of Intellectual skill
  aboard who is not driving, now and then finds a lump: the game's own long-range mineral quest, its site **moved near where the convoy
  was**. Switched on per Datum.
- **The water bore** (Dubs Bad Hygiene only): a **halted** convoy's Kelly drills a bore and fills the convoy's water tanks with
  **untreated** water, by the tile's rainfall; a desert tile is a dry hole, said before drilling. It burns fuel and **wears the drill
  bit**; a hand with Mining sets the pace.
- **The reverse-osmosis kit** (the owner's idea): an upgrade for the **water bowser and the Ullage** that makes untreated water clean, with
  its own picture. **Built after this batch.**

## The owner's answers (26 Nov 2026, by card), with every option offered

Options are listed as they were put; the chosen one is first and marked.

### The running survey: what it needs

| Option | What it meant |
| --- | --- |
| **Chosen: the long-range kit and a hand** | The Datum with its long-range upgrade, tuned to an ore as on a map, and someone with Intellectual skill aboard who is not its driver; their skill sets the pace. Switched on per Datum with a caravan button |
| Any Datum and a hand | No upgrade needed; any Datum with a non-driver hand aboard finds lumps on the move, of any ore |
| Any Datum, no hand | The console runs itself; any Datum in a moving convoy prospects |

### The running survey: where a find appears

| Option | What it meant |
| --- | --- |
| **Chosen: near the convoy** | A few tiles from where the convoy was when it found it, so the route matters. The game's own quest is made, then its site is moved there before it appears |
| Near home | Where the game puts it for a scanner at home (near the colony): simpler, but the route no longer matters |

### The water bore: what water it gives

| Option | What it meant |
| --- | --- |
| **Chosen: untreated, as a river** | Dubs Bad Hygiene's untreated water, as the tanker's river intake gives: drinkable with its risks, or treated as river water is. Yield by the tile's rainfall; a desert tile gives a dry hole the convoy can see before drilling |
| Clean groundwater | Deep bore water counts as clean, with the same yield and dry holes |

The owner added: "maybe we should offer something like a reverse-osmosis kit as an upgrade? Perhaps with its own, unique, art too?"
(below).

### The water bore: what it costs

| Option | What it meant |
| --- | --- |
| **Chosen: the drill bit wears** | Each bore wears the Kelly's drill bit a little, as drilling on a map does, so many bores mean a new bit sooner. A hand with Mining sets the pace |
| Fuel and hours only | No wear: only the time at the halt, the fuel, and a hand with Mining |

### The reverse-osmosis kit: which vehicles take it

| Option | What it meant |
| --- | --- |
| **Chosen: the water bowser and the Ullage** | Fitted to what carries water: it treats any water pumped into its tank, from a bore, a river intake or a well. It draws power while it works (an electrical load), and its membrane wears and wants replacing. One kit, drawn as a cabinet on the tank |
| The Kelly's bore head | Fitted to the drill rig: only bore water comes out clean. Narrower, but tied to the bore |
| Both, one kit | The same kit fits the bowser, the Ullage and the Kelly, each drawn where it sits |

### The reverse-osmosis kit: when

| Option | What it meant |
| --- | --- |
| **Chosen: next, after this batch** | The running survey and the water bore first (bore water untreated); then the kit as its own batch, with a paid pilot picture (OpenAI, about US$0.2 for two attempts) and a pick card for the owner |
| In this batch | All three together; the paid pilot and the owner's pick before the commit |
| Record only for now | Written into the record with its design; built when the owner says |

## The design (agent's, for the owner to revise)

### The running survey (EM30)

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Prospect while travelling: a journey can end with a lump of ore found on the way |
| **What it stops them doing** | A free survey: the hand at the console is not driving, and the Datum must carry the long-range kit and be tuned |
| **How it changes the way they play** | The route is chosen by the ground it crosses; the Datum earns a place in a trading or contract convoy |
| **What outside the thing notices** | The world map (a new site), the game's own quest window and its letter, the Datum's logbook |

- **When it works**: the convoy is moving (not resting, not stopped), the Datum's switch is on, its long-range kit is fitted and it is
  tuned to an ore, and a person of the player's aboard any of the convoy's vehicles, not in a driving seat, can do Intellectual work.
- **How fast**: the long-range mode's own figures on a map (a find about every 0.4 days of work, at least one by 0.8 days), times the
  hand's research speed, as the deployed truck's work is counted [code: `CompPhobosSurveyTruck`]. Nothing of the map's diminishing returns
  applies: each tile crossed is new ground.
- **The find**: the game's `LongRangeMineralScannerLump` quest, given the Datum's tuned ore and the colony's map as it is on a map; then
  its site, not yet on the world map, is moved to a free tile 2 to 6 tiles [A] from the convoy, near its route. A letter, as the
  deployed truck's find gives.
- **Real basis, unverified**: carborne gamma-ray spectrometry was a real prospecting method; a source is owed before the record leans on
  it.

### The water bore (EM34)

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Cross dry country without carrying all the water: a halted convoy fills its tanks from the ground |
| **What it stops them doing** | Drilling for free (fuel, bit wear, hours), and drilling where the ground is dry |
| **How it changes the way they play** | Water planning on the road, as on a real camping trip; a bowser and a Kelly travel together |
| **What outside the thing notices** | The convoy's water (drinking, washing, cooking), the Kelly's drill bit (its wear), the logbook |

- **When it works**: Dubs Bad Hygiene active; the convoy stopped on the world map (not at a settlement's own tile [A]); a Kelly in it
  with its drill parts able to work; someone with Mining skill fit to work; water tanks in the convoy with room.
- **Yield by rainfall** [A]: the tile's yearly rainfall sets litres an hour; **below 250 mm a year the hole is dry**, said on the button
  before it is pressed. The figures are the agent's: a gameplay simplification, not a hydrogeology model.
- **Its costs**: hours of drilling before the first water, then pumping while the convoy stays; the Kelly's fuel an hour; the drill
  bit's wear, as drilling on a map wears it; the hand's Mining pace (`ContractRule.Pace`'s curve) and their learning.
- **The water** is Dubs Bad Hygiene's untreated water, as the tanker's river intake gives.
- **The first of the "work at a halt" pieces**: a convoy's halt job runs at the rare look the game gives a convoy, staggered, as meal
  halts do.

### The reverse-osmosis kit: the second round of cards (26 Nov 2026, after "Build the reverse-osmosis kit next")

| Card | Chosen | Not chosen |
| --- | --- | --- |
| Where it treats | **Parked and on the road**: also while the convoy travels, on the towing vehicle's or its own alternator (a new power path on the world map) | Parked on a map only, on the electric pump's power (the grid, a power point, or the towing vehicle's battery; the Ullage its own electrics) |
| Reject water | **A quarter is lost**: of every 4 litres treated, 3 stay and 1 runs off as reject (agent's figure: the Army's pages give no recovery ratio) | Half is lost: a harsher, lower recovery, closer to small units treating very dirty water. No loss: every litre treated stays |
| The membrane | **A membrane cartridge item**: crafted at the vehicle parts bench from components and cloth, fitted by a mechanic as a service when spent; its own paid picture, made with the kit's pilot | A service from raw materials: renewed from components and cloth carried to the vehicle, no item and no extra picture. It never wears |
| Rate and draw | **The Army's light purifier**: about 470 litres an hour (the Lightweight Water Purifier's 125 US gallons an hour from fresh water), drawing 1,500 W (agent's figure: that unit runs on a 3 kW generator, and the manual gives no draw); contaminated water too | Half that at half the power: about 235 litres an hour at 750 W. A big tactical unit: about 5,700 litres an hour (the TWPS's 1,500 gallons, a vendor's figure) at a much larger draw, sensible only on the grid or the generator set |

**The sources, read 26 Nov 2026** (by a fetch of each page): the US Army's [TM 10-4610-310-14, "Theory of
Operation"](https://waterdecontamination.tpub.com/TM-10-4610-310-14/TM-10-4610-310-140059.htm) (hosted by tpub.com), for the
Lightweight Water Purifier: "a minimum rate of 125 gallons per hour from a fresh water (less than 20,000 ppm source water) and 75 gallons
per hour from a seawater"; "A 3kW Tactical Quiet Generator is used as the primary source of power supply"; ultrafiltration before reverse
osmosis. The same output figures on the Department of Defense's [Gulflink page on the LWP](https://gulflink.health.mil/water_use/water_use_refs/n32en043/lwp.htm)
(1998). The TWPS's "at least 1,500 gallons per hour from freshwater sources and 1,200 gallons per hour from seawater" is
[Aqua-Chem's own page](https://aqua-chem.com/tactical-water-purification-system/), a maker's claim. **Not given by any of them**: the
unit's own draw, its recovery (reject) ratio, and its membranes' life. Those three figures here are the agent's.

### The reverse-osmosis kit as built (Framework 0.318.0, Vehicles 0.124.0)

The design it was built from was recorded before the second round of cards: an upgrade on the water bowser and the Ullage, treating
water while fitted and powered, a wearing membrane with its own service, a cabinet drawn on the tank. As built:

| What | How (code) |
| --- | --- |
| **The node** | "Reverse-osmosis kit" on the water bowser's tree (17, 2) and, by a Dubs Bad Hygiene patch, the Ullage's (12, 17), where it needs any one of the liquid tanks as the electric pump does. Its stat `Phobos_WaterTreatment` is **470 litres an hour** (the Lightweight Water Purifier's 125 gallons); it rebuilds the vehicle's systems (`PhobosSystemsUpgrade`). It costs 25 steel, 4 components and **its first membrane cartridge** [A] |
| **Treating** | `WaterTreatment` (core): while the kit is fitted, switched on (**Treat water**, on by default), its membrane not spent, and a compartment holds untreated water (a fluid marked `treatable`, Dubs Bad Hygiene's water, above the clean level), it passes the untreated litres through `TreatmentRule`: **a quarter runs off as reject**, the rest is counted on the compartment (`treated`, saved); once all of it has passed, the compartment is clean (quality 0). New untreated water raises the quality again, and the whole compartment is treated anew [A, a simplification: quality is one number a compartment] |
| **Power, parked** | **The Ullage** draws through its own load `waterTreatment` (1,500 W at its voltage, about 62 A at 24 V; shed third with the pump; available only with the kit). **A parked bowser** draws through the grid hook-up beneath it: its conduits are now laid for the kit too, and its meter carries the pump's watts and the kit's together |
| **Power, on the road** | **A bowser in tow** draws through the towing vehicle's new tow load `trailerTreatment`, as the trailer pump does; a trailer has no look of its own off the map, so **the towing vehicle's look treats it**, map or world map. **The Ullage** treats in a caravan on its own electrics, the engine running while the convoy drives |
| **The membrane** | The water treatment system (`PhobosVehicleSystem_WaterTreatment`, Dubs folder), which runs only where the kit is fitted (a new `needsStat` on system Defs, checked in `Enabled()`, so no vehicle without the kit is ever asked for a cartridge). Its `membraneWear` rises by the litres treated, **about 50,000 a membrane** [A]; worn at 70 %, spent at 95 %, when the kit stops. A service fits a **membrane cartridge** (made at the vehicle parts bench from a component, 10 cloth and 5 chemfuel [A]) |
| **The look** | The owner's picks: the cabinet across the bowser's rear deck and on the Ullage's left frame strip, the cartridge, and the kit's icon cut from the cabinet ([the art record](../../assets/phobos-vehicles/requests/ro-kit-paid-record.md)) |

**What the power figures mean in play** [I]: 1,500 W is about 62 A at 24 volts, so the Ullage's 100 A alternator carries the kit and its
40 A pump together only just; with the engine off, the battery goes flat in about an hour and a half. On a 12-volt tow vehicle the kit
draws about 125 A, and it is shed first, with the trailer pump, when the charging cannot keep up. A big treatment is a job for the grid, or for
the road.

**What outside notices**: the colony's and the caravan's drinking water (Dubs Bad Hygiene reads the quality when anyone drinks), the
grid's power, the towing vehicle's electrics and battery, the mechanics (the membrane's service), the crafters (the cartridge).

**Risk (agent's grade): low.** It changes nothing it is not switched to; a flat battery is the load-shedding the electrics already have.

## As built (Framework 0.317.0)

What differs from the design above, or was settled while building:

- **The running survey's state is the Datum's own** (`CompPhobosSurveyTruck`: its switch and its days towards a find, saved); a world
  component (`WorldComponent_PhobosRoadWork`) steps every player convoy a tenth of a game hour, only while Vehicle Framework's own pather
  says it is moving. The find is `RoadWork.FindOnTheRoad`: the game's quest, made with the colony's map standing in, then its not yet
  spawned site moved with `TileFinder.TryFindNewSiteTile` to 2 to 6 tiles from the convoy [A]. The quest's own text may still speak as
  if from the colony [I]. **No colony map, no find** (the game's quest needs one).
- **The running survey's buttons**: Survey on the road (a switch) and the truck's own ore button, on the Datum in a caravan with the
  long-range kit fitted. The switch borrows the long-range button's picture until its own is drawn.
- **The water bore is `RoadWork`'s bore job** (`RoadBore`, saved with the world): drilling to `BoreRule.DrillHours` (8 [A]) at the
  Mining hand's pace (`ContractRule.Pace`), by day only; then pumping, day and night, `BoreRule.LitresPerHour` by the tile's rainfall
  (0.8 L an hour a millimetre above 250, at most 1,000 L an hour [A]: a gameplay simplification, not hydrogeology), until the convoy's
  water tanks are full. It ends when the convoy drives on or the player stops it; what holds it up is said once.
- **A correction to the card**: the bit-wear option said a bore wears the bit "as drilling on a map does". On a map the bit wears only in
  overdrive [code: `CompPhobosRigWork.RunOverdrive`]. So the bore has its own rate: **0.25 health an hour of drilling** [A], about a dozen
  bores from a new 25-health bit. A wrecked bit refuses the bore.
- **Fuel**: 0.6 an hour of the Kelly's own tank, drilling or pumping [A], as its water bore contract.
- **Filling**: caravan water's source (Dubs Bad Hygiene's tie-in) gained `PutUntreated` and `Room`: every compartment already set to
  water, then each crew water tank aboard, at Dubs' untreated level, as the river intake fills. A compartment never set to water is
  left alone [A].
- **Not at another faction's settlement** [A]: that is the settlement's ground.
- **The bore button** borrows the water drop's picture until its own is drawn. **Owed**: both buttons' own icons, for the local night run.
  **Queued for night 16** (the owner, 26 Nov 2026: "Add the local GPU icons to the queue for later tonight when I'm asleep, so it doesn't
  get lost"), with the three new buttons below: `assets/vehicle-systems/requests/night-16-road-icons.json`.
- **Logbook**: "Found ... on the road" on the Datum, "Drilled a water bore ... of water" on the Kelly.

## The third round: the survey halt, the test hole, tipping, ambushes and trailer faults (Framework 0.322.0)

The owner, 26 Nov 2026: "build EM31, EM37, EM35, EM44, and EM42 next, please". No cards were asked for this round: the owner's earlier
answers (EM35's insects, EM44's roll, EM42's "warn, then allow") are kept, and **everything else here is the agent's, for the owner to
revise** (the open choices are in `config/decisions.json`). of [the test pass](in-game-test-pass.md)).

### The third round: read this first

- **The settings**, in D'thorga Framework's vehicle settings, Camps section: **Choose how to meet an ambush** (on), **Trailers on wrecked
  gear crawl** (on), **Insects in test holes** (off, the owner's card: high risk).
- **The survey halt and the test hole go together**: the Datum reads a tile first; only then can the Kelly prove it. **A tile is read
  once and proved once**: the ground does not change.
- **The ambush choice comes only to a convoy on the move.** A convoy camped for the night, or stopped, is caught standing and fights,
  as the game has it.
- **Simplification:** a tile's reading is not the ore a map opened there would scatter: the game makes a map's deep ore only when the map
  is made. Making the two agree is EM32's work, still to come.

### The shared piece: halt jobs

The bore's code became the shape every halt job shares (`RoadHaltJob`): a convoy's vehicle, a refusal that says why it cannot start or go
on, a step of work a tenth of a game hour, and one ending (the convoy drives on, the player stops it, or it finishes). **One job per
vehicle at a time**; the Datum and the Kelly may work at the same halt. The bore keeps its saved keys and its own list, so a save made
with Framework 0.317.0 to 0.321.0 loads with its bores in place.

### The survey halt (EM31)

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Decide whether a tile is worth the Kelly, and whether a bore will come up dry, before spending a day on it |
| **What it stops them doing** | Reading a tile twice for more: the reading is fixed for the tile |
| **How it changes the way they play** | A survey becomes a stop the convoy plans for, and the Datum and the Kelly travel together |
| **What outside the thing notices** | The test hole (needs it); the caravan's inspect pane (the reading stays shown on that tile); the logbook |

- **The button**: **Survey halt** on any Datum in a convoy (no kit needed: it is the deployed truck's own deep console). Greyed with its
  reason when the convoy moves, is at someone's settlement, has nobody able in Intellectual work, the truck is out of fuel, or the tile is
  read already (the reading is shown).
- **The work**: 6 hours [A] at the console at the plain pace, by day only, at the hand's research speed times the truck's scan rate, as
  the deployed truck counts its work; the hand learns Intellectual at the truck's own rate. The console idles the engine at its set-up
  rate (8 fuel a day, the Def's).
- **The reading** [A]: the tile's deep ore, picked by the game's own deep commonality and sized within the game's own lump range and
  units a cell, from a value fixed for the tile (the same tile always reads the same); no bedrock, no ore. With Dubs Bad Hygiene, what a
  water bore would give, or that it would come up dry.

### The test hole (EM35)

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Bring home a sample of a find without a drilling camp |
| **What it stops them doing** | A free yield: a day's drilling, fuel, bit wear, and with the setting on the game's insects |
| **How it changes the way they play** | A find is worth a detour; the Kelly earns its place in a convoy |
| **What outside the thing notices** | The convoy's cargo (the tipper's hold first); the game's insects; the logbook |

- **The button**: **Drill a test hole** on the Kelly, beside the water bore's. It needs this tile read with an ore; refused, with why,
  for no reading, no ore, a tile already proved, an ore the rig only pipes (chemfuel), a wrecked bit, no Mining hand, or no fuel.
- **The work**: 12 hours of drilling [A] at the plain pace, by day, at the Mining hand's pace, with the bore's fuel (0.6 an hour) and bit
  wear (0.25 health an hour) [A].
- **The yield**: 4 portions of the read ore (the game's own portion size) with the insects' setting on, **3 with it off** (the owner's
  card: "a little less"), never more than the tile holds [A]. Into the tipper's hold if the convoy has one, otherwise the convoy's cargo.
- **The insects** (setting off by default): the game's deep drill rule, rolled as the rig rolls it on a map: the storyteller's own mean
  time between infestations a drill, its difficulty factor, and the rig's own threat points (30 to 60 % of the threat points, 200 to
  1,000). A convoy has no map, so the insects open an encounter map round it, as an ambush does; the hole's yield is lost.

### Tip the load into a depot (EM37)

- **The button**: **Tip the load here** on the Talus in a convoy: everything in its hold goes into the depot on the tile, made if there
  is none. Refused, with why, for an empty hold or anything the depot itself refuses (a moving convoy, another place on the tile, ground
  that takes no depot).
- **Why it is worth a button**: the depot window could already leave items one by one; this is one press, and a lighter truck climbs
  faster, as the drivetrain moves the real mass. The depot window takes it back out.

### Ambushes: fight, drive through or turn back (EM44)

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Run a gauntlet with armour and speed, or fall back from a fight they cannot win |
| **What it stops them doing** | A certain escape: a way out is a roll, and a failed one is the ambush |
| **How it changes the way they play** | Armour kits and speed matter before a fight, not only in it |
| **What outside the thing notices** | The ambushers (no fight, or theirs); the convoy (held after turning back); the logbook |

- **When**: the game's ambush (any faction's, or a manhunting pack) on a convoy of the player's vehicles **that is moving** [A: a moving
  convoy sees it coming; one at a halt is caught standing]. The game stops for a window with three choices; like the game's own
  choice windows, it closes only by a choice.
- **Fight**: the game's own ambush, unchanged.
- **The named roll, "drive through or turn back"** (the owner's card: one named roll, shaped by state): its odds are shown on each
  choice. **Drive through**: 35 % [A], plus up to 30 % for armour and up to 25 % for speed. **Turn back**: 55 % [A], plus up to 15 % for
  armour and up to 20 % for speed. Never under 5 % or over 90 %. **Speed**: the convoy's own pace on the world map, from walking pace
  (nothing) to three times it (all) [A]. **Armour**: the vehicles' mean outer armour against sharp hits, Vehicle Framework's own ratings
  with upgrades, full at 1.0 without Combat Extended and 10 mm with it [A]. **Any vehicle that cannot move rules both out.**
- **Getting through**: the convoy goes on its way. **Turning back**: it stops and waits **4 hours** [A] for the road to clear (its
  vehicles refuse to move, and the inspect pane counts it down), keeping its route, and drives on by itself when the wait ends
  (Framework 0.398.1). **A failed roll**: the game's ambush.
- **Cost to run**: nothing until an ambush; the convoy's move check looks at the wait list only while a convoy waits.

**Paying them** (Framework 0.415.0 [O]: "All four, please", 3 Dec 2026, [the whole look](archive/radio-help-and-favours.md#the-other-letters-and-windows-3-dec-2026);
row 1099). A fourth choice, when the ambushers are people:

- **The price** is what raiders at home want by radio: 3 silver for each point of the ambush's strength, in 50s, at least 200 [A]. It comes from
  the silver the convoy carries, its towed trailers' too. No radio is needed: they are within shouting distance.
- **The second named roll, "they take the silver"** [A]: 25%, and 35% for each point of the best speaker's negotiation ability, never under
  5% or over 95%: the same rule as the radio's, now one (`ParleyRule`, in the Framework). Refused, no silver is lost.
- **It works for a convoy that cannot drive away**, which until then could only fight. With nobody aboard to speak, or too little silver, the
  choice is greyed out and says so.
- **What it lets and stops**: silver buys a way past a fight the convoy would lose; it stops nothing. **It changes** what a convoy
  carries: silver on the road is worth something besides trade. **Who notices**: the ambushers, the logbook. **Risk: none** beyond the
  ambush's own; it follows the same setting.
- **Other factions' convoys** are still not asked, and ambushers never pay the player.

**A fault found on the way:** the game chooses who lies in wait only as it makes them, after the window was shown, so the window called
every ambush one of wild animals. Our window now asks the game's own chooser first, and the ambush that follows is held to that faction.

### A trailer on wrecked gear (EM42)

- **Coupling** a trailer whose running gear has a destroyed part (a part that feeds its speed) is allowed, with a plain warning first
  (the owner's card: "warn, then allow", as EM29's unwise orders).
- **Once one is behind a vehicle**, on a map or on the road, the driver is told once ("being dragged at a crawl"), and the logbook
  says so. With **Trailers on wrecked gear crawl** on, the front vehicle keeps **a quarter of its speed** [A], and every damaged
  running part of the wreck **loses 2 % of its full health an hour** it is dragged [A], so a worn tyre beside a wrecked axle goes
  too. The way out is the player's: repair it, carry on slowly, or leave it at a depot (the depot window already takes towed trailers).
- **Read on the front vehicle's rare tick** for its whole line, so a wreck two trailers back counts once.

### Other factions

The halt jobs, the reading and tipping are the player's convoys' own. **An ambush on another faction's convoy** is not asked about: the
choice is for the player's vehicles. **A captured trailer on wrecked gear** crawls like any of the player's. Raiders bring no trailers
(EM7), so nothing else changes for them.

## The fourth round: read ground, quarries, drop and hook, gauntlets, bogging and grit (Framework 0.324.0)

The owner, 26 Nov 2026, on the agent's next candidates: "let's do all of the candidates except for EM38", after answering the Decisions
page: a moving convoy only for the ambush choice (as built), **"Some hits on the way"** for driving through, and **"Yes, as EM32 later"**
for a reading deciding a map's ore. On bogging, by card: **its own or a mate's winch, a tow by another vehicle, a load of Talus stone,
and waiting for the ground to dry** all free a stuck vehicle. Everything else here is the agent's, for the owner to revise. EM33, the
radio mast, is its own round, below.

### The fourth round: read this first

- **One new setting**, Camps section: **Heavy vehicles bog on soft ground** (on: moderate risk, as the record of 26 Nov 2026 graded it).
- **Bogging is state, never a roll**: a heavy vehicle sinks a measured amount on each soft tile and sticks at a whole measure, so the
  ground and the load say when it is coming.
- **The fourth round's buttons borrow pictures** until night 16 draws theirs (queued with the first five).

### Ground already read (EM32)

- **A map made on a read tile** gets the read ore as one lump of about the read size (the read units over the game's units a cell),
  laid once by a map component when the map first starts, with the game's own placement rules (the survey truck's find's, now one helper,
  `DeepLumps`). A map already open when the tile was read gets it the next time it loads. The deep ore shows without a scanner on any map
  whose tile carries a reading with an ore: the same postfix that counts a set-up survey truck as a scanner (one set look-up).

### The quarry halt (EM36)

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Make stone where there is none: for a camp, a contract, grit, or freeing a stuck truck |
| **What it stops them doing** | Free stone: a day's drilling, fuel, bit wear, and only with the hammer |
| **How it changes the way they play** | The Kelly and the Talus work as a pair on the road; hills are worth stopping on |
| **What outside the thing notices** | The convoy's cargo (the tipper first); the logbook |

- **The button**: **Quarry stone** on the Kelly. Refused, with why, without a bit made for rock (read by its effect: the bit's factor on
  stone above 1, which the RC hammer's 1.5 is), with no natural rock on the tile, or when the convoy can carry no more.
- **The rate** [A]: 2 chunks an hour at the plain pace, times the bit's stone factor, times the ground: a half on flat land, three
  quarters on small hills, all on large hills, a quarter more in mountains. By day, at the Mining hand's pace, with the bore's fuel and bit
  wear. The tile's first natural rock gives the chunk.

### Drop and hook (EM41)

- **Hook up from the depot**, on any vehicle of a stopped convoy with a free hitch, at a depot holding a trailer: a menu of its trailers,
  each refused with its reason (the hitch's own: what it already tows, a broken drawbar, the couplings). The trailer goes straight onto the
  hitch's off-map holder, as a trailer towed off a map rides, so it is towed from there with no visit to the depot's map. Trailers only:
  a vehicle that drives itself is still driven away from the depot's map.

### The gauntlet: hits when driving through (the owner's answer)

- **Three hits on each vehicle** [A], each on one of its outer parts, each 12 damage [A], **three quarters of it turned away by full
  armour** [A] (the same armour measure as the odds). Which part a hit lands on is where the shot fell, not a second roll of the outcome.
  The message counts the hits.

### Bogging (EM43)

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Choose a route by the ground; carry stone, or a winch truck, for the wet country |
| **What it stops them doing** | Driving 20 t anywhere in the wet |
| **How it changes the way they play** | The Kelly's weight becomes a route decision; the winch earns its place on the road |
| **What outside the thing notices** | The convoy (stopped and counting down); the logbook; the stone in its cargo |

- **Soft ground** [A]: the world map has no mud, so a tile's softness is its swampiness (from 0.5) or, on flat land and small hills, its
  yearly rain from 1,400 mm (fully soft at 2,800 mm). **Frozen ground (the season's temperature at the tile at or below 0 C) and large
  hills or mountains are firm.**
- **Sinking** [A]: a vehicle under 12 t laden never sinks; above, it sinks (laden mass - 12 t) / 24 t of a measure on a fully soft tile,
  scaled by the softness, a quarter of that on tracks. At a whole measure it sticks and starts again from nothing: a 20 t truck about
  every third fully soft tile, a 36 t one every tile. Aircraft never sink. Looked at once a tile, for the convoy and what it tows.
- **Getting out** (the owner's card): the fastest the convoy has, chosen for the player: **a winch truck** (any vehicle whose fitting
  grants the winch, the stuck one included) about 1.5 hours [A]; **another vehicle with a hitch** about 3 hours [A]; otherwise **waiting
  for the ground to firm up**, about 24 hours [A] (the world map has no weather to dry it, so this is a fixed wait, a simplification).
  **Lay stone under the wheels**, on the stuck vehicle, uses 10 stone chunks [A] from the convoy's cargo, towed trailers too, and frees it
  at once. The convoy's wait shares the ambush's (its vehicles refuse to move, the line counts down), with its cause saved;
  it keeps its route and drives on by itself when freed (Framework 0.398.1). The ground is looked at only on a tile the convoy drives
  onto: the first look at a convoy, after a load or as it sets off, only notes the tile it stands on.

### Grit on snow (EM39)

- **Spread grit**, a switch on the Talus in a convoy: on each tile the moving convoy reaches with any winter on it (Vehicle Framework's
  own winter share), 2 stone chunks [A] from the convoy's cargo grit it for **5 days** [A]. **A gritted tile's winter cost is a quarter of
  what it was for every vehicle of the player's** [A], through three postfixes on Vehicle Framework's winter path costs (one set look-up
  while any grit lies; none otherwise). Out of stone, the switch goes off and says so.

### Other factions, the fourth round

Raiders bring no convoys onto the world map, so none of this touches them. Grit eases the player's vehicles' path costs only: Vehicle
Framework asks the same costs for any vehicle, so another faction's vehicle caravan crossing a gritted tile would go easier too [I].

## The radio mast (EM33; Framework 0.325.0, Radio 0.21.0)

The owner, 26 Nov 2026, by card: a convoy in reach of home gets **both** an airdrop talked in and an early ambush warning. On how far a
world tile is, the owner asked "What does the literature on the Internet say?". **No source gives one**: the RimWorld wiki has none, and
the Ludeon forum's planet-size thread refuses automated reading. The project had already decided **about 30 km** (owner, 18 Nov 2026,
[world elevation](world-elevation-and-descents.md#how-big-a-tile-is): our vehicles' speed and an Earth-sized planet agree). The agent
first offered 7 km from a miscount of the game's tiles, then corrected it. At 30 km a tile, VHF from a 10 m mast reaches about 26 km, so a
convoy could never be in reach off home's own tile. Asked whether 30 km was an assumption (it is an estimate: the game never says), the
owner: **"We'll have to make adjustments for the sake of gameplay. Sometimes it's not always about realism but more about gameplay."**
The agent offered 7 km (the walker's anchor); the owner went further: **"I'd even treat it as 1 tile = 1 km for the sake of radios."**
So **the radio counts a tile as 1 km** for reach between tiles, a gameplay choice; the world stays about 30 km for everything else. This is the radio's first step into its phase 2, on the owner's cards.

| Option offered (26 Nov 2026) | Chosen |
| --- | --- |
| HF near-vertical skywave, keeping 30 km (the agent's lean) | No |
| A shared tile-size setting, VHF now | No |
| The radio alone uses 7 km | Taken further by the owner: **1 km a tile** |
| VHF as written at 30 km (home tile only); VHF plus relays; records only | No |

### How it works

- **The reach**: D'thorga Framework asks (`ConvoyRadio`), the Radio Framework's vehicle tie-in answers (`ConvoyReachSource`), so without
  the Radio Framework a convoy is never in reach and nothing shows. The convoy's best fitted vehicle radio (the remote control kit's) is
  one end, its aerial at the fitting's 3 m or a Datum's 10 m mast [A]; each powered station on each home map, through each of its
  aerials, is the other. **One link budget**: `LinkBudgetService.EvaluateWorld`, free space over the distance between the tiles at 1 km a
  tile, both directions, on the best shared band, and **nothing past the radio horizon** of the two aerials, 4.12 (sqrt h1 + sqrt h2) km
  (the four-thirds Earth line of sight; past it a 200 dB loss [A] closes nothing). No walls, hills, tile heights or local noise between
  tiles: simplifications. The best link decides.
- **What the figures give**: a 3 m fitting to a 10 m home mast, 20 km (about 20 tiles); a 10 m mast to a 10 m mast, 26 km (about 26
  tiles).
- **The mast** (Raise the mast, on the Datum, with the Radio Framework): a halt job with no work to finish, standing until the convoy
  drives on or the player lowers it; refused with no radio in the convoy.
- **The warning**: a convoy in reach when an ambush comes gets 10 points [A] on each way out, within the same 5 to 90 % limits, said in the
  ambush window.
- **The drop**: choosing where an aircraft that can drop flies, a convoy of the player's is a target: **Airdrop to** it in reach
  (`AirdropDestination.Convoy`); out of reach the option refuses, saying why. On arrival, if the convoy is still on the tile, people,
  vehicles and cargo join it; if it has moved on, the drop lands on the tile as any other. The aircraft flies home as after any drop.

### Cost (the radio's first rule)

- **Asked, never running**: a convoy's reach is worked out only when something asks (its inspect line, an ambush, an aircraft's targets),
  at most once a tenth of a game hour for each convoy, kept between. Each ask: one budget for each home station's aerial on each shared
  band (a handful). **No map is walked; nothing ticks on its own.** Not yet measured: a recording before and after, on the owner's colony
  with the owner's go, is owed by the radio's rules.

### Other factions

Only the player's convoys and stations take part; raiders bring no convoys onto the world map.

## The Fleet board, relays and supply runs (Framework 0.328.0, Radio 0.22.0)

The owner, 26 Nov 2026: "Do the Fleet board, relays, and crewless supply runs", and by card: **relays from parked radio vehicles and a
relay mast built on a tile**; for a crewless run, **a setting** between radio reach all the way and only to set off and at stops, and
**another** for what it does out of reach (hold, carry on, turn back); **what it does at a stop, chosen per stop**. The owner also said
another session (radio-autonomy) is formalising relays; it asked that relays be hops through the one link budget, the chain in the Radio
Framework's core, sources behind a registry, relaying gated in one place, and a node's height one figure; its record is
[radio advice and relays](radio-advice-and-relays.md), with the owner's relay cards (a repeater between tiles, all four kinds of relay
site, hilltops by hilliness, plane-earth fading). Built to that, but for home stations and outposts as relays. Every figure is the agent's.

| Option offered (26 Nov 2026) | Chosen |
| --- | --- |
| Relays: parked radio vehicles (the agent's lean); a relay mast on a tile; home stations only | **The first two** |
| A crewless run's radio: all the way (lean); only to set off and at stops; none | **A setting for the first two** (default: all the way, agent's) |
| Out of reach: hold (lean); carry on; turn back | **A setting for all three** (default: hold, agent's) |
| At a stop: chosen per stop (lean); colonists by hand; always deliver | **Chosen per stop** |

### The Fleet board on the road

- A convoy's row says what each vehicle does from the road work (`RoadWork.FleetDoing`): its halt job (or what holds it up), stuck in soft
  ground with the time left, waiting after an ambush, spreading grit, surveying as it drives, or its supply run. Its needs: a way out of
  soft ground, or what holds its job up. The detail pane adds the convoy's radio reach and the ground it stands on. Read only while the
  board is open, as the rest of it.

### Relays (Radio 0.22.0)

- **The chain** (`RelayRule`, game-free, tested): the start, the relays, and home's station ends as targets; every hop through
  `EvaluateWorld`; the chain whose worst hop has the most to spare, in at most `maxRelayHops` (3 [A], radio-autonomy's lean) hops. A
  target is never passed through.
- **The relays** (`RelayNodes`, a registry): relay masts (Radio core); the vehicles tie-in adds every convoy of the player's standing
  still with a fitted radio (its aerial on a Datum's mast when one is up) and every radio-fitted vehicle at a depot. A convoy never relays
  its own call. **One gate** (`RelayNodes.CanRelay`): a node relays if its source declares a repeater (a vehicle with the **repeater kit**
  fitted and powered; a mast always) or its radio's `relays` is set (false by default: the owner's card, a relay between tiles needs a
  repeater). The kit (`RepeaterKit.xml`, in the Radio Framework's vehicle folder): 15 steel, 2 components, 8 kg, 1 A, after remote-
  controlled vehicles [A], in a **repeater bay** appended to every land vehicle (Loadouts_Default.xml).
- **Hilltops and plane earth** (the owner's cards): each node's tile lifts its aerial by its hilliness (flat 0, small hills 30 m, large
  100 m, mountains 300 m: radio-autonomy's figures [A]), for the horizon and the path loss; between tiles the path loss is the greater of
  free space and plane earth (40 log d - 20 log h1 h2), still cut at the horizon, so margin bands can now show between tiles.
- **The relay mast**: a world site holding one relay radio (VHF, 25 W, on a 10 m mast [A]), put up by a stopped convoy with a radio for 60
  steel and 4 components [A] from its cargo, at once [A]; one to a tile; taken down from its own button. No power, weather or wear [A].
- **Limits of this slice**: no channel capacity at relays (a repeater would hold two); home stations and outposts as relays, which the
  owner chose too, are not built.

### Crewless supply runs (EM15)

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Keep depots and outposts stocked without sending a colonist's caravan each time |
| **What it stops them doing** | A free supply net: fuel, a route kit, radio reach and relays, and a truck exposed on the road |
| **How it changes the way they play** | Depots become standing stores on a schedule; relays decide how far the net stretches |
| **What outside the thing notices** | The depots it fills and empties; the colonies it enters; the world map's caravan events, which can find an empty truck |

- **Who has it**: every land vehicle that can take the route kit (`CompPhobosSupplyRun`, added at start-up beside the route comp).
- **Stops** (up to the rounds' eight, `RoundRule` shared): depots, open tiles and the player's colonies; not other factions' towns. Each
  waits its time (none to a day) and **delivers** (its whole cargo into the depot on the tile, made if none, or onto the ground beside it
  on a colony's map), **fetches** (a depot's goods it can carry; not on a map, where colonists load it), or **only waits**.
- **Driving**: with a driver aboard the driver drives; with nobody, the route kit, if fitted and powered (`RouteControl.KitWorks`), and the
  crew check answers yes for it (`RemoteControlOperatorsPatch`), as for a crewless aircraft round. **Leaving a colony's map is at once
  from where it stands**, as a convoy of its own (Vehicle Framework's `ExitMapAndCreateVehicleCaravan`) [A: a simplification]; **at a
  colony it enters at the map's edge** (`CaravanEnterMapUtility`) and waits there. It runs alone: a convoy it is part of waits.
- **Radio** (with the Radio Framework, crewless only): it sets off only in reach (both settings); **All the way**, it is looked at a few
  times a game hour while it drives, and out of reach it **holds** (and drives on when reach is back), **carries on**, or **turns back** to
  the stop it last left. Without the Radio Framework a crewless run needs no radio, as a crewless aircraft round needs none.
- **Cost**: nothing while no run runs. A run on a map: a look every 250 ticks; on the world map, one world component walking the player's
  convoys every 250 ticks, and for a crewless run all the way, one reach ask (itself cached a tenth of an hour).

## Supply runs, round two (Framework 0.332.0)

The owner, 27 Nov 2026: "1, 2, 3, and 4", the second of road-work-four's suggestions being the two simplifications 0.328.0 had left in
supply runs; by card, **with a loading list it leaves once loaded, or when its time is up** ("Loaded, or time up").

- **It drives to the map's edge**: leaving a colony's map, the truck takes Vehicle Framework's own exit spot
  (`CellFinderExtended.TryFindBestExitSpot`) and drives there through D'thorga Framework's errand driving (`VehicleAutoDrive`: the
  engine, the crew check, the ordered drive), looked at every second; at the edge it becomes a convoy as before. With nobody aboard, the
  crew check answers yes for the run (`RemoteControlOperatorsPatch`). Stopping the run halts the drive. A map with no way to the edge
  makes it wait and say so. (Vehicle Framework turns a vehicle reaching a colony map's edge into nothing by itself: a home map has no
  exit cells, so it is our errand that leaves.)
- **A loading list at a colony stop** (`SupplyStop.load`): kinds of thing and how many, set in a window from the stop's menu with
  preset buttons (10 and 100), listing what the colony has counted. On arrival it asks colonists to load the list less what it carries,
  from what lies unforbidden on the map, through Vehicle Framework's own loading (`cargoToLoad` and the "load vehicle" lister, as its
  cargo window sets them), so haulers carry it in by the game's work priorities. It leaves once nothing is left to load, or when its
  wait is up with part of it, and says which. It stands where it entered, at the map's edge: haulers walk there.
- **What it stops**: a colony short of the listed things sends a truck out part-loaded; a list longer than the wait goes unfinished.
- **Cost**: a look every 250 ticks at a stop (every 60 while driving out); the list is built once on arrival from the map's lister.

## Supply runs, round three (Framework 0.335.0)

The owner, 27 Nov 2026: "1, 2, and 4", the second being the truck parking near the stockpile at a colony; by card **"Your spot, else near
its list"**.

- **It parks to be loaded**: entering a colony stop, it drives (as an errand, `VehicleAutoDrive`) to the player's spot for that stop
  (`SupplyStop.parkCell`, set from the stop's menu with **Where it parks here**), else beside the nearest unforbidden stack of the first
  thing on its loading list that the colony has, else, delivering, beside the nearest stockpile cell; room for it is found by Vehicle
  Framework's own tests, ring by ring out to 8 [A]. Only then does its stop begin (delivery, loading, waiting). Refused, blocked or stuck
  three times [A], it parks where it stands.

## Leaving a map (Framework 0.694.1)

The owner, 15 Dec 2026: "Vehicles, especially ones being driven (semi-)automatically over radio link, need to be more flexible about how
they leave the map", after a tractor on a supply run, driven over a radio link with a cultivator hitched, kept waiting with "it could not
find a way off the map". The save showed it parked at its home stop 6 cells from the south edge, on open soil, its wait over. Round two's
departure took one spot from Vehicle Framework's random search and gave up when that, or the drive there, said no, with one message for all
of them. Which step failed for the tractor could not be read from the save or the log; the new departure has a way past each.

- **The way out is one service** (`VehicleMapExit`, its figures in `MapExitRule`), in this order:
  1. **Already at an edge, it leaves from where it stands**: its centre within its own length [A] of the line Vehicle Framework keeps a
     vehicle's centre to (its padding, `PadForHitbox`), with every cell straight out to the edge drivable by Vehicle Framework's own test.
     That is the allowance a vehicle driving to its exit already had on arriving there; the tractor, at 6 cells with a padding of 4, leaves.
  2. **Vehicle Framework's own pick**, as before.
  3. **A wider search**: every side, the nearest first, a place every 4 cells [A] along it, nearest first, at most 12 tested a side [A],
     each with the tests Vehicle Framework's caravan window makes of an exit spot (not fogged, the vehicle fits, it can reach it). One
     region search first says whether any edge can be reached at all.
- **A drive that fails tries another way**: one that ends short of the edge, or is refused, sets that place aside and takes the next, up
  to 4 [A]; then it waits, says so, and tries afresh at its next look.
- **It says which step failed**: no way to any edge for a vehicle its size (walls, doors, fences or water); an edge in reach but no stretch
  open and wide enough; the engine would not start; it could not set off; every way tried; or, at the edge, no setting out onto the world
  map.
- **A town's truck leaving our map uses it too**: it used a raw edge cell, which a wide truck can never reach, as Vehicle Framework keeps it
  a padding in, and only counted itself out within a cell of the edge, so it stood an hour and then left where it was.
- **What it lets the player do**: send a crewless or crewed vehicle off from wherever a vehicle its size can reach an edge, and from close
  to an edge without a drive. **What it stops**: nothing new; a vehicle with no way out still waits, now saying why. **How it changes
  play**: the message points at what to clear. **What outside it notices**: the player, through the message, and the world map, which gets
  the convoy; a town's truck leaves by the edge instead of vanishing where it stood.
- **Other factions**: the service reads nothing of the faction; the town's truck is the first other faction's vehicle to use it.
- **Risk**: none to the player's things or people, so no setting.
- **Cost**: nothing while no vehicle leaves. Each departure: one region search and up to 12 reach tests a side, once; while driving out, a
  look at about 10 cells every second.
- **Not covered**: Vehicle Framework's own caravan window keeps its own exit search; a crewless vehicle in it is still the open step 10c of
  the autonomous vehicles' record.

## Who chose what

- **Owner (26 Nov 2026):** the batch; the six answers above; the reverse-osmosis kit's idea, its vehicles and its timing; documenting
  every option; the third round's five rows; the test hole's insects off; one named roll for ambushes; warn, then allow, for wrecked
  trailers; the five icons queued for night 16; the fourth round's rows and its three answers (moving convoys only, some hits on the
  way, a reading decides a map's ore); bogging's four ways out; EM33's both (a drop talked in and a warning), and radio reach over realism for gameplay, at 1 km a tile.
- **Agent:** every figure marked [A]; the find's 2 to 6 tiles; the 250 mm dry line; the kit's design so far; in the third round, the
  shapes of the survey halt's reading, the test hole's yield, the ambush odds and the wrecked trailer's crawl, the ambush choice for
  moving convoys only, and the three settings' places and defaults (the ambush choice and the crawl on); in the fourth round, every
  figure marked [A], the soft-ground and sinking rules, the quarry's ground shares, grit's relief and days, and bogging's setting on; for EM33, the
  10 m mast, the 10-point warning and the over-horizon loss.

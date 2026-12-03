# Working boats: the sea as a place to go and a trade (3 Dec 2026)

**Status (3 Dec 2026):** design only. The owner answered the first eight cards the same day ([below](#cards-for-the-owner)); the record follows those answers,
and six new cards wait. Each slice waits for the owner's word. Nothing here is tested in game.

**Where it came from:** the agent's suggestion of 3 Dec 2026, to which the owner said yes: "Working boats, on the surface rather than submarines. Think ferries,
a small cargo coaster, a salvage tug, harbours, lighthouses and marine radio. Weather and waves would matter, and you'd never quite know what you'd find out
there. Vanilla Vehicles Expanded already gives you boats, so I'd first check what it and other mods cover."

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]** read on 3 Dec 2026
in RimWorld 1.7, in Vehicle Framework's published source, or in ours; **[Defs]** from the Def tools on the owner's mod list; **[players]** a comment on a mod's
Workshop page: one person's report, not checked by us; **[S]** a source read for this record; **[S, summary]** read only as a search summary, to be read in full
before a figure is used; **[C]** general knowledge, unsourced.

## Read this first

- **The harbour comes first** [O]: a jetty that moors any boat, boats that stay where they are left, and a board that shows the sea outside. The sea cannot hurt
  anyone in that slice.
- **Then the large workboat is the hero** [O: "A properly LARGE workboat"]. The lean is **9 by 25 cells**, four times the area of anything we have made, with a
  laboratory, a radio room and other containers in places on her deck. [Her own part](#part-nine-the-large-workboat-wb29-wb34-to-wb39).
- **Her rooms can be closed at any time** [O], and her work goes on without them. **What an open room costs has never been measured**, and neither has a hull
  this size finding its way. Both are measured before a picture is bought.
- **The sea is dangerous from the start** [O: "Everything on"]: boats and people can be lost. It always comes as a chain with warnings and choices, never as one
  roll. Switches stay, and begin on.
- **A sinking is ours** [O], in place of Vehicle Framework's. Read again, its drowning roll drowns nobody: **the first draft of this record was wrong about
  that**. [The new one](#part-four-a-sinking-of-our-own-wb40-to-wb44).
- **The sea is empty today.** No event in the game can happen to a caravan out at sea, and a map opened there comes out as **sand** [code]. Everything found out
  there must be ours.
- **The boats already there serve first.** Vanilla Vehicles Expanded's **Dinghy** and **Trawler** cross oceans now, and our engines, marine radio, galley,
  halts, contracts and breakdowns work on them.
- **One rule carries the whole idea: the waves.** Each sea tile has a wind and a wave height at each hour, worked out and never saved. Every boat has a wave
  height she was made for; above it, the player is told the odds and chooses.
- **Two things stop a boat being useful now**: at sea a crew cannot leave a boat that has stopped for good, and a boat left on a shore **vanishes with its
  cargo** in 15 to 30 days [code]. Slices 1 and 2 put both right.
- **An inland colony gets the sea too**, by paying for passage at a coastal town (WB18), in slice 2.
- **It joins D'thorga Vehicles and D'thorga Framework** [O]. No new mod. **Submarines are not touched.**

## What is there already

### The mods (Workshop pages and comments read on 3 Dec 2026)

| Mod | State | What it gives | What it leaves |
| --- | --- | --- | --- |
| [Vanilla Vehicles Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=3014906877) (active) | 1.7, updated 14 Nov 2026 | **Two boats**: the **Dinghy** (2 x 4 cells, cargo 250) and the **Trawler** (2 x 5, cargo 750, **one driver and one passenger**) [Defs]. Its author, 26 Oct 2026: "I have no plans for more boats at the moment, simply because they have very niche uses as almost no maps player pick have bodies of water" | Everything round the boat: harbour, work, weather, finds |
| [Alpha Vehicles - Age of Sail](https://steamcommunity.com/sharedfiles/filedetails/?id=3177395100) | 1.7, 14 Oct 2026 | Nine sailing ships | Modern boats, traders by sea. 15 Nov 2026: "Boats don't work anymore - when drafted they can't move anywhere on ocean tiles" [players] |
| [Boats (Continued)](https://steamcommunity.com/sharedfiles/filedetails/?id=3017479589) | 1.7, 16 Nov 2026 | Galleon, caravel, paddle steamer, fishing boat, rowing boat | Crews report being unable to get ashore or leave a map [players] |
| [Fishing Boats (Continued)](https://steamcommunity.com/sharedfiles/filedetails/?id=2932093144) | 1.7, 16 Nov 2026 | A sailing boat, a launch, harbour decorations | "Couldn't find a way to park the boat and continue on foot" [players] |
| [RimShips](https://steamcommunity.com/sharedfiles/filedetails/?id=3689132119) (subscribed, switched off) | 1.7, 2 Dec 2026; needs Odyssey | **Ships you build and walk about on**, like a gravship: sea maps, fleets, docking at coastal towns | Says itself that it is mostly made by AI, with stand-in art, and to save before using any feature |
| [RimWorld: Waves](https://steamcommunity.com/sharedfiles/filedetails/?id=3831078430) and [Living Waters](https://steamcommunity.com/sharedfiles/filedetails/?id=3834245888) (both active) | 1.7, 26 Nov 2026 for Waves | Waves: surf on the beach, and **swimming in deep water, with tiredness, cold and drowning** ([more](#what-rimworld-waves-already-does)). Living Waters: the look and sound of fresh water. Both **on a map** only | Nothing happens on a world-map trip. 22 Nov 2026, Waves: "Issue with VF and boats ... 10 jobs in one tick error" [players] |
| Vanilla Fishing Expanded, Electrofishing, Fishing Is Fun (active) | Active in the owner's 1.7 game | Fishing from the shore, or by a powered machine | Boats |

**The gaps, then:** nobody gives **waves that matter, anything to find at sea, salvage, ferries, a harbour you build, a lighthouse, or a modern working boat**.
Among the owner's 389 active mods there is no jetty, dock, mooring, buoy or lighthouse building at all [Defs].

**The proof that a sea map can work** is in an active mod: The Dead Man's Switch - Expedition has a **sea platform** and a **sea launch station**, each with a
map generator of its own [Defs].

### What boats can and cannot do now

| Question | Answer | Where |
| --- | --- | --- |
| **Moving on a map** | Any water, every depth at the same cost, and nothing else. No shallows, current or waves | Vehicle Framework's `BaseSeaVehicle` Def [code] |
| **Crossing the world** | Ocean and lake tiles, and **any land tile touching an ocean tile**. A lake shore does not count. Sea ice is closed | `Ext_Vehicles.CoastalTravel`, `WorldVehiclePathGrid` [code] |
| **Rivers** | Yes, if the river is at least **1.41 times the boat's width**: 2 cells wide fits any river, 3 or 4 wide needs a River (6 cells), 5 to 9 a Large River (14) | `VehicleProperties.ResolveReferences` [code]; river widths [Defs] |
| **Arriving on a coast map** | The boat appears on the sea's edge | `EnterMapUtilityVehicles.CalculateEdgeToSpawnBoatOn` [code] |
| **Trading** | **A crewed boat can trade at a coastal town.** It cannot attack one while it lies there | `Patch_CaravanHandling`, `Patch_Gizmos.NoAttackSettlementWhenDocked` [code] |
| **Going ashore** | On a coast the crew can leave the boat as a place on the world map. **It is gone, cargo and all, after 15 to 30 days** | `StashedVehicle.Create` [code] |
| **Leaving a boat at sea** | **Refused.** A boat out of fuel or broken at sea has no way out today, so far as the code shows [inferred] | The command is off where a tile is impassable on foot [code] |
| **Events at sea** | **None.** Ambush, demand for goods, meeting another caravan: each lists the biomes it may happen in, and neither Ocean nor Lake is on any list | `StorytellerComp_CategoryIndividualMTBByBiome`, the incident Defs [code] |
| **A map out at sea** | The Ocean biome has no ground of its own, so the generator logs an error and lays **sand**. Players saw exactly that [players] | `MapGenUtility.TerrainFrom` [code] |
| **Weather at sea** | None. The world map has no weather; boats only get slower in winter | `WinterPathingHelper` [code] |
| **Fishing from a boat** | Written (`FishingTracker`, `WorkGiver_FishWithVehicle`), and **on only in Vehicle Framework's test builds**. So Vanilla Vehicles Expanded's `<fishing>true</fishing>` does nothing yet | `FeatureFlags.InitDefault` [code] |
| **Raiders by boat** | Off in the same way | The same flags [code] |
| **Sinking on a map** | Over deep water the boat and its cargo are gone. Each person is rolled for drowning, **and all are put ashore whatever the roll says** ([how](#what-happens-today-read-again)) | `VehiclePawn_Health`, `VehiclePawn_Handlers` [code] |
| **Sinking on the world map** | Cannot happen | The same [code] |
| **Building a boat** | On **shallow** water only, every cell of it | `VehicleBoatBaseBuildable` [Defs] |
| **Building a bridge or jetty** | The game's bridge and Odyssey's heavy bridge take **shallow water, never deep**. One active mod, Rails and Roads of the Rim (Continued), has a concrete bridge that also takes deep sea | Terrain affordances [Defs] |

**The game's own water (Odyssey)** is rich and waiting: coasts with a **ruined harbour and real docks** (`TileMutatorWorker_Harbor`), **coastal islands, atolls,
archipelagos**, coves, bays and fjords, lakes with islands, river islands and deltas; and fish counted by body of water (`WaterBodyTracker`), caught **from the
shore** [code].

### Ours already

| What | Where | What it means here |
| --- | --- | --- |
| **The boat loadout**: raw-water cooling, navigation lights, heater, radio bays; the Trawler's fridge, water tank, outlets and galley | [Vehicle standard](vehicle-standard.md) | Engine failure at sea already has causes, signs and repairs |
| **The marine band**, 156 to 162 MHz: a marine radio in every new boat, a transceiver and mast antenna ashore | [Radio guide](../player-guide/radio.md#talking-to-boats) | The distress call needs a listener, not a radio |
| **Ships on the air**: rare stations far out at sea, with `/MM` after their call signs | `RareStations` in the radio framework [code] | Some of them could be **met** (WB23) |
| **Halt jobs**: a stopped convoy works, a step each tenth of a game hour | [Road work](vehicle-road-work.md#the-shared-piece-halt-jobs) | Salvage, repairs, nets |
| **A held convoy** that counts down and then drives on by itself | [Bogging](vehicle-road-work.md#bogging-em43) | Going aground, and riding out a gale |
| **Choices with their odds shown** | [Ambushes](vehicle-road-work.md#ambushes-fight-drive-through-or-turn-back-em44) | Every find and every storm |
| **Stranded, and why** (EM1), and **what is lost stays** (EM2) | [Emergent play](vehicle-emergent-play.md) | Adrift is a kind of stranded |
| **Contracts**: deliveries, work on site, a tow, a casualty | [Contracts](vehicle-contracts.md) | Ferry, cargo, salvage and rescue are new kinds, not a new system |
| **A hold that takes another vehicle** (`CompPhobosHold`) | [The C-27J](vehicle-c27j.md) | A ship's boat (WB31); a car ferry later |
| **Walk-in cabins**, on the game's pocket maps | [Life aboard](systems/camping-and-life-aboard.md#walk-in-cabins) | The base for rooms that close (WB35) |
| **A laboratory in any vehicle** (`CompPhobosFieldLab`) | [The analyser bench](analyser-bench.md) | Research afloat (WB37) |
| **Townsfolk who help and move cargo, called by radio** | [Town help](town-help-by-radio.md) | A harbour town is one of them with a quay |

**One gap of ours:** "what is lost stays" puts a lost convoy where it stopped. For a **boat** that is a water tile, so the small map opened there would be sand
[inferred from the code, not tried]. WB7 is the cure; until then the place should be the nearest coast.

## The four questions, for the whole

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Put to sea with a reason; find things nobody placed; earn by carrying, towing and saving; reach islands; help, and be helped |
| **What it stops them doing** | Crossing an ocean in a dinghy in a gale as if it were a good road |
| **How it changes the way they play** | The sky over the sea is looked at before a trip. A fuel margin, a spare pump and a radio become the difference between a story and a disaster. A coast becomes worth settling |
| **Who else notices** | Coastal towns (goodwill, fees, gossip), ships and stations on the air, the people rescued, the colony waiting for a boat that is late |

## Part one: the sea decides (WB1 to WB3)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB1 | **The sea at every hour** | One game-free rule: place, time and the world's seed in; **wind, its direction and the wave height** out | **Lets** the sea be rough in one place and flat in another. **Changes** when and which way to go. **Noticed by** every boat convoy, the forecast, the radio | C#, a rule in D'thorga Framework with tests | None by itself |
| WB2 | **What she was made for** | Each boat has a wave height she can take, lower when laden. The world map says: this sea, her limit, the odds ahead | **Lets** the player choose: wait, go round in shelter, go slowly, go anyway. **Stops** nothing: the order is always obeyed. **Noticed by** the crew's mood in a bad sea | C#, one Def field; a card on the convoy's pane | Low: it only tells and slows |
| WB3 | **Work for the boats there are** | The Trawler carries and tows a little; the Dinghy scouts, lands people and picks up what floats | **Lets** both earn from the first day. **Changes** which of them goes. **Noticed by** the fleet board and the logbook | XML figures on the halt jobs | None |

**How the sea is made (WB1) [A]:**

1. **Wind** comes from a smooth random pattern over the globe that moves with time, so a storm **travels**, has an edge, and passes. It blows harder in the
   middle latitudes and in winter, and less near the equator [C].
2. **Waves** follow the wind late. The rule reads the wind now, 6 hours and 12 hours ago, and uses the common open-sea formula: wave height in metres is about
   0.21 x wind² / 9.8, with the wind in metres a second [C: the Pierson-Moskowitz form, **to be sourced before building**]. Ten metres a second gives about 2 m.
3. **Shelter**: a tile with land next to it on the side the wind comes from has half the waves. Hugging the coast becomes a real choice. A **lake** never passes
   1.25 m.
4. **Nothing is saved, and nothing runs when nobody is at sea.** The same question always has the same answer.

**The names are the sailor's own**, from the World Meteorological Organization's sea state code [S], and a fair share of the time [A]:

| Under 0.5 m | 0.5 to 1.25 m | 1.25 to 2.5 m | 2.5 to 4 m | 4 to 6 m | 6 m and more |
| --- | --- | --- | --- | --- | --- |
| Calm to smooth | Slight | Moderate | Rough | Very rough | High, very high, phenomenal |
| 20% | 30% | 28% | 15% | 6% | 1% |

**What she was made for (WB2)** borrows the European Union's four design categories for small craft [S]. The law is for pleasure boats; using its steps for
working boats is a simplification [A].

| Category | Waves up to | Wind up to | Which boats [A] |
| --- | --- | --- | --- |
| D | 0.3 m | Force 4 | A raft, a rowing boat |
| C | 2 m | Force 6 | **The Dinghy**; any open boat of 4 cells or less |
| B | 4 m | Force 8 | **The Trawler**; boats of 5 to 7 cells |
| A | Above 4 m | Above force 8 | The large workboat, the coaster; ships of 8 cells or more |

**Laden, she takes less**: a full hold lowers the limit to 85% [A]. The same law ties a boat's stability and freeboard to its category **and** its greatest load
[S].

| Waves against her limit | Speed [A] | What can happen [A] |
| --- | --- | --- |
| Under half | Full | Nothing |
| Half to three quarters | 85% | Some people are seasick |
| Three quarters to the limit | 65% | Loose deck cargo may go, 2% a tile |
| Up to a quarter over | 45% | Heavy weather, WB8, about 12% a tile |
| More | 25% | Heavy weather, about 30% a tile. The pane says it in red before she leaves |

**This is not drag.** Vehicles have a rule against air and water resistance ("no drag or aerodynamics", owner, 13 Nov 2026). Waves slow a boat as a bad road
slows a truck, because the skipper eases off. No fitting, upgrade or load changes her speed this way; load moves only what she can safely meet. It joins the
speed caps a convoy already combines (`CaravanRules.CombineCaps`) [code].

**Who reads the sea.** Anyone sees the sea where they are. The hours ahead use the [weather station's honest odds](weather-station.md#honest-odds-wx1): a
barometer sees the next change, a full station a day or two. **Here the forecast can be truly right or wrong, because the sea has a real future to read.**

## Part two: what is out there (WB4 to WB7)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB4 | **Finds at sea** | Entering a sea tile may bring something into sight. A window says what is seen, what can be done and the odds of each | **Lets** a trade run become a story. **Stops** nothing: sailing on is always there and costs nothing. **Changes** whether you leave fuel and room to spare. **Noticed by** whoever owned it, the crew's memories, the logbook | C# for the window (the ambush one's shape) and a Def for each find; text | Low: every risk is in a choice with its odds shown |
| WB5 | **Somebody in the water** | A raft, a hull turned over, a light waved at night. Always a real person, with a faction, a past and wounds | **Lets** a life be saved with nothing to gain. **Changes** whether a seat is left free. **Noticed by** their people, the crew, and the crew again if you sail past | C#, the game's own person makers | Low |
| WB6 | **Islands** | Land tiles with water all round them, which the world already has, become places: smoke, a wreck on the sand, a castaway, an old harbour, good fishing, nothing at all | **Lets** boats reach what no truck can. **Changes** the world map: it has corners now. **Noticed by** Odyssey's own island and harbour places, whose maps these are | C# to find them, site Defs, the game's map generators | As the game's own sites |
| WB7 | **A map out at sea** | For a ship worth boarding: a small map of deep water with one hull in it, by a generator of ours | **Lets** people walk a listing deck. **Stops** the sand. **Noticed by** the boat alongside | The **dearest** row: C# generator, hull layouts, pictures | Moderate, and only in some hulls |

**Finds for the first slice [A].** About one every four days at sea; a setting makes that Off, Rare, Normal or Often.

| What is seen | The choices | Who decides it |
| --- | --- | --- |
| **Crates adrift** | Pick them up (half an hour, easier in a calm). Leave them | The waves; the goods come from the game's own loot makers |
| **A boat with nobody aboard** | Go alongside and look. Take what is loose. Report it by radio. Later: take it in tow (WB13) | What happened to them is one of several small stories: a broken line, sickness, a fight, a warm stove and no reason at all |
| **A raft, and somebody on it** (WB5) | Take them aboard. No seat free: take the raft in tow, or stay by it and call | Their wounds and how long they have been there |
| **Smoke on an island** (WB6) | Note it. Go | Opens the island as a place for some days; landing is slice 5 |
| **Another working boat** | Trade alongside. Ask for news: the sea ahead, one thing they saw | A coastal faction at peace with you |
| **Whales, a glowing sea, a night with no wind at all** | Stop a while | A good memory for everyone aboard. **No reward, and it should stay so** |
| **A wreck under the sounder** | Mark it | A position, for salvage later (WB15) |

| Rule for finds | What it means |
| --- | --- |
| **The sea must not pay by the mile** | Finds are rarer near home, rarer on a route sailed often, and their worth follows the game's own points for the colony [A]. The best ones cost time, fuel or a risk |
| **Islands need no new map** | A land tile with no land neighbours is an ordinary tile the game can generate, and a boat may enter it because it touches the ocean [code]. **Getting off again is the unknown**: players of two boat mods report trouble leaving maps and forming up on islands [players]. Slice 5 starts with that check |
| **More for later, recorded** | A drifting mine; a container ship's deck cargo over ten tiles; a fog bank with a bell in it; a ship on the radio that never answers; armed strangers who ask for part of the cargo (their own switch) |

## Part three: when it goes wrong (WB8 to WB12)

**The rule for this part: trouble comes as a chain with a choice at each link, never as one roll.**

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB8 | **Heavy weather** | Above her limit she takes water. **First** deck cargo goes, **then** a part is hurt (cab glass, navigation lights, pump, steering), **then** the engine stops. At each step: turn back, run before the wind, or lie to and wait | **Lets** a crew save her by acting early. **Changes** who skippers, and what is lashed down. **Noticed by** every system of ours it wets | C#: a tile look like bogging's; damage by our own parts | **Moderate** [A]: cargo and parts, a piece at a time, shown beforehand. **On** |
| WB9 | **Adrift** | No engine, no steering or no fuel: she moves with the wind, about a tile a day in a fresh breeze, and is slow to find. The crew can mend her (our repairs, aboard), rig a tarpaulin for a sail, call, or wait for a coast | **Lets** a dead boat have a future, which she has not today. **Changes** spares, fuel and a radio into things you pack. **Noticed by** anyone who hears the call; the alert at home | C# on EM1's alert and the halt jobs | Low to moderate: food and time |
| WB10 | **Aground** | Coming in to a coast or river in the dark, in surf, or where there is no light. Wait for the tide (6 hours at most [A]), put cargo off her, or be pulled off. **Also the last safe choice of a sinking boat** (WB40) | **Lets** hurry cost something. **Changes** arriving by night. **Noticed by** lighthouses and buoys (WB20, WB21) | C#: bogging's hold with other words | Low: time, a little hull. **On** |
| WB11 | **Leaving her** | A **life raft** and **life jackets**, as fittings. If she is lost, everybody in a raft is alive, adrift, and has a radio beacon if one was bought | **Lets** a lost boat not be lost people. **Changes** what a careful skipper buys first. **Noticed by** whoever is listening | C#, two fittings, a raft as a place on the world map | See the switch below |
| WB12 | **Being fetched** | A Mayday or a Pan-Pan, heard by whoever is in reach: your station, another boat of yours, a coastal town at peace with you, a ship. They answer with a time, and come | **Lets** the player be the one who is rescued. **Changes** what a coastal friend is worth. **Noticed by** the town: fuel, a tow to its quay, a favour owed | C# on [town help](town-help-by-radio.md) | None |

**Adrift, in figures.** The US Coast Guard's field tests found a fishing vessel drifting at about 4% of the wind speed [S, summary]. In a 20 knot wind that is
0.8 knots, 36 km a day. A world tile is about 30 km across in our own measure ([world elevation](world-elevation-and-descents.md)), so **about a tile a day**.

**Turning the sea's worst on or off.** The owner chose **"Everything on"** (3 Dec 2026), against the agent's lean and against our usual rule that a high risk
starts off:

| Switch | Default | Grade [A], and why |
| --- | --- | --- |
| **Heavy weather harms boats** | On | Moderate: some cargo, some parts, warned by the pane before and at each step |
| **Boats and people can be lost at sea** | **On [O]** | High: a whole boat at once, perhaps with people. Off, a boat past the last link is left adrift and leaking, and can always be mended or fetched; and a boat sunk on a map follows Vehicle Framework's rules |
| **Boats can run aground** | On | Low: a few hours |
| **Armed strangers at sea** | **Off** | High: goods at once, from a boat with nowhere to go. **How the agent read the owner:** the question was about the sea's own danger, so "Everything on" covers weather, grounding and loss. Strangers with guns are another thing and come much later. Card 14 asks, so this can be put right in a word |

**What "on from the start" asks of the build:** nothing that can sink a boat goes into the game before the whole way out of it does: the warnings, the pumps,
the raft, the people in the water, and somebody to fetch them. That is why [slice 2b](#an-order-of-slices-agents-default) is one piece.

## Part four: a sinking of our own (WB40 to WB44)

**The owner, 3 Dec 2026, on Vehicle Framework's drowning roll:** "Perhaps we can come up with our own solutions to this." So no report is drafted, and this is
ours.

### What happens today, read again

**The first draft of this record was wrong about it.** It said a healthy person drowns 35 times in 100. The roll is there, but **nobody dies of it** [code, not
tried in game]:

1. A boat that loses her last hull point over deep water rolls for each person aboard. The roll favours the badly hurt, which looks upside down.
2. Whoever "drowns" only has their name put in a letter. Whoever does not is put out of the boat at once.
3. The boat is then removed, and its removal **puts out everyone still aboard**: those who "drowned".
4. Each is set on a cell they can stand on beside the hull. If there is none, the game moves them to the nearest it can find within about 80 cells. **If it
   finds none at all, it deletes them, with an error.**
5. The boat and her cargo are gone. No wreck is left. The two letters that can follow look swapped.

**On the world map a boat cannot sink at all**: her death is simply not handled there. So today a sinking is a jump ashore with a frightening letter. That is
kinder than ours, and tells no story.

### What RimWorld: Waves already does

[RimWorld: Waves](https://steamcommunity.com/sharedfiles/filedetails/?id=3831078430) (Patrick Schwarzer), active in the owner's game, is more than surf.
**Colonists, their animals and mechs can swim in deep water.** They tire, they chill by the water's temperature, and **someone helpless in deep water drowns in
one game hour**, with an alert, while others can swim out to fetch them; the helpless drift towards shore. It offers other mods a way to say that somebody is
kept afloat, or is insulated [its published API and Defs, read].

**So we do not write a second swimming.** On a map with Waves, our sinking puts people in the water and Waves carries on from there, with our jackets, suits and
raft told to it by its own API. Without Waves, or on the world map, a small rule of ours does the work.

### The chain

```mermaid
flowchart TD
    Hit[Holed, or swamped above her limit] --> Found{Foundering: water coming in}
    Found -->|pumps win| Saved[Afloat, slow, wet]
    Found -->|run her ashore| Beach[Aground, and can be mended]
    Found -->|call| Call[Mayday: who hears, and how long they need]
    Found -->|water wins| Leave{Abandon her}
    Leave -->|raft launched| Raft[In a raft: days]
    Leave -->|jackets or suits| Afloat[In the water, held up: hours]
    Leave -->|nothing ready| Swim[In the water, swimming: minutes]
    Swim -->|something that floats| Afloat
    Raft --> Fetch[Fetched, or ashore]
    Afloat --> Fetch
    Swim --> Fetch
    Fetch --> After[Warmed slowly, and watched for a day]
```

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB40 | **Foundering** | The hit that would have destroyed her **opens her instead**. She stops, settles and lists; a bar shows water against pumps. Hands at the pumps, plugging the hole, throwing cargo over, beaching her and calling all move it | **Lets** a lost boat be saved. **Stops** the sudden end. **Changes** what pumps, spare hands and the nearest beach are worth. **Noticed by** everyone in radio reach | C#: one state on the vehicle, one step each tenth of a game hour | **High** |
| WB41 | **Abandoning her** | An order, or by itself when the water wins. It goes in turn: the wounded and children, then the rest. Each takes what is in reach: a raft place, a warm suit, a jacket. Loose cargo floats off | **Lets** an early order save everyone, and a late one not. **Changes** what is bought before a first voyage (WB11). **Noticed by** the crew, who remember who waited too long | C#; fittings from WB11 | With WB40's switch |
| WB42 | **In the water** | Each person has a clock: the water's warmth, what holds them up, what they wear, their health and how well they move. They can swim for shore, or stay together and wait. **The odds of both are shown** | **Lets** the player decide the one real question: go, or stay. **Changes** how near the coast you sail in winter. **Noticed by** Waves on a map; by whoever searches | C#: a small rule in D'thorga Framework with tests; people in the water are kept by a floating thing | With WB40's switch |
| WB43 | **Picking them up, and after** | A boat near them, a swimmer with a line, a net over the side (faster), her searchlight at night. Then they are cold: wrapped, warmed slowly, lying down, **and not yet safe for a day** | **Lets** a doctor aboard matter. **Stops** "saved" meaning "well". **Noticed by** the litter, the sick bay, [D'thorga Medical](medical-care-needs.md) | C#: one condition with stages; a halt job | With WB40's switch |
| WB44 | **What went down can come up** | A boat lost in shallow or coastal water is a mark on the map: her cargo for a grab (WB15), and, for a large salvor in calm weather, **herself** | **Lets** the worst day of a year be the start of next year's work. **Noticed by** other salvors | C# on WB15 | None: it gives back |

### How long people have

Transport Canada's *Survival in Cold Waters* (2003) names **four stages**, and says most deaths come in the first two, before the cold itself could kill [S]:

| Stage | When, in that report | In the game [A] |
| --- | --- | --- |
| **Cold shock** | The first 2 to 3 minutes. Without a lifejacket, death can come within 3 to 5 | The moment of leaving: a jacket, a suit or a calm order makes it pass |
| **Swimming fails** | 3 to 30 minutes | Anyone with nothing to hold them up must reach something in that time |
| **Hypothermia** | After 30 minutes or more. Lightly dressed and in a lifejacket, drowning may come after about **1 hour at 5 °C, 2 hours at 10 °C, and within 6 hours at 15 °C** | WB42's clock, in game hours: those same figures in a jacket, six times as long in a warm suit at 5 and 10 °C and a day at 15 °C. Above 20 °C, where the report was not read, 12 hours. In a raft, days: thirst and cold air decide |
| **After the rescue** | Up to a fifth of deaths come while being lifted out or in the hours after | WB43's day of watching |

| And then | What we take [A] |
| --- | --- |
| **A clock running out is not a death** | The person goes helpless first, and a jacket holds their face up for half as long again. Every one of these can still be fetched |
| **Swim or stay** | People in 14 °C water swam 889 metres on average before they could not go on (Wallingford and others, 2000, as cited in the same report), and swimming cooled them 30 to 40% faster [S]. Canada's later advice is to **decide early and keep to it** (Ducharme and Lounsbury, 2007) [S, summary]. A world tile is about 30 km, so nobody swims ashore from the open sea. Close in, it is a real choice, a kilometre at most; on a map, shore is often in reach |
| **Health** | Counts through moving, as everything in the game does: half of it, half the swim. Someone unconscious has only what holds them up |
| **The dark** | Halves the chance that a searcher sees them in each hour. A light on the jacket, or a searchlight, gives it back |
| **How long she stays afloat** | Holed and unattended: a Dinghy a quarter of an hour, a Trawler one hour, the large workboat four. Two people at the pumps double it. On a map an hour is 42 seconds at normal speed: time to pause and act |

### How it stands in place of Vehicle Framework's roll

| Matter | How |
| --- | --- |
| **Before its sinking, not after it** | Vehicle Framework kills a vehicle in one method, which ours already watches and no other active mod changes [code]. On a boat afloat, our check there turns the last hit into WB40 and tells the method not to run. When the water wins, **our own ending** takes the people off, leaves the floating cargo and the mark, and only then removes an empty boat. Its roll has nobody to ask, and its letter is never written |
| **Whose boats** | Any boat, from any mod and any faction. A Def can be opted out. Submersibles are left out |
| **The switch off** | Nothing changed: Vehicle Framework's way, to the letter |
| **Where people stand** | Without Waves nobody can stand in deep water. They are held by a thing that floats: the raft, a hatch cover, the boat's own planks. It drifts shorewards and a boat can reach it. There is always one, so **nobody is ever deleted for want of a cell** |
| **What we must then do ourselves** | The losses in the game's records, the group's loss of a member, the storyteller's notice of a loss. Small, and each needs a test |
| **Not known until tried** | Whether a floating holder sits well on deep water, and what other mods do when a vehicle's end comes late |

**A fair chain is owed.** No boat is lost without WB2's red warning before sailing, or damage seen on the way, and never from her mooring (WB16).

## Part five: towing and salvage (WB13 to WB15)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB13 | **The towline** | A strong post, a long line and a boat with the power. One boat takes another in tow on the world map | **Lets** a wreck come home. **Stops** the pair going fast: the sea's limit is the weaker boat's. **Changes** what an engine is for. **Noticed by** the waves: lines part in a bad sea, and the tow must be picked up again | C#, its own small rule: our recovery tow on land refuses boats [code] | Low |
| WB14 | **The reward** | Bring in somebody's boat and they owe you a share; bring in nothing and they owe you nothing | **Lets** a trade exist on skill and nerve. **Changes** whether you go out in bad weather, because danger pays. **Noticed by** the owner's faction: goodwill, or a grudge if you keep her | A rule of one page, with tests | None |
| WB15 | **Off the bottom** | A wreck you marked is worked from above: a grab and a winch, days of it, in calm seas only | **Lets** a mark in the logbook be a season's plan. **Noticed by** other salvors, if you take too long | A halt job with a store that runs down | Low |

**How the reward is worked out** is real law and makes a better game than a price list. The International Convention on Salvage of 1989 says [S]:
**no useful result, no pay** (article 12); what counts is the value saved, the danger, the skill, the time, the risks, how quickly you came and the gear you kept
ready, and never more than was saved (article 13); **people owe nothing for being saved** (article 16), and every master must help anyone in danger of being lost
at sea, so far as the ship is not in serious danger (article 10).

Ours [A]: **15% of the value saved, up to 50%**: more for a worse sea, for a casualty near the rocks, and for coming within a day. Example: a trawler and cargo
worth 3,000 silver, brought in through a rough sea the same day, pays 1,100. A person pays nothing and is worth more: goodwill, and somebody who will tell the
story.

**Sailing past.** If a Mayday is heard and nobody goes, the crew mind, and so do the caller's people if they learn who was near. Having no fuel or being above
her own limit is a reason everyone accepts [A].

## Part six: harbours, passage and work (WB16 to WB19, WB32, WB33)

**This comes first** [O: "Harbour and jetty"]. It has to be worth having by itself, on the boats there are, before any storm can matter.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB16 | **A jetty of our own** | A mooring post and fenders on any mod's bridges. A boat beside it is **moored**: loaded by hand from the planks, fed with shore power, water and fuel, and worked on by mechanics. **Placing it draws the berth, the basin to turn in and the way out to the map's edge**, for a hull of the length you choose, up to 25 cells from the first day | **Lets** a harbour grow on a beach. **Stops** nothing, but a bridge is no longer water, so a careless jetty pens a boat in: the drawing shows it. **Changes** where the base faces. **Noticed by** our vehicle pipes and leads, the fleet board, people who fish from its end | One or two buildings, bought art; our leads and refuelling exist | None. **A moored or parked boat is never lost to weather** [A] |
| WB17 | **Left safely on a shore** | A command beside Vehicle Framework's: the boat is drawn up or anchored and **stays until you come back**. At a friendly coastal town, for a small fee, she is also watched, filled and mended | **Lets** a crew land and walk inland for a season. **Stops** the silent loss after 15 to 30 days. **Noticed by** the town | C#: the kind of place our [lost convoys and depots](vehicle-emergent-play.md) already are, which never runs out | None: it takes one away |
| WB18 | **Passage** | At a coastal town, a caravan with no boat pays a skipper and is landed at another coastal town. It travels as a place on the map, meets the same sea, and may see the same things | **Lets** an **inland** colony use the sea, with no boat, no harbour and no research. **Stops** nobody: land vehicles wait for a ferry that can hold one. **Changes** which towns are near. **Noticed by** the town (trade), and the skipper, who has a name and opinions | C#, one travelling place; routes over water worked out when asked | As WB8, gentler: the skipper will not sail above the boat's limit |
| WB32 | **The harbour board** | A board on the jetty, and the same card on any boat: **the sea now, the hours ahead, this boat's limit, who is out and when they are due** | **Lets** the player look at the sea before going, and see that a boat is late. **Changes** the morning of whoever runs the harbour. **Noticed by** everyone waiting for somebody | One building, bought art; a window on WB1, WB2 and the fleet board | None |
| WB33 | **A boat that calls** | Now and then a coastal friend's boat ties up at your jetty: goods, news, somebody who wants work or passage. Larger harbour, larger callers | **Lets** a harbour bring the world in. **Stops** nothing. **Changes** who reaches you when the roads are closed. **Noticed by** the town she is from; by raiders, perhaps, one day | C#: the game's trade visit, arriving by a boat we moor. Vehicle Framework's own raids by boat stay off | None as friends |
| WB19 | **Work from coastal towns** | New kinds of the contracts there are: **cargo** by sea, **people** to carry, **a tow**, **a search** for a boat overdue, **stores to a lighthouse** | **Lets** a boat pay for herself. **Changes** who you know. **Noticed by** goodwill, the town's own shortages, the next offer | Def kinds in `PhobosContractDef`, and a check that the place is on a coast | As contracts; the search has the sea's |

**What the first slice needs from the sea.** A harbour with no sea to look at is a parking place. The smallest true pieces [A]:

| Piece | Why it must be there |
| --- | --- |
| **WB1, whole** | It cannot be halved: one rule with tests. Everything later reads it, so it is better settled early |
| **WB2, the reading and the slowing only** | "Her limit is 4 metres; it is 2 now and 5 tonight" makes a harbour a place where one decides. Above her limit she only goes slowly. **Nothing is harmed in this slice** |
| **WB17** | Without it a boat that lands anywhere but home is lost in 15 to 30 days, and the harbour has nowhere to sail to |
| **WB19, cargo only** | One kind of contract, so that the boat has work to come home from. Deliveries exist; this adds "by sea, to a coast" |

**What it does not need:** finds, storms that harm, a lighthouse, a boat of ours, or a town's harbour. Boats already arrive and trade at any coastal town, and
Vehicle Framework can move towns nearer coasts as a world is made, by its own setting [code].

**How far a jetty reaches.** With the game's own bridges, as far as the shallows do. That is enough: Vehicle Framework's boats float in any water, so a berth in
the shallows takes the largest hull. Where another mod's bridge crosses deep water, ours may stand on it.

**Seats decide the ferry.** The Trawler takes **one** passenger. People as a trade wait for our own boats (WB29, WB30).

## Part seven: lights and voices (WB20 to WB24)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB20 | **The lighthouse** | A tower on your coast with a lamp and its own rhythm of flashes, chosen by you. Lit by power or by oil. **A keeper's round** each evening: wind, trim, log | **Lets** boats come in at night: far less running aground within two tiles [A]. **Changes** the evening of whoever likes a quiet job. **Noticed by** strangers at sea, who steer for it: the castaway who lands on your beach **saw your light**; coastal towns, who are grateful | One building, bought art; a small daily job; C# | None |
| WB21 | **Buoys and leading lights** | Set out from a boat, for a river mouth or a channel of your own map's tile | As the lighthouse, for one tile | XML and little C# | None |
| WB22 | **The watch on channel 16** | Whoever sits at a station with the marine set hears distress calls from boats, as RN29 hears strangers now | **Lets** the colony be the one who answers. **Changes** a night at the radio. **Noticed by** the caller, and your boat if she is nearer | C# in the radio, on what is there | None |
| WB23 | **The ship you have talked to** | Some of the far ships on the air have a place and a course. One night she is a tile away | **Lets** a voice become a deck and a handshake. **Noticed by** the operator who knew the call sign | C#, a few saved places | None |
| WB24 | **The sea forecast** | Twice a day, for the waters near home: the sea now, the outlook, and a warning to small boats. By the weather station when there is one, by a coastal friend's voice when there is not | **Lets** a trip wait. **Noticed by** every crew with a radio | C#, text | None |

| What is real in it | |
| --- | --- |
| **Channel 16** | The distress, safety and calling channel, and boats keep a listening watch on it. *Mayday* is for grave and imminent danger; *Pan-Pan* for worry that is not yet that. Whoever hears a Mayday stops talking, listens, and if nobody answers within minutes answers themselves and passes it on [S] |
| **A light's reach is mostly its height** | A light 100 feet up is seen about 16 nautical miles off by someone 15 feet above the water [S, summary]: 30 km, **one world tile**. Two tiles is our kindness [A]. A lighthouse is for home waters, not the ocean |
| **Buoys come in two opposite systems** | Region A (Europe, Africa, Australia) has red to port coming in; Region B (the Americas, Japan) red to starboard [S, summary]. Each planet's towns agree with each other, and a player's first wrong guess would be funny once [A] |
| **Warnings have fixed steps** | The US National Weather Service calls 34 to 47 knots a gale and 48 to 63 a storm, and says there is **no precise definition of a small craft**: any boat the weather could hurt is one [S] |

**A candid word on the lighthouse.** As a machine it does little. It is worth having for the keeper, for the castaway who saw it, and because a coast looks
finished with one. It should come after there is something at sea to guide in.

## Part eight: living on the water (WB25 to WB28)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB25 | **Nets over the side** | A halt job at sea: stop, fish for some hours, less when the sea is rough or the water was worked lately | **Lets** a long trip feed itself. **Stops** nothing. **Noticed by** the galley, and Odyssey's fish as the goods | A halt job; needs Odyssey for its fish | None |
| WB26 | **A home that moves** | What works aboard now works at sea: the bunk, the galley, the fridge, the water tank, the stereo, night watches. Seasickness for the first days, then sea legs, which last | **Lets** a crew live out there. **Changes** who likes going. **Noticed by** moods, the log | Mostly there ([life aboard](systems/camping-and-life-aboard.md)); one hediff with stages | Low: seasick people are poor at their work |
| WB27 | **Rivers and lakes** | Rivers are roads for narrow boats. In flood a river is faster down, slower up, and harder to enter. Lakes keep small waves and stay shut off until a trailer brings a boat | **Lets** an inland colony on a big river own a boat that is useful. **Changes** where 2 cells wide beats 3 | C#: a few lines in WB1 and WB2 | Low |
| WB28 | **The boat trailer** | Q15 of [working trailers](vehicle-trailers.md#briefly-q15-to-q19): launch her at any water | **Lets** lakes and far coasts be reached. **Noticed by** every towing vehicle | Waits for that record's deck | None |

**Fishing from a boat on a map stays Vehicle Framework's.** Its code is there and will surely be switched on one day; ours would have to be taken out again.
WB25 is on the **world map**, where its code does nothing [code]. With only the base game there is no fish to catch, so the job is not offered.

**Walk-in rooms** for a boat of ours are WB35, in the next part.

## Part nine: the large workboat (WB29, WB34 to WB39)

**The owner, 3 Dec 2026:** "I want this to be a hero feature in its own right" ([the whole answer](#cards-for-the-owner), card 6).

**The short of it.** A working ship of **9 by 25 cells** [A], four times the area of anything we have made. She tows, lifts, carries and saves from her own
deck. **Four container places** on that deck decide what she is this season: a laboratory, a radio room, a workshop, a sick bay, or room for cargo. Her rooms
can be opened and walked in, and closed at any time, and **closing them never stops her work**.

### How large she can be

**What the owner's coast allows**, measured on the terrain of the current map (325 by 325 cells, the largest ordinary size in the game) [code, read only]: the
sea is 37% of the map, three fifths of it shallow, in two separate stretches that both reach the map's edge. The widest open square is 76 by 76 cells.

| Hull | Cells | Sea cells where she can lie | Deep water alone | Narrowest river | Verdict [A] |
| --- | --- | --- | --- | --- | --- |
| 3 x 7, the first draft | 21 | 89% | 87% | River | A boat, not a hero |
| 5 x 11, as our C-27J | 55 | 81% | 76% | Large River | Our largest hull today |
| 7 x 19 | 133 | 72% | 62% | Large River | **The fallback**: smaller maps, or a poor measurement |
| **9 x 25** | **225** | **63%** | **51%** | **Large River** | **The lean** |
| 11 x 31 | 341 | 54% | 40% | Huge River | One of the two stretches no longer lets her reach the map's edge |
| 13 x 41 | 533 | 44% | 29% | Huge River | The same, and most of the sea is shut to her |

| Why 9 by 25 | |
| --- | --- |
| **It is a real ship's size** | At a cell to the metre, which is how the game's furniture and people look ([map scale](map-scale-research.md)), she is 25 metres by 9: a harbour tug or a small salvage vessel [C]. Nothing about her needs shrinking |
| **The owner's sea takes her** | Both stretches, with room to turn, and every Large River. Two cells more in width lose one stretch and all rivers but the Huge |
| **She shows what she carries** | Four containers of 2 by 4 cells, a crane, a winch and a working deck fit aft of her wheelhouse. On 7 by 19 only two do |
| **She can be built** | As every Vehicle Framework boat, on shallow water, every cell of it [Defs]. The owner's coast has thousands of such places |
| **Other maps** | The game offers sides of 200 to 325. If a coast keeps its shape, the widest open square would be about 58 cells at 250 and 47 at 200 [inferred by simple scaling], and she fits. **In a cove or a lake she may not**, and the build order must say so before anything is paid |
| **Nobody has tried it** | **No boat near this size exists** [Defs]. The largest vehicle on the owner's disk is another author's C-17, 11 by 29, and it flies; our largest at sea are the submarines, 4 by 9 |

### What Vehicle Framework does with a hull this size [code]

| What | How it works | What it means for her |
| --- | --- | --- |
| **Finding a way** | For every step it tries in each of eight directions, it looks at **every cell of the hull** | 225 looks where the Trawler needs 10. Rare, since she sails from her berth to the map's edge and back, but each order could cost over twenty times a Trawler's. **Unmeasured, and the first thing to measure** |
| **Regions** | Each map keeps a set of regions for each hull width | She is the only 9-wide hull, so one more set on each map she visits, made when first needed |
| **Turning** | Each end position must fit; the swing between two headings is **not** checked | She may brush a jetty in turning and pass through its corner. Berths need a clear basin of about 27 cells, shown when the mooring is placed |
| **The map's edge** | Her centre stays half her length from it | 12 cells, harmless on a coast |
| **Her shape** | Always square to the map, though drawn at 45 degrees on a diagonal | Her bow may overlap a bank on a diagonal |
| **Getting on and off** | From any standable cell that touches her | A jetty along one side is a gangway 25 cells long |
| **On the world map** | One icon, like any convoy | **Her size costs nothing there**, and that is where she spends her life |

**Her draught is a kindness** [A]: a real ship this size would ground in the game's shallows. She floats in any water, as Vehicle Framework's boats do, or no
jetty on the game's bridges could reach her.

### The rows

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB29 | **The hull** | 9 by 25, category A, two to sail her and places for twelve. Towing post, a hold of 8 tonnes, a small crane, pumps. Unarmed, upgradeable from her first Def, to the [vehicle standard](vehicle-standard.md) | **Lets** every row above be done well: tow, lift, carry stores, fetch people. **Stops** at narrow rivers and small coves. **Changes** what a coastal colony is for. **Noticed by** towns, who ask for her by name | A vehicle, its tree and its pictures: **the largest single piece in this record** | WB40 |
| WB34 | **Container places** | Four on the aft deck. Each takes a container, or cargo, or a vehicle up to 2 by 4. Swapped alongside a jetty by her crane in some hours | **Lets** one ship be several, in turn. **Stops** her being all of them at once: that is the choice. **Changes** what you plan before a voyage. **Noticed by** the jetty, where the others stand waiting | Our fittings, with a place of their own; containers are also things on a map | None |
| WB35 | **Rooms that close** | Her rooms as one walkable plan, opened when wanted and **closed at any time**. [Below](#rooms-that-close-wb35) | **Lets** people live and work aboard, seen. **Stops** costing anything once closed. **Noticed by** moods, the sick, whoever is late to dinner | C# on our walk-in cabins; the hardest code here | Low: nothing in a room is ever lost by closing it |
| WB36 | **Crew and watches** | Two to sail: the helm and the engine room. Others take a post: deck, laboratory, radio, sick bay. At sea by night the [night watches](systems/camping-and-life-aboard.md#driving-through-the-night) share the helm | **Lets** her sail on through the night. **Stops** one person taking her across an ocean. **Changes** whom you can spare. **Noticed by** the empty places at home | C#: posts on the seats there are | None |
| WB37 | **Research afloat** | A chart, samples, weather and quiet, used at sea. [Below](#research-afloat-wb37) | **Lets** her learn what no town can. **Stops** nothing. **Changes** where you sail: to look, not only to arrive. **Noticed by** the forecast at home, the nets, towns that asked | Our vehicle laboratory, and halt jobs | None |
| WB38 | **Signals afloat** | A high, quiet station that moves. [Below](#signals-afloat-wb38) | **Lets** her hear, pass on and find. **Stops** nothing. **Changes** where she lies at anchor. **Noticed by** far towns, ships, whoever is calling for help, and one day whoever would rather not be found | D'thorga Radio Framework, when it is there | None |
| WB39 | **At home, at sea, abroad** | Moored, she is a building with a hull: lit, warm, on shore power. At sea she is a convoy. Off somebody else's coast she **lies at anchor**: a place on the world map that people leave and return to, with her ship's boat (WB31) as the way ashore | **Lets** her be a base for weeks. **Changes** how far from home a season can be. **Noticed by** the town whose bay it is: some are glad, some ask how long | C# on WB17 | Low: the town's temper, never a theft without warning |

### Rooms that close (WB35)

**What we have.** The Osprey's walk-in cabin is one of the game's own **pocket maps**, small maps that lie on no world tile. Ours is made when the first person
walks in and removed soon after the last one leaves. It is laid out afresh from the vehicle's Def each time, so **nothing about the room is kept**, and anything
left lying is set down beside the vehicle ([how](systems/camping-and-life-aboard.md#walk-in-cabins)) [code]. There is no order to close it, and at sea "beside
the vehicle" is deep water. **Her rooms need three new things: memory, an order, and work that goes on without them.**

**"Collapsed at any time", taken literally [A]:** the ship holds her rooms as a list. A pocket map is only a way to look at that list and walk about in it.

| | Open | Closed |
| --- | --- | --- |
| **Furniture, its material, quality and wear** | Real buildings in a small map | A list on the ship. Nothing ticks |
| **Things lying about** | Real things | Packed in the ship, in their old cells. **Food goes to the galley's fridge or the hold**, so a closed room is never a free freezer |
| **People** | Walk, sleep, eat, talk | At their posts and berths, as any vehicle's riders |
| **The sick and wounded** | In beds, tended | In litter places, where our litter already lets a doctor aboard tend them |
| **Work half done** | At a bench | The unfinished thing is kept, with its work done so far |
| **Research, signals, engine watch, sleep, meals** | At the ship's posts | **The same posts, the same sums.** Opening a room never makes her better at her work |
| **Workshop bills** | Worked at the bench | At the post, one step each tenth of a game hour, from the hold's goods |
| **Dirt, air, warmth** | A room's own | One figure each for the whole ship |

| Rule | What it means |
| --- | --- |
| **The order is always there** | "Close the rooms". She also closes them when she leaves a map, when the last person walks out, and when her hull is in danger. A setting can close them after some minutes unwatched |
| **What makes it wait**, with the reason shown | A fire, a fight, a mental break, an operation under way, a birth. It then closes by itself when that is over. **Abandoning ship waits for nothing** |
| **If opening fails** | The game allows 127 maps in all, pocket maps included [code]. She says so, and works on closed |
| **One plan, one map** | All her rooms are one deck plan of about 9 by 21 cells, with walls and doors, never a map for each room. A map costs much the same to run at any small size [inferred] |
| **Nothing is ever in neither place** | The list is written and checked before the map is removed. The test for this row closes and opens a full ship a hundred times and compares |

**Which rooms, and which are only posts:**

| Room | Closed, always there | Walkable when open |
| --- | --- | --- |
| Wheelhouse, engine room | The helm, the outlook, the radar picture; our engines, pumps and power | No: she is steered from outside |
| Deck: winch, crane, towing post | Posts, worked in halt jobs | No: **nobody walks her open deck**, since Vehicle Framework's passengers are not drawn |
| Crew quarters: eight berths, a table, a galley | Sleep and meals by our life-aboard rules | **Yes, from the first day** |
| Hold | Cargo, as any vehicle's | No |
| Workshop, laboratory, radio room, sick bay | The container's post | **Yes, while that container is aboard.** A container not aboard is a blank wall |

**A candid word.** An open room costs a whole small map: wildlife, weather, power, gas and fire rules all run on it, and Vehicle Framework adds a part of its
own [code]. **What even the Osprey's little cabin costs has never been measured.** That measurement is already promised there, and it comes before any of WB35.
If it comes out dear, the ship is complete with her rooms closed, and the open plan becomes a treat at the mooring.

### What she can be given

Every row moves a figure that changes an outcome, and every one can be seen on her. First figures [A].

**Upgrades, kept for good.** One tree, first row at row 2, branching only where one needs the other:

| Upgrade | Needs | The outcome it changes | What is drawn |
| --- | --- | --- | --- |
| **Towing winch** | Nothing | A line parts in half as many rough tiles; picked up again in minutes | The winch drum and a taller post |
| **Salvage pumps** | Nothing | Water in her, or in a boat alongside, goes out twice as fast (WB40) | Two pump heads and hoses on the rail |
| **Deck crane and grab** | Nothing | Swaps containers in a third of the time; works a wreck (WB15) | The larger crane |
| **Second engine** | Nothing | One dead engine is no longer **adrift**, only slow. Burns a quarter more at full speed | A second funnel |
| **Strengthened bow** | Nothing | Strikes ice, rock and wreckage for half the damage. Sea ice stays closed | Plating at the bow |
| **Radar mast and searchlight** | Nothing | Sees a find or a raft in the dark or fog as well as by day; half as many groundings | The mast, a turning scanner, the lamp |
| **Tall signal mast** | Radar mast | Marine and VHF reach by its height; carries WB38's gear | The mast stands half as high again |
| **Survey winch and frame** | Deck crane | Opens WB37's deep work | The frame over her stern |

**Containers**, swapped in the four places:

| Container | The outcome it changes |
| --- | --- |
| **Laboratory** | Two research posts; samples are read aboard, in hours, not weeks later at home. With an [analyser bench](analyser-bench.md) fitted, the hi-tech grade |
| **Radio room** | An operator's post with HF, the watch on 16, and a second operator's place |
| **Workshop** | A broken part is made or mended at sea: the difference between adrift and late |
| **Sick bay** | Two beds that hold the wounded steady on the way home |
| **Rescue store** | A raft for twelve, a net, warm suits: more people brought out alive (WB43) |
| **Empty place** | Cargo, or a vehicle up to 2 by 4 on deck, or room to set down a salvaged hull's goods |

**The containers are real practice.** Australia's research ship Investigator (CSIRO, 93.9 by 18.5 metres, 60 berths [S]) carries up to 12 containers fitted as
laboratories [S, summary]. Ours is about a quarter of her length; four places are authored.

### Research afloat (WB37)

**Research points alone would be a bench with waves.** The vehicle laboratory we have already does that: people at its posts add to the colony's project, at
half speed under way [code]. What the sea adds is **knowledge used at sea**, and things a town cannot get for itself:

| Work | When | What it changes |
| --- | --- | --- |
| **The sounder** | Always running, a tile at a time | **A chart.** Charted coasts ground her half as often; wrecks are marked (WB15); another boat of yours uses the same chart |
| **Water samples** | A short halt; deeper with the frame | Where the fish are, before nets go over (WB25). Whether the water is foul, and from which side it comes: a lead for [D'thorga Chemistry](chemistry.md#finding-out-ch24-to-ch27) when it is made |
| **The bottom** | A calm day, the frame, half a day | A grab of the seabed: mostly mud, sometimes nodules worth a sample case, rarely something made by people |
| **The weather from out there** | Each six hours, by whoever has the watch | The [weather station's](weather-station.md#honest-odds-wx1) odds at home reach further on the side she is on: **your own ship sees tomorrow's weather first** |
| **For a town's research** | [Joint research by radio](radio-data-links.md) | Towns already ask for a weather log, a radar picture, HF soundings or samples (DL67). Some asks could only be met from the sea |
| **A quiet sky** | At anchor, in a calm | [The hydrogen line](radio-hydrogen-line.md) is drowned by a colony's own machines. An island bay has none. **A rolling deck is useless for it**: only at anchor, only in a calm |

### Signals afloat (WB38)

| Work | What it changes |
| --- | --- |
| **A high, quiet station** | No colony noise, and salt water is the best ground an HF antenna can have [C]. Far towns that home cannot hear are sometimes heard from her |
| **Passing calls on** | She lies between two places that cannot hear one another, and both can talk. A real use for a ship at anchor |
| **The watch on channel 16** (WB22) | Her mast hears a Mayday further off than a small boat's. **She is the one who answers** |
| **Two bearings make a place** | A direction finder at home and one aboard, a tile or more apart, put a cross on the map: a distress call, a lost convoy, a station that will not say where it is. This is EW12 of [electronic warfare](electronic-warfare.md) and DL36 of [data over the radio](radio-data-links.md). **No direction finder exists in our code yet** |
| **The satellite dome** | It is made for boats as well as trucks ([gear for talking to orbit](radio-orbit-gear.md)). Nothing to add but its place on her mast |

**Without D'thorga Radio Framework** the signal mast keeps its marine reach, the radio room is not offered, and nothing else is missing.

### What she costs to keep

**Crew:** two to sail, four to work, twelve to live aboard. **Fuel:** about four times the Trawler's for a tile, so sailing empty is a decision. **To build:**
engines, pumps, plates and winches as parts first, a season's work in a shipyard. All [A]. **To run on the computer:** [below](#cost-to-run); nothing is measured.

### The four questions, for the hero

| Question | Answer |
| --- | --- |
| **What she lets the player do** | Live and work at sea for a season; save people no small boat could reach; bring in wrecks; chart, study and listen where nobody has |
| **What she stops them doing** | Having everything aboard at once. Going up small rivers. Sailing short-handed |
| **How she changes the way they play** | The colony grows a waterfront and a second household. Voyages are planned: which containers, who goes, how much fuel |
| **Who else notices** | Towns that ask for her; ships that know her call sign; those she saved; the people at home who watch for her light; a hostile coast that sees her coming |

### What could make her not work

| Risk | What we would do |
| --- | --- |
| **Finding a way is too slow at 225 cells** | Measure before any picture is bought (card 10). Then 7 by 19, or a search of ours from berth to edge, kept once found |
| **She will not enter or leave some maps** | Boats that find no room at the edge are put on a random cell, with a warning [code]. She is refused a map that cannot take her, before she sails |
| **A jetty pens her in.** Bridges are no longer water to a boat | The mooring shows her berth, her basin and her way out, and refuses a bad place |
| **Open rooms are too dear** | Closed is the whole ship. Open stays for the mooring |
| **Closing a room loses something** | The hundred-times test, the list written first, and no release without it |
| **Other mods' furniture in her rooms** | Card 11 decides how much is let in |
| **She makes the small boats pointless** | Fuel, crew and creeks: the Dinghy and Trawler stay cheaper for anything small |
| **A Vehicle Framework update breaks boats** | One player reported ships unable to move on ocean tiles since the November update [players]. The check in the game comes first |
| **Nobody has a coast** | Passage (WB18) reaches the sea. **She herself is for coasts and Large Rivers, and the mod page must say so** |

## Part ten: the coaster and the ship's boat (WB30, WB31)

**A boat costs as much to make as a truck**, which is why Vanilla Vehicles Expanded has stopped at two. Each of ours is upgradeable from its first Def, meets
the [vehicle standard](vehicle-standard.md), and is unarmed, as the real ones are.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB30 | **The coaster** | A little cargo ship, about 4 x 10 [A]: a hold, a hatch, a wheelhouse aft. Her ferry fit has benches, or a ramp and **one vehicle** in the hold | **Lets** heavy trade and real ferry work. **Stops** at creeks. **Changes** a coastal colony's trade for good. **Noticed by** towns that live by what she brings | A vehicle and its pictures; `CompPhobosHold` for the vehicle | WB40 |
| WB31 | **The ship's boat** | A small boat carried by the large workboat, put over the side to land people where there is no quay, and to pick them out of the water | **Lets** any beach be a landing. **Stops** nothing. **Changes** where she can be useful: she stands off, the boat goes in. **Noticed by** whoever is on that beach | Our hold again; whether it can take and launch a boat is not yet read. Vanilla Vehicles Expanded's Dinghy could be the boat, so no new picture | WB40 |

**Is the coaster still worth making?** With a large workboat that carries containers, less so. She stays last, and may never be needed.

## What is left out, and why

| Left out | Why |
| --- | --- |
| **Ships you walk about on as you sail** | RimShips does it, at the cost of a live map for each ship, always. The owner turned that down for submarines for its performance (10 Nov 2026), and for this boat asked for rooms that **can be collapsed at any time** (3 Dec 2026). WB35 is that: no open deck to walk, and nothing running when closed |
| **Fighting at sea** | No map to fight on, and it is not the idea. Armed strangers ask, and can be paid, outrun or refused, behind a switch that starts off |
| **Boat fishing on a map** | Written already, by Vehicle Framework |
| **True tides and currents** | One wait for the tide is enough. Real guidance for crossing a river bar is to go in on a rising tide and never on the ebb [S, summary]; a table of tides for each coast would be a chore to read for one decision |
| **Storms that wreck a boat at her mooring** | A loss from an ordinary night, with nothing the player did. "Everything on" is read as the danger of going out, not of staying home [A] |
| **Raiders arriving by boat on your map** | Vehicle Framework's own switch for raiders is off. A friend's boat at your jetty is now WB33, by a way of our own |
| **More hulls for their own sake** | Age of Sail and Boats (Continued) have them, and the sea rules here work on any Vehicle Framework boat |
| **Anything for submarines** | On the back burner, out of view (owner, 20 Nov 2026). WB1 and WB2 skip a submersible by its comp |

**Where I would stop.** Before her first picture is bought, if the measurements of slice 3 come out badly; the harbour, the passage and the sea stand by
themselves. If the sea itself does not please, after slice 2: a large ship would not mend it.

## Other factions' boats

| Where | What happens |
| --- | --- |
| **In a raid on us** | Nobody comes by boat today. If Vehicle Framework switches that on, nothing here changes it: our sea is on the world map only |
| **Parked at a base we attack** | A boat there is a boat like any other; moorings of other factions' bases are not drawn. Holed over deep water, she founders as ours do (WB40), and her people are in the water: **helping them is a choice that their side remembers** |
| **One we capture, or a derelict we keep** | She gets our systems as any vehicle does, with the faults she was found with. Keeping somebody's boat costs goodwill with them if they are alive to mind (WB14) |
| **At sea** | Other working boats are people met in a window, never vehicles that run. A derelict becomes a real vehicle only when taken in tow |

## Where it lives

**In the mods we have** [O, card 3], by the rule "fewer, broader mods":

| Piece | Where |
| --- | --- |
| The sea rule, the salvage share, the odds of a find: game-free, with tests | **D'thorga Framework** |
| Limits, finds, adrift, aground, foundering, towing, moorings, passage, contract kinds, rooms that close | **D'thorga Framework's vehicle part**, so they work on **any** Vehicle Framework boat |
| Figures for the Dinghy and Trawler; the jetty and its board, the lighthouse, the large workboat and her containers | **D'thorga Vehicles** |
| The watch on 16, ships on the air, the sea forecast | **D'thorga Radio Framework**, when both are there |
| A better forecast | **D'thorga Weather**, if it is made |

**Needs:** Vehicle Framework and one boat from anywhere. **Odyssey** for fish and for island and harbour maps; without it, plain coasts. **What a next game would
need:** its own boats, map and finds. The sea, the salvage share and the clock of somebody in the water are game-free.

## Cost to run

Stated first; nothing is measured.

| Work | How often |
| --- | --- |
| The sea at a tile | When a boat convoy enters a tile, and once a game hour while one is at sea. Some dozens of sums |
| A find, heavy weather, going aground | One look for each tile entered, as bogging does |
| Adrift, foundering, people in the water | One step each tenth of a game hour, for that boat only |
| Coast, island and lake lists | Once for each world, when first asked |
| A route for passage; the harbour board | When the player opens the window, and once a game hour for a boat that is late |
| The lighthouse and channel 16 | Once a game hour; nothing when no boat is out |
| The large workboat finding a way on a map | Each order, and each time it is blocked. **Over twenty times the Trawler's looks for a step, unmeasured** |
| Her rooms, open | One small map, as long as they are open. **Unmeasured** |
| Her rooms, closed | Nothing of their own; her posts run on the steps vehicles have |
| Nobody at sea | **Nothing at all** |

## Saves and removal

| Saved | When removed |
| --- | --- |
| A convoy's hold or drift, the last tile it was looked at on | Vehicle Framework's boat caravans go on as before |
| Places: a moored boat, a raft, an island find, passage under way | **Boats and people inside our places would be lost.** As with our depots today: fetch them first. The mod page must say so |
| **The large workboat's rooms**: the list of furniture, goods and work half done. An open room is also one of the game's pocket maps | **All of it goes with her.** Open rooms are closed, and their people put out, before removal: the mod page must say so |
| How far a boat has sunk; people held by a raft or planks | Those people would be lost: fetch them first |
| Marks, the chart, the logbook; a ship's name and course | Gone, harmless |
| Our jetty, lighthouse and boats | Gone as any mod's buildings and vehicles |
| **Never saved**: wind and waves | Worked out each time |

**Changing the sea's figures later changes the sea of a running game** at the next hour. That is harmless: no one can be caught in yesterday's forecast.

## An order of slices (agent's default)

The owner fixed two things: **harbour and jetty first**, and **passage in the second slice**. The rest is the agent's order, for the owner to revise.

| Slice | Rows | Why here |
| --- | --- | --- |
| **1. Harbour and jetty** | WB16, WB17, WB32, with WB1 whole, WB2's reading and slowing, WB3, and cargo from WB19 | [O]. A waterfront on the boats there are, safe landings elsewhere, work to sail for, and the sea to look at. **Nothing here can harm a boat** |
| **2a. Passage, and what is out there** | WB18, WB4 (the first seven finds), WB5, WB9, WB12, WB24 | [O] for passage. The adventure, with adrift and being fetched as its gentlest trouble |
| **2b. The sea's danger** | WB8, WB10, WB11, WB40, WB41, WB42, WB43 | **On from the start** [O], so the chain arrives whole, in one go |
| **3. The large workboat** | **Two measurements first** (below), then WB29, WB31, WB36, WB13, WB14, and WB34 with the workshop, the sick bay and the rescue store | **The hero, as early as she has a sea to work in.** With her rooms closed she is complete. Towing and the reward are her first trade |
| **4. Her rooms, her science, her voice** | WB35, WB37, WB38, WB39, WB22 | What the owner asked of her by name: rooms, research, signals |
| **5. A busy coast** | WB33, WB19's other kinds, WB6, WB20, WB21, WB23 | Callers, islands, lights, ships met by name |
| **6. Deeper** | WB7, WB15, WB44, WB25, WB26, WB27 | Boarding a ship; working a wreck; raising your own |
| **7. Perhaps** | WB30, WB28 | The coaster and the trailer |

**Could she come sooner?** Yes: straight after slice 1, if the owner would rather have the ship than the passage. She would then sail a sea with nothing in it
and nothing to fear. The agent's lean is the order above, with **her measurements and first pictures begun during slice 2**, so that she waits for nothing.

**The two measurements**, before a picture is paid for:

1. **A hull of 9 by 25 finding her way** on a coast map of 325 by 325, beside a Trawler and a 7 by 19 hull: a recording with the game's profiler, the owner's
   word first. It needs a plain hull to sail (card 10).
2. **An open cabin.** The Osprey's, with somebody in it, as already promised in [its record](archive/vehicle-cabins.md): what a pocket map costs among the
   owner's mods.

**Before slice 1, three checks in the game**, short ones: does an ordinary Trawler trip across open sea work in the owner's game now, with Waves active; can a
boat caravan carry somebody picked up on the way when every seat is taken; does a crew get on and off a coast map cleanly.

## Pictures needed

All in the world, so bought, one card each ([paid rules](paid-image-generation-rules.md)). **No stand-in boats**: a boat waits for her picture.

| Slice | Pictures |
| --- | --- |
| 1 | **The mooring post and fenders; the harbour board.** A small world-map icon for a moored boat |
| 2a, 2b | Small icons: adrift, a find, passage, a raft. **The life raft and floating planks**, seen on a map |
| 3 | **The large workboat** (below). The workshop, sick bay and rescue containers |
| 4 | The laboratory and radio containers; furniture for her rooms only where the game has none that fits |
| 5 | **The lighthouse**, lit and unlit; buoys of two colours |
| 6 | A listing hull to board; its deck and inside; our own boats sunk in the shallows |
| 7 | The coaster, bare and in her ferry fit |

**The large workboat's set, planned whole before the first picture:**

| Piece | Views | Note |
| --- | --- | --- |
| **Bare hull** | North, east, south | The aft deck **empty**, four container places marked, a small crane and towing post, no mast, one funnel. Every upgrade is drawn over it |
| **Paint mask** | The same three | By region: hull, wheelhouse, deck |
| **Eight upgrades** | Three each, small | The winch, pumps, larger crane, second funnel, bow plating, radar mast and lamp, tall mast, stern frame. The scanner turns, so it is a piece of its own |
| **Five containers** | Two or three each | Drawn once, used in any of the four places, and standing on the jetty |
| **Damage looks, lights by night** | Three each | As the C-27J has |
| **Low in the water** | None bought | Listing and settling (WB40) by tilting and shading what there is [A] |

**Size is not the problem:** about 11 by 28 cells with her margin, at 128 pixels a cell, is 1,408 by 3,584, and the C-27J's picture, which we ship, is 4,080 by
3,240. **Holding her together is:** around fifty pictures must agree with one hull, so the hull is chosen first, alone, at the size the game shows it. Small
pieces go on small canvases, to spare video memory. **A cap on what she may cost is asked by card** once the list is final; none is guessed here.

## Cards for the owner

**Answered on 3 Dec 2026.** Every option stays as it was offered; the agent's lean is first in each row.

| # | Question | Options | Answer |
| --- | --- | --- | --- |
| 1 | What comes first? | **The sea itself, on the boats there are** (slice 1) · Our own workboat first · The harbour and jetty first | **"Harbour and jetty"** |
| 2 | How dangerous is the sea as it comes? | **Parts and cargo at risk, warned; losing a boat or people is a switch that starts off** · Everything on, losses too · Waves only slow you; nothing is ever harmed | **"Everything on"**: boats and people can be lost from the start, always with warnings and choices on the way. Armed strangers are read as a separate matter (card 14) |
| 3 | Where does it live? | **D'thorga Framework and D'thorga Vehicles** · A small mod of its own, D'thorga Boats | **Framework and Vehicles** |
| 4 | A boat left on a shore | **Stays until you come back, anywhere; towns add a watch, fuel and repairs for a fee** · Stays only at a friendly town or your own jetty · Vehicle Framework's 15 to 30 days stay as they are | **Stays anywhere; towns add services for a fee** |
| 5 | What is found at sea | **Choices in a window first; maps later, for islands and the few ships worth boarding** · Always choices, never a map · Every find opens a map | **Choices first, maps later** |
| 6 | Our first own boat | **The workboat: tow, lift, rescue** · The coaster: cargo and people · A pilot or rescue launch, small and fast · None: the sea is enough | In the owner's own words: **"A properly LARGE workboat with perhaps some room for research and signals given the right upgrades. We'll even make use of pocket rooms that can be collapsed at any time for performance reasons. I want this to be a hero feature in its own right and given how large the coast can be on some maps, especially my current one, a VERY LARGE workboat is very workable."** |
| 7 | Passage for colonies with no boat (WB18) | **Yes, in slice 2** · Yes, later · No: the sea is for those with boats | **Yes, in slice 2** |
| 8 | Vehicle Framework's drowning roll | **Draft a report for the owner to post** · Leave it · First watch a boat sink in a test colony, then decide | **"Perhaps we can come up with our own solutions to this."** No report for now; [part four](#part-four-a-sinking-of-our-own-wb40-to-wb44) is the answer |

**New, not yet answered.** The agent's lean is first in each row.

| # | Question | Options | Answer |
| --- | --- | --- | --- |
| 9 | How large is she? | **9 by 25 cells**: both stretches of your sea, Large Rivers, four containers · 7 by 19: fits more coasts, lighter to run, two containers · 11 by 31: grander, Huge Rivers only, shut out of one stretch of your sea | |
| 10 | Measuring her before paying for pictures. It bends your rule against stand-in boats | **A plain hull for one measurement on this PC, never installed for play and never published** · Estimate from a smaller vehicle, and accept the risk · Buy the hull picture first, then measure with it | |
| 11 | Furnishing her rooms | **Fixed rooms from what is fitted, with free floor where you set your own furniture** · Fixed rooms only: simplest, and nothing can go missing · Free building inside, walls and all: most freedom, hardest to close safely | |
| 12 | When are her rooms open? | **Only when you open them; they close when you say, when all have left, and when she sails off a map** · They open by themselves whenever somebody wants a bed or a meal at the mooring · Open all the time at home, closed at sea | |
| 13 | What does she do first, beyond towing and rescue? | **Signals, then research**: the radio is there already, so it is the smaller step · Research, then signals · Both together, in one larger slice | |
| 14 | Armed strangers at sea, much later | **A switch that starts off**: how the agent read "Everything on" · On with the rest · Leave them out altogether | |

## Limits and unknowns

| Unknown | What it touches |
| --- | --- |
| **Nothing was tried in the game** | "Trades at a coastal town", "cannot leave a boat at sea", "everyone is put ashore from a sunk boat" and "a lost boat's place would open on sand" are read from code |
| **The cost of a hull of 225 cells, and of an open room** | "Over twenty times the Trawler's looks" is counted from the code, not timed. Both are measured before slice 3 |
| **Only one coast was measured**, the owner's current map | What fits elsewhere was reckoned by scaling. Many colonies have no coast at all, and will meet this through passage, rivers and the radio |
| **Turning a long hull in a harbour, boarding from a jetty, a floating holder on deep water** | Read or reasoned, never tried |
| **How Waves and our sinking meet** | Planned from Waves' published API and Defs. Its author has not been asked, and its swimming was not tried with a boat's crew |
| **Boats that cannot move since Vehicle Framework's November update** | One person's report, about another mod's ships. It matters before anything here is worth building. Vehicle Framework's own comments cannot be read by visitors |
| **Somebody rescued needs a seat** | Vehicle Framework refuses to form a caravan with people unseated [code]; what it does with one who joins a boat at sea was not read |
| **Aircraft over water** | Whether a helicopter of ours could lift people from a boat at sea was not read. A fine rescue, not promised |
| **The sea does not match the weather on a colony's own map** | The game chooses each map's weather alone. Raising the waves near a map in storm is a small kindness to try |
| **All shares, odds, prices, crews, fuel, pump and sinking times** | Authored, outside what is marked [S]. A test should play some thousands of days and print the true mix |
| **Ships of her own size** | Investigator is nearly four times her length. Harbour tugs of 25 by 9 metres are general knowledge, to be sourced before her art |
| **The US Coast Guard's survival table** | Looked for, not found in a form that could be checked, so not used |

## Sources

| For | Source |
| --- | --- |
| The sea and boats | **NOAA, National Centers for Environmental Information**, [World Ocean Database, sea state (WMO code 3700)](https://www.nodc.noaa.gov/OC5/WOD/CODES/s_18_sea_state.html): names and heights [S]. |
| The sea and boats | **European Union, Directive 2013/53/EU**, [Annex I, part A](https://www.legislation.gov.uk/eudr/2013/53/annex/I/division/A/2020-01-31) (as kept on legislation.gov.uk): the design categories; stability, load, life raft stowage, strong points for anchoring, mooring and towing [S]. |
| The sea and boats | **National Weather Service**, [marine warning definitions](https://www.weather.gov/marine/cwd): small craft advisory, gale, storm [S]; [the Beaufort scale](https://www.weather.gov/mfl/beaufort): winds and how the sea looks [S]. |
| The sea and boats | **A. Allen and J. Plourde, US Coast Guard Research and Development Center**, [*Review of Leeway: Field Experiments and Implementation*](https://apps.dtic.mil/sti/pdfs/ADA366414.pdf), CG-D-08-99, April 1999, and the Coast Guard's leeway field tests: a fishing vessel's 4% of the wind came from a 1994 test off Florida, seen in a search summary only, so **which report holds the figure must be checked** [S, summary]. |
| The sea and boats | **Government of New South Wales**, [navigating coastal bars](https://www.nsw.gov.au/driving-boating-and-transport/using-waterways-boating-and-transport-information/waterways-and-designated-areas/navigate-coastal-bars-locations-webcams-boating-safety-advice): the rising tide, life jackets [S, summary]. |
| Distress, salvage and lights | **UK Maritime and Coastguard Agency**, [GMDSS VHF DSC procedures for small boat users](https://www.gov.uk/government/publications/gmdss-sea-areas-and-procedures-for-small-boat-users/gmdss-vhf-dsc-procedures-for-small-boat-users): channel 16, Mayday, Pan-Pan, what to do on hearing one [S]. |
| Distress, salvage and lights | **International Convention on Salvage, 1989**, [text at the University of Oslo](https://jus.uio.no/english/services/library/treaties/07/7-04/convention-salvage.html): articles 10, 12, 13 and 16 [S]. |
| Distress, salvage and lights | **International Association of Marine Aids to Navigation and Lighthouse Authorities**, [Recommendation R1001, the Maritime Buoyage System](https://www.irishlights.ie/media/62985/R1001-Ed20-The-IALA-Maritime-Buoyage-System.pdf) (Irish Lights' copy): regions A and B [S, summary]. |
| Distress, salvage and lights | **Encyclopaedia Britannica**, [lighthouses: intensity, visibility and character of lights](https://britannica.com/technology/lighthouse/Intensity-visibility-and-character-of-lights): a light's reach by its height [S, summary]. |
| Cold water, and the people in it | **Transport Canada**, *Survival in Cold Waters* (TP 13822, 2003), [chapter 1](https://bac-lac.wayback.archive-it.org/web/20061209225100/http:/www.tc.gc.ca/MarineSafety/tp/Tp13822/chapter-1.htm) and [chapter 2](https://bac-lac.wayback.archive-it.org/web/20061209225100/http:/www.tc.gc.ca/marinesafety/TP/Tp13822/chapter-2.htm), as kept by Library and Archives Canada: the four stages, the times at 5, 10 and 15 °C, deaths after rescue, and Wallingford and others' 889 metres as cited there [S]. The clocks for suits, rafts and the dark are ours. |
| Cold water, and the people in it | **M. Ducharme and D. Lounsbury**, 2007, on self-rescue by swimming, through a [Government of Canada notice](https://www.canada.ca/en/news/archive/2007/06/to-swim-not-swim-safety-cold-water-that-is-question.html): decide early and keep to it [S, summary]. |
| Working ships | **CSIRO, Marine National Facility**, [RV Investigator's specifications](https://www.csiro.au/en/about/facilities-collections/MNF/Research-vessel-Equipment-Data/RV-Investigator/Specifications): size, berths, winches, stern frame, weather radar [S]; up to 12 container laboratories [S, summary]. |
| Code, summarised in our own words | **RimWorld 1.7** (Ludeon Studios): `MapGenUtility`, `StorytellerComp_CategoryIndividualMTBByBiome`, `TileMutatorWorker_Harbor`, `WaterBodyTracker`, `FishingUtility`, the Ocean and Lake biomes, the river Defs. |
| Code, summarised in our own words | **Vehicle Framework** (Smash Phil), published source of 17 Nov 2026: `Ext_Vehicles.CoastalTravel`, `WorldVehiclePathGrid`, `EnterMapUtilityVehicles`, `Patch_CaravanHandling`, `StashedVehicle`, `FeatureFlags`, `VehiclePawn_Health`, `VehiclePawn_Handlers`, `HealthHelper`, `VehiclePathFinder`, `RegionSourceNormal`, `MapGridOwners`. |
| Code, summarised in our own words | **RimWorld: Waves** (Patrick Schwarzer): its published API page, Defs and texts. |
| Code, summarised in our own words | **Ours**: `RoadWork`, `RoadDangers`, `RoadGround`, `LostConvoys`, `CompPhobosHold`, `CaravanRules`, `RareStations`, `VehicleCabins`, `CabinLayoutRule`, `CompPhobosFieldLab`. |

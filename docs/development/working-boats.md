# Working boats: the sea as a place to go and a trade (3 Dec 2026)

**Status (3 Dec 2026):** design only, for the owner to steer; each slice waits for the owner's word. Nothing here is tested in game.

**Where it came from:** the agent's suggestion of 3 Dec 2026, to which the owner said yes: "Working boats, on the surface rather than submarines. Think ferries,
a small cargo coaster, a salvage tug, harbours, lighthouses and marine radio. Weather and waves would matter, and you'd never quite know what you'd find out
there. Vanilla Vehicles Expanded already gives you boats, so I'd first check what it and other mods cover."

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]** read on 3 Dec 2026
in RimWorld 1.7, in Vehicle Framework's published source, or in ours; **[Defs]** from the Def tools on the owner's mod list; **[players]** a comment on a mod's
Workshop page: one person's report, not checked by us; **[S]** a source read for this record; **[S, summary]** read only as a search summary, to be read in full
before a figure is used; **[C]** general knowledge, unsourced.

## Read this first

- **The sea is empty today.** No event in the game can happen to a caravan out at sea, and a map opened there comes out as **sand** [code]. So there is nothing
  to collide with, and everything found out there must be ours.
- **The boats are already there, and so is most of what they need.** Vanilla Vehicles Expanded's **Dinghy** and **Trawler** cross oceans now; our engines,
  marine radio, galley, halts, contracts and breakdowns already work on them. **The first slice needs no new boat and no bought picture.**
- **One rule carries the whole idea: the waves.** Each sea tile has a wind and a wave height at each hour, worked out and never saved. Storms really travel, so
  they can be watched, forecast and waited out.
- **Every boat has a wave height she was made for.** Below it, an ordinary trip. Above it, the player is told the odds and chooses.
- **What is found is a choice, not a fight**: a drifting boat with nobody aboard, a raft with somebody on it, a light on an island nobody has mapped.
- **Two things stop a boat being useful now, and both can be put right**: at sea a crew cannot leave a boat that has stopped for good, and a boat left on a
  shore **vanishes with its cargo** in 15 to 30 days [code].
- **Fishing from boats is already written in Vehicle Framework, and switched off in its released build** [code]. We do not build a rival.
- **An inland colony gets the sea too**, by paying for passage at a coastal town (WB18). Without that, most colonies would never see any of this.
- **It joins D'thorga Vehicles and D'thorga Framework.** No new mod. **Submarines are not touched.**

## What is there already

### The mods (Workshop pages and comments read on 3 Dec 2026)

| Mod | State | What it gives | What it leaves |
| --- | --- | --- | --- |
| [Vanilla Vehicles Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=3014906877) (active) | 1.7, updated 14 Nov 2026 | **Two boats**: the **Dinghy** (2 x 4 cells, cargo 250) and the **Trawler** (2 x 5, cargo 750, **one driver and one passenger**) [Defs]. Its author, 26 Oct 2026: "I have no plans for more boats at the moment, simply because they have very niche uses as almost no maps player pick have bodies of water" | Everything round the boat: harbour, work, weather, finds |
| [Alpha Vehicles - Age of Sail](https://steamcommunity.com/sharedfiles/filedetails/?id=3177395100) | 1.7, 14 Oct 2026 | Nine sailing ships | Modern boats, traders by sea. 15 Nov 2026: "Boats don't work anymore - when drafted they can't move anywhere on ocean tiles" [players] |
| [Boats (Continued)](https://steamcommunity.com/sharedfiles/filedetails/?id=3017479589) | 1.7, 16 Nov 2026 | Galleon, caravel, paddle steamer, fishing boat, rowing boat | Crews report being unable to get ashore or leave a map [players] |
| [Fishing Boats (Continued)](https://steamcommunity.com/sharedfiles/filedetails/?id=2932093144) | 1.7, 16 Nov 2026 | A sailing boat, a launch, harbour decorations | "Couldn't find a way to park the boat and continue on foot" [players] |
| [RimShips](https://steamcommunity.com/sharedfiles/filedetails/?id=3689132119) (subscribed, switched off) | 1.7, 2 Dec 2026; needs Odyssey | **Ships you build and walk about on**, like a gravship: sea maps, fleets, docking at coastal towns | Says itself that it is mostly made by AI, with stand-in art, and to save before using any feature |
| [RimWorld: Waves](https://steamcommunity.com/sharedfiles/filedetails/?id=3831078430) and [Living Waters](https://steamcommunity.com/sharedfiles/filedetails/?id=3834245888) (both active) | 1.7, 26 Nov 2026 for Waves | Surf on the beach; the look and sound of fresh water, **on a map** | Waves do nothing to a world-map trip. 22 Nov 2026, Waves: "Issue with VF and boats ... 10 jobs in one tick error" [players] |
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
| **Sinking on a map** | Over deep water the boat and its cargo are gone, and each person is rolled for drowning | `VehiclePawn_Health` [code] |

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
| **A hold that takes another vehicle** (`CompPhobosHold`) | [The C-27J](vehicle-c27j.md) | A car ferry is possible later |
| **Townsfolk who help and move cargo, called by radio** | [Town help](town-help-by-radio.md) | A harbour town is one of them with a quay |

**One gap of ours, found on the way:** "what is lost stays" puts a lost convoy where it stopped, and opens a small map when someone comes. For a **boat** that
place is a water tile, so that map would be sand [inferred from the code, not tried]. WB7 is the cure; until then the place should be the nearest coast.

## The four questions, for the whole

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Put to sea with a reason; find things nobody placed; earn by carrying, towing and saving; reach islands; help, and be helped |
| **What it stops them doing** | Crossing an ocean in a dinghy in a gale as if it were a good road |
| **How it changes the way they play** | The sky over the sea is looked at before a trip. A fuel margin, a spare pump and a radio become the difference between a story and a disaster. A coast becomes worth settling |
| **Who else notices** | Coastal towns (goodwill, fees, gossip), ships and stations on the air, the people rescued, the colony waiting for a boat that is late |

```mermaid
flowchart LR
    Port[In port] -->|"the sea now, and the outlook"| Ask{Sail?}
    Ask -->|wait| Port
    Ask -->|sail| Sea[At sea]
    Sea -->|most days| Coast[Another shore]
    Sea -->|a find| Find[Take it, help, tow, mark it, leave it]
    Sea -->|above her limit| Rough[Slow, ride it out, turn back]
    Sea -->|engine or hull| Adrift[Adrift: mend, call, or drift ashore]
    Find --> Coast
    Rough --> Coast
    Adrift -->|mended, towed or washed ashore| Coast
```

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

**The names are the sailor's own**, from the World Meteorological Organization's sea state code [S]:

| Wave height | Called | [A] A fair share of the time |
| --- | --- | --- |
| Under 0.5 m | Calm to smooth | 20% |
| 0.5 to 1.25 m | Slight | 30% |
| 1.25 to 2.5 m | Moderate | 28% |
| 2.5 to 4 m | Rough | 15% |
| 4 to 6 m | Very rough | 6% |
| 6 m and more | High, very high, phenomenal | 1% |

**What she was made for (WB2)** borrows the European Union's four design categories for small craft [S]. The law is for pleasure boats; using its steps for
working boats is a simplification [A].

| Category | Waves up to | Wind up to | Which boats [A] |
| --- | --- | --- | --- |
| D | 0.3 m | Force 4 | A raft, a rowing boat |
| C | 2 m | Force 6 | **The Dinghy**; any open boat of 4 cells or less |
| B | 4 m | Force 8 | **The Trawler**; boats of 5 to 7 cells |
| A | Above 4 m | Above force 8 | Our workboat and coaster; ships of 8 cells or more |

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
| **Smoke on an island** (WB6) | Note it. Go | Opens the island as a place for some days; landing is slice 2 |
| **Another working boat** | Trade alongside. Ask for news: the sea ahead, one thing they saw | A coastal faction at peace with you |
| **Whales, a glowing sea, a night with no wind at all** | Stop a while | A good memory for everyone aboard. **No reward, and it should stay so** |
| **A wreck under the sounder** | Mark it | A position, for salvage later (WB15) |

**More for later, recorded:** a drifting mine; a container ship's deck cargo over ten tiles; a fog bank with a bell in it; a ship on the radio that never
answers; armed strangers who ask for part of the cargo (their own setting, off).

**The sea must not pay by the mile.** Finds are rarer near home, rarer on a route sailed often, and their worth follows the game's own points for the colony
[A]. The best ones cost time, fuel or a risk.

**Islands need no new map**: a land tile with no land neighbours is an ordinary tile the game can generate, and a boat may enter it because it touches the ocean
[code]. **Getting off again is the unknown.** Players of two boat mods report trouble leaving maps and forming up on islands [players]. Slice 2 starts with that
check.

## Part three: when it goes wrong (WB8 to WB12)

**The rule for this part: trouble comes as a chain with a choice at each link, never as one roll.**

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB8 | **Heavy weather** | Above her limit she takes water. **First** deck cargo goes, **then** a part is hurt (cab glass, navigation lights, pump, steering), **then** the engine stops. At each step: turn back, run before the wind, or lie to and wait | **Lets** a crew save her by acting early. **Changes** who skippers, and what is lashed down. **Noticed by** every system of ours it wets | C#: a tile look like bogging's; damage by our own parts | **Moderate** [A]: cargo and parts, a piece at a time, shown beforehand. **On** |
| WB9 | **Adrift** | No engine, no steering or no fuel: she moves with the wind, about a tile a day in a fresh breeze, and is slow to find. The crew can mend her (our repairs, aboard), rig a tarpaulin for a sail, call, or wait for a coast | **Lets** a dead boat have a future, which she has not today. **Changes** spares, fuel and a radio into things you pack. **Noticed by** anyone who hears the call; the alert at home | C# on EM1's alert and the halt jobs | Low to moderate: food and time |
| WB10 | **Aground** | Coming in to a coast or river in the dark, in surf, or where there is no light. Wait for the tide (6 hours at most [A]), put cargo off her, or be pulled off | **Lets** hurry cost something. **Changes** arriving by night. **Noticed by** lighthouses and buoys (WB20, WB21) | C#: bogging's hold with other words | Low: time, a little hull. **On** |
| WB11 | **Leaving her** | A **life raft** and **life jackets**, as fittings. If she is lost, everybody in a raft is alive, adrift, and has a radio beacon if one was bought | **Lets** a lost boat not be lost people. **Changes** what a careful skipper buys first. **Noticed by** whoever is listening | C#, two fittings, a raft as a place on the world map | See the switch below |
| WB12 | **Being fetched** | A Mayday or a Pan-Pan, heard by whoever is in reach: your station, another boat of yours, a coastal town at peace with you, a ship. They answer with a time, and come | **Lets** the player be the one who is rescued. **Changes** what a coastal friend is worth. **Noticed by** the town: fuel, a tow to its quay, a favour owed | C# on [town help](town-help-by-radio.md) | None |

**Adrift, in figures.** The US Coast Guard's field tests found a fishing vessel drifting at about 4% of the wind speed [S, summary]. In a 20 knot wind that is
0.8 knots, 36 km a day. A world tile is about 30 km across in our own measure ([world elevation](world-elevation-and-descents.md)), so **about a tile a day**.

**Turning the sea's worst on or off:**

| Switch | Default | Grade [A], and why |
| --- | --- | --- |
| **Heavy weather harms boats** | On | Moderate: some cargo, some parts, warned by the pane before and at each step |
| **Boats and people can be lost at sea** | **Off** | High: a whole boat at once, perhaps with people. Off, a boat past the last link is left adrift and leaking, and can always be mended or fetched |
| **Boats can run aground** | On | Low: a few hours |
| **Armed strangers at sea** | **Off** | High: goods at once, from a boat with nowhere to go |

**On a map, a sunk boat is Vehicle Framework's business.** Read in its source, and **its author's to mend, not ours**: the drowning roll looks upside down. A
healthy person drowns 35 times in 100, and a badly hurt one never does; and the two letters that follow look swapped [code, not tried in game]. A report can be
drafted if the owner wants one.

## Part four: towing and salvage (WB13 to WB15)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB13 | **The towline** | A strong post, a long line and a boat with the power. One boat takes another in tow on the world map | **Lets** a wreck come home. **Stops** the pair going fast: the sea's limit is the weaker boat's. **Changes** what an engine is for. **Noticed by** the waves: lines part in a bad sea, and the tow must be picked up again | C#, its own small rule: our recovery tow on land refuses boats [code] | Low |
| WB14 | **The reward** | Bring in somebody's boat and they owe you a share; bring in nothing and they owe you nothing | **Lets** a trade exist on skill and nerve. **Changes** whether you go out in bad weather, because danger pays. **Noticed by** the owner's faction: goodwill, or a grudge if you keep her | A rule of one page, with tests | None |
| WB15 | **Off the bottom** | A wreck you marked is worked from above: a grab and a winch, days of it, in calm seas only | **Lets** a mark in the logbook be a season's plan. **Noticed by** other salvors, if you take too long | A halt job with a store that runs down | Low |

**How the reward is worked out** is real law and makes a better game than a price list. The International Convention on Salvage of 1989 says [S]:

- **No useful result, no pay** (article 12).
- What counts (article 13): the value saved, the danger, the skill, the time spent, the risks run, how quickly you came, and the gear you kept ready.
- The reward is never more than what was saved (article 13).
- **People owe nothing for being saved** (article 16), and every master must help anyone in danger of being lost at sea, so far as the ship is not in serious
  danger (article 10).

Ours [A]: **15% of the value saved, up to 50%**: more for a worse sea, for a casualty near the rocks, and for coming within a day. Example: a trawler and cargo
worth 3,000 silver, brought in through a rough sea the same day, pays 1,100. A person pays nothing and is worth more: goodwill, and somebody who will tell the
story.

**Sailing past.** If a Mayday is heard and nobody goes, the crew mind, and so do the caller's people if they learn who was near. Having no fuel or being above
her own limit is a reason everyone accepts [A].

## Part five: harbours, passage and work (WB16 to WB19)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB16 | **A jetty of our own** | A mooring post and fenders on the game's own bridges. A boat beside it is **moored**: loaded by hand from the planks, fed with shore power, water and fuel | **Lets** a harbour grow on a beach. **Changes** where the base faces. **Noticed by** our vehicle pipes and leads, the fleet board, people who fish from its end | One or two buildings, bought art; our leads and refuelling exist | None. **A moored or parked boat is never lost to weather** [A] |
| WB17 | **Left safely on a shore** | A command beside Vehicle Framework's: the boat is drawn up or anchored and **stays until you come back**. At a friendly coastal town, for a small fee, she is also watched, filled and mended | **Lets** a crew land and walk inland for a season. **Stops** the silent loss after 15 to 30 days. **Noticed by** the town | C#: the kind of place our [lost convoys and depots](vehicle-emergent-play.md) already are, which never runs out | None: it takes one away |
| WB18 | **Passage** | At a coastal town, a caravan with no boat pays a skipper and is landed at another coastal town. It travels as a place on the map, meets the same sea, and may see the same things | **Lets** an **inland** colony use the sea, with no boat, no harbour and no research. **Stops** nobody: land vehicles wait for a ferry that can hold one. **Changes** which towns are near. **Noticed by** the town (trade), and the skipper, who has a name and opinions | C#, one travelling place; routes over water worked out when asked | As WB8, gentler: the skipper will not sail above the boat's limit |
| WB19 | **Work from coastal towns** | New kinds of the contracts there are: **cargo** by sea, **people** to carry, **a tow**, **a search** for a boat overdue, **stores to a lighthouse** | **Lets** a boat pay for herself. **Changes** who you know. **Noticed by** goodwill, the town's own shortages, the next offer | Def kinds in `PhobosContractDef`, and a check that the place is on a coast | As contracts; the search has the sea's |

**What we do not need to make:** a town's harbour. Boats already arrive and trade at any coastal town [code], and Vehicle Framework can move towns nearer coasts
as a world is made, by its own setting [code]. A small drawing of a quay on a town's map would be decoration.

**Seats decide the ferry.** The Trawler takes **one** passenger. People as a trade wait for our own boat (WB30).

## Part six: lights and voices (WB20 to WB24)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB20 | **The lighthouse** | A tower on your coast with a lamp and its own rhythm of flashes, chosen by you. Lit by power or by oil. **A keeper's round** each evening: wind, trim, log | **Lets** boats come in at night: far less running aground within two tiles [A]. **Changes** the evening of whoever likes a quiet job. **Noticed by** strangers at sea, who steer for it: the castaway who lands on your beach **saw your light**; coastal towns, who are grateful | One building, bought art; a small daily job; C# | None |
| WB21 | **Buoys and leading lights** | Set out from a boat, for a river mouth or a channel of your own map's tile | As the lighthouse, for one tile | XML and little C# | None |
| WB22 | **The watch on channel 16** | Whoever sits at a station with the marine set hears distress calls from boats, as RN29 hears strangers now | **Lets** the colony be the one who answers. **Changes** a night at the radio. **Noticed by** the caller, and your boat if she is nearer | C# in the radio, on what is there | None |
| WB23 | **The ship you have talked to** | Some of the far ships on the air have a place and a course. One night she is a tile away | **Lets** a voice become a deck and a handshake. **Noticed by** the operator who knew the call sign | C#, a few saved places | None |
| WB24 | **The sea forecast** | Twice a day, for the waters near home: the sea now, the outlook, and a warning to small boats. By the weather station when there is one, by a coastal friend's voice when there is not | **Lets** a trip wait. **Noticed by** every crew with a radio | C#, text | None |

**What is real in it:**

- **Channel 16 is the distress, safety and calling channel, and boats keep a listening watch on it.** *Mayday* is for grave and imminent danger; *Pan-Pan* for
  worry that is not yet that. Whoever hears a Mayday stops talking, listens, and if nobody answers within minutes answers themselves and passes it on [S].
- **A light's reach is mostly its height.** A light 100 feet up is seen about 16 nautical miles off by someone 15 feet above the water [S, summary]. That is 30
  km: **one world tile**. Two tiles is our kindness [A], and it is why a lighthouse is a thing for home waters, not for the ocean.
- **Buoyage comes in two opposite systems.** Region A (Europe, Africa, Australia) has red to port coming in; Region B (the Americas, Japan) has red to starboard
  [S, summary]. Each planet's towns should agree with each other, and a player's first wrong guess would be funny once [A].
- **Warnings have fixed steps**: the US National Weather Service calls 34 to 47 knots a gale and 48 to 63 a storm, and says there is **no precise definition of
  a small craft**: any boat the weather could hurt is one [S].

**A candid word on the lighthouse.** As a machine it does little. It is worth having for the keeper, for the castaway who saw it, and because a coast looks
finished with one. It should come after there is something at sea to guide in.

## Part seven: living on the water (WB25 to WB28)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB25 | **Nets over the side** | A halt job at sea: stop, fish for some hours, less when the sea is rough or the water was worked lately | **Lets** a long trip feed itself. **Stops** nothing. **Noticed by** the galley, and Odyssey's fish as the goods | A halt job; needs Odyssey for its fish | None |
| WB26 | **A home that moves** | What works aboard now works at sea: the bunk, the galley, the fridge, the water tank, the stereo, night watches. Seasickness for the first days, then sea legs, which last | **Lets** a crew live out there. **Changes** who likes going. **Noticed by** moods, the log | Mostly there ([life aboard](systems/camping-and-life-aboard.md)); one hediff with stages | Low: seasick people are poor at their work |
| WB27 | **Rivers and lakes** | Rivers are roads for narrow boats. In flood a river is faster down, slower up, and harder to enter. Lakes keep small waves and stay shut off until a trailer brings a boat | **Lets** an inland colony on a big river own a boat that is useful. **Changes** where 2 cells wide beats 3 | C#: a few lines in WB1 and WB2 | Low |
| WB28 | **The boat trailer** | Q15 of [working trailers](vehicle-trailers.md#briefly-q15-to-q19): launch her at any water | **Lets** lakes and far coasts be reached. **Noticed by** every towing vehicle | Waits for that record's deck | None |

**Fishing from a boat on a map stays Vehicle Framework's.** Its code is there and will surely be switched on one day; ours would have to be taken out again.
WB25 is on the **world map**, where its code does nothing [code]. With only the base game there is no fish to catch, so the job is not offered.

**A walk-in cabin** for a boat of ours, as the Osprey has ([how](systems/camping-and-life-aboard.md#walk-in-cabins)), is small inside and cheap to run. It waits
for our own boat.

## Part eight: boats of our own (WB29 to WB31)

**After the sea is worth sailing, not before.** A boat costs as much to make as a truck, which is why Vanilla Vehicles Expanded has stopped at two. Each is
upgradeable from its first Def, meets the [vehicle standard](vehicle-standard.md), and is unarmed, as the real ones are.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| WB29 | **The workboat** | A small salvage tug, about 3 x 7 cells [A]: heavy engine, low stern, towing post, a crane over the side, places for six. Category A | **Lets** every row above be done well: tow, lift, carry stores, fetch people. **Stops** at creeks: 3 wide needs a River. **Noticed by** towns, who ask for her by name | A vehicle, its tree and its pictures: the largest single piece | None of her own |
| WB30 | **The coaster** | A little cargo ship, about 4 x 10 [A]: a hold, a hatch, a wheelhouse aft. Her ferry fit has benches, or a ramp and **one vehicle** in the hold | **Lets** heavy trade and real ferry work. **Stops** at creeks. **Changes** a coastal colony's trade for good | As above; `CompPhobosHold` for the vehicle | None of her own |
| WB31 | **The ship's boat** | A dinghy carried by the larger two, put over the side to land people where there is no quay | **Lets** any beach be a landing | Our hold again; whether it can take a boat is not yet read | None |

**The workboat's tree, first thoughts [A]**, each moving a figure that changes an outcome, each drawn on her:

| Upgrade | What it changes |
| --- | --- |
| Towing winch | Lines part less, a tow is picked up in minutes |
| Salvage pumps | She can keep another boat afloat, and herself |
| Deck crane and grab | WB15, crates in a swell |
| Searchlight and radar | Finds and survivors by night and in fog; fewer groundings |
| Rescue gear: net, litter, raft for twelve | More people brought out alive |
| Bunks and a bigger galley | Longer trips with the crew in good heart |
| Strengthened bow | Thin ice only, and sea ice still closed |

## What is left out, and why

| Left out | Why |
| --- | --- |
| **Ships you walk about on as you sail** | RimShips does it. It costs a live map for each ship, and the owner turned that down for submarines for its performance (10 Nov 2026) |
| **Fighting at sea** | No map to fight on, and it is not the idea. Armed strangers ask, and can be paid, outrun or refused, behind a switch that starts off |
| **Boat fishing on a map** | Written already, by Vehicle Framework |
| **True tides and currents** | One wait for the tide is enough. Real guidance for crossing a river bar is to go in on a rising tide and never on the ebb [S, summary]; a table of tides for each coast would be a chore to read for one decision |
| **Storms that wreck a boat at her mooring** | A loss from an ordinary night, with nothing the player did |
| **Raiders and traders arriving by boat on your map** | Vehicle Framework's own switch for raiders is off. A trader's boat at your jetty is a **wish**, and a good one: it waits for WB16 and for that switch, or for a design of its own |
| **More hulls for their own sake** | Age of Sail and Boats (Continued) have them, and the sea rules here work on any Vehicle Framework boat |
| **Anything for submarines** | On the back burner, out of view (owner, 20 Nov 2026). WB1 and WB2 skip a submersible by its comp |

**Where I would stop if it does not please:** after slice 2. Waves, finds, landing and passage are the adventure. The rest is trade and scenery round it.

## Other factions' boats

| Where | What happens |
| --- | --- |
| **In a raid on us** | Nobody comes by boat today. If Vehicle Framework switches that on, nothing here changes it: our sea is on the world map only |
| **Parked at a base we attack** | A boat there is a boat like any other; moorings of other factions' bases are not drawn |
| **One we capture, or a derelict we keep** | She gets our systems as any vehicle does, with the faults she was found with. Keeping somebody's boat costs goodwill with them if they are alive to mind (WB14) |
| **At sea** | Other working boats are people met in a window, never vehicles that run. A derelict becomes a real vehicle only when taken in tow |

## Where it lives

**In the mods we have, by the rule "fewer, broader mods" [A], for a card:**

| Piece | Where |
| --- | --- |
| The sea rule, the salvage share, the odds of a find: game-free, with tests | **D'thorga Framework** |
| Limits, finds, adrift, aground, towing, moorings, passage, contract kinds | **D'thorga Framework's vehicle part**, so they work on **any** Vehicle Framework boat |
| Figures for the Dinghy and Trawler; the jetty, the lighthouse, our own boats | **D'thorga Vehicles** |
| The watch on 16, ships on the air, the sea forecast | **D'thorga Radio Framework**, when both are there |
| A better forecast | **D'thorga Weather**, if it is made |

**Needs:** Vehicle Framework and one boat from anywhere. **Odyssey** for fish and for island and harbour maps; without it, plain coasts.

**Against it:** a player who wants only boats takes our trucks' mod too. But the sea's code is in the Framework either way, and a mod holding a jetty and two
boats would be thin for a long time.

**What a next game would need:** the sea rule and the salvage share are game-free: a place on a globe, a time, a seed. A game brings its own boats, its own map
and its own finds.

## Cost to run

Stated first; nothing is measured.

| Work | How often |
| --- | --- |
| The sea at a tile | When a boat convoy enters a tile, and once a game hour while one is at sea. Some dozens of sums |
| A find, heavy weather, going aground | One look for each tile entered, as bogging does |
| Adrift | One step each tenth of a game hour, for that convoy |
| Coast, island and lake lists | Once for each world, when first asked |
| A route for passage | When the player opens the window |
| The lighthouse and channel 16 | Once a game hour; nothing when no boat is out |
| Nobody at sea | **Nothing at all** |

## Saves and removal

| Saved | When removed |
| --- | --- |
| A convoy's hold or drift, the last tile it was looked at on | Vehicle Framework's boat caravans go on as before |
| Places: a moored boat, a raft, an island find, passage under way | **Boats and people inside our places would be lost.** As with our depots today: fetch them first. The mod page must say so |
| Marks in the logbook; a ship's name and course | Gone, harmless |
| Our jetty, lighthouse and boats | Gone as any mod's buildings and vehicles |
| **Never saved**: wind and waves | Worked out each time |

**Changing the sea's figures later changes the sea of a running game** at the next hour. That is harmless: no one can be caught in yesterday's forecast.

## An order of slices (agent's default)

| Slice | Rows | Why |
| --- | --- | --- |
| **1. Put to sea** | WB1, WB2, WB3, WB4 (the first seven finds), WB5, WB8, WB9, WB12 | **An adventure by itself, on the boats already in the game.** Waves, finds, trouble and a way home. No map, no building, no bought picture |
| **2. Ashore** | WB17, WB6, WB18, WB10 | Landing without losing the boat, islands, and the sea for inland colonies |
| **3. A harbour and its trade** | WB16, WB13, WB14, WB19, WB24 | Boats earn |
| **4. The workboat** | WB29, WB11, WB26 | The first boat of ours, with a job list ready for her |
| **5. Lights and voices** | WB20, WB21, WB22, WB23 | The coast comes alive |
| **6. Deeper** | WB7, WB15, WB25, WB27 | Boarding a ship; working a wreck |
| **7. The coaster** | WB30, WB31, WB28 | Heavy trade and the real ferry |

**If slice 1 is too large for one go**, its smallest true piece is WB1, WB2, WB9 and three finds: the crates, the empty boat and the raft.

**Before slice 1, three checks in the game**, short ones: does an ordinary Trawler trip across open sea work in the owner's game now, with Waves active; can a
boat caravan carry somebody picked up on the way when every seat is taken; does a crew get on and off a coast map cleanly.

## Pictures needed

All in the world, so bought, one card each ([paid rules](paid-image-generation-rules.md)). **No stand-in boats**: a boat waits for her picture.

| Slice | Pictures |
| --- | --- |
| 1 | None in the world. Two or three small world-map icons (adrift, a find, a raft) |
| 2 | Icons: a moored boat, passage |
| 3 | The mooring post and fenders; the jetty's crane later |
| 4 | **The workboat**: bare hull in three views, paint mask, and an overlay for each visible upgrade, planned before the first picture |
| 5 | **The lighthouse**, lit and unlit; buoys of two colours |
| 6 | A listing hull to board; its deck and inside |
| 7 | **The coaster**, bare and in her ferry fit; the ship's boat |

## Cards for the owner

Not yet answered. The agent's lean is first in each row.

| # | Question | Options | Answer |
| --- | --- | --- | --- |
| 1 | What comes first? | **The sea itself, on the boats there are** (slice 1) · Our own workboat first · The harbour and jetty first | |
| 2 | How dangerous is the sea as it comes? | **Parts and cargo at risk, warned; losing a boat or people is a switch that starts off** · Everything on, losses too · Waves only slow you; nothing is ever harmed | |
| 3 | Where does it live? | **D'thorga Framework and D'thorga Vehicles** · A small mod of its own, D'thorga Boats | |
| 4 | A boat left on a shore | **Stays until you come back, anywhere; towns add a watch, fuel and repairs for a fee** · Stays only at a friendly town or your own jetty · Vehicle Framework's 15 to 30 days stay as they are | |
| 5 | What is found at sea | **Choices in a window first; maps later, for islands and the few ships worth boarding** · Always choices, never a map · Every find opens a map | |
| 6 | Our first own boat | **The workboat: tow, lift, rescue** · The coaster: cargo and people · A pilot or rescue launch, small and fast · None: the sea is enough | |
| 7 | Passage for colonies with no boat (WB18) | **Yes, in slice 2** · Yes, later · No: the sea is for those with boats | |
| 8 | Vehicle Framework's drowning roll | **Draft a report for the owner to post** · Leave it · First watch a boat sink in a test colony, then decide | |

## Limits and unknowns

- **Nothing was tried in the game.** "Trades at a coastal town", "cannot leave a boat at sea" and "a lost boat's place would open on sand" are read from code.
- **The comment that boats cannot move since Vehicle Framework's November update** is one person's, about another mod's ships. It matters before anything here
  is worth building.
- **Vehicle Framework's own comments** cannot be read by visitors, so its players' latest complaints about boats were not seen.
- **Somebody rescued needs a seat.** Vehicle Framework refuses to form a caravan with people unseated [code]; what it does with one who joins a boat at sea was
  not read.
- **Aircraft over water:** whether a helicopter of ours could lift people from a boat at sea was not read. It would be a fine rescue, and is not promised.
- **Where the game's bridges may be built** (shallow only, or deep too for Odyssey's heavy bridge) was not checked. It decides how far a jetty can reach.
- **The sea does not match the weather on a colony's own map.** A storm at home may lie beside a calm sea, since the game chooses each map's weather alone.
  Raising the waves near a map in storm is a small kindness to try.
- **The shares of time for each sea state, the odds and the prices** are authored. A test should play some thousands of days and print the true mix.
- **RimWorld's planet turns people inland**: many colonies will meet this only through WB18, rivers and the radio. If card 7 is "no", the audience is small, as
  Vanilla Vehicles Expanded's author says.

## Sources

**The sea and boats**

- **NOAA, National Centers for Environmental Information**, [World Ocean Database, sea state (WMO code
  3700)](https://www.nodc.noaa.gov/OC5/WOD/CODES/s_18_sea_state.html): names and heights [S].
- **European Union, Directive 2013/53/EU**, [Annex I, part A](https://www.legislation.gov.uk/eudr/2013/53/annex/I/division/A/2020-01-31) (as kept on
  legislation.gov.uk): the design categories; stability, load, life raft stowage, strong points for anchoring, mooring and towing [S].
- **National Weather Service**, [marine warning definitions](https://www.weather.gov/marine/cwd): small craft advisory, gale, storm [S]; [the Beaufort
  scale](https://www.weather.gov/mfl/beaufort): winds and how the sea looks [S].
- **A. Allen and J. Plourde, US Coast Guard Research and Development Center**, [*Review of Leeway: Field Experiments and
  Implementation*](https://apps.dtic.mil/sti/pdfs/ADA366414.pdf), CG-D-08-99, April 1999, and the Coast Guard's leeway field tests: a fishing vessel's 4% of the
  wind came from a 1994 test off Florida, seen in a search summary only, so **which report holds the figure must be checked** [S, summary].
- **Government of New South Wales**, [navigating coastal
  bars](https://www.nsw.gov.au/driving-boating-and-transport/using-waterways-boating-and-transport-information/waterways-and-designated-areas/navigate-coastal-bars-locations-webcams-boating-safety-advice):
  the rising tide, life jackets [S, summary].

**Distress, salvage and lights**

- **UK Maritime and Coastguard Agency**, [GMDSS VHF DSC procedures for small boat
  users](https://www.gov.uk/government/publications/gmdss-sea-areas-and-procedures-for-small-boat-users/gmdss-vhf-dsc-procedures-for-small-boat-users): channel
  16, Mayday, Pan-Pan, what to do on hearing one [S].
- **International Convention on Salvage, 1989**, [text at the University of
  Oslo](https://jus.uio.no/english/services/library/treaties/07/7-04/convention-salvage.html): articles 10, 12, 13 and 16 [S].
- **International Association of Marine Aids to Navigation and Lighthouse Authorities**, [Recommendation R1001, the Maritime Buoyage
  System](https://www.irishlights.ie/media/62985/R1001-Ed20-The-IALA-Maritime-Buoyage-System.pdf) (Irish Lights' copy): regions A and B [S, summary].
- **Encyclopaedia Britannica**, [lighthouses: intensity, visibility and character of
  lights](https://britannica.com/technology/lighthouse/Intensity-visibility-and-character-of-lights): a light's reach by its height [S, summary].

**Code, summarised in our own words**

- **RimWorld 1.7** (Ludeon Studios): `MapGenUtility`, `StorytellerComp_CategoryIndividualMTBByBiome`, `TileMutatorWorker_Harbor`, `WaterBodyTracker`,
  `FishingUtility`, the Ocean and Lake biomes, the river Defs.
- **Vehicle Framework** (Smash Phil), published source of 17 Nov 2026: `Ext_Vehicles.CoastalTravel`, `WorldVehiclePathGrid`, `EnterMapUtilityVehicles`,
  `Patch_CaravanHandling`, `StashedVehicle`, `FeatureFlags`, `VehiclePawn_Health`.
- **Ours**: `RoadWork`, `RoadDangers`, `RoadGround`, `LostConvoys`, `CompPhobosHold`, `CaravanRules`, `RareStations`.

# Hard Burn: what it means for our mods and designs (29 Dec 2026)

**Status (29 Dec 2026):** HB1, the one clash found, is fixed (D'thorga Signals and Society 0.594.1; test row 3459). **The owner answered
all five cards the same day** ([the cards, answered](#the-cards-answered)), and the work that follows is the list `hb` in
`config/designs/hb.json` ([its slices](#the-slices)): **`hb-s1`, `hb-s2` and `hb-s4` are built** (Signals and Society 0.598.0, 0.599.0 and 0.602.0, Framework 0.987.0; test rows 3481, 3482 and
3510 to 3512). [The table of `hb-s3`](#hb-s3-our-goods-at-its-stations-the-table) was approved as written, and [its five cards are answered](#the-five-cards-of-hb-s3).
**`hb-s5` and `hb-s6` have a record of their own each**: [things in orbit](things-in-orbit.md), built (Signals and Society 0.603.0 to 0.606.0), and [secured aboard](../space/secured-aboard.md). Their nine
cards are answered too, and **the owner gave both their go on 30 Dec 2026** ("go through, `hb-s5`, towards, `hb-s6`, sequentially"); each record's status says what is built.

The owner asked (29 Dec 2026): "I really want to make use of the new mod, "Hard Burn", so for that one as well, see if there is
anything of our current mods and for our future designs that we are even working through right now need to be done differently or
even, if there is anything we can take advantageous of". The same request asked about potemkinvillager's updates, which have
[a record of their own](../other-mods/potemkinvillager-updates-2026-12-29.md).

[Hard Burn](https://steamcommunity.com/sharedfiles/filedetails/?id=3863877045) (`cjessop.hardburnoverhaul`, by ctdj, version 1.0.2 of
27 Dec 2026) gives Odyssey's gravships fights worked out by real mechanics on a tactical plot, stations, trade, contracts and named
ships in orbit. It was first out on 26 Dec 2026. **The owner is subscribed and has it switched off.**

## Read this first

- **Audeamus keeps her fuel.** The page's warning ("your ship loses its fuel and can't launch") is about adding *Vanilla Gravship
  Expanded* to a game that never had it. Its code warns only when that mod is new to the save and a grav engine stands on a home [C:
  `GameComponent_HBAddedMods`]; its changelog says "If you add their mod to a game you've already started". The owner's save had
  Vanilla Gravship Expanded before Audeamus first flew.
- **Try it on a copy of the save first.** Nothing here was seen in a game. And **its page says nothing about taking it out again**:
  its changelog says removal "leaves orphaned bulkheads and tanks", and it saves 62 game components, 48 map components and comps on the
  pilot console and the grav engine [C]. Treat a save that has had it as needing it from then on.
- **It has no master switch.** About 60 settings turn features off one by one. The author: "I designed each of the parts to work with
  each other."
- **It changes every gravship, with no setting for it** [C]: no engine cooldown after a jump; launch range by fuel, not by the
  thrusters' limit; fuel use grows with cargo mass; no launching in a fight; the "overheated grav engine" landing outcome never happens.
  The owner also runs Bigger Gravships, which changes some of the same figures: which of the two wins was not looked into.
- **A raid aimed at the ship in space becomes a ship contact or a fight** [C]. Raids on a ground colony are left alone. Our raid
  warnings could keep such a raid from ever reaching Hard Burn: fixed (HB1).
- **Vehicles parked aboard are thrown about in a fight like crew who are not strapped in** (HB2) [C for the code, I for what follows].
- **Our "Homes in orbit circle the planet" setting disagrees with its fixed places in orbit** (HB3): while Hard Burn is active our code holds
  it off, from Signals and Society 0.598.0.
- **Cost was not measured.** Some of its work runs every tick on every map, a ground colony's too (below). Once it is on, a recording
  with `python scripts/perf.py` says what it costs in the owner's colony; that attaches to the game, so it waits for the owner's word.

## How it was checked

- [tool] `python scripts/mod-review.py review`: 246 Harmony patches, 37 of them on methods ours patch; 1,199 Defs; 38 XML patch
  operations.
- [tool] `python scripts/workshop-research.py report` and `comments`: 50 of its 61 comments, all from 26 to 29 Dec 2026.
- **It has no public source.** Its author publishes a modding guide with two example mods
  ([cjessop/hardburn-modding](https://github.com/cjessop/hardburn-modding), no licence named). So both assemblies of version 1.0.2 were
  decompiled and read (kept since in the decompiles' folder, `HardBurn-1.7-2026-12-29`), with its shipped XML, README and changelog. Nothing of it is copied
  here; what follows is in our own words. **With no licence named, nothing of its code, art or XML may be taken or adapted**; adding to
  it through the XML its guide describes is what the guide is for.
- Each of the 37 shared methods was then read on our side too, patch by patch (the table under "Checked and found fine").
- **The mod was never run.** Every line below is from reading code [C], its page or its author's replies [P], or is our inference [I].
  Its line numbers move with every update: names are given, not lines.

## What it is, in short

| Part | What it does | Where it acts |
| --- | --- | --- |
| A ship | The connected substructure of a map; its mass, thrust and fuel are measured from what stands on it [C] | A map whose biome is vacuum, with a colonist and a colonist's building on substructure |
| A fight | Ships as point masses in kilometres and seconds, up to 50 steps a tick; **the enemy is a real second map**, on an orbit tile within 6 tiles or a pocket map; hits are worked out cell by cell, with armour, ricochet and spall [C] | Only from a map in vacuum |
| Finding things | A ship's signature (hull, drive plume, active sensors, hot radiators) against the other's sensor strength; silent running, a cloak, jamming, decoys; a contact has a position error that shrinks [C] | Inside a fight, and for places within 1 or 2 orbit tiles |
| Air | Pressure by room, in kilopascals; **Odyssey's own vacuum is switched off on maps in vacuum** while its air model is on [C] | Maps in vacuum |
| The world | 23 kinds of world object on the orbit layer: 13 station kinds, derelicts, outposts, trading posts, about 20 named ships that move each hour, an arriving starship [C] | The orbit layer |
| Trade and work | Stations with docking fees, repair, refuelling, refits, lodging, hiring; a contract board with freight; one standing score; pirate captains who come back [C] | Stations, and ground homes for its traders |
| Radio | Flavour only: how loud a voice line plays, by distance. Its one signal delay is the arriving starship's answers, by light time [C] | - |

Its tie-ins [C]: Vanilla Gravship Expanded 1 and 2 (fuel, jump heat, thrusters, oxygen, threats), Vanilla Expanded Framework's pipes,
Interstellar Framework (other planets), Combat Extended (its guns come loaded; ammunition at four of its traders). **Vehicle Framework
is named nowhere in it.** Save Our Ship 2 is marked incompatible.

## What needed doing differently in our mods

| ID | What | What was found | What was done |
| --- | --- | --- | --- |
| HB1 | **Our raid warnings and its ship fights** | Both patch `Storyteller.TryFire` with a prefix that may skip it. Ours holds a raid for its warning and has the game fire it again later from its queue. Hard Burn turns a raid into a ship contact only while the raid is fresh and nobody has skipped it yet, never when it comes from the queue [C, both sides]. With no order between the two, load order decided: where ours came first, a raid that a radio or radar aboard warned of **landed on the ship as an ordinary raid, and never became a ship fight** [I: read, not seen] | **Fixed, Signals and Society 0.594.1**: our prefix is ordered after Hard Burn's (`[HarmonyAfter("cjessop.hardburn")]`). Hard Burn takes its raid first; a raid it leaves is warned of as before. It does nothing while Hard Burn is absent. Test row 3459 |
| HB2 | **Vehicles aboard in a fight** | When the ship jerks or is struck, Hard Burn moves every spawned pawn that is not strapped in, cell by cell, until a cell that is not walkable stops it, then stuns and bruises it [C: `GForceEffects.Throw`, `Impact`, `Move`]. A vehicle is a pawn, cannot strap in, and covers many cells; only the cell under its centre is asked about. So a parked truck would be slid across the deck, perhaps into a wall or over other things [I]. Its shots meet a vehicle only at its centre cell [I] | **The owner: "See it first"** (card `hb-vehicles-thrown`, 29 Dec 2026), on a copy of the save: its dev action "Engagement: fight ship class..." starts a fight. Nothing is built until they have looked. They also asked whether we can make use of it: HB16, below. **Planned**: [secured aboard](../space/secured-aboard.md), whose [list of what to look for](../space/secured-aboard.md#the-owners-look-first) is for that look **Built 30 Dec 2026** (Framework 0.993.0), on their go for `hb-s6`, before that look was reported: Hard Burn moves no vehicle at all now, and ours slides a loose one by its whole body |
| HB3 | **Where a home in orbit is** | Our setting "Homes in orbit circle the planet" (on by default, [OH6](radio-from-orbit.md)) gives a home in orbit a path round the planet for every radio rule, and a new path each time the ship moves. Hard Burn plays the orbit layer as fixed places: stations a hop away, fights within 6 tiles, short hops paid for in fuel [C]. With both on, the radio says the ship is over the far side while she lies docked above the colony, and every short hop reshuffles the passes [I] | **The owner: "Stay still with Hard Burn"** (card `hb-orbit-circling`, 29 Dec 2026): with Hard Burn active a home in orbit stays over its tile whatever the setting says, and the setting is greyed and says why. **Built, Signals and Society 0.598.0** (slice `hb-s1`; [what was built](#hb-s1-as-built)). Test row 3481 |

### Checked and found fine

Our patches on the methods both mods patch, read against Hard Burn's [C]:

| Method | Ours | Hard Burn's | Why it is fine |
| --- | --- | --- | --- |
| `Storyteller.TryFire` | The raid holds' look (a prefix and finalizer that never skip) | Two prefixes that may skip, one postfix | Its first prefix only ever skips Hard Burn's own incidents aimed at a ship in space. Ours acts only on a raid our mods held. HB1 is the other patch |
| `IncidentWorker_OrbitalTraderArrival.TryExecuteWorker` | Our merchant's first ship: sets the trader kind when none is given | At a ground home it may choose the kind itself, and supply the ship in the name of one of its named ships | Whichever comes first chooses; the other then sees a kind already set. At worst our merchant's first visit comes one ship later. Its ship is an ordinary trade ship, so our count of visits still sees it |
| `Building_CommsConsole.GetCommTargets` | Leaves out factions the radio can't reach | Adds its starship's line and its pirate captains | Ours removes factions only; its entries are not factions, so they stay listed whatever the radio reaches (an idea, HB13) |
| `TradeDeal.TryExecute`, `Tradeable.ResolveTrade`, `Tradeable.TraderWillTrade` | Town trade and orders | Bookkeeping after a deal; a station short of a good will take it | Neither skips; each acts only on its own traders |
| `FireUtility.TryAttachFire` | Fire-fighting's look; no fire on an aircraft in flight | No fire where oxygen is under 13 kPa, on a map in vacuum | Each refuses only its own case. **A consequence, not a fault:** a fire of ours (a leaking tank, a burning machine) does not start in thin air aboard a ship. That is how fire behaves |
| `GameEnder.CheckOrUpdateGameOver` | Colonists held in a closed room of ours are counted | No game over while colonists drift in lifeboats | Both only hold the game over back |
| `RefuelWorkGiverUtility.FindBestFuel`, `CompRefuelable.Refuel` | Launchers' chosen payloads, silo fuel, goods worth several units of fuel | Its own weapons with more than one kind of load | Each asks first whether the thing is its own |
| `Pawn_Ownership.ClaimBedIfNonMedical` | A vehicle's cabin beds | Beds let for a fee on a station | Each acts on its own beds |
| `GravshipPlacementUtility.PlaceGravshipInMap` | Turns vehicles aboard with the ship as she lands | A sound | No clash |
| `GenSpawn.SpawningWipes`, `Game.DeinitAndRemoveMap`, `Pawn.Kill`, `Need_Outdoors.NeedInterval`, `JobGiver_GetRest.GetPriority`, `Toils_LayDown.ApplyBedThoughts`, `Building_Door.GetInspectString` | Pipes under buildings, flights, records | Its swap frames, standing, veterans, watch rota, lodging | Bookkeeping on both sides, each for its own things |

Also looked at:

- **Homes.** It makes a map in vacuum that holds a grav engine count as a player home, and an enemy ship's map only while a grav
  engine of the player's is aboard [C: its prefix on `Map.IsPlayerHome`]. Its enemy ships are built without one. So a prize ship
  becomes a home, and everything of ours that asks "is this a home?" (raid warnings, mail, noise, factions' plans of attack) will
  count her [I]. That reads as right for a ship the colony now holds.
- **Extra maps.** Each fight or docking makes a second whole map, and every map gets all of our map components as well as its 48.
  Ours are built to cost nothing on a map with none of our things; that was not measured on such a map.
- **A name alike.** The review tool flagged its types `ContractBoard.Trip` and `Stranded.Trip` beside the `WOR.Trip` we read from
  Vehicles at Work. Ours is asked for by its full name, so neither can be taken for it [C].
- **Traders at a ground home.** One of its named ships calling at a ground home is an ordinary trade ship in the map's own list
  [C]. So a home's station hears her coming, hails her, and children can talk to her crew, as with any trade ship (SG14, SG15 of
  the radio's orbit gear) [I: follows from both sides' code].

### What runs on a ground colony, whether or not a ship ever flies

Read in its code, never timed [C]:

- All 48 of its map components are made for every map. One, the lights-out watch, walks the map's power nets **every tick** with no
  test for vacuum first; each net stops at its first charged battery or working generator.
- A postfix on every power plant's output, every tick, with two comp lookups.
- A room rebuild asked for every 120 ticks on every map (cheap when nothing changed).
- Stat parts on market value, move speed and trade price, each with a lookup per reading.
- A new work type, damage control, in every colonist's work tab; the pirate captains on the comms console once they exist.

The owner's colony has a great many power nets and machines. **Measure before judging**: the author's own timing switch
(`perfInstrumentation`) and our recording both say more than reading does.

## What we could take advantage of

Its guide promises these to stay the same between versions [P]: its Def types (`HB_ShipClassDef`, `HB_StationDef`, `HB_RefitDef`,
`HB_ProjectileDef`, `HB_DoctrineDef`), three comps and two extensions that make any building a ship weapon, a ship system, a drive or
armour, an XML patch operation that applies only when one of its settings is on, and a handful of C# calls. **Nothing lets another
mod feed a live reading into a fight**: a sensor's reach or a jammer's strength is a fixed figure on a comp [C].

| ID | Idea | How | What it gives | State |
| --- | --- | --- | --- | --- |
| HB10 | **Our radars and jammers count aboard a ship** | By XML alone, only with Hard Burn active: a surveillance radar of ours gains its ship-system comp as a sensor (`sensorKm`), a jammer of ours as electronic countermeasures (`ecmStrength`, which it caps at 1.5 for a whole ship). The figures are ours to author, from each machine's own reach | A radar built for the colony earns its place on Audeamus: she finds contacts further off, and a jammer spoils their aim. It uses only what his guide promises | **The owner: "Radars and jammers"** (card `hb-ship-systems`). **Built, Signals and Society 0.599.0** (slice `hb-s2`; [the figures](#hb-s2-as-built)). Test row 3482 |
| HB11 | **Space surveillance and the strike to orbit meet its world** | **Corrected the same day: RD33 is built** (Radio Framework 0.96.0, `GameComponent_PhobosOrbitWatch`), and it already watches whatever stands on the orbit layer, whoever made it [C, ours], so with its two settings on it hides and finds Hard Burn's places too. The card said neither row was built; only RD34 is not. RD34 of [radar and air defence](../signals-and-defence/radar-and-air-defence.md) was designed for Vanilla Gravship Expanded's threats and would pass Hard Burn's hostile ships and outposts by. Those are world objects on the orbit layer, which any mod may read | The long-range radar finds its derelicts, outposts and ships; a missile from the ground can reach a pirate outpost. Its own rule for finding places (1 or 2 orbit tiles) must not fight ours: today each keeps its own list of what is found | **The owner: "Both, through one seam"** (card `hb-orbit-targets`). **Built**: [things in orbit](things-in-orbit.md), slice `hb-s5`. Found while planning: with "found only by radar" on, its lifeboats with the player's own colonists would be hidden (TO6) [I] |
| HB12 | **Our goods at its stations** | Its 18 trader kinds are ordinary ones. Rows in `config/trade-stock.json` and an XML patch behind its package ID put suitable goods of ours in a station's stock: vehicle and machine parts at a shipyard, chemicals at a trading post | The colony's own industry has buyers and sellers in orbit | **The owner: "Where it suits"** (card `hb-station-goods`): a table first. **The table is written** ([here](#hb-s3-our-goods-at-its-stations-the-table)), with five cards. `hb-s4` builds what they answer |
| HB13 | **Its captains and its starship by our radio** | Its pirate captains and the arriving starship are lines on the comms console that answer whatever our radio reaches. Our reach rule could ask for a station that reaches orbit. Its starship already answers after light's own delay, as [signal delay](../radio/signal-delay.md) does for ours | One rule for who can be raised | Later: it needs his comms entries read by name, which he does not promise to keep. No card |
| HB14 | **Its air and our gases** | Its rooms have pressure; our gases are per room too. A room that loses its air could lose our gases with it, and a machine of ours that burns fuel could want air | A leak aboard behaves as one | Later: nothing in its air model is promised to other mods. Worth asking its author for a seam before patching into it. No card |
| HB15 | **Lessons for the strategic submarine** | Damage control as a work type of its own, a watch rota, crew posts that make veterans, air by room, hits traced through the hull cell by cell | She is a closed hull under attack too | Ideas only, in our own design and code: nothing of his may be copied. Noted in this record alone |
| HB16 | **Chains for vehicles aboard, and a hit that our things feel** (added 29 Dec 2026, on the owner's question: "Can we take advantageous use of this in anyway too, in order to make our mod(s) more realistic?") | A real ship lashes down what she carries, and so does [the low loader](../vehicles/vehicle-low-loader.md): four chains by hand, and no load leaves unchained (LL8, LL21). The same chains for a vehicle parked aboard a ship: **chained, a jolt never moves it, and it cannot drive off until unchained; left loose, it slides**, is hurt by our own damage rules, hurts what it strikes, and may spill its load as its goods. An alert names the loose vehicles when a fight begins. **This is honest data, not dice**: a jolt comes from a real hit or a real burn in Hard Burn's fight [C]. A second step could let our machines aboard feel a hit: a running plant trips, a tank may leak | A fight asks something of the crew before it starts, as "secure for sea" does. A truck left loose on the deck is a danger the player chose | **The owner: "Chains, and our machines feel a hit too"** (card `hb-chains`, 29 Dec 2026). **Planned**: [secured aboard](../space/secured-aboard.md), slice `hb-s6`; built only after the owner's look (HB2), since chains patch Hard Burn's throw by name [A]. **Corrected there:** shells never jolt the ship, only hard burns and a ramming do [C]. Graded **moderate** [A]: one vehicle hurt at a time, warned of by the alert, so its setting would start on. **The machines' part has a setting of its own** [O, from the card]; its grade is **high**, so it would start off, unless the owner's card `sa-machines-start` says otherwise **The chains are built** (Framework 0.993.0); both settings start on, by their cards |

Not worth doing, and why:

- **A live feed from our radio physics into its fights** (a radar's reach by our link budget, noise from our machines as its
  signature). It would mean patching the middle of its simulation, which changes with any update. HB10's fixed figures give most of it.
- **Our missiles as its torpedoes.** Its weapons fire inside its own plot; ours fly over the world map. Two launch systems on one
  ship would need a design of their own.

## What it changes for designs not yet built

| Design | What to do differently | The edit made now |
| --- | --- | --- |
| [Radar and air defence](../signals-and-defence/radar-and-air-defence.md), RD33 (orbital surveillance) and RD34 (enemy gravships) | RD33 is built and reads the orbit layer as it stands; RD34 is not built. Design RD34, and what RD33 counts as found, round "things in orbit", whoever makes them, with Vanilla Gravship Expanded and Hard Burn as two sources (the owner's answer, sketch `hb-s5`). **Hard Burn's enemies never come over a ground colony**: its incidents refuse any map that is not a ship in space [C]. So RD34's warning and strike, over a ground home, still meet only Vanilla Gravship Expanded's threats; of Hard Burn's, only what lies on the orbit layer can be struck. The owner finds chapter 2's fights "boring and flaccid" (29 Dec 2026), which the card says | A "read before building" paragraph there |
| [Radio from a home in orbit](radio-from-orbit.md), OH6 to OH8 | HB3. OH7 and OH8, not built, should be planned once the card is answered | A line under its status |
| [Signal delay](../radio/signal-delay.md), LT8 (towns on other planets) | LT8's facts are from Universe: Interplanetary Exploration. Hard Burn's own partner for other planets is Interstellar Framework; whether Universe and Hard Burn run together is open (its author was "checking that mod now" on 28 Dec) [P]. The session that designs LT8 reads both | A paragraph in LT8 |
| [Faction attacks](../world/faction-attacks.md), FA72 (from orbit, and by gravship) | Its named ships and pirate boss are a second kind of sender in orbit beside RD34's. Generation 5, nothing planned yet | None: this record is linked from RD34, which FA72 points to |
| [Places that sleep](../world/places-that-sleep.md), PS4 and PS10 | Its enemy-ship and station maps are places another mod keeps: never put to rest by us. Its fights are saved whole by Hard Burn itself | None yet: the record is design only |
| [Launch control](../space/launch-control.md), [the satellite kit](satellite-kit.md), [electronic warfare](../signals-and-defence/electronic-warfare.md) | Nothing. A launcher aboard a ship in space, a satellite and our fields work as before; EW21 (other mods' jammers feed our fields) could take its countermeasure comps too, which HB10's card covers from the other side | None |
| [The strategic submarine](../boats-and-submarines/strategic-submarine.md) | Nothing: she is at sea, and Hard Burn acts in vacuum. HB15's lessons | None |
| The aircraft (lists `pf`, `gs`, `f35`, `am`, `ar`) | Nothing: Hard Burn has no aircraft and names no vehicle. Our aircraft already refuse a launch from a map in space unless built for it | None |

## The cards, answered

All six [O], 29 Dec 2026, on the Decisions page. Four of the first five follow the agent's lean; the owner added words of their own to two.

| Card | The owner's answer | What else was offered |
| --- | --- | --- |
| `hb-vehicles-thrown`: what to do about vehicles aboard in a fight? | **"See it first"**, with: "Can we take advantageous use of this in anyway too, in order to make our mod(s) more realistic?" (answered as HB16) | Tell its author (a short note drafted for its Workshop page); our own guard (a small patch in D'thorga Patches: a jolt never moves a vehicle); tell him, and guard |
| `hb-orbit-circling`: should a home in orbit stay over its tile with Hard Burn? | **"Stay still with Hard Burn"**, with: "We might need to code-up a guard for this kind of thing too." | Ask once (a letter the first time a save loads with both, which sets the setting); leave it to the setting (nothing built; the guide says to switch it off) |
| `hb-ship-systems`: should our radars and jammers count as ship systems? | **"Radars and jammers"**: every surveillance radar of ours a sensor aboard, every jammer countermeasures, by XML loaded only with Hard Burn | Radars only (our jamming has rules of its own that one figure would flatten); neither |
| `hb-orbit-targets`: should RD33 and RD34 take Hard Burn's ships and places too? | **"Both, through one seam"**: they read "things in orbit" from whichever mod made them, and a friendly station is never struck without a warning first | Hard Burn first (Vanilla Gravship Expanded's threats later, if ever); as designed (Hard Burn's orbit left to Hard Burn) |
| `hb-station-goods`: should its stations buy and sell our goods? | **"Where it suits"**: parts at a shipyard, chemicals and fuels at a trading post, medical goods where a station treats people, **a table first** | A few staples only (fuel, parts, medicine); none |
| `hb-chains` (asked and answered later the same evening): should a vehicle parked aboard a ship be chained to the deck? | **"Chains, and our machines feel a hit too"**: colonists chain a parked vehicle down by hand; loose, a jolt slides and hurts it; and a hard hit can also trip a running plant or reactor of ours aboard, or start a tank leaking, behind a setting of its own. The agent leaned to chains alone | Chains, as on the low loader (the lean); no chains: a parked vehicle is never thrown (a small patch); ask again after a fight has been seen |

**How the agent read "a guard for this kind of thing"** [A, confirmed by the owner the same day: "The reading as built, plus the check in our tools."]: the card before it offered "our own guard", a small
piece of code of ours that holds whatever the other mod does. So: the rule is held in code and never left to the player remembering a
setting, and it is written so that the next setting another mod contradicts is a line, not a new patch. `hb-s1` builds it that way.
**The check in our tools** joins it: the mod review hints at any mod that keeps things in orbit (topic "orbit" in `config/mod-review.json`,
[the mod review tool](mod-review-tool.md)), so the next clash is found when a mod joins the list, before play.

## The slices

The list is `config/designs/hb.json`. Each has the four questions answered in its row above (HB3, HB10 to HB12, HB16).

| Slice | What it builds | Rows | Waits for |
| --- | --- | --- | --- |
| `hb-s1` | **A home in orbit stays over its tile while Hard Burn is active**, whatever the setting says; the setting greyed, with the reason; one place in Signals and Society that says which settings another mod holds, and why | HB3 | **Built**, Signals and Society 0.598.0 |
| `hb-s2` | **Our radars and jammers are ship systems aboard**, by XML loaded only with Hard Burn; each figure authored from the machine's own reach and shown in [a table here](#hb-s2-as-built) for the owner to revise | HB10 | **Built**, Signals and Society 0.599.0 |
| `hb-s3` | **Our goods at its stations: the table.** Which goods of ours at which of its 18 trader kinds, written [here](#hb-s3-our-goods-at-its-stations-the-table) and put to the owner by card | HB12 | **Written** 29 Dec 2026, with five cards |
| `hb-s4` | **Our goods at its stations: the rows** in `config/trade-stock.json` and the XML patch, loaded only with Hard Burn | HB12 | **Built**, Framework 0.987.0 and Signals and Society 0.602.0 ([as built](#hb-s4-as-built)) |
| `hb-s5` | **One seam for things in orbit.** What RD33 counts as found agrees with Hard Burn's own finding; RD34 is designed again on the seam, with its warning before a strike on anything not hostile; FA72 reads it. Four pieces: [things in orbit](things-in-orbit.md) | HB11, TO1 to TO18 | **Built**, Signals and Society 0.603.0 to 0.606.0 |
| `hb-s6` | **Chains for vehicles aboard, and machines of ours that feel a hit** (a running works or generator trips, a tank may leak), each part behind its own setting. Three pieces: [secured aboard](../space/secured-aboard.md) | HB2, HB16, SA1 to SA18 | **Built**, Framework 0.993.0 and 0.994.0; the binders (SA10) wait for the low loader |

### hb-s1 as built

Signals and Society 0.598.0, 29 Dec 2026. The shape is the owner's (card `hb-orbit-circling`); the rest is the agent's, for the owner to revise.

- **One place, `src/PhobosRadio/HeldSettings.cs`**: each line names a setting of ours, the mod that holds it by package ID, and the reason shown.
  Today it has one: "Homes in orbit circle the planet", held off by Hard Burn. The next is a line there, `Allows` where the setting is read,
  its row greyed out by `Held` with `Reason` as a note under it, and the other mod under `unlessMods` on the wizard's question (`tests/test_held_settings.py` holds that).
- **`OrbitalHomes.On` asks it**, so every radio rule, the inspect pane and the passes follow. Whether the mod is active is asked once a session.
- **The player's choice is never written over.** The row shows the choice, greyed out, with the reason under it; a page reset
  passes it by. Without Hard Burn the choice counts again.
- **The setup wizard does not ask it beside Hard Burn.** Take Hard Burn out before answering, and it is asked then.
- **The four questions**: it lets the player trust that the radio and Hard Burn agree on where the ship lies; it stops passes, and the waiting
  they bring, while Hard Burn is active; mail and calls to the ground beneath go at any hour; what notices is every radio rule that asks where the
  ship is, and nobody else.

### hb-s2 as built

Signals and Society 0.599.0, 29 Dec 2026: `Mods/HardBurn` in the mod's folder, XML only, loaded only with Hard Burn. It adds the ship-system
component his guide offers to other mods to seven of our buildings, and changes nothing of his. **Every figure is ours [A]**, by one rule for each kind;
`tests/test_hard_burn_systems.py` holds the figures to the rules, and a radar or jammer added later to having one.

| Machine | Its own reach | Draws | Aboard it is | Figure | Heat in a fight |
| --- | --- | --- | --- | --- | --- |
| Gap-filler radar | Sees a ten-pod drop at 14 km | 600 W | A sensor | 6 km | 0.15 MW |
| Air-search radar | 71 km | 2,000 W | A sensor | 14 km | 0.5 MW |
| Long-range warning radar | 314 km, the horizon | 6,000 W | A sensor | 28 km | 1.5 MW |
| Light band jammer | Sends 150 W | 400 W | Countermeasures | 0.3 | 0.16 MW |
| Light barrage jammer | Sends 400 W | 1,000 W | Countermeasures | 0.4 | 0.4 MW |
| Heavy band jammer | Sends 1,000 W | 2,600 W | Countermeasures | 0.7 | 1.04 MW |
| Heavy barrage jammer | Sends 2,000 W | 5,000 W | Countermeasures | 1.0 | 2 MW |

- **The rules [A].** A sensor: 6 km for the gap-filler, the kind of radar ships carry, and by the square root of how much further the others see. Countermeasures: 0.7
  for 1,000 W sent, and by the square root of the watts, as a jammer's reach goes. Heat: 250 W for each watt a radar draws and 400 W for each watt a jammer draws, the
  scale his own systems keep [C].
- **None beats his own parts for its size or its steel** [I]: the largest reaches furthest, on nine cells by nine and 6,000 W.
- **Left out [A]**: the over-the-horizon radar, which bounces its beam off the sky above it and sees nothing from orbit; the fire-control radars, which
  guide missiles and search nothing; the consoles.
- **What his rules make of them** [C], for whoever plays it (the guide says the first three):
  - A ship's sensors are **averaged** for how well they work, by health and power, so a radar aboard with no power pulls the whole ship's sensors down. Its km still count.
  - He sets the power each ship system draws, in space, about once a second. So **a jammer of ours aboard on standby draws full power, counts and heats**; switched off at
    the power, it does none of these. By our own rules it still sends noise only when told to.
  - Countermeasures stop at 1.5 for one ship, and follow the skill of whoever mans the sensors.
  - A solar flare or a scrambling hit that puts his sensors out puts ours out too, and his shipyards can refit ours as they do his.
  - The inspect pane shows his line on a ground colony too ("Sensors: 0%"), where it does nothing.
- **The four questions**: it lets a radar or jammer made for the colony earn its place on a ship; it stops nobody, but costs heat and power in a fight; a captain now thinks
  about which of them to leave switched off; and Hard Burn's fights, enemies' aim and the ship's heat are what notice.

### hb-s3: our goods at its stations, the table

Written 29 Dec 2026 on the owner's "Where it suits" (card `hb-station-goods`): parts at a shipyard, chemicals and fuels at a trading post, medical
goods where a station treats people. The owner approved it as it stands (card `hb-goods-table`), and `hb-s4` built it, with what the other four cards added ([as built](#hb-s4-as-built)).
Every count is the agent's [A].

**The card said that none of its stations stocks anything of ours. That was wrong.** Read by the trade tool's own rules with Hard Burn's Defs
beside ours [tool, 29 Dec 2026], five of its 18 trader kinds already hold some of ours, by the game's own categories and tags, and one more buys three:

| Kind | Ours it can hold today, by accident |
| --- | --- |
| The port's market | 13: the seven medicines among our drugs, the vitamin D, the burn dressing, and four radios people wear, among the clothes |
| The mining outpost | 11: the same medicines and the dressing, and our two paste bakes. None or one at a time, at double the price: this is his way of saying what an outpost wants |
| The fuel depot | 5: glass sand, potash, soda ash, seed grain, wood chips. None or one at a time, at double the price |
| The luxury resort, the pleasure barge | The same four radios, among the clothes |
| The research outpost | Sells none; buys the field laptop, the numbered medical chest and the slow-scan camera kit |

**Nine kinds also buy any item of ours worth 15 silver or more apiece** (his "costly goods" line, which is the game's own [C]): the port, the shipyard, the
salvage yard, the medical station, the research outpost, the resort, the pleasure barge, the outlaw bar and the ship arms dealer. That line never takes a machine
packed up to carry, a medicine, a weapon or clothing. A line that sells one of our tags buys that tag too, machines included.

**The Traders' Guild's ports need nothing from us.** Their shops are not among the 18: each trades as one of the game's own ships, bulk goods, exotic or combat supplier, by what the port makes [C].
Those ships read our tags already, so a Guild port sells and buys our chemicals, antennas, vehicle parts and camp gear, or our radios, computers and medical goods, or our jammers, bombs and missiles, from the day Hard Burn is switched on.

**The table proposed.** "Kinds" is how many different goods a visit draws; the next number is how many of each. Prices stay the game's.

| Hard Burn's trader | What it would sell of ours, and buy | How much | Why there |
| --- | --- | --- | --- |
| **Shipyard** | Vehicle parts (74 goods) | 3 to 5 kinds, 1 or 2 of each | "Parts at a shipyard" [O]. Its own shelves are parts already |
| **Salvage yard** | Vehicle parts | 2 or 3 kinds, 1 of each | It sells what it takes off wrecks |
| **Fuel depot** | Rocket kerosene and liquid oxygen | 200 to 600 silver of each | "Fuels" [O]. They are propellants; the only fuel it sells today is chemfuel |
| **Port market** (an arriving starship's market too) | Chemicals and materials (18 goods); radios and radio gear (20); camp gear (21) | 2 or 3 kinds of chemicals, 100 to 400 silver of each; 1 or 2 kinds of the others, 1 of each | "Chemicals and fuels at a trading post" [O]. A port sells a little of everything |
| **Medical station** | Medical goods (27, eleven of them machines) | 4 to 6 kinds, 1 to 3 of each | "Medical goods where a station treats people" [O] |
| **Research outpost** | Computer parts and computers (20) | 2 to 4 kinds, 1 or 2 of each | It runs on them, and sells components, books and techprints |
| **Mining outpost** | Camp gear; vehicle parts | 1 or 2 kinds, 1 of each | People living rough, and machines that wear. Its price is card `hb-goods-outpost-price` |
| **Military picket** | Radios and radio gear | 1 or 2 kinds, 1 of each | Soldiers' radios |
| **Ship arms dealer** | Nothing by this table | - | Cards `hb-goods-jammers` and `hb-goods-munitions` |
| Luxury resort, pleasure barge | Nothing more than today | - | They sell comforts, and already buy costly goods |
| Outlaw bar | Nothing more than today | - | Drink, drugs and guns. It already buys costly goods |
| Monastery, prison barge | Nothing | - | Food, cloth and herbs; neither deals in machines |
| The three lists for friends (at the bar, the shipyard and the research outpost) | Nothing by this table | - | An option of card `hb-goods-jammers` |
| The empire's tribute collector | Nothing | - | It takes slaves and gold, and sells nothing |

**Sold at none of them [A]:** a submarine's hull parts and a dry dock's gear (a town's shipyard alone sells the first, [YD25](strategic-submarine-yard.md#as-built-who-sells-what-yd24-to-yd26-28-dec-2026)); farm
goods, beyond what the fuel depot wants already; antennas, 37 wires and beams nobody in orbit has a use for; satellites (card `hb-goods-satellites`); and every good the trade table says nobody sells.

**What the dealings rules decide** ([fine chemicals](../machines-and-chemistry/chemistry-fine-chemicals.md#part-four-dealings), not asked again): none of the goods in this table is a dark one, so nothing is held back today. For the goods to come:

- **A culture, a stolen key or a person's body is on no shelf here.** A station is a trader, not a way round the decent route.
- **What a station sells is what it says it is.** A drifted or spoiled lot reaches the player only while **Others deal as you do** is on (FC43, off at first), as from any town.
- **The outlaw bar and the lists for friends are where such goods would belong**, if a later design sells one: noted here for its session, and proposed by nothing.

**The four questions**: it lets a ship buy a part for the truck aboard, or sell the colony's own medicine, where she is docked; it stops nothing; a run to a station is
worth a hold of our goods; and what notices are his stations' standing and silver, since a sale to one counts there as any trade does [C].

**Nothing goes wrong by it**: no risk of the player's things, so no setting, as for every trader before it.

**For `hb-s4`'s builder:**

- **The stock lines go where the tags are read**: a `Mods/HardBurn` folder of D'thorga Framework, beside the lines for the game's traders, each once. Jammers and missiles are named in Signals and Society's own `Mods/HardBurn`, as its other lines are.
- **The trade tool does not read other mods' traders.** A row naming one of his kinds as a seller would fail ("cannot stock it"). A kit change comes first: `config/trade-stock.json` names a mod whose traders are read when it is installed, and a row for one is
  taken on its word where it is not. The reading above did just that, in a script thrown away.
- **All 18 kinds have a commonality of 0** and come only by his stations and ships, so nothing here changes how often a trader visits a ground home. His ship arms dealer lends only its name to the game's combat supplier ship there; that ship's stock stays the game's [C].
- **Our merchants, coasters and town trucks** do not call at his stations: those ask towns.
- **[Things in orbit](things-in-orbit.md)** (`hb-s5`): a station struck and gone takes its trader and its stock with it.

#### The five cards of hb-s3

Asked on 29 Dec 2026 and **answered by the owner the same evening** [O]. The first two are the agent's lean; the other three are not.

| Card | The owner chose [O] | What was offered beside it |
| --- | --- | --- |
| `hb-goods-table`: the table as a whole | **As the table says** [lean] | Only the three the owner had named: parts at the shipyard, chemicals and fuels at the port market, medical goods at the medical station. They buy ours, and sell none |
| `hb-goods-jammers`: jammers, which since `hb-s2` are countermeasures aboard | **Rarely, at the shipyard and the ship arms dealer** [lean]: one at a time, about one visit in six | At the ship arms dealer alone. Under the counter at the shipyard, for friends, about every second visit. None of them |
| `hb-goods-munitions`: our bombs and air-defence missiles | **The ship arms dealer, as a combat supplier does**: one or two kinds of bomb and a few missiles, to carry home | None of them, since nothing aboard a ship can use them [lean]. The military picket, a few |
| `hb-goods-satellites`: should a station in orbit sell satellites? | **The research outpost, rarely**: one satellite, about one visit in six, to carry home and launch | Not until a ship can set one loose [lean]. Never at a station |
| `hb-goods-outpost-price`: what a mining outpost pays for our camp gear and parts | **Double for camp gear, usual for parts**: "A lantern, a heater or a kitchen box is what people living rough lack." Its own few cost double too | The usual price for both [lean]. Double for both |

**The history behind the last one** (searched 29 Dec 2026): on Victoria's goldfields in the 1850s demand sent flour and sugar up tenfold
([State Library Victoria](https://ergo.slv.vic.gov.au/explore-history/golden-victoria/life-fields/conditions)). A settled camp with a store of its own was another matter: in 1922 the stores of
two West Virginia mining districts charged about 9 and 5 in 100 more than the city nearby ([EH.net, from the United States Coal Commission's survey](https://eh.net/encyclopedia/the-company-town/)).
So double suits a rush, and the usual price a settled outpost.

#### hb-s4 as built

D'thorga Framework 0.987.0 and D'thorga Signals and Society 0.602.0, 30 Dec 2026. The table above, and the answers to its cards. What the build added is the agent's [A], for the
owner to revise:

| What | As built | Why |
| --- | --- | --- |
| Where the lines are | Those by trade tag in the Framework's `Mods/HardBurn`, those naming a jammer, a missile or a satellite in Signals and Society's | As the game's own traders have them |
| Jammers | The four jammers alone, not the jamming console or the heavy amplifier the combat suppliers also have | The card spoke of jammers, and only they are countermeasures aboard |
| Bombs | 1 or 2 kinds, 1 or 2 of each, cases of great bombs included | A ship carries them home; no pack animal has to |
| Missiles | 2 to 6 of one kind | The combat supplier's own count |
| Satellites | One of the seven; not the missile that brings one down | The card said a satellite |
| Double | Hard Burn's own way of saying it, the game's price type "expensive": twice the usual, both ways | So its page and ours read alike |
| A kind Hard Burn drops | The line does nothing, and a player sees no error. On a machine with Hard Burn installed the trade check fails, and names the kind | His mod is days old and changes fast |

**What the trade check found** (phobos-modkit 1.359.0, with Hard Burn installed): every row holds, and no good that "nobody sells" can turn up at a station.

**Checked against the other designs, for the answers (29 Dec 2026):**

- **[Radio from a home in orbit](radio-from-orbit.md)**: `hb-s1` changes OH6's one rule (`OrbitalHomes.On`) and nothing else. OH7 and
  OH8 are free to be planned now; with Hard Burn active a deployer on the ship gives a satellite the station's height and no plane of
  its own to copy, which OH7's plan must say.
- **[Radar and air defence](../signals-and-defence/radar-and-air-defence.md)**: its "read before building" paragraph now says that RD33 is built and what the
  owner chose. RD34 has no list of its own; it is planned in [things in orbit](things-in-orbit.md), `hb-s5`.
- **[Electronic warfare](../signals-and-defence/electronic-warfare.md), EW21** (other mods' jammers feed our fields): `hb-s2` goes the other way, ours into
  his fight, and reads no field of ours. A jammer of ours aboard still jams by our own rules as well.
- **[Radio from a home in orbit](radio-from-orbit.md), OH7**: a satellite can now be bought in orbit before a ship can set one loose. Until the deployer is built it is carried down and launched by rocket; OH7's
  plan needs nothing more from here.
- **Trade**: every good `hb-s3` places needs its row in `config/trade-stock.json` (the gate's "trade stock"), and the shared rule
  `trade.md` is read first. Fine chemicals' dealings rules decide what a station will not sell.
- **[The low loader](../vehicles/vehicle-low-loader.md)**, whose Framework half is built and whose trailer waits for its picture: `hb-s6` would
  reuse its chains (LL8, LL21) and its ratchet binders (LL24). It changes nothing there until it has a plan.
- **`GravshipPlacementUtility.PlaceGravshipInMap`**, where ours turns vehicles aboard as the ship lands: a chained vehicle is still
  turned with her; `hb-s6`'s plan says so.
- **The handoff `rw-s6`** (parked, lands on the owner's word): its script puts its card before the first card in
  `config/decisions.json`, whichever it is, so a new card never disturbs it.

## Thought through ahead

- **Generation 1 (now):** the two mods run side by side without one hiding the other's work (HB1), and the owner knows what to
  expect on the first try (the list at the top).
- **Generation 2:** our machines count aboard (HB10), and our goods are sold in orbit (HB12): both by XML, both through what he
  promises to keep.
- **Generation 3:** the orbit as one place for every mod's ships (HB11): a small seam of ours, "things in orbit", that RD33, RD34
  and FA72 all read, so a third mod's ships later cost a row, not a redesign.
- **What would undo this:** Hard Burn is three days old, changes fast and has no master switch. **Everything here that reads its
  insides by name (HB1's Harmony id, HB13) is checked again by `python scripts/update-check.py` after each of its updates.** HB1
  costs nothing if the id changes: it simply stops ordering, and the raid warning is as it was.
- **For another game:** nothing here is generic; it is one RimWorld mod's seams.

## Who chose what

- **The owner:** to use Hard Burn, and to have our mods and designs looked over for it (29 Dec 2026); the five answers in
  [the cards, answered](#the-cards-answered).
- **The agent, for the owner to revise:** fixing HB1 at once, by ordering and not by standing our warnings down on ships in space;
  leaving HB2 and HB3 to cards; the three ideas put as cards and the three left as notes; the figures in HB10, which are not yet
  authored; HB16's wording and its grade (the owner chose its shape, card `hb-chains`); which answers count as a go (those whose card
  described the whole of what is built: `hb-s1`, `hb-s2` and the table, `hb-s3`).

## Sources

- Hard Burn 1.0.2 by ctdj (About.xml: cjessop), its Workshop page, comments and shipped changelog, read 29 Dec 2026; its two
  assemblies read by decompiling them [C]. No licence is named for the mod or for its guide.
- Its modding guide: [cjessop/hardburn-modding](https://github.com/cjessop/hardburn-modding), read at its state of 27 Dec 2026 [P].
- Harmony's ordering of patches (`HarmonyAfter`, `HarmonyPriority`): Andreas Pardeike's
  [Harmony documentation](https://harmony.pardeike.net/articles/priorities.html).
- Ours: `src/PhobosRadio/Services/RadioNews.cs` (the raid warning's hook), `src/PhobosRadio/Space/OrbitalHomes.cs`,
  `src/PhobosFramework/Trade/Merchants.cs`, `src/PhobosRadio/Services/ConsoleReach.cs`.

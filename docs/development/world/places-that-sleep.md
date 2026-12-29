# Places that sleep (16 Dec 2026)

**Status (30 Dec 2026):** two slices are built. **Built:** rest in place, settling up on return, the table of other mods' work,
and four kinds of pocket maps that rest (PS1 to PS9, PS11 to PS16). **Not built:** a camp that sleeps as a ledger (PS10). **Waits
on:** one measurement in the running game (M2), and the owner's yes to it.

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today
(with `scripts/query-code.py`, the game's 1.7 build, the `full` corpus; other mods as each row says), **[S]** a source says so
([sources](#sources)), **[I]** the agent's inference. **Measured** marks a figure read from the owner's own recordings or saves.

**Where it comes from.** The strategic submarine's hub names it in "What it changes elsewhere" and in generation 5 of its
[generations ahead](../boats-and-submarines/strategic-submarine.md#generations-ahead): "The same ledger could put a mining camp or an outpost map to sleep and
settle it on return: the largest performance gain in reach for a player with several maps. A record of its own." This is that record.
It reuses [rooms that close](../archive/rooms-that-close.md) (RL1 to RL15, Framework 0.706.0 to 0.713.0) wherever it can.

## Read this first

- **Two ways to put a place to sleep, not one.** The hub's picture is the ledger: lift everything off and remove the map. The owner's
  own list shows a second, cheaper way that already works there: **Custom Base Framework rests its dungeon levels in place** [C, from
  its 1.7 assembly's names and texts, not decompiled]: the map stays loaded, its things are taken off the game's three tick lists, its
  map ticks are skipped, and it wakes when looked at or when something comes in or leaves. This record calls the two **rest** (in
  place) and **sleep** (into a ledger), and proposes **rest first** (card `ps-depth`).
- **The storyteller aims only at loaded maps** [C: `Storyteller.AllIncidentTargets` lists every map, the player's caravans and the
  world, nothing else]. A place whose map is removed gets no raids at all. So **a second home may rest but never sleep** [A, card
  `ps-homes`]: a home that dodges its raids by sleeping would override the storyteller, which our rules forbid without a strong reason.
- **Today a camp's map is removed the moment its last person leaves**, and everything left there is lost [C: `Camp.ShouldRemoveMapNow`,
  `Camp.Notify_MyMapRemoved` leaves an "abandoned camp" for 30 days]. For camps the gain of sleeping is **keeping what was left**, not
  speed: the game already spends nothing on them.
- **The second map on the owner's list was a mission map, with people on it** [measured: Autosave-11, 15 Dec 2026]. A map where the
  player's people are working cannot rest. The gain is for maps that stay loaded with nobody acting there: a second home, a site that
  another mod keeps loaded, a gravship's old base, and rooms of ours.
- **A map's cost cannot yet be told from the colony's.** Every kept recording samples all maps together, and the game meter counts
  maps without timing each (the same finding as CB0, [rooms that close](../archive/rooms-that-close.md)). The figures below are totals and an
  inference; **the per-map timer the card `cb0-next` proposes is needed here too**, and comes before any build.
- **Every other mod's per-map work stops on a resting map, and some of it does not run through the map's own tick.** The game ticks each
  map's 307 components inside `Map.MapPostTick` [C, measured count], so skipping that tick quietens them all; but Vanilla Expanded
  Framework ticks its active terrain on every map from its own patch on the game's tick [C: `VEF.Maps.VanillaExpandedFramework_DoSingleTick_Patch.Postfix`],
  which skipping the map's tick does not reach. Each such case is read before a build (PS12).

## What was measured (16 Dec 2026)

Nothing here attached to the running game. Recordings were read with `python scripts/perf.py`, saves with `python scripts/query-save.py`.

### The kept recordings

`perf.py list` holds 20 recordings. **19 have two maps open and one has three; none since 30 Nov has only one** [measured], so no pair
answers "what does the second map cost" by itself. The newest, 15 Dec 2026 06:29 (save PG24, 402 mods, 489 pawns, two maps, 60 s at
superfast), gives these totals for both maps together [measured: `perf.py report`, `perf.py callers`]:

| Work, both maps together | ms in 60 s | Share of the main thread |
| --- | --- | --- |
| Ticking, all of it | 38,473 | 64.1% (18 ticks a second; 36.3 ms a tick) |
| Every thing's own tick, on every map (`TickList.Tick`) | 31,072 | 51.8% |
| of it, people and animals (`Pawn.Tick`) | 11,429 | 19.0% |
| of it, health (`Pawn_HealthTracker.HealthTick`) | 6,436 | 10.7% |
| Each map's pre-tick (`Map.MapPreTick`) | 1,060 | 1.8% |
| Each map's post-tick (`Map.MapPostTick`), which holds its components' ticks | 3,061 | 5.1% |
| of it, every mod's map components (`MapComponentUtility.MapComponentTick`) | 2,141 | 3.6% |
| Each map's frame update (`Map.MapUpdate`), drawing the one in view included | 5,598 | 9.3% |
| of it, every mod's map components' frame update | 1,327 | 2.2% |

**What it suggests** [I]: the second map's own share is what its things tick plus its two map ticks and its frame update. Things
tick in proportion to how many tick and what they are; its 28 pawns against some 300 on the colony's map make it perhaps a tenth of
the pawn work. A rough reading across saves agrees in size and no better: two maps on PG14 ticked in 17 to 21 ms a tick (6 Dec), three
maps on PG16 in 25.5 ms (8 Dec), but those are different saves on different days [measured; the comparison is the agent's inference].
**On the owner's list a resting second map would likely save in the order of a tenth of ticking**, more for a large second home. That
is an estimate, not a figure to design on.

### What the game already does for a map nobody looks at

**The game already thins work off-screen** [C: `Thing.DoTick`, `GenTicks.GetCameraUpdateRate`]: a thing on a map not in view runs its
plain `Tick()` every tick, but its heavier `TickInterval` only every 15 ticks. Animals do so everywhere (`Pawn.UpdateRateTicks` is 15 for
animals). **Performance - Slower Pawn Tick Rate**, on the owner's list, stretches those intervals further [C: its 18 patches on
`UpdateRateTicks` and `MaxTickIntervalRate`]. Resting goes past that floor: no tick at all.

### The owner's second map, from a save

Autosave-11 (15 Dec 2026 14:09) still held it [measured: `query-save.py summary`, `components`, `sql`]:

| | |
| --- | --- |
| The map | An Encounter map, 200 by 200, beside the colony's 325 by 325 |
| Things on it | **13,946**: 8,002 plants, 2,361 filth and about 1,000 pieces of Gore Perfected's gore, 1,779 buildings (384 of them pipes of three mods), 118 corpses, 61 doors, 28 pawns |
| Pawns | 20 wild animals, 6 hostile Ancients, 2 of the player's people and the Osprey |
| Map components | **307**, 40 of them ours |

So the owner's usual second map is a **mission**, with people on it: it would not rest while they are there (PS3). The record's gain is
the next case: the map that stays loaded after, or a second place with nobody of the player's acting in it.

## What the game and the owner's mods already do

| Who | What it does | What we take from it |
| --- | --- | --- |
| **The game** [C] | Ticks every map, in view or not (`TickManager.DoSingleTick`: each map's `MapPreTick`, the three tick lists, each map's `MapPostTick`). Removes a site's or camp's map when nobody blocks it (`Site`, `Settlement`, `Camp.ShouldRemoveMapNow`); a home's map never | The two map ticks and the tick lists are the three places a rest must reach |
| **Custom Base Framework** (evileyeguy) [C, from its assembly's names and texts] | **Ebenenruhe**, "level rest": a dungeon level rests once nobody has been there for a day; it wakes when viewed, or when something comes in or goes; resting takes its things off `tickListNormal`, `tickListRare` and `tickListLong` (it logs how many and in how many ms) and its prefixes skip `Map.MapPreTick`, `Map.MapPostTick` and an update; a resting level is rested again after loading. Also rests burners (`Brennerruhe`, a prefix on refuelable comps' tick) and power on a beaten site (`Stromruhe`) | **The way to rest**, proven in the owner's game. Two mods skipping the same map tick do not clash (either prefix skips it), but **a map it rests is left to it** (PS13) |
| **Vanilla Outposts Expanded** (Vanilla Expanded) [C: its 1.7 `Outposts.Outpost`] | An outpost is a world object holding its people, with no map. Each interval it rests them at night, ages them, heals them, **conjures a simple meal from nothing when they are hungry**, tops up their drug needs, and makes goods on a timer. One patch turns raids aside to defensive outposts | A place as sums works and players like it. **Its food from nothing is the dice-free rule's opposite**: ours comes from the stores counted (PS7) |
| **Our garage outpost** [C: `src/PhobosFramework.Vehicles.Outposts`] | Parks vehicles in a Vanilla Outposts Expanded outpost, with Vehicle Framework's own stash | Ours already keeps things off any map in one case |
| **Mods that keep a site's map loaded** [C: `query-patches.py who "*.ShouldRemoveMapNow"`] | Dubs Rimatomics, The Dead Man's Switch - Legion (an observed map), Vanilla Expanded Framework, VFE Medieval 2, VFE Deserters (objective maps), Deep And Deeper | These are the loaded maps with nobody on them: the first candidates to rest |
| **Mods that work on every map from outside the map's tick** [C: `query-patches.py who TickManager.DoSingleTick`] | Vanilla Expanded Framework (active terrain, iterating `Find.Maps`), Mid-saver Saver, Search and Rescue, Bullet Sounds, Dubs Performance Analyzer | **Each is read before a build** (PS12): a rest that misses one leaves its work running, or worse, half-running |
| **Mods on `Map.MapPreTick` and `MapPostTick`** [C] | Custom Base Framework (skipping prefixes), VehicleRaid Framework, Quiet Wonders, Living Waters, Waves, Smooth Terrain, Prison Labor (a prefix that may skip) | Postfixes on a skipped tick do not run either [I: Harmony runs postfixes after a skipped original, so each is read] |

## The two depths

| | **Rest**: in place | **Sleep**: into a ledger |
| --- | --- | --- |
| The map | Stays loaded | Removed, as rooms that close remove theirs |
| Ticking | None: its things off the three tick lists, its two map ticks skipped | None |
| Frame cost | Its map update skipped but for what the game needs to draw it if shown [A] | None |
| Memory and the save | **Unchanged**: grids, things and every mod's state stay | Freed; the save holds the ledger |
| Other mods' state | Kept exactly; their ticks wait | Lost with the map unless the ledger keeps it (PS10) |
| The storyteller | **Unchanged**: the map is still a target; an incident wakes it first | No target: only for places that would get none anyway (a camp) |
| Waking | Things back on the lists, then settling up: seconds at most [I; Custom Base Framework logs its own time] | The map made, everything set down, then settling up: longer, unmeasured |
| Round trip | Exact by construction; still checked (PS11) | Must be proved, as RL8 |
| Fits | Second homes, sites other mods keep, gravship bases, rooms of ours | Camps, outposts of ours, small far places |

**Rest first, for every kind of place; the ledger after, for camps and small places** [O: card `ps-depth`, "Rest in place first, the
ledger after", the agent's lean], reusing rooms that close.
Rest gives the ticking saving, which is most of the gain, with the least risk, and keeps the storyteller honest for nothing. Sleep
gives memory and save size, and keeps a camp's contents, which the game throws away today.

## The rows

Each row answers the four questions: what it lets the player do, what it stops them doing, how it changes the way they play, and who
else notices.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| PS1 | **A place** [A] | Anything the player can leave: a map (a home, a camp, a site, a gravship's old base) or a room of ours. A game-free record: its key, its kind, its depth (awake, resting, asleep), when it went to rest, and its census at that moment (RL4's census, counted by effect) | **Lets** one service treat every map and room alike. **Stops** nothing. **Noticed by** saves, `query-save.py` (PS15) | None |
| PS2 | **Rest in place** [A, after Custom Base Framework's way] | Every thing on the map taken off the three tick lists (and anything queued to join them), `Map.MapPreTick` and `Map.MapPostTick` skipped for it, and `Map.MapUpdate` reduced to what drawing it needs. Done once; undone once on waking | **Lets** a far place cost almost nothing of ticking. **Stops** nothing the player could see. **Changes** how many places a player can keep. **Noticed by** every mod's map components, which wait | Low: a mod that counts on its map ticking is found by PS11 and PS12 |
| PS3 | **When a place may rest** [A, card `ps-when`] | Not the map in view; none of the player's people drafted, in a fight, a caravan forming or a lord's job there; none of RL5's reasons to wait (a fire, a fight, a mental break, an operation, a birth); no transport, pods or vehicle on their way to it (Vehicle Framework's vehicle caravans and aircraft are read by name since the fault-read of 16 Dec 2026, B13). **With nobody of the player's there, after a day unvisited**, as Custom Base Framework does [A]; a pocket map only when its kind is on the list read and confirmed, or its host lets it (B15: a vehicle's cabin may carry on with its vehicle; [O, card `places-pocket-rest`], [pocket maps that rest](#pocket-maps-that-rest-by-themselves)); **with the player's people there, only by the player's order** [A] | **Lets** the player choose. **Stops** a place resting with something under way. **Noticed by** the order's button, greyed with its reason | None |
| PS4 | **What wakes a place** [A] | The player looking at it; a caravan, pods, a shuttle, a vehicle or a gravship arriving; **any incident aimed at it**, which wakes it before it runs [I: a prefix on the incident's execution]; and, as a net under everything, **any thing put on its tick lists by anyone's code** (it wakes rather than tick alone) | **Lets** nothing reach a resting map unseen. **Stops** a raid landing on frozen defenders. **Noticed by** the storyteller, which chooses as before | Low |
| PS5 | **Raids and the storyteller** [A; the rule of never overriding the storyteller] | A resting map stays in `Find.Maps`, so it stays a target, its wealth still counts and its threat points are what they were [C]. A sleeping place is not a target, so **only a place the game would remove anyway may sleep** (a camp whose last person left): that changes nothing the storyteller had | **Lets** a second home rest and still be raided. **Stops** sleep being a way out of raids. **Noticed by** the storyteller and every faction | None |
| PS6 | **Caravans** [A] | A caravan arriving at a resting place wakes it first; one arriving at a sleeping place opens its ledger, then enters. Forming a caravan needs the place awake. Visitors and traders come by incident (PS4) | **Lets** the player go back to a place as before. **Noticed by** caravans, traders | None |
| PS7 | **People in a resting place** [A, card `ps-people`] | **Lived by sums at waking**, from what the place really held: meals and food eaten from the stores counted at rest (RL4's census), so a place with no food leaves its people hungry, honestly; age and the slow healing of wounds from the hours passed; sleep and recreation by the settling lines (since Framework 0.835.0: a night's sleep a day, and what the place's things to do give; fault-read B14 settled); their work does not happen [A, first slice]. **Not VOE's meal from nothing** (the shared rule: honest data, not dice) | **Lets** a second home's people live on while the player is away. **Stops** a free freezer of people. **Changes** what a place needs stocked before leaving it. **Noticed by** the people's needs and moods at waking, a letter if one went hungry | Moderate: hunger, with a warning before resting (the place's days of food). Setting, on |
| PS8 | **Animals** [A] | Wild animals wait where they are. The player's animals are lived by sums as people are: grazing from what their pen grows, hay and kibble from the stores; milk, wool and eggs fill by the hours [C: the game's gatherable fullness rises evenly with time]. Pregnancies and hatching wait (a stated limit) | **Lets** a pen keep on. **Noticed by** the animals, the stores | Low |
| PS9 | **Plants and fire** [A] | **Plants grow by the hours at waking**, at the game's own growth rate for each, with the tile's own temperatures for those days [C: the game gives a tile's temperature for any day of the year] and day lengths: honest data. A crop that met a frost it could not bear is hurt as the game would [I]. Wild plants do not spread, and the weather's own fires and lightning do not happen while resting (stated limits: nobody's dice are rolled for them). **A fire stops a place resting** (RL5); a fire can only reach it by an incident, which wakes it | **Lets** fields be worth leaving. **Stops** a farm frozen in time. **Noticed by** the fields, the harvest | Low |
| PS10 | **Sleep: the ledger for a whole place** [A, after RL1 to RL11] | Rooms that close, at a map's size: lifting as the gravship lifts, SB5's list of everything a map holds, the "nothing in neither place" check (RL7), and besides: **terrain, roofs and every grid as packed lists**, and **each other mod's map component kept as its own saved text**, loaded back into the new map's component of the same class [I: the game reads a component from saved text through its ordinary loader; references to things resolve by their IDs, which the set-down things keep]. A component whose class is gone is named in a letter, never guessed | **Lets** a camp keep what was left in it. **Stops** the game's removal throwing a camp's contents away. **Noticed by** the player on return, other mods' components | Moderate until PS11 has run on the owner's list; then low |
| PS11 | **The round trip** (RL8, at a place's size) [A] | A place's print before rest and after waking with no hours passed: RL8's print of every thing, and the map's own print: terrain and roof sums, zones and areas by name and cell count, how many things are on each tick list, and **each map component's saved text, compared byte for byte**. Rest must come back identical; sleep's differences are listed. **The hundred-times run on a copy of the owner's save** goes through `scripts/game-runs.py`, and no release goes without it | **Lets** the owner trust it on 400 mods. **Noticed by** the gate | None |
| PS12 | **Other mods' per-map work** [A] | A table in data (`config/place-rest.json`, proposed): each mod's per-map work found outside the map's own tick (from `query-patches.py` on `TickManager.DoSingleTick`, `Map.MapPreTick`, `Map.MapPostTick` and `Map.MapUpdate`), with how it stands down on a resting map: by itself, by a small tie-in of ours, or "the place may not rest while this mod is active". Read each one before the build: VEF's active terrain first | **Lets** a rest be whole. **Stops** half-ticking maps. **Noticed by** those mods | Low, once read |
| PS13 | **Maps another mod rests** [A] | A map Custom Base Framework rests (its dungeon levels) is left to it; any other mod's resting is listed the same way in PS12's table | **Stops** two mods each putting the same things back on the lists | None |
| PS14 | **What the player sees** [A] | A resting place's map tab and its world-map mark say "resting since" and its days of food (built 0.728.0 as the place's **Resting** tab on the world map, since the game has no map tab); a sleeping camp keeps its mark instead of the game's "abandoned camp". The order **Let this place rest** (greyed with PS3's reason) and **Wake** | **Lets** the player see what is resting. **Noticed by** the player | None |
| PS15 | **In a save** [A] | Resting places are listed in the Framework's game component (`GameComponent_PhobosPlaces`), with when each rested; **after loading, each is rested again** (tick lists are not saved, so the game would put its things back) [C: `TickList` is filled at spawn; I: as Custom Base Framework's own text says it does]. `query-save.py checks` gains two rules: a resting place names a map that exists; a sleeping place names none | **Lets** a fault be found from a save. **Noticed by** the Companion's Reports page | None |
| PS16 | **Removing the Framework** [A] | A resting map simply ticks again, with no settling up: its people and plants lose the time asleep, nothing else. A sleeping place's ledger is lost with the Framework, as rooms are (RL10's sweep wakes every place first) | **Lets** removal stay safe for rest. **Noticed by** the README | Low for rest; as rooms for sleep |

## Settling up: what is settled, what waits

| Settled at waking [A] | Waits while resting (a stated limit) |
| --- | --- |
| Food eaten from the stores, by people and animals (PS7, PS8) | People's work, bills and research |
| Age, slow healing | Pregnancies, births, hatching, growth stages of children; sleep (fault-read B14) |
| Plants' growth, by the tile's real temperatures (PS9) | Wild plants spreading, wild animals arriving |
| Food spoiling, by `RoomSpoilRule` with the map's own temperatures | Another mod's machine with its own inner state |
| Milk, wool, eggs | Weather's fires, lightning, roofs collapsing |
| Fuel and charge, once the machine model's sums (SB3) can say how long a plant ran | Anything the census has no figure for: the window lists these by name |

## The kit, for every game

The shared rule asks every new behaviour to be built for every game from the start. **The rules are game-free, in D'thorga Framework's
`Rules/`, with tests** [A]:

| Rule | What it answers | Reuses |
| --- | --- | --- |
| `PlaceRestRule` | Whether a place may rest now and the first reason it may not (PS3), what wakes it (PS4), and the depth it may take (PS5) | `RoomLedgerRule.Wait` (RL5) |
| `SettleUpRule` (built 0.728.0 as one rule for rooms and places; proposed as `PlaceSettleRule`) | What the hours away did: food drawn from stores by heads and days, plants' growth over a list of hourly temperatures, fill of gatherable goods, healing | `RoomCensusRule`, `RoomSpoilRule`, `ElapsedRule` |
| `PlaceRoundTripRule` | Two prints of a place compared: things, grids by sum, named zones, list memberships, components' saved text | `RoomRoundTripRule` |

**The RimWorld adapter** lives in `src/PhobosFramework/Places/` [A]: taking things off the tick lists and back, the two skipped map
ticks, the wake hooks, reading the census, the tile's temperatures and the stores, and (for sleep) rooms that close's lifting at a
map's size. **In phobos-modkit**: the round trip's print as JSON and its comparison, so `game-runs.py` and any game's runner can use
them, and the save checks of PS15 as `config/checks.json` rules. **The print, its comparison and a history are built** (phobos-modkit
1.274.0, 16 Dec 2026, `place-trips`): a print carries PS11's map figures as `layers`, each compared whole; `python scripts/query-save.py
places --history PATTERN` follows every resting place and closed room through a series of saves, from `config/place-trips.json`.
PS11's own run on a place waits for the game's half (a place registered with the round-trip run, as the cabin is for rooms' step 5).

**What another game would need** [A]: a list of its places with their contents (each thing with its kind and what it does, for the
census), the hours a place was away, the place's weather or temperature by hour where plants or spoiling matter, and two calls of its
own: stop a place's work and start it again (rest), or lift and set down its contents (sleep). A game with no per-place ticking to stop
needs only the settling rules. **Phobos Ostranauts** would be the first to try [I: its ships far from the player are the same
question]; nothing of it is read yet.

## Cost to run [A]

| Work | How often |
| --- | --- |
| A resting place | **Nothing of its ticking**; a skip check on its two map ticks and its frame update |
| Resting | Once: its things taken off three lists (13,946 on the owner's encounter map), a census pass |
| Waking | Once: the things back on the lists, then one settling pass (8,002 plants' growth is one sum each) |
| Sleeping and opening | Once each, as rooms that close; a home-sized map of 56,000 things is **unmeasured and may be slow**, which is one reason homes only rest |
| Nobody uses it | **Nothing at all** |

## What is still to measure

| # | Measurement | Needs |
| --- | --- | --- |
| M1 | **Each map's own ticking time**, so a recording shows the second map's share | **Built** (Framework 0.725.0): the game meter's `rimworld.map.ms`, each map's things, two map ticks and frame update, timed only while a recording listens. **`perf.py report` shows it** in its section "Each map's own cost" (kit 1.273.0), each map named by what it is (home, pocket map, resting, other: the meter's `kind` tag, Framework 0.727.0). **From Framework 0.848.1** things are timed on one tick in 7 with two maps, fewer with more (it was 4; the owner's choice, Framework 0.848.3), and with one map the game's tick lists are timed whole; a recording for M2 is made with that version or newer |
| M2 | **A recording on the owner's save with a second map open and nobody there, and one minutes after it has gone**, compared with `perf.py compare` | **The owner's yes before anything attaches to the running game**, and a save first |
| M3 | How long resting and waking take on the owner's encounter map and on a home-sized map | **The debug action is built** (Framework 0.726.0, row 2601); its figures wait for a run on a copy of the owner's save |
| M4 | Each mod of PS12's list, read | **Done** (16 Dec 2026): `config/place-rest.json`, from the builds installed that day |

## What slice 1 built

Framework 0.726.0, 16 Dec 2026: PS1 to PS6, PS11 in part, PS13 to PS16. Test rows 2597 to 2601.

| Part | Where | Notes |
| --- | --- | --- |
| The rule (PS1, PS3, PS5) | `src/PhobosFramework/Rules/PlaceRestRule.cs`, tests in `PlaceRestRuleTests.cs` | RL5's reasons come from `RoomLedgerRule.Wait`, never a copy [C] |
| Rest and wake (PS2, PS4) | `src/PhobosFramework/Places/PlaceRest.cs`, `PlaceRestPatches.cs` | Things off and back on the three tick lists; the two map ticks and the frame update skipped; wakes on looking, an incident (prefix last, after Fortified's retarget), and any thing registered for the map. Patches go in only while a place rests [A] |
| Other mods (PS12, PS13) | `config/place-rest.json`, `OtherModsRest.cs`, `tests/test_place_rest_table.py` | Four tie-ins by name (VEF terrain, Waves swimming, Living Waters drift, VehicleRaid nudger); Custom Base Framework's pocket levels left to it; none blocks [C, read 16 Dec 2026] |
| What the player sees (PS14) | `PlaceButtons.cs`, `Keyed/PhobosPlaces.xml`, icons `UI/Places/PlaceRest` and `PlaceWake` | The two orders and the world-map pane's line. **The map tab's line and the days of food are not built** [A]: the days of food need the census (RL4), which slice 2 brings |
| Saves (PS15, PS16) | `GameComponent_PhobosPlaces.cs`, `config/checks.json` (`place-resting-has-map`, `place-asleep-no-map`) | Rested again after a load; a Custom Base Framework map or a missing map is dropped |
| The round trip (PS11, M3) | the dev action **Places: rest and wake this map, timed** | Counts the things that went off and came back and times both. **RL8's full print is not taken yet** [A]: nothing changes while a place rests in slice 1, so the count is the check that matters now |
| The setting | **Quiet places rest by themselves** (General, Performance), on | PS3's "by itself" |

**The census is not kept while a place rests** [A]: in slice 1 nothing is settled at waking, so counting the stores would cost time for
nothing; slice 2 takes it at rest.

## What slice 2 built

Framework 0.728.0, 16 Dec 2026: PS7 to PS9, and PS14's days of food and its tab. Test rows 2602 to 2604. **One service for every
host** [A]: the census and settling up live in `src/PhobosFramework/Settling/`, shared with rooms that close (the cabin's food now
spoils through it) and, later, the strategic submarine.

| Part | Where | Notes |
| --- | --- | --- |
| The sums (SB3, SB4) | `src/PhobosFramework/Rules/SettleUpRule.cs`, tests in `SettleUpRuleTests.cs` | The hourly frame (the spell's hours, each read at its middle; a store drawn down by the hour; a level filled to its cap), eating, hunger, healing, gatherables, plant growth and frost, outdoor spoiling, and the settled and waiting list. **Every rate is the game's own** [C, each named in the code]; where the game picks at random (which wound heals) the sums share evenly, so no dice |
| The census (RL4, SB2) | `RoomCensusRule.cs` (food, feed, animals, what they eat a day); `Settling/Census.cs` | Counted by effect: people's food is what they eat outside desperation, the rest of the food is feed, and kibble is feed first (fault-read B2) [A, from the game's food types and preferability]; fresh, not a drug, not a body; only food **in storage and not forbidden** counts for a place, by the one test the sums use too (`Census.InStores`, B8) [A]. `Census.Look` is the one place that names a census's saved keys; the ledger keeps its keys of 0.706.0 |
| Settling up (PS7 to PS9) | `Settling/SettleUp.cs`, called by `PlaceRest.Wake` | In order: plants grow and meet frost; people eat (what rots soonest first, whole units); animals graze the open pasture (plants of the grazers' own food type, so no tree, outside growing zones and planters, under open sky, giving up the share eaten and redrawn: B4) and then each kind eats what its diet takes from storage, feed first, then raw food the people left, never meals (B2) [A]; wild plants age no further than their lifespan, while spreading waits (B9); wounds heal for the hours fed; everyone ages by the game's own world-pawn ageing (`AgeTickMothballed`, birthdays included); milk, wool and eggs fill for the hours fed; food spoils |
| The hours | `SettleUp.Hours` | The tile's season and day temperature and the sun's light for every hour [C: the game's own functions], **without the weather's swings** [A] |
| Hunger | `SettleUpRule.Settle` | Fed while the stores last, then their food need falls to empty, then they forage wild plants and hunt wild animals (a third of their working hours, a hunt a day for each with a gun [A]; the owner's answer to `settle-hunger-kills`, "Count foraging too", Framework 0.734.0), then they starve at the game's malnutrition rate, **stopping well short of death** [A, kept]: before the game's extreme stage, where they could no longer walk to food, and a day at their own rate short of death, with two hours of food left in their need (fault-read B1, 16 Dec 2026; before it the cap was 0.99 with an empty stomach, and they died within the hour); a letter names who went hungry, and a message what the land gave |
| What the player sees (PS14) | `PlaceButtons.cs`, `Places/WITab_PhobosPlace.cs`, `Settling/SettleWords.cs`, `Keyed/PhobosSettle.xml` | The rest order and the pane's line give the days of food; the **Resting** tab gives since when, the days of food and feed, what is made up on waking and what waits. **The game has no tab on a map itself**, so "the map tab" of PS14 is this tab on the place's world-map pane [A] |
| The setting | **People live on in resting places** (General, Performance), on | Off, people and animals stand still; plants and spoiling are made up either way |

**Limits, stated** [A]: plants under a roof wait (their lamps' power waits with everything else); an indoor room no climate machine holds keeps the air it had, and one held by a cooler or heater holds while its power did, then
drifts (the owner's answer to `settle-indoor-air`, Framework 0.734.0: fuel and charge run for the hours slept); animals eat the raw food the people leave, by their own diet, but never meals (fault-read B2); injuries heal at
the standing rate, never the faster rate of lying in bed; a sickness, a pregnancy and a mood do not move. A rotting thing the game holds still (a fertilised egg that can hatch) is left, and one kept at air of its own (another mod's fridge) rots at
that air (B3); food in packs and containers ages with everything else, and so does a closed room's when it is set ashore (A11). While a
place rests, a world-wide condition (toxic fallout) leaves it out (B7). Settling up happens once, at the frame after
waking (never from inside the game's own work, B5): its cost is one pass over the place's things and the spell's hours once for each kind of plant. A fault in it is logged and
the place wakes anyway.

## Settings with their risk [A]

Grades are the agent's proposals until the owner confirms them. **Two settings exist**: the first row, **Quiet places rest by
themselves** (Framework 0.726.0), and the second, **People live on in resting places** (Framework 0.728.0).

| Behaviour | What can be lost, and how it is seen coming | Grade | Starts |
| --- | --- | --- | --- |
| Unwatched places with nobody of the player's rest by themselves (PS3) | Nothing; time on the map waits | None | On |
| People live by sums in a resting place (PS7) | Hunger, if its stores were short; the rest order says how many days of food it holds | Moderate | On |
| A camp sleeps instead of being removed (PS10) | Nothing the game would have kept; a fault could lose what was left, found by PS11 | Low | On, once PS11 has run |

## Pocket maps that rest by themselves

The fault-read of 16 Dec 2026 found any empty pocket map could rest by itself while its host carried on outside (B15: a vehicle's cabin
while the vehicle drives on), and made none rest by itself. **The owner's answer to card `places-pocket-rest`, 16 Dec 2026: "Only those
on a list we read and confirm"** [O]. Every other pocket map still rests by the player's order, and every reason to wait (PS3) still
holds for a listed kind: a living hostile there, a fire, the player's people.

- **The list ships as a Def**: `PhobosPocketRestDef` (`src/PhobosFramework/Places/PhobosPocketRestDef.cs`), the Framework's own in
  `mods/PhobosFramework/Common/Defs/Phobos/Framework/PocketRest.xml`. A kind is the map generator that made the map (`Map.generatorDef`),
  with the mod that defines it; an entry whose mod is not active stands down, and one whose generator is missing while its mod is
  active (renamed by an update) is said once in the log and rests by none. Another mod adds kinds with a Def of its own.
- **Cost**: the list is looked up once, into a set, the first time a pocket map is asked about; each hourly look is then a set lookup.
- **What was read** is `config/place-rest.json`'s `pocketMaps`, each kind with its host, what was read, the date and why;
  `tests/test_place_rest_table.py` holds the shipped list to the kinds that table says rest.

| Kind (map generator) | Mod | Verdict | Why [C, read 16 Dec 2026 from the builds installed then] |
| --- | --- | --- | --- |
| `Undercave` | Anomaly | **Rests** | The pit gate on the surface counts down the collapse and destroys the map itself; the undercave's own component acts only in view. Its fleshbeasts keep it awake while any lives, and the collapse usually ends it within the day, so it rests seldom |
| `AncientStockpile` | Odyssey (also Dead Man's Switch - Expedition's staircases) | **Rests** | The hatch only adds the layout and says whether it is open; no map component; the gravcore quest ends when the site's map is made |
| `InsectLair` | Odyssey | **Rests** | The entrance only sends a letter on first entry; no map component; insects keep it awake while any lives. Hives left there make no insects while it rests, as on any resting map [A] |
| `DMSE_VacuumRoom` | Dead Man's Switch - Expedition | **Rests** | A player's sealed workroom behind a plain portal; the mod touches it only to destroy it when the entrance is filled in, from outside |
| `Labyrinth` | Anomaly | Never | It closes itself from its own map tick once the abductor obelisk is gone, sending everything back |
| `MetalHell` | Anomaly | Never | The ending quest's map, closed only by the pawn's choice; nothing to gain [A] |
| Deep And Deeper's caves | Deep And Deeper | Never | Each cave's own map tick wears its stability down and collapses it, at once when the colony has left |
| The Dead Man's Switch's underground maps, AncientCorps' facility | DMS, DMSAC (Fortified Features Framework's facility code) | Never | The lockdown runs in the pocket map's tick and watches the surface entrance for a hack; locked, the entrance is barred, so a resting map would never see the hack or be entered |
| Our vehicle cabins and walk-ins; the UH-60's inside | ours; UH-60M Black Hawk | Never | The vehicle or machine carries on outside; a walk-in's inside goes once empty |
| Alpha Genes' pocket planes, Fortified's ship void | Alpha Genes; Fortified Features Framework | Not read | Their code is not read yet, so left off |
| Vanilla Expanded Framework's underground rooms | VEF | Not a pocket map | Made as a map on a world object of its own: it rests as any map on the world |
| Custom Base Framework's levels | Custom Base Framework | Never | It rests its own (PS13) |

**For the next game** [A]: the rule is "a pocket map's host must be read before its kind may rest by itself"; the list is data, and a
game with sub-maps of its own needs only its own way of naming a kind.

## Saves and removal

- **Safe to add**: nothing rests until a place qualifies or the player orders it.
- **Rest is safe to remove**: maps tick again, with no settling up (PS16).
- **Sleep is not safe to remove while a place sleeps**: the uninstall sweep wakes every place first, as rooms that close do.
- **Names** [A]: namespace `Phobos.Framework.Places`; `GameComponent_PhobosPlaces`; saved keys prefixed `PhobosPlaces_` and `PhobosPlace_`.
  Not promised to modders until the owner says so.

## The owner's answers (16 Dec 2026)

All six cards were answered on the Decisions page the same day, each as the agent leaned. Every option offered is kept here. **These
rows now stand as the owner's [O]**, where the rows above still read [A]: PS2 and the two depths (`ps-depth`), PS3 (`ps-when`), PS5
(`ps-homes`), PS7 (`ps-people`), PS10 for camps (`ps-camps`), and M1 before M2 (`ps-measure`).

| Card | Options offered | The agent's lean [A] | The owner chose [O] |
| --- | --- | --- | --- |
| `ps-depth`: which way first | Rest in place first, the ledger after; the ledger first; both together | Rest first | **"Rest in place first, the ledger after"** |
| `ps-people`: people in a resting place | Live on by sums from the place's stores; held still, as a closed room's people; a place with the player's people never rests | By sums | **"They live on by sums from the place's stores"** |
| `ps-when`: when a place rests | By order, and by itself after a day with none of the player's people there; only by order; by itself after some hours unwatched, people or not | Order, and by itself when empty | **"By your order; and by itself after a day with none of your people there"** |
| `ps-homes`: may a home sleep | Homes rest, never sleep; homes may sleep with a stand-in target for the storyteller; homes never rest | Rest only | **"Homes rest, never sleep"** |
| `ps-camps`: an emptied camp | Sleeps and keeps what was left; the game's removal stays | Sleeps | **"Yes: the camp sleeps and keeps what was left"**: a setting, on, once the round trip (PS11) has run on the owner's list |
| `ps-measure`: what first | The per-map timer (shared with `cb0-next`), then a recording of the second map; a recording now; build without measuring | Timer, then recording | **"The per-map timer first (shared with cb0-next), then a recording of your second map"**. The owner answered `cb0-next` "Both: the closed recording now, the meter after", so the timer is one change for both records |

**What comes next** [A]: the game meter's per-map timer (M1), built once for rooms that close and for this record; then the owner's
recording (M2), asked first; then the first slice, rest in place, after the owner's go.

## Sources

- **Ludeon Studios**, RimWorld 1.7.5028: the game's code, read with `query-code.py` (the `full` corpus); summarised here in our words.
- **evileyeguy**, Custom Base Framework (`evileyeguy.custombaseframework`, Steam Workshop 3813689040), its 1.7 assembly as installed on
  16 Dec 2026: read only from its type names and its own log texts (German); not decompiled, not run. What it does is our reading of
  those texts [C, with that limit].
- **The Vanilla Expanded team**, Vanilla Outposts Expanded (Workshop 2688941031) and Vanilla Expanded Framework: the outposts' 1.7 code
  from our decompiled copy, and the framework's public source.
- **arkymn**, Performance - Slower Pawn Tick Rate: its patches' targets only, from `query-patches.py`.
- **For the pocket maps' list** (16 Dec 2026, the builds installed that day, each summarised in our words): the game's own code (Anomaly's
  pit gate, undercave and labyrinth, the void's quest; Odyssey's hatch, insect lair and their quests); **aoba**'s Fortified Features
  Framework (its facility entrance and lockdown, decompiled), The Dead Man's Switch and its AncientCorps (their Defs) and Expedition
  (decompiled, and its Defs); **shashlichnik**'s Deep And Deeper (MIT; decompiled); Vanilla Expanded Framework's public source.
- The patch lists are `query-patches.py` over the owner's 402 active mods on 16 Dec 2026; the measurements are the owner's recordings and
  saves of 15 Dec 2026.

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV25 and SV45: a far place that holds powered sleeve caskets needs their power in its ledger. Its plan is [here](../other-mods/altered-carbon-plans.md#life-support-through-a-power-cut-sv-s3) (28 Dec 2026).

**Linked from [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md#checked-against-the-other-designs)** (30 Dec 2026, design only): HM37 to HM40: a works on a world tile that runs as a ledger of what its pilot plant did at home.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (20 Dec 2026):** the per-map timer (M1) is built (Framework 0.725.0), and **the first slice, rest in place, is built**
(Framework 0.726.0, on the owner's go of 16 Dec 2026: "M1 + M4, then build"; [what slice 1 built](#what-slice-1-built)). M4 is read
(`config/place-rest.json`) and M3 is a debug action. **The second slice, settling up, is built** (Framework 0.728.0: PS7 to PS9 and
PS14's days of food and tab; [what slice 2 built](#what-slice-2-built)), through the census and settling-up service it shares with
rooms that close and the strategic submarine (RL4, SB2 to SB4). **Framework 0.734.0 acts on two answered cards** ([her plant's
record](../archive/strategic-submarine-plant.md), SP19 and SP20): people forage and hunt once the stores are gone (`settle-hunger-kills`, "Count
foraging too"), and a place's power runs for the hours it slept, so fuel burns, charge drains and a cold room drifts once its power
failed (`settle-indoor-air`). **Pocket maps rest by themselves only when their kind is on a list read and confirmed** (the owner's
answer to `places-pocket-rest`, after the fault-read's B15; [pocket maps that rest](#pocket-maps-that-rest-by-themselves)): four kinds
so far. **Since Framework 0.835.0 (20 Dec 2026, slice `sub-pe-s3` of [her people](../boats-and-submarines/strategic-submarine-people.md#closed-the-settling-lines-sb34-sb36-sb37))
a resting place's people also settle their rest** (a night's sleep a day; fault-read B14's waiting line is gone) **and their recreation**
(toward what the place's things to do give, by kind), in the living lines, so off with them when the player holds people still.
Sleep (PS10) is not built. **The owner answered all six cards the same day** ([the owner's answers](#the-owners-answers-16-dec-2026)): rest in place first, homes rest and
never sleep, people live by sums, and the per-map timer comes before anything else. One measurement waits for the owner's yes (M2,
[below](#what-is-still-to-measure)).

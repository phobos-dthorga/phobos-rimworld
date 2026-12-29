# Secured aboard: chains for vehicles on a ship, and machines that feel a hit (29 Dec 2026)

**Status (30 Dec 2026):** built, all pieces (`hb-s6`, SA1 to SA19) but the ratchet binders: jolts from burns, rammings and crash
landings, chains by hand, loose vehicles that slide, one order for all of them, and machines aboard that trip. **Waits on:** the
binders (SA10) on the low loader's chain picture; the card `hb-fight-look`, whether the sliding is right, on the owner watching a
fight.

**The owner's words:** "Chains, and our machines feel a hit too" (card `hb-chains`, 29 Dec 2026), to their own question: "Can we take
advantageous use of this in anyway too, in order to make our mod(s) more realistic?" The card's option read: colonists chain a parked
vehicle down by hand; loose, a jolt slides and hurts it; and a hard hit can also trip a running plant or reactor of ours aboard, or
start a tank leaking, behind a setting of its own. The reading of Hard Burn behind it is
[the Hard Burn review](../archive/hard-burn-review-2026-12-29.md) (HB2, HB16).

**In short:**

- **Chained, a vehicle never moves and cannot drive off until unchained. Loose, it slides** with the crew who are not strapped in, and
  hurts itself, whoever stands in its way and the wall that stops it.
- **The chains are the low loader's** ([its record](../vehicles/vehicle-low-loader.md), LL8, LL21, LL24): the same work, the same tool sound, the
  same load binders to halve it.
- **A hard hit can trip a running works or generator of ours**, as a real one trips. A colonist resets it. **Your own burns never do.**
- **A tank needs no new leak.** Ours already leak once they fall below half their hit points. All that is missing is that a jolt hurts
  a full one.
- **Two settings, both on at first** [O], though each can cost a life: two exceptions to the shared rule that a high risk starts off, made knowingly
  ([the cards](#the-cards)).

## Read this first

- **Shell hits never jolt the ship in Hard Burn** [C]. Jolts come from hard burns (2 g or more, at most every ten seconds) and from a
  ramming. A shell hurts what it passes through and nothing else. So "a hard hit" on a machine means two things here: a heavy blow to
  the machine itself, or a ramming.
- **"Reactor" means our chemical works and our generators.** We have no nuclear reactor, by the owner's word (16 Dec 2026: "No reactor
  of ours"). Other mods' reactors are theirs and are left alone.
- **Hard Burn moves a vehicle by its middle cell only** [C, HB2]. Its walls and doors are asked about that one cell, so a long truck
  could end up inside a wall. Whatever the cards say, **this plan never lets it move a vehicle**: ours does it, by the whole footprint,
  or nothing does.
- **Air rushing out of a breach moves people too, by the same routine** [C]. A vehicle weighs tonnes: it stays where it is (SA7).
- **On Hard Burn's "Hard" preset, a sealing bulkhead crushes whatever stands in its doorway about six times a second until it is out**
  [C], and moves a body by its middle cell. A long truck's nose would stay in the door and be crushed until it is destroyed [I]. The
  setting is off on its other presets. So it is not enough to stop a vehicle being moved: the door must leave it alone too (SA7).
- **Everything here is read, never seen.** What the owner sees in a fight may change it. [What to look for](#the-owners-look-first) is
  listed below.
- **Hard Burn's own figures may differ from its code.** The ones named here are its code's defaults; its shipped XML may set others.
- **Nothing of Hard Burn is copied.** It names no licence.

## What is there today

| What | Where | As found |
| --- | --- | --- |
| **Hard Burn's jolts** | read 29 Dec 2026 [C] | A burn's jerk of 2 g or more throws everyone loose 1 to 4 cells, one cell for each 1.5 g. A ramming throws up to 6 cells, one for each 2.5 g, and is up to three times stronger within ten cells of the blow. Its setting for g-forces switches both off. It names no vehicle |
| **A vehicle that slides** | `src/PhobosFramework.Vehicles/Service/BrakeOverrun.cs`, `Rules/OverrunRule.cs` | A vehicle with no brakes already rolls on a cell at a time by its whole footprint, strikes people and goes on, stops at a wall or another vehicle with damage to both, and writes its logbook. `VehicleShift` in the same file is the one place allowed to move a vehicle (a code guard holds that) |
| **Chains** | `Rules/DeckRule.cs`, `Hold/CompPhobosDeck.cs` (Framework 0.905.0) | 1,600 work to chain, 800 to unchain, ratchet binders halve it; hands come by the set-up job, which today is open to trailers alone (`SetUpByHand`) |
| **Why a vehicle will not move** | `Service/MoveRefusals.cs` | One place, read by every order of ours that sends a vehicle anywhere |
| **The launch window** | `GravshipLaunchNotes`, `GravshipLaunchWarning.cs` | Already lists vehicles that hang over the ship's edge; one more list is one line |
| **Works that stop** | `src/PhobosFramework.Plants/CompPhobosPlant.cs`, `src/PhobosFramework/Machines/` | A stage can stop a works or a generator as a power cut does, with a lamp, one alert and one log |
| **Tanks that leak** | `StoreBreachRule`, `CompPhobosPlantBreaches.cs` | Below half its hit points a store leaks, by how holed and how full it is; destroyed, it bursts. No setting, by the owner's rule: leaking and burning are part of the game |
| **A thing tripped, then reset** | `src/PhobosRadio/Services/RadioPulse.cs`, `Work/ResetSet.cs` | A radio tripped by a pulse is reset by a colonist in a quarter of an hour, or comes back by itself after a day. The owner's rule there: "outcomes that disable things temporarily, not destroy what the player has earned" |

## The rows

Labels: [O] the owner's word, [A] an agent's choice for the owner to revise, [C] or [code] read in code, [S] a source, [I] inferred.

### Part A: the jolt

| ID | What | How | The four questions | Risk |
| --- | --- | --- | --- | --- |
| SA1 | **One jolt, told once** [A] | A small part of D'thorga Framework's core: "this map's ship was jolted", with its cause (a burn, a ramming, a rough landing), its direction, and its g at any cell. Vehicles, chemical works and generators listen. **It is in the core because three parts use it on the first day** [the shared rule on libraries] | **Lets** a later source or listener be one line. **Noticed by** its listeners | None by itself |
| SA2 | **Hard Burn as its first source** | In the Framework's own tie-in folder for it, loaded only with it. Two hooks by name, after its burn's throw and its ramming, pass on the g, the direction and the point struck. Its rehearsal burns, which hurt nobody, are not passed on. Its own g-force setting off: no jolts | **Changes** nothing of his. **Noticed by** SA1 | None by itself |
| SA3 | **A rough landing as the second** [O, card `sa-rough-landing`] | Odyssey's crash landing already breaks things round a thruster, and never touches a vehicle [C]. It becomes a jolt of 6 g at that thruster, falling to 2 g by twenty cells [A]. This serves players **without** Hard Burn | **Lets** the chains matter to every gravship. **Changes** what the crew does before a risky launch. **Noticed by** SA1 | With SA5 |

### Part B: chains

| ID | What | How | The four questions | Risk |
| --- | --- | --- | --- | --- |
| SA4 | **Chain it down, by hand** [O] | A vehicle of the player's standing with its whole body on a gravship's floor gains the order "Chain down"; chained, "Unchain". The low loader's figures: 1,600 work and 800, several hands at once, its chain sound. **It uses `DeckRule`'s figures, never a copy.** Where the order cannot be given, it is greyed with the reason: part of the vehicle hangs over the edge; it is moving; it is in the air; it is hitched to another. No steel is spent [A: as on the low loader, whose chains are part of it] | **Lets** the crew secure for a fight. **Stops** the vehicle leaving in a hurry. **Changes** a parked truck into a job before a burn. **Noticed by** the haulers who do it, the inspect pane, the logbook | None |
| SA5 | **Chained, it stays** [O] | No jolt moves it. It cannot drive, be towed, hitched, lifted or take off; `MoveRefusals` gives the reason, so every order says the same words. It is turned with the ship as she lands, as any vehicle aboard is. It can still be boarded, loaded, refuelled, repaired and fire its guns | **Stops** a quick getaway: 800 work first. **Noticed by** every order that would move it | None |
| SA6 | **Loose, it slides** [O] | The same jolt, direction and number of cells the crew get, less what friction holds. The walk is `BrakeOverrun`'s, so it stops where its **body** stops. It strikes people and goes on; a wall, a machine or another vehicle ends it, and both take the blow. The blow grows with weight and with how far it slid ([the figures](#how-hard-a-loose-vehicle-hits)). An open load may spill as its goods, where that vehicle's rules already spill it. Its logbook keeps it | **Changes** a parked truck into a danger the player chose to leave. **Noticed by** whoever is struck, the wall, the logbook, the message | **High** [A], and on all the same [O, card `sa-slide-people`: "Full weight, and the setting starts on"]: **a person is struck with the vehicle's full weight and speed, with no limit, and it can kill**. One limit stays: **one slide never breaks a sound wall** (60% of its full hit points at most), so a loose truck cannot open the hull to space at the first jolt [A]. An alert names the vehicle beforehand, and one job prevents it all |
| SA7 | **Hard Burn never moves a vehicle itself** [A] | Hooks by name answer for vehicles: it counts as strapped in (so its throw passes by), its move does nothing to one (so rushing air does not either), and **a bulkhead with a vehicle in its doorway stays open and crushes nothing**, as it does with Hard Burn's own setting for that off. Our slide never ends in a doorway: a door stops it as a wall does. With the chains' setting off, this still stands [O, card `sa-chains-off`] | **Stops** a truck ending inside a wall, or being ground down by a door. **Changes** one thing for the worse, honestly: a door blocked by a truck lets the air out. **Noticed by** the ship's air, where a door is blocked | None |
| SA8 | **Who is told** | **An alert** while a fight is on, or a burn is ordered, and vehicles aboard are loose: it names them, and a click goes to each. **The launch window** lists them. **The vehicle's own line** says "Chained to the deck" or "Loose on the deck" while it stands on a ship. No letter | **Lets** the player see it coming, which is why the owner let the setting start on: "the alert and the chains give fair warning". **Noticed by** the alert list | None |
| SA9 | **Which vehicles** | Land, air and water alike: whatever stands on the floor. An aircraft in the air never. A trailer is chained by itself; hitched, the two go as one when loose. A vehicle already on a low loader's deck is held by that deck, and only the trailer needs chaining. Raiders' and visitors' vehicles slide and are never chained by us | - | None |
| SA10 | **Upgrade: ratchet load binders** | The low loader's own upgrade idea (LL24), offered to a vehicle that is often aboard: half the work. **Its picture:** chains and binders are seen on the vehicle only while it is chained, and are the low loader's own marks once `ll-s1` has them. Until then the inspect line says it, and this upgrade waits | - | None |

### Part C: machines

| ID | What | How | The four questions | Risk |
| --- | --- | --- | --- | --- |
| SA11 | **A hard hit trips a running machine** [O] | Our chemical works and our generators, standing on a ship's floor. Two causes: **one blow of a tenth of its full hit points or more**, or **a ramming of 5 g or more where it stands** [A]. It stops as at a power cut: nothing in it is lost beyond what a power cut loses. **A burn never trips anything** [A]: a ship's machinery is built for her own thrust. No dice: each figure is on the machine's own page | **Changes** which machines a captain leaves running, and where they stand. **Stops** power or chemicals until somebody goes there. **Noticed by** the power net and all on it, the trouble lamp, the alert, the log | **High** [A]: the lights, the air and the guns can go together, in a vacuum, in a fight |
| SA12 | **It comes back** [O, card `sa-trip-back`] | A colonist resets it, a quarter of an hour at the machine, the first job in its work type; or by itself after a day, as a tripped radio does | **Changes** a hit into a job under fire. **Noticed by** the colonist sent there | - |
| SA13 | **A full tank feels a ramming** [O: "start a tank leaking"] | A ramming takes 2% of a store's full hit points for each g over 5 where it stands, times how full it is [A]: an empty tank rides it out, and a full one is pushed by what is in it. **Then the rule that exists does the rest**: below half, it leaks. **No second kind of leak.** One ramming never opens a sound tank unless it stood within some ten cells of a very hard one | **Changes** whether a captain fights with full tanks. **Noticed by** the leak, the fire if there is air to feed one, the alert that exists | With SA11's setting; the leak itself needs none (the owner's rule) |
| SA14 | **What does not trip** | A radioisotope generator (nothing in it can stop); batteries and transformers, which have rules of their own; radios and radars, which a pulse trips and a knock does not; a vehicle's engine; every other mod's machine | - | None |
| SA15 | **Only aboard a ship** [O, card `sa-trips-on-ground`] | On the ground a raid's shells hit works too. The owner's card spoke of machines aboard, so a home on the ground is untouched. Widening it later is one test in one place | - | None |

### Part D: around it

| ID | What | How | Risk |
| --- | --- | --- | --- |
| SA16 | **Settings** | In D'thorga Framework. **"Loose vehicles slide on a ship's deck"**, page Dangers and raids, **on**: a hard burn, a ramming or a crash landing slides a vehicle that is not chained down. Off: vehicles stay where they are parked. **"Hard hits trip machines aboard a ship"**, page General, section Machines with working parts, **on** [O, card `sa-machines-start`]: a heavy blow stops a running works or generator until it is reset, and a ramming can hurt a full tank. Off: machines run until they break. **Both are high risks that start on: exceptions to the shared rule** (`external/phobos-modkit/rules/designs.md`, a high-risk behaviour starts off), **chosen by the owner knowing it**. The first's reason is in its card's words: "because the alert and the chains give fair warning". For the second the card asked for a reason beside it and the owner gave none in words, so none is made up here; what the card said of it is that every player then meets it in their first hard fight. Each setting's line in the settings window says plainly what it can cost | - |
| SA17 | **Saves, and taking a mod out** | "Chained" is one mark on the vehicle, and "tripped, until" one on the machine. A slide under way is not saved, as with worn brakes: loaded, the vehicle stands where it was. **With Hard Burn out**, chained vehicles stay chained and can be unchained anywhere; a tripped machine comes back in its day | - |
| SA18 | **Its cost** | Nothing until a jolt comes: no tick on any vehicle or machine. A jolt walks the ship's vehicles and the kept list of our machines on that map once. The alert looks only while a fight is on or a launch is planned | - |
| SA19 | **One order for all of them** [O, card `sa-secure-all`: "Yes, one button"] | **"Chain down everything loose"** stands on the ship's pilot console [A: the ship's own controls] while anything aboard is loose, and lists what is. It gives each vehicle the order its own button gives, so a colonist still goes to every one. A vehicle that cannot be chained now is left out, and the message says why. A click on the alert **Loose vehicles aboard** gives the same order; once it is given, or with the right button, the alert goes to each vehicle in turn, as the game's alerts do | None: nothing new is saved |

## Pieces 1 and 2 as built

D'thorga Framework 0.993.0, 30 Dec 2026; test rows 3580 to 3587. SA1 to SA9 as planned, in `src/PhobosFramework/Machines/ShipJolts.cs` (the jolt),
`HardBurnJolts.cs` and `RoughLandingJolts.cs` (its sources), and in the vehicle part `Hold/CompPhobosDeckChains.cs` (the chains), `Service/DeckSlides.cs` (the
slide) and `Service/HardBurnVehicles.cs` (SA7). `JoltRule` and `DeckSlideRule` have the sums. What differs, or was not said:

- **No folder of its own for Hard Burn.** Its hooks are by name and need no assembly of its, so they sit beside the code they serve and are applied only while
  it is on. `Mods/HardBurn` keeps the pieces that are XML.
- **The chains are a part of their own, not a set-up job** (SA4's row and the files list said `CompPhobosSetUp`): a set-up vehicle counts as working where it
  stands, on the dashboard, in the fleet and in our trips, and a chained one is only parked. The figures are `DeckRule`'s, now named there once.
- **The slide is over in the moment of the jolt**, as the crew's own throw is, with the picture gliding after. So nothing of it can be saved half done, and SA17
  has nothing to keep.
- **A line of hitched vehicles goes as one**, with the weight of all; one of them chained holds them all. To be chained, a vehicle is unhitched first.
- **A person is struck once in a slide**, however long the vehicle that passes over them.
- **A vehicle parked against a wall knocks on it at each jolt**, for the least blow, 5, and no message says so.
- **Nobody is blamed**: the damage has no doer, so a faction whose people aboard are struck does not take it as an attack.
- **A door stops a slide, open or shut.** The edge of the deck stops it in space, where nothing can stand; on the ground it may slide off the ship.
- **A collision too gentle for Hard Burn to throw anybody** moves no vehicle either. It is still told, for piece 3's machines.
- **The rough landing reads its thruster from the game's letter**, since the game picks one at random and keeps it to itself. Loose things carry on the way the
  ship was flying [I, from how the landing is drawn].
- **A chained vehicle cannot be chosen for a caravan**; its tile says why. A caravan moves its vehicles without asking whether they may move, so this had to be
  asked in its window.
- **A vehicle that comes to a map without its ship has no chains on.**
- **The alert looks once a second**, only while a fight of Hard Burn's is on with that ship in it. A burn is ordered only in one [C].
- **Three dev actions** jolt a ship without a fight: a hard burn of 3 g, a ramming of 4 g and a rough landing at the pointer.
- **Not built:** the binders (SA10), which wait for the low loader's chain picture; and SA8's click to each vehicle is the alert's own, one after another.
- **Cost as built:** nothing until a jolt; then one walk over that map's vehicles, and up to six moves for each loose one. With Hard Burn, one more look each time
  it asks who is strapped in, moves somebody or closes a bulkhead on something.

## Piece 3 as built

D'thorga Framework 0.994.0, 30 Dec 2026; test rows 3588 to 3595. SA11 to SA16 as planned, in `src/PhobosFramework/Machines/MachineTrips.cs` (the trip, its
comp, the reset job) and `src/PhobosFramework.Plants/TankJolts.cs` (the tanks). `MachineTripRule` has the sums. What differs, or was not said:

- **What gets it**: every building of ours whose plant has machinery of its own, and both generator halls. They are given it as the game starts, only with
  Odyssey, so no Def lists it. The pulp vat, the wood chipper, the dry dock and our computers are neither works nor generators and do not trip.
- **Only what is at work trips**: a generator hall while it gives power, a works while it draws electricity of its own. So a lime kiln that needs none has
  nothing to trip, and neither has a works at rest.
- **A tank on a generator hall goes on** when the hall trips: it is no works.
- **Where it stands is its middle cell**, for the ship's floor and for how hard a ramming is felt.
- **A blow is one hit as the game counts it**, after armour and the like. An explosion hits a building once, however many of its cells it covers.
- **A builder resets it**: Construction, ahead of broken-down buildings, a quarter of an hour, one pair of hands.
- **It is told four ways**: the message (one for a ramming, however many tripped), the alert, the amber lamp a works in trouble has, and a line in the
  building's log. A works' window and the Machine tab say it too.
- **The one alert moved to the core.** "Machine needs seeing to" and a home's reports of its machines were loaded only with D'thorga Chemistry, since the plants
  became a part of their own (0.958.0). A generator hall or a computer in a game without it was named by nobody.
- **"Figures only, no consequences" stands trips down too**, as it does every stop. Switched off in a fight, the setting brings a tripped machine back within a
  few seconds.
- **A tank's damage is dealt as a blow**, so a tank already nearly gone may be destroyed by it, and then bursts by the rule that was there.
- **For testing**: the dev action "Machine: trip it", anywhere, and "Ship: a ramming of 4 g at the pointer", which is felt as up to 12 g beside it.
- **Cost as built:** one comparison for each blow to such a machine, one walk over the map's few works, halls and tanks at a ramming, and a look every 250 ticks
  at one that has tripped. Nothing else.

## How hard a loose vehicle hits

By `OverrunRule` as it stands: 4 damage for each tonne at each cell a second, 5 at least and 400 at most; the vehicle takes half
itself. The speed is what the jolt gives it over the cells it slid, less friction at 0.6 g [A: rubber on dry steel, a round figure],
at the vehicles' own metre to a cell [C, computed].

| Jolt | Slides up to | Speed at the end, at most | 2 t car | 10 t truck | 30 t vehicle |
| --- | --- | --- | --- | --- | --- |
| 2 g, a hard burn | 1 cell | 5.2 cells/s | 42 | 210 | 400 |
| 3 g | 2 cells | 9.7 cells/s | 78 | 388 | 400 |
| 4.5 g | 3 cells | 15 cells/s | 121 | 400 | 400 |
| 6 g, a very hard burn or a ramming | 2 to 4 cells | 21 cells/s | 165 | 400 | 400 |

- **Stopped sooner, it hits softer**: a truck parked against the wall takes the least blow, 5. So where it is parked matters.
- **One limit** (SA6) [A]: a wall takes at most 60% of its full hit points from one slide. **A person has none** [O, card `sa-slide-people`]: a real truck at
  that speed kills, and so does this one. By the table, a loose two-tonne car can already kill at 3 g; in `hb-s6.1` the alert says so in words.
- **Honest data, not dice.** The jolt comes from a burn or a hit that happened, and every figure after it is a sum.

## The owner's look, first

Building was to wait for this; the go of 30 Dec 2026 came first, so it is now a look at what was built. On a **copy** of the save, with Hard Burn on, in dev mode: its action "Engagement: fight ship class..."
starts a fight. Park one car and one large vehicle aboard, one of them against a wall. What would help the plan most:

1. Does a burn move the vehicles at all, and does either end inside a wall or over other things?
2. How often do jolts come in one fight: once or twice, or all the time? (Every ten seconds at most.)
3. Does either end in a doorway, and does the bulkhead then stay open? (On its "Hard" preset it would grind the vehicle down: SA7.)
4. Do shells reach machines deep in the ship, or mostly the outer rooms?
5. Would chaining four vehicles before a fight feel like a crew's work, or a chore?

**One sentence on each is plenty, and "didn't notice" is an answer.** If vehicles never move at all, SA6 still stands on its own.

## The cards

Asked on 29 Dec 2026 and **answered by the owner the same day** [O]. `sa-slide-people` and `sa-machines-start` are against the agent's lean.

| Card | The owner chose [O] | What was offered beside it |
| --- | --- | --- |
| `sa-slide-people`: how hard does a loose vehicle hit somebody in its way? | **Full weight, and the setting starts on**: no limit for people, on from the start, "because the alert and the chains give fair warning. An exception to your rule, made knowingly" | Badly hurt, never killed outright by one slide: at most 20 damage [lean]. Full weight, with the setting off at first |
| `sa-machines-start`: does "Hard hits trip machines aboard a ship" start on or off? | **On**: every player meets it in their first hard fight. An exception to the rule | Off, by the rule for a high risk [lean]. Two settings: works on, generators off |
| `sa-trip-back`: how does a tripped machine come back? | **A colonist resets it, or by itself after a day** [lean], as the radios do | Only a colonist can reset it. By itself after an hour |
| `sa-rough-landing`: is the game's own crash landing a jolt too? | **Yes** [lean]: loose vehicles near that thruster slide, less the further away they stand | No, only Hard Burn's fights. Only within a few cells of the thruster |
| `sa-chains-off`: with the chains' setting off, what does a jolt do to a vehicle? | **Nothing: it stays where it is** [lean] | Leave it to Hard Burn. It still slides, and hurts nothing |

## The slice, in three pieces

`hb-s6` in `config/designs/hb.json`. Each piece is playable alone. Pieces 1 and 2 came in one version, since the second is one more source of the first's jolt.

| Piece | What it builds | Rows | Waits for |
| --- | --- | --- | --- |
| `hb-s6.1` | **The jolt and the chains**: Hard Burn as a source, chaining by hand, the slide, who is told, the first setting | SA1, SA2, SA4 to SA9, SA16 to SA18 | **Built**, Framework 0.993.0 |
| `hb-s6.2` | **A rough landing jolts too**, for players without Hard Burn | SA3 | **Built**, Framework 0.993.0 |
| `hb-s6.3` | **Machines feel it**: works and generators trip and are reset, full tanks are hurt by a ramming, the second setting | SA11 to SA15, SA16 | **Built**, Framework 0.994.0 |
| `hb-s6.4` | **One order for every loose vehicle**, on the ship's controls and from the alert | SA19 | **Built**, Framework 0.1005.0 |

SA10 (the binders) comes with whichever of `ll-s1` and `hb-s6.1` is built second, since both need the chains' picture.

**Files a build touches:** `src/PhobosFramework/Machines/` (the jolt, the generators), `src/PhobosFramework.Plants/CompPhobosPlant.cs`
and `CompPhobosPlantBreaches.cs`, `src/PhobosFramework.Vehicles/Service/BrakeOverrun.cs`, `MoveRefusals.cs` and
`GravshipLaunchWarning.cs`, `src/PhobosFramework.Vehicles/Systems/CompPhobosSetUp.cs`, `src/PhobosFramework/FrameworkMod.cs`,
`mods/PhobosFramework/Mods/HardBurn/` (new) and its `LoadFolders.xml`, the tie-in register, the vehicle and chemistry chapters of the
player guide. New rules, game-free, with tests: the slide's speed, the trip, the tank's blow.

## Checked against the other designs

Read on 29 Dec 2026: every list in `config/designs/` (`design-progress plan`), the handoffs saved on K:, the queue (empty), and
[outstanding work](../outstanding-work.md). "Edit" is what the build changes there. **Nothing was changed in the low loader's files,
which another session holds.**

| Design | How it meets this one | The edit |
| --- | --- | --- |
| [The low loader](../vehicles/vehicle-low-loader.md), LL8, LL21, LL24 (`ll-s1`, its trailer half waiting for its picture) | The same chains, work and binders. Both widen who may use the set-up job. A vehicle on its deck counts as held (SA9) | LL8's row gains "the same chains hold a vehicle on a ship's deck: `secured-aboard.md`, SA4"; LL24's gains SA10. **Made by whichever is built second**; `hb-s6.1` does not wait for `ll-s1`, since `DeckRule` is already built |
| [Emergent play](../archive/vehicle-emergent-play.md), EM18 and EM29(b) | EM18's launch window gains a second list; EM29(b)'s overrun gains a second cause | EM18's and EM29's rows gain a pointer to SA8 and SA6 |
| [Machine systems](../machines-and-chemistry/machine-systems.md), `ms-s6` (a cost line for each kind of machine) and `ms-s8` | A trip is one more stop with a named cause, beside its stages. Its rule that breakdowns with a cause stay as they are holds: this is one | Its list of what stops a machine gains "a hard hit, aboard a ship" |
| [The tank farm](../archive/tank-farm.md), TF4 | The leak rule is used, never changed | TF4's row gains "a ramming can bring a full store below half: SA13" |
| [Fine chemicals](../machines-and-chemistry/chemistry-fine-chemicals.md), `fc-s1`, `fc-s2` | A kettle's batch would be stopped by a trip as by a power cut. What a stopped batch loses is that record's rule | None. `fc-s2` tests its kettle against a trip if `hb-s6.3` is built first |
| [The nuclear pulse](../world/nuclear-pulse-and-radio.md), PU2 | The reset job's shape and the day are taken from it | None. If a third thing trips, the job becomes one for all |
| [The strategic submarine](../boats-and-submarines/strategic-submarine.md) | A hit on her hull already strikes what stands inside. She could send jolts too: her crew's vehicles and machines aboard are the same case | None now: a third source, one line, with a card of its own first |
| [Places that sleep](../world/places-that-sleep.md) | A ship's map at rest has no jolts. The two marks (SA17) lift and set down with their things | None |
| [Damage marks](../archive/damage-marks.md) | A struck wall, tank and vehicle show their marks by what they already read | None |
| [Things in orbit](../archive/things-in-orbit.md) (`hb-s5`) | A strike on a ship's map is a blow like any other; it sends no jolt | None |
| `hb-s2`, built: radars and jammers aboard as ship systems | They do not trip (SA14); Hard Burn's own hits scramble them by its own rule | None |
| `pf-s4`, `am-s4`, `gp-s5`, `f35-s18` and others in the vehicles' `Service/` and `Rules/` folders | They share folders, not files, with this one | None; each build claims its files |
| Sketch `sv-s13` (a gravship as an ark) | Nothing planned yet | None |
| `rw-s6`, parked on K: | Its script puts its card before the first card in `config/decisions.json`, whichever it is | None |
| [Outstanding work](../outstanding-work.md), EP5, EM18, LA7 | No clash | None |

## Test rows a build will need

Numbers are taken from the claims board when a piece is built.

1. A vehicle aboard is chained by two colonists, says so, refuses to drive with the reason, is unchained and drives.
2. In a fight with a loose car: the alert names it, a hard burn slides it, the wall and the car are hurt, the logbook has it.
3. The same with it chained: nothing.
4. A large vehicle never ends inside a wall or over another thing.
5. A breach beside a vehicle: the air takes people, never the vehicle. A sealed bulkhead with a vehicle in its doorway stays open and does
   not hurt it.
6. The launch window lists loose vehicles, and is silent when all are chained.
7. A crash landing slides a loose vehicle (without Hard Burn).
8. With the second setting on: a shell on a running works trips it; the lamp, the alert, the reset. A burn does not.
9. A ramming beside a full tank and an empty one: the full one is hurt, the empty one is not.
10. A save made mid-slide, with a vehicle chained and a machine tripped, loads with all as it was.

**Asked on 30 Dec 2026, once it was built.** One still waits on the Decisions page: `hb-fight-look`, is the sliding right, once a fight has been watched. Two are answered [O]:

| Card | The owner's answer | What was offered beside it |
| --- | --- | --- |
| `sa-secure-all`: one button that has every loose vehicle aboard chained down? | **Yes, one button** [lean], on the ship's own controls and from the alert: built, SA19 | No, vehicle by vehicle, as first built |
| `sa-trips-on-ground`: should a hard hit trip a works or a generator hall on the ground too? | **Only aboard a ship**, as built [lean] (SA15) | On the ground too, with its own setting, off at first. On the ground too, from the start |

## Thought through ahead

- **More things that slide.** Hard Burn throws loose goods itself. A pallet or a slung load of ours is goods to it. If the owner sees a
  bundle of ours fly, that is its rule working.
- **A third source** (the submarine's hull, a blast beside a parked gravship, a quake from another mod) is one line that says "jolted",
  with its g and its place.
- **Many vehicles aboard.** One order now asks for all of them (SA19). Taking the chains off again stays vehicle by vehicle, or several
  selected together: nobody has asked for all at once, and a ship that has landed rarely drives everything off.
- **The enemy's ship.** Ramming her jolts her too. Our machines are not aboard her, and a raider's vehicle would slide.
- **Hard Burn learns of vehicles by itself.** If its author ever does what SA7 does, our hooks answer the same way and cost
  nothing. A short note to him about the middle-cell walk is offered to the owner in the review's cards; that was "See it first".
- **What would undo this:** its routine names change. `update-check.py` says so, the source goes quiet, and vehicles then fall back to
  being moved by it as today. That is the one bad fall-back, so the log line for it is a warning, not a note [A].

## What a next game would need

The jolt (a cause, a direction, g by place) and its three sums are game-free. A next game with vehicles aboard ships supplies its own
walk and its own chains.

## Who chose what

- **The owner:** chains, and machines that feel a hit, the second behind a setting of its own (card `hb-chains`); to see a fight
  before anything is built (card `hb-vehicles-thrown`); chaining as part of the work, by hand (card `ll-chains`); no reactor of ours;
  leaks need no setting; that things are disabled for a time and not destroyed (7 Dec 2026); the five cards above, with both settings on at first.
- **The agent, for the owner to revise:** every figure; the grades; that a burn never trips a machine; that it is aboard a ship only;
  the limit on what a slide does to a wall; that chains cost no steel; that Hard Burn never moves a vehicle; the pieces and their order.

## Sources

- Hard Burn 1.0.2 by ctdj, and RimWorld's own crash landing (Ludeon Studios, Odyssey), read by decompiling the shipped assemblies,
  29 Dec 2026 [C]; summarised in our own words.
- Four chains, front and rear: the National Transport Commission's Load Restraint Guide 2018, as LL8 quotes it [S].
- Ours: `BrakeOverrun.cs`, `OverrunRule.cs`, `DeckRule.cs`, `MoveRefusals.cs`, `CompPhobosPlant.cs`, `StoreBreachRule.cs`,
  `RadioPulse.cs`.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (30 Dec 2026):** **all four pieces are built** (D'thorga Framework 0.993.0, 0.994.0 and 0.1005.0): the jolt, the chains, the slide and the game's own rough
landing ([as built](#pieces-1-and-2-as-built)), machines that feel a hit ([as built](#piece-3-as-built)), and one
order for every loose vehicle (SA19). The go is the owner's of 30 Dec 2026: "go
through, `hb-s5`, towards, `hb-s6`, sequentially". It is slice `hb-s6` of `config/designs/hb.json`. **The owner answered its five cards on 29 Dec**
([the cards](#the-cards)), two of them against the agent's lean: a sliding vehicle hits people with its full weight, and both settings start on. **Built
before the owner's own look at a fight**, which card `hb-vehicles-thrown` ("See it first") asked for and which nobody has reported: the agent read the later
go as covering it. [What to look for](#the-owners-look-first) still stands, and may change what is built. The binders (SA10) wait for the low loader.

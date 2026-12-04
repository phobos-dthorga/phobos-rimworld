# Dispatches: help and goods sent by another faction (4 Dec 2026)

**Status (5 Dec 2026):** designed, with the owner's answers in, and built in the [order below](#the-order-it-is-built-in). The call that shows what it waits for (FD1) is built in Radio Framework 0.200.2, not yet tested in game. The core and supply drops on it (FD2 to FD4, FD6, FD7) are built in Framework 0.448.0, not yet tested in game (rows 543 and 1603 to 1607). Parts and fuel for a grounded gravship (FD5, and FD8 for gravships) are built in Framework 0.449.0, not yet tested in game (rows 1608 to 1614). The same for vehicles, aircraft and convoys (FD8) is built in Framework 0.452.0, not yet tested in game (rows 1615 to 1620). Asking by radio (FD9) is built in Radio Framework 0.204.0 with Framework 0.453.0, not yet tested in game (rows 731 and 1621 to 1625). The mechanic who comes, and danger (FD10, FD11), are built in Framework 0.454.0, not yet tested in game (rows 1619 and 1626 to 1637). Work for a convoy on the road (FD12) is built in Framework 0.456.0, not yet tested in game (rows 1638 to 1640). **The way there (FD20, FD23, FD24, and the other factions' half of FD22) is built in Framework 0.458.0 with Radio Framework 0.211.0**, not yet tested in game (rows 1751 to 1761). **The crash site (FD21) is built in 0.459.0**, not yet tested in game (rows 1762 to 1768). **Your own aircraft over enemy sites, the full radar sum near them, and your own batteries' mistakes are built in 0.460.0 with Radio Framework 0.212.0**, not yet tested in game (rows 1769 to 1777). **So FD1 to FD24 are built whole.**

**Where it came from.** A colonist beside a broken-down Hind looked stuck on the radio. He was keying a call by Morse, and nothing showed it. The owner then asked: "when you have a broken down vehicle, aircraft, etc. and no option for fixing it any other way and therefore getting back home, is that you request help from a friendly faction for maybe at the cost of some goodwill", who "come in with their own vehicle, aircraft, etc. with the needed replacement parts that have been communicated over said radio line, and either you or the friendly then does the fix". [O]

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in the game's code, our code or the Defs, in our own words.

## Read this first

- **A dispatch is one faction sending goods, a person, or both to a place, and coming back.** It knows nothing of vehicles, gravships or radios. The owner: "Genericize this where you can so it can be used in a multitude of ways, planned and unplanned." [O]
- **The rescue is its first big use**: a vehicle, an aircraft, a convoy on the road or a gravship that cannot go on. **Send the parts**, or **send a mechanic**, who costs more and does the work in front of you. [O]
- **Any comms console can ask, a gravship's too, and any radio call.** The owner: "this opens up opportunities for those wanting to just work with Gravships and these features." [O] So it works with the game and Odyssey alone.
- **It costs goodwill, by what the parts are worth.** No silver. A clear radio line is cheaper, and a favour owed pays. [O]
- **If enemies are near, they say so and you choose**: they land anyway, dearer, or drop the parts instead. [O]
- **Helpers can be shot down on the way**, by enemies of theirs, where you turn that on. They tell you first, and can go round. [O; see [the way there](#the-way-there-and-what-is-on-it)]

## The owner's answers (question cards, 4 Dec 2026)

| Question | Answer |
| --- | --- |
| How does the help arrive? | **Both, two prices**: parts your people fit, or a mechanic, dearer |
| What does it cost? | **Goodwill by the parts' worth**; cheaper on a clear line; a favour owed pays; no silver |
| How much is built now? | **Record everything, build the rescue whole** |
| What does the mechanic do? | **Gets out and works**, visibly; can be shot, downed or treated |
| What if enemies are near? | **They warn, then you choose**; a lost aircraft costs more goodwill |
| Who can ask? | **Any radio call to that faction**, for anything of yours that is stuck, **and any comms console** |
| A gravship that cannot lift off? | **A mechanic too**: fuel and parts, and their mechanic mends what broke down |

## The four questions

- **What it lets you do:** get home from a breakdown you have no parts for, by talking to somebody.
- **What it stops you doing:** being careless with friends. Each call spends goodwill, a faction comes once a day, and a lost aircraft is remembered.
- **How it changes things:** a radio and a friendly town along the way become part of planning a journey. What breaks, and what is in the cargo, matter less than whom you can reach.
- **Who notices:** the faction (goodwill, its own people and aircraft), raiders near the spot, whoever tends a hurt mechanic, the letters, and later the region's other factions.

## Its pieces

| Row | What | Marks |
| --- | --- | --- |
| FD1 | **A call shows what it waits for**: the game's bar over the caller, and the step and time left in their job's line | [O, "a vanilla progress bar"] **Built**, Radio 0.200.2 |
| FD2 | **A kind of dispatch is a Def** (`PhobosDispatchDef`): its words, who may be asked, price figures, how long it takes, which couriers, the setting that switches it off. A new kind is often XML alone | [O, A] **Built**, 0.448.0: words, who, price, wait and choices; the setting, a price by worth and a time by distance, 0.449.0 |
| FD3 | **An order is one saved shape** (`DispatchOrder`): sender, receiver, from, target, goods as asked and as heard, tasks, price, times, courier and fate. **Neither end has to be the player** | [A] **Built**, 0.448.0, without tasks and "as heard", which come with their rows |
| FD4 | **A target is a thing, a cell on a map, or a place on the world map.** A thing is followed when it moves, so a ship that flies on is still found | [A] **Built**, 0.448.0, for a colony and its ship; any thing, 0.449.0 |
| FD5 | **What is wrong, and what would it take** (`DispatchTrouble`): goods, tasks, hours, and what is beyond help. A mod adds a source for its own things (`PhobosTroubleSourceDef`) | [A] **Built**, 0.449.0, for goods and what is beyond help |
| FD6 | **Couriers, in order of preference**: goods by our aircraft, unseen parachutes or the game's drop pods (`PhobosCourierDef`); people by our helicopter, a shuttle or on foot (`PhobosCarrierDef`). Each says where it can go | [A] **Built**: goods 0.448.0, people 0.454.0 |
| FD7 | **Supply drops become a dispatch.** The same offer, price and goods, on the new core. Players without Vehicle Framework get them too, by drop pods | [A] **Built**, 0.448.0 |
| FD8 | **The rescue by parts**: gravships first, then vehicles, aircraft and convoys | [O] **Built**: gravships 0.449.0, the rest 0.452.0 |
| FD9 | **By radio**: the line's price, mishearing, favours | [O] **Built**, Radio 0.204.0 |
| FD10 | **The visitor**: a mechanic who gets out, walks over, works through the tasks and leaves. Any dispatch with tasks uses the same behaviour | [O] **Built**, 0.454.0 |
| FD11 | **Danger** (`PlaceDanger`): how dangerous a spot is *for a given faction*. A plain question any feature may ask | [O, A] **Built**, 0.454.0 |
| FD12 | **Work for a convoy with no map**: a halt on the road, repairs finishing one by one | [A] **Built**, 0.456.0 |

**The asking is separate from the dispatch.** The choices, prices and refusals are plain data (`DispatchOffers`); the console, a radio call, a quest or a button each show them their own way.

### What it should fit without changing the core

| Built here | Planned elsewhere, could use it | Not planned |
| --- | --- | --- |
| Supply drops; rescue of a vehicle, aircraft, convoy or gravship | A faction doctor who comes in person; a research partner's visit; other factions' flights ([LR6](living-region.md)); a flight in trouble (LR10); towns helping each other after a strike (LR14) | You sending the dispatch, to rescue **them**; hired guards for a convoy; fuel ordered to a camp; another mod's own kinds, by XML |

**Where the line is drawn** [A]: nothing is added that no use here needs. A use in the last two columns may need one more courier or task, never a new order, journey, price or visitor.

## The rescue, from your side

1. Call a friendly faction, by radio or at any comms console. If something of yours is stuck, the call offers **Ask for help with ...**: a list when there are several.
2. The next page says what stops it and what they would bring, with the offers and their prices. **If nothing but work is needed (a shorted wire, a flat battery), only the mechanic is offered, and it says why.**
3. By radio they read the list back as they heard it. On a faint voice line one item may be wrong. Morse, digital lines and the console never mishear.
4. They arrive after the flight. A letter says what came, or what went wrong.

**By radio, as built in Radio 0.204.0 with Framework 0.453.0** [A, for the owner to revise]:

- **Every kind of dispatch is on a radio call**, by voice, Morse and digital, with no code of the radio's own for any one of them (`RadioDispatches`). Another mod's kind is there as well.
- **They read back only where words can go astray**: a voice line on which a request is misheard one time in a hundred or more. The same chance decides whether this list is wrong. **A supply drop is read back as well**, where before its goodwill was lost. Traders and soldiers keep the old rule.
- **What can be wrong**: a supply drop becomes another load; a list loses one thing, or has half of it. The only thing on a list is never lost. The price goes by what they wrote down.
- **You may have it said again as often as you like**, for nothing: what a weak line costs is your attention. Nothing is paid until you say yes.
- **A favour** is a second line under each offer: it pays up to 12 and is used up whole. If they find nobody to bring it to, what it paid is remembered again, by the same share as goodwill returns.
- **A caller with no colony** can still ask for help with something stuck, but not for supplies.
- **It leans on relays** only as every call does: a town they bring into reach can be asked ([relays](radio-advice-and-relays.md#relays)).

### What they bring for a vehicle or an aircraft

| Cause | What comes | Who can fix it |
| --- | --- | --- |
| A destroyed part, a worn-out condition, oil, coolant | Our own part items, less what is aboard | Either |
| An empty tank | Half a tank [A] | Either |
| A flat battery | A start, as a town gives | The mechanic |
| Shorted wiring or battery, damaged parts | Nothing but work | Either; your people can already do it free |
| Needs a tuning rig | The parts; the rest is named as beyond them | Nobody in the field |

Fittings and services that don't stop it are left out. With "destroyed parts need supplies" off, destroyed parts are work only. A vehicle without our systems gets fuel, and repair of its own broken movement parts.

**As built in 0.452.0** [A, for the owner to revise]:

- **What stops it is asked of what stops it** (`VehicleStoppage`): each stage of our systems that refuses a start, a move or a take-off, damage that stops it, no flight speed left, and the tank.
- **For a refusal, the cheapest service that puts that figure back.** A blocked fuel filter can be rinsed with nothing, so nothing is brought for it.
- **With it come the destroyed parts that have a job in its machinery**, and any that move it or fly it. What nothing stops is never asked about.
- **An aircraft with a tenth of a tank or less counts as dry.**
- **Vehicle Framework's own refusals that damage can cause** are no speed on the ground and no flight speed [C]; both are read. Too heavy, roofed over and too few crew are not breakdowns.
- **A vehicle without our systems** is brought fuel only: its repair costs nothing, so there is nothing to bring. A mechanic fills its tank, and no more.
- **What the parts are worth** [C]: a gas turbine 1,550 silver (31 goodwill), a piston engine 420, a reduction gearbox 570, a flight computer 385. The cap of 40 is reached only by two turbines, so it stands.

### What they bring for a gravship

From the game's own check before a launch [C]:

| What holds it | What they can do |
| --- | --- |
| The pilot console, a thruster, a fuel tank or the engine has **broken down** | One component each, the game's own cost; the mechanic ends the breakdown |
| **Not enough fuel** | Enough for the least launch and a short jump [A], less what is aboard |
| A part **badly damaged** | Work only, as the game's own repair |
| No thrusters, a blocked thruster, no floor, cooling down, or parts **not claimed** | Nothing they can bring. The call says which it is, and that unclaimed parts need **Claim** first |

**As built in 0.449.0** [A, for the owner to revise]:

- **Only what keeps it on the ground is brought.** With one pilot console and one thruster working, a second one that broke down is left for later. A fuel tank does not break down in the game, and its fuel counts.
- **One component more than the breakdowns**, because the game's own repair can fail and use its component up.
- **Too little fuel** means less than any flight costs (5 tiles of plain use). They bring it up to 15 tiles.
- **Vanilla Gravship Expanded's tanks take astrofuel by hand**, so that is what comes, in the amounts its own Defs give. It is read by name; the core refers to no other mod.
- **What lies on the ship's map for the colony to use is taken off the list**; what is forbidden is not.
- A part that is only damaged stops no launch, so it is left to your people.

## The journey

- **Time** [A]: 1 game hour and 100 ticks a tile, between 2 and 12 hours. By radio it counts from the town on the line; by console, from their nearest town.
- **It goes to where the thing is when they get there.** Destroyed or sold: they turn back and half the price returns. Already mended: parts still come, and a mechanic turns back for half. A map that closed, or an aircraft aloft, makes them wait a while first; after two days a letter says so and the goodwill returns.
- **One rescue a thing at a time, and one day between requests to a faction**, separate from supply drops.
- **The order has a fate, with "lost on the way" in it from the start**, so the shoot-downs below need no conversion of saves.

### Where each courier can go

| Where | Parts | A mechanic |
| --- | --- | --- |
| A map on the ground | Our aircraft drops them beside it; else parachutes from one unseen, or the game's drop pods | Lands within 15 cells in our hovering aircraft; else a shuttle; else walks in from the edge with the parts |
| A ship in orbit | The game's drop pods, **on an open deck only** | A shuttle, on open deck with room. With no room, only the parts are offered |
| A convoy with no map | Straight into its cargo | A halt on the road |

Read in the game, 4 Dec 2026 [C]:

- **Drop pods refuse cells open to space, and go through a thin roof by default.** On a ship in orbit that would let the air out, so there we never allow it: with no open deck the offer is refused, saying why.
- **The game's own shuttle thing comes with Royalty, but its picture and the way shuttles land and leave are in the base game.** The helpers' shuttle is therefore Defs of ours over those, for every player.
- **The game draws a work bar only over the player's own people**, so the mechanic's is drawn by our own copy of it.

## The mechanic

- Gets out with the parts, walks over, works one line at a time, then goes back aboard. **Finished lines stay finished.**
- **Downed or killed:** the work stops; their transport waits a while, then leaves. One left behind walks off the map when able.
- **Their aircraft lost:** the message there is today, and more goodwill lost.
- **The thing moved, flew or was lost while they worked:** they pack up, and say what was done and what was not.
- **The gravship's launch warning names a mechanic still aboard**, so nobody is carried off by accident.
- **Nowhere to land:** said at the call where it can be known; otherwise the parts are dropped and the mechanic's share returns.

**As built in 0.454.0** [A, for the owner to revise]:

- **A task is one class** (`DispatchTask`): where, how long, whether it is still wanted, and doing it. For a gravship: a breakdown, and the tanks. For a vehicle: the tank, each repair and each service that its stoppage names, the damaged parts that move it or fly it, and a start, in that order. Each ends in what a colonist's or a town mechanic's work ends in.
- **How long:** an hour each, and a quarter for a start, as a town takes.
- **Their job is our own** and never asks whose the thing is, so they can work on yours.
- **Damaged parts**: those under half their health are made whole, as a colonist's own repair does for nothing. It comes after the replacements, which go in roughly in the field.
- **Nothing that needs a tuning rig** is among the work; the parts for it still come.
- **What they bring** is everything the work takes, less what is aboard: what lies about on the map is not theirs to look for. It stays with the dispatch until it is used, so it weighs nothing on them. Parts for a vehicle go into its cargo first; the rest is put down when they finish.
- **They come** in a helicopter of ours where their faction has one and there is room for it within 20 cells; else in a shuttle; else on foot from the edge. A helicopter that finds its ground taken puts them down at the edge.
- **The shuttle needs no expansion**: its picture, landing and sounds are in the base game [C], on Defs of ours.
- **They stay a day at the most.** Their ride waits six hours for somebody who fell. In orbit, where nobody walks home, another shuttle comes two hours after theirs is gone.
- **A ride destroyed on the map where they work costs 15 goodwill**; one left behind when your ship flies off does not.
- **Danger** is any enemy of theirs that fights within 45 cells, or a gun in place within its own range. It is asked at the call and again as they arrive.
- **The price for a mechanic is three quarters for an ally**, as for the goods.

**On the road, as built in 0.456.0** [A, for the owner to revise]:

- **The same visit and the same tasks, with nobody to be seen**: a `PhobosCarrierDef` that goes to the road, and the order's own look every 250 ticks in place of a walking person. The convoy is stopped as they meet it, and its own text says what they do and how long it still takes.
- **Moving on ends it**, or being caught up in something on a map. What is done stays done, and a letter says what is left.
- **No danger is asked of the road**: what may wait on the way there is [its own question](#the-way-there-and-what-is-on-it) (FD20).

## The price

All [A], for the owner to revise.

| Part | Goodwill |
| --- | --- |
| Parts and fuel | 1 for each 50 silver of market value (the supply drop's 800 for 15 is about that), at least 5, at most 40 |
| A mechanic | +10 |
| Landing in danger | +10, and another 15 if the aircraft is lost |
| An ally | Three quarters |
| A clear radio line | Two thirds; the console pays the plain price |
| A favour owed | By radio: pays up to what a favour is worth (12); goodwill pays the rest |

**Who can be asked:** any faction that is not hostile, of industrial level or later.

## The way there, and what is on it

**As built in Framework 0.458.0 with Radio Framework 0.211.0** (FD20, FD23, FD24, and FD22 for other factions' mistakes). Not yet tested in game.

### The owner's answers (question cards and messages, 5 Dec 2026)

| Question | Options offered | Answer |
| --- | --- | --- |
| Where do radar sites stand? | Towns and own stations · Towns only · Own stations only | **Towns and own stations**: bigger towns have radar and missiles, some factions also keep lone stations on high ground. Knocking one out makes that faction's missiles see far less there |
| How do you come to know of them? | You find out · All shown at once · You find out, with a setting | **You find out**: a faction names it when asked for help, your radar or aircraft picks it up, you travel close by, or it fires at somebody |
| Are they a danger to your own aircraft? | Yes, own setting, off · Only friendly mistakes · Not yet, only helpers | **Yes, with its own setting, off** ([as built](#your-own-aircraft-and-your-own-batteries)) |
| Do enemies go to a crash site too? | Sometimes, own setting · Never · Always | **Sometimes, with its own setting, off** |

- **"They should probably have a more simplified version of their sim code ... for performance reasons."** [O] So a site is a few figures, asked only when a flight is looked at.
- **"Perhaps we can have the full sim code for an NPC RADAR come in effect as you approach them?"** [O] Agreed: the simple sum for everybody's flights, and the radio's own radar sum for your aircraft near a site ([as built](#your-own-aircraft-and-your-own-batteries)).

### The parts

| Part | What it is | How something new joins |
| --- | --- | --- |
| `SkyWay` | A way across the world map, straight or round by one place, with who flies it, how high, and how large a radar sees it | Anything may make one and ask |
| `PhobosSkySiteDef` | A kind of air defence: missiles at towns, or a station on its own | **A Def, no code** |
| `PhobosSkyDangerDef` with a `SkyDanger` | A sort of danger to what flies; every one is asked about every way | A Def and a class |
| `Skies` | What threatens a way, the chance it has, flying it once, and the safest way round | |
| `DispatchWay` | A dispatch's way, saved with its order. **Any kind of dispatch has it**, another mod's too | `flightMetres` and `flightSquareMetres` on its Def |
| `StoryMercy` | The storyteller's say in trouble that does not come from its own list | Ask `Share()`, tell `Note()` |

### What the player meets

1. **You ask for something, and they know of a danger.** They name each site with its chance, and the chance altogether. Then: **go round** (safer, longer), **go straight**, or go back.
2. **Going round is offered only where it is clearly safer** [A]: at least a third less, and at least 3 in 100.
3. **A loss is looked at once on the way there, and once on the way home** for somebody who came to work. A letter says where, and who fired.
4. **What was paid is gone.** Where you knew and sent them straight, it costs the same goodwill as a ride lost among enemies, 15.
5. **The chance you are told is the one they have.** The storyteller's share is saved with the order.

### The sums, and the figures [A, for the owner to revise]

| Site | Where | Missiles reach | Own radar | Chance straight over it |
| --- | --- | --- | --- | --- |
| Short-range missiles | Two in five of small and large towns | 1.4 tiles, 42 km | 3 tiles | 25% |
| Medium-range missiles | About one in three large towns and cities | 3 tiles, 90 km | 5 tiles | 35% |
| Long-range missiles | Half the cities | 5 tiles, 150 km | 9 tiles | 45% |
| Radar station | Three factions in five keep one for each 8 towns, 3 at the most, on the highest ground 3 to 7 tiles from a town | None | 10 tiles, 300 km | Warns its side's missiles |
| An enemy camp or outpost | Wherever the game or a mod puts one | 1.2 tiles | None | 10% |

- **Seen:** by the fourth root of size, as the radar equation has it, and never past the radar horizon, 4.12 times the two heights' square roots in metres, in kilometres. A dispatch flies at 1,000 m and is as large as a helicopter, 10 m².
- **Not warned by a station:** three quarters of the reach, and half the chance.
- **The chance falls** to half of it at the edge of the reach. All together never more than 80%.
- **Where towns have what** is drawn from each town's own number, so nothing is saved for it, and the same town keeps the same.
- **A mistake by a faction that is no enemy** has a twentieth of the chance, with its own setting on.
- **The storyteller:** nothing where the difficulty has no large threats, and nothing within **the chosen storyteller's own** least days between two of them. The chance is multiplied by the difficulty's scale of threats, 1.25 at the most, and by the game's own figure for how the colony has fared, which falls after losses, **as far as the difficulty lets it count**. A long peace never raises it.
- **Not every storyteller is kind, and a player may have any of them** [O, 5 Dec 2026: "some storytellers ARE NOT kinder afterwards", and "you can't design for a storyteller. You have to read for what a player might potentially have, which is anything"]. So none is known by name (0.460.1):
  - **They are known by what they do.** Every storyteller's large threats to a colony pass one place in the game [C]. The last 12 gaps between them are kept, and **the shortest is the peace after a hit**, once there are 3 [A]. Quests' raids don't count, and a new storyteller starts afresh.
  - **Until then, by what is written of them**, where they use the game's own cycle of threats: its least days between two, or its quiet half where it brings one each time. A shorter gap shown later wins.
  - **Where nothing is known, there is no peace**, as a kindness has to be theirs.
  - **One who has sent no large threat in 60 days [A] brings none of this either.**
  - **After losses** it goes by the storyteller's own curve for the size of threats, as far as the difficulty lets it count (40% on Losing is Fun, 70% on Blood and Dust, 90% on Strive to Survive, all of it below) [C].
  - **Not read:** a mod that changes the size of raids by its own code and not by the storyteller's file.

### What a station is

- **You cannot see it until you know of it.** Then it stands on the world map with a ring for how far it warns, and you can attack it: the game's own guarded outpost with a radar beside it.
- **The radar is what counts.** Destroyed, a letter says so, and that faction's missiles there are no longer warned by it. They put up another somewhere else in 60 days [A], and you find out again.
- **A town's missiles** are in the town's own text once known, with a ring for their reach.

### Where it came down (FD21)

**As built in 0.459.0** [A but where marked, for the owner to revise]:

- **The place is on the world map at once**, on land within 2 tiles of where it was hit. Over open sea there is none, and the letter says so. Their own people need 4 days to get there; then it is over.
- **There:** the wreck, one or two people who cannot walk (two where a mechanic was on board, the one you met among them), and half to nine tenths of what it carried, which is yours.
- **They don't bleed**, as people found hurt in the game don't [C], so a long way is no race with a wound.
- **Each is safe** once every wound is treated, or once somebody has carried them to the edge of the map, or once they have left it alive in any way, a vehicle's stretcher rack included. **10 goodwill each**, or a favour with the radio mod.
- **A caravan does not take them along**, since they have a purpose of their own; the game would otherwise list them to be captured. Who captures one on purpose gets no thanks.
- **Enemies may go there** [O, "Sometimes, own setting"]: whoever fired, if they are your enemies too, half the time, times the storyteller's share. You are told as you arrive; they come 1.5 to 5 hours later, at 0.8 of what the game would send against those who are there.
- **`CrashSites.Make` knows nothing of dispatches**: any flight may end in one, such as [a flight in trouble](living-region.md) (LR10).

### Your own aircraft, and your own batteries

**As built in Framework 0.460.0 with Radio Framework 0.212.0** [A but where marked, for the owner to revise]:

- **The same sites fire at your aircraft in flight on the world map** [O, "Yes, own setting, off"], any aircraft under Vehicle Framework. A site that sees it is heard by a working **warning receiver**, fires as the aircraft passes nearest or is well inside its reach, and again after 2 hours if it stays.
- **What counts:** the height it flies at, its size to a radar, flares, jammers and pods, as for any missile in flight (`AirCombat`). A hit does what one does there: it flies on damaged, or comes down at a crash site if it can fly no more.
- **You are asked before it goes** where a site you know of lies on the way, stops included, with the chance altogether. A stop on the way can take it round. Nothing is said of sites you don't know.
- **The full sum close up** [O, "have the full sim code for an NPC RADAR come in effect as you approach them"]: for a site whose simple sum has your aircraft within reach, the radio's own radar sum is asked as well (`SkySight`): high ground between, the horizon, and the ground's echo under 100 m. Weather is left out, since the game has none where there is no map [C]. Without the radio mod the simple sum stands.
- **Your radars at home hear theirs** [O, "your radar ... picks it up"]: a working radar of yours comes to know of a site within that site's own radar reach with no high ground between.
- **Your own batteries may take a friend for an enemy** [O, "both ways"], with the setting for mistakes on: 6 in 100 for anything a friend sends you, a quarter of that while a search radar works, as their transponder answers, and half again with somebody on watch. **On Hold fire never**, and the page that tells of the danger says so. The missile is seen to leave, and it costs you 15 goodwill.
- **The storyteller's share is in all of it.** Where it allows nothing, nobody fires.
- **It stays apart from the Dead Man's Switch's defences**, which have their own setting. A tie-in that makes one sky of both is RD15.

### What it costs to run

- **Every setting off: nothing.** No site is worked out or put down.
- **On:** one look each game hour at the sites the player's caravans and colonies are near. A way is one sum for each site, some hundreds in a full world; the list is made again at most once an hour. Nothing runs for a site between flights.
- **With enemy fire at your aircraft on:** one sum for each site once a second for each aircraft of yours in the air, and the fuller one only for those within reach. Your radars at home listen once an hour, for sites you don't know of yet.

## Risk and settings

| Behaviour | What can be lost | Grade | Setting |
| --- | --- | --- | --- |
| Asking for a rescue at all | Goodwill, by your own choice, with the price shown | Low | **On** |
| A mechanic lands and works beside it | Goodwill, their people and their aircraft, by your own choice and with a warning | Moderate | **On** |
| Help from other factions can be shot down on its way | The help you paid for, and lives you asked for; told first, with a way round where there is one | High | **Off** |
| Air defences sometimes fire at friends by mistake | The same, by nobody's choice | High | **Off** |
| Enemies may go after those who came down | A small party far from home; told as they arrive, hours ahead | High | **Off** |
| Enemy air defences fire at your aircraft | An aircraft with its crew, at once; asked first where the site is known | High | **Off** |

**Cost to run:** nothing with no order; one short list every 250 ticks with one. What is stuck, the danger and a landing spot are worked out only when an offer opens or on arrival.

## Other factions' vehicles

The rescuers' aircraft is another faction's vehicle, crewed by its people, as a raid's or a supply drop's is. The core never asks whose a target is, so a dispatch between two other factions is only an order with a start, an end and two times. Offers to the player cover what the player owns.

## The dangers of the way, row by row

| Row | What | Answers | State |
| --- | --- | --- | --- |
| FD20 | **Shot down on the way** [O]: each leg of any dispatch asks every sort of danger whether it gets through, so it holds for supply drops, doctors and other factions' flights alike | **Lets** you choose whom you ask, and by which way they come. **Changes** which friends are worth having. **Noticed by** the faction that lost people. High risk: off | **Built**, 0.458.0 |
| FD21 | **The mirror** [A]: a helper who comes down is a flight in trouble (LR10), and you can be the one who comes | **Lets** you repay it in kind. **Noticed by** that faction, warmly | **Built**, 0.459.0 (`CrashSites`) |
| FD22 | **Friendly fire** [O, "a small chance"]: both ways, less with identification gear and with somebody at the radio | **Changes** what your guns may do by themselves while friends are due | **Built**: other factions' mistakes 0.458.0, your own batteries' Radio 0.212.0 |
| FD23 | **The storyteller's part** [O]: it decides when trouble on the way is allowed, and is kinder after a disaster if it is a kind one (LR17, LR18) | **Stops** it from piling on, with those who would | **Built**, 0.458.0 (`StoryMercy`), each storyteller at their own word from 0.460.1 |
| FD24 | **Other factions' radar sites** [O, "if performance allows"]: places on the world map, asked only when a flight passes; nothing runs in between | **Lets** a route round them be worth planning, and a station be worth attacking | **Built**, 0.458.0; your own aircraft and the full sum near them, 0.460.0 |

## The order it is built in

| # | What | State |
| --- | --- | --- |
| 1 | The call shows what it waits for (FD1) | Built, Radio 0.200.2 |
| 2 | This record | Written 4 Dec 2026 |
| 3 | The core, with supply drops moved onto it (FD2 to FD4, FD6, FD7) | Built, Framework 0.448.0 |
| 4 | Rescue by parts, for gravships (FD5, FD8), and the first setting | Built, Framework 0.449.0 |
| 5 | Rescue by parts, for vehicles, aircraft and convoys (FD8) | Built, Framework 0.452.0 |
| 6 | By radio (FD9), and the player guide | Built, Radio 0.204.0 with Framework 0.453.0 |
| 7 | The visitor and danger (FD10, FD11), and the second setting | Built, Framework 0.454.0 |
| 8 | A convoy on the road (FD12), and [the page for other modders](../modding/dispatches.md) | Built, Framework 0.456.0 |
| 9 | The way there: dangers, sites, the storyteller's part, the way round (FD20, FD23, FD24, and other factions' mistakes of FD22) | Built, Framework 0.458.0 with Radio 0.211.0 |
| 10 | The crash site, and enemies who may go there (FD21) | Built, Framework 0.459.0 |
| 11 | Your own aircraft over enemy sites, the full radar sum near them, and your own batteries' mistakes (RD14's enemy batteries, FD22) | Built, Framework 0.460.0 with Radio 0.212.0 |

## Related records

[A living region](living-region.md) · [Radar and air defence](radar-and-air-defence.md) · [Parachute airdrops](airdrop.md) · [Help by radio, and favours](radio-help-and-favours.md) · [Friendly towns by radio](town-help-by-radio.md) · [Radio advice and relays](radio-advice-and-relays.md)

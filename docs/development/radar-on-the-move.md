# Radar on the move, and every contact on the world map (6 Dec 2026)

**Status (6 Dec 2026):** **part B is built** (RMV10 to RMV15, Radio Framework 0.234.0 and Framework 0.478.0, on the owner's go of 6 Dec 2026 for
the whole research round): not yet tested in game, test row 1951; **a `perf.py` recording before and after is owed** (the owner was
asleep). **Part A's RMV1, RMV2 and RMV6 to RMV9 are built** (Framework 0.481.0, Radio Framework 0.236.0, slice 11): not yet tested in game, test row 1956; perf recording owed, before and after; what each row left owed is in its row. **RMV7's second half is built** (Radio
Framework 0.257.0, on the owner's card of 6 Dec 2026 "Now"): not yet tested in game, test row 2004. **RMV9's enemy sorties are built** (Radio
Framework 0.259.0, the same card): not yet tested in game, test row 2006. **RMV3 and RMV4 are built too** (slice 21,
Framework 0.494.0, Radio Framework 0.246.0, with the owner's picks of 6 Dec 2026): not yet tested in game, test row 1975; see "RMV3 and RMV4
as built" below. **RMV5, the marine radar, is built** (slice 22, Framework 0.538.0, Radio Framework 0.326.0; the owner's "Build it now", 8 Dec 2026): see "RMV5 as built". Both parts lean on
[three frameworks to gather](frameworks-to-gather-2026-12-06.md) (the world map kit, one emitter model, devices on vehicles).

The owner, 6 Dec 2026 [O]:

- "The RADAR fitting on vehicles/aircraft/etc. should act just like the ones you setup within your colony and on the world map. The
  performance penalty shouldn't be too bad given that they'd only be active when said vehicles are travelling on the world map, or at
  least, that's how I envision. If you have pushback, thoughts/suggestions of your own, etc. then I'd love to hear them!"
- "The contacts you see on your RADAR scope should all be viewable on the world map as well, and there should be someway of clicking
  what you see in the scope UI and be able to be taken to where said contact is on the world map. I was disappointed to find that
  after seeing a friendly aircraft on the scope, I could not find them anywhere on the world map."

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise; [S] a figure from a named source;
[authored] a gameplay figure of ours.

## Before you start

- **The vehicle radar fitting does one thing today**: it gives back half the aim an aircraft's guns lose to weather and dark, on a map,
  while airborne (`PhobosFitting_Radar`, `Fittings_AvionicsKits.xml:83`; read only by `TurretPace.RadarForTarget`,
  `src/PhobosFramework.Vehicles/Service/TurretPace.cs:47`). **Nothing on the world map reads it, and no vehicle carries a radar
  picture.** The Osprey's terrain radar only draws power (`UpgradeTree_Osprey.xml:152`).
- **Why it is flat**: the radar sum lives in the Radio Framework, which D'thorga Framework's vehicle code cannot reach. Moving the sum
  to the Framework core is GAT6 of [three frameworks to gather](frameworks-to-gather-2026-12-06.md), and comes first.
- **The scope has no click handling at all** (`src/PhobosRadio/UI/Dialog_RadarScope.cs`): blips have no hit test, list rows only a
  tooltip.
- **On the world map, contacts are 16-pixel blips with no label** unless the mouse is on one or the colony is selected
  (`src/PhobosRadio/UI/RadarWorldView.cs:81-93`), and there is nothing to click. Over-the-horizon contacts are not drawn at all
  (only a contact with an exact place is, `:48`).
- **A "friendly aircraft" on the scope is one of four things**, and two of them have nothing on the world map to find:

  | What it is | Backed by | On the world map today |
  | --- | --- | --- |
  | A player's or ally's aircraft in flight | Vehicle Framework's own flight object (`AircraftRadarTargets.cs:26-38`) | The game's own icon; our blip is skipped |
  | An ally's background flight (living region, LR7) | `SkyFlight`, simulated, no world object (`LivingSky/SkyFlight.cs:18`) | Our unlabelled blip only |
  | An ally's help on its way (faction dispatches) | `DispatchOrder`, no world object (`Dispatches/DispatchOrders.cs:29`) | Our unlabelled blip only |
  | The player's drop pods or shuttle | The game's travelling transporters | The game's own icon |

## The owner's cards (6 Dec 2026)

Each card as put: the chosen option first, then the others.

| Card | Chosen | Not chosen |
| --- | --- | --- |
| **Where a vehicle's radar works.** The agent's pushback: the cost is kept low by working a picture out only while someone looks at it, as the colony's is, not by where the vehicle is | **World map and parked**: in flight, in a vehicle convoy, and parked or deployed on any map. A parked aircraft sees little (a low antenna, ground clutter); a radar truck with a mast sees well. An on and standby switch, since a radar that transmits can be heard. And [O]: "I think player's will be discouraged from running RADAR sets in their vehicles while parked because not only will it cause wear and tear for their vehicles, but likely consume fuel and battery as well." | **World map only**: active only while travelling or flying on the world map; parked vehicles add nothing. **Aircraft in flight only**: no radar trucks or boats in this record |
| **How a contact exists on the world map** | **Marks you can click, one selected**: every contact drawn with its label, rough ones as a patch about a tile wide; a click on the scope or its list jumps there; a click on a mark selects it through **one reusable world object** that follows the selected contact, so the game's info pane and buttons work. Nothing extra is saved | **A world object per contact** (RD8's first design in [radar and air defence](radar-and-air-defence.md)): simplest to select, but each is saved, and other mods walk the world-object list, so cost and risk grow with air traffic. **Clickable marks only**: jump and open the scope, but no info pane and no buttons |
| **Which radar showed the friendly aircraft the owner could not find** | **An ordinary colony radar** (a gap-filler, air-search or long-range station, the contact inside its ring) | Not sure; the over-the-horizon radar; a picture sent from elsewhere |

So the likeliest cause is the unlabelled 16-pixel blip, most likely an ally's background flight, which has no world object to select. A
line-by-line read of `RadarWorldView.cs` (6 Dec 2026) found no fault in the code; that read is not a test in game. **Test row 1795**
("The world map", Radio Framework 0.213.0) is where this shows; the owner's report is offered to them as a verdict on it.

## Part A: radar carried by vehicles (RMV1 to RMV9)

### The kinds of carried radar

A fighter's nose radar is not a search radar, so the fitting splits into honest kinds [A]. Every figure is [authored] until a source
is found, sized against the colony's three radars (gap-filler: X band 9,400 MHz, 25 kW peak, 28 dBi, 8 m mast; air search: S band
3,000 MHz, 100 kW, 33 dBi, 15 m; long range: L band 1,300 MHz, 1 MW, 38 dBi, 30 m; `mods/PhobosRadioFramework/Radar/Defs/Radar.xml`).

| Row | Kind | Carried by | What it sees | Notes |
| --- | --- | --- | --- | --- |
| RMV1 | **Nose radar** | Fighters and attack jets that have one (the Harrier's; not the A-10 or Su-25, which have none in life) | Aircraft in a forward sector (about 120 degrees), out to well short of a gap-filler | Keeps today's aim help. On the world map, it finds aircraft ahead **Built (slice 11): the existing nose radar fitting carries a `CarriedRadarExtension` (9,700 MHz, 3 kW, 30 dBi, 120 degrees [authored]) and keeps its aim help, now only while switched on. Still offered on any aircraft, as before: limiting it to fighters is left to the owner.** |
| RMV2 | **Weather and navigation radar** | Transports and helicopters | Rain ahead (the radar's rain model, RD4) and high ground; aircraft only close | Lets a flight see a storm cell and go round it; the Osprey's terrain-following radar becomes this kind made real (RMV9) **Built (slice 11): `PhobosFitting_WeatherRadar` on the same mount (one or the other), 9,375 MHz, 5 kW, 28 dBi, aircraft within 15 km [authored], the rain where it is (on a map; over the world map it cannot tell [A]). Owed: high ground ahead, and the Osprey's terrain radar made this kind (it is an upgrade node, not a fitting).** |
| RMV3 | **Airborne early warning** | Big transports, as a refit (a dome on the back): real aircraft of the kind are transport and airliner conversions, such as the E-3 on a Boeing 707 and the Erieye on Embraer jets [S, general knowledge, not re-checked this session] | All around, far: the best radar a player can fly | Height is its gift: at cruise height it sees over the terrain shadow that blinds a ground radar. Pairs with the flying relay's "hold station" order (EW7 in [electronic warfare](electronic-warfare.md)) for patrols **Built (slice 21): see "RMV3 and RMV4 as built".** |
| RMV4 | **Ground surveillance mast** | Trucks (a mast raised when deployed, like the generator set's) | Aircraft low over the hills around it, and **moving things on the ground**: caravans and vehicle convoys on the world map, which no radar of ours sees today | A forward picket for an outpost or a camp **Built (slice 21): see "RMV3 and RMV4 as built".** |
| RMV5 | **Marine radar** | Surface boats (RD30; never submarines, which stay on the back burner) | Other vessels and the coast; aircraft low | X band in life [S, RD30's own sourcing] **Built (slice 22): see "RMV5 as built". The coast is not shown [A].** |

### How it works

| Row | What | Notes |
| --- | --- | --- |
| RMV6 | **One physics** | The same two-way sum as the colony's radars (GAT6), with the antenna at cruise height, convoy height or mast height. Looking down from height costs ground clutter (RD4's clutter rule), so an aircraft sees far but not everything below **Built (slice 11): `CarriedRadarPictures` in the Radio's vehicle part, through `RadarRule`, `NoiseFloor`, `RangeInRainMetres`, `SeenRangeMetres` and `MapComponent_PhobosRadar.Shadowed`; clutter whenever it looks down on a target or at one below 100 m, with no moving-target filter [A].** |
| RMV7 | **Its own picture and scope** | A third kind of radar picture beside the far picture and the over-the-horizon picture (`SentPicture`, `src/PhobosRadio/Services/RadarPicture.cs:116`), opened from a button on the vehicle and on its world-map object. **It reaches home only over a data link** (the radar data link upgrade, through relays: `RelayNodes.BestChain`), so a patrol far away is a picture you go and look at, or link home **Built in part (slice 11): `Dialog_CarriedRadarScope`, opened from the Radar scope button on the vehicle and on its flight, drawn with `RadarPlanDisplay` (moved out of the colony scope, the first of GAT11's pieces); a click goes to the contact on the world map. Owed: the picture home over the radar data link, and its contacts drawn on the world map.** **Built (Radio Framework 0.257.0): its contacts
are marked on the world map by the same marks as a home's (`CarriedRadarMarks`), not twice where a home's radars mark them; and its picture comes
to each home its radios reach, through relays (`CarriedSentPicture`, by `RelayNodes.BestChain` as a far colony's picture), with no data link part
to fit, since plots are small [A]. A vehicle on that home's map sends it at once; while data links follow the signal, it comes as often as the
way's speed carries a whole picture. A convoy's raised mast is now heard too (`CarriedRadarFleet`, one list of the radars that transmit).** |
| RMV8 | **What it costs to run** [O] | A device on a vehicle (GAT9): a switchable electrical load with real amps (today's 20 A is a stand-in, and the fittings audit's 24 V question applies), so fuel through the alternator while the engine runs and the battery when it is off come from the existing model; wear on the radar's part by running hours (new). **On, standby and short bursts** (RD17): standby is silent and sees nothing **Built (slice 11): the radar's load is a toggle starting on standby (the owner's card of 6 Dec 2026: "Standby, as built"), with `wearRole` RadarMount and 0.002 an hour (GAT9); `AirCombat` reads a radar on standby as not working. The 24 V question of the fittings audit stays open.** |
| RMV9 | **Being heard** | A transmitting radar is an emitter (GAT5): other factions' stations hear it (`EnemyRadars.Hears`, which today only listens for home radars) and their aircraft come looking, where the enemy skies setting allows. A message when one hears you, so it can be seen coming **Built in part (slice 11): `CarriedRadarHearing` every 250 ticks, an enemy site hearing within its own reach (the mirror of `EnemyRadars.Hears`), `NoteHeard` warning its faction's missile sites of the vehicle for 6 hours (saved), a message; the setting is "Other factions hear our carried radars" (Radio Framework, Radar page, Early warning, on). It is also an emitter (GAT5). Owed: their aircraft coming to look, which needs enemy sorties the skies do not have.** **Built (Radio Framework 0.259.0): a site that first hears
a vehicle's radar sends one aircraft of its faction out to where it heard it and home again (`SkySorties`, a flight of the living region's own
kind: saved, no world object, seen on the colony's radars; the Def `PhobosRadio_SkyLooking`, never flying by itself). Over the spot it finds the
vehicle if it is still within 2 tiles [authored], transmitting or not, and the faction's missile sites are ready for it for another 6 hours; it
attacks nothing, by the storyteller rule and the living region's LR16 [A]. Which vehicle a flight looks for is not saved: after a load it finds
nobody [A]. The setting's description says so; no setting is new.** |

**RMV9's risk** [A]: moderate. What can be lost is a vehicle or aircraft found and attacked; the player is told when they are heard, and
standby avoids it. So **a setting, on by default**: "Other factions hear our carried radars" (proposed; the label and its place in the
Radio Framework's settings are decided when built).

### The four questions (part A)

- **Lets the player** see the sky, and with a mast the ground, around a convoy, an aircraft, a boat or a camp far from home; fly
  early-warning patrols; watch over an outpost; send the picture home over a data link.
- **Stops them** running a radar for free: it burns fuel or battery, wears its part, and gives the vehicle away while it transmits.
- **Changes** how convoys and flights are planned: a radar truck goes ahead as a picket, an aircraft holds station on a patrol, a storm
  cell is flown round, and the radar goes to standby when it should not be heard.
- **What outside notices**: other factions' radar stations (they hear it); their aircraft (they come looking); the world map (the
  vehicle's own contacts drawn there); the colony, when the picture is linked home (its scope and warnings).

### Cost (part A)

- A carried radar's picture is worked out only while someone looks at its scope or its world-map marks, at most every 30 ticks
  (`radarLookTicks`), as a home's is. Its targets come from the shared list gathered once a tick for every radar
  (`RadarTargets.InFlight`).
- A radar on standby, or whose vehicle is not looked at, costs nothing but its electrical load, which the vehicle model already counts.
- Being heard (RMV9) is one check per enemy station on the existing 250-tick look, only while a carried radar transmits.
- **Owed before building**: a `python scripts/perf.py` recording before and after, on the owner's colony (ask first).

## Part B: every contact on the world map (RMV10 to RMV16)

Built on the world map kit (GAT1, GAT2).

| Row | What | Notes |
| --- | --- | --- |
| RMV10 | **Every contact has a label** | Friends and hostiles labelled always, up to a number in view [A] (the nearest first, so a busy sky does not drown the map); the rest on hover. The colours stay the scope's **Built (Radio 0.234.0): friends and hostiles `Always`, capped at the kit's 12 a frame, nearest first; others while their home is selected, and on hover.** |
| RMV11 | **Rough contacts drawn too** | An over-the-horizon contact as a patch about a tile wide, in its colour, with its label; never a precise blip, because it is not known precisely **Built: a `Patch` one tile wide.** |
| RMV12 | **From the scope to the map** | A click on a blip on the scope, or on a contact's row in the list beside it, switches to the world map, moves the camera there and selects the contact **Built: a click on a blip or a list row closes the scope and selects the contact on the world map (`RadarMarks.GoTo`); a thing over the colony is jumped to on its map.** |
| RMV13 | **A contact you can select** | One reusable "selected mark" world object follows the selected contact (GAT2; never saved, by the game's own rule for a Def with `saved` false). Its info pane: what it is, friend or foe, height, speed and heading, which radar sees it, since when. Its buttons: **follow** (the camera stays with it) and **open the scope on it** **Built: `RadarContactSelection`; speed and heading from the track's last two plots (`RadarTracks.MotionOf`), "since" from its first (`FirstSeen`); the buttons are the kit's follow (`KitGlobe.Following`) and the scope.** |
| RMV14 | **Real objects stay the game's** | Where the contact is a real object (a Vehicle Framework flight, the player's pods), the jump selects that object itself, so its own buttons work; our label is drawn beside the game's icon **Built: a `Beside` mark with `Real` set, so the click selects the object itself.** |
| RMV15 | **Lost contacts** | A contact that leaves every radar's sight keeps a fading "last seen" mark for as long as its trail lasts, so it can still be found and clicked **Built: `RadarTracks.Lost`, recomputed only when a look changes anything; a fading mark from just lost to three hours, clickable, with a pane of its own.** |
| RMV16 | **The fault read** | Done 6 Dec 2026 (above): no fault found in `RadarWorldView.cs`. If row 1795 still fails once RMV10 to RMV15 are in, the next step is a look inside the running game while it happens (ask the owner first) |

### The four questions (part B)

- **Lets the player** find on the world map anything the scope shows, by a click, and follow it.
- **Stops** nothing.
- **Changes** the scope from a picture to look at into a way to act: find an ally's aircraft, meet help on its way, watch a raid's path.
- **What outside notices**: nothing new outside the player's view; it shows what the radars already see.

### Cost (part B)

- Labels and marks are drawn only while the planet is shown and a home or vehicle has a radar picture, from the picture's contacts,
  which are worked out at most every 30 ticks (as today).
- The selected mark moves once a frame, only while a contact is selected.
- A click on the scope is one hit test per click.

## An order of slices [A]

1. GAT6, then GAT1 and GAT2 from [three frameworks to gather](frameworks-to-gather-2026-12-06.md).
2. **Part B** (RMV10 to RMV15): it answers the owner's disappointment first, and needs no new physics.
3. GAT9 and GAT5, then **part A**: RMV6 to RMV9 with the nose radar (RMV1) and the weather radar (RMV2), since those fittings already
   exist; then the early-warning dome (RMV3) and the ground mast (RMV4), which need new parts and pictures (art cost stated when
   offered); then the marine radar (RMV5) with the boats.

## The art slice 21 needs (6 Dec 2026)

Paid, in-world pictures (the owner's rule of 22 Nov 2026: what shows in the game world is paid), never stand-ins, two tries each, at the 25 Nov
2026 round's real price of about US$0.055 a 1024-pixel picture with references (its ceiling 0.149). Drawn as overlays on the vehicle, by the
rule that an upgrade is drawn on what it is fitted to; over another author's aircraft, as a mark over its art, never replacing it.

| Picture | Facings [A] | Notes |
| --- | --- | --- |
| **Early-warning dome** (RMV3), the overlay | one | Seen from above a rotodome is a disc on short struts, alike from every side; scaled per aircraft by its overlay's draw size. On the big transports (the C-17, C-27J and others of the kind) |
| **Early-warning dome**, the part as an item | one | It lies in stockpiles before it is fitted, so it is in the world |
| **Ground surveillance mast** (RMV4), lowered | two (along the truck, and across it for east and west) | Folded flat along the roof or bed, the radar head at its end |
| **Ground surveillance mast**, raised | two | The head seen from above at the top of the raised mast, its shadow beside it, as the generator set's jammer mast |
| **Ground surveillance mast**, the part as an item | one | |

**Cost: seven pictures, two tries each: about US$0.77, at most US$2.10 at the ceiling.** Button icons (raise and lower the mast, the dome's
scope) are not paid: they go to a local night run.

**Made on the owner's card of 6 Dec 2026, "Buy them, up to US$2.10"**: the request is `assets/phobos-framework/requests/carried-radar-paid.json`
(`gpt-image-2`, medium quality). The dome over an aircraft was the pilot: its first try, with no reference, was right in shape but
thin-lined and bare beside our art, so the rest took our line transformer as a style reference (one correction). **Five pictures, two tries
each, US$0.54** against US$2.10: **two fewer than the list**, since the mast's facing across the truck is its facing along it turned a
quarter, a free derivation. Each is offered on the Picks page **The raised mast's shadow came through the cutout as a solid pale slab**: when its pick is applied, a script
strips the slab and lays a see-through dark shadow under the head (free, by script, not another paid try), so the pick is by the head.
**Picked on 6 Dec 2026**: the dome's try 2, the mast lowered try 1, raised try 2 (the owner: "There seems to be unexpected whiteness in this?
Otherwise, it's fine": the slab, stripped as planned), and try 1 of both parts. Shipped with `scripts/art/ship_picks.py`; the raised head's
record says how its shadow was made.

## RMV3 and RMV4 as built (slice 21, 6 Dec 2026)

Framework 0.494.0 and Radio Framework 0.246.0; test row 1975. No setting is new: both are heard by other factions
under the existing "Other factions hear our carried radars". Every figure is [A], for the owner to revise; the file is
`Fittings_CarriedRadars.xml`.

| | Early-warning dome (RMV3) | Ground surveillance mast (RMV4) |
| --- | --- | --- |
| **Goes on** | The radar bay, so one radar to an aircraft; aircraft of 16 t empty and more: the C-17 (128 t) and the C-27J (17 t), not the Osprey (15 t) | A new **radar mast mount**, appended last to every land loadout (the land base, electric, the generator set, the trains), on vehicles of 3 t and more |
| **The radar** | S band, 3,100 MHz, 200 kW peak, 34 dBi, all round, 4 m above the airframe | X band, 9,500 MHz, 2 kW peak, 32 dBi, all round, on a 15 m mast above a 3 m mount |
| **Tells a moving echo from the ground's** | Yes: looking down costs it no clutter; a target standing still is lost [A] | Yes, the same |
| **When it works** | Switched on, as the others | Switched on **and the vehicle at rest**: the mast goes up at a halt and folds on the move, when it neither sees nor is heard (`CarriedRadarExtension.mastMetres`) |
| **What it sees** | Aircraft, by the same sum as the others | Aircraft, and **convoys and caravans on the move** over the world map (`seesGround`): a convoy of vehicles 10 m², people on foot 2 m², 2.5 m tall [A] |
| **Power and wear** | 120 A; 0.003 of its mount an hour | 25 A; 0.002 an hour |
| **The part** | 1,500 kg, made at the parts bench | 220 kg, the same |
| **Its picture** | Over the rear fuselage: 7 cells across on the C-17, 0.7 of that on the C-27J (`FittingPicturePlace.scale`, new) | Folded along the truck; the head alone, with a soft shadow, while up (`PhobosFittingPictureExtension.states`, new) |

- **What a world tile means for the mast** [our arithmetic]: tiles are 30 km apart (`radarMetresPerWorldTile`), and from 15 m a radar's
  horizon to a 2.5 m target is about 22 km, so on flat land it sees moving caravans on its own tile only. **Higher ground under the radar
  than under the target adds to its height** for the horizon [A], so a mast on a hill tile looks into the next valley; high ground between
  still hides. Placed at its tile's centre, a caravan on the same tile is taken at 0 km.
- **The scope's button** is now on land vehicles of ours too, and on a convoy on the world map (`CompPhobosCarriedRadar` became a
  `VehicleComp`); boats wait for RMV5.
- **A new contact kind**, `RadarContactKind.Ground`, appended last.
- **Seen in play**: `vehicles.fitting-picture` (the dome drawn), `vehicles.fitting-state-look` (the mast up), `radio.carried-radar-contact`
  (its `EarlyWarning` case), `radio.carried-radar-ground`.
- **Cost**: the mast's look is asked on the rare tick only on designs whose fittings have a state look (a few comp lookups); the ground
  look is a pass over the world's caravans only while its scope is open and it transmits.
- **Still owed**: a `perf.py` recording before and after. Its contacts on the world map and its picture sent home came with RMV7's second
  half (Radio Framework 0.257.0).

## RMV5 as built (slice 22, 8 Dec 2026)

Framework 0.538.0 and Radio Framework 0.326.0, on the owner's "Build it now" (the Decisions page, 8 Dec 2026, against the agent's lean to
wait for the boats' own test). A fault seen in play may be the boats' or the radar's: say which part of the row it was. Every figure is
[A], in `Fittings_CarriedRadars.xml`.

| | Marine radar (RMV5) |
| --- | --- |
| **Goes on** | A new **radar scanner mount** on every boat (`Loadouts_Default.xml`, the boat loadout, appended last, lastOrder 4), never a submarine |
| **The radar** | X band, 9,410 MHz, 10 kW peak, 30 dBi, all round, 6 m above the water |
| **Tells a moving echo from the sea's** | No: it sees boats still or moving, and anything low pays the sea's clutter [A] |
| **What it sees** | Aircraft, by the same sum as the others; **other vessels**: every convoy on the world map holding a boat, 50 m², 4 m tall [A] |
| **Power and wear** | 10 A; 0.002 of its mount an hour |
| **Made** | Fitted from materials (25 steel, 4 components, 1 advanced), no part item, like the weather radar |

- **The scope's button** is now on boats too (the comp is added to every vehicle of ours; it shows only with a radar fitted).
- **A new contact kind**, `RadarContactKind.Vessel`, appended last.
- **Simplifications [A]:** the coast is not shown, and nothing on the map itself; no world object of the game's is a ship, so vessels are boat
  convoys only (ours and other factions'). Wrecks (RD30) are not found.
- **Not drawn yet:** the scanner has no picture on the boat. Buying one is a decision for the owner (`config/decisions.json`).
- **Seen in play**: `radio.carried-radar-contact` (its `Marine` case), `radio.carried-radar-vessel`.
- **Cost**: the vessel look is a pass over the world's caravans only while its scope is open and it transmits.

## Links

- [Radar and air defence](radar-and-air-defence.md): RD4 (rain and clutter), RD8 (contacts on the world map; this record's part B
  replaces its "a world object per contact"), RD16 (the warning receiver), RD17 (being found, and switching off), RD29, RD30.
- [The over-the-horizon radar](radio-over-the-horizon.md): rough contacts.
- [A living region](living-region.md): the background flights a radar sees.
- [The depth of vehicle fittings](vehicle-fittings-depth.md): the radar kit is its first example.

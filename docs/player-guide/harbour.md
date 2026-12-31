# The harbour

**A waterfront for your boats: a board that reads the sea, mooring posts that hold a boat and can feed her power, water and fuel, and a dry
dock to take a boat out of the water.** Part of D'thorga Vehicles, with D'thorga Framework and Vehicle Framework. Everything here is on the
**Motor pool** tab. [Back to vehicles on the road](vehicles-on-the-road.md).

## Read this first (gotchas)

- **To moor a boat, stop her anywhere on a post's berth**, if the berth is long and wide enough for her. There is no order to give: the post and
  the harbour board then say she is moored.
- **Turn the post to face the water** while placing it: the berth is on the side it faces.
- **Power, water and fuel need the steel bollards** (Electricity), a line run to the post, and **her engine stopped**
  ([the mooring post](#the-mooring-post)).
- **The board needs water beside the map**: a sea or a lake on a neighbouring world tile. Elsewhere it says there is nothing to read.
- **Either/or upgrades**: the signal mast or the powered display on the board, and the cast-iron bollard or the steel bollards on the post. To swap
  one for the other, take the first off.
- **Safe to add to a save and to remove.** A boat keeps her port; removing the mods loses only that and her lettering. **Before removing
  D'thorga Vehicles with a dock flooded**, press the vehicle systems' removal button in D'thorga Framework's settings: it drains every dock
  first. **Before removing D'thorga Framework, land anyone on a [passage by sea](#passage-by-sea)**: they are lost otherwise.

## The harbour board

Its inspect pane shows **the sea now** (waves in metres, and the wind), **the worst ahead** within the hours the board reads, and how that
would suit **each of your boats on this map**.

| Look | Reads ahead | Needs | What else |
| --- | --- | --- | --- |
| Chalkboard, as built | 12 hours | Nothing | |
| Signal mast (upgrade) | 24 hours | Complex furniture | Warns the whole colony when a gale is due, naming the coasters you know of out on its waters |
| Powered display (upgrade) | 2 days | Microelectronics, and 60 W of power | Warns of a gale too. Without power it is dark and reads 12 hours |

- **Pictures of the upgrades**, the post's and the gate's too, are in [the catalogue](vehicle-upgrades.md#the-harbour-and-the-dry-dock).
- **The sea does not slow or harm your own boats yet.** Others' wait it out, turn back or are caught out in it.
- **The waves follow the wind of the last 12 hours**, so a storm builds, travels and passes. Land to windward shelters the water, and a lake
  never gets very rough.

## The mooring post

1. **Place it facing the water.** Its berth is drawn as a strip along the shore: **green** where a hull could lie, **red** where land, a
   bridge or a building is in the way. Selecting it later draws the same, and its inspect pane counts the red cells.
2. **Check the water she needs**, drawn beyond the berth for the post's longest hull: a **blue square** where she has room to turn, and a
   **white line** from there to the map's edge through water as wide as she is. If either is missing, the post's pane says so: a jetty or a
   bridge has shut her in.
3. **Stop a boat on the berth and she is moored**, if the berth holds her. The post's pane names her: moored, passing (still under way), or
   on the berth but too long or too wide, with her size and what the post holds.

| Look | Holds a hull up to | Needs | What else |
| --- | --- | --- | --- |
| Timber pile, as built | 5 cells long, 2 wide: a dinghy or a trawler | Nothing | |
| Cast-iron bollard (upgrade) | 11 by 4 | Smithing | **Quicker loading**: people carrying goods aboard the boat moored there walk a quarter faster |
| Steel bollards and services (upgrade) | 25 by 9: any hull, the largest workboat included | Electricity | **Power, water and fuel**: a line run to the post reaches the boat moored there. Quicker loading, as at the iron bollard |

**How the steel bollards feed her:**

1. **Run a line to the post**: a powered conduit, and plumbing or a fuel line where your mods have them.
2. **Moor her there and stop her engine.** Her own lines are laid to the post only while she is parked with it off, as on land.
3. The conduit charges her battery, and the grid pays for it as it would for a truck parked on land. Plumbing and fuel lines work the same
   way. When she sails, it is all taken up.

**Another side's boat** stopped on your berth counts as moored too, but only your own boats are fed.

## The dry dock

**A basin at the shore that the sea is let into and pumped out of**, so a boat can sail in, settle on the floor while the water is pumped
out, and be worked on out of the water. Any boat may use it.

**Research dry docks first**, on the **D'thorga: Submarines** tab (after Stonecutting, Machining and Electricity). **Building it, in four stages:**

1. **Dig the basin** (**dug dock basin**) where the ground can be dug: soil, sand, gravel. No materials; many people can dig at once, a cell each.
2. **Lay the dock floor** over the basin, and only there (1 [cement](cement.md) a cell).
   **On rock, laid floors and heavy bridges, which cannot be dug, lay set-in dock floor instead of both** (3 steel and 2 cement a cell).
3. **Set the dry dock gate** on the floor at the seaward end, facing the water. Every cell just beyond it must be water, or it
   cannot be placed. The dock is the gate's width, **11 cells**, and runs **49 cells** back from its seaward edge, its own two rows included.
4. **Fit the dock pumps** to the gate, from its Upgrades window.

**One dock may be part dug and part set in**, so drag set-in floor over whatever the shovels cannot take. Good to know before you do:

- **On land it needs ground that carries heavy buildings.**
- **It takes the place of a floor already laid**, and that floor is not given back.
- **A mod's concrete bridge laid as a floor is used up too.** Take the dock floor up again and you find what lay under the bridge.

**In shallow water, lay sunk dock floor** (3 steel and 4 cement a cell): forms are set on the sea bed, sealed and pumped dry. **Deep water still cannot
be built in.**

- **It goes over a plain bridge too.** The bridge is taken up as the floor is finished, and its wood lies there.
- **Lay it one cell wider than the basin, at both sides and the head**: walls stand on it, where they could not stand in the shallows.

**Its gate takes five gate sections and its pumps two pump sets.** Make them at the vehicle parts bench, or buy them from a parts trader or a town
with a shipyard (D'thorga Industry).

- **Walls**: wall both sides of the basin and across its head with any wall, rock or anything built solid; a door counts as watertight.
- **Placing or selecting the gate draws the dock**: the basin in **blue**, its walls **green** where they hold and **red** where one is
  missing, and, as at a mooring post, a **blue square** where a hull of 45 by 9 could turn and a **white line** out to the map's edge.
- **Roof it as any room** if you like: an 11-cell basin needs no pillar, a roof hides what is in it, and lights keep night work at full pace.

**Flooding and draining**, by the gate's buttons:

- **Open the gate**: the sea comes in from the gate inward, about **180 cells an hour**, so a full dock in about 3 hours. Once full, a boat
  can sail in or out; people cannot wade it.
- **Close the gate and drain**: the pumps empty it from the head toward the gate, about **45 cells an hour**, so about 12 hours, drawing
  **2,000 W** while they work. A boat left in the dock settles on the floor, and **cannot move until it is flooded again**.
- **Stop the pumps**: the water stays as it is.
- **You can see which way it goes**: amber beacons at the gate, white water and a front of foam as it fills, two whirls inside the gate as it empties. If the
  water lies still, the pumps are held: select the gate to read why. The bare floor stays dark until it dries, fastest in warm wind and never in rain.
- **A boat on the floor lifts as the water passes her**, with foam along her sides, and settles again once the dock is full.
- **What you hear**, each with its sign: a horn as the gate opens (the amber beacons), the rush of the sea (the white water), the pumps (the whirls), and
  a gurgle as the last of it goes (the rings by the gate). **D'thorga sounds volume**, in the Framework's settings, turns them down or off.

**It will not flood**, and the button says why, while any of these is so:

- The gate is badly damaged (below half its strength).
- The pumps are missing or have no power.
- A cell of the basin has no dock floor, or a wall is missing.
- There is no water beyond the gate.
- **Anyone is on the dock floor**, or **anything that would sink is there** (goods, furniture, a land vehicle). The button says who or what.

A boat on the floor floats, and pipes and cables laid in the floor stay under the water. **A flood already under way stops** if any of these
comes true, with a message, and goes on once it is put right. Draining needs only a sound gate and powered pumps.

**If the gate is taken down or destroyed, the water runs out of the dock at once.**

**Ships are built in it too**: the gate has a **Lay down** button for each ship your mods let you build in stages, such as
[the strategic submarine](strategic-submarine.md). The button is grey, and says why, where the dock is too small or the research is not done. One
ship is built at a time. She grows ring by ring as the work is done, with sparks and a quiet crackle where people weld, and a heavy knock as each
ring is set. A [gantry crane](gantry-crane.md) can span the dock.

### Launch day

**The first time a ship you built floats, make a day of it.** While she sits finished on the dry floor the gate has a second button, **Launch her with
a gathering**. It opens the gate and calls everybody to the dockside to watch, for about three hours.

- **Whoever is there as she floats is happier: +5 for 5 days.** Whoever worked on building her: **+10 for 10 days**.
- **Friendly visitors on the map come too.** Each of their factions with somebody there thinks **3** better of you.
- **Once for each ship.** **Open the gate** alone floats her with no gathering, and then the chance is gone.
- **It needs two colonists** who are awake, well and not drafted, no danger about, and fair weather or a roof where they stand.
- **Danger calls it off**, and so does stopping the pumps for long. Nobody gains anything unless she floats.

**The gate's hydraulics** work its sluices and rams. While the pumps work, the oil warms (it runs hot only in
weather over about 37 °C), dirties its filter and ages its hoses.

- **Hot oil, a clogged filter or low oil slow the pumps**; too hot, blocked or nearly empty, they hold, with a message, until the oil cools
  or a builder sees to it.
- **Builders see to it by themselves when it is due**: **change the filter** (a component), **replace the hoses** (steel and chemfuel; it
  refills the oil too) or **top up the oil** (chemfuel).
- **Replace a weeping hose early**: a hose that wears out bursts and loses oil.
- The gate's Machine tab shows each reading.

Every figure here (the work, the costs, the power and the rates) is a first choice of ours, to be tuned.

## Leaving a boat on a far shore

- **Leave her safely**, a button on a convoy of boats stopped on water or a coast, leaves them there as a place on the world map, cargo and all,
  **until their crew comes back**, however long that takes. Vehicle Framework's own Stash button still works, and **its places still
  vanish after 15 to 30 days**.
- **Leave her with (town)** shows beside a friendly or neutral town on a coast. For **30 silver a boat and the fuel to fill her**, the town's hands
  fill her tanks and mend her within a day, and she stays until you return.
- **Only boats go this way**: a convoy with a land vehicle in it says so. Collect her with Vehicle Framework's own command when the crew comes back.

## Her name and port

- **Name her** with the rename button on her pane. Every boat can be named, even ones whose maker switched naming off (Vehicle Framework's own
  settings still decide, if you change them there).
- **Her port of registry** is the first of your colonies she comes to, shown on her pane. A camp is never a port. To move it, take her to
  another colony with a harbour board and press **Register a boat here** on the board.
- **Once named, her name and port are lettered on her stern.** A Trawler carries it seen from above and from the side; a Dinghy on her side
  only. A boat with no name carries none.
- The harbour board and the mooring post call her by name and port: "Audeamus, out of Amber Eyrie".

## Passage by sea

**No boat needed.**

1. Take a caravan to a friendly town on the coast and press **Book passage**. **Skippers take no vehicles**: a caravan with any cannot book.
2. Pick where to go: another friendly coastal town, or a coastal colony of yours, joined by water.
3. **Pay the fare** in silver from the caravan. It depends on how many people and animals there are, the weight of goods and the distance,
   with meals aboard.
4. **The voyage shows on the world map.** Once landed, your people are a caravan again with everything they took.

- Nothing aboard is eaten while at sea.
- **The skipper waits out any sea above 2.5 m**, so a stormy voyage takes longer.
- **Removing D'thorga Framework while a voyage is under way loses the people aboard.** Land them first.

## Sea forecasts for the ports

**A coaster's skipper sees the weather only 12 hours ahead by herself.** Out at sea in waves above what her boat was made for, she is
**caught out**, and her port loses about a quarter of her cargo.

- **A coast station** ([the medium waves](radio-hf.md#the-coast-station-and-the-medium-waves)) **sends your harbour board's forecast** to the
  ports it reaches, every 4 hours. A coaster in port that hears it reads the sea as far ahead as your board: **2 days with the powered
  display, 24 hours with the signal mast**. **A chalkboard sends nothing**: it sees no further than she does.
- **At first a port hears only a gale warning**, when one of its ships in port would sail into a gale she cannot see. If the warning keeps
  her in port, the port thanks you, thinks better of you, and once a year **writes to ask for the forecast for a fee a year**.
- **A port that takes it pays each year**, and keeps taking it only while the forecast spares its ships something. The Ledger's economy
  page lists what each one pays and what it was spared.
- **A ship held in port loses her town a little trade for each day she waits**: about 2 silver in every 100 of her cargo a day, never more
  than half her cargo. That is usually far less than a trip turned back or a cargo caught out; a long wait with a rich cargo can cost more.
- **A weather radar on the coast station warns ships already at sea** (its Upgrades button, after radar research). Once an hour it looks at
  every coaster at sea within about 12 tiles of home. When rough weather lies on her way within its reach in the next 12 hours, the station
  warns her: **before halfway she turns back for her port, past it she runs on**. The radio log and her logbook say so, once a voyage.
  Turned back by a warning, she costs her town only her days getting back, at the same rate as a wait in port. It helps most the ports
  that do not take your forecast.

## Ships that call

- Now and then a **friendly town on the coast nearby sends a boat to trade**: a real boat of theirs, with her crew and fuel aboard. She
  sails in from the map's edge to a free mooring post and moors, and her skipper waits on the jetty.
- **Talk to him as to any trader**: his goods are **heavy ones**, steel, timber, stone blocks, chemfuel and parts, as much as her hold
  carries. What you buy is put down beside him. After about a day he steps back aboard and she sails out the way she came.
- **Boats call only where they can get in**: a free mooring post whose berth is long and wide enough for her, with clear water to the map's
  edge, and a sea she was made for. **Otherwise she turns back.** A message says why, and so does the ledger.
- **With coasters at sea** (Signals and Society), **a coaster already within about 6 tiles is the one who calls**: she comes from her own home port,
  keeps her name, and leaves the world map while she is at your jetty. Once she sails, she goes on along her lane; **if she never leaves
  (taken, sunk or kept), she is gone from the sea too.**

## The harbourmaster's ledger

- **Harbourmaster's ledger** on any harbour board opens the book of your harbours' days. The same book is the **Harbour** page of the Ledger
  on the bottom bar, once it has its first entry.
- It writes down, with the date, the place and the sea that day: each boat of yours that **came in and moored** or **left her berth**, boats
  **left on a far shore**, cargo by sea **taken aboard** and **delivered**, a **gale** a board warned of, a boat **lost**, and the boats that
  **called**, **sailed for home** or **turned back**.
- Moving about the harbour unmoored writes nothing.

<!-- guide covers: PhobosVehicles_DryDockGate, PhobosVehicles_DockPumpSet, PhobosVehicles_DockGateSection, PhobosVehicles_DockBasin, PhobosVehicles_DockFloor, PhobosVehicles_DockFloorSetIn, PhobosVehicles_DockFloorSunk, PhobosResearch_DryDocks at the-dry-dock -->
<!-- guide covers: PhobosVehicles_MooringPost at the-mooring-post -->
<!-- guide covers: PhobosVehicles_HarbourBoard at the-harbour-board -->

# The harbour

**A waterfront for your boats: a board that reads the sea, mooring posts that hold a boat and can feed her power, water and fuel, and a dry
dock to take a boat out of the water.** Part of D'thorga Vehicles, with D'thorga Framework and Vehicle Framework. Everything here is on the
**Motor pool** tab. [Back to vehicles on the road](vehicles-on-the-road.md).

## Read this first (gotchas)

- **To moor a boat, stop her anywhere on a post's berth**, if the berth is long and wide enough for her. There is no order to give: the post and
  the harbour board then say she is moored.
- **Power, water and fuel need the steel bollards** (Electricity), and a line run to the post: a powered conduit, and plumbing or a fuel line
  where your mods have them. Then **stop her engine**: her lines are laid only while she is parked with it off, as on land.
- **The sea does not slow or harm boats yet**: that comes later.
- **The board needs water beside the map**: a sea or a lake on a neighbouring world tile. Elsewhere it says there is nothing to read.
- **Turn the post to face the water** while placing it: the berth and the fender are on the side it faces.
- **Either/or upgrades**: the signal mast or the powered display on the board, and the cast-iron bollard or the steel bollards on the post. To swap
  one for the other, take the first off.
- **Her stern is lettered only once she has a name**: give her one with the rename button on her pane. Her port is the first of your
  colonies she comes to; **Register a boat here** on a harbour board moves it.
- **Boats call only where they can get in**: a free mooring post whose berth is long and wide enough for her, with clear water to the map's edge, and
  a sea she was made for. Otherwise she turns back, and a message says why.
- **A dry dock is built in four stages**: dig the basin, lay the dock floor, set the gate at the seaward end, fit the pumps. **It will not
  flood while anyone, or anything that would sink, is on its floor**: the gate's button says who or what.
- **Safe to add to a save and to remove**: the board and the posts save nothing of their own beyond their upgrades, and mooring is read from
  where the boats stand. A boat keeps her port; removing the mods loses only that and her lettering. **Before removing D'thorga Vehicles with a
  dock flooded**, press the vehicle systems' removal button in D'thorga Framework's settings: it drains every dock first.

## The harbour board

**What it shows**, in its inspect pane:

- **The sea now**: how rough (calm as glass to phenomenal), the height of the waves in metres, and the wind's force and where it blows from.
- **The worst ahead**: the roughest hour within the hours the board reads, and how soon it comes.
- **Each of your boats on this map**: whether she is moored, the waves she was made for, and how the worst ahead would suit her.

| Look | Reads ahead | Needs | What else |
| --- | --- | --- | --- |
| Chalkboard, as built | 12 hours | Nothing | |
| Signal mast (upgrade) | 24 hours | Complex furniture | Warns the whole colony when a gale is due, naming the coasters you know of out on its waters |
| Powered display (upgrade) | 2 days | Microelectronics, and 60 W of power | Warns of a gale too. Without power it is dark and reads 12 hours |

**The sea is the same for everyone who asks**: the wind comes from the world itself, and the waves follow the wind of the last 12 hours, so a storm
builds, travels and passes. Land to windward shelters the water, and a lake never gets very rough.

## The mooring post

- **Placing it** draws its berth on the water it faces: a strip along the shore, **green** where a hull could lie and **red** where land, a
  bridge or a building is in the way. Selecting it later draws the same, and its inspect pane counts the red cells.
- **A boat stopped on the berth is moored**, if the berth holds her. The post's pane names her: moored, passing (still under way), or on the
  berth but too long or too wide, with her size and what the post holds.
- **The water she needs**, drawn beyond the berth for the post's longest hull: a **blue square** where she has room to turn, and a **white
  line** from there to the map's edge through water as wide as she is. If either is missing, the post's pane says so: a jetty or a bridge has
  penned her in.
- **A fender** hangs on the water side: rope, tyres or rubber, to match the post.

| Look | Holds a hull up to | Needs | What else |
| --- | --- | --- | --- |
| Timber pile, as built | 5 cells long, 2 wide: a dinghy or a trawler | Nothing | |
| Cast-iron bollard (upgrade) | 11 by 4 | Smithing | **Quicker loading**: people carrying goods aboard the boat moored there walk a quarter faster |
| Steel bollards and services (upgrade) | 25 by 9: any hull, the largest workboat included | Electricity | **Power, water and fuel**: a line run to the post reaches the boat moored there. Quicker loading, as at the iron bollard |

**How the steel bollards feed her:** while she is moored there with her engine off, her own lines are laid beneath her on the water and across the
berth to the post. A powered conduit that reaches the post charges her battery, and the grid pays for it as it would for a truck parked on land.
Plumbing and fuel lines work the same way, where your mods give them. When she sails, it is all taken up.

**Another side's boat** stopped on your berth counts as moored too, but only your own boats are fed.

## The dry dock

**A basin at the shore that the sea is let into and pumped out of**, so a boat can sail in, settle on the floor while the water is pumped
out, and be worked on out of the water. Any boat may use it.

**Building it, in four stages:**

1. **Dig the basin** (**dug dock basin**) where the ground can be dug: soil, sand, gravel. No materials; many people can dig at once, a cell each.
2. **Lay the dock floor** over the basin, and only there (Stonecutting; a little steel a cell).
3. **Set the dry dock gate** on the floor at the seaward end, facing the water (Machining). Every cell just beyond it must be water, or it
   cannot be placed. The dock is the gate's width, **11 cells**, and runs **49 cells** back from its seaward edge, its own two rows included.
4. **Fit the dock pumps** to the gate, from its Upgrades window (Electricity). They sit inside the gate's steel box.

**Walls:** wall both sides of the basin and across its head with any wall, rock or anything built solid; a door counts as watertight.
**Placing or selecting the gate draws the dock**: the basin in **blue**, its walls **green** where they hold and **red** where one is missing,
and, as at a mooring post, a **blue square** where a hull of 45 by 9 could turn and a **white line** out to the map's edge. **Roof it as any
room** if you like: an 11-cell basin needs no pillar, a roof hides what is in it, and lights keep night work at full pace.

**Flooding and draining**, by the gate's buttons:

- **Open the gate**: the sea comes in from the gate inward, about **180 cells an hour**, so a full dock in about 3 hours. Once full, a boat
  can sail in or out; people cannot wade it.
- **Close the gate and drain**: the pumps empty it from the head toward the gate, about **45 cells an hour**, so about 12 hours, drawing
  **2,000 W** while they work. A boat left in the dock settles on the floor, and cannot move until it is flooded again.
- **Stop the pumps**: the water stays as it is.

**It will not flood**, and the button says why, while: the gate is badly damaged (below half its strength); the pumps are missing or have no
power; a cell of the basin has no dock floor; a wall is missing; there is no water beyond the gate; **anyone is on the dock floor**; or
**anything that would sink is there** (goods, furniture, a land vehicle). A boat on the floor floats, and pipes and cables laid in the floor
stay under the water. **A flood already under way stops** if any of these comes true, with a message, and goes on once it is put right.
Draining needs only a sound gate and powered pumps. **If the gate is taken down or destroyed, the water runs out of the dock at once.**

**The gate's hydraulics** work its sluices and rams, as a working vehicle's do. While the pumps work, the oil warms (it runs hot only in
weather over about 37 °C), dirties its filter and ages its hoses. **Hot oil, a clogged filter or low oil slow the pumps**; too hot, blocked or
nearly empty, they hold, with a message, until the oil cools or a builder sees to it. Builders do it by themselves when it is due: **change
the filter** (a component), **replace the hoses** (steel and chemfuel; it refills the oil too) or **top up the oil** (chemfuel). The gate's
Machine tab shows each reading. A hose that wears out bursts and loses oil, so a weeping hose is worth replacing early.

Every figure here (the work, the costs, the power and the rates) is a first choice of ours, to be tuned.

## Leaving a boat on a far shore

- **Leave her safely**, a button on a convoy of boats stopped on water or a coast, leaves them there as a place on the world map, cargo and all,
  **until their crew comes back**, however long that takes. Vehicle Framework's own Stash button still works as before, and its places still
  vanish after 15 to 30 days.
- **Leave her with (town)** shows beside a friendly or neutral town on a coast. For **30 silver a boat and the fuel to fill her**, the town's hands
  fill her tanks and mend her within a day, and she stays until you return.
- Only boats go this way: a convoy with a land vehicle in it says so. Collect her with Vehicle Framework's own command when the crew comes back.

## Her name and port

- **Name her** with the rename button on her pane. Every boat can be named, even ones whose maker switched naming off (Vehicle Framework's own
  settings still decide, if you change them there).
- **Her port of registry** is the first of your colonies she comes to, shown on her pane. A camp is never a port. To move her registry, take
  her to another colony with a harbour board and press **Register a boat here** on the board.
- **Once named, her name and port are lettered on her stern**, over her picture: across her transom seen from above, low on her side seen
  from the side. A Trawler carries it both ways; a Dinghy on her side only, as her outboard fills her stern. A boat with no name carries none.
- The harbour board and the mooring post call her by name and port: "Audeamus, out of Amber Eyrie".

## Passage by sea

- **No boat needed.** Take a caravan to a friendly town on the coast and press **Book passage**. Pick where to go: another friendly coastal town,
  or a coastal colony of yours, joined by water.
- **The fare** depends on how many people and animals there are, the weight of goods and the distance, with meals aboard. It is paid in silver
  from the caravan.
- **The voyage shows on the world map**, as the boat the skipper sails. Nothing aboard is eaten while at sea. **The skipper waits out any sea above 2.5 m**, so a stormy voyage
  takes longer.
- Once landed, your people are a caravan again with everything they took.
- **Skippers take no vehicles**: a caravan with any cannot book.
- **Removing D'thorga Framework while a voyage is under way loses the people aboard.** Land them first.

## Sea forecasts for the ports

**A coaster's skipper sees the weather only 12 hours ahead by herself.** Out at sea in waves above what her boat was made for, she is
**caught out**, and her port loses about a quarter of her cargo.

- **A coast station** ([the medium waves](radio-hf.md#the-coast-station-and-the-medium-waves)) **sends your harbour board's forecast** to the
  ports it reaches, every 4 hours. A coaster in port that hears it reads the sea as far ahead as your board: **2 days with the powered
  display, 24 hours with the signal mast**. A chalkboard sees no further than she does, so nothing is sent.
- **At first a port hears only a gale warning**, when one of its ships in port would sail into a gale she cannot see. If the warning keeps
  her in port, the port thanks you, thinks better of you, and once a year **writes to ask for the forecast for a fee a year**.
- **A port that takes it pays each year**, and keeps taking it only while the forecast spares its ships something. The Ledger's economy
  page lists what each one pays and what it was spared.
- A ship held in port loses her town a little trade for each day she waits (about 2 silver in every 100 of her cargo a day, never more than half
  her cargo), usually far less than a trip turned back or a cargo caught out. A long wait with a rich cargo can cost more.
- **A weather radar on the coast station warns ships already at sea** (its Upgrades button, after radar research): a white radome on a short
  tower beside the station. Once an hour it looks at every coaster at sea within about 12 tiles of home. When rough weather lies on her way
  within its reach in the next 12 hours, the station warns her: **before halfway she turns back for her port, past it she runs on**. The
  radio log and her logbook say so, once a voyage. Turned back by a warning, she costs her town only her days getting back, at the same
  rate as a wait in port, not the whole trip. It helps most the ports that do not take your forecast.

## Ships that call

- Now and then a **friendly town on the coast nearby sends a boat to trade**. She sails in from the map's edge to a free mooring post, ties up,
  and her skipper waits on the jetty. Talk to him as to any trader: his goods are **heavy ones**, steel, timber, stone blocks, chemfuel and
  parts, as much as her hold carries. What you buy is put down beside him.
- After about a day he steps back aboard and she sails out the way she came.
- **No berth that holds her, no clear water in, or too rough a sea: she turns back.** A message says why, and so does the ledger.
- She is a real boat of theirs, with her crew and fuel aboard, not a picture of one.
- **With coasters at sea** (Signals and Society), **a coaster already within about 6 tiles is the one who calls**: she comes from her own home port,
  keeps her name, and leaves the world map while she is at your jetty. Once she sails, she goes on along her lane; if she never leaves (taken,
  sunk or kept), she is gone from the sea too. With none near, a boat comes from a friendly town as before.

## The harbourmaster's ledger

- **Harbourmaster's ledger** on any harbour board opens the book of your harbours' days. The same book is the **Harbour** page of the Ledger
  on the bottom bar, once it has its first entry.
- It writes down what really happened, with the date, the place and the sea that day: each boat of yours that **came in and moored** or **left
  her berth**, boats **left on a far shore**, cargo by sea **taken aboard** and **delivered**, a **gale** a board warned of, a boat **lost**, and the boats that
  **called**, **sailed for home** or **turned back**.
- One line when she comes in and one when she leaves: moving about the harbour unmoored writes nothing.

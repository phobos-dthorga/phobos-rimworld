# Power lines across the world map

**D'thorga Framework** lets you send a home's power across the country: to another home of yours, to a far radar site, and to towns that pay
for it. [Back to the guide](README.md).

## Read this first (gotchas)

- **A line carries little power very far, and much power not far at all.** The window that plans it says what would arrive. Look before you lay.
- **Towns come to rely on you.** Cut one off without a word and they are angry. **Give notice first**: 5 days, and nobody minds.
- **Ask a neutral town before you build within 3 tiles of it.** Built without a word, it costs 8 goodwill, once.
- **The steel goes with the caravan.** About 50 for each tile, so 500 for 10 tiles: 250 kg.
- **A new line does not switch anything on by itself.** The far end wants a transformer too, set to **Takes power in**, if it is a home of yours. Towns and far sites need nothing.
- **Nothing in this chapter is tested in game yet.**

## Your first line

1. **Research Batteries**, and build a **line transformer** (Architect, **D'thorga**; 150 steel, 3 components, Construction 5) on your power grid. It starts as **Sends power out**, up to 3,500 W.
2. Select it and press **Plan a power line**. The world map opens. Move the mouse: the route is drawn to it, with its tiles and what it takes. Click where the line should end.
3. **Read the window.** It says how long the line is, how many days the work takes, what would arrive with each wire, and which towns it passes. Choose a wire, or **Go on from there to another place** to steer it round something.
4. **Send a caravan with the steel and somebody who can build**, on foot or in vehicles. Select it on the world map and press **Lay the planned line**. It walks to the line and lays it by itself, tile after tile.
5. **At the far end**: in a home of yours build another transformer and set it to **Takes power in**. A far radar site takes what it needs by itself. For a town, see below.

**The caravan rests at night as always, and needs food for the trip.** Send it anywhere else and it leaves the line as it is; press the button again to go on. If it runs out of steel it waits there and says so.

| | |
| --- | --- |
| **Work for a tile** | 18 hours of one builder of middling skill: three of them do it in half a working day. Hills and mountains take longer |
| **Where it cannot go** | Open water, and mountains nobody can cross |
| **Forks** | A line may start from, join or cross another. Where wire is already there, nothing is paid twice |

## Which wire

| | Steel wire | Aluminium wire |
| --- | --- | --- |
| **For each tile** | 50 steel | 100 steel (the game has no aluminium) |
| **For every fifth tile** | 1 component | 1 component |
| **Loses** | More | A quarter as much |

**What arrives**, with a tile counted as 30 km:

| Sent | Steel, 10 tiles | Steel, 50 tiles | Aluminium, 10 tiles | Aluminium, 50 tiles |
| --- | --- | --- | --- | --- |
| **1,000 W** | 980 W | 910 W | 995 W | 975 W |
| **5,000 W** | 4,540 W | 3,310 W | 4,880 W | 4,430 W |
| **20,000 W** | 14,190 W | 6,570 W | 18,140 W | 13,230 W |

- **Twice the power loses about four times as much.** Twice the distance loses twice as much.
- **No place is brought more than the wire can give it without losing more than half.** Over 10 tiles of steel that is 24,000 W, over 50 tiles about 4,900 W.
- **If there is not enough for all**: towns that pay come first, then far places, then your own homes that take power. Among those of a kind, the nearer is served first.

## The transformer's three buttons

| Button | What it does |
| --- | --- |
| **Sends power out / Takes power in / Off** | What this end does |
| **Up to ...** | The most it sends or takes, from 500 to 25,000 W. Sending, it draws only what the far ends use and what is lost on the way |
| **Always sends / Home first below ...** | With home first, it stops while your batteries hold less than 25%, 50% or 75%, and starts again a tenth above that. A town in the dark does not care why |

**If your home cannot spare what the line would draw**, the transformer goes off and comes on again by itself once it can, as any machine does.

## Selling power to a town

**Who buys**: towns of people with industry who are not your enemies. The **Power lines** window lists the nearer ones, with how far they are, what they would take and what they would pay.

1. **Agree.** Press **Offer power** at a caravan there, or in the window. You need a caravan at the town, a powered comms console at home, or a radio that reaches them. Choose all they want, half or a quarter.
2. **Lay the line** to the town, if it is not there yet. They wait for it for a year (60 days).
3. **They pay from the day it arrives**, for what arrives: **8 silver a day for each 1,000 W**, and a quarter more from an ally. A town wants 1,000 to 20,000 W, by its size.
4. **The silver adds up with them.** Every 15 days they send it by pod if it has come to 100 or more, with 2 goodwill. A caravan at the town can take it at any time.

| What happens | What they do |
| --- | --- |
| Less than half of what you agreed arrives | They count as **in the dark**, and you are told |
| Dark for **12 hours**, with no word from you | Goodwill falls by 6, and 1 more for each 10 days they have had your power, 20 at the most |
| Dark because **a wire is down** | They can see it, and wait **72 hours** instead |
| Dark for 8 days | They end it, and keep what they owe |
| **You give notice** and keep it up for 5 days | It ends well, and they pay what they owe |

## Lines that come down

**Power lines wear, and storms bring them down** is on the General page of **D'thorga Framework**'s settings, under **Power lines**, and starts **on**. Off, no line falls by itself.

- **A new line falls seldom**: one of 20 tiles about once in two years, where it rains a metre a year. Age, more rain and forest make it sooner.
- **Nothing goes through a fallen piece.** A letter and an alert say where it is. Send a caravan with **10 steel** for each piece and press **Mend fallen lines**.
- **Go over a line before it falls**: a caravan standing on it has **Go over this line**. It costs nothing but time, and the line counts as new again.
- **Take it down** in the window, then send a caravan: 60% of the metal comes back.

## The window

Press **Power lines** at a transformer, at a home on the world map or at a caravan. It has your transformers, the towns to ask, every line with what goes in and what is lost on the way, the towns that take your power and those that would. **Show** moves the world map there.

On the world map a line that stands is drawn with its poles, a planned one broken and blue, a fallen one red, and one to be taken down orange.

## Other mods

- **D'thorga Radio Framework**: the [over-the-horizon radar's sites](radio.md#seeing-over-the-horizon-from-02000) run on a line. Each takes what its own generators leave it short of.
- **Vehicle Framework**: a convoy lays a line as a caravan on foot does, and its crews do the work.

## Tested in game

The owner has not yet passed anything in this chapter ([the test list](../development/in-game-test-pass.md)).

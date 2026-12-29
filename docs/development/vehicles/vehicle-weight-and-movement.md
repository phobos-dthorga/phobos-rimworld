# Weight on the move, and what Vehicle Physics does (18 Dec 2026)

**Status (30 Dec 2026):** design only. **Designed:** a loaded truck pulls away, brakes and corners by its weight and grip, using
Vehicle Framework's own acceleration figure (W1 to W4). **Not built:** all of it. **Decided:** no tie to the mod Vehicle Physics.
**Waits on:** the owner's go.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure; **[C]** general knowledge; **[code]** read in
our code, or in another mod's decompiled code kept in `.local/` and described in our own words; **[inferred]** worked out from code and not
seen in play; **[players]** said by commenters on its page.

## Read this first

- **No dependency, soft or hard** [O]. Nothing of ours names the mod.
- **Vehicle Framework already has momentum** [code, its 18 Nov 2026 build]. A vehicle gathers speed, coasts and brakes by one stat, `AccelerationRate`, with
  a tyre screech on a hard stop. **So we do not build acceleration. We make that stat tell the truth**: today a laden truck pulls away like
  an empty one.
- **The route and the cells stay Vehicle Framework's.** No smooth steering, no route finder of ours.
- **No air resistance**, by the owner's rule of 13 Nov 2026. Everything here is weight, grip, brakes and ground.

## The owner's choices

By question card, 18 Dec 2026.

| Question | Options | Answer [O] |
| --- | --- | --- |
| **Vehicle Physics** | Soft tie-in · Hard dependency · Watch only for now · Our own movement instead | **Our own movement instead** |
| **How far** | Weight felt on the game's grid · Free steering, like theirs · Grid now, free steering studied | **Weight felt on the game's grid** |

## What Vehicle Physics is

[Vehicle Physics](https://steamcommunity.com/sharedfiles/filedetails/?id=3857279032) by CH4AcKO3, version 1.0.5, RimWorld 1.7, needs Harmony and Vehicle Framework. Updated
17 Dec 2026 with about 3,000 subscribers; its author answers players the same day. It is **switched off** in the owner's list.

**What it does well** [code]: a vehicle the player has drafted and ordered to a spot drives with real weight, turns smoothly to any angle, slides on ice and mud, leaves ruts,
flattens trees, rams walls and people, and rocks when its gun fires. Players love it.

### Why not depend on it

| Finding | How we know | What it would mean for us |
| --- | --- | --- |
| It drives only a drafted vehicle on a plain move order; any other job goes back to Vehicle Framework | [code] | Autodrive, hauling, field runs and raiders would move one way, drafted vehicles another |
| It skips Vehicle Framework's movement step while it drives | [code] | **Our drivetrain speed cap does nothing then**: an overloaded or dying engine still makes full speed |
| It replaces the fuel rate with its own sum, and can answer "yes, burn" after our battery drive said no | [code] | Fuel burnt while driving on battery |
| It draws a still vehicle where it last stood until it turns or is "teleported" | [code]; the effect on us [inferred] | A trailer we tow could be drawn left behind |
| Its vehicles collide, with no exception for a towed pair | [code]; the effect [inferred] | A truck could strike its own trailer |
| It turns only the body and turrets smoothly | [code]; the effect [inferred] | Our upgrade overlays and swinging arms would point one of eight ways on a body pointing another |
| Cramped places and route finding are its weak spots; its author agrees route finding is hard | [players] | The thing to avoid copying |
| It is days old | its page | Everything above may change |

**A player may still run both.** We do not break it on purpose, and one small fix of ours would help them: telling other mods that
a towed trailer has moved. **The owner's answer (18 Dec 2026): "Yes, the next time someone works on towing"**; the other option offered was "Only if a player reports it". **Built in
Framework 0.904.0** (`VehicleShift.Place`; [the low loader](vehicle-low-loader.md), LL19). What was asked: whoever next works on towing adds Vehicle Framework's own "this vehicle was moved" message where we set a towed vehicle's place (`Hitch/CompPhobosHitch.cs` and
`Hitch/TowTravel.cs`), and checks towing again afterwards, because the same message also stops the vehicle's own driving.
If someone reports a clash, the table above is where to look first. An author's XML hook exists for the figures of a vehicle (tracked or wheeled, braking,
turning) [code], should the owner ever change the choice.

## What we already have [code]

| Piece | Where |
| --- | --- |
| Engine power, gears, load and a speed cap where power or grip runs out | `DrivetrainModel`, `SpeedCapPatch` |
| Grip by rain, snow and ice, and by worn tread | `WeatherGripRule`, `TreadRules` |
| Wheel spin and bogging in soft ground | the drivetrain |
| Brakes that heat, wear and get wet; a vehicle with none rolls on by speed and weight, striking what it meets | `BrakeWearRule`, `OverrunRule`, `BrakeOverrun` |
| Our stat part on **every** Vehicle Framework stat | `VehicleStatPart_PhobosSystems` |

## The design [A]

### W1. Pulling away and stopping by weight

The stat part already reaches `AccelerationRate`, so **no new patch is needed**. It multiplies the author's figure by:

| Factor | From | Example |
| --- | --- | --- |
| **Load** | empty weight ÷ weight now, towed weight included | A full Talus gathers speed at about half its empty rate |
| **Power** | the engine's power now ÷ rated | A worn engine is slow off the mark |
| **Grip** | the existing grip figure | On ice, long starts and long stops |

- **Never below a fifth nor above 1** of the author's figure [A], so no vehicle is left stranded by a multiplication.
- **One stat serves both ends** in Vehicle Framework: the same figure sets how fast it starts and how soon it must brake [code]. So a heavy truck also begins braking
  earlier, which is right. Worn brakes cannot lengthen a stop without slowing the start, **so brakes stay out of this factor** and keep the effects they have.
- **The first thing to check at build**: the stat is kept and refreshed on events. Load changes must refresh it, and it must not be worked out every tick.
- **Vanilla Vehicles Expanded** has its own start-and-stop controller reading the same stat [code], so it follows along.

### W2. Slower round corners

A heavy or fast vehicle eases off for a sharp turn. The speed cap gains one factor, read only when the path's next cell changes direction: none for a
gentle bend, down to 60 % for a right angle at full load [A]. Trailers count. **Check** that Vehicle Framework's own braking sum, which looks at path cost ahead, does not
double it.

### W3. Ruts and tracks

Heavy vehicles mark soft ground. Uses the game's own filth [A]: tyre ruts and track marks on soil, mud and snow, by weight on the axles, gone with rain and time.

- **What they do**: tell you where a heavy vehicle went, theirs or yours. The tenth pass over the same soft cells bogs sooner, which is what roads are for.
- Capped for each map, and none from raiders past the cap, so a war does not fill the map with marks.

### W4. Crushed plants

A tracked or heavy vehicle flattens small plants it drives over, and crops are plants: **drive round the paddock.** Vehicle Framework decides what it may cross; this only says what is left
behind. Off for autodrive across the player's own growing zones, which its routes avoid where they can.

### Not taken up

Smooth steering, ramming walls, crew hurt by a tree, and physics for each vehicle every tick. The first needs a new route finder and every overlay
of ours redrawn; the others are the complaints in its comments.

## Order of work

| Slice | What | Size |
| --- | --- | --- |
| **W1** | Load, power and grip on the stat | Small: one rule, one factor, tests |
| **W2** | Corners | Small |
| **W4** | Crushed plants | Small to middling |
| **W3** | Ruts | Middling: marks, cap, fading |

W1 can go at any time and waits for nothing in the [excavator's](vehicle-excavator.md) plan. W1 and W2 share one setting, **"Weight is felt on the
move"**, on by default; W3 and W4 have one each [A].

## Other factions' vehicles

- **In a raid on us**: W1 and W2 apply to every side, from the author's weight and the cargo aboard, without our systems running. A loaded raider truck
  is slow to stop and easier to hit. W3 and W4 as ours, within the cap.
- **Parked at a base**: nothing.
- **Captured**: as ours.
- **Cost with several**: W1 nothing between changes of load; W2 one comparison a cell; W3 and W4 one look a cell.

## A few generations ahead

Electric drive pulls hardest from a stop: the power factor is a figure from the drivetrain, so that comes with it. A crewless vehicle
needs nothing different. If free steering is ever wanted, W1's weight and grip figures are what it would start from.

## Who chose what

- **Owner**: our own movement, felt on the grid; no tie to the mod.
- **Agent**: using Vehicle Framework's own stat rather than a patch, every figure, brakes left out, the order.

## What a next game would need

The factors (load, power, grip, corner) are game-free. A next game brings the thing that moves and the ground it moves on.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (18 Dec 2026):** design only. A study of the mod Vehicle Physics, and a small design of our own that the owner chose over any tie
to it.

# Airmanship: aircraft crews who act on their warnings (14 Dec 2026)

**Status (30 Dec 2026):** AM1, AM2 and AM9 are built (slice `am-s1`, Framework 0.979.0): [what was built and what
differs](#what-am-s1-built-and-how-it-differs). AM3 and AM4, the Mayday, are built (slice `am-s2`, Framework 0.982.0 with Signals and Society 0.594.0):
[what was built](#what-am-s2-built-and-how-it-differs). AM10, who decides whether they call, is built (slice `am-s5`, Signals and Society 0.595.0):
[the setting and the button](#am10-who-decides-whether-they-call). AM11, what the help costs, is built (slice `am-s6`, Signals and Society 0.596.0):
[a favour owed](#am11-what-the-help-costs). The half of AM1 **over an open map** was built before it, in Framework 0.923.0
([attack runs](aircraft-attack-runs.md#what-ar-s4-built-and-how-it-differs-from-the-design), `ar-s4`). AM5 and AM6, a crew that acts on cold fuel, are built (slice
`am-s3`, Framework 0.988.0): [what was built](#what-am-s3-built-and-how-it-differs). AM7 and AM8, relighting and taking up the journey, are built (slice `am-s4`, Framework
0.989.0): [what was built](#what-am-s4-built-and-how-it-differs). **So every piece of this record is built.** The owner answered all seven questions on 14 Dec 2026, each the
agent's lean (see [The owner's answers](#the-owners-answers)). It grows from the C-17's forced landing of 14 Dec 2026 and its fix in
D'thorga Framework 0.683.1.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]**
read in our code or Vehicle Framework's on 14 Dec 2026; **[S]** a source read for this record (listed under [Sources](#sources));
**[C]** general knowledge, unsourced.

## Read this first

- **Coming down with no engine goes first at a busy strip** (`pf-s4`, Framework 0.986.0): every other aircraft of ours circles clear of the strip
  its way down crosses ([aeroplane flight, PF13](aeroplane-flight.md#pf13-a-queue-for-a-busy-strip-added-29-dec-2026)). It is read from the engines,
  not from the call, so a crew kept silent goes first too.
- **Where it came from.** The owner's C-17 had "fuel near freezing" warnings for about an hour, then its fuel froze and all four engines
  stopped [code: its saved event log]. Nobody aboard did anything about the warnings, because nothing in our code lets a crew act on them.
  Real crews do act: they descend into warmer air, fly faster, or go round the cold air [S, summary: Veillette]. The owner, 14 Dec 2026 [O]: "Yes,
  start the airmanship design record ^ ^", after the agent suggested it.
- **Four pieces, built one at a time**: a real glide when every engine is out (AM1, AM2); a Mayday on the radio (AM3, AM4); a crew that acts
  on cold fuel (AM5, AM6); engines that relight only where real ones can (AM7, AM8). The agent's lean on order: glide, Mayday, cold fuel,
  relight.
- **An aircraft with every engine out glides to the best place it can reach** (Framework 0.979.0). Before that it came down on the tile it was
  over (0.683.1), and before that back where it took off.
- **A correction to that fix's story.** On 14 Dec 2026 the agent told the owner the C-17's engines "restarted". The save does not show that: the
  events after the engines stopped are the battery's starting power falling, with no alternator turning [code: Systems_Turbine.xml,
  turbineStart]. What the code did was worse in its own way: a starved engine counted as running again the moment the fuel thawed, an
  instant and free relight at any height [code: EngineFeeds.Starved]. AM7 is about that, and has ended it since Framework 0.989.0.
- **Winds aloft are left out of this record** (the owner's answer, `am-winds-aloft`): they come later, in a record of their own. The vehicle rules allow only height, and lopsided thrust,
  to change an aircraft's speed and fuel.
- **Only the player's aircraft are affected.** Other factions' vehicles stand still in their systems while off a map [code:
  WorldObjectComp_PhobosFlightSystems], so none of this can reach them. See [Other factions' aircraft](#other-factions-aircraft).

## What was there before am-s1 [code]

As read on 14 Dec 2026. Since Framework 0.979.0 the row "Every engine out" is the glide of AM1, and `DeadStick` is gone; since 0.988.0 the crew acts on the warning (AM5);
and since 0.989.0 the row "Relight" is AM7.

| Piece | Where | What it does today |
| --- | --- | --- |
| Fuel temperature | `fuelTemperature` in Systems_EngineFeed.xml; `Input_FuelAir` | The fuel cools or warms toward the air it meets at height, warmed by the speed (ram rise, the textbook 1 + 0.2 M² on the air's kelvins). Since 0.683.1, the air and the ground height are those beneath the aircraft. |
| Warning | `fuelTemperature`'s stage below -40 °C | "Near freezing", shown and noted. Nothing acts on it (until am-s3). |
| Freezing | `fuelFrozen`, `EngineFeeds` | From -47 °C (Jet A-1's freezing point) to solid at -57 °C. Half way, every engine is starved and stops. |
| Every engine out | `DeadStick` | Comes down on the tile beneath as a caravan; over water, impassable mountains or space it crashes through Vehicle Framework. |
| Some engines out | `CruiseHeight.FlightLook`, `CruiseRule.AfterEngineLost` | Flies on if the engines left can climb over the ground ahead; else turns back to where it took off if it can land there; else struggles on. |
| Relight | `EngineFeeds.Starved` | None as such: a starved engine runs again as soon as its feed is back. |
| Height | `CruiseRule` | Each leg's height is the design height, brought down to the ceiling the engines reach and the oxygen line, never below the ground plus 300 m (600 m over mountains). The C-17 cruises at 8,534 m. |
| Distress | `SeaDistressRule`, `SeaDistressCalls` | A coaster caught out at sea calls Pan-Pan or Mayday on the marine channel, heard by whoever is listening; the storyteller picks when. |
| Landing places | `CargoRefuel.NoLandingReason` | Open land only: no water, no impassable mountains, no ground held by a faction hostile to the player. |

The world map's tiles are taken as 30 km across [code: StoryRules.KilometresPerTile].

## The real thing [S, summary] [C]

- **Fuel freezing.** Jet A-1's freezing point is -47 °C at most, Jet A's -40 °C [S, summary: ExxonMobil, Shell, St1; DEF STAN 91-091 and ASTM D1655].
  Flight manuals typically keep the fuel in the main tanks at least 3 °C above its freezing point [S, summary: Veillette].
- **What crews do.** When the fuel nears its limit, the crew raises the total air temperature: fly faster, descend into warmer air, or go
  round the cold air mass, and each costs fuel [S, summary: Veillette]. As figures, **indicative only**: descending about 7,000 ft gave about 7 °C
  more, and 0.01 Mach more gave 0.5 to 0.7 °C; the fuel follows the air slowly [S, summary: Veillette; pilots on PPRuNe].
- **Gliding.** A transport jet with no engines glides some 15 to 20 times as far as it falls [C]. Air Transat 236, an A330 out of fuel over
  the Atlantic in 2001, glided about 120 km after its second engine stopped and landed at Lajes [S, summary: Wikipedia, Flight Global].
- **Relighting.** British Airways 9, a 747 whose four engines stopped in volcanic ash in 1982, tried to restart them high up and failed. The
  first one relit at about 13,500 ft (4,100 m), lower down in denser air, and then the rest [S, summary: Wikipedia, code7700]. Engines have a published
  height and speed band for an in-flight start [C].

## The pieces

### AM1 and AM2: a real glide

**AM1 [A].** With every engine out, the aircraft glides. How far is its height above the ground times its **glide figure**, a figure in
each loadout's XML (question 1). The crew picks where to set down within that reach, in this order (question 2):

1. A place of the colony's with a map (home, an outpost with one);
2. A friendly settlement;
3. The nearest open land that `NoLandingReason` allows.

It flies there on the flight it already has, and lands as a caravan or onto the map. **The player may pick another spot within reach**: the
destination picker opens limited to the glide's reach, and refuses farther tiles with the reason. With nothing in reach it crashes, as now.
Over water with land in reach, it reaches the land.

The C-17 at 8,534 m over ground at 300 m, with a figure of 17 [A]: about 140 km, a little under five tiles.

**AM2 [A].** The glide is told: a letter naming where the crew is heading and why (a base, a friendly town, open ground), a line in the
aircraft's logbook, and the landing itself in the logbook ("dead-stick landing at ..."). A crash is already a letter of Vehicle Framework's.

### AM3 and AM4: Mayday

**AM3 [A].** An aircraft with every engine out calls Mayday on the air band, as a coaster does on the marine channel, through the same
machinery (`SeaDistressCalls`). Who hears it is the radio's question, as for any call: the colony's own sets in range and listening, the towns
of the living region that keep a radio. A crew with some engines lost calls Pan-Pan instead. **The call says what really happened** (frozen
fuel, a shot-up engine) and where they are going.

**AM4 [A].** What answering does (question 5): a friendly town in range may send a party to the landing place, and the colony gets a letter,
with the downed crew counted as people a friend helped (goodwill, the relations the living region already keeps). Whether a hostile faction can
also come is an **ordinary incident the storyteller may pick**, never ours (the rules on the storyteller): a salvage party, available only
while the downed aircraft really sits within that faction's reach. The colony gazette carries the story at its next issue. The gazette lives in
Signals and Society, which the Framework cannot call, so the Framework raises an event and Signals and Society listens, as it does for the
other stories it carries.

### AM5 and AM6: a crew that acts on cold fuel

**AM5 [A].** At the "near freezing" stage (-40 °C, a 7 °C margin over Jet A-1's freezing point, more than the manuals' 3 °C), the crew acts,
in the order of question 3:

1. **Descend**: the next height in steps of 1,000 m [A] toward warmer air, never below the leg's floor (the ground and its clearance), each step
   judged by `EngineFeedRule.AirAtHeight` and `RamRise` until the fuel's air is above -40 °C again;
2. **Faster**, where the loadout has room above its cruising Mach [A];
3. **Neither helps**: the crew turns for the nearest place it can land in reach of its fuel, and says why.

Each choice costs what `CruiseRule` already charges: lower is thicker air, more fuel and a different speed. **A crew that lacks the fuel to
fly lower does not**, and says so; the player decides. The player is told each time, once per leg ("descending to 6,500 m to warm the fuel").

**AM6 [A].** The destination picker warns before the launch, as it already warns of the ground and of threats: "fuel near freezing over ...
at the planned height". It reads the same rules over the tiles of the route. When the weather station's later slices are built, its
forecast can stand in for today's temperature (weather-station.md).

### AM7 and AM8: relighting where real engines can

**AM7 [A].** An engine starved by frozen fuel, a blocked filter or a starved pump does not run again on its own the moment its feed is back.
It takes a **relight**, which works only (question 4):

- below the loadout's **relight height** [A: 6,000 m for jets, from British Airways 9's ~4,100 m with a margin; propellers and rotors at any
  height the aircraft reaches];
- with something to turn the engine: air going through it fast enough (gliding does that), or a battery with starting power (the existing
  `turbineStart`);
- with its feed back (the fuel thawed, the filter clear).

A relight takes time [A: a quarter of an hour of game time per engine; built as three minutes or half a minute, [and why](#what-am-s4-built-and-how-it-differs)], one engine after another, as a crew works through it. There is no
dice roll: it works when the conditions are met (the shared rule on honest data). A glide (AM1) then becomes the window for it: an aircraft
that relights engines on the way down flies on and takes back its journey.

**AM8 [A].** When engines relight, the crew picks up where it left off: the journey as it was before the glide, if its fuel still reaches,
else the place it can land. Kept as derived state on the flight, saved where a load could otherwise strand it.

### AM9: what the player sees and reads

**AM9 [A].** The aircraft's Systems tab shows, for each engine out, why it stopped and what it waits for ("waits to relight: below 6,000 m";
"waits for the fuel to thaw"). Every text here stays in the game world: no mod, setting or signal named (the rules on words).

## What am-s1 built, and how it differs

Slice `am-s1`: Framework 0.979.0 and D'thorga Vehicles 0.193.1, 29 Dec 2026, on the owner's go of the same day. Test rows 3430 to 3439. The figures and words below are the
agent's [A], for the owner to revise.

| Row | What was built | What differs, or was chosen [A] |
| --- | --- | --- |
| AM1 | With every engine out, an aircraft of the player's makes for the best place it can reach: home, else a friendly town, else open land. Its reach is its height over that place's ground times its glide figure. Ground on the way that stands higher than it would be there blocks it. With nowhere in reach it comes down where it is and crashes | **A friendly town is any that is not hostile** [O, `am-glide-friends`]. Of open land it takes the smoothest, and the nearer of two alike. Its height follows from how far it has come, so nothing is counted down and nothing drifts. Holes in the airframe shorten the glide, as over a map |
| AM1 | **Barren country, then an enemy's ground, are the last two choices before a crash** [O: "A hostile town or environment is only the last choice; Rimworld is a story maker, first and foremost"]. The letter says there is nowhere better | Barren is the game's own mark for an extreme biome: ice sheet, sea ice, glacial plain, extreme desert. An enemy's ground is any tile a hostile faction holds. The design refused both |
| AM1 | **Open land costs the aircraft by how rough it is** [O, `am-rough-ground`], and hurts the people aboard. See [the table](#what-the-land-costs) | Not in the design. The words beside the pointer and in the letter say the cost before the landing |
| AM1 | **Choose where to land**, on the aircraft: a dashed ring as far as it glides, and beside the pointer what the place costs, whose it is, or why it cannot land there | As often as the player likes, each time from the height it has left |
| AM1 | Over a home with a map, an aircraft on our flight comes in over the edge, already coming down, and lands as over any map (`ar-s4`) | It keeps at least 0.4 of its height over the map, so there is time to choose. Other authors' aircraft land there as a caravan |
| AM1 | **An empty tank glides too.** Before, Vehicle Framework crashed an aircraft the moment its tank was empty | The glide begins on the last few drops, and a glide burns none. Vehicle Framework's crash itself is never skipped: other mods take note as it is asked for |
| AM1 | **Shot down with only its engines gone, it glides.** With its controls or airframe gone it crashes, as before | Not in the design. It follows from AM1: such an aircraft can still be steered |
| AM2 | A letter the first time in a flight: why, how high, how far it can go, where it is making for and when it will be down. A message for each change after that. Two entries in its logbook | An engine that stops, runs and stops again brings a message, not a second letter |
| AM9 | A row on the Systems tab for each engine that has stopped, with why; under the mouse, what it waits for | "Below 6,000 m" came with AM7 (`am-s4`) |

- **An engine that runs again on the way down** made it an ordinary flight to the same place. Since `am-s4`, AM7 says where an engine may run again, and AM8 gives back the journey.
- **Where it crashes, it takes as long over it as its glide would have lasted**, so AM7's relight has its window there too.
- **Orders that need an engine stay in view, greyed with the reason**: Launch, the mission, the hold, home, the escort and the burner.
- **With "Fuel and oil faults stop aircraft engines" off, none of this happens**, and an empty tank is Vehicle Framework's crash again.
- **The rule is in the vehicle part, not the Framework's core** (`src/PhobosFramework.Vehicles/Rules/GlideRule.cs`), since the rule on where code lives changed on 28 Dec 2026. It is game-free and
  tested outside the game (`GlideRuleTests`).
- **Known and left**: Vehicle Framework's own "has arrived" message still shows as one lands.

### What the land costs

By the tile alone, never by chance (`RoughGroundRule`, every figure [A]); behind the existing setting "Rough landings". A town's ground, or home's, counts as flat.

| The land | How rough, 0 to 1 |
| --- | --- |
| Small hills, large hills, mountains | 0.15, 0.35, 0.65 |
| Marsh | up to 0.35, by the tile's swampiness |
| Trees | up to 0.5, reached where they stand on a tenth of the ground: 0.33 in a temperate forest, 0.5 in a boreal one, 0.03 in a desert |
| Two or three of these | Each takes its share of what the others left smooth |
| A road there; an aircraft on rotors | Each halves it |

The landing gear loses 4% of one part, and up to 20% more. From 0.1 up, every part loses 0.3 times the roughness of its full health, less for a practised pilot, and each person
aboard takes 8 times it in blunt harm. So flat forest costs a tenth, and a mountain wood a quarter.

**The glide figures** [A unless marked], one for each kind of aircraft (the owner's `am-glide-figure`). A search of 29 Dec 2026 found no published figure for any but the Osprey.

| Aircraft | Metres forward for each metre down | Metres a second |
| --- | --- | --- |
| C-17 | 17 | 110 |
| C-27J, C-130, C-295, and any other on wings | 14 | 62 |
| A-10 | 11 | 80 |
| Prowler | 10 | 100 |
| Su-25, and any other jet on the same frameworks | 9 | 95 |
| Harrier | 6 | 110 |
| V-22 Osprey, between places | 4.5 [S: Wikipedia, in [its record](vehicle-osprey.md)] | 85 |
| V-22 Osprey, over a map | 14 [O, `am-osprey-glide`: time to choose the ground] | 62 |
| Every helicopter | 4 | 30 |

## What am-s2 built, and how it differs

Slice `am-s2`: Signals and Society 0.594.0 and Framework 0.982.0, 29 Dec 2026, on the same go. Test rows 3450 to 3456. The figures and words are the agent's [A], for the owner to revise.

| Row | What was built | What differs, or was chosen [A] |
| --- | --- | --- |
| AM3 | With every engine out, the best talker aboard calls Mayday on guard: 121.5 MHz on the air band, 243.0 MHz on the military one | **Its own rule, not the coasters'.** `SeaDistressCalls` makes a noise for whoever listens at home; this asks every town and enemy whether they hear, by the one link sum, from the aircraft's place and height |
| AM3 | Home hears it too, and somebody asleep is woken for it | Only the letter and the radio's log say so |
| AM3 | Some engines out: Pan-Pan, one message each time one more engine stops | Not saved: a loaded game counts the engines afresh, and says nothing twice |
| AM3 | An engine that runs again calls the Mayday off, in the message that says so | |
| AM4 | The nearest town that heard, is not hostile and could send somebody answers. Once the aircraft is down away from home and lacks something, it sends a mechanic, or the parts where none can land safely | **Through the Framework's dispatches**, the help the player can ask for already, for no payment but a favour owed ([AM11](#am11-what-the-help-costs)) [O, `am-mayday-cost`]. No party of its own. Goodwill +3, and the trust the towns keep |
| AM4 | Enemies that heard are remembered for five days, and never shown | **Salvagers are an ordinary ambush any storyteller may pick** (`IncidentWorker_PhobosSalvageParty`), only while the aircraft stands where it came down, within ten tiles of a town of an enemy that heard. A quarter of the days between the game's own ambushes in the same country, so four times as likely [O, `am-salvage-days`] |
| AM4 | Down on an enemy's ground, its holder counts as having heard | Follows from the owner's answer `am-glide-friends`. **What the town then does is the storyteller's**, as for any enemy that heard [O, `am-enemy-town`]: it may come within the five days, or not |
| AM4 | The colony's paper tells of it, helped, alone or lost; the radio's log has every step | |

- **One letter, not two**: what came of the call is the last part of the glide's own letter.
- **No radio on a guard band, or nobody able to talk: no call**, and the letter says which. An aircraft with nobody aboard makes none.
- **They always call**, as am-s2 was built. Since Signals and Society 0.595.0 that is the default of a setting: [AM10](#am10-who-decides-whether-they-call) [O, `am-mayday-silent`].
- **Only the player's aircraft**, as the glide is.
- **Cost**: nothing without a Mayday. One is a distance to every town and a link sum for each radio aboard to each town within 40 tiles, once; then a look every 250 ticks at each open one.
- **Dev actions**: **Maydays: list the open ones**, **Maydays: send the salvagers now**, **Maydays: ask a favour back now** (AM11), and **Aircraft in flight: stop one engine**.
- **Beside it**: finding a downed pilot, or a caller, by radio bearings is signals intelligence's (`si-s15`, SI41), not built. A coaster's distress at sea keeps its own rules (LR46).

## AM10: who decides whether they call

Slice `am-s5`: Signals and Society 0.595.0, 29 Dec 2026. Test rows 3460 and 3461. Asked as card `am-mayday-silent`; the owner answered in their own words [O]:
"The user should be given decision of whether they have complete, manual authorization over such a thing, some leniency for the game's AI, or full
release yet once more." So the player chooses between three, and none of the card's three options is built as it was offered.

**Where the choice lives, and its default [A].** One setting of Signals and Society's, **Who decides whether an aircraft calls Mayday**, on the
**Calling other people** page under **Other factions**, beside "Neighbours ask for help". It holds for every aircraft. It starts at **The crew always
calls**, as am-s2 was built: a player who never opens the settings gets a crew that calls, and silence can cost them the help.

| The answer | What the crew does | The owner's words for it |
| --- | --- | --- |
| **The crew always calls** (the default) | Calls at once, wherever they are. No button | "full release" |
| **The crew judges** | Calls, unless an enemy town lies within ten tiles of where they will come down (`MaydayRule.SalvageTiles`, the distance salvagers set out from) and no town that would help lies nearer to that place, or as near. A crew about to crash always calls: nothing will be left to come for. The letter says when they kept silent and names the town | "some leniency for the game's AI" |
| **I decide** | Never calls by itself. The letter says the call is the player's to order | "complete, manual authorization" |

- **The order is a button on the gliding aircraft**, **Call Mayday**, on the world map, under both answers that let a crew keep silent. It has the
  crew call at once, for where the aircraft is making for at that moment (the player may have chosen another spot since), and a letter says who
  answered. So under **The crew judges** the player can still overrule a silent crew. Once they have called it is greyed out and says so, as it is
  where nobody aboard can talk or no radio works a guard band.
- **Why a button in the moment, and not a switch set before the flight** (the card's lean) [A]: the owner asked for complete say, and a choice made
  as the engines stop is that; a switch set beforehand is a standing order for a case the player cannot see yet. The glide's letter is a big
  threat's, which pauses the game where the player has the game pause for those.
- **The crew judges by the map, not by who would hear** [A]: they know where the towns are, not what the hills and a jammer do to their call.
  Honest data, no dice: the same place gives the same judgement every time (`MaydayRule.CrewCalls`, with its tests).
- **A silent crew opens no Mayday**: no town answers, no enemy is remembered, the paper says nothing of a call. Pan-Pan is always called, as
  nobody comes for it.
- **The button's picture** is borrowed from Call a faction until it has one of its own (`Phobos/Radio/UI/CallMayday`). Asked by card on 29 Dec 2026,
  the owner said "Yes, queue it tonight" [O] (beside it: not now): `assets/phobos-radio/requests/call-mayday-icon.json`, four tries in the local
  run of that night, then their pick. The button finds the picture by itself once it ships.
- **Hidden where the shared rule allows**: with **The crew always calls** (the player switched the order off in the settings), and while an engine
  runs (a state the aircraft is not in).
- **Cost**: under **The crew judges**, a distance to every town once, as the engines stop. The button is looked at only while its flight is selected.

**Checked against the other designs before it was built:**

| Design | What was found | What was done |
| --- | --- | --- |
| Emission control (`EmissionControl`, Framework; [radar and air defence](../signals-and-defence/radar-and-air-defence.md)) | An aircraft has a switch for open, quiet and silent already, but only one with a radar or a data link is offered it, and it governs those sets, not voice | **Not reused**: an aircraft with only a voice radio would have had no switch. A Mayday is not held by it |
| The guard bluff and the transponder (`GuardBluff`, `TransponderButton`) | Per-aircraft standing choices about what others are told | Left alone: they answer enemies' questions; this is the crew's own call |
| Signals intelligence, [SI41](../signals-and-defence/signals-intelligence.md#what-each-other-record-gains) (`si-s15`, not built) | Distress calls are to be placed by ear | A line added there: a crew that keeps silent gives an ear nothing to place |
| A coaster's distress at sea ([living region](../world/living-region.md), LR46) | The storyteller picks when; the skipper always calls | Left alone: a coaster is nobody's to order |
| The setup wizard ([first load](welcome-kit.md#a-setup-wizard-on-first-load-9-nov-2026-designed-28-nov-2026)) | A new setting is asked there, or kept to the settings window with a reason | Kept to the settings window (`config/setup-coverage.json`): it matters only once an aircraft loses every engine, and starts as the game was |
| Fewer buttons on the bar ([gizmo crowding](../screens-and-first-steps/gizmo-crowding.md)) | Our buttons are the crowd on aircraft | The button exists only while the aircraft glides and the setting asks for it |
| "Design for any storyteller" (`src/AGENTS.md`) | Trouble is the storyteller's to pace | Nothing here adds or removes a threat: silence only keeps enemies from hearing |

**Not built, and why** [A]: the card's switch on each aircraft (above); a per-aircraft answer different from the setting's (one more button on
every aircraft for a rare moment: say so if you want it); a Mayday from the ground after it is down (its radios reach little from there, and help
can be asked for by an ordinary call).

## AM11: what the help costs

Slice `am-s6`: Signals and Society 0.596.0, 29 Dec 2026. Test rows 3462 to 3464. Asked as card `am-mayday-cost`; the owner chose **"Free, but you
owe them a favour"** [O], with the note: "The world of Rimworld is a bit more... lawless, than this world of ours here on Earth, where everyone is
out for their own skin, and therefore, we need to adjust accordingly XD". Their words for the build: "help is free, but you owe that town a favour,
asked for later by letter; refusing costs goodwill. Look first for favours or debts we already have."

**What was there already, and what is reused** [code]. The mod had favours, the other way round: a faction the colony helped beyond what goodwill
can hold **owes the colony** one, worth 12 goodwill each (`RadioFavours`, `FavourRule.Worth`; [help by radio and favours](radio-help-and-favours.md)).
And it had a town asking for a colonist by letter: the runner's request (RN46, [life on the air](radio-life-on-the-air.md)), answered by a caravan
within ten days. Both are reused; the only new store is the short list of what the colony owes.

| Step | What happens | How |
| --- | --- | --- |
| Help sets out | The town asks no payment. The colony owes **that town** one favour, and the letter that says help is coming says so, with what refusing will cost. Goodwill +3 as before | `MaydayFavours.Owe`, from `Maydays.Send`. Saved with the open Maydays, naming the town and the aircraft |
| Their faction owed the colony a favour | The two cancel, at once: theirs is spent, and the colony owes nothing. The letter says so | `RadioFavours.Spend` |
| The favour is asked back | **The storyteller picks the day** [A]. The town asks by letter for the home's best healer or builder (Medicine or Construction 6 or better, as a runner asks), to come as a caravan within ten days | An ordinary incident any storyteller may pick, `PhobosRadio_FavourAskedBack` (Misc; chance 3, at least 3 days apart [A]). It can fire only while a favour is owed to a town that stands and is friendly, whose faction waits for nobody already, and the home has somebody good enough. The runner's letter, in an owed form |
| The player says yes, and somebody arrives | The favour is repaid: a letter says so. **No goodwill is earned**; the towns' trust books a promise kept. The colonist learns as on any such visit, and a builder sees to the town's radio | `RadioRunners.AcceptOwed`, then `MaydayFavours.Repaid` |
| The player refuses | **12 goodwill lost** (what a favour is worth), a letter says why, and the towns' trust books a call ignored. The button says the cost before it is pressed | `MaydayFavours.Refused` |
| The player says yes, and nobody comes in ten days | The same 12 goodwill, and the trust books a promise broken | `MaydayFavours.Lapsed` |
| The letter is left unanswered | Nothing is lost. The favour stays owed, and they may ask again on another day of the storyteller's | The letter runs out as a runner's does |
| The town is destroyed, or its faction turns hostile | Nothing is owed any more | Dropped when asked, when answered and on load |

- **Owed to the town, not the faction** [A]: it was that town's people who came. A faction with a request already waiting asks nothing more until it is answered, as with runners.
- **No cap on favours owed** [A]: each Mayday that brought help is one. Honest data, no dice: nothing of ours is rolled; the day is the storyteller's.
- **Repaid in person only** [A]: they came in person. The hour on the radio that answers a runner's request is not offered for a favour owed.
- **Asked whatever "Neighbours ask for help" says** [A]: that setting is for requests nobody caused. This one follows from the player's own Mayday; switching it off would have made the help free again.
- **A favour is told in the letters and the radio's log only.** No window lists what the colony owes yet; the dev action **Maydays: list the open ones** does.
- **Cost**: nothing until a town sends help; then one saved line a favour. When a storyteller weighs the incident: a look at the favours owed (seldom any) and, with one, the home's colonists and the open letters.
- **Dev action**: **Maydays: ask a favour back now**.

**Checked against the other designs before it was built:**

| Design | What was found | What was done |
| --- | --- | --- |
| Favours owed ([help by radio and favours](radio-help-and-favours.md), `RadioFavours`) | A count for each faction of what **they** owe the colony, 12 goodwill each, spent for a free dispatch | **Its worth reused** as the cost of refusing, and **one of theirs cancels ours**. Not reused as the store: it is a number for a faction, and ours is owed to a town and names the aircraft |
| The runner's request (RN46, [life on the air](radio-life-on-the-air.md), `RadioRunners`) | A town asks by letter for a healer or builder; ten days; a caravan answers it | **Reused whole**, with an owed form: no goodwill, a no that costs, a lapse that costs |
| Help by radio (the same archive record) | An hour on the radio answers a runner's request for half | **Not offered** for a favour owed (above). Say so if you want it |
| The towns' trust (`Trust`, the diplomacy ledger) | Deeds for a promise kept or broken and a call ignored exist | **Reused**: repaid, lapsed and refused book those three |
| "Design for any storyteller" and "Never override the storyteller's choices" (`src/AGENTS.md`), and the owner's note on `am-enemy-town` | The storyteller keeps the say over when things happen | **The day the favour is asked is the storyteller's**: an ordinary incident, no clock of ours |
| The mail budget (RW28, [research, letters and payback](../mail-and-data/research-letters-and-payback.md)) | Letters nobody asked for draw on the home's budget in the mail box | Left alone: this is a game letter, as the runner's is, and the storyteller paces it |
| Dispatches ([the Framework's](../systems/framework-services.md), `GameComponent_PhobosDispatches`) | Help after a Mayday is asked for at no goodwill | Unchanged: still no price |
| Saved lists (`config/save-lists.json`) | A new saved list gets an entry there, so `query-save.py lists` reads it | **Not added yet**: the saved rw-s6 handoff refuses to land if that file has changed. To add once rw-s6 has landed |

**Not built, and why** [A]: a favour asked in goods or silver (the card said "something of about the same worth"; a colonist's visit is what the
mod can already ask for and check, and worth is hard to set for a mechanic's flight: say so if you want goods too); a list of favours owed in a
window (waits for a place that suits it, perhaps the faction's page in the calls window); favours for other help (only a Mayday's help is free).

## What am-s3 built, and how it differs

Slice `am-s3`: Framework 0.988.0, 30 Dec 2026, on the owner's go of the same day. Test rows 3550 to 3557. The figures and words are the agent's [A], for the owner to revise.
The rule is `ColdFuelRule` (game-free, with its tests), the flight's part `ColdFuel`.

| Row | What was built | What differs, or was chosen [A] |
| --- | --- | --- |
| AM5 | **At -40 °C it flies lower**, a kilometre at a time, to the first height where the air over every tile ahead keeps its fuel warmer than that. Never below the ground's clearance | It looks at the rest of the stretch it is on, and on into the next ones for at least an hour. Its air is the fuel system's own sum, so what it foresees is what the fuel then does |
| AM5 | **At the lowest it may fly, it flies faster**: 8% for a jet, 4% for a propeller, rotors not at all | A new figure, `fastShare`, in the cruising figures. The fuel is priced at the square of the speed over the same ground [O, card `am-fast-price`] |
| AM5 | **It climbs back** once the air higher up is 2 °C warmer than it needs | Not in the design. Without the margin it would go up and down with the time of day |
| AM5 | **With neither enough, it turns for land only if its fuel would stop flowing before it arrives.** Else it says that the fuel should still flow, and flies on | The design had it turn whenever neither helped. Air of -45 °C never stops the fuel, however long the flight |
| AM5 | **Where it turns to**: a place it reaches before its fuel stops, then home, a town that is not hostile, open land, barren country, and the nearer of two alike. Never an enemy's ground. With nothing in time, whatever is nearest, if that is nearer than the end of its way | Once in a flight, with a letter and a line in its logbook. An order the player gives after that stands. That it turns by itself at all: card `am-cold-turn` |
| AM5 | **Without the fuel to fly lower, it flies on as it was and says so** | The need is counted for the rest of the way it has been given, with a twentieth to spare, and counts fuel in the hold where it may set down to pour it in. The way home after a mission is not counted |
| AM5 | **On a hold it leaves its station** when no height there would keep its fuel flowing | Not in the design. The hold's own watch on fuel still turns it for home |
| AM5 | It is told once for each stretch; the aircraft's text says how low it flies, why, and how cold its fuel is | |
| AM6 | **Beside the pointer, as a journey is chosen**: where the fuel would come near freezing, the height it would then fly at and the extra fuel, or that it would freeze, or that it lacks the fuel to fly lower | From the fuel's temperature now and today's air. One height for all that is left, where the flight takes each stretch as it comes |

- **Under "Fuel and oil faults stop aircraft engines"** and "Cruising height between places", both on by default: without the first, frozen fuel stops nothing; without the second, the fuel meets the ground's own air.
- **An aircraft with nobody aboard does the same.** The texts say what the aircraft does, not its crew.
- **The fuel now meets air warmed by the speed it really flies at**, less for a jet kept low, more for one dashing. Before, every leg took the cruising speed at the height it was built for.
- **A worked case**: a C-17 over ground at -15 °C. At 8,534 m its fuel meets air of about -48 °C and would settle there. Two steps lower, at 6,534 m, that air is about 10 °C warmer, for a quarter more
  fuel over the same ground. Veillette's figure, indicative only, is about 7 °C for 2,100 m [S, summary].
- **Saved after all**: how low the flight keeps, whether it has turned, and what it has told. The design said nothing would be; without it a loaded game told everything again and could turn twice.
- **Cost**: a comparison each look until the fuel is near freezing. Then the air over the tiles of the next hour, a few heights deep; the places to turn for, once.
- **Dev actions**: **Aircraft in flight: chill the fuel** and **freeze the fuel**.

## What am-s4 built, and how it differs

Slice `am-s4`: Framework 0.989.0, 30 Dec 2026, on the owner's go of the same day. Test rows 3558 to 3566. The figures and words are the agent's [A], for the owner to revise.
The rule is `RelightRule` (game-free, with its tests); `EngineRelights` keeps each engine's state, and `HeldJourneys` the journey.

| Row | What was built | What differs, or was chosen [A] |
| --- | --- | --- |
| AM7 | **An engine that stopped between places for want of fuel is relit**, never running again by itself: frozen fuel, a blocked filter, a ruined pump, a dry side tank or an empty one | A **ruined engine** is repaired, not relit. An engine that stops over a map runs again as it always has; one that comes in over a map still stopped is relit there. On the ground it is all forgotten |
| AM7 | **Below 6,000 m over the sea for a jet; a propeller or a rotor at any height** | A figure in the cruising block, `relightMetres`, for a loadout that needs its own. Height over the sea, since it is the air's thickness that counts |
| AM7 | **Something must turn it**: the air going through it, for anything on wings; on rotors, another engine running or a battery at a quarter of its starting power | A quarter is where the turbine system already says "too weak to light". A relight takes nothing from the battery |
| AM7 | **Three minutes for each of a jet's engines, half a minute for a propeller's or a rotor's**, one after another, the one furthest on first | The design said a quarter of an hour. A C-17's glide from 6,000 m lasts about 14 minutes, a Harrier's five and a helicopter's from 1,000 m two, so with a quarter of an hour none would ever have been relit [O, card `am-relight-time`] |
| AM7 | **With one engine still running, it flies lower to relight the others**, and climbs back after | Not in the design, which spoke only of a glide. Its fuel for the way is counted without this, so it never turns for land over it |
| AM8 | **The journey is held as it begins to glide, and taken up when enough engines run**: the engines can lift it over the ground on the way, its fuel lasts with a twentieth to spare, and does not freeze again | Asked again as each engine is relit. Until then it makes for the glide's landing place; with every engine relit and still a bar, it says that it has given the journey up, and why |
| AM8 | **An order the player gives stands**: a landing place chosen in the glide, or any other journey, gives the held one up | [O, card `am-journey-pointed`] |
| AM8 | **Never taken up by itself**: an attack on a place, a strafing run, a hold or an escort, a circle flown over the ground | It lands where the glide was going, and the player orders those again |
| AM9 | **Each engine's row says "stopped: to be relit"**, and under the mouse what it waits for: the height and how high it is, a turn, the engine before it, or how long it still takes | The aircraft's own text says it too |

- **Its setting is "Stopped engines must be relit in the air"**, on by default [O, `am-relight-risk`], under "Fuel and oil faults stop aircraft engines". Off, an engine runs again as soon as fuel
  reaches it. **The journey is taken up either way**, since that puts nothing at risk.
- **Where the time goes.** From 8,500 m with every engine out, a jet has first to come down to 6,000 m. What is left of the glide relights two to four engines of a transport, or the one of an attack jet.
  A helicopter flies low, so it has a minute or two at most.
- **How the fuel comes back.** Fuel that froze in flight has only just stopped flowing, at about -52 °C, so it flows again soon after the aircraft starts down into warmer air. Fuel that has
  sat far colder takes hours, as in life: it warms by half the difference in an hour or so. A dry side tank feeds again once the player opens the cross-feed. A ruined pump or a blocked filter
  is mended on the ground.
- **Saved**: for each vehicle with a stopped engine, how far each is and what it has told; for each flight, the places and the end of the held journey.
- **Cost**: a field read each update while every engine runs. With one stopped, the check on each engine that the count of working engines makes too, and more often while it glides.
- **Dev actions**: **Aircraft in flight: thaw the fuel** and **fill the tank**, beside the chill and the freeze of `am-s3`.

## How it flows

```mermaid
flowchart TD
    A[Fuel near freezing] --> B{Crew can act? AM5}
    B -- lower, or faster --> C[Fuel warms, flight goes on]
    B -- cold everywhere, but it would still flow --> C
    B -- it would freeze on the way --> L[It turns for the best place to land]
    B -- no fuel to spare --> D[Told; the player decides]
    D --> E[Fuel freezes, every engine out]
    L -. too far .-> E
    E --> F[Mayday on the air band AM3]
    E --> G[Glide to the best place in reach AM1]
    G --> H{Below relight height and fuel thawed? AM7}
    H -- yes --> I[Engines relit one by one AM7]
    I --> M{Enough engines, and fuel for the way? AM8}
    M -- yes --> N[It takes up its journey]
    M -- no --> O[It flies on to land where the glide was going]
    H -- no --> J[Dead-stick landing, letter and logbook AM2]
    F --> K[Friends may come; the storyteller may send others AM4]
    J --> K
```

## The four questions

- **What it lets the player do:** keep an aircraft and its crew through an engine failure that today ends in landing wherever it happens to be
  over; choose the landing spot within reach; plan routes that avoid freezing fuel.
- **What it stops them doing:** relighting at any height at once, and flying through hours of cold-fuel warnings with nothing happening.
- **How it changes the way they play:** cold, high routes take planning (lower and slower costs fuel and time); a forced landing becomes a
  story with a place, a call and someone who may come, rather than a teleport to the nearest tile.
- **What outside the aircraft notices:** the radio (Mayday and Pan-Pan heard by the colony and by towns that keep a radio), friendly towns (help
  and goodwill), the storyteller (a salvage incident it may pick), the colony gazette, letters, and the aircraft's logbook.

## Risk and settings

The shared rule: a behaviour that puts the player's things or people at risk has its own setting, on unless the risk is high or higher.
All four pieces sit under the existing **aircraft engine faults** setting (`aircraftEngineFaults`, on), so with it off none of them acts. The
agent's grades [A]; the owner confirmed the relight grade and its setting on 14 Dec 2026 (`am-relight-risk`) [O]:

| Piece | What the player can lose | Grade [A] | Own setting [A] |
| --- | --- | --- | --- |
| AM1 glide | Less than today: it reaches a better place more often | Lowers risk | None needed |
| AM3, AM4 Mayday | Nothing of theirs; a hostile salvage party only by the storyteller's choice | Low | None needed |
| AM5, AM6 cold fuel | Fuel and time spent descending | Low | None needed |
| AM7, AM8 relight | An aircraft and its crew that today relights for free may now land or crash; an hour of warnings comes first | Moderate | **Yes, on** |

## Other factions' aircraft

The vehicle rules ask each mechanic what it does on a vehicle in a raid on us, on one parked at a base we attack, and on one we capture.

- **In a raid on us, and parked at a base we attack:** nothing. These pieces act only on the world map, between tiles, and other factions'
  aircraft run no systems there [code]. On a map, an engine-out aircraft already falls under the flight model's own rules.
- **Captured:** it becomes the player's, and all of this applies to it from its next flight.
- **What a next game would need** (the shared rule on building for every game): the glide reach, the cold-fuel rule and the relight envelope
  are game-free figures in a `Rules/` folder (`GlideRule`, `ColdFuelRule`, `RelightRule`), tested outside the game. Only the
  world-map flight and its orders are RimWorld's.

## Its cost

The looks run where the in-flight looks already run: once every 250 ticks per aircraft in flight [code: CaravanComp], a handful of numbers
each. The glide's pick is made once, when the engines go out: the tiles within reach of a few tiles, through the world grid's neighbours,
then a short list of places. The picker's warning (AM6) walks the route's tiles as the picker already does for the ground, once until the journey
changes. Saved: what a flight does about its fuel (am-s3), each stopped engine and the journey held (am-s4).

## The rows

AM1 to AM11 above. Each gets a row in the test pass, and a `Seen.Note` where it happens, when it is built.

## The owner's answers

All seven cards were answered on 14 Dec 2026, on the Companion's Decisions page [O], each the agent's lean:

| Card | The owner's answer |
| --- | --- |
| `am-glide-figure` | One glide figure per kind of aircraft |
| `am-glide-pick` | Home, then friends, then open land; the player may pick another spot within reach |
| `am-cold-fuel` | Descend first, then fly faster |
| `am-relight` | A stopped engine relights only below a height, once the fuel is back |
| `am-mayday-answer` | Friends come; the storyteller may send others |
| `am-relight-risk` | Moderate: the relight rules get their own setting, on |
| `am-winds-aloft` | Later, in a record of their own |

Three more, asked as am-s1 was built, were answered on 29 Dec 2026 [O], each the agent's lean:

| Card | The owner's answer | What was offered beside it |
| --- | --- | --- |
| `am-glide-friends` | Any town that is not hostile. "A hostile town or environment is only the last choice; Rimworld is a story maker, first and foremost ^ ^" | Allies only |
| `am-osprey-glide` | Real between places (4.5), longer over a map (14) | Real everywhere; 14 everywhere |
| `am-rough-ground` | Yes, by the land | No, it lands unhurt |

Four more, asked as am-s2 was built, were answered on 29 Dec 2026 [O]. The agent's lean is marked [lean]. **Two chose what was built, so nothing changed:**

| Card | The owner's answer | What was offered beside it |
| --- | --- | --- |
| `am-salvage-days`: how often should enemies who heard a Mayday come for the aircraft? | **Four times as likely** as an ordinary ambush in the same country: "They know exactly where to look" [lean] | Twice as likely: many crews will be mended and gone before anybody comes. Eight times as likely: coming down near enemies who heard nearly always means a fight |
| `am-enemy-town`: what should an enemy town do when the aircraft comes down with no engine on its ground? | **The storyteller decides**: they may come, or may not, within five days. "The storyteller should be given appropriate agency in some respects because I feel we are taking the reigns in too many situations." | They send word with their terms [lean]: a letter within hours, give up the aircraft, pay to leave with it, or refuse and they come. They come for it that day: an attack within the day, every time |

**The other two changed what is built:**

| Card | The owner's answer | What was offered beside it |
| --- | --- | --- |
| `am-mayday-silent`: should you be able to tell a crew to keep silent when every engine stops, so that no enemy hears them? | **In their own words**: "The user should be given decision of whether they have complete, manual authorization over such a thing, some leniency for the game's AI, or full release yet once more." Built as a setting with those three answers: [AM10](#am10-who-decides-whether-they-call) | A switch on the aircraft [lean]: off to start, turned on before flying somewhere dangerous. They always call: as it was. The crew judges: silent by themselves where enemies in range are nearer than any friend, and the player decides nothing |
| `am-mayday-cost`: what should help after a Mayday cost you? | **Free, but you owe them a favour**: they may ask for something of about the same worth later, by letter, and refusing costs goodwill. "The world of Rimworld is a bit more... lawless, than this world of ours here on Earth, where everyone is out for their own skin, and therefore, we need to adjust accordingly XD". Built: [AM11](#am11-what-the-help-costs) | Free [lean]: as it was; people answer a distress call because it is one, as at sea. The usual price: what the same help costs when you ask for it; you are asked first, and may say no |

**The four cards from `am-s3` and `am-s4`**, asked and answered on 30 Dec 2026 [O]. Every answer keeps what was built, so nothing changed.

| Card | The owner's answer | What was offered beside it |
| --- | --- | --- |
| `am-fast-price`: what should flying faster to warm the tanks cost in fuel? | **About the square of the speed**, as built [lean]: a jet about 17% more over the same ground, a propeller aircraft about 8% | Nothing extra: free warmth. Twice that: about 35% for a jet |
| `am-cold-turn`: should an aircraft whose fuel would freeze turn for land by itself? | **It turns by itself**, as built [lean]: once, for home, a friendly town or open land, with a letter | It only tells you, and flies on until it is sent somewhere |
| `am-relight-time`: how long to relight one stopped engine in the air? | **Three minutes, half a minute for propellers and rotors**, as built [lean] | Half a minute for all. A quarter of an hour, as first designed |
| `am-journey-pointed`: engines back in a glide to a place you chose; where does it go? | **Where you sent it**, as built [lean] | On with its journey: the place counts only while it has no engine |

**The owner's note on `am-enemy-town` is wider than this card**: it speaks of our designs as a whole. A rule for new designs was put to the owner by card
on 29 Dec 2026, and they chose **"Add it, and list today's timers"** [O] (beside it: add it as written; no rule). The rule is in `src/AGENTS.md`, "When
something of ours happens is the storyteller's, unless a reason is written"; its wording is the agent's [A], shown on the card. The list of where our
mods use clocks or chances of their own today is a report for a session of its own, proposed to the owner; it changes nothing without their word.

## Sources

- Patrick Veillette, "Factors That Lead To Fuel Freezing", parts 1 and 2, *Aviation Week* (Business Aviation):
  [part 1](https://aviationweek.com/business-aviation/factors-lead-fuel-freezing-part-1),
  [part 2](https://aviationweek.com/business-aviation/safety-ops-regulation/factors-lead-fuel-freezing-part-2). Read as a search summary
  [S, summary]: ../the 3 °C margin, the crew's three choices, the indicative figures.
- Pilots on PPRuNe, "Very cold fuel A320F", [thread](https://www.pprune.org/tech-log/605403-very-cold-fuel-a320f.html). A forum: anecdote, not
  a source of figures; read as a search summary [S, summary].
- Jet fuel grades: ExxonMobil, [Jet Fuel series](https://www.mobil.com/en-us/commercial-fuel/pds/gl-xx-jetfuel-series); Shell,
  [civil jet fuel grades](https://www.shell.com/business-customers/aviation/aviation-fuel/civil-jet-fuel-grades.html); St1,
  [Jet A-1 product sheet](https://content.st1.fi/sites/default/files/2019-05/St1%20Jet%20A1.pdf), citing ASTM D1655-18b; Exolum,
  [Jet A-1 specification, issue 16](https://exolum.com/wp-content/uploads/2024/02/JETA1-Specification_Issue-16_14122023_English.pdf) (DEF STAN
  91-091). Read as a search summary [S, summary].
- Air Transat Flight 236: [Wikipedia](https://en.wikipedia.org/wiki/Air_Transat_Flight_236); Flight Global,
  [A330 lands safely after gliding for 20 minutes](https://www.flightglobal.com/a330-lands-safely-after-gliding-for-20-minutes/39389.article).
  Read as a search summary [S, summary].
- British Airways Flight 9: [Wikipedia](https://en.wikipedia.org/wiki/British_Airways_Flight_009); code7700,
  [case study](https://code7700.com/case_study_british_airways_9.htm). Read as a search summary [S, summary]; sources give the first relight
  at about 13,500 ft.

## Who chose what

| What | Who |
| --- | --- |
| Writing this record | The owner [O], 14 Dec 2026 |
| The four pieces, their order, every figure marked [A], the risk grades | The agent [A], for the owner to revise |
| The seven answers above | The owner [O], 14 Dec 2026 |
| That cold fuel is met by going lower first, then faster | The owner [O], 14 Dec 2026 (`am-cold-fuel`) |
| The steps, the shares and the price of speed, when it turns for land and for where, the texts | The agent [A], for the owner to revise |
| That an engine is relit only below a height, and that it has its own setting, on | The owner [O], 14 Dec 2026 (`am-relight`, `am-relight-risk`) |
| How long each engine takes, what turns it, when the journey is taken up, what gives it up, the texts | The agent [A], for the owner to revise |
| Winds aloft left to a record of their own | The owner [O], 14 Dec 2026 (`am-winds-aloft`) |
| Salvagers four times as likely as an ambush; an enemy town on whose ground it comes down left to the storyteller | The owner [O], 29 Dec 2026 (`am-salvage-days`, `am-enemy-town`) |
| That the player chooses who decides on a Mayday: themself, the crew, or a crew that always calls | The owner [O], 29 Dec 2026 (`am-mayday-silent`, in their own words) |
| That it is one setting, its default, how the crew judges, the button in the moment | The agent [A], for the owner to revise |
| That help after a Mayday is free but a favour owed, asked back by letter, and that refusing costs goodwill | The owner [O], 29 Dec 2026 (`am-mayday-cost`) |
| That it is owed to the town, cancelled by one of theirs, asked on the storyteller's day, repaid by going only, and costs 12 goodwill refused | The agent [A], for the owner to revise |

**Linked from [attack runs and sorties](aircraft-attack-runs.md)** (23 Dec 2026): AR37: the emergency landing over a map uses AM1's glide; MV10's half is built (`ar-s4`, Framework 0.923.0). A single-engine jet ([the F-35B](../aircraft/vehicle-f35b.md)) is where AM7 and AM8, the relight, matter most. These rows now have a design list, `config/designs/am.json` (`am-s1` to `am-s4`).

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV39: a lost stack's beacon follows the practice of a Mayday's own.

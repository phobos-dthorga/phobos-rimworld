# Aeroplanes that fly like aeroplanes (29 Dec 2026)

**Status (29 Dec 2026):** all four slices are built: flight where the nose points, eased turns, a least speed, ways onto circles,
circle sizes of an aircraft's own and the straight climb after take-off (D'thorga Framework 0.967.0, D'thorga Vehicles 0.188.0); the landing's
approach, going round, the roll after it and the way in drawn by Land here (0.968.0, 0.189.0); the lean in turns and the growth with height (0.969.0). The owner answered its three cards the same day and gave the go for all three. **The fourth, `pf-s4`, a queue for a busy strip (PF13), was added later that day on the owner's answer and is built too (0.986.0).**

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** another
named source, in our own words; **[code]** read in our own code. **Not seen**: the agent watched none of this in the running game.

## Read this first

- **The owner's report** [O], 29 Dec 2026: the C-27J "flies in an extremely unrealistic manner", a mix of turns, speed, circling, take-off and
  landing. They asked for inspiration from potemkinvillager's aircraft, and to see what would change before a rework.
- **The main fault** [code]: she does not fly where her nose points. She moves straight at her target while her nose turns round separately, so
  for a second or more she slides sideways, or backwards.
- **See it**: [the C-27J today and as proposed](https://claude.ai/artifact/F9UUhn234tokhCFcc5dZv6), a private page of the owner's. Both fly the same
  orders. The "today" side runs a copy of our own rules, checked against the C#: 4,000 cases, one different, whose start lies exactly on the map's limit.
- **Helicopters keep the flight they have.** This is for an aircraft that must keep moving to stay up.
- **She will need more room.** Wider turns also widen the turn onto an attack run, a bomb run, an airdrop and a water drop.

## What is wrong today

All [code], in `CompPhobosFlight` and `OrbitRule`; the figures are from the page's trips.

| Part of the flight | What happens | Why it looks wrong |
| --- | --- | --- |
| Setting off for a point | She moves straight at it at once; her nose follows at 24 degrees a second | Up to 176 degrees off her nose: she flies backwards |
| A sharp turn | Her speed falls to a quarter | A wing that slow has stopped flying |
| Arriving | She flies onto the exact spot, then swings out into a circle round it | Two loops where one would do |
| Circling | 18 cells from the centre | About half her wingspan of 34 cells: she pivots round a wingtip |
| Turning | Starts and stops at full rate at once | Nothing that heavy does |
| Taking off | Turns the moment her wheels leave the ground | Too low and too slow to turn |
| Landing | Reaches the strip from any side, then her nose points down it in one instant | A jump of up to 180 degrees |
| Coming down | From full height over the first 10 of the strip's 25 cells | She falls onto it |

## How potemkinvillager's aeroplanes fly

[S], read in his [Transport Aircraft: C-130 Hercules](https://steamcommunity.com/sharedfiles/filedetails/?id=3852203901), which also holds a C-295,
and his [Supplemental Framework for VTOL Vehicle](https://steamcommunity.com/sharedfiles/filedetails/?id=3850384375), and told in our own words. Neither
mod's folder holds a licence, so **ideas only: no code, Def, figure copied across, picture or text** [O].

- **An aeroplane always goes where its nose points**, and its nose turns at a limited rate. Everything else follows from that.
- **It never flies slower than it can stay up.** It goes faster far away and slower on a circle.
- **A move order becomes a circle round the point**, joined along its edge. It never stops, and never crosses the point first.
- **A take-off has parts**: a roll to flying speed, a straight climb, and only then the first turn.
- **A landing has parts too**: to a joining point, a turn onto a long straight approach, height falling with the distance left and only while
  lined up, a touch-down at the start of the strip, then harder braking near the end.
- **Not lined up, it goes round again.** It looks at the strip again on the way in.
- **It keeps its circles over the map**, and turns away from the edges.
- **The picture grows a little with height.** It does not lean into turns.

## The proposal

| ID | What | Today | Proposed |
| --- | --- | --- | --- |
| PF1 | Which way she moves [A] | At the target, whatever her nose does | Only where her nose points |
| PF2 | Turning [A] | 24 degrees a second, at once | Up to 17, easing in and out over 1.2 seconds |
| PF3 | Speed in the air, cells a second [A] | 9, circling 7, down to about 2 in a turn | 9 on a straight, 7 turning and circling, 6 on approach, never under 5.4 |
| PF4 | Fly to and Circle [A] | Onto the spot, then out again | One smooth path onto a circle round it |
| PF5 | Circle sizes, cells from the centre [A] | 18, 29 and 45 | 28, 36 and 45: the widest stays where it is, inside the side gun's reach |
| PF6 | After take-off [A] | Turns at once | Straight until about a third of full height; sooner where the map's edge is close ahead |
| PF7 | Landing [A] | Snapped into line | A straight approach of up to 45 cells, 20 at the least, height falling along it, wheels down where the strip begins |
| PF8 | Going round [A] | Not possible | Out of line, or the strip blocked, she climbs away, says so and tries again |
| PF9 | The roll after landing [A] | 25 cells | 25 cells: light braking, then harder. The strip a player must clear stays the same |
| PF10 | The map's edge [A] | Never outside | Paths over the map come first; near an edge she may fly outside for some seconds, as on attack runs (AR9) |
| PF11 | Leaning and growing [A] | No | A slice of its own: her wings drawn a little narrower in a turn, her picture a little larger with height |
| PF12 | The approach is drawn [A] | Only the strip | **Land here** draws the way in too, green or red, by the attack runs' placer |

**It is built from what we have** [code]. The turn-straight-turn paths of our attack runs (`AttackRunRule.Join`, after L. E. Dubins, 1957) already
give smooth ways between two places and directions, and `FollowWay` flies them. PF4 and PF7 are the same paths with other ends.

**What the page's rules did over 300 made-up trips** (any strip, any point, any way round): every one landed; never a slide; touch-down within
0.1 cell and 1 degree of the strip's line; never under 5.4 cells a second. From strips 80 cells or more inside a 250-cell map, 150 trips never left
it. From 50 cells in, about a quarter did, by up to 44 cells.

## Checked against the other designs

| Design | What this changes there |
| --- | --- |
| [Attack runs](aircraft-attack-runs.md), [ramp bombs](../aircraft/ramp-bombs.md) | The turn onto the line widens by about 1.4 times (24 to 17 degrees a second). Aim, release and footprint stay as they are |
| [Airdrops and LAPES](airdrop.md), the water drop | The same wider turn. The pass itself is unchanged |
| The side gun (row 3340) | It fires from a left-hand circle. Its reach is 45 cells, 75 under Combat Extended, so PF5 stops at 45. With the global shares of today, 28 cells would give 70, out of reach without Combat Extended; so the sizes become each aircraft's own |
| Circles in three sizes, either way (owner, 19 Nov 2026) | Kept. Only the C-27J's figures change |
| The C-27J's figures of 26 Nov 2026 ([her record](vehicle-c27j.md)) | Turn rate and circle change; they were the agent's figures [A], not the owner's |
| [Airmanship](airmanship.md) | A glide between places (AM1) is untouched. An emergency glide over a map already flies a path; it takes the new turn rate |
| Raiders' C-27Js | They fly the same rules, so they are easier to lead with a gun and take longer to come round |
| The Osprey too heavy to hover, [the F-35B](../aircraft/vehicle-f35b.md) on her wings | They use the same circling code and so have the same faults. Card `pf-which` |
| Aircraft that come later, and factions' own | Every figure sits in the aircraft's Def, so the next aeroplane states its own turn rate, circle and approach |

## The cards, answered

All three [O], 29 Dec 2026, on the Decisions page. The session that builds the slices is the owner's go for each.

| Card | The owner's answer | What else was offered |
| --- | --- | --- |
| `pf-go`: rework her flight as on the page? | **"Build it as shown"**: 28 cells from the centre, a straight climb out, a straight approach, going round when out of line | The same with tighter turns (a circle of about 22 cells); with wider ones (about 36); leave her as she is |
| `pf-lean`: lean into turns, grow with height? | **"Both"**: she leans in turns, and grows by up to 12 per cent at full height | Lean only; grow only; neither |
| `pf-which`: which aircraft? | **"Every aircraft of ours while it cannot hover"**: the C-27J, the Osprey when too heavy to hover, the F-35B on her wings, and raiders' ones, each with its own figures | The C-27J first and the others after a look; the C-27J alone |

**Helicopters stay as they are** [O]. The Osprey's and the F-35B's own figures for turning and circling are the agent's [A], for the owner to revise.

## PF13. A queue for a busy strip (added 29 Dec 2026)

**Slice `pf-s4`; the owner's answer is its go; built in D'thorga Framework 0.986.0** ([what differs](#what-is-built)). Asked by card `pv-strip-queue`, after potemkinvillager's aircraft gained a runway queue
([his updates of 29 Dec](../other-mods/potemkinvillager-updates-2026-12-29.md), PV4). The owner: **"Yes, a queue of our own"** [O]. Also offered: only
stop counting a busy strip toward the go-rounds, with no order of turns; leave it as it is.

- **The rule** [O for the rule, A for the words]: an aeroplane of ours whose strip another aircraft is landing on, or still rolling
  out on, **circles and waits its turn without spending a go-round**. **One that has called Mayday goes first, then one low on fuel**,
  then the rest in the order they asked to land. A strip blocked by anything that is not a landing aircraft is PF8's as before: three
  go-rounds end the landing.
- **Honest data**: the turn order comes from who called Mayday, each aircraft's real fuel and when each asked. Nothing is rolled.

| The question | The answer |
| --- | --- |
| **What it lets the player do** | Bring several aeroplanes home to one strip at once, with none giving up because another was ahead of it |
| **What it stops them doing** | Nothing new: two aircraft could never land on one strip together |
| **How it changes the way they play** | Fuel kept for the wait matters when several come home together, and a second strip earns its place |
| **Who else notices** | The crews, who say they are holding and where they stand in the turn; airmanship's fuel and Mayday rules, since waiting burns real fuel; raiders' aeroplanes, which fly the same rules among themselves [A] |

- **Risk: low** [A]. Waiting burns fuel the player can see, and the one shortest of fuel lands first. No setting of its own.
- **Figures the slice authored** [A, for the owner to revise]:
  - **Low on fuel**: no more aboard than her way in burns and **60 seconds** of flying ahead. That is the time every mission already keeps
    in hand, "a circuit and a second try at landing" (`MissionRule.ReserveSeconds`), so it is no new figure. The lean named airmanship's
    warning; airmanship has none at a reserve [code], and this is the one we have.
  - **How long a strip stays busy**: until the aircraft landing on it has stopped, then for up to **30 seconds** more while it still
    stands there, or for as long as it is taxiing to its stand. Thirty is half of the 60 above, so one that is low on fuel and waits all of
    it still has half its time in hand. After it, what stands on the strip is parked there and blocks it as anything does (PF8).
- **Our own code**: nothing of potemkinvillager's is read or copied for it.

## What is built

**Slice `pf-s1`, PF1 to PF6 and PF10** (D'thorga Framework 0.967.0, D'thorga Vehicles 0.188.0; test row 3341). Not seen: the agent watched
none of it in the running game.

- **The rules** are `WingFlightRule` (the vehicle part's `Rules/`), a port of the page's own, with 22 rule tests: 300 made-up trips with no
  slide, no jump of her nose, never under 5.4 cells a second, each ending on its line.
- **Who flies so** [code]: any aircraft in the states Moving or Orbit whose `KeepsFlying` is true. That is the owner's "while it cannot hover"
  with no switch in a Def: the C-27J always, the Osprey when too heavy, the F-35B on her wings, raiders' aeroplanes.
- **What differs from the page** [A]:
  - A way onto a circle ends in a turn the way the circle goes. With the last turn the other way she flew outside the map in one trip of sixty.
  - A landing in this slice joins the strip's line 20 cells before it and is still set straight at the strip's start; `pf-s2` replaces that.
  - A point she is sent to and cannot stop at (a pass's far end, a strip found blocked) becomes a circle beside her course, not round the point.
  - A raiders' aeroplane over the edge it leaves by is gone at once. Before, it came back to that point from a circle, a whole turn more on wings.
- **Passes on wings** [A]: a low extraction turns onto its line by a laid way and then holds the line; a water drop's line is the way she comes
  through the point after her turn; attack runs and laid drop passes are followed with the eased turn, at the radius her new turn rate gives.
- **The Osprey** [A]: a turn of 28 degrees a second on its wings, eased over a second; its 12-cell circle stays. **The F-35B** [A]: circles of
  34, 50 and 75 cells, eased over 0.8 seconds; her 30 cells were tighter than a laid way allows at 20 degrees a second.
- **For the next aeroplane** [A]: `orbitRadiiCells`, `wingTurnDegreesPerSecond`, `turnEaseSeconds` and `straightClimbShare` in its flight
  properties; left out, it keeps the shared circle shares and eases over one second.
- **Saves** [code]: the way and the turn rate are saved; a save made in flight before this version has none, so the way is laid again from
  where she is, and a circle tighter than she can fly is widened.

**Slice `pf-s2`, PF7 to PF9 and PF12** (D'thorga Framework 0.968.0, D'thorga Vehicles 0.189.0; test row 3342). Not seen: the agent watched
none of it in the running game.

- **The rules** are in `WingFlightRule` too, with seven more rule tests: 200 made-up landings, each with her wheels down inside 0.8 cell and
  4 degrees of the strip's line, under a twentieth of her height, at her approach speed or under; each rolled the strip's length and stopped
  inside 0.3 cell and 2 degrees of its line; 0 to 2 go-rounds a landing.
- **The way in** [code]: the approach is one way, onto the strip's line where the final begins, and then straight down the final. Her height
  falls over the last 75 cells of that whole way, so on a final of 20 cells she is already coming down in her last turn.
- **What differs from the page** [A]:
  - **Too high is a reason to go round too.** A landing ordered from close to the final's start leaves too little way to come down over.
    Still more than 15 per cent of her height above where she should be inside 14 cells, she goes round, and comes back low.
  - **Six go-rounds in all end a landing**, as three for a blocked strip do, so a strip she can never line up with does not hold her for ever.
  - **On the strip her nose points a little toward its line** (6 degrees a cell aside, 5 at the most), so she stops on it and is not moved
    sideways as she is put down.
  - **A blocked strip is looked at inside 14 cells**, every half second, and once more as her wheels would touch.
- **Land here** [A]: for an aircraft that would land along a strip, the button opens the passes' placer with a landing (`PlacedLanding`). A
  strip faces one of four ways, so the rotate keys turn it a quarter and a drag is taken to the nearest. Before a way is chosen it faces the
  way that is clear and soonest flown. One that can hover keeps Vehicle Framework's own landing picker.
- **The Osprey** [A]: an approach of 30 cells (14 at the least) at 4.6 cells a second, down over 50. **The F-35B** [A]: 60 cells (28 at the
  least) at 9 cells a second, down over 100. Both are the C-27J's, scaled by their speed.
- **For the next aeroplane** [A]: `approachSpeedCellsPerSecond`, `approachCells`, `leastApproachCells` and `approachDescentCells`.
- **Saves** [code]: an aircraft saved on its way to a strip before this version has no final, so its approach is laid again. One saved in its
  landing roll, which then came down over the strip's first two-fifths, loses what height it has at its quickest and stops at the strip's end.

**Slice `pf-s3`, PF11** (D'thorga Framework 0.969.0; test row 3343). Not seen: the agent watched none of it in the running game, and how
it looks is the owner's to judge.

- **The rules** are in `WingFlightRule` too, with three more rule tests: her lean follows her turn a share of the gap at a time and never
  jumps; her picture's width is the lean's cosine; and over 200 made-up poses a point on her nose moves by her growth alone, her wing tip
  by her growth and her lean, and her centre not at all.
- **The figures**: at her fastest turn she leans 35 degrees, so her picture is 82 per cent of its width across her nose's line **[A]**, the
  page's figure; the lean closes three times its gap a second **[A]**, the page's too; at her flying height she is drawn 12 per cent larger
  **[O]**. The C-27J on her 28-cell circle turns at about five sixths of her fastest, so she is drawn at about 87 per cent there.
- **Who leans, who grows** [A]: any aircraft leans while it flies on its wings (the owner's "while it cannot hover"), and comes level the
  same way when it can hover again. Only one whose Def flies on wings grows (the C-27J, the F-35B): the Osprey would change size as it
  went from wings to a hover, and the owner's helicopters stay as they are.
- **How it is drawn** [code]: Vehicle Framework draws a body, an overlay and a gun each as a mesh at a place and an angle, with no size
  to give. Each of those three draws now ends in `FlightLook.DrawMesh` (one transpiler, three methods), which is the game's own call unless
  one of our aircraft is being drawn leaning or grown; then every mesh is moved about her centre by the one look, so wings, propellers,
  nacelles and guns stay together. Her height in the layers is untouched. Her shadow narrows with her; it does not grow.
- **What is not leaned** [code]: the people drawn in open seats, a gun's aiming lines, and an overlay whose picture is not Vehicle
  Framework's own kind. Not checked: whether any aircraft of ours draws such a seat.
- **Another mod on the same draw** [S]: Rimarrow: Search & Rescue puts a prefix on the overlay's draw that may skip it for its own
  rotors; ours changes one call inside the original, so the two do not meet.
- **For the next aeroplane** [A]: `leanDegrees` (35; 0 for none) and `growShare` (left out: 0.12 on wings, 0 for one that hovers).
- **Saves** [code]: nothing new is saved. Her lean is worked out again, from level, after a load.

**Slice `pf-s4`, PF13** (D'thorga Framework 0.986.0; test rows 3487 to 3492). Not seen: the agent watched none of it in the running game.

- **The rule** is `StripQueueRule` (the vehicle part's `Rules/`), game-free, with 15 rule tests. One flies 300 made-up sets of two to six
  landings: never two on the strip, never two given their turn, and everybody comes down. Of any two aircraft exactly one goes first, so
  nobody waits for somebody who waits for them.
- **The order** [O for Mayday, fuel and asking; A for the first and third]: whoever is on the strip; one coming down on it with no engine; one given
  its turn and already on its straight approach; one low on fuel; the rest as they asked.
- **"Has called Mayday" is read as "is coming down with no engine"** [A]. Airmanship calls one when every engine is out [code], and over a map such
  an aircraft always glides down at once, so it can never wait. Going first therefore means that the strip its way down crosses is
  busy for everybody else, one on its straight approach included. It holds without a radio, and for anybody's aircraft. A **Pan-Pan**, some engines
  out, gives no place of its own.
- **When she looks** [A]: she flies her whole way in, and asks where her straight approach begins. Told to wait, she circles beside her course
  there, so she is near when her turn comes; then her way in is laid afresh. On the straight approach she looks again every half second.
- **A go-round keeps her place** [A]. It is still spent on being out of line, too high or blocked by something parked.
- **A strip in use can be ordered** [A]: **Land here** and coming home take a strip that somebody is landing on or has just landed on, and
  the picture says which number she would be. Before, it was refused as blocked.
- **Two strips that cross count as one** [code]: what matters is whether the ground of the two landings overlaps.
- **Enemies** [A]: raiders' aeroplanes, a seller's and a visitor's keep the same turns. An enemy gives ours no place by fuel or by asking, and
  is given none; both still see who is on the strip and who is on a straight approach. A raiders' aeroplane that waits no longer counts as one that
  cannot land and goes home.
- **Helicopters do not queue** [A]: one that can hover comes down beside. While it settles on the strip, aeroplanes wait for it.
- **Found on the way, and fixed**:
  - an aircraft flying over ground counted as standing on it [code], so one circling over a strip blocked it, or wrecked one coming down
    beneath. A circling queue would have blocked itself;
  - **Hold** did not end a landing [code]: a helicopter told to hold on its way came down where it stopped, and was then put on the
    spot it had first been sent to.
- **Saves** [code]: when she asked, her turn, that she waits and that she is low on fuel are saved. One saved on her way in before this version asks as
  she next looks.

## Sources

- potemkinvillager, Transport Aircraft: C-130 Hercules (Workshop 3852203901, with its C-295) and Supplemental Framework for VTOL Vehicle
  (3850384375): their behaviour, in our own words. No endorsement is implied.
- L. E. Dubins, "On Curves of Minimal Length with a Constraint on Average Curvature", *American Journal of Mathematics* 79 (1957): the
  shortest path at a bounded turn, already used by our attack runs.

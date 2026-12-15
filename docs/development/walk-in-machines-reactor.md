# Walk-in machines, and our reactor as a land power station (15 Dec 2026)

**Status (15 Dec 2026):** design, with two of its game-free rules built in D'thorga Framework 0.711.0 (decay heat, WR3, and the xenon
wait, WR4: `DecayHeatRule`, `XenonRule`, with tests). **Nothing a player sees exists, and building the rest waits for the owner's go**
and their answers to the cards below. It is the second slice of [the strategic submarine](strategic-submarine.md#the-order-of-slices),
after [rooms that close](rooms-that-close.md), and stands on land by itself: the hub's "every part is first a thing on land".

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today
(`scripts/query-code.py`), **[S]** a published source, named beside it, **[I]** the agent's inference, **[unverified]** from memory,
to be checked against a source before release.

**Where it came from:** the hub's rows SB18 (walk-in machines, the owner's idea) and SB25 (our own reactor), and the order of slices'
"Walk-in machines, and our reactor as a land power station". The owner's card on SB25: **"Routine work is done at the hatch, by sums;
the room is for large repairs and accidents"** [O]. The session that wrote this chose this slice over "the bridges between rooms"
(watch bill, trunk, bus), the hub's other next slice, because the bridges need a host with two rooms and none exists yet (the large
workboat is not built) [A].

## Read this first (gotchas)

- **A walk-in machine is not a room that closes.** Its inside is laid out fresh from its Def each time someone goes in and removed
  when the last one leaves; nothing inside is saved, because its state lives on [the shared machine model](machine-systems.md) (SB18).
  Rooms that close keep a ledger because players build in them; nobody builds inside a machine.
- **The cabin's layout code lives in the Vehicle Framework tie-in** (`CabinLayoutRule`, `GenStep_PhobosVehicleCabin`, the cabin map's
  Defs), and a reactor on land must work without Vehicle Framework. So the first step moves the layout rule and the inside's map
  Defs into D'thorga Framework's core, names and saved keys kept, as the machine model's slice 1 did (Framework 0.625.0) [A].
- **The owner plays with Dubs Rimatomics** (`owner-mod-list.md`), a whole reactor mod. Ours must not be a worse copy of it: the
  question of what ours is for beside it is card `wr-rimatomics`.
- **Decay heat is the physics that matters most** [S: the Way–Wigner approximation, below]. A reactor shut down still makes about
  1 % of its power an hour later and about 0.4 % a day later, so losing cooling after a shutdown is the real danger, not the
  shutdown itself. Everything a player must do about the plant follows from that.
- **The xenon wait is real** [S: the iodine-135 and xenon-135 decay chain]: a core shut down at high power may not start again for
  a day or more unless it holds enough reactivity in hand. The half-lives are standard data [unverified here]; how deep a given
  core's pit is, is authored [A].
- **Risk.** The hub grades faults as moderate (on) and losing the plant to an accident as high, **off at first** (the shared rule's
  risk grade, `external/phobos-modkit/rules/designs.md`). Nothing here changes that.
- **No figure for what a walk-in machine's inside costs to run.** It is a pocket map like the Osprey's cabin, whose recording (CB0)
  has not been made; it will be the first figure.

## The four questions, for the whole

| Question | Answer |
| --- | --- |
| What it lets the player do | Build a power station that runs for years without fuel, walk into a machine to repair it by hand, and live with what a reactor really asks: cooling that never stops, a wait after a shutdown, dose for whoever goes in |
| What it stops them doing | Treating a reactor as a battery: shutting it down and starting it at will, or leaving it uncooled |
| How it changes the way they play | A colony with a reactor plans around its cooling and its people's dose; a station far from home can feed towns ([power for far places](remote-power.md), RP6) |
| Who else notices | Raiders and factions that plan their attacks ([faction attacks](faction-attacks.md): a reactor is a prize), towns that buy its power, the colony's doctor, and the submarine later, whose plant it becomes |

## The rows

Each row answers the four questions: **Lets · Stops · Changes · Who notices**.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| WR1 | **A walk-in machine** (SB18) [O for the idea; A the rest] | A machine Def of ours may name an inside: rows of cells as the cabin's (`S` seat, `.` floor, `E` way out, and new marks for work points). Going in lays it out as a pocket map, its source the machine's map; the last one out removes it and sets down anything dropped there outside the machine, as the cabin does today [C: `VehicleCabins.Close`] | **Lets** work inside a machine be seen: who stands where, for how long. **Stops** nothing: the machine runs the same, opened or not. **Noticed by** dose (WR7), repairs | Per machine: an open inside costs a map, unmeasured |
| WR2 | **One layout rule for cabins and machines** [A] | `CabinLayoutRule` and the inside's map and biome Defs move into the core, with their names and keys kept, so a building without Vehicle Framework can have an inside | **Lets** buildings and vehicles share one way of laying out an inside. **Noticed by** nobody: no change a player sees | None |
| WR3 | **Decay heat** [S; built as a rule] | After a shutdown the core goes on making heat, by the Way–Wigner approximation (K. Way and E. P. Wigner, Physical Review 73, 1318, 1948): the share of running power left `t` seconds after shutdown, after `T` seconds of running, is `0.0622 (t^-0.2 - (t + T)^-0.2)` [coefficient as commonly quoted; unverified]. After a year at power: about 3.7 % at ten seconds, 1 % at an hour, 0.44 % at a day, 0.24 % at a week [sum: `DecayHeatRule`'s tests]. That heat goes into the machine model's heat (MH1 to MH8 of [machine systems](machine-systems.md)), where cooling must carry it | **Lets** a shutdown be a real event. **Stops** a reactor being safe the moment it stops. **Changes** what a power cut means: the cooling pumps need power too (WR6). **Noticed by** the cooling, the core's temperature | None by itself; WR8 is what it can do |
| WR4 | **The xenon wait** [S for the chain; A for each core's figures; built as a rule] | Shut down, a core's xenon-135 rises for some hours as its iodine-135 decays, then falls. A core may start again only while xenon is below what it can overcome: at once, or after the pit. With iodine about 8.7 times xenon at shutdown (a high-flux core) [A: worked from textbook yields and cross-sections, unverified], the pit peaks about ten hours on at about four times its running level, and a core that can overcome 1.5 times waits more than a day [sum: `XenonRule`'s tests] | **Lets** "a wait before it will start again" (SB25) come from physics, not a timer. **Stops** a reactor started and stopped at whim. **Changes** when a player dares to shut it down. **Noticed by** the machine's tab: "may start again in N hours", shown at the shutdown order before it is given | None |
| WR5 | **A core that outlasts the colony** [A, from the hub] | No refuelling job: the core is built in and lasts for decades, as real naval cores are said to [S: 30 to 40 years, the hub's source]. What wears is the plant around it: pumps, seals, the turbine, by the machine model's wear | **Lets** the reactor be a station, not a chore. **Stops** nothing. **Noticed by** repairs. Card `wr-core-life` | None |
| WR6 | **Cooling that never stops** [A] | The core's heat leaves through a cooling loop of the machine model, to the air through a cooling tower, or to water through a pipe network where one is present. The pumps draw power; without them only natural circulation carries a share [A: authored]. **The shutdown order keeps the pumps running**, and says so. Card `wr-cooling-on-land` | **Lets** the station stand inland. **Stops** a reactor built with no way to shed heat: it is refused at placement with the reason. **Noticed by** the power net, the water network, the room's temperature | Low |
| WR7 | **Dose inside, by time, distance and shielding** [A] | Inside the machine (WR1) a person takes dose from the core by the hour, falling with distance and with shielding, into [our dose model](systems/medical-radiation.md). While it runs nobody may go in, as on real boats [S: the hub]; shut down, the dose falls with the decay heat's share (WR3) [I: the same fission products give both, to a first approximation] | **Lets** a repair be planned: who, when, how long. **Stops** a careless walk in. **Noticed by** the doctor, the Geiger click | Moderate, on: the dose model's stages |
| WR8 | **What a reactor can do to the colony** [A; S for the kinds] | Cooling lost long enough heats the core by stages, each with a warning and a way out: hot, damaged (dose rises inside and around), and, with the high-risk setting on, a release: contamination around it through [our fallout](systems/medical-radiation.md#fallout-of-ours). No explosion bigger than the steam's own [A]. Card `wr-accident-scale` | **Lets** an accident be play: the chain can be stopped at each stage. **Stops** a reactor being free of risk. **Noticed by** the whole colony, and towns downwind | **High, off at first** (the hub) for the release; the stages before it moderate, on |
| WR9 | **Work at the hatch, by sums** [O, by card] | Routine work (a pump's seals, a filter, a reading) is done at the machine's hatch as a job with a duration, by the machine model's own repair work, and needs no inside. The inside opens for large repairs and accidents | **Lets** the reactor cost no map most of its life. **Noticed by** the work tab | None |
| WR10 | **Many hands** [the shared rule] | Repairs inside and at the hatch take several people at once where there is room, through `ResumableWork` and `ManyHandsRule`; the inside's work points say how many | **Lets** a repair team share the dose. **Noticed by** the work tab | None |
| WR11 | **A power station that earns** [A, from RP6] | Its watts feed the colony's net, and through [power for far places](remote-power.md) a far home or a town that buys them by contract | **Lets** a reactor pay. **Noticed by** the towns that buy, and miss it when it is cut | Low |
| WR12 | **A prize for raiders** [I, for faction attacks] | A running reactor is wealth and power a faction may want: [faction attacks](faction-attacks.md) can read it as a reason to raid, as it reads other prizes. Raiders never fire into a core in that design [A] | **Lets** a reactor change who comes. **Noticed by** the factions | Low |
| WR13 | **What it is built from** [A, the parts bill rule] | A parts bill by role (`PhobosBillDef`): pressure vessel, core, control rods, pumps, heat exchanger, turbine, shielding. Intermediate parts made at our benches rather than a raw cost; another mod's part fills a role where it suits | **Lets** a reactor be a project, not a purchase. **Noticed by** the research tree and the benches | None |
| WR14 | **Another faction's reactor** [A] | A town's power station may be a reactor of ours: it is a machine with sums like the rest of the living world, never a map unless the player's people go there | **Lets** a town's lights depend on its reactor. **Noticed by** the town's pane | None |

## The game-free rules, built 15 Dec 2026 (Framework 0.711.0)

| Rule | What it answers | Where |
| --- | --- | --- |
| `DecayHeatRule` | The share of running power a core still makes some time after shutdown (`ShareAfterHours`), its watts, and the hours until it falls below a share (`HoursUntilBelow`) | `src/PhobosFramework/Rules/DecayHeatRule.cs`, `tests/PhobosFramework.Rules.Tests/DecayHeatRuleTests.cs` |
| `XenonRule` | Xenon some hours after shutdown as a multiple of its running level (`Xenon`), when it peaks (`Peak`), and when a core holding some reactivity in hand may start again (`RestartWindow`) | `src/PhobosFramework/Rules/XenonRule.cs`, `tests/PhobosFramework.Rules.Tests/XenonRuleTests.cs` |

**Figures in them, and their standing**:

| Figure | Value | Standing |
| --- | --- | --- |
| Way–Wigner coefficient | 0.0622 | As commonly quoted from Way and Wigner (1948) [unverified: check the paper] |
| Way–Wigner exponent | −0.2 | The same |
| Earliest time read | 10 seconds | [A]: the fit is poor sooner; held at its ten-second figure |
| Iodine-135 half-life | 6.57 hours | Standard nuclear data [unverified here] |
| Xenon-135 half-life | 9.14 hours | Standard nuclear data [unverified here] |
| Iodine over xenon at shutdown, high flux | about 8.7 | [sum, unverified inputs]: from fission yields of iodine-135 about 6.4 % and xenon-135 about 0.24 %, xenon's absorption cross-section about 2.65 million barns, at a flux of 10^14 neutrons a square centimetre a second. **Each reactor of ours sets its own** in its Def [A] |
| What a core holds in hand | per reactor, in multiples of its running xenon | [A]: authored per Def, a balance figure |

**Not modelled, stated** [A]: xenon burn-out on a restart (a core that starts during the pit burns it away faster than it decays),
xenon oscillations in a large core, samarium-149, and how deep the pit is at partial power. Each could come later if the game gains
from it; none is needed for the wait.

## The order of work [A, for the owner to revise]

| Step | What | Needs |
| --- | --- | --- |
| 1 | The two rules (WR3, WR4) | Built |
| 2 | Move the layout rule and the inside's Defs into the core (WR2), names and keys kept | Nothing a player sees; a hand-off reads the cabin's code first |
| 3 | The walk-in machine comp (WR1), proved on an existing machine of ours with an inside worth seeing | Card `wr-first-inside`; the cabin's recording (CB0) for the cost of an open inside |
| 4 | The reactor as a machine of the shared model: heat, cooling loop, decay heat, xenon, the shutdown order and the start order with their reasons (WR3 to WR6, WR9) | Cards `wr-rimatomics`, `wr-cooling-on-land`, `wr-core-life`; the machine model's heat (MH) as built |
| 5 | Dose inside and around (WR7), the accident's stages (WR8) with their settings | Card `wr-accident-scale` |
| 6 | The parts bill and research (WR13), the far station (WR11), the prize (WR12), other factions' reactors (WR14) | Steps 4 and 5 |

## The cards

Each card is in `config/decisions.json`, with every option offered and the agent's lean.

| Card | The question | Lean |
| --- | --- | --- |
| `wr-go` | May this slice be built, and in this order? | Steps 2 and 3 first, the reactor after |
| `wr-first-inside` | Which machine gets the first inside? | The reactor itself, shut down, as a mock-up |
| `wr-rimatomics` | What is our reactor for beside Rimatomics? | Both offered; ours is the small, sealed kind |
| `wr-cooling-on-land` | How does a land reactor shed its heat? | A cooling tower, and water where a network is |
| `wr-core-life` | Does the core ever need refuelling? | Never, as the hub says |
| `wr-accident-scale` | How far can an accident go? | Stages up to a release, the release off at first |

## Saves and removal

- **Nothing is saved by steps 1 and 2.** A walk-in machine's inside saves nothing either (WR1); its state is on the machine.
- **The reactor's state** (heat, xenon, wear, hours run) is the machine model's, saved on the machine with `Phobos`-prefixed keys.
- **Removing the mod with a reactor built** leaves what any removed building leaves; the README will say to shut it down and let it
  cool first, when the reactor exists.

## Limits and unknowns

- What an open inside costs on the owner's list: unmeasured (CB0 first).
- Every figure marked unverified above is to be checked against its source before a release that shows it to players.
- Whether Rimatomics' own reactor can take our decay heat and xenon through a tie-in: not read (card `wr-rimatomics`).

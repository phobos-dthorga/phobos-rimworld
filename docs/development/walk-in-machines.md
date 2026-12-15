# Walk-in machines, and a generator hall of ours (15 Dec 2026)

**Status (15 Dec 2026):** design, nothing built. **The owner's go of 15 Dec 2026**: the layout code moves first, then a machine
gets the first inside, and that machine is **a new generator building of ours** (no large generator of ours exists: our power
buildings are the radioisotope generators, and the Busbar generator set is a truck). **There is no reactor of ours** (the owner,
15 Dec 2026: "nuclear power in the modding community for Rimworld is already well accounted for. RTGs, not so much though"): the
rows for a reactor are dropped, and the two rules written for it (`DecayHeatRule`, `XenonRule`, Framework 0.711.0) were taken out
again in Framework 0.712.0. Three cards wait: `wi-generator-fuel`, `wi-generator-size`, `wi-generator-name`. It is the second slice
of [the strategic submarine](strategic-submarine.md#the-order-of-slices), after [rooms that close](rooms-that-close.md), and stands
on land by itself. Before 15 Dec this record was "walk-in machines, and our reactor as a land power station"
(`walk-in-machines-reactor.md`).

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today
(`scripts/query-code.py`), **[S]** a published source, named beside it, **[I]** the agent's inference.

**Where it came from:** the hub's row SB18 (walk-in machines, the owner's idea) and the order of slices. The owner's card on the
plant's room: **"Routine work is done at the hatch, by sums; the room is for large repairs and accidents"** [O], kept here for every
walk-in machine.

## Read this first (gotchas)

- **No reactor of ours, anywhere** [O, 15 Dec 2026]. Rimatomics and the other nuclear mods cover it. The submarine's plant room
  holds whatever plant the player builds there (SB21, SB26 of the hub): a Rimatomics reactor, chemfuel generators, our
  radioisotope generators. **RTGs stay ours** [O].
- **A walk-in machine is not a room that closes.** Its inside is laid out fresh from its Def each time someone goes in and removed
  when the last one leaves; nothing inside is saved, because its state lives on [the shared machine model](machine-systems.md) (SB18).
  Rooms that close keep a ledger because players build in them; nobody builds inside a machine.
- **The cabin's layout code lives in the Vehicle Framework tie-in** (`CabinLayoutRule`, `GenStep_PhobosVehicleCabin`, the cabin map's
  Defs), and a building must work without Vehicle Framework. So the first step moves the layout rule and the inside's map Defs into
  D'thorga Framework's core, names and saved keys kept, as the machine model's slice 1 did (Framework 0.625.0) [A].
- **The generator hall is a new machine before it is a walk-in one.** It needs Defs, its own pictures (the art rules: no stand-ins),
  a parts bill and research before anyone walks into it.
- **No figure for what an open inside costs to run.** It is a pocket map like the Osprey's cabin, whose recording (CB0) has not been
  made; it will be the first figure.

## The four questions, for the whole

| Question | Answer |
| --- | --- |
| What it lets the player do | Build a large generator hall that feeds the colony, and walk into it to repair it by hand when it breaks badly |
| What it stops them doing | Treating a large plant's big repair as a click: a cracked crankshaft takes a team inside for hours |
| How it changes the way they play | A colony's power rests on one large machine that wants fuel, cooling and care, not on many small ones |
| Who else notices | The radio (a big engine makes noise: [machine noise](radio-machine-noise.md)), raiders who want the colony dark, towns that buy its power ([power for far places](remote-power.md)) |

## The rows

Each row answers the four questions: **Lets · Stops · Changes · Who notices**.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| WR1 | **A walk-in machine** (SB18) [O for the idea; A the rest] | A machine Def of ours may name an inside: rows of cells as the cabin's (`S` seat, `.` floor, `E` way out, and new marks for work points). Going in lays it out as a pocket map, its source the machine's map; the last one out removes it and sets down anything dropped there outside the machine, as the cabin does today [C: `VehicleCabins.Close`] | **Lets** work inside a machine be seen: who stands where, for how long. **Stops** nothing: the machine runs the same, opened or not. **Noticed by** repairs | Per machine: an open inside costs a map, unmeasured |
| WR2 | **One layout rule for cabins and machines** [A] | `CabinLayoutRule` and the inside's map and biome Defs move into the core, with their names and keys kept, so a building without Vehicle Framework can have an inside | **Lets** buildings and vehicles share one way of laying out an inside. **Noticed by** nobody: no change a player sees | None |
| WR9 | **Work at the hatch, by sums** [O, by card] | Routine work (a filter, an oil change, a reading) is done at the machine's hatch as a job with a duration, by the machine model's own repair work, and needs no inside. The inside opens for large repairs | **Lets** the machine cost no map most of its life. **Noticed by** the work tab | None |
| WR10 | **Many hands** [the shared rule] | Repairs inside and at the hatch take several people at once where there is room, through `ResumableWork` and `ManyHandsRule`; the inside's work points say how many | **Lets** a repair team share a long job. **Noticed by** the work tab | None |
| WR15 | **The generator hall** [O for the building; A the rest] | A large building of ours: an engine and alternator in a hall, a machine of [the shared model](machine-systems.md) with its systems (fuel, cooling, lubrication, the alternator, the governor), each wearing and failing by the model's own rules. Its fuel and size are cards (`wi-generator-fuel`, `wi-generator-size`) | **Lets** a colony run on one large plant. **Stops** nothing. **Changes** where power comes from mid-game. **Noticed by** the power net, the radio's noise | Low |
| WR16 | **Its inside** [A] | The hall's inside: the engine's flank, the alternator's end, the switch panel, as work points. **Large repairs only** (WR9): a failed main bearing, a cracked head, the alternator's windings. A person inside a running hall is loud: hearing, as our noise rules say | **Lets** the first walk-in inside be one worth walking into. **Noticed by** the repair team | Low |
| WR17 | **How it is fed** [A] | By the game's own refuelling (`CompRefuelable`), so haulers carry its fuel; where a pipe mod is installed, a pipe joint may feed it instead, as in [rooms that close, RL14](rooms-that-close.md#the-rows) | **Lets** it run unattended between deliveries. **Noticed by** haulers, the pipe network | None |
| WR18 | **How it sheds heat** [A] | Into its own room's air through its radiator, as the game's temperature does, so a hall in a closed room heats it; a cooler or vent takes it away | **Lets** the player see why a hall needs space. **Noticed by** the room's temperature | None |
| WR19 | **What it is built from** [A, the parts bill rule] | A parts bill by role (`PhobosBillDef`): engine block, crankshaft, alternator, radiator, governor. Intermediate parts made at our benches rather than a raw cost; another mod's part fills a role where it suits | **Lets** a hall be a project, not a purchase. **Noticed by** the research tree and the benches | None |

**Dropped with the reactor** [O, 15 Dec 2026]: WR3 (decay heat), WR4 (the xenon wait), WR5 (a core that outlasts the colony), WR6
(a reactor's cooling), WR7 (dose inside), WR8 (an accident), WR11 to WR14 (a reactor that earns, a prize for raiders, its parts,
another faction's reactor). Their numbers are not reused.

## The order of work [A, for the owner to revise]

| Step | What | Needs |
| --- | --- | --- |
| 1 | Move the layout rule and the inside's Defs into the core (WR2), names and keys kept | Nothing a player sees; a hand-off reads the cabin's code first |
| 2 | The generator hall as a machine of the shared model (WR15, WR17 to WR19), with its own pictures | Cards `wi-generator-fuel`, `wi-generator-size`, `wi-generator-name`; the art rules |
| 3 | The walk-in machine comp (WR1), proved on the hall (WR16), with work at the hatch (WR9) and many hands (WR10) | The cabin's recording (CB0) for the cost of an open inside |

## The cards

Each card is in `config/decisions.json`, with every option offered and the agent's lean.

| Card | The question | Lean |
| --- | --- | --- |
| `wi-generator-fuel` | What does the hall burn? | Chemfuel, with a wood-gas tune later |
| `wi-generator-size` | How large is it, and how much does it make? | One hall of about 5,000 W: above the game's geothermal plant (3,600 W) and five of its chemfuel generators (1,000 W each) [C: the Defs as patched] |
| `wi-generator-name` | What do players see it called? | "Generator hall" |

## Saves and removal

- **Nothing is saved by step 1.** A walk-in machine's inside saves nothing either (WR1); its state is on the machine.
- **The hall's state** (fuel, wear, hours run) is the machine model's, saved on the machine with `Phobos`-prefixed keys.
- **Removing the mod with a hall built** leaves what any removed building leaves.

## Limits and unknowns

- What an open inside costs on the owner's list: unmeasured (CB0 first).
- How the hall's power compares with other mods' generators on the owner's list: to be read with `scripts/query-defs.py` when its
  size card is answered.

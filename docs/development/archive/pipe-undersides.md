# One pipe model for vehicles and buildings

**Status (18 Dec 2026):** slices 1 to 4 are built (D'thorga Framework 0.775.0 to 0.777.2, D'thorga Vehicles 0.165.0, D'thorga
Chemistry 0.22.0 and 0.23.0). A works machine takes up the pipe it stands on, its footprint counts as its own pipe, and pieces of one kind
replace each other; the rules for both hosts live in `UndersideRule`, with tests and four code guards (card `pu-one-rule`); a parked
tanker set to chemfuel fills from and empties into our chemfuel pipe (card `pu-vehicles-our-pipes`); an older save's pipes under
machines are taken up once (card `pu-old-pipes`, Framework 0.777.1); and a network first worked out while the map is drawn redraws at
the next frame (slice 4, Framework 0.777.2).

From the owner's report and proposal of 18 Dec 2026: "Building atop of pipes with a manufactory does not displace said pipes nor join
to them", "we should perhaps be taking inspiration from our vehicle code", and "I therefore propose a unified code model for both
vehicles and buildings when it comes to pipes ... There were some hard-earned lessons with pipes and our vehicles, and I really do not
want to go through it all over again."

## Gotchas first

- **A building clears its ground and a vehicle does not.** A works machine takes up the pipes it uses beneath it as building starts,
  as the game's power buildings take up conduits. A parked vehicle never removes a pipe the player built, because it leaves again.
  This one difference is on purpose. The rest of the model is shared.
- **Our own pipes and other mods' pipes work differently underneath.** Other mods' networks (Dubs Bad Hygiene, Vanilla Expanded,
  Rimefeller, the game's power) only know pieces, so we lay real hidden pieces for them (`PipeUnderlay`). Our own gas, liquid and
  heated pipes treat a footprint as joined, with no pieces (`MapComponent_PhobosPipes`). Both follow the same rules below.
- **Old saves' pipes under machines are taken up once** (Framework 0.777.1; the owner's card `pu-old-pipes`, "Take them up once, at
  the next load: Only for buildings though, not for vehicles of any kind"). At the first moment a save plays, each map's pipes of each kind
  under a machine that uses that kind go, as a machine built today takes them; what each gives back is left beside its machine, one message
  says how many, and the save remembers it is done. Pipes under vehicles are never touched.

## What the owner's save showed (seen, not guessed)

Read from the save PG4 with `query-save.py`, 18 Dec 2026:

- **A cryogenic air plant at (227, 198) stands on a liquid line.** The line ran along row 198 to the cold spheres, and the plant was
  built over it, with a stub at (227, 197). All four pieces were still under the plant. Nothing in the game said a machine takes up
  a pipe: its wipe rule (`GenSpawn.SpawningWipes`) knows only power buildings over conduits, edifices over edifices, and pieces that
  share a replace tag.
- **Two gas valves share their cells with gas pipes**, at (203, 187) and (203, 193). Placing checked only built pieces, so a valve plan
  and a pipe plan could wait on one cell, and both got built. The network kept one piece a cell, the last one added at a load, so
  the valve could count for nothing.
- Read from the code: with a pipe left under a machine, the run joins the machine's far sides past the machine. For a machine with one
  good on that pipe it still joins by its edges. For a machine with two goods on one kind of pipe (the launch silo, the still), the
  goods would meet under it.

## The lessons the vehicles paid for

Each lesson, where it was learnt, and how buildings follow it now.

| Lesson | Learnt | Buildings now |
| --- | --- | --- |
| Lay the network's **hidden** piece, never the visible one | Framework 0.108.1, after 0.107.0 and 0.108.0 laid visible ones | Our own pipes lay no piece at all; other mods' get hidden ones (`CompPhobosPipeUnderlay`) |
| **Laid pieces refund nothing**, or every stop makes steel from nothing | 0.108.1 (`PipeUnderlay.LaidByUs`) | Same class, shared |
| **Never lay where a piece already is** | 0.108.x, and Dubs' "More than 1 pipe comp in the same cell" | Our pipes: one piece a cell, and pieces of one kind replace each other (0.775.0) |
| **Nobody lays the network over the host's own** | 17 Nov 2026, a conduit over a vehicle's wiring | A pipe is refused under a machine that has its own (0.775.0) |
| **Every edge cell joins**, nothing marks where | 9 Nov 2026 for vehicles; 17 Dec 2026 for machines (0.760.0) | Same |
| **What is derived is worked out after a load, never during it** | 0.107.0's loading fault orphaned every piece | Our network is derived and built lazily; where it is first built from the map's drawing, it redraws at the next frame (slice 4, 0.777.2) |
| **Only what stands on the ground blocks** setting up | 0.270.1, a trailer over underground pipes (`BuildOver`) | Shared: `BuildOver` asks the game's wipe rule, which now includes ours |
| **Take your pipes with you** when you move | Recovery tow and winch | Buildings don't move; a reinstalled machine clears its new ground as it is built |

## The shared model (design)

Agent's design, for the owner to revise. One idea, the **underside**: anything with a footprint can say, for each network, that its
footprint *is* that network. Everything else follows from a short list of rules, kept once.

```mermaid
flowchart TD
  H[Host: a building or a vehicle, with its footprint] --> U[Underside, one per network]
  U --> R[UndersideRule: the shared rules, game-free]
  U --> A{Which network?}
  A -->|Ours: gas, liquid, heated| V[Footprint counts as joined; no pieces]
  A -->|Another mod's, or power| P[PipeUnderlay lays hidden pieces]
  R --> B[Building: clears its pipes as it is built]
  R --> W[Vehicle: never removes the player's; lays and takes up its own]
```

The rules, the same for both:

1. Every edge cell joins whatever pipe of the network is beside it.
2. Nothing of the network is laid by a player inside a host's footprint while the host owns it there.
3. One piece of a network per cell; a second is refused or replaces the first.
4. Pieces we lay are hidden and refund nothing.
5. Everything derived is worked out after a load, at the first look, never while the map loads or draws.
6. A building that owns a network beneath it carries it through from side to side, good by good. A loose piece left beneath it counts for
   nothing. (Until 0.852.1 the rule was the opposite; see slice 5.)

Where the two differ, and why:

| | Building | Vehicle |
| --- | --- | --- |
| A player's pipe already beneath it | Taken up as it is built, with the refund taking apart gives (the game's way for conduits) | Kept, and counted as part of its run; never removed |
| When the underside exists | Always, for its always-open ports | While parked with its engine off, or set up |
| Ports that need an upgrade | Join once fitted; a pipe already beneath is then ignored, not taken up | Not used |

## Slices

1. **Built, 0.775.0**: machines take up the pipes they use as building starts (a postfix on `GenSpawn.SpawningWipes`, `PipeUndersides`);
   the network ignores pieces under a machine's footprint; a pipe can't be laid there; our pipes carry a replace tag per kind; a valve
   on a pipe's cell counts.
2. **Built, 0.777.0: vehicles join our own pipes** (the owner's card `pu-vehicles-our-pipes`, "Yes, for vehicles with a tank that can
   hold the good"). A tank load names `Port_PhobosPipe` with its good, so only a tank set to that load meets the pipe; it moves only when
   the tank's pump runs, by the load's kilograms to one unit (`PipeDrawRule`, with tests), as with Rimefeller's pipeline. The fuel bowser
   and the bulk tanker's chemfuel load name `PhobosLiquid_Chemfuel`, which now gives its cuts by mass (the same as the hatches').
   Agent's choices, for the owner to revise:
   - **No `VehiclePipes.ILink` after all.** The underside is virtual, so nothing is laid or taken up as the vehicle comes and goes; the
     port reads the network directly, and the vehicle's "parked for pipes" (`ParkedForPipes`) decides, as for its other pipes.
   - **A vehicle meets each run but joins no two runs through itself**: it is a tank on a hose, not a length of pipe, so two pipes ending
     at either side of a parked truck stay two runs.
   - **Only through a pipe**: a tank machine standing right against the truck, with no pipe between, does not pump with it.
   - **Liquids only, for now**: the port takes a gas too, but no tanker load of ours carries one of our pipe gases yet (the oxygen load is
     Vanilla Gravship Expanded's own net), so none names one.
3. **Built, 0.776.0: the rules in one place** (the owner's card `pu-one-rule`, "Yes, as the next pipe slice"): `UndersideRule` in the
   Framework's `Rules/`, game-free, with tests (`UndersideRuleTests`), read by `PipeUnderlay`, `PipeUndersides`, `MapComponent_PhobosPipes`,
   both pipe place workers and the refund patch; `UnderlayRule` only forwards to it now. Four code guards (`underside-` in
   `config/code-guards.json`) refuse a second copy of the wipe patch, the refund, the valve choice and the piece-beneath check. Rule 5
   had no function until slice 4 gave it two.
- **Built, 0.777.1: the old pipes** (card `pu-old-pipes`). `MapComponent_PhobosPipes.TakeUpOldPipes`, asked through
  `UndersideRule.TakesUpOldPiece`, with the game's own refund for taking a piece apart (`GenLeaving.DoLeavingsFor`) placed beside the machine.
  Only always-open ports count (`PipeUndersides.Owns`), as for a machine built today. Saved per map and kind as `PhobosOldPipesTakenUp`.
4. **Built, 0.777.2: the load-time drawing fault.** At the owner's load of 18 Dec 2026 the pipes' network was first built while the map
   was being drawn, and a pipe changing colour then asked the map to redraw too early ("Exception printing PhobosChemistry_LiquidPipe
   ... at MapDrawer.MapMeshDirty"). One red error at load, and nothing lost; it is rule 5's lesson again. Seen, not guessed: the stack in
   the owner's `Player-prev.log` (02:39:50) runs from Loading Progress's `RegenerateMapEverythingNow`, through a liquid pipe's
   `Graphic_PhobosGasPipe.ShouldLinkWith`, to `MapComponent_PhobosPipes.Joined`, the first `Build`, `Building_PhobosGasPipe.Carry` and
   `Notify_ColorChanged`. The game's `MapDrawer.RegenerateEverythingNow` makes the map's sections one at a time, so `MapMeshDirty` met a
   section not yet made (`SectionAt` gave null). Agent's fix, for the owner to revise:
   - **Only a build asked by the drawing waits** (`Joined` builds through `BuildWhileDrawing`); a build at any other moment redraws at once,
     as before. `UndersideRule.RedrawsNow` and `RedrawsLeftOver` decide, with tests.
   - **What waits is redrawn at the next `MapComponentUpdate`**, which the game runs only once no long event is going (`Root_Play.Update`), so
     the drawing is over by then: each pipe whose colour changed, still on the map, and each cell beside a machine's edge.
   - Test row 2714; the seen-in-play key `framework.pipe-redrawn-later`.
5. **Built, 0.852.1: a run passes through a building** (the owner's report of 22 Dec 2026: nine launch silos piped one to the next, of which
   only the first ever filled; "It is absolutely a flaw in our design"). The owner's rule of 9 Nov 2026 already asked for it: "a pipe
   touching any side connects and a run passes through". Rule 6 said the opposite because a machine with two goods on one kind of pipe
   would have had them meet under it; since 0.805.0 each good has a layer of its own, so they cannot.
   - **Seen in the save PG7, not guessed**: the kerosene line joined a tank and silo 1, the oxygen line a sphere and silo 1, and the game's
     log said "2 machines" for each. The other silos' tanks held the same amounts in four saves over six days. The drawing under a
     selected silo ran from side to side all the while, so the game showed a join that was not there.
   - `PipeNetRule.Runs` takes the machine each port is on and joins the runs that meet one machine; `UndersideRule.PassesThrough` decides
     for whom. Nothing is saved, so an older save's pipes join by themselves at the first look.
   - Agent's choice, for the owner to revise: **not on the heated pipe**. A heated line keeps its own heat, and one cold length stops all of
     it, so a line laid new on the far side of a tank would have set a working one solid. An asphalt tank still takes from one line and
     gives to the next.
   - **A vehicle still joins no two runs through itself**, as slice 2 chose.
   - A machine whose pipe meets only its own edges now says it is not joined; before, a pipe lying along it counted as a join.
   - Test row 2967; the seen-in-play key `framework.pipe-through`.

A next game would need: its own wipe question (RimWorld's is `SpawningWipes`) and its own way to lay a hidden piece. The rules in
slice 3 are game-free.

# The computers kit, and heat for any machine (10 Dec 2026)

**Status (30 Dec 2026):** partly built. **Built:** the desktop, rack and parts, heat, the data cable, files and disk arrays, jobs
and shared work, research help, the persona core and the rogue core. **Not built:** fetching across the way out (CK18, CK28),
copies and tape (CK16), wireless (CK22 to CK27), signals work (CK31), culture (CK33 to CK35), server halls (CK38, CK39), heat for
older machines (MH7). **Waits on:** the owner's go.

The owner, 10 Dec 2026 [O]: **"I wish to create a unified computers and servers kit/framework that other modders can benefit from
too. At its very basic, it will tie-in closely with our radio framework and allow for downloads, uploads, transfers, storage,
CPU/GPU resources, RAM, other system components, a more localized network layer, heating/cooling, power usage, etc."**

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise; [C] read in code or Defs; [S] a figure
from a named source; [authored] a gameplay figure of ours; [unverified] from memory, to be checked against its source before it ships.

## Read this first

- **The kit uses the one systems model for vehicles and buildings wherever it makes sense** (the owner, 12 Dec 2026 [O]: "The
  computer (and server) kit we are building MUST make use of the unified, one systems model for vehicles and buildings wherever it
  makes appropriate sense to do so"; and of what was already built, "Can this be applied retroactively too?", answered yes). A
  computer is a machine on the model, never a model of its own: what the model already does (power drawn, heat, wear and its
  settings, stages, services, the log, the alert, the window, timing) the kit uses; what is only a computer's (slots, jobs, files,
  the network) stays the kit's. Piece by piece, and what it changes in the three rules built before the rule:
  [on the shared model](#on-the-one-systems-model-the-owners-rule-of-12-dec-2026).
- **The order of work, from 12 Dec 2026** [O, card "Rules first, then model"]: the game-free rules first (built, Framework 0.624.0);
  then the shared machine model's slices 1 and 2; then heat lands as MS13 and the desktop and server rack come with it, in the Radio
  Framework, with their pictures. **The hand-off for the machines is `.local/handoff/2026-12-12-computers-kit-machines.md`** (written
  12 Dec 2026, on the shared model); it replaces the one of 11 Dec 2026. **That older hand-off (`.local/handoff/2026-12-11-computers-kit-slice-5.md`) is out of date
  on one point**: it builds `CompPhobosMachineHeat` as a comp of its own, which the owner's card of 12 Dec 2026 replaced with a system
  of the shared model. Its other tasks stand.
- **A computer's watts are real watts; the game's are not.** The game's heater draws 175 W and heats like a real heater of about 2 kW,
  so heat is counted at a real watt's scale (MH1, the owner's card of 12 Dec 2026).
- **Before the first machines**, read [the sources note](../archive/computers-kit-sources.md): its rows marked "search excerpt" are not yet
  checked sources, and none of their figures is printed for players until its page is opened.
- **Nothing a player can build exists yet** [C]: no server, disk, processor, memory or local data network. What exists: the game-free
  rules above, the laptop (`LaptopDesks`, `CompPhobosCarriedBattery`), the radio terminal (a software radio's station), and
  [data over the radio](../archive/radio-data-links.md), where a file already has a size and a transfer a speed (DL1, DL2).
- **The owner's cards** [O]: the kit in D'thorga Framework, our machines in the Radio Framework; slots with fitted parts; all four
  uses plus culture "for a profit (or even cost)"; "cables, wireless, and power net, all with their advantages and disadvantages";
  a heat kit for any machine; one mock-up.
- **Every part's figure is authored.** They are sized against each other and against what is already shipped (a book is 24 MB, a
  lesson 60 MB, a data modem's top is 48 kbit/s, a microwave link tens of Mbit/s [C: the data links record]).
- **Nothing here runs every tick.** A machine's figures are worked out when a part is fitted, a job starts or ends, the room's
  temperature crosses a step, or power changes; a transfer and a job each keep "done so far, speed, last settled", as DL2 does.
- **Inside a colony, a cable is never the limit; the way out is** (a finding, from the figures below). A close look from a recon
  satellite (200 MB) crosses a cabled colony in seconds and takes hours to come down from orbit. Wireless and the power net can be
  the limit, which is their drawback and their interest.
- **Neighbours on the owner's mod list** [C: the Defs index]: Research Papers (`ResearchServer`), The Dead Man's Switch (server
  cores), Vanilla Furniture Expanded and its props (computers and server racks as furniture), Vanilla Gravship Expanded (a flight
  computer). None is a computers framework. Our Def names keep the `Phobos` prefix, so none clashes. **Each is a possible tie-in,
  never a dependency**; an author's furniture rack could carry our chassis part by a patch of ours, on the owner's word.

## On the one systems model (the owner's rule of 12 Dec 2026)

The owner [O]: **"MUST make use of the unified, one systems model for vehicles and buildings wherever it makes appropriate sense to
do so"**, and **retroactively too**. The model's own rule is the same in small: one shared model, "while each keep to the most
minimal, unique parts" ([machine-systems.md](../machines-and-chemistry/machine-systems.md), the owner's card of 11 Dec 2026). What the model has today [C, read
12 Dec 2026]: the core's `Machines/` folder (Framework 0.625.0), `IMachineHost` (MS3), the building comp `CompPhobosMachine` with
`PhobosBuildingSystemDef` (MS4, Framework 0.629.0), readings that wear (`QuantityWear`, Framework 0.627.0) scaled by the settings
"Parts of working machines wear" and "How fast they wear" (`MachineWear`), stages (`MachineStages`), a builder's service
(`MachineService`), one log (`MachineLog`), `Effect_PushHeat` and `Effect_WorkSpeed`. Still to come in slice 2 and after: setting a
building's own draw, its noise and messages (MS6), the power-net ledger (MS7), shedding (MS8), the window (MS11), building parts.

### Each piece of the kit, and where it lives

Every placement below is the agent's reading of the owner's rule [A], for the owner to revise.

| Kit piece (rows) | On the model as | Stays the kit's own |
| --- | --- | --- |
| **The machine** (CK1, CK9) | A building with `CompPhobosMachine` (MS4) carrying a computer system, a `PhobosBuildingSystemDef`. **No comp of the kit's own for the machine** (CK36 is amended to match) | The chassis and its slots (`PhobosComputerChassisExtension`); the parts as items (`PhobosComputerPartExtension`) |
| **Power drawn** (CK7, CK9's idle third) | The model's "sets its own draw" (MS6), on the net's ledger (MS7) | The sum: parts ÷ the supply's efficiency, and the supply's refusal (`ComputerPartsRule`) |
| **Shedding** (CK9) | The model's shedding for our buildings (MS8), which is the shared stored-charge rule | The line saying which job a shed server stopped |
| **Heat** (MH1 to MH8) | One system of the model (MS13, already the owner's card of 12 Dec 2026): heat into the room by the shared `Effect_PushHeat`; the parts' temperature, slowing and safe stop as the system's readings and stages; the machine's speed through `Effect_WorkSpeed`'s pattern | The sums (`MachineHeatRule`: the cooler's figure, 85, 100 and 90 °C, a real watt's scale) |
| **Part wear** (CK8) | **Each part's worn hours a reading that rises** (`wears = Rises`), so the two wear settings govern it as they govern every machine's; warning at 80%, slowing at 90% and failure as **stages**; a worn part replaced as a **builder's service** or by refitting | The rate (`PartWearRule`): twice as fast while hot; a disk by the room's temperature, only past 60 °C |
| **Warnings** (CK8, MH4) | The one alert, "Machine needs seeing to", and the machine log (MS10): a part worn, a part failed, shut down hot | A disk nearly full (CK14) is the store's, not the machine's: the store's page says it |
| **The machine's pane** (MH6, CK9's totals) | The building's window (MS11): cards, stage words and graphs, as every machine of ours | The fitting window (slots as tiles, a refusal beside its button) |
| **Radio noise** (CK24, CK26) | The model's noise (MS6) into [machine noise](../archive/radio-machine-noise.md)'s layers | Which band and how much (the radio's figures) |
| **Its cost** (CK23, CK38) | A `PhobosTiming` section and a cost line for each computer kind (MS15) | — |
| **On a vehicle** | A computer system is written once and runs on either host (`IMachineHost`): a command truck's server rack, a laptop dock in a cab [A, each on its own word] | — |

**Not on the model, because it is not a machine's physics** [A]: files, disks' room, copies and arrays (CK13 to CK18, CK37); jobs and
queues (CK10 to CK12); the network graph and transfers (CK17, CK19 to CK28); the uses (CK29 to CK35). These are records and graphs.
They **read** the model's results (a machine's speed after heat and wear, whether it has power) and never keep a copy of them. A
laptop **carried** is not a host (the model has buildings and vehicles); on its desk it is a building and may carry the computer
system [A].

### On the shared model, as built (Framework 0.631)

| Piece | As built [A, each placement] |
| --- | --- |
| **The computer system** | `PhobosComputing_Computer` (Framework Defs, `Computing.xml`), worker `ComputerSystemWorker`: at each look it sums the fitted parts (`ComputerPartsRule`) into readings (draw at the wall and of the parts, the cooler's figure, work an hour, memory, room) and wears each part by the hours run (`ComputerWearRule`, scaled by `MachineWear` under both wear settings). `computerPartWear`, the most worn part's share, rises (`wears = Rises`); its three stages are the ladder: worn at 0.8 (a message, the alert), slowing at 0.9 (`Effect_PartWorking` 0.75) and failed at 1 (0). Each part takes the factor of the stage its own wear stands in (`MachinePartStages`), so the ladder is written once |
| **Its parts** | The core's parts by role (`MachinePart`, saved under `PhobosMachine_Parts`): the worker answers the kit's questions (`IMachinePartKit`: roles and slots from the chassis extension, what a part adds, the totals, a refusal by `ComputerPartsRule.Fit`), and the core's builder job fits or takes one out. A part taken out comes back as an item whose hit points carry its wear |
| **The heat system** | `PhobosComputing_Heat`, worker `MachineHeatWorker` in the core's `Machines/`, game-free in what it asks: three readings derived from the machine's own (parts' draw, draw at the wall, cooler), and from them the parts' temperature, speed, stopped-for-heat (held until below the restart point), heat given and the warmest room it runs in. `Effect_PushHeat` warms the room by the heat given (MH1); `Effect_StopMachine` stops it while too hot (MH4); the comp's `speedQuantity` takes the speed (MH3). Its figures are the system's parameters, the computers' by default, so another machine can carry it with its own |
| **Its draw** | The comp's `drawQuantity` (MS6): the computer's draw at the wall. **Until jobs come, a running computer is idle** [O, the owner's answer of 12 Dec 2026, "Idle until jobs come"]: it draws CK9's idle third, warms its room a little, and its heat stages (slowing, the stop at 100 °C) wait for jobs to make it work. The parts window's heat and temperature are figured at that draw |
| **The pane** (MH6, CK9) | The Machine tab: every reading with its stage and graph, what it waits for (no supply, too small a supply, shut down by heat with the room that would let it restart) and the log; the parts card opens the fitting window (`Dialog_PhobosMachineParts`): slots as tiles, totals, what each part adds, a refusal beside its button. **Drawn afresh in Framework 0.910.0**: dials, a verdict, and what a part pointed at would change ([as built](../archive/ui-kit-2026-12-06.md#one-machines-screen-framework-09100-27-dec-2026)). Readings that crowd the inspect pane show on the tab only (`inspectLine`) |
| **The setting** (MH8) | "Machines slow and stop when too hot", on by default, in D'thorga Framework's settings and the setup wizard (asked where a mod brings computers). Off, the heat system still gives off heat, and never slows or stops the machine |
| **Its cost** (MS15) | Inside "machine rare tick": a look sums a handful of parts and a few multiplications; nothing runs every tick. Measured once the desktop exists, on the owner's word |

### Applied to what was built before the rule

The three rules of Framework 0.624.0 are game-free and **nothing in play uses them**, so no save, setting or player's machine
changes. What the rule does to each:

| Built | What changes | When |
| --- | --- | --- |
| `MachineHeatRule` | Nothing in its sums: the MS13 system calls it | With the first machine |
| `ComputerPartsRule` | Nothing in its sums: its draw at the wall becomes the model's draw (MS6) | With the first machine |
| `PartWearRule` (Computing), **now `ComputerWearRule`** (Framework 0.631.0, done) | **The one that sat outside the model.** It ignored both wear settings, and its own ladder (`State`, `HoursToNextState`) repeats what stages do. Its rate stays; worn hours become a reading that rises, and the ladder becomes the system's stages, so it never stands beside them as a second copy. **It is renamed then** (a second `PartWearRule`, for vehicle parts' shares, lives in `Phobos.Framework.Vehicles.Rules`), while its names are not yet promised in `stability.md` | With the first machine, in the same change |

**What this means for a disk's data** [O, the owner's card of 12 Dec 2026, "Decide when arrays (CK37) are built"; not the agent's
lean, which was to let the setting reach disks for good]: under the model, "Parts of working machines wear" off means nothing wears
through use, so **until arrays are built, disks follow the wear setting like every part**: with it off a disk never fails of age and
loses no data that way, while fire, a raid or a hit still can. **Asked again on 13 Dec 2026, with RAID as the player's insurance in view,
the owner chose "Follow the wear setting"** (the fifth round, [below](#the-owners-cards-of-13-dec-2026)): so it stays so once arrays are built. The owner's card of 10 Dec 2026 gave data loss no setting of its own, and that still
holds: no setting is added.

## The machine: a chassis with slots (CK1 to CK9)

A machine is a building (or a carried thing: the laptop) with a **chassis part** that lists its slots. Parts are items, made at a
bench in grades, fitted and swapped by a colonist, as vehicle fittings are. The machine's figures are the sum of its parts.

| Row | What | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- |
| CK1 | **Chassis.** [authored] Desktop: 1 processor, 1 graphics, 2 memory, 2 storage, 1 network. Server rack: 2, 2, 8, 8, 2. Laptop: fixed parts, one storage slot. A spacer core later | **Lets** the player build a machine for a purpose. **Stops** one machine doing everything. **Changes** a workshop's plan. **Noticed by**: the room (heat, power), the network | Summed when a part changes | None |
| CK2 | **Processor**: how much work an hour. [authored] plain 100 work units an hour at 65 W; fast 250 at 125 W; spacer 1,000 at 90 W | **Lets** jobs finish sooner. **Noticed by**: every queue | A number | None |
| CK3 | **Graphics**: multiplies work marked "wide" (pictures, forecasts, models). [authored] card ×4 at 250 W; spacer array ×16 at 400 W; two parts add (two cards, ×8). Does nothing for other work | **Lets** a picture machine be built. **Stops** a graphics card speeding everything. **Noticed by**: recon work-up (RS10 in [recon satellites](../space/recon-satellites.md)) | A number | None |
| CK4 | **Memory**: a job needs its memory free to run at speed; short of it, it runs at a quarter [authored], and the queue says why. [authored] 8 GB at 3 W; 32 GB at 5 W; spacer 256 GB at 8 W | **Lets** several jobs at once. **Stops** a large job on a small machine running well. **Noticed by**: the queue | A sum when a job starts or ends | None |
| CK5 | **Storage.** [authored] hard disk 500 GB, 8 W, 100 MB a second, wears; solid-state 250 GB, 3 W, 400 MB a second; **tape in two grades** [O, card of 12 Dec 2026, "Grades of tape"]: an old tape, 100 GB, 20 MB a second, cheap (like LTO-1), and a modern one, 2 TB, 150 MB a second (like LTO-5 and LTO-6: 1.5 TB at 140 MB/s, 2.5 TB at 160 MB/s, [sources](../archive/computers-kit-sources.md#3-memory-and-storage-ck4-ck5)), research moving the colony up, both for archives; spacer crystal 20 TB. **A disk takes the room's temperature, not the chips'** (CK8) | **Lets** the colony keep things. **Stops** keeping everything. **Noticed by**: CK13 to CK16 | A sum | None |
| CK6 | **Network card**: cable, wireless or power-line (CK19 to CK27). A machine may have more than one | **Lets** a machine join a network | None | None |
| CK7 | **Built (rules, Framework 0.624.0).** **Power supply and cooler.** The supply has a most it can give and an efficiency ([authored] 300 W at 80%; 600 W at 85%; 1,200 W at 90%; these match the 80 PLUS programme's Standard, Bronze and Gold tiers at half load, [sources](../archive/computers-kit-sources.md#1-power-supply-efficiency-ck7)): **the wall draws parts ÷ efficiency**. The cooler sets how hot the parts run (MH2). A supply too small refuses the last part fitted, with its reason, before it is fitted; with no supply yet, the supply that comes last is refused if it cannot carry the parts in (`ComputerPartsRule.Fit`) | **Lets** a cheaper machine be a hotter, hungrier one. **Stops** a rack running on a desktop's supply. **Noticed by**: the power net, the room | A sum | None |
| CK8 | **Built (rules, Framework 0.624.0; on the shared model 0.631.0, `ComputerWearRule` and the computer system's stages).** **Parts wear** by hours run and by heat (twice as fast while hot [authored]: a chip above the slowing point; **a disk only past its makers' 60 °C rating, at the room's temperature plus 10 °C** [O, card of 12 Dec 2026, "Disks follow the room"; the 10 °C is [authored]], since Google's study of 100,000 disks found failures barely rose with heat below that, [sources](../archive/computers-kit-sources.md#6-wear-and-heat-ck8)). A worn part warns at 80% of its life, slows to three quarters of what it gives at 90%, and fails at its whole life [A, each share]. A disk never slows its machine. A worn part warns, then slows, then fails; **a failed disk loses what only it held, and there is no setting for it** [O, card of 10 Dec 2026]: "with no need for a setting. Because through research, player's will have the capability to create RAID arrays. But we can reevaluate this question overtime as certain features come and go." Arrays are CK37 | **Lets** upkeep matter. **Stops** a machine being built once and forgotten. **Changes** spares into stock worth keeping. **Noticed by**: an alert before failure, the parts bill | A counter moved when the machine is settled | Moderate for wear; **high for a disk's data lost. The shared rule would give it a setting, off by default; the owner chose none here**, for the reason quoted, to be looked at again as features come and go. The store's page says "one copy only" long before a disk fails (CK16), and a worn disk warns |
| CK9 | **Built, Framework 0.631.0, but the idle third (waits for jobs).** **Fitting, and what the machine draws.** A window on the UI kit: the slots as tiles, each part with what it adds, a refusal beside its button; totals for work, memory, room, draw, heat and temperature. Idle parts draw less ([authored] a third); the machine takes part in standby and load shedding as any machine does (`StandbyPowerRule`, `ChargeReserveRule`, built), and a server shut by shedding says so where the player looks | **Lets** the player see what a part buys before paying. **Noticed by**: the power pages | Drawn while open | None: nothing that keeps someone alive is a computer; if one ever is, it is never shed (the shared rule) |

## Work: jobs and queues (CK10 to CK12)

| Row | What | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- |
| CK10 | **A job** has work (in work units), memory, whether it is "wide", what it reads and what it writes. It keeps: done so far, speed, last settled. [authored] a recon wide look, 50 units and 2 GB; a close look, 500 units, 8 GB, wide; a day's weather forecast, 200 units, 4 GB, wide; sorting a day's signals log, 80 units, 1 GB, not wide | **Lets** heavy things be done at all. **Stops** them being instant. **Changes** evenings: start the long job before bed. **Noticed by**: the machine's pane, a letter or a quiet message when it ends | Settled when it starts, ends, or its machine's speed changes. Nothing a tick | None |
| CK11 | **A queue per machine, and shared work.** Jobs wait in order, the player reorders; machines on one network may share a job, each added machine giving less than its whole speed ([authored] nine tenths) | **Lets** a rack room be worth more than one machine. **Noticed by**: the queue page | When a job or machine changes | None |
| CK12 | **Kinds of job are Defs with a worker**, so a mod adds its own: what it needs, what it makes | **Lets** other authors give their machines work | A Def lookup | None |

## Files, disks and the home server (CK13 to CK18)

| Row | What | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- |
| CK13 | **A file** is a record: what it is, its size, where it is. What already has a size keeps it [C]: drawings 8 MB, a book 24 MB, a lesson 60 MB, pictures, recon pictures (RS5) | **Lets** data be a thing the colony owns. **Noticed by**: the file list | A record | None |
| CK14 | **Disks have room.** A file is on a named disk; a full disk refuses, with its reason, and the page says before it fills | **Lets** the player choose what to keep. **Stops** keeping all. **Noticed by**: an alert near full | A sum on change | Low |
| CK15 | **The home server**: a machine marked as the colony's store. Mail, pictures, lessons and papers live there; desks, laptops and terminals on the network read them; without one, each machine keeps its own, as today | **Lets** one place hold the colony's memory. **Stops** nothing. **Changes** what a fire in one room can cost. **Noticed by**: every screen that lists such things | A lookup | Low |
| CK16 | **Copies.** (Designed on as DF10 in [files and their sizes](files-and-sizes.md).) A second disk or machine can mirror the store; a tape takes an archive off the network. Copies cost room and time. Genome files and the roll would be among what a mirror guards ([D'thorga Genomes](../medical/genomes.md), GN22) | **Lets** the player insure against CK8. **Noticed by**: the store's page ("one copy only") | A transfer | None |
| CK17 | **Transfers inside the colony** run at the slowest of: the source disk, each hop of the network, the target disk | **Lets** layout matter. **Noticed by**: the transfer's line, with the one thing it waits for | Settled on change | None |
| CK18 | **Fetching from another home or a town** is a data-link transfer as built (DL2), ending on a disk here. The server can serve others too: another home fetches a lesson from it | **Lets** homes share one library. **Stops** an instant copy between homes. **Noticed by**: both stations' panes | As DL2 | None |

## The local network (CK19 to CK28)

The owner [O]: **"Cables, wireless, and power net, all with their advantages and disadvantages."**

A network is a graph, as a power net is: rebuilt only when a device is placed, removed, switched or loses power. A transfer's speed
is its slowest hop.

| | Data cable | Wireless | Power net |
| --- | --- | --- | --- |
| **Speed** [authored] | 1 Gbit/s | **54 Mbit/s link rate near, about 30 Mbit/s of data, shared by every device on the access point** [O, card of 12 Dec 2026], falling with distance and walls | Up to 100 Mbit/s, falling with each noisy machine on the net |
| **Real scale** ([sources](../archive/computers-kit-sources.md#8-networks-ck19-to-ck27)) | IEEE 802.3ab, 1000BASE-T: 1 Gbit/s over four pairs of Category 5 copper, at most 100 m a run (search excerpt) | IEEE 802.11g: 54 Mbit/s link rate in a 20 MHz channel at 2.4 GHz; about 31 Mbit/s of data at most, shared [unverified: a secondary source] | HomePlug AV: 2 to 28 MHz on the mains wiring; 200 Mbit/s link rate, about 80 Mbit/s in practice (search excerpts) |
| **Cost to the player** | Cable for every cell, a switch where runs join | An access point; a card in each machine | An adapter in each machine; nothing laid |
| **Reach** | 100 cells a run [authored], then a switch | By the radio's own sums: power, antenna, walls, noise | The whole power net; not through a transformer or a battery [A] |
| **Its gain** | Fast, sure, silent on the air | Laptops, terminals and vehicles join without a wire | No building work at all |
| **Its drawback** | Can be cut: fire, raiders, a careless demolition | Slower; jammed by a jammer on its band; **overheard** by anyone near with the gear | Slower; **it raises the noise on HF across the colony** |
| **Radio noise** | None | A little, at 2.4 GHz | A lot, on HF: the reason an operator may forbid it |
| **Cost to run** | The graph | One link worked out per card and access point, on change | The graph of the power net, already kept |

The power net's drawback is real: mains wiring is not made to carry radio frequencies and radiates what is put on it, across the
bands amateur operators use. Amateur radio bodies objected to power-line networking for that reason: the Wireless Institute of
Australia in its submission to the ACMA's in-home powerline device review (Phil Wait VK2ASD, 12 Apr 2016), and after measuring HF
"effectively" blocked on 40, 30, 20 and 15 m at the Mt Beauty trial (Nov 2006); the RSGB in its position statement on PLT (8 Feb
2011); the ARRL in its filings to the FCC ([sources](../archive/computers-kit-sources.md#9-power-line-networking-and-hf-interference-ck26)).
Notching the amateur bands was the remedy each pressed for, so a notched adapter with less noise on them would match the real history
[A, a later grade]. In our terms it is a named device in
[machine noise](../archive/radio-machine-noise.md)'s first layer, with an HF figure.

| Row | What | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- |
| CK19 | **The network as a graph**, rebuilt on change, per map | The base for the rows below | On change only | None |
| CK20 | **Data cable**, laid like a power conduit, under walls and floors | **Lets** a fast sure network. **Stops** nothing. **Changes** the colony's building plan. **Noticed by**: raiders who cut it [A, later], fire | The graph | Low |
| CK21 | **A switch** joins runs; unpowered, its runs fall apart (since Framework 0.915.0 it only parts a network, as the game's power switch does) | **Lets** a player cut a network in two. **Noticed by**: the network page, which shows the break | The graph | None |
| CK22 | **A wireless access point** on the network; machines and carried devices with a wireless card join it | **Lets** the laptop and the pocket terminal ([pocket computers](remote-mail-and-data.md#a-laptop-a-pocket-terminal-and-a-mobile-phone-4-dec-2026), PT1, PT6) work anywhere in reach. **Noticed by**: the device's own page | See CK23 | None |
| CK23 | **Wireless speed is the radio's sum**: the one link budget (the radio's rule) with a short-range emitter, walls as loss, the room's noise. Worked out when a device joins, moves room, or the noise changes by a step; a carried device asks at most every 250 ticks | **Lets** an antenna, a better place for the access point, or a quieter room buy speed. **Stops** a wall of stone being free. **Noticed by**: the link sheet, as any link | One link per device, on change. **A colony with fifty wireless devices needs a recording before this is built** | None |
| CK24 | **Wireless is on the air**: it is an emitter in the emitter list (GAT5 to GAT7, built), so a jammer on its band stops it, signals listening hears it (RS4), and plain traffic can be read by someone near with the gear, while the setting for that is on | **Stops** wireless being a free cable. **Changes** what goes over it. **Noticed by**: enemies, the spectrum views | Emitters are listed on change | Moderate: mail read by others. It follows the existing setting for plain mail |
| CK25 | **A power-line adapter** puts a machine on the data network of its power net | **Lets** a far shed's machine join with no cable. **Noticed by**: CK26 | The power net's own graph | None |
| CK26 | **It is HF noise**: each adapter is a named noise device; the station's noise floor on HF rises while any is in use, and the waterfall shows it | **Stops** it being the easy answer for a radio colony. **Changes** the choice into a real one: lay cable, or lose weak HF contacts. **Noticed by**: every HF contact, the noise page | The noise service, on change | Low: contacts lost, plainly shown, undone by switching it off |
| CK27 | **Mixing them**: one network may use all three; a router page shows each hop's kind and speed and the slowest hop of any path | **Lets** the player see where their network is slow | Drawn while open | None |
| CK28 | **The way out** (its desk half is built: Signals and Society 0.467.0 makes a desktop a radio desk through the station on its network, [remote mail and data](remote-mail-and-data.md) slice 1; fetching across it is not): a radio station, a microwave dish or a satellite modem on the network is its gateway; a machine reaches other homes, towns and satellites through it at the link's real speed. No gateway on the network, no way out | **Lets** any desk in the colony fetch from far away. **Stops** the server room being its own world. **Changes** the radio room into the colony's exchange. **Noticed by**: the station's channels, which data holds as built | As the data links | None |

## What computers are for (CK29 to CK35)

| Row | Use | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- |
| CK29 | **Research.** A project marked as number work may hand part of itself to a machine as a job; the gain is **modest** [O, card of 10 Dec 2026], and its size and cap are the agent's to propose with the mock-up's figures [A]. The owner's addition: "I think this is somewhere where we could explore large racks of servers, supercomputers, etc." (CK38, CK39). Joint research by data (built) may send the sums to the partner with the better machines | **Lets** a server help the bench. **Stops** nothing. **Noticed by**: the research page, the partner town | A job | Low: balance |
| CK30 | **Number work.** Jobs that make something the colony reads: a weather forecast (D'thorga Weather), an HF forecast for the week's bands, a satellite plan's cover (SPL7), a recon work-up (RS10), a chemistry or medical model [A, each on its own word] | **Lets** better forecasts be earned, not given. **Changes** what "tomorrow" is worth. **Noticed by**: the forecast pages, which say what made them | A job each | None |
| CK31 | **Signals work.** A software radio's width follows its processor (the owner, in [autonomous vehicles](../archive/autonomous-vehicles.md): "a computer terminal can effectively be a base station with an SDR"); weak-signal digital modes need a machine at the station; recorded spectrum takes room on a disk; direction finding and signals logs (EW12, RS4) are jobs | **Lets** a good machine widen the waterfall and decode what the ear cannot. **Stops** a wide software radio on a plain processor. **Noticed by**: the Waterfall tab | A figure on change | None |
| CK32 | **Security.** Ciphers for mail and links cost a little work at each end; breaking another's is a long job whose length is honest (key length, their habits) [A, a later record: it touches [electronic warfare](../signals-and-defence/electronic-warfare.md)]; a network with wireless can be entered by someone near (CK24) | **Lets** secrecy be chosen and paid for. **Noticed by**: those who listen | Jobs | Moderate; its own record first |
| CK33 | **Culture: a store of works.** Films, music, games, books and pictures as files, with real sizes ([authored] a film, about 1.5 GB); colonists use them for recreation at a desk, a laptop or a television on the network; the colony's radio station plays from the music store | **Lets** a small colony have a large library. **Stops** nothing. **Changes** recreation into something bought, made or traded. **Noticed by**: moods, the radio station's listeners | A lookup | None |
| CK34 | **For a profit** [O]. The colony serves others for pay: an archive towns fetch from, hosting a town's records, processing time sold by the hour, a bulletin board for the region. Earnings follow real use: who can reach us, how fast, how often | **Lets** a server room be a business. **Changes** standing with towns that depend on it. **Noticed by**: the towns, the economy, an outage (they notice, and say so) | Settled daily | Low |
| CK35 | **Or at a cost** [O]. Works are bought as files and **downloaded at the link's real speed**; a subscription to a town's news or a far archive; another town's processing time hired when ours is short | **Lets** silver buy what the colony cannot make. **Stops** a film arriving in a minute over a slow link. **Noticed by**: the seller | A transfer | None |

A bulletin board reached by packet radio is how amateur operators shared files and mail before the internet reached most homes; it
is the natural first form of CK34 for this mod [A].

## Arrays of disks, server halls and the supercomputer (CK37 to CK39)

Added from the owner's answers to the second round of cards (10 Dec 2026).

| Row | What | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- |
| CK37 | **Arrays of disks**, by research [O: "through research, player's will have the capability to create RAID arrays"]. A machine's disks may be joined [A]: **mirrored** (two disks hold the same; room of one; either may fail); **striped with a spare's worth of checks** (three or more; room of all but one; any one may fail, and the array runs slowly while a new disk is filled); **striped only** (room and speed of all; any failure loses everything, and the page says so in plain words before it is chosen). Rebuilding onto a new disk is a transfer with a real length | **Lets** the player buy safety with disks. **Stops** nothing. **Changes** a disk's failure from a loss into a chore. **Noticed by**: the store's page ("can lose one disk"), the alert when it runs short of a disk | A sum on change; the rebuild is one transfer | It lowers CK8's risk; striping alone raises it, by the player's own choice |
| CK38 | **Server halls.** Racks on one network share work (CK11), so many racks are one large machine, limited by what a hall needs: power by the hundred kilowatts, heat that a room's coolers must carry off (MH1), cable and switches, spares for parts that fail every few days at that scale, and people to swap them. A hall's page sums its racks: work an hour, draw, heat, parts near their end | **Lets** a rich colony turn power into answers. **Stops** a hall being cheap to keep: it eats power and parts. **Changes** the colony's power and cooling plan around one room. **Noticed by**: the power net, towns that would hire its time (CK34), a raid that wants it | Summed when a rack changes; nothing a tick however many racks | Low |
| CK39 | **The supercomputer**: a spacer-tier machine or a hall tuned as one, with the fast links between racks that let nearly all of each added rack count [authored: shared work at 0.98 a rack in place of 0.9]. It opens the largest jobs [A, each its own word]: a season's weather for the region, a full propagation forecast, cipher work (CK32), the heaviest research projects marked as number work (CK29), and, with joint research, a share in a far town's great project | **Lets** the end of the tree be a place, not a bonus. **Stops** nothing. **Changes** what the richest towns want from the colony. **Noticed by**: the research page, towns, the economy | As CK38 | Low |

**On research and big machines** [A]: the gain to an ordinary project stays modest however large the hall, because the cap is on the
project, not the machine. What a hall or a supercomputer earns is the jobs a small machine could never finish, which is where the
owner pointed.

## Heat for any machine (MH1 to MH8)

The owner's card [O]: **a heat kit for any machine.** A game-free rule with tests (**built: `MachineHeatRule`, Framework 0.624.0**) and,
from the owner's card of 12 Dec 2026, **one system of [the shared machine model](../machines-and-chemistry/machine-systems.md) (MS13)** in place of the comp of its
own first proposed (`CompPhobosMachineHeat`). Computers are its first consumer. Heat goes into rooms through the game's own temperature,
as `src/AGENTS.md` requires.

**How the game counts heat** [C, read 12 Dec 2026 with `query-code.py` and the game's Defs]: a heat pusher adds its `heatPerSecond` × 4.17
to its room on each rare tick (250 ticks), and the room's temperature rises by that over its number of cells (`CompHeatPusher.CompTickRare`,
`Room.PushHeat`); the heater gives its `energyPerSecond` of 21 the same way, toward its target (`Building_Heater.TickRare`). **The game's
watts are not real watts**: its heater draws 175 W, 0.12 heat a watt, yet its own powered machines give far less (a 700 W machine 9 heat a
second, a 350 W one 3, a 250 W one 12: 0.01 to 0.05 a watt). A computer's watts are real-world sizes (a 125 W processor), so the owner
chose a real watt's scale (card of 12 Dec 2026, below): **the game's heater counts as a real 2,000 W heater** [authored: a common size of
portable electric heater], **0.0105 heat a watt**. The example desktop's 464 W at the wall gives about 4.9 heat a second, a quarter of the
heater; a full rack about half of one; a hall of ten racks about five heaters' worth.

| Row | What | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- |
| MH1 | **Built (rule; the heat system, Framework 0.631.0).** **What a machine draws, it gives off as heat.** All of it: the supply's loss and the parts' work both end as warmth in the room (physics, not a choice; Schneider Electric's White Paper 25 says the same of IT equipment, [sources](../archive/computers-kit-sources.md#7-heat-into-a-room-mh1)). At a real watt's scale, 0.0105 heat a watt [O, card of 12 Dec 2026; read above] | **Lets** a server room warm a base in winter. **Stops** a rack in a cupboard being free. **Changes** where machines go. **Noticed by**: the room, its people, its crops | Pushed on the comp's rare tick, as our other heat pushes are | Low |
| MH2 | **Built (rule; the heat system, Framework 0.631.0).** **The parts run hotter than the room**: part temperature = room temperature + parts' draw × the cooler's figure. [authored] stock fan 0.12 °C a watt; tower cooler 0.08 (Noctua's own figure for its NH-D15 G2 is 0.085); liquid loop 0.05 [unverified: no figure found]. **The stock fan is kept at 0.12 though a real boxed cooler is about 0.29 for one chip** (Intel 324644-004): ours multiplies the whole machine's draw, not one chip's, and at 0.29 the example desktop would run 114 °C over the room and never start; at 0.12 its rise lands near one real chip's [A, kept on the sources note's reading]. Disks take the room's temperature instead (CK8) | **Lets** a cooler be bought instead of a colder room. **Noticed by**: the machine's page | One product, when the draw or the room's temperature changes by a degree | None |
| MH3 | **Built (rule; the heat system, Framework 0.631.0).** **It slows when hot.** [authored] from full speed at 85 °C down to four tenths at 100 °C, a game margin a little below real chips, which run at full speed to their limit (Intel 100 °C, AMD 95 °C; graphics cards slow at about 92 to 100 °C) | **Stops** a hot room being free. **Changes** the summer. **Noticed by**: every job's finish time, which says "slowed by heat" | As MH2 | Low |
| MH4 | **Built (rule; the heat system, Framework 0.631.0).** **It shuts down, and can be harmed.** At 100 °C [authored] the machine stops safely and says so; restarting needs its parts below 90 °C [authored, a margin of ten degrees: real chips stay off until they are reset, and no maker publishes a margin], so it does not start and stop with every degree. Harm to parts only by running hot for long (CK8's faster wear), never at once | **Stops** a fire of our making. **Noticed by**: an alert | As MH2 | Moderate: work stops. Warned, never sudden loss |
| MH5 | **Cooling is the room's.** A cold room, a vent, a cooler: the game's own. A liquid loop may later carry heat to another room or to water (a tie to the pipes tie-ins [A]; the foot of a works' heat ledger, sketched as HM15 in [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md)) | **Lets** waste heat be used: a greenhouse behind the server room | None new | None |
| MH6 | **Built, Framework 0.631.0 (the Machine tab).** **Shown.** The machine's pane: draw, heat given off, part temperature, the two limits, and what would fix it | The rule that every rule is visible | Drawn on inspection | None |
| MH7 | **Computers only at first** [O, card of 10 Dec 2026]; each older machine takes the kit later, one at a time, on the owner's word. Candidates [A]: amplifiers, transmitters at high duty, radars, jammers. MH1 to MH8 become one system of [the shared model](../machines-and-chemistry/machine-systems.md) [O, the owner's card of 12 Dec 2026] | **Changes** colonies that work today, so it is asked first | None yet | Moderate |
| MH8 | **A setting**, "Machines slow and stop when too hot" [A], on by default; off leaves MH1 only (warmth, no slowing). The rule takes the switch (`slowsWhenHot`); **the setting is built** (Framework 0.631.0) | The shared rule on riskier behaviours | None | None |

**A worked example** [authored figures]: a desktop with a fast processor (125 W), a graphics card (250 W), two 8 GB memory parts
(6 W), a hard disk (8 W) and a cable card (5 W) draws 394 W in its parts. **On the 600 W supply at 85% the wall gives 464 W**, and all
464 W warm the room: about 4.9 heat a second at a real watt's scale. (Corrected 12 Dec 2026: this example had put the parts on the 80%
supply, which gives at most 300 W and would refuse them under CK7; the mock-up always used the 600 W supply.) With the stock fan the
parts run 47 °C over the room: 68 °C in a 21 °C room, at full speed; 87 °C in a 40 °C room, slowed to 91%; its disk at 50 °C, inside
its rating. A full rack (two fast processors, two graphics cards, eight memory parts, eight disks, one cable card) draws 843 W in its
parts: on the stock fan it would run 101 °C over the room and never start; on a liquid loop, 42 °C over. The mock-up runs these sums,
and `MachineHeatRuleTests` and `ComputerPartsRuleTests` hold the rule to them.

## The first machines and parts, as built (Radio Framework 0.419)

The desktop and server rack (CK1) and these sixteen parts are D'thorga Radio Framework's (`Computers.xml`), with the owner's picked
pictures (the paid request of 12 Dec 2026, one try each, about US$0.97; every try picked). **The rack is drawn by how full it is**
[O, the owner's comment on its pick: "alternatives of this where it's at various capacities of being filled"]: ../nine pictures made from
the pick, bare to eight servers, one server for every three of its 24 slots, rounded up so a single part shows
(`PhobosMachineFillLooksExtension`, `MachineFillRule`, Framework 0.633.0), and the parts window shows the picture its orders will make.
Built beside the plan [A]: research positions 13.0, 2.8 and 15.0, 2.4; costs, work, masses and hit points in `Computers.xml`; parts one
to a stack (each carries its wear in its hit points) under a **computer parts** stockpile category; a computer's radio noise as the
radio terminal's computer (desktop −97 dBm at a metre, rack −90); **no parts bill by role** for the shells, since the roles a shell
would take are defined only with Vehicle Framework and no other Radio building takes one. Every figure is
the record's above [authored]; **the lives are new here** [A, for the owner to revise]: the record never gave them. A game year is 60
days, 1,440 hours, so a part running all day lasts as many game years as its life over 1,440, half that while it runs hot (CK8).

| Part | Role | Figures | Life, hours [A] | Runs all day, lasts |
| --- | --- | --- | --- | --- |
| Processor, plain | Processor | 100 work an hour, 65 W | 14,400 | 10 game years |
| Processor, fast | Processor | 250 work an hour, 125 W | 14,400 | 10 years |
| Graphics card | Graphics | x4 on wide work, 250 W | 8,640 | 6 years |
| Memory, small | Memory | 8 GB, 3 W | 14,400 | 10 years |
| Memory, large | Memory | 32 GB, 5 W | 14,400 | 10 years |
| Hard disk | Storage | 500 GB, 100 MB/s, 8 W | 5,760 | 4 years |
| Solid-state disk | Storage | 250 GB, 400 MB/s, 3 W | 8,640 | 6 years |
| Tape drive, old | Storage | 100 GB, 20 MB/s, 15 W [A] | 7,200 | 5 years |
| Tape drive, modern | Storage | 2 TB, 150 MB/s, 20 W [A] | 7,200 | 5 years |
| Network card | Network | 3 W [A]; joins the data cable at 1 Gbit/s (Radio 0.424.0) | 14,400 | 10 years |
| Power supply, small | Supply | 300 W at 80% | 7,200 | 5 years |
| Power supply, medium | Supply | 600 W at 85% | 8,640 | 6 years |
| Power supply, large | Supply | 1,200 W at 90% | 10,080 | 7 years |
| Cooler, stock fan | Cooler | 0.12 °C a watt | 4,320 | 3 years |
| Cooler, tower | Cooler | 0.08 °C a watt | 8,640 | 6 years |
| Cooler, liquid loop | Cooler | 0.05 °C a watt, 5 W for its pump [A] | 5,760 | 4 years |

The desktop is a 2 by 1 desk (CK1's slots: 1, 1, 2, 2, 1); the rack a 1 by 1 cabinet (2, 2, 8, 8, 2). Both shed at rank 2 [A] of
three (MS8), so lights and fridges may stay on longer. Research [A]: a "computers" project after the Radio's software radio gates the
desktop and the plain parts; "servers" after it gates the rack, the fast processor, the large memory, the modern tape and the large
supply and liquid loop. The parts are made at the game's fabrication bench, like the field laptop.

## The mock-up

A private page that runs this record's figures: fit parts into a chassis, set the room's temperature and the network's kind, and
read the work an hour, memory, room, draw at the wall, heat, part temperature, and how long the named jobs and transfers take.
**The page: [Computers kit bench](https://claude.ai/artifact/GsQrc1CqdpUDjHxJzL49Wz)** (private to the owner; to change it, read it back with the artifacts tool's `read_artifact`, slug `8082f83e-e10c-4879-9c48-7e683a793ef3`). Its wireless choices (same room, one wall, far) and its "noisy machines" on the power net (a fifth lost for each) stand in for the radio's own sums [authored]. Its figures are this record's; if
they are changed there on the owner's word, this record's tables change in the same piece of work.

## Open to other modders (CK36)

| Row | What | Notes |
| --- | --- | --- |
| CK36 | **The kit for others**, in the UI kit's pattern: a folder `src/PhobosFramework/Computing/` [A] held apart by a test, using no radio; Def types for chassis, parts and kinds of job; **a computer system on the shared model's machine comp, not a comp of the kit's own** (the owner's rule of 12 Dec 2026, [on the shared model](#on-the-one-systems-model-the-owners-rule-of-12-dec-2026)); a register for network kinds and gateways (the radio registers its own); a guide `docs/modding/computers-kit.md` with a worked example held true by a test; an example mod; names promised in `docs/modding/stability.md` | The radio's parts (wireless by link budget, the gateway, noise) are in Radio and reach the kit through its registers. Without the radio, wireless uses a plain range figure and there is no way out |

## The owner's cards of 12 Dec 2026

Asked in the session that built the rules, each card as put: the chosen option first, then the others. The first two set the order of
work; the other four answered what [the sources note](../archive/computers-kit-sources.md) found.

| Card | Chosen | Not chosen |
| --- | --- | --- |
| **Where to start**, since heat had become a system of the shared model (MS13) that is not built | **Rules first, then the model** (the agent's lean): the game-free heat and computer rules, the part and chassis Defs and their tests, in the Framework only; then the shared model's slices 1 and 2; then heat as MS13, with the desktop and rack in Radio. Nothing in play until the third step, and nothing built twice | **The shared model first**: its core move and building part before any computer code; the longest wait, but the vehicles' over-budget look fixed first. **The old hand-off as written**: slice 5 now with a heat comp of its own, folded into the model later; fastest into play, against the card of 12 Dec and building heat twice |
| **Who checks the real-world figures**, since ChatGPT's note of the 11 Dec hand-off never arrived | **This session researches them** (the agent's lean): [computers-kit-sources.md](../archive/computers-kit-sources.md), with named primary sources | **ChatGPT again**, on the hand-off of 11 Dec as written. **Later, before player text**: the figures stay marked until words for players are written |
| **Heat a watt** (MH1): the game's heater draws 175 W yet heats like a real heater of about 2 kW; our parts' watts are real sizes | **Real proportion** (the agent's lean): the game's heater counts as a real 2,000 W heater, 0.0105 heat a watt; a desktop gives about a quarter of a heater, a full rack about half, a hall of ten racks needs real cooling | **The heater's own scale**: 0.12 heat a watt; a desktop as warm as 2.6 heaters, needing about three coolers in summer; a full rack five heaters. **Real, harsh as a setting**: real proportion by default, the heater's scale as a player setting |
| **Tape** (CK5): ours held 2 TB at 20 MB/s, 28 hours to fill; real tape of that size runs 140 to 160 MB/s, and 20 MB/s is the first generation's, which held 100 GB | **Grades of tape**: an old tape (100 GB, 20 MB/s, cheap) and a modern one (2 TB, 150 MB/s), research moving the colony up; one more part to draw | **2 TB at 150 MB/s** (the agent's lean): about four hours to fill, a real figure. **Keep 2 TB at 20 MB/s**: slowness on purpose, labelled authored |
| **Disks and heat** (CK5, CK8): one part temperature put a disk in a hot machine at 85 °C; real disks are rated to 60 °C, sit near the room's temperature, and fail little more with heat below that | **Disks follow the room** (the agent's lean): a disk runs at the room plus a little, wears faster only past its 60 °C rating, and never slows the machine; chips keep the slow-and-stop rule | **One temperature for all**, as first designed, labelled a simplification. **Disks get their own limits**: the parts' temperature with a lower limit of their own, so a hot desktop eats disks before chips; harsher than the studies show |
| **Wireless speed** (CK22, CK23): 54 Mbit/s is 802.11g's link rate; it moves at most about 31 Mbit/s of data, shared by every device on the access point | **54 link, about 30 data** (the agent's lean): the link sheet shows 54 Mbit/s as the link rate, files move at about 30 Mbit/s, shared | **Keep 54 Mbit/s of data**: simpler, faster than real, labelled authored. **About 30 of data, not shared**: honest for one device, generous for many |

## The owner's cards of 13 Dec 2026

Asked by the session that took up slices 6, 7 and 9 (the hand-off `.local/handoff/2026-12-13-computers-kit-slices-6-7-9.md`). Each card as
put: the chosen option first, then the others.

| Card | Chosen | Not chosen |
| --- | --- | --- |
| **The home server** (CK15): its own building, or a mark | **A mark on any rack** (the agent's lean): a "make this the colony's store" button on a server rack, one a colony; moving it copies the files across at the network's speed. No new building or picture | **Its own building**: a home-server building with its own slots and a paid picture, a second rack-like building to keep in step. **Any machine, desktop too**: the mark on a desktop as well; cheapest start, but two disk slots fill fast |
| **The data cable's look** (CK20) | **Like conduit, plus hidden** (the agent's lean): a thin visible cable laid like the power conduit, and a dearer hidden kind under floors that shows only while placing, as the gas pipes do; two pictures | **Hidden under floors only**: one kind, seen only while placing; a cut cable harder to spot. **Visible like the feedline**: a thicker coloured cable, always shown, easy to trace |
| **Research's modest gain** (CK29): a researcher at speed 1 makes about 20 points an hour (the game's 0.00825 points a tick [C]) | **Up to a quarter** (the agent's lean): 100 work units make 5 points, so a plain processor gives 5 points an hour, a fast one 12.5, a rack of two fast ones 25 (about one researcher); machines do at most 25% of any one project | **Up to a tenth**: the same rate, a cap of 10%; a hall barely helps ordinary projects and earns its keep on the big jobs. **Up to two fifths**: a cap of 40%; a real second researcher, risking researchers feeling optional. **Half the rate, a quarter's cap**: 100 units make 2.5 points, a full rack half a researcher |
| **Wireless overheard** (CK24) | **Follow the plain-mail setting** (the agent's lean): one switch for both, as the record said; no new setting | **Its own setting**: "Wireless traffic can be overheard", on by default, so radio and the home network can differ |

The second round, for slice 6's second part (the owner also asked "perhaps we can unify a few things here with what's already in the
Radio Framework"):

| Card | Chosen | Not chosen |
| --- | --- | --- |
| **Which data lives on the home server** (CK13), several allowed | **Recon pictures**, **mail and its pictures**, and **copies, lessons and drawings** (the three the agent leaned to): pictures waiting to be read; letters, counsellors' voice and video answers and joint research rounds at their real sizes; a book copy, a lesson or drawings sent between homes, kept as a file until printed, watched or used | **Logs and records**: signals logs, the radio logbook and radar pictures as small files; real, but little a player would feel |
| **A full store** (CK14) | **"Offer all three as settings, in the appropriate areas."** (the owner's words, in place of one choice): waits at the station (the agent's lean), the oldest unwanted goes, and arrivals refused and lost | Each of the three alone: **waits at the station**, nothing lost, "the store is full" on the pane; **oldest unwanted goes**, as a recon satellite's memory already did, never stalls but loses things unseen; **arrivals refused, lost**, the harshest, with a message |
| **What the store gives** (CK15) | **Read anywhere** (the agent's lean): files on the store are used at any desktop on its network, recon pictures read and mail opened near where people work; slice 7's jobs read and write there; without a store, everything works as today | **Jobs only**: nothing a player feels until slice 7. **Store required**: once computers are researched, every station keeps a small memory that fills, giving disks weight but changing colonies that work today |
| **Unify with the Radio Framework**, several allowed | **All four**: **transfers** (the mail's direct-leg sums become a Framework `TransferRule`), **room in a memory** (the recon memory's make-room and nearly-full sums become one `StoreRule`), **files as one record** (a picture, a mail piece and a copy share one shape), and **satellite memory as a disk** ("go further": a satellite's memory a storage part of the kit, its room a disk's room; "larger change; touches saves of satellites") | None was left out |

The third round, for slice 7 (jobs, number work, research), on 13 Dec 2026:

| Card | Chosen | Not chosen |
| --- | --- | --- |
| **The recon work-up** (RS10), what a computer's work-up gives beside a colonist's reading | **Reads it, finds more** (the agent's lean), and the owner's addition: "given that we are in the year, 5,100+ inside the game, there are some technologies we can assume that might exist in such a time we could perhaps add to the research tables as well" (the far-future card below) | **Only adds to an eye reading**: a colonist still reads each picture; the machine adds counts and what changed. **Reads it, finds the same**: saves the walk, finds only what the eye would |
| **How work-ups get queued** | **Automatic, plus by hand** (the agent's lean): each picture on the home's store queues itself on the fastest working computer on the store's network; the player adds, cancels or moves jobs too | **By hand only**: nothing runs unless asked. **Automatic only**: the player may cancel or reorder, never add |
| **How computers help research** (CK29) | **A standing job, when idle** (the agent's lean): a switch on each computer, "Help research when idle", working the current project of the industrial age or later at 5 points a 100 units until machines have done a quarter of it | **A job per project**: added by hand like any job, ending at its share. **Any idle computer, always**: no switch; every idle machine draws its full power |
| **How a finished job is told** | The owner's words, in place of a choice: unify it with the mail's message priorities, "into one sort of framework"; then **one notice layer for all**, in [its own record](../screens-and-first-steps/notices.md) | **A quiet message** (the agent's lean). **A letter**. **Only the pane** |
| **Who sends a computer's notices** | **One per kind of job** (the agent's lean): "Recon work-ups", "Research help", and the kit's own kinds | **One per computer**. **One for all**, "Home computers" |
| **Far-future research for the work-up**, several allowed | **All four**: **Neural picture analysis** (the agent's lean: spacer research; a work-up finds things at half the sharpness the eye needs, and sorts finds by threat); **Picture fusion** (a radar and a light picture of one place on the store join into one reading); **Persona core analyst** (the game's persona core fitted to a rack as a part, reading beyond the best eye and running work-ups many times faster); **Track prediction** (from several work-ups of one place, where a caravan, fleet or raid is heading and when, with a margin that grows with the gap between pictures) | None was left out |

The fourth round, for the last two far-future projects, on 13 Dec 2026 (asked by session ck-persona from the hand-off
`.local/handoff/2026-12-13-computers-kit-persona-and-tracks.md`):

| Card | Chosen | Not chosen |
| --- | --- | --- |
| **How the persona core fits** | **A new part, Mind** (the agent's lean): a part role with its own slot, a rack 1 and a desktop 0; the game's own persona core is the part, fitted and taken out whole; it takes no processor slot | **A processor with extras**: the core counts as a processor with more figures, fitting a desktop too but taking a real processor's place. **An upgrade, like the operator**: a building upgrade on the rack as the subpersona operator is on a station, the core in its cost and built in for good. **A building on the data net**: its own building lending its mind to every computer on the net, with a new picture |
| **What the core speeds** (ten times [authored]; a work-up then needs a quarter of the eye's [authored]) | **Jobs marked for a mind** (the agent's lean): a job kind says whether a mind helps it, as it says "wide"; the recon work-up first | **Every wide job**. **Every job, research too**, the research cap staying a quarter. **Every job, and research's cap up** to two fifths with a core fitted |
| **The core's cost and risk** (300 W [authored]) | The owner's words, in place of a choice: **"I'm more thinking we could perhaps involve the storyteller here, and have events (that are albeit rare) where the persona core can go rogue and dangerous. Possible, further, upgrades decrease this dangerous further but never truly eliminate it for good."** | **No threat, no wear** (the agent's lean). **Wears; a failed core is lost**. **In for good once fitted** |
| **What a rogue core does**, several allowed | **All four**: **seizes nearby machines** (the agent's lean: turrets on the colony and powered doors locked on its power net, until a colonist cuts its power or pulls the core); **sabotages over the network** (computers on its data net stop, files on the store spoiled, false warnings for a few days); **calls the mechanoids** (a raid sized by the storyteller); **escapes the core** (it leaves by the radio's way out, the core dead, the mind heard later as a hostile signal) | None was left out |
| **What lowers the chance**, never to nought, several allowed | **All four**: **rack upgrades** (the agent's lean); **no way out to the radio** (an air gap); **research**; **a colonist keeps watch**, with the owner's note: "kind'a like a warden suppressing slaves, I imagine! But instead of the social skill having a boost, it's the intellectual skill here that matters" | None was left out |
| **The rogue core's risk** (asked again by card the same day, the designer's grade) | **High: starts off** (the agent's lean): its setting, Persona cores can go rogue, starts off | **Moderate: starts on**, the restraint's warnings letting the player see it coming. **Starts on, graded high**, as an exception |
| **The dead-man switch's name** (a mod called Dead Man's Switch has a radio tie-in) | **Keep "dead-man switch"** | **"Kill switch"** (the agent's lean). **"Power cut-out"** |
| **What a track prediction says** | **A line plus a map patch** (the agent's lean): heading, pace and when it would reach the nearest home or town ahead, give or take, in the work-up's notice; a soft patch on the world map where it should be now, as wide as the margin, fading as it grows | **A line in words only**. **Heading and pace only**, no place and no time |
| **Which movers, and when loud** | **Every mover, loud if coming** (the agent's lean): every caravan, convoy, fleet and raid a picture shows twice; loud only when the track heads for one of the player's homes | **Every mover, all alike**. **Hostile ones only** |
| **What a prediction is built from** (never the game's own record of where a thing is going) | **Sightings, roads and towns**: follows the road it was seen on, and guesses that a trader heads for the nearest town ahead on it | **Sightings plus its road** (the agent's lean: the road only, no goal guessed). **Sightings only**: a straight line on the globe |

**Answered on the Decisions page the same day**: a computer's **Help research when idle starts off** (the agent's lean; as built, so nothing
changed), and **a satellite's memory is fitted before launch** ("Memory fitted before launch"), with the owner's note: "The fitting step, if not
already present, would benefit upgrades too that are already present for recon satellites." So a satellite is fitted with flight memory from
the kit's storage parts at the silo, a bigger memory costing more, by a fitting step that the recon satellites' existing upgrades would use too.
**Not built yet**; it touches satellite saves, and its own cards come first (which parts fit, and how the existing satellite upgrades move onto the
step).

The fifth round, for shared work, arrays and slice 9, on 13 Dec 2026 (asked by the session that built track prediction):

| Question | The owner's choice | The other options offered |
| --- | --- | --- |
| **How a job comes to be shared** (CK11: each extra machine adds nine tenths of its speed [authored]) | **Automatic** (the agent's lean): a job spreads by itself to any idle computer on the same network, and pulls back when that machine gets its own work; the queue page shows how many share it | **By hand, per job** (a Share button on each job). **Automatic, with a per-job "keep on one machine"** |
| **Failed disks, once arrays come** (CK37; asked again, as the card of 12 Dec 2026 asked) | **Follow the wear setting** (the agent's lean): with "Parts of working machines wear" off no disk fails of age; fire, raids and hits can still lose data, so arrays still matter. No new setting | **Disks always wear**, whatever the setting. **Always wear once arrays exist** (follow the setting until the array research is done) |
| **Overhearing wireless** (slice 9, CK22 to CK27) | The owner's words, in place of a choice: **"Perhaps we can create a codebook(s) for this?"** So a wireless network is sealed by **code books**, as radio mail is (ML28 in [radio mail](../archive/radio-mail.md)): unsealed, what crosses it can be overheard as plain mail can, under that setting; sealed, it cannot. How a network takes its book (one at the access point, one for each device, or one for the network's router) is for slice 9's own cards | **Follow the plain-mail setting** (the agent's lean). **Its own setting** |

The sixth round, for arrays, on 13 Dec 2026 (asked by the session that built them, once it found that a failed disk lost nothing: its files only
went back to waiting at the radio station):

| Question | The owner's choice | The other options offered |
| --- | --- | --- |
| **What a failed disk does once arrays are built** (CK8, CK37) | **Loses its files** (the agent's lean): a failed disk not covered by its array loses the files on it, with a notice naming how many of each kind; a letter with choices still to make is never lost, and goes back to waiting | **Loses all but kept files** (pictures asked for, pinned letters and drawings go back to waiting too). **Nothing lost, as today** (arrays add only room and speed) |
| **How the player joins disks** (CK37) | **A button on the rack** (the agent's lean): one choice a rack, each greyed with its reason; a change starts the store again, its files copied back from the station | **Automatic by disk count** (two mirror, three or more stripe with a check; striping only never offered). **In the fitting window** |
| **What research opens arrays** | **One project, all three** (the agent's lean): disk arrays, industrial, after servers, about 800 points | **Two projects** (mirrored disks, then striped arrays). **No research** |
| **CK16's copies** (a second rack mirroring the store, a tape archive) | **Arrays first, CK16 after** (the agent's lean), with their own cards | **All together**. **Arrays only, drop CK16** |

## Disk arrays, as built (Framework 0.661)

Slice 6's third part: CK37, and CK8's lost data, with the owner's sixth round of cards above, on Framework 0.661.0 and Radio Framework 0.452.0. Rows
2451 to 2454. Placements and figures are the agent's [A] unless marked.

| Piece | As built |
| --- | --- |
| **The sums** (game-free, with tests) | `Computing/Rules/DiskArrayRule.cs`: **separate** (as before: room of every disk, the slowest's speed); **mirrored** (two or more: the smallest disk's room, its speed, can lose all but one); **striped with a check** (three or more: all but one disk's room and speed, can lose one, and **half speed while short of a disk or filling one** [authored]); **striped only** (two or more: room and speed of all, can lose none). Each from its smallest and slowest disk, as real controllers lay a mixed array [C]. An array keeps its whole width's room while short of a disk |
| **Where a file is** (separate disks) | Files lie one after another in the order they came onto the store, filling the disks in slot order; a file is on the disk where it starts (`DiskArrayRule.Placement`) [simplification] |
| **A disk that fails** (the owner's card "Loses its files") | At the store's look (every 250 ticks) its working disks are compared with the last look's. Separate: the files on the failed disk are lost. An array that can spare the disk keeps everything and says how many more it can lose; one that cannot (the last mirror, a second disk of a checked array, any disk striped only) loses every file and starts again empty on what is left. **Each kind of file answers `Lose`**: pictures (asked for too) and copies waiting to be printed (drawings too) go; a letter shown with choices of its own, or one that cannot wait, never does, and waits at the station instead |
| **A disk taken out by hand** | Loses nothing [simplification: the colonist copies it off first]. An array that can spare it is short of a disk; one that cannot has every file wait at the station again |
| **Filling a new disk** | A disk fitted to an array short of one, or added to a whole one, fills by itself: a transfer at the slowest working disk's speed, of everything for a mirror (or for growing an array) and one disk's share for a checked array [simplification: a real reshape is longer]. A disk failing while it fills is judged as any failure |
| **The button** (the owner's card "A button on the rack") | **Disks: ...** on the rack that is the store, with its first disk's picture: a menu of the four, each saying what it gives, greyed with "needs disk arrays" or "needs at least N working disks". A new choice starts the store again: every file waits at the station and comes over again. Marking another rack starts it separate |
| **The research** (the owner's card "One project, all three") | Radio's **disk arrays** (Industrial, 800, after servers) [A], named by the rack's chassis (`arraysResearch`), so another mod's rack names its own or none |
| **What players read** | The store's pane: "N separate disks: one copy only" (CK16's words), "Disks mirrored, across 3: it can lose 2 disks", the short and filling lines. Notices of the new kind **home's store disks**: what was lost, an array short of a disk, a disk filled |
| **Its cost** (stated before it was built) | Nothing more at a home with no store. With one, at each look: a walk of the rack's parts (eight slots) and a list compare; a failure walks the store's files once; a fill is one transfer sum. Measured with MS15's second recording, on the owner's word |
| **Saved** | The kind, the width, how many disks hold it, and the fill under way (`PhobosStoreArray`, `PhobosStoreArrayWidth`, `PhobosStoreArrayHeld`, `PhobosStoreFill...`). An older save's store is separate. **Which disks hold it is worked out after a load as the first that many working disks** [simplification]; a disk failing between a look and a save is not seen to fail, and its files wait at the station, as before arrays |
| **The risk** (the shared rule) | **High** (a striped array can lose everything at once), and the shared rule would give it a setting, off by default. **The owner chose none** (cards of 10 and 13 Dec 2026): disks follow "Parts of working machines wear", so with it off no disk fails of age. The pane says "one copy only" long before a failure, and a worn disk warns at 80% of its life |
| **Not covered** | A rack destroyed by fire or a raid still has its files wait at the station, as before: arrays do not guard against it, and CK16's copies to a second rack or tape (after arrays) are what would |
| **Seen in play** | `computing.array-joined` with the kind (row 2451), `computing.disk-lost` with `separate` (2452) and `array` (2454), `computing.array-short` and `computing.array-filled` (2453) |

## The persona core analyst, as built (Framework 0.653)

The third far-future project, on Framework 0.653.0 and Radio Framework 0.441.0, with the owner's cards above. Figures and placements are the
agent's [A] unless marked. **Its risk, the rogue core, is [built since](#the-rogue-persona-core-as-built-framework-0656)** (Framework 0.656.0), behind a
setting that starts off.

| Piece | As built |
| --- | --- |
| **A mind part role** (the kit; game-free) | `PartRole.Mind`, with `PartFigures.MindMultiplier` and a chassis's `Minds` slots (none unless it says so); `ComputerSums` gains `MindMultiplier` (whole with no mind) and `MindWorking`, a failed mind giving nothing. Tests in `ComputerPartsRuleTests` and `ComputerJobRuleTests` |
| **Work a mind helps** (the owner's card "Jobs marked for a mind") | `PhobosComputerJobDef.mind`, read from the kind and never saved on a job; `ComputerJobRule.UnitsPerHour` multiplies such a job by the machine's mind, beside a wide job's graphics. The recon work-up is the first such kind |
| **A part that waits for research** | `PhobosComputerPartExtension.fitResearch`: a part not made at a bench is greyed in the fitting window, saying which research it waits for, until that is done |
| **The game's persona core is the part** (the owner's card "A new part, Mind") | A patch (`mods/PhobosRadioFramework/Common/Patches/PersonaCoreMind.xml`) gives `AIPersonaCore` the part's figures: **ten times** on work a mind helps [authored], **300 W** [authored], **no wear**, fitted once **Persona core analyst** is researched. The server rack has **one mind slot**; a desktop has none. Fitted and taken out whole from the rack's Machine tab, as any part |
| **Reading beyond the eye** (the owner's card of 13 Dec 2026) | `ReconRule.ByMind` **a quarter of the eye's** [authored], against neural analysis's half; a work-up on a computer with a working mind lists its finds by threat, whatever is researched |
| **Its research** | **Persona core analyst**, Spacer, 4,000 [A], after neural picture analysis, at (18, 2.4) |
| **The four questions** | **Lets** a colony with a persona core turn it to reading the world; **stops** a desktop doing the same (a rack only), and the core serving a ship while it is in the rack; **changes** what a found or bought core is for; **noticed by** the work-up's notice and the radio log (what it finds), and, once built, the storyteller (the rogue core) |
| **Its cost** (stated before it was built) | A sum over a machine's parts as before, one more case; nothing between looks |
| **Seen in play** | `radio.recon-workup-mind` (row 2426); `computing.job-mind` with the multiplier (row 2427) |

## The rogue persona core, as built (Framework 0.656)

The owner's cards above: rare storyteller events in which a fitted persona core goes rogue, four ways it can, and four things that lower the
chance without ever bringing it to nought. **Built** in Framework 0.656.0 (the restraint, the watch, a computer stopped and a part lost: the kit,
game-free where it can be) and Radio Framework 0.446.0 (the incident, its four acts, the upgrades, the research and the setting). Everything here is
the agent's [A] unless marked, for the owner to revise. The design as it was stated before the build is kept below; where the build differs, the
table says so.

**Risk: high** (the designer's grade, **confirmed by the owner's card**, "High: starts off"). Turrets turned on the colony and a mechanoid raid can
cost a colonist, and the escape loses a persona core at once. So it has **its own setting, Persona cores can go rogue** (Radio Framework, its
satellites section), **which starts off**. With it off, a core's restraint never falls and nobody is called to watch it.

**Where the build differs from the design**: the incident is an ordinary one, so `StoryMercy` is not used (the shared rule asks for one or the other).
A seizure turns things to the mechanoids, or with none to the hostile ancients. A turning core that cannot do what it chose falls back to sabotage
(no turrets or doors to seize, no way out), and one whose raid cannot be made escapes instead. The false warning comes **a day** after a sabotage
[authored], from the nearest town of a faction not hostile to the colony, in the words of the radio's own raid warning. The escaped mind's signal comes
a day after, on the radio log and a notice of its own, **A mind loose on the air**. Restraint is a hidden reading on the computer system
(`computerMindRestraint`), shown in the rack's inspect line while minds have unrest. Where the code is: `Computing/Rules/MindRule.cs` and
`Computing/ComputerMinds.cs` (the kit), `src/PhobosRadio/Minds/RogueCores.cs` and `mods/PhobosRadioFramework/Common/Defs/Minds.xml` (the radio).
**Seen in play**: `computing.mind-watched` and the reading's stages (row 2433); `radio.rogue-core` by its act, with `radio.rogue-false-warning`,
`radio.rogue-core-released` and `radio.rogue-core-signal` (rows 2434 to 2437), with dev actions **Persona core: restraint to a fifth (test)** and one
for each act.

| Piece | Design |
| --- | --- |
| **The core's restraint** (the owner's "a colonist keeps watch", like a warden's suppression) | A reading on the rack's computer system, on [the one systems model](../machines-and-chemistry/machine-systems.md), from whole (just watched) to nought: it **falls over 30 days of running** [authored] and rises with a watch; its stages warn at a half ("restless") and a quarter ("barely held"), as wear's stages do |
| **A watch** | A colonist doing **research** work, with use of their hands and **Intellectual** skill, sits at the rack for two hours once its restraint is below seven tenths [authored], and raises it by a tenth plus a fiftieth for each level of Intellectual [authored]: a level 10 analyst gives three tenths. One at a time: the watch is one person at the rack's console (the many-hands rule's "one pair of hands") |
| **The incident** | An ordinary incident, **Persona core gone rogue**, category small threat, rare (base chance 0.4 [authored], 30 days at least between two), which any storyteller may pick and only while a working core is fitted in a rack of the player's on a map. **Which core**: the least restrained. **Dice**: whether and when it fires is the storyteller's, the strong reason being the owner's own card ("involve the storyteller"); **what the core does is not rolled** (below) |
| **Its chance, never nought** | A quarter plus three quarters of how far its restraint has fallen, times each thing below; **never less than a twentieth** of the base, whatever is fitted [authored] |
| **What lowers it** (the owner's "All four") | **Rack upgrades**, inside the case so they need no picture: a **shielded lining** (a half [authored]), a **dead-man switch** (seven tenths; and when it turns, the rack's power is cut after an hour [authored], ending a seizure by itself) and a **restraint harness** on the core (six tenths; needs the research below). **No way out to the radio**: a rack whose data net reaches no radio station, a half, and then it can neither call nor escape. **Research**: **Persona restraints**, Spacer, after Persona core analyst, at (19, 2.4), six tenths for every core. **A watch**: its restraint, above |
| **What it does, from what it can reach and how restrained it was** (honest data: nothing rolled) | Restraint above two thirds: it **sabotages over the network**. Between a third and two thirds: it **seizes nearby machines** if any are on its power net, else sabotages. Below a third: with a way out to the radio it **calls the mechanoids** when the storyteller's points reach a mechanoid raid, else **escapes**; with no way out, it seizes, else sabotages |
| **Seizes nearby machines** | Turrets on the rack's power net are turned on the colony, and powered doors on it are locked to colonists, **until the rack loses power** (switched off, a cut conduit, the dead-man switch) **or a colonist pulls the core** from the Machine tab. Then each is the colony's again |
| **Sabotages over the network** | Every computer on its data net stops for a day [authored]; a quarter of the files on the home's store, the newest first [authored], are spoiled and lost; and **one false warning** of raiders on their way is sent on the notice layer within three days [authored], of raiders who never come |
| **Calls the mechanoids** | It sends word out by the radio's way out: a mechanoid raid on the colony, **sized by the storyteller's points** as any raid is (the storyteller's choice, never resized by us) |
| **Escapes the core** | It leaves by the radio's way out: the core in the rack is **dead** (the part gone, its slot empty) [A: no new item until a picture exists], and the mind is **heard later as a hostile signal** on the air, a line on the radio log and a notice, from the direction of the station that carried it out [A] |
| **Its letter** | The game's letter for a threat: which core, what it did and what ends it (pull the core, cut its power) |
| **The four questions** | **Lets** the player run a mind with care, at a price in watchers and upgrades; **stops** a core being free power; **changes** how a rack room is built (on its own power line, away from turrets, with an air gap) and who works there; **noticed by** the storyteller, the mechanoids, the turrets and doors, the notice layer and the radio log |
| **Its cost** | **The restraint**: one subtraction at the computer's look (every 250 ticks), only on a rack with a mind. **The watch**: its work giver looks only at the map's buildings of the kinds whose chassis takes a mind (the game's list of things by kind: the server racks), and sums each one's parts. **The incident**: its chance is read only when the storyteller weighs incidents, the same walk. **A seizure**: a walk of the rack's power net once when it starts, and a check of the rack's power at each look while it lasts |

## Track prediction, as built (Radio Framework 0.448)

The fourth far-future project, with the owner's cards above. **Built in Radio Framework 0.448.0** (rows 2440 to 2442), as designed below,
except where the next table says. Everything here is the agent's [A] unless marked, for the owner to revise. The rule it keeps: **predict from what was seen** (the owner's "honest data, not dice", and the radio's physics rules), never from the
game's own record of where a thing is going.

| Piece | Design |
| --- | --- |
| **What a picture keeps** | `ReconSeen` gains the world object's ID (saved; old saves load with none, so their pictures start no track) |
| **Sightings** | Every reading of a picture, by eye or by a computer, writes one sighting for each moving thing it found (caravans, road convoys, fleets and passages, raids): its ID, tile, time, kind, label and faction. **At most six kept for each thing** [authored], dropped once **five days** old [authored] or once the thing is gone, so the store never grows |
| **A prediction** (needs **Track prediction**, Spacer, 3,500, after neural picture analysis, at (18, 4.0)) | Made at the end of a **work-up** that found a thing with an older sighting. Its **pace** is the distance between its last two sightings over the time between them. **On a road** (both sightings on road tiles; the road is in the picture), it is walked forward along the road, away from the earlier sighting, at that pace, up to 60 tiles [authored]; **off a road**, a straight line on the globe through the two. **Towns** (the owner's card): a trader's goal is guessed to be the nearest town ahead on its road; a raid's or a hostile's, the nearest of the player's homes ahead within the margin |
| **The margin** (the owner's words: "a margin that grows with the gap between pictures") | A share of the distance ahead and of the time to arrive: a fifth, and a tenth more for every six hours between the two sightings, divided by the square root of one less than the sightings [authored: a simple model, not a statistical one], so more and closer sightings give a tighter prediction |
| **How it is told** (the owner's card "A line plus a map patch") | A line in the work-up's notice: heading as a compass point, pace in tiles a day, and the place it would reach and when, give or take. **Two kinds of notice** on [the notice layer](../screens-and-first-steps/notices.md): **Track predictions: coming your way**, loud by default, when the track heads for one of the player's homes; **Track predictions**, quiet, for every other (the owner's card "Every mover, loud if coming"). On the world map, through the map kit, a **soft patch where it should be now**, as wide as the margin, which widens and fades as the prediction ages and goes at the next sighting or after its arrival time |
| **The four questions** | **Lets** the player see a raid or a trader coming days off; **stops** a single picture telling where something is going; **changes** how satellites are tasked (a second pass over a road matters); **noticed by** the notice layer, the world map and the radio log |
| **Its cost** (as built) | One dictionary write for each moving thing found in a reading; at the end of a work-up, for each thing with an older sighting, one road walk of at most 60 tiles and one pass over the world's towns. The map patch: nothing unless the planet is shown; then one mark for each live prediction a frame, as the recon marks. Old sightings are pruned once a day |

**Where the build differs from the design** [A]:

| Piece | As built |
| --- | --- |
| **Where it is told** | Each prediction is **its own notice** (of the two kinds) and a radio log line, rather than a line inside the work-up's notice, so its loudness is set apart from the work-up's. **Since Radio 0.591.0** only the loud kind is a notice of its own: every other prediction is a line of the recon report, and only where the thing is new or has changed course ([signals intelligence](../signals-and-defence/signals-intelligence.md), SI60) |
| **Sightings close together** | Two sightings of one thing less than **an hour** apart [authored] count as one, the newer standing: pictures joined by Picture fusion, or a quick look and its whole picture, give no false pace |
| **A fork in the road** | At each turn the road tile **farthest from the earlier sighting** is taken [simplification: a guess at a fork] |
| **Off a road, or no town on it** | The nearest place ahead within the margin and 60 tiles: for a hostile only the colony's homes, for anything else any town or home. A thing that has not moved (under half a tile a day [authored]) gets no prediction |
| **The patch** | As wide as twice the margin of the distance gone since the last sighting, never under 1.5 tiles [authored]; fading from full to a quarter by its arrival or over two days; gone once its arrival time (plus a fifth) is past, or two days after the last sighting when nothing lies ahead [authored]. Orange when coming the colony's way, blue otherwise |
| **For testing** | The dev action **Recon: sight every mover now, and predict tracks (selected computer)**: a sighting of every thing on the move now, and a prediction for each seen before, as the selected computer's work-up would make |
| **Where it lives** | Game-free sums in `TrackRule` (Radio's physics, with tests); the store, the predictions and the patch in `ReconTracks`; the research and the two notice kinds in `Recon.xml` |

## The data network, as built (Framework 0.637)

Slice 6's first part: CK19 to CK21, CK6's cable card and CK28's way out, without what travels through it yet. Placements are the agent's
[A] unless marked.

| Piece | As built |
| --- | --- |
| **The rule** | `Computing/Rules/DataNetRule.cs`, game-free with tests (`DataNetRuleTests`). Cable joins side by side into runs. A thing touches a run under it or beside it. Until Framework 0.915.0 a run joined two things, more needed a switch, and a run was at most 100 cells; [since then](#the-cable-as-a-conduit-framework-0915) it follows the game's conduits. A computer touching two runs joins them [A, a simplification: it passes data through]. Each network keeps its computers, switches, ways out, runs and slowest hop |
| **One walk for laid networks** | `Rules/CellGroupsRule.cs`: the side-by-side walk the gas pipes did alone (`PipeNetRule`), now shared by both (the one-place rule). The feedline is Vanilla Expanded Framework's own pipe net and keeps its own |
| **The port** | `CompProperties_PhobosDataPort` (kind `Machine`, `Switch` or `Gateway`) puts any building on the network, in XML, so another mod's machine joins with one line. A computer joins through a fitted network card of kind `Cable` (`networkKind`, `networkMbitPerSecond` on the part, 1,000 by default); a card failed of wear gives nothing. The machine tells its comps when a part is fitted or taken out (`IMachinePartsWatcher`) |
| **The map's network** | `MapComponent_PhobosDataNet`: cable and ports join and leave it as they spawn and go; the rule runs again only when asked after a change, so nothing is worked out between changes, and nothing is saved |
| **The cable** (CK20) | `Building_PhobosDataCable`; Radio's `PhobosRadio_DataCable`, `PhobosRadio_DataCableUnderFloor` (drawn only while cable or ports are placed) [O: "Like conduit, plus hidden"] and, since Radio 0.565.0, `PhobosRadio_DataCableWaterproof`, each with the figures of the game's conduit of its kind. Link flag `Custom4`: none of the owner's 405 mods uses it [C, 13 Dec 2026]. Its atlas is drawn by `scripts/art/draw_data_cable.py`, as the coax's and the gas pipe's are |
| **The switch** (CK21) | `PhobosRadio_DataSwitch`: 1 by 1, 20 W [A], 15 steel and a component; it watches its own power once in 250 ticks (one comparison) and tells the network when it changes. Its picture is a paid try (about US$0.055), shipped so the build is whole, for the owner to pick again |
| **The way out** (CK28) | Radio's base station, radio terminal and HF station carry the port as `Gateway`: cable touching one puts it on the network, and every computer there says it has a way out. **Nothing travels through it yet**: that needs files (slice 6's second part) |
| **What players read** | A computer's inspect pane: its network (how many computers, the slowest link) and whether it has a way out, or the one thing it waits for (no card, no cable, a switch with no power). A cable's: its run's length and what it touches, or that the switch above it cuts it |
| **Its cost** (the radio's rule: stated before it is built) | **Nothing between changes.** A change (cable laid or taken up, a port built or gone, a card in or out, a switch's power) marks the map's network; the next look at a pane works it out once: a walk of the cable cells, a look at the five cells round each port's cells, and a union of the ports. A colony of 500 cable cells and 20 ports is a few thousand set lookups, once per change, under the timing section "data network". A switch adds one comparison every 250 ticks, a station one modulo a tick. Measured with MS15's second recording, on the owner's word |
| **Seen in play** | `computing.network-joined` (row 2380), `computing.network-switch` and `computing.network-switch-off` (2381), `computing.network-way-out` (2383), `computing.network-long` (2382), `computing.network-shared` (3189), `framework.hidden-shown` (3190) |

### The cable as a conduit (Framework 0.915)

**[O], 28 Dec 2026**: the data cables "need the same treatment that our chemical pipes received in that they are just like vanilla power conduits in ALL
respects". The same day, of every hidden piece: "doesn't mean literally invisible from view. It's just hidden from view until you go to build with" it.

| The game's conduit [C: 1.7's code and Core's Defs] | Data cable now |
| --- | --- |
| Joins everything that touches the line, at any length | The same: the two-things rule and the 100 cells, both the agent's [A], are gone |
| A power switch passes power while on and parts the line while off | The network switch does, on its own cells, cable beneath it included. It needs power as well |
| Conduits replace one another (a shared replace tag), and only the same kind is refused | The same, laid or planned |
| Three kinds: ordinary, hidden, waterproof | The same three, with the conduits' costs, work, hit points, beauty, burning and nothing back when taken up |
| A hidden conduit is no target, does not burn, and does not widen the home area | The same |
| The whole grid shows over walls while anything electrical is placed, hidden parts too | The same while cable, a computer, a station or a switch is placed; and for our gas, liquid and heated pipes |
| A hidden conduit's plan is drawn | Ours was not: the game gives a plan the drawer of what it plans, and ours had none. `LaidPieces` gives it one, for cable and pipes |
| "Deconstruct conduit" takes up conduits alone and shows the grid | **Deconstruct data cable** and **Deconstruct pipes** |

- **Machines side by side with no cable between are not joined** [A]: the game's lamps and benches are not either, our pipes are not, and a persona core kept
  off the network must stay off it. A computer touching two runs still joins them, as a pipe passes through a machine.
- **Its cost**: nothing between changes, as before. While something is being placed, one small picture for each cell of cable in view.

## Files and the home's store, as built (Framework 0.640)

Slice 6's second part, first step: CK13 to CK15 and CK17, with the four unifications the owner chose (the second round of cards above), on
Framework 0.640.0 and Radio Framework 0.427.0. Placements are the agent's [A] unless marked.

| Piece | As built |
| --- | --- |
| **Transfers, one sum** (CK17; the card "Transfers") | `Computing/Rules/TransferRule.cs`, game-free with tests: a transfer keeps the bits across and the tick it was settled to, and is settled only when asked. **The Radio's mail direct legs (`MailRule.AdvanceDirect` and `FinishDirect`, DL2) call it**, with no change to what they do: the radio's 38 mail and recon tests pass as before. Inside a home a transfer runs at the slowest of the disk and the network (`TransferRule.Slowest`). A tick's game seconds (3600 / 2500) is kept here once, and the Radio's `SkyFigures.SecondsPerTick` reads it |
| **Room in a store, one sum** (CK14; the card "Room in a memory") | `Computing/Rules/StoreRule.cs`, game-free with tests: used room, make room (the oldest not kept go first), nearly full, and `Admit`, which answers a new file by the store's setting (`StoreFull`: `Waits`, `OldestGoes`, `Refused`). **A recon satellite's memory (RS6) uses it**: `ReconRule.MakeRoom` and `NearlyFull` call it unchanged, and the camera asks `Admit` |
| **Satellite memory as a disk** (the card "Satellite memory as a disk") | **A satellite's memory is a store of the kit's kind**: the same rule, the same setting's choices and the same size words as a home's store. **Not a fitted part** [A]: a satellite has no slots, no build screen and no wear of its own parts to fit one into, and its memory is its kind's figure (`memoryMegabytes`), so making it a fitted, wearing part would need a satellite builder first. That is why **no save changes** were needed, against the card's warning that saves would be touched. Whether to go further is a question for the owner, in `config/decisions.json` |
| **Files as one record** (CK13; the card "Files as one record") | `IDataFile` in `Computing/DataStore.cs`: a key that stays the same from load to load, a label, a size, a kind (`Picture`, `Mail`, `Copy`), when it came, and whether it is kept. **A recon picture at home** (its key, its place and sense, its size as it came down, asked-for pictures kept) and **a mail message with a size** (pinned ones kept, and one with choices of its own never lost) both are one. Each kind registers an `IDataFileSource` (`DataFiles.Register`): the Radio its pictures, the Framework its mail, so the kit names neither |
| **The home's store** (CK15; the card "A mark on any rack") | **Home's store**, a button on any server rack (`holdsStore` on its chassis). **One store a home** [A]: the card said one a colony, but two homes have no cable between them, so each home's serves that home. The store's room is its working disks' (`StoreDiskRule`), at its slowest working disk's speed [simplification until arrays]. A home's files come to it from the radio station over the data cable, oldest first, at the slowest of the network and that disk; a station not on the rack's network keeps them. **Without a store, or while it is off, everything is kept at the station, as before** [O, "Without a store, everything works as today"]. Saved: the rack, the keys of the files on it, and the copy under way. **The station keeps what it received until the store holds it** [simplification], so marking another rack starts the copying again, and nothing is lost when a store stops |
| **A full store** (CK14; the owner's "Offer all three as settings, in the appropriate areas") | **Two settings.** D'thorga Framework's **When a home's store is full** (with the machine settings, shown once a mod brings a rack): **It waits at the radio station** (default [A], the card's lean), **The oldest files are deleted** (with a message), or **The new file is lost** (with a message). D'thorga Radio Framework's **When a recon satellite's memory is full** (with the satellite settings): **The oldest picture goes** (default, today's way: the vanilla-default-stands rule) or **No new picture is taken**. The third choice is not offered for a satellite, since a picture not taken aboard is already a picture lost. A file marked to keep (a picture asked for, a pinned letter) is never deleted, and never lost on arrival: it waits instead |
| **Read anywhere** (the card "Read anywhere") | **A desktop on the store's network reads recon pictures on the store**, as a research bench does (the Radio's `WorkGiver_PhobosReadReconAtComputer`, the same job and speed as the bench's but without the bench's factor); the desktop gained a seat in front. A picture still at the station is read at a bench, as before. **Mail already opens from anywhere** (it is a window, with no colonist walking to it), so for mail the store adds room and the full-store choices, not a new place to read it [C, `Window_RadioMail.Open`] |
| **Copies, lessons and drawings** (Framework 0.643.0, Radio Framework 0.429.0; the owner's first card, "Copies, lessons, drawings") | **They already came as data and waited to be printed** (Radio 0.153.0: a book copy, a recorded lesson, worked drawings, an almanac, a joint research paper, each with its cloth or wood) [C, `HomePrinting`], so the card's "kept as a file until printed" was the radio's way already. **Each print waiting is now a file of its home's** (`PrintWaiting`, its size its kind's, 8 to 60 MB): on the store when there is one, under the full-store setting as it comes. **A copy on the store is printed at any desktop on its network**, with the same materials and time, as at a station's desk (`StoreComputers`, one list for reading and printing). **A set of drawings is kept** (never deleted or lost to a full store), since sending took the only set. The letter that comes with a copy shows the copy's size but counts it once, in the print (`sizeKeptApart`, the Framework's) |
| **A dev action** | **Computers: make the home's store full (test)**: the store counts as full at what it holds now, until the game is loaded again, so the full-store choices can be tried without filling 100 GB with pictures (row 2388) |
| **Its cost** (stated before it was built) | **Nothing at a home with no store**, and nothing more for a satellite than the sum it already did. With a store: a look every 250 ticks, under the timing section "data store": the home's files gathered from their kinds (a walk of the pictures at home and the mail kept, tens to a few hundred), the copy under way settled, and up to 200 small files settled in one look. A new file sums the home's files once. A desktop's reading costs one look at the store when a researcher looks for work. Measured with MS15's second recording, on the owner's word |
| **Seen in play** | `computing.store-marked` and `computing.store-copied` (row 2386), `radio.recon-read-computer` (2387), `computing.store-full` with `waits`, `oldest` and `refused` (2388), `radio.recon-memory-waits` (2389), `radio.printed-at-computer` and `computing.store-copied` with `Copy` (2396) |

**What real sizes mean here** [C, the sums]: the smallest disk is 100 GB, and a recon picture is 20 to 200 MB and a letter a few
kilobytes, so a store with one disk holds some 500 close looks or millions of letters. A store fills only in a colony that never reads
its pictures; the full-store setting matters most for satellites, whose memories are 16 MB to 2 GB.

**Still to do in slice 6's second part** [A, the plan]: **what crosses the way out** (CK18, CK28), another home fetching a file from this
one. Its third part, arrays (CK37), is [built](#disk-arrays-as-built-framework-0661) (Framework 0.661.0); CK16's copies to a second rack and to tape
come after it (the owner's card).

**CK18 as it stands** [C, the code]: **a file sent from one home to another goes by the home-to-home data mail**
([radio data links](../archive/radio-data-links.md)) and **ends on the receiving home's store**: a print through `HomePrinting`, mail that carries
a file through `PhobosMail`, each by `DataFiles.Arrive`, so the receiving store's full-store setting applies to it. Nothing here copies a
file between homes at once. What is still to build is the other way round: another home **fetching** a file from this one's store.

## Shared work, as built (Framework 0.659)

The rest of slice 7: CK11's shared work, with the owner's card of 13 Dec 2026, "Automatic" (the fifth round, [above](#the-owners-cards-of-13-dec-2026)).
Row 2450. Placements are the agent's [A] unless marked.

| Piece | As built |
| --- | --- |
| **Who shares** | At each look of a computer with a running job, every other of the colony's computers **on the same data network** that has no job of its own, runs, could run this job (its speed at it above nought), and is not sharing another job counted in the last two looks. **The first running job to look takes a free machine** [A]: no balancing between two jobs that both want one |
| **How much it adds** | `ComputerJobRule.Shared`: the job's own machine's speed, plus **nine tenths** [authored, CK11] of the speed each sharer would run it at alone, with the sharer's own memory, graphics and mind. A job is never slower for being shared |
| **When it leaves** | The moment it is given a job of its own: the job it shared is settled first at the speed it had with it. A sharer that joined since the job's last look counts from that look [simplification: at most a look, 250 ticks, apart]. When the shared job ends, its sharers go back to idle or research help at their next look |
| **What it costs the sharer** | It is busy: its whole draw, its room's warming and its parts' wear, as if the job were its own. **Sharing comes before Help research when idle** [A] |
| **What the player sees** | The job's line: "Shared with N more computers on its network"; the sharer's line: "No job of its own: sharing ... with ..., until it gets one" |
| **Its cost** | At each look (every 250 ticks) of a computer with a job, one walk of its network's ports and a speed sum for each idle computer on it; nothing more for a computer with no job |
| **Where it lives** | `CompPhobosComputerJobs.Gather`, `SharedRateOf` and `Helping`; the sum in `ComputerJobRule.Shared`, with tests |

## Jobs and research help, as built (Framework 0.649)

Slice 7's first step: CK10 to CK12 and CK29, on Framework 0.649.0 and Radio Framework 0.435.0, with the owner's cards of 13 Dec 2026 (the third
round above). Placements and figures are the agent's [A] unless marked.

| Piece | As built |
| --- | --- |
| **A job** (CK10) | `Computing/Rules/ComputerJobRule.cs`, game-free with tests: speed is the machine's work an hour, times its graphics' multiplier for a wide job, a quarter without its memory (CK4 [authored]), times the share of full speed the shared model gives it (heat, wear, nought while stopped); a job keeps its units done and the tick it was settled to, as a transfer does |
| **Kinds of job are Defs with a worker** (CK12) | `PhobosComputerJobDef` (work, memory, wide, standing, the kind of notice that tells of its end) and `ComputerJobWorker` (still wanted, finish, offers for the player to add, a standing kind's work) in `Computing/ComputerJobs.cs`, open to other mods. **Research help** is the first kind; the recon work-up the second |
| **A queue per machine** (CK11) | `CompPhobosComputerJobs` on the desktop and the rack: one job at a time, in order; **Add a job** (the kinds' offers), **Queue** (run one first, or cancel it), and the pane's line: what runs, how far, how long left, and why it is slow ("short of memory", "stopped"). Settled at each look and whenever the queue changes. `ComputerJobKinds.Best` picks the working computer of a home that would have a job done soonest, for work that queues itself. **Shared work across a network** is built in Framework 0.659.0 ([as built](#shared-work-as-built-framework-0659)) |
| **Busy and idle** (CK9; a behaviour change) | **A computer draws its parts' whole draw while a job runs, and its idle third only while it has nothing to do**, replacing the "idle until jobs come" of 12 Dec 2026, so a busy machine warms its room and its heat stages come into play. The fitting window's heat and chip figures are now at work, the most a machine reaches |
| **Research help** (CK29; the owner's cards) | `ResearchHelpWorker`, a standing kind, behind **Help research when idle** on each computer: while nothing is queued, the current project, if it is of the industrial age or later and not of knowledge from the unknown [A], gains 5 points for each 100 units of work, reckoned as a researcher's are (the storyteller's research speed, the project's cost for the colony's age, the dev setting), until **machines have done a quarter of it**, a tally kept per project (`GameComponent_PhobosMachineResearch`) however many computers help. **The switch starts off** [A], so no computer in a colony draws more until asked; whether it should start on is in `config/decisions.json` |
| **Its notices** | On [the notice layer](../screens-and-first-steps/notices.md): **research help** when machines have done their share of a project, and **computer jobs short of memory** once for each job that starts short; a finished job by its kind's notice (one sender per kind of job, the owner's card) |
| **Its cost** (stated before it was built) | **One job's sum a computer at each look** (every 250 ticks, the timing section "computer jobs"); research help one more sum and a dictionary look. Nothing between looks; a busy computer is looked at fully by the shared model (it is "worked"), as a machine in use is |
| **Seen in play** | `computing.busy` with `busy` and `idle`, `computing.research-help` (with `share done`) (rows 2405, 2406); `computing.job-done` and `computing.job-short` (row 2407, with the dev action **Computers: queue two test sums (test)**, a kind of job for the test list only) |

**What the figures mean** [C, the sums]: a plain processor helping research gives 5 points an hour and a fast one 12.5; a rack of two fast
processors 25, about one researcher at speed 1 (20 points an hour). A project of 1,000 points takes machines' 250 in ten hours on that rack.

## The recon work-up, as built (Radio Framework 0.436)

Slice 7's second step: RS10 in [recon satellites](../space/recon-satellites.md), on CK10's queue and CK30's number work, with the owner's cards of
13 Dec 2026 ("Reads it, finds more"; "Automatic, plus by hand"; one sender per kind of job). Placements and figures are the agent's [A]
unless marked. Only the Radio Framework changed.

| Piece | As built |
| --- | --- |
| **The job** (RS10, CK10 [authored]) | `ReconRule.WorkUp`, game-free with tests: a wide look 50 units and 2 GB; a close look 500 units and 8 GB, wide work a graphics part speeds; a signals log 80 units and 1 GB; a quick look a quarter of its picture's work, in the same memory |
| **Finds more** (the owner's card) | A machine finds what a reader needing **three quarters of the eye's** plainness times sharpness finds (`ReconRule.ByMachine` 0.75 against `ByEye` 1 [authored]), so a coarse picture (a quick look, the strip's edge, a low sun) shows it more, and a siege or hard times show in a coarser picture. One reading, `ReconPictures.ReadAs`, serves the eye and the machine |
| **What changed** (RS10) | Against the place's last mark by the same sense, where an older picture made it: what is new and what is gone, as lines (`ReconRule.Changes`), or "nothing has changed". A line whose state changed (a town now in hard times) reads as one gone and one new [C, lines compared as words]. **Since Radio 0.591.0** things are compared, not lines, across every sense at the place, and a thing is gone only where the picture would have shown it (`ReconNewsRule`; [signals intelligence](../signals-and-defence/signals-intelligence.md), SI56) |
| **Queues itself, and by hand** (the owner's card) | `ReconWorkUps.Look`, beside the pictures' own look: each picture waiting on a home's store with no work-up queued goes to the working computer on the store's network that would have it done soonest (`ComputerJobKinds.Best`). **Add a job** offers a work-up of each picture on the store too. A picture a colonist reads first drops its job |
| **Its notice** | **Recon work-ups**, one sender, on [the notice layer](../screens-and-first-steps/notices.md): the computer, the picture, what it found and what changed. The radio log keeps the line, as an eye reading's. **Since Radio 0.591.0** a work-up finishes without a word, and what is new is told in one gathered report (`ReconNews`; SI57 to SI62) |
| **Its cost** (stated before it was built) | Nothing while no picture waits. Otherwise, every 250 ticks, a walk of each home's computers' queues and one sum for each picture not yet queued; the job itself is CK10's one sum a look |
| **Seen in play** | `radio.recon-workup-queued` and `radio.recon-workup` (row 2408); `radio.recon-workup-compared` with `same` and `changed` (row 2409) |

### The far-future research, first two (Radio Framework 0.437)

The owner's card of 13 Dec 2026 took all four projects; two are built, both changing the work-up's reading. Costs, places and figures are the
agent's [A] unless marked.

| Piece | As built |
| --- | --- |
| **Neural picture analysis** | Research after recon satellites and servers (Spacer, 3,000). **A work-up then needs half the eye's** (`ReconRule.ByNeural` 0.5 [authored]) and **lists its finds by threat**: a fight first, then what a faction hostile to the colony holds, then the rest (`ReconRule.Threat`; hostility read from the faction's name at the moment of reading) |
| **Picture fusion** | Research after neural picture analysis and recon radar (Spacer, 3,500). **A work-up joins the other pictures of its place on the home's store by other senses** (light, heat, radar; never a signals log), the nearest in time of each within six hours [authored]. A thing counts as shown by the sum of its plainness times sharpness in each picture that holds a thing of the same kind and name (`ReconRule.Fused` [authored: a plain sum, an approximation of joining evidence]), so a convoy too faint in a coarse light picture and in a coarse radar picture alone can show in both. **Each joined picture is read with it**, its mark made, and its own work-up dropped: the join is done in the one job's time [A, a simplification] |
| **Its cost** | Neural: a faction lookup by name for each thing in a picture, at the end of a job. Fusion: one pass over the waiting pictures at the end of a job. Nothing between jobs |
| **Seen in play** | `radio.recon-workup-neural` (row 2416); `radio.recon-fused` with the senses joined (row 2417) |
| **Still to build** | **Persona core analyst**: built in Framework 0.653.0 ([as built](#the-persona-core-analyst-as-built-framework-0653)); its rogue core is [built](#the-rogue-persona-core-as-built-framework-0656) (Framework 0.656.0). **Track prediction** (from several work-ups of one place, where a caravan, fleet or raid is heading and when, with a margin that grows with the gap between pictures): [built](#track-prediction-as-built-radio-framework-0448) (Radio Framework 0.448.0): pictures now keep the ID of each thing on the move |

## Where the code would go

- **Built, Framework 0.624.0**: `src/PhobosFramework/Rules/MachineHeatRule.cs` (heat for any machine, with `MachineHeatFigures`);
  `src/PhobosFramework/Computing/Rules/ComputerPartsRule.cs` (part roles, slots, sums, fitting refusals) and `ComputerWearRule.cs`
  (wear, disks by the room; `PartWearRule.cs` until 0.631.0); `src/PhobosFramework/Computing/PhobosComputerExtensions.cs` (`PhobosComputerPartExtension` on an item,
  `PhobosComputerChassisExtension` on a building, read into the rules' figures, with config errors for impossible figures). Tests in
  `tests/PhobosFramework.Rules.Tests`; `tests/test_computing_kit_apart.py` holds `Computing/` apart from the radio (CK36). **No Def of
  ours uses the extensions yet**, and the names are not yet promised in `docs/modding/stability.md`.
- **Framework, `Computing/`** (the kit, to come): the computer system on the shared model (`CompPhobosMachine`; worn hours as readings
  that rise, the ladder as stages, the draw as MS6's), jobs, files, the network
  graph, cable and switch logic, the windows on the UI kit. **`Rules/`** to come: `ComputeRule` (memory per job, shared work),
  `TransferRule` (slowest hop; DL2's sums, which move here from Radio in the same change as their second user), game-free with tests.
- **Framework, heat**: one system of the shared machine model (MS13), not a comp of its own (the owner's card of 12 Dec 2026).
- **Radio Framework** (content and radio): the desktop, the rack, the access point, the adapter, the parts as items and their
  bench; wireless by the link budget; the gateway; the noise devices; the uses that are radio's (CK28, CK31).
- **Other mods of ours**: Weather's forecast job, Medical's and Chemistry's models, each in its own mod, each on the owner's word.
- **Built, Framework 0.631.0**: `Computing/ComputerSystemWorker.cs`, `Machines/MachineHeatWorker.cs`, `Machines/MachinePartStages.cs`
  and the two systems in `mods/PhobosFramework/Common/Defs/Phobos/Framework/Computing.xml`.
- **Settings**: "Machines slow and stop when too hot" (MH8), built in Framework 0.631.0 and told to the owner. A failed disk's lost
  data has none, by the owner's choice (CK8).

## What a next game would need

The three rules (heat, work, transfer) are game-free and would serve any game with machines. Rooms, power nets, comps and the bench
are RimWorld's. A second game brings its own "what is the room's temperature" and "who is on this network".

**Linked from [mail and data from anywhere](remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): RMD1 to RMD8 make a desktop on the network a full mail and voice desk, which needs what crosses the way out (CK18, CK28); RMD26 leans on the wireless access point (CK22); X30 notes that remote access is the rogue core's way out.

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV13 and SV17 to SV22: a mind as a file that is copied (CK16), stored minds in the mind slot, and what a rogue core may do to one. [SV13's plan](../other-mods/altered-carbon-plans.md#backup-by-link-sv-s7) (28 Dec 2026) needs only the store as built; CK16's copies are welcome and not waited for.

**Linked from [D'thorga Genomes](../medical/genomes.md)** (29 Dec 2026, design only): GN17: the store's kinds are a closed list of three in code (`DataFileKind`: picture, mail, copy), so a file from another mod needs a kind it can add. The patient chart ([mail and data from anywhere](remote-mail-and-data.md), RMD13) needs the same; whichever is built first opens it for every mod.

**Linked from [research, letters and payback](research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): CK29's cap is built at a quarter of a project. Card `rw-outside-help` asked whether that and the 40% a town may do stay two caps or become one. **Answered** [O, 29 Dec 2026: "New ways are extra"]: both caps stay as built, and each new way of helping a project in that record adds its own small share above them; at most 5% a way and 15% together (card `rw-extra-share`, answered the same day). Nothing built changes. "Hours on the colony's computers" would be a kind of ask (RW1).

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026, design only): CK32 asked for its own record first: Part C there is that record (protection by levels, breaking as a job on a computer, keys and captured books), held by slice `si-s7`. The intercept as a kind of file (SI7) needs the same open list of kinds that GN17 and the patient chart need. **A job may finish with nothing to tell** (SI62, slice `si-nf-s1`, with the owner's go of 29 Dec 2026): the recon work-up is its first user.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (13 Dec 2026):** the game-free rules are built (Framework 0.624.0): heat for any machine (`MachineHeatRule`, MH1 to MH4 and
MH8's switch), a computer's sums and fitting refusals (`ComputerPartsRule`, CK1 to CK7, CK9's idle draw) and part wear
(`ComputerWearRule`, CK8), with the two XML extensions a modder puts parts and a chassis in. **On the shared machine model since
Framework 0.631.0** ([as built](#on-the-shared-model-as-built-framework-0631)): the computer system and the heat system (MH1 to MH6,
MS13), the fitting window (CK9), the wear ladder as stages (CK8) and the setting (MH8). **The first machines are built** (Radio
Framework 0.419.0, Framework 0.633.0; [as built](#the-first-machines-and-parts-as-built-radio-framework-0419)): the desktop and server
rack (CK1) and sixteen parts, with the owner's picked pictures, the rack drawn by how full it is, idle until jobs come (the owner's
answer of 12 Dec 2026). **The data network is built** (Framework 0.637.0, Radio Framework 0.424.0; slice 6's first part,
[as built](#the-data-network-as-built-framework-0637)): data cable and hidden cable, the switch, network cards that join, and a radio station
as the way out. **Files and the home's store are built** (Framework 0.640.0, Radio Framework 0.427.0; slice 6's second part, first step,
[as built](#files-and-the-homes-store-as-built-framework-0640)): one transfer sum and one store sum shared with the radio, recon pictures and
mail as files, a rack as its home's store, the two full-store settings, and recon pictures read at a desktop; copies, lessons and drawings
waiting to be printed as files, printed at a desktop too (Framework 0.643.0, Radio Framework 0.429.0). **A computer's queue of jobs and research help are built** (Framework 0.649.0, Radio Framework 0.435.0; slice 7's first step,
[as built](#jobs-and-research-help-as-built-framework-0649)), its notices on [one notice layer for all](../screens-and-first-steps/notices.md). **The recon work-up is built** (Radio Framework 0.436.0; slice 7's second step,
[as built](#the-recon-work-up-as-built-radio-framework-0436)), with two of the four far-future research projects (Radio Framework 0.437.0).
**The persona core analyst is built** (Framework 0.653.0, Radio Framework 0.441.0; [as built](#the-persona-core-analyst-as-built-framework-0653)): a mind
part role, a rack's mind slot, and the game's persona core as the part. **The rogue persona core is built** (Framework 0.656.0, Radio Framework 0.446.0;
[as built](#the-rogue-persona-core-as-built-framework-0656)), behind a setting that starts off. **Track prediction is built** (Radio
Framework 0.448.0; [as built](#track-prediction-as-built-radio-framework-0448)), from the owner's fourth round of cards. **Shared work is built**
(Framework 0.659.0; [as built](#shared-work-as-built-framework-0659)), the rest of slice 7. **Disk arrays are built** (Framework 0.661.0, Radio
Framework 0.452.0; [as built](#disk-arrays-as-built-framework-0661)), slice 6's third part, with the owner's sixth round of cards; a store's failed disk now
loses its files. Not built: what crosses the way out (the rest of slice 6's second part), CK16's copies to a second rack and to tape (after arrays,
the owner's card),
a satellite's memory fitted before launch (the owner's answer of 13 Dec 2026, [below](#the-owners-cards-of-13-dec-2026)),
and MS15's measured cost. The owner's cards of 13 Dec 2026 are [below](#the-owners-cards-of-13-dec-2026). Rows CK1 to CK39 (computers) and MH1
to MH8 (machine heat). Both rounds of the owner's cards of 10 Dec and the build order are in
[the round's page](../archive/satellites-and-computers-2026-12-10.md); the cards of 12 Dec are [below](#the-owners-cards-of-12-dec-2026). The
figures against real sources: [computers-kit-sources.md](../archive/computers-kit-sources.md).
**From 12 Dec 2026 the whole kit, its built rules included, is held to [the one systems model](../machines-and-chemistry/machine-systems.md) wherever it fits**
(the owner's rule: [on the shared model](#on-the-one-systems-model-the-owners-rule-of-12-dec-2026)).
A working mock-up of the parts, heat, power and transfer figures is a private page, linked under [the mock-up](#the-mock-up).

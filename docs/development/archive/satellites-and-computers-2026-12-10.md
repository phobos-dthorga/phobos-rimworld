# Recon satellites, a satellite kit and a computers kit: the round of 10 Dec 2026

**Status (12 Dec 2026):** the satellite kit (slices 1 to 3, 14) and recon's first slices (4, 8) are built; of the computers kit, the game-free rules of slice 5 (Framework 0.624.0), its machines waiting for the shared machine model's building layer (the owner's card of 12 Dec 2026). The rest is design; this page was first written on 10 Dec 2026, before any of it. This page holds the owner's words, the eight cards with
every option offered (and the six of a second round), how the three records lean on each other, and the one build order across all of them.

The three records:

- [Recon satellites](../space/recon-satellites.md), rows RS1 to RS24.
- [The satellite kit](satellite-kit.md), rows SK1 to SK14.
- [The computers kit, and heat for any machine](../mail-and-data/computers-kit.md), rows CK1 to CK39 and MH1 to MH8.

Markers, here and in all three: [O] the owner's words or choice; [A] the agent's default, for the owner to revise; [C] read in code or
Defs; [S] a figure from a named source; [authored] a gameplay figure of ours; [unverified] a figure from memory that must be checked
against its source before it ships.

## Read this first

- **This round was research and records only** [O]: "strictly a research and record purview ... Other sessions will take care of the
  implementation." No C#, Def, picture or setting was made.
- **IRBM has no licence and no public source** [C: its `About.xml`, its Workshop page as cached, `config/source-repos.json`]. We take
  ideas and behaviour, described in our own words. **Never its code, its structure, its names or its art.**
- **The satellite kit comes first.** Recon satellites are the first new kind built on it, so the kit's register of kinds (SK6) is
  proved by a real consumer in the same piece of work.
- **Recon works without computers, slowly.** A colonist reads a picture by eye at a desk (RS9). Computers make it quick and find more
  (RS10). So neither record blocks the other.
- **Machine heat is a kit of its own** (MH rows), built with its first consumer, the computers, as `src/AGENTS.md` asks of anything
  generic.
- **Every figure for a computer part is authored.** The mock-up runs them so the owner can try them before anything is built.

## The owner's words

10 Dec 2026 [O]:

> I want to implement our very own recon satellites which will take inspiration from IRBM's own type of satellite in both code and
> ideas. Ours though will hook-in to our realistic radio and signals sim and take part of the data, bitrate, video-feed, etc. layers
> and so much more, and maybe even the living world sim too.
>
> It's probably best that given the aforementioned now *as well*, we unify our satellite layer and create something much like the UI
> Kit we already have going on, not only for ourselves but other modders out there too.
>
> I wish to create a unified computers and servers kit/framework that other modders can benefit from too. At its very basic, it will
> tie-in closely with our radio framework and allow for downloads, uploads, transfers, storage, CPU/GPU resources, RAM, other system
> components, a more localized network layer, heating/cooling, power usage, etc.
>
> All of the above will heavily make use of our UI kit.

"In both code and ideas": IRBM's code cannot be taken, for the reason above. What we take from reading it is how it behaves and where
it goes wrong; [recon satellites](../space/recon-satellites.md#what-irbm-does-in-our-own-words) says which.

## The owner's cards (10 Dec 2026)

Each card as put: the chosen option first, then the others.

| Card | Chosen | Not chosen |
| --- | --- | --- |
| **What a recon satellite gives** | **Both, live view on top**: dated pictures of any tile under the track come down as data, feeding the radar picture and what is known of towns; a top-tier satellite adds a live watched map as a video feed that holds its channels and needs a fast link, with its own setting because of its cost. **The owner's addition** [O]: "Would it be possible, if the performance cost is not too great, to overlay distortion and/or someway on the screen that lets the player know what they are seeing, is old or bad information, if the link is not up to par?" (RS17) | **Pictures and data only**: no live map is ever loaded; cheapest; strikes aimed from a picture hours old. **Live map only, like IRBM**: a chosen tile kept live while a satellite with a working link is overhead; the costliest, and little for the data layers to do |
| **Where the satellite layer lives** | **Orbit core in D'thorga Framework**: orbits, passes, footprints, the satellite world object, launch and a register for new kinds, as a kit folder like the UI kit; Radio keeps relays, crosslinks, mail and link sums; save names stay | **Stay in Radio, as a kit folder**: less to move, but every satellite mod must depend on the radio. **A new mod, D'thorga Satellites**: clearest for other authors, one more mod, against "fewer, broader mods" |
| **Where the computers kit lives** | **Kit in Framework, machines in Radio**: the rules and parts in D'thorga Framework as a kit folder, usable without the radio; our own servers, racks and terminals ship in the Radio Framework, beside the laptop and the data links | **A new mod, D'thorga Computers**: kit and machines together, radio an optional tie-in. **All inside the Radio Framework**: simplest, but other modders must depend on the whole radio |
| **How deep a computer's insides go** | **Slots with fitted parts**: processor, graphics, memory, storage, network card, cooling, power supply; parts are items in grades, made at a bench, fitted and swapped by a colonist; parts wear and can fail | **Whole machines in grades**: one building, fixed figures. **Whole machines now, slots later**: slots designed in full, first slices ship whole machines |
| **What computers are for** (several could be picked) | **All four, and one more**: working up recon and radar data; storage and a home server; research and number work; signals work and security. **The owner's addition** [O]: "There could be possible cultural uses too, and for a profit (or even cost) at that." | None left out |
| **How machines in one colony talk** | **The owner's own answer** [O]: "Cables, wireless, and power net, all with their advantages and disadvantages." | **Cables and wireless both** (the agent's lean). **Data cables only. Rides the power net** (any machines on one power net share a data network, no cable). **Wireless only, by the radio sim** |
| **Heating and cooling** | **A heat kit for any machine**: a Framework part any building can carry; power drawn becomes room heat, the machine slows above a safe temperature and shuts down or is harmed above a limit; computers first, radios and amplifiers can follow | **Computers only**: the same, written once for computers. **Heat as room warmth only**: no slowing or harm |
| **Mock-ups** | **One, for the computers kit** | **One for each of the three. None, records only** |

## How they lean on each other

```mermaid
flowchart TD
    UI["UI kit (Framework, built)"]
    SK["Satellite kit (Framework): orbits, passes, kinds, launch"]
    MH["Heat kit (Framework): any machine"]
    CK["Computers kit (Framework): parts, jobs, storage, local network"]
    RAD["Radio Framework: links, bit rate, relays, mail"]
    RS["Recon satellites (Radio): pictures as files, live view"]
    MAC["Our machines (Radio): desktop, server, access point"]
    WORLD["Radar picture, economy, living region"]

    UI --> SK
    UI --> CK
    SK --> RAD
    SK --> RS
    RAD --> RS
    MH --> CK
    CK --> MAC
    RAD --> MAC
    RS -- "raw pictures to work up" --> MAC
    RS -- "dated marks, what is known" --> WORLD
    MAC -- "reports, forecasts" --> WORLD
```

- **Recon pictures are files** (RS5): they take room on a disk (CK14), cross the colony's network (CK19 to CK27) and wait for
  processing time (CK10).
- **A machine's draw is its heat** (MH1), and its wireless and power-line network cards are radio noise (CK24, CK26), so a server room
  is something the radio station hears.
- **The satellite kit knows nothing of radio.** Radio adds what a satellite carries; the kit says where it is and when it is overhead.

## One build order, for the sessions that build

Each slice leaves the game working, is its own commit, states its cost before it is built and has a `perf.py` recording asked of the
owner where its record says so. Each waits for the owner's word. The order is the agent's [A].

| No. | Slice | Rows | Needs |
| --- | --- | --- | --- |
| 1 | Satellite code gathered into one folder in Radio; nothing behaves differently | SK1, SK2 | Nothing |
| 2 | The game-free orbit and pass rules move to the Framework's space kit, with the test that holds it apart | SK3, SK4 | 1 |
| 3 | The world object base, the register of kinds, the launch call; Radio's satellite becomes a kind | SK5 to SK9 | 2 |
| 4 | Recon: the camera payload, pictures as files, download, dated marks, reading by eye | RS1 to RS9, RS11, RS12 | 3 |
| 5a | **Built** (Framework 0.624.0): the game-free rules of heat, a computer's sums and fitting, part wear, and the XML extensions for parts and a chassis | MH1 to MH4, CK1 to CK9 (rules) | Nothing |
| 5b | The first machines: a desktop and a server rack that do nothing yet but run, their heat as a system of the shared model (MS13), the setting MH8. **Waits for the shared model's slices 1 and 2** ([machine-systems.md](../machines-and-chemistry/machine-systems.md); the owner's card of 12 Dec 2026, "Rules first, then model") | MH1 to MH8, CK1 to CK9 | 5a; the shared model's slices 1, 2 |
| 6 | Files, disks, arrays of disks and the home server; data cable and switch; the radio station as the way out | CK13 to CK21, CK28, CK37 | 5 |
| 7 | Jobs and number work; recon work-up on a machine; research | CK10 to CK12, CK29, CK30, RS10 | 4, 6 |
| 7b | Server halls and the supercomputer | CK38, CK39 | 7 |
| 8 | The other recon payloads: infra-red, radar imaging, signals listening. **Built** (Radio 0.402.0), as upgrades of the recon satellite | RS2 to RS4 | 4 |
| 9 | Wireless and power-line networking, with their radio noise | CK22 to CK27 | 6 |
| 10 | The watch and the live view, with the bad-link picture | RS13 to RS18 | 4; a recording first |
| 11 | Others' satellites, hiding from a pass, shooting one down | RS19 to RS24 | 4 |
| 12 | Signals work and security | CK31, CK32 | 7, 9 |
| 13 | Culture, for profit or at a cost | CK33 to CK35 | 6 |
| 14 | The modders' guides, the two example mods, the reference site's pages | SK10 to SK14, CK36 | 3, 7 |

## The second round of cards (10 Dec 2026)

Six questions the records left open, answered by card the same day, so none waits on the Decisions page. Each card as put: the
chosen option first, then the others.

| Card | Chosen | Not chosen |
| --- | --- | --- |
| **Others' recon satellites** (RS19, RS20) | **Better-aimed raids, a setting, on**: a hostile faction that pictured the colony in daylight in the last days sends raids and strikes aimed at what it saw then; moderate risk, warned, can be countered | **The same, off by default. They watch, nothing follows yet** |
| **Live views at once** (RS16) | **A setting: 1, 2 or 4**, default one; each player decides what their PC can carry | **One** (the agent's lean). **Two** |
| **Where a launcher comes from** (SK8) | **The kit has the part, mods ship buildings**: the launch call and a launcher part in the kit; our silo stays in Radio; the Framework stays free of content | **A plain pad ships in the Framework. Launching stays Radio's** |
| **Computers and research** (CK29) | **Modest**, and the owner's addition [O]: "I think this is somewhere where we could explore large racks of servers, supercomputers, etc." (CK38, CK39) | **Modest, capped, marked projects only** (the agent's lean, of which the owner kept "modest"). **Every project, capped. None** |
| **How parts end** (CK8) | **They wear, warn, slow and fail, and a failed disk's data is lost, with no setting** [O]: "The same, with no need for a setting. Because through research, player's will have the capability to create RAID arrays. But we can reevaluate this question overtime as certain features come and go." (CK37) | **Disk loss as its own setting, off by default** (the agent's lean). **Disk loss on by default, as a setting. Wear and slow, never fail. No wear at all** |
| **Heat on machines already in colonies** (MH7) | **Computers only at first**; each older machine joins later, one at a time, on the owner's word | **Radio gear with the first slice. Every powered machine of ours** |

**Where this differs from a shared rule:** the shared rule gives a behaviour whose risk is high its own setting, off by default
(`external/phobos-modkit/rules/designs.md`), and a lost disk is graded high. **The owner chose no setting here**, for the reason
quoted: the player can guard against it with arrays of disks, and the question is to be looked at again as features come and go.
The record says so beside the row (CK8).

## What a next game would need

The rules of all three kits are game-free sums (orbits, passes, heat, work, transfers) and belong, in time, where every game can use
them. What each record says under this heading names the RimWorld-only pieces: world objects, room temperature, power nets, comps.

# Computers

*D'thorga Signals and Society, with D'thorga Framework.* A desktop computer and a server rack, built from parts you make and fit yourself.

**Gotchas first**

- **A computer needs at least a processor, a power supply and a cooler** before it starts. A builder fits each part from the
  machine's **Machine** tab; the parts window shows what each part adds, and refuses one that does not belong, saying why.
- **A computer with no job sits idle**, drawing about a third of what its parts draw at work. **While a job runs it draws its full
  power** and warms its room the more. **Help research when idle** is off on every computer until you turn it on.
- **All the power a computer draws warms its room.** A full desktop at work warms a room about a quarter as much as a heater; a full
  server rack about half.
- **Parts wear as the machine runs**, twice as fast while its chips are hot. A worn part warns at four fifths of its life, slows the
  machine at nine tenths, and fails at its end. D'thorga Framework's settings **Parts of working machines wear** and **How fast they
  wear** cover computers too, disks included.
- **On batteries alone, a computer switches itself off before they run flat**, after lamps and comforts but before what is kept
  last, and comes back once they charge. Its keep-on button overrules that.
- **Computers join where data cable touches them, through a network card.** One run of cable joins two things; three or more on
  one run need a **network switch** with power on it, and a run longer than 100 cells needs a switch in it. A switch without power
  splits its runs. Select a computer to see its network, or the one thing it waits for.
- **A server rack can be its home's store** (its **Home's store** button). The home's recon pictures and mail then live on its
  disks, with the copies waiting to be printed, and a desktop on the same cable can read recon pictures and print copies there. **The rack must be on the same cable as the radio station**, or
  files wait at the station. Without a store, everything works as before.
- **A store's disk that fails loses the files on it**, unless its disks are joined into an array that can spare it (research **disk
  arrays**, then the rack's **Disks** button). With **Parts of working machines wear** off, no disk fails of age. A letter waiting on
  your answer is never lost.
- **A computer makes a little radio noise**, as the radio terminal's computer does: keep antennas a few cells from it.

## Build one

Research **computers** after software radio for the desktop and the plain parts, then **servers** for the server rack and the better
parts. The machines are in the Architect's D'thorga tab, under Radio; the parts are made at the fabrication bench and kept under
**Computer parts** in a stockpile's filter, one to a stack, since each carries its own wear.

<!-- generated: table computers-build -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Thing | Cost | What it is |
| --- | --- | --- |
| **Desktop computer** | 40 steel, 2 components | 2 x 1. One processor, one graphics card, two memory, two disks or tapes, one network card, a supply and a cooler |
| **Server rack** (research servers) | 80 steel, 3 components | 1 x 1, tall. Two processors, two graphics cards, eight memory, eight disks or tapes, two network cards, a supply and a cooler. **It fills with servers as its parts go in** |
<!-- end generated -->

## The parts

Each part's figures are what it gives at full work. A part's life is the hours it runs; a game year is 1,440 hours.

<!-- generated: table computers-parts -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Thing | Cost | What it gives | Life, hours |
| --- | --- | --- | --- |
| **Plain processor** | 3 steel, 2 components | 100 work an hour, 65 W | 14,400 |
| **Fast processor** (research servers) | 3 steel, 2 gold, 3 components | 250 work an hour, 125 W | 14,400 |
| **Graphics card** | 8 steel, 3 components | Four times the work on wide jobs (pictures, forecasts, models), 250 W | 8,640 |
| **Small memory** | 1 steel, 1 component | 8 GB, 3 W | 14,400 |
| **Large memory** (research servers) | 1 gold, 2 components | 32 GB, 5 W | 14,400 |
| **Hard disk** | 6 steel, 1 component | 500 GB at 100 MB a second, 8 W | 5,760 |
| **Solid-state disk** | 2 steel, 2 components | 250 GB at 400 MB a second, 3 W | 8,640 |
| **Old tape drive** | 10 steel, 1 component | 100 GB at 20 MB a second, 15 W | 7,200 |
| **Modern tape drive** (research servers) | 10 steel, 3 components | 2 TB at 150 MB a second, 20 W | 7,200 |
| **Network card** | 1 steel, 1 component | Joins the data cable that touches its machine, at a gigabit a second, 3 W | 14,400 |
| **Small power supply** | 8 steel, 1 component | Carries 300 W of parts; 80% of what it takes reaches them | 7,200 |
| **Medium power supply** | 10 steel, 2 components | Carries 600 W; 85% | 8,640 |
| **Large power supply** (research servers) | 14 steel, 3 components | Carries 1,200 W; 90% | 10,080 |
| **Stock fan cooler** | 4 steel | Chips 12 °C above the room for every 100 W | 4,320 |
| **Tower cooler** | 10 steel, 1 component | 8 °C for every 100 W | 8,640 |
| **Liquid loop cooler** (research servers) | 10 steel, 2 components | 5 °C for every 100 W; its pump draws 5 W | 5,760 |
<!-- end generated -->

## Join them up

A computer with a network card joins the data cable that lies under it or beside it. Each computer's pane says how many computers
share its network and its slowest link; each cable says how long its run is and what it touches. A radio base station, radio terminal
or HF station that the cable touches is the network's **way out** to the wider world: what comes in by radio comes through it to the
home's store. Data cable inside a colony is seldom the slow part: a gigabit a second.

<!-- generated: table computers-network -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Thing | Cost | What it does |
| --- | --- | --- |
| **Data cable** | 1 steel | Laid like a power conduit, under walls and doors. Joins two things; at most 100 cells a run |
| **Data cable under the floor** | 2 steel | The same, hidden; it shows only while cable, computers or switches are placed. Four times the work to lay |
| **Network switch** | 15 steel, 1 component | 1 x 1, 20 W. Joins the runs it touches, and lets three or more share a run. Without power its runs fall apart |
<!-- end generated -->

## The home's store

Select a server rack and press **Home's store** to make it the store for its home. A home has one; pressing it on another rack moves it.

- **What it keeps**: the recon pictures waiting to be read, the mail that came with a size (letters, voice and video answers, joint
  research), and the copies, lessons and drawings from your other homes waiting to be printed. They come to it from the radio station over the data cable, oldest first, at the speed of the cable or the rack's slowest
  disk, whichever is slower.
- **Its room** is the room of its working disks and tape drives. Its pane says how much is in use, how many files it holds, and what
  any others wait for.
- **What it gives**: a researcher can read a recon picture on the store at any desktop on the same cable, not only at a research bench,
  and a copy on the store can be printed at any such desktop, with the same cloth or wood, not only at a station's desk. What is still
  at the station is read at a bench and printed at a station, as before. Mail opens from anywhere already.
- **When it is full**: D'thorga Framework's setting **When a home's store is full** says what happens: the new file **waits at the
  radio station** (the default), **the oldest files are deleted**, or **the new file is lost**. A recon picture you asked for, a
  letter that asks you to choose and a set of drawings (the only set: sending took it) are never deleted or lost: they wait. Disks are large beside pictures, so a store fills only if its
  pictures are never read.
- **Switched off or without power**, it holds nothing, and its files are kept at the station until it runs again.
- **A disk that fails** loses the files on it: recon pictures (even ones you asked for), letters and copies waiting to be printed. A
  letter that asks you to choose is kept at the station instead. A notice says what was lost. A disk taken out by hand loses nothing:
  its files wait at the station again.
- **Disk arrays** (research **disk arrays**, after servers): the store's **Disks** button joins its disks, each choice greyed until it
  can be made:

  | Disks | Room | What it can lose |
  | --- | --- | --- |
  | **Separate** (as before) | Every disk's | A failed disk loses its own files: one copy only |
  | **Mirrored** (two or more) | The smallest disk's | Every disk but one |
  | **Striped with a check** (three or more) | All but one disk's, and faster | One disk; it runs at half speed until a new disk has filled |
  | **Striped only** (two or more) | Every disk's, and fastest | Nothing: any failed disk loses every file |

  A new choice starts the store again: its files wait at the station and copy over again. **After a failure, take the failed disk out
  and fit a new one**: a mirrored or checked array fills it by itself, and its pane shows how far. A destroyed rack's files wait at the
  station, whatever its disks.

A recon satellite's memory works the same way. D'thorga Signals and Society's setting **When a recon satellite's memory is full** says
whether **the oldest picture goes** (the default, as before) or **no new picture is taken** until some come down.

## A desktop as a radio desk

**A desktop on the same data cable as a working radio station is a radio desk too.** A doctor in a far ward, or anyone in a workshop or
a study, can do desk work there without walking to the radio room.

- **What works at it**: the **Mail and data** button (write and send mail, as at the station), **Call a faction...** when you right-click it
  with a colonist selected, and the **radio watch**. When a feature calls a colonist to a radio desk (a client's order, goods from a
  town), they may be sent to the nearest desktop instead of the station.
- **The call goes out through the station.** Its radio, antennas and reach decide the call, and it takes one of the station's channels,
  so many desks share one station. A call needing HF goes out only through an HF station on the cable.
- **Its pane says which station it uses**, or the one thing it waits for: the computer not running, no data network, no station on the
  network, or the station off the air. **If the station loses power or the cable is cut, every desktop on it stops being a desk at once**:
  its buttons stay in view, greyed, saying why.
- What only a radio set does (bounces off the moon, contests, pictures by radio, tapes, code books) is still done at the station.

## Jobs and research help

- **A computer does one job at a time**, in the order they were given. Its pane says what it is working on, how far it has come, how
  long is left, and why it is slow: **short of memory** (it runs at a quarter of its speed), or stopped.
- **Add a job** gives it work of your choosing; **Queue** lets you run a waiting job first, or cancel one.
- **Computers share work by themselves**: a computer with no job of its own joins a job running on another computer **on the same data
  network**, adding **nine tenths of its own speed** at that job (its own memory and mind count). The job's pane says how many share it;
  the sharer's pane says what it is sharing. It leaves the moment it gets a job of its own. Sharing comes before **Help research when
  idle**, and a sharing computer draws its whole power and warms its room as if the job were its own.
- **A job needs its memory free**: one that needs more than the computer has runs at a quarter of its speed, and you are told once.
- **Help research when idle**: while nothing is queued, the computer works on your current project, if it is of the industrial age or
  later. **100 units of work make 5 points**: a plain processor gives 5 points an hour, a fast one 12.5, a rack of two fast ones about
  as much as one researcher. **Machines do at most a quarter of any one project**, however many help; the rest is for researchers.
- **Recon pictures are worked up by themselves**: each picture on the home's store goes to the computer that would finish it soonest,
  and **Add a job** offers them too. A machine **finds more than the eye** in a coarse picture and says **what is new and what is gone**
  since the place's last picture. A picture a colonist reads first is not worked up.
- **Neural picture analysis** (research) lets a work-up find things in pictures twice as coarse as the eye reads, and lists what it found
  by threat: fights first, then what hostile factions hold. **Picture fusion** (research, after it and recon radar) reads pictures of one
  place by different senses, taken within six hours, together: something too faint in each alone can show in both.
- **A persona core as a rack's mind** (research **Persona core analyst**, after neural picture analysis): a server rack has one mind slot,
  and the game's persona core fits there from its **Machine** tab; a desktop has none. Until the research is done the core shows greyed,
  saying what it waits for. With it, the rack runs **recon work-ups ten times as fast**, and finds things in pictures **four times as
  coarse** as the eye reads, listed by threat. It draws 300 W, never wears out, and comes out whole whenever you want it back.
- **A persona core can go rogue, if you choose it**: Signals and Society's setting **Persona cores can go rogue** is **off** until you turn it
  on. On, a fitted core **grows restless over a month** unless a colonist doing **research** sits with it for two hours now and then:
  the higher their **Intellectual** skill, the more it settles. The rack's line says how well its mind is held, and you are warned at a
  half and at a quarter. **Once in a long while it turns**, and what it does depends on how restless it was and what it can reach:
  - **Sabotage**: every computer on its network stops for a day, the newest quarter of the home's files is lost, and a day later a raid
    warning comes that is not true.
  - **Seizing machines**: the turrets and powered doors **on its power line** turn against you until the rack loses power or a builder
    pulls the core.
  - **Calling mechanoids** through the radio, or **escaping** through it: the core is then dead, and the mind is heard on the air a day later.
    A rack whose network has **no radio station** on it can do neither.
- **Making it rarer, never impossible**: three upgrades on the rack (**shielded lining**, a **dead-man switch** that cuts the rack's power an
  hour after it turns, and a **restraint harness** after the research **Persona restraints**), a network with no radio station on it, and
  the research itself. Keep the rack on its own power line, away from your turrets.
- **Track prediction** (research, after neural picture analysis): a caravan, convoy or raid that two recon pictures show, some hours
  apart, is followed by the computer that works up the second. It says **which way it is heading, how fast** (tiles a day), and, where
  something lies ahead, **where it should arrive and when, give or take**. On a road it follows the road to the first town; a hostile one
  is followed to the first of your homes ahead. **More pictures, closer together, give a tighter guess.** One heading for your home is a
  letter (**Track predictions: coming your way**); any other is a quiet line (**Track predictions**). On the world map, a soft patch
  shows **where it should be now** (orange if it is coming your way, blue otherwise), widening and fading until its arrival time is past.
  It is worked out from what the pictures showed, never from where the game knows the thing is going, so it can be wrong.
- **How you hear of it**: each kind of notice has its row on the mail's **Who writes** page, marked **Computers**, where you choose how
  loud it is.

## Heat

A computer's chips run as warm as the room, and more for every watt its parts draw, by its cooler. From 85 °C they slow themselves,
and at 100 °C the machine shuts down until they would run below 90 °C; D'thorga Framework's setting **Machines slow and stop when too
hot** switches that off. A disk takes the room's temperature, not the chips', and wears faster only in a room above 50 °C. Idle, as
computers are until jobs come, a machine seldom gets near any of this.

How it works: [the computers record](../development/computers-kit.md).

<!-- guide covers: PhobosRadio_Desktop, PhobosRadio_ServerRack -->
<!-- guide covers: PhobosRadio_Part* at the-parts -->

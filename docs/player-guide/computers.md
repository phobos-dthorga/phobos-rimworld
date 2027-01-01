# Computers

*D'thorga Signals and Society, with D'thorga Framework.* **A desktop computer and a server rack, built from parts you make and fit yourself.**

**Gotchas first**

- **A computer needs at least a processor, a power supply and a cooler** before it starts.
- **All the power a computer draws warms its room.** A full desktop at work warms a room about a quarter as much as a heater; a full
  server rack about half.
- **Parts wear as the machine runs**, twice as fast while its chips are hot. A worn part warns at four fifths of its life, slows the
  machine at nine tenths, and fails at its end. D'thorga Framework's settings **Parts of working machines wear** and **How fast they
  wear** cover computers too, disks included.
- **A network switch that is off or without power cuts the cable it stands on.** An ordinary network needs no switch.
- **A server rack that is its home's store must be on the same cable as the radio station**, or files wait at the station.
- **A store's disk that fails loses the files on it**, unless its disks are joined into an array that can spare it (research **disk
  arrays**, then the rack's **Disks** button).

## Build one

1. Research **computers** (after software radio) for the desktop and the plain parts, then **servers** for the server rack and the
   better parts.
2. Build the machine: Architect's D'thorga tab, under Radio.
3. Make the parts at the fabrication bench. They are kept under **Computer parts** in a stockpile's filter, one to a stack.
4. Fit them from the machine's **Machine** tab, with **Change parts**: a builder fits each part. **Point at a part first**: the dials show
   what it would do to the load, the heat and the speed. One that does not fit says why.

- **Keep antennas a few cells from it**: a computer makes a little radio noise, as the radio terminal's computer does.
- **On batteries alone, a computer switches itself off before they run flat**, after lamps and comforts but before what is kept
  last, and comes back once they charge. Its keep-on button overrules that.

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

- **Data cable works like a power conduit**: one run joins everything it touches, at any length. Place one kind over another to swap it.
- **A computer with a network card joins the data cable that lies under it or beside it.**
- **Cable under the floor shows while you build anything that joins it.** To take cable up, use **Deconstruct data cable** in the Radio tab,
  which shows it too.
- **A radio base station, radio terminal or HF station that the cable touches is the network's way out**: what comes in by radio
  comes through it to the home's store.
- **Select a computer** to see its network, or the one thing it waits for. **Select a cable** for how long its run is.
- Data cable inside a colony is seldom the slow part: a gigabit a second.

<!-- generated: table computers-network -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Thing | Cost | What it does |
| --- | --- | --- |
| **Data cable** | 1 steel | Laid under walls and other buildings |
| **Waterproof data cable** | 10 steel | The same, through shallow water or mud |
| **Data cable under the floor** | 2 steel | The same, hidden. Tougher, does not burn, and raiders leave it alone; eight times the work to lay |
| **Network switch** | 15 steel, 1 component | 1 x 1, 20 W. Carries the cable on while it has power, and cuts it when it has none |
<!-- end generated -->

## The home's store

**Select a server rack and press Home's store** to make it the store for its home. A home has one; pressing it on another rack moves it.
Without a store, everything still works.

- **What it keeps**: the recon pictures waiting to be read, the mail that came with a size (letters, voice and video answers, joint
  research), and the copies, lessons and drawings from your other homes waiting to be printed.
- **How files reach it**: from the radio station over the data cable, oldest first, at the speed of the cable or the rack's slowest
  disk, whichever is slower.
- **Its room** is the room of its working disks and tape drives. Its pane says how much is in use.
- **What it gives**: a recon picture on the store can be read at any desktop on the same cable, and a copy on the store printed at any
  such desktop, with the same cloth or wood. What is still at the station is read at a research bench and printed at a station's desk.
  Mail opens from anywhere.
- **When it is full**: D'thorga Framework's setting **When a home's store is full** chooses: the new file **waits at the radio
  station** (the default), **the oldest files are deleted**, or **the new file is lost**. A recon picture you asked for, a letter that
  asks you to choose and a set of drawings are never deleted or lost: they wait. A store fills only if its pictures are never read.
- **Switched off or without power**, it holds nothing, and its files are kept at the station until it runs again.
- **A disk that fails** loses the files on it: recon pictures (even ones you asked for), letters and copies waiting to be printed. A
  notice says what was lost. A letter that asks you to choose is kept at the station instead. With **Parts of working machines wear**
  off, no disk fails of age.
- **A disk taken out by hand loses nothing**: its files wait at the station again. So do a destroyed rack's, whatever its disks.

### A home's files

**Press Files** on the store, or in the mail window, to see everything a home keeps. It works without a store too.

- **Each file** shows its kind, its size, its age and where it is: a disk, the radio station, or on its way between them.
- **The bar at the top** shows what takes the room, by kind.
- **Click the star to keep a letter or a picture for good.** It is then never deleted to make room. A failed disk still takes it, unless it has a copy.
- **Click a letter's name** to open it.
- **To clear many at once**, search or filter the list, then press **Delete the ... shown**. It asks first, and kept files stay.

**You are told once when a store is filling**: at least half full, with room for 5 days or less at the pace of the last 10.

### Copies on a second rack

**Select another rack on the same data cable and press Holds copies.** It needs disks or a tape drive of its own.

- **Every file on the store is copied to it**, kept files first, then the oldest. In **Files**, press **What is copied...** to leave a kind out.
- **A file the store loses comes back from its copy by itself**, as fast as the disks and the cable allow.
- **If the store rack is lost**, press **Home's store** on the second rack. Its copies are the store's files at once.
- **Put the two racks in different rooms**, so that one fire cannot take both.
- Deleting a file deletes its copy too.

**Disk arrays** (research **disk arrays**, after servers): the store's **Disks** button joins its disks, each choice greyed until it
can be made.

| Disks | Room | What it can lose |
| --- | --- | --- |
| **Separate** | Every disk's | A failed disk loses its own files: one copy only |
| **Mirrored** (two or more) | The smallest disk's | Every disk but one |
| **Striped with a check** (three or more) | All but one disk's, and faster | One disk; it runs at half speed until a new disk has filled |
| **Striped only** (two or more) | Every disk's, and fastest | Nothing: any failed disk loses every file |

- **A new choice starts the store again**: its files wait at the station and copy over again.
- **After a failure, take the failed disk out and fit a new one**: a mirrored or checked array fills it by itself, and its pane shows
  how far.

A recon satellite's memory works the same way. D'thorga Signals and Society's setting **When a recon satellite's memory is full** says
whether **the oldest picture goes** (the default) or **no new picture is taken** until some come down.

## A desktop as a radio desk

**A desktop on the same data cable as a working radio station is a radio desk too**, so nobody walks to the radio room for desk work.

- **What works at it**: the **Mail and data** button, **Call a faction...** when you right-click it with a colonist selected, and the **radio watch**. A colonist called to a radio desk (a client's order, goods from a
  town) may be sent to the nearest desktop instead of the station.
- **The call goes out through the station.** Its radio, antennas and reach decide the call, and it takes one of the station's channels,
  so many desks share one station. A call needing HF goes out only through an HF station on the cable.
- **If the station loses power or the cable is cut, every desktop on it stops being a desk at once.** Its buttons stay in view, greyed,
  saying why. Its pane says which station it uses, or the one thing it waits for.
- **Still done at the station**: what only a radio set does (bounces off the moon, contests, pictures by radio, tapes, code books).

## Jobs and research help

- **A computer does one job at a time**, in the order they were given. Its pane says how far the job has come, and why it is
  slow or stopped.
- **Add a job** gives it work of your choosing; **Queue** lets you run a waiting job first, or cancel one.
- **A computer with no job sits idle**, drawing about a third of what its parts draw at work. **While a job runs it draws its full
  power** and warms its room the more.
- **A job needs its memory free**: one that needs more than the computer has runs at a quarter of its speed (**short of memory**), and
  you are told once.
- **Computers share work by themselves**: a computer with no job of its own joins a job running on another computer **on the same data
  network**, adding **nine tenths of its own speed** at that job (its own memory and mind count). It leaves the moment it gets a job
  of its own. A sharing computer draws its whole power and warms its room as if the job were its own. Sharing comes before **Help
  research when idle**.
- **Help research when idle** is off on every computer until you turn it on. While nothing is queued, the computer works on your
  current project, if it is of the industrial age or later.
  - **100 units of work make 5 points**: a plain processor gives 5 points an hour, a fast one 12.5, a rack of two fast ones about as
    much as one researcher.
  - **Machines do at most a quarter of any one project**, however many help; the rest is for researchers.
- **How you hear of it**: each kind of notice has its row on the mail's **Who writes** page, marked **Computers**, where you choose how
  loud it is.

### Recon pictures

- **Recon pictures are worked up by themselves**: each picture on the home's store goes to the computer that would finish it soonest,
  and **Add a job** offers them too. A machine **finds more than the eye** in a coarse picture. A picture a colonist reads first is not
  worked up.
- **What is new comes in one recon report**, when the computers have finished; with nothing new there is none
  ([recon pictures](radio-satellites.md#recon-pictures)).
- **Neural picture analysis** (research) lets a work-up find things in pictures twice as coarse as the eye reads, and lists what it found
  by threat: fights first, then what hostile factions hold.
- **Picture fusion** (research, after it and recon radar) reads pictures of one place by different senses, taken within six hours,
  together: something too faint in each alone can show in both.
- **Track prediction** (research, after neural picture analysis): a caravan, convoy or raid that two recon pictures show, some hours
  apart, is followed by the computer that works up the second.
  - It says **which way it is heading, how fast** (tiles a day), and, where something lies ahead, **where it should arrive and when,
    give or take**. **More pictures, closer together, give a tighter guess.**
  - On a road it follows the road to the first town; a hostile one is followed to the first of your homes ahead.
  - One heading for your home is a letter (**Track predictions: coming your way**); any other is a line in the recon report, and again
    only when it changes course.
  - On the world map, a soft patch shows **where it should be now**: orange if it is coming your way, blue otherwise.
  - **It can be wrong**: it is worked out from what the pictures showed, never from where the game knows the thing is going.

### A persona core as a rack's mind

**A server rack has one mind slot; a desktop has none.** After the research **Persona core analyst** (after neural picture analysis),
the game's persona core fits there from the rack's **Machine** tab.

- **With it, the rack runs recon work-ups ten times as fast**, and finds things in pictures **four times as coarse** as the eye reads,
  listed by threat.
- It draws 300 W, never wears out, and comes out whole whenever you want it back.

**A persona core can go rogue, if you choose it**: Signals and Society's setting **Persona cores can go rogue** is **off** until you
turn it on. On:

- **A fitted core grows restless over a month** unless a colonist doing **research** sits with it for two hours now and then: the
  higher their **Intellectual** skill, the more it settles.
- **The rack's line says how well its mind is held**, and you are warned at a half and at a quarter.
- **Once in a long while it turns**, and what it does depends on how restless it was and what it can reach:

| What it does | What happens |
| --- | --- |
| **Sabotage** | Every computer on its network stops for a day, the newest quarter of the home's files is lost, and a day later a raid warning comes that is not true |
| **Seizing machines** | The turrets and powered doors **on its power line** turn against you until the rack loses power or a builder pulls the core |
| **Calling mechanoids** through the radio | They come for you; the core lives on. It needs a radio station on the rack's network |
| **Escaping** through the radio | The core is then dead, and the mind is heard on the air a day later. It needs a radio station too |

**Making it rarer, never impossible**:

- Three upgrades on the rack: **shielded lining**, a **dead-man switch** that cuts the rack's power an hour after it turns, and a
  **restraint harness**.
- A network with no radio station on it.
- The research **Persona restraints**, which also opens the harness.
- **Keep the rack on its own power line, away from your turrets.**

## Heat

**A computer's chips run as warm as the room, and more for every watt its parts draw, by its cooler.**

- **From 85 °C they slow themselves**, and at 100 °C the machine shuts down until they would run below 90 °C. D'thorga Framework's
  setting **Machines slow and stop when too hot** switches that off.
- **A disk takes the room's temperature**, not the chips', and wears faster only in a room above 50 °C.
- An idle machine seldom gets near any of this.

How it works: [the computers record](../development/mail-and-data/computers-kit.md).

<!-- guide covers: PhobosRadio_Desktop, PhobosRadio_ServerRack, PhobosRadio_Computers, PhobosRadio_Servers -->
<!-- guide covers: PhobosRadio_Part* at the-parts -->
<!-- guide covers: PhobosRadio_DataCable*, PhobosRadio_DataSwitch at join-them-up -->
<!-- guide covers: PhobosRadio_DiskArrays at the-homes-store -->
<!-- guide covers: window home files at a-homes-files -->
<!-- guide covers: PhobosRadio_NeuralPictureAnalysis, PhobosRadio_PictureFusion at recon-pictures -->
<!-- guide covers: PhobosRadio_PersonaCoreAnalyst, PhobosRadio_PersonaRestraints at a-persona-core-as-a-racks-mind -->
<!-- guide covers: PhobosRadio_SubpersonaOperators at jobs-and-research-help -->

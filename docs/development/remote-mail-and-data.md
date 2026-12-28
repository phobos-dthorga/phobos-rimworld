# Mail and data from anywhere: the networked desk, patient records and devices far from home (14 Dec 2026)

**Status (14 Dec 2026):** slice 1, the networked desk, is built (Signals and Society 0.467.0): a desktop on a data cable with a working station sends mail, calls factions, keeps the watch and takes desk errands, through the station and on its channels (RMD2 to RMD8; RMD6 was the store's already). Not built: RMD1's transfers across the way out (CK28), RMD5's alert (the greyed buttons say why instead), and the other desk jobs, which stay at the station; slices 2 to 5 are design only. The owner's seven cards and the four that followed are answered ([below](#the-owners-cards-14-dec-2026)); rows RMD1 to RMD29 and the cross-links X1 to X50 are proposals, each waiting for the owner's word, with the networked desk chosen as the first slice.

**Where it came from.** The owner, 14 Dec 2026 [O]: "I want to introduce the idea of being able to use a computer (via our computers
and servers) to be able to access/read/write/etc Mail & Data, remotely, but on the same map, without having to access a radio terminal
directly. Like, my medical ward is quite distant to the Ham Shack, and I want to have the ability for a doctor to write/read patient
records without travelling such a far distance, for example. Then there's also the PDAs/cell phones/laptops/etc we were going to
introduce some days ago, which NEED TO HAVE remote access across different maps and tiles, far from the main colony, and in the main
atlas view at that. They'll also need satellite access in some instances or even relay access." And: "This is strictly a research and
record purview." On the first plan's five cross-links [O]: "There's surely the capability to create more cross-links than the ones
just mentioned."

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise;
**[C]** read in our code or Defs on 14 Dec 2026; **[unverified]** a real-world claim with no source read.

## Read this first

- **Nothing here is built.** Every row waits for the owner's word, a slice at a time. No setting is added, removed or changed.
- **Three things, not one.** (1) **The networked desk**: a desktop on the home's data network does what a radio desk does. (2) **Patient
  records**: a paper chart at the bed, and a file once there is a store. (3) **Devices far from home**: the pocket terminal and the
  phone, on the move, by whichever way home serves best.
- **Reading mail already opens anywhere for the player** [C]. What the Ham Shack still holds is **sending** (a working station on that
  map) and **colonists' desk work** (they walk to a radio desk). The walk the owner described is the colonists' walk.
- **Nothing crosses the data network's way out yet** [C] (the computers kit's CK18 and CK28). The networked desk needs that step first.
- **No patient record exists in any of our mods** [C]. It is new, and it starts on paper so D'thorga Medical gains it with no radio.
- **One way-finder is owed.** No single service answers "from this tile to that one, by which way, at what speed" [C]; six services
  each answer a part. Devices need one answer.
- **This record extends three others and replaces none**: [the pocket computers](radio-pocket-computers.md) (PT rows: what each device
  is), [the computers kit](computers-kit.md) (CK rows: the network, the store, the way out) and
  [mail and data: work, services and consequences](mail-and-data-connections.md) (MD rows: what letters are for).
- **Channels are capacity, never physics**: voice at a desktop still takes one of its station's channels, and a device's data still
  goes at the link's real speed. No second routing or speed model.
- **Submarines have no row** (on the back burner by the owner's word), and **no row touches a threat**: nothing here adds, cancels or
  resizes a raid.

## What exists today

Read from the code on 14 Dec 2026 [C]. "Built" means in the mod today; it is no verdict of the owner's.

| What | Where | What it means here |
| --- | --- | --- |
| Mail is kept once for the game; each letter knows its home | `PhobosMail` and `GameComponent_PhobosMail` (`src/PhobosFramework/Mail/PhobosMail.cs`) | A letter belongs to a home with a map. A caravan is not one |
| The mail window opens from a station's button, a laptop's button, or any alert and letter | `Window_RadioMail` (`src/PhobosRadio/UI/Window_RadioMail.cs`), `LaptopButton` | **Reading is not gated on a station or a colonist** |
| Sending needs a working station or a laptop desk on that map, and a way | `SatelliteMail.HasStation`, `StationRefusal` (`src/PhobosRadio/Space/SatelliteMail.cs`); ways: microwave, data radio, satellite, HF, wire | A ward with a desktop and no station cannot send |
| Desk work calls the best colonist to the nearest working radio desk | `RadioDeskCall` (`src/PhobosRadio/Services/RadioDeskCall.cs`): client orders, ordering goods from towns; `WorkGiver_PhobosWorkMail` for HF mail work | The far walk |
| The data network: cable, hidden cable, switch, network cards; a station is its gateway | `CompPhobosDataPort`, `MapComponent_PhobosDataNet` (`src/PhobosFramework/Computing/DataNet.cs`); `DataLinkKind` has only `Cable` | Wireless and the power net wait for the kit's slice 9 |
| The way out is an inspect line; nothing travels through it | `DataNet.cs`; the kit's record: "Not built: what crosses the way out" | CK18 and CK28 are the missing step |
| Files and the home's store | `IDataFile`, `IDataFileSource`, `MapComponent_PhobosDataStore` (`src/PhobosFramework/Computing/DataStore.cs`); kinds Picture, Mail, Copy | Mail is already a file on the store |
| A desktop reads recon pictures and prints | `StoreComputers` (`src/PhobosRadio/Services/StoreComputers.cs`) | **No code reads mail at a desktop** |
| No patient or medical record of any kind | Searched in `src/` and every language file | Nearest: vitals readings mailed to a far doctor (`MailedAdvice`), care mail and therapy (`CareWriters`, `MailedTherapy`) |
| The field laptop: a desk at a place with no station, at camp only | `LaptopDesks`, `CompPhobosCarriedBattery` | A caravan on the move has nothing (the owner's card of 10 Dec 2026) |
| No pocket terminal, phone, tablet or wireless | Searched | PT6 to PT16 and CK22 to CK24 are design only |
| Reach between tiles, in six services | `HomeReach.Work` (voice home), `RelayNodes.BestChain` (relay chains), `DataWays.Between` (data speed; needs a `Map` at one end), `Backbone.Between` (microwave), `SatelliteReach.Best` and `SpacePath`, `HfReach.Best` | No one answer for a device |
| Notices and delivered mail do not check reach | `PhobosNotices.Send`, `MailNotices` | A notice reaches the colony, not a person |

## The owner's cards (14 Dec 2026)

Every option as it was offered; **bold** is the choice. The agent's lean is marked.

| | Question | Offered | The owner's answer |
| --- | --- | --- | --- |
| 1 | What does a desktop on the data network, with a station as its way out, count as? | A full desk for text: mail and desk work at any desktop, voice still in the radio room (the agent's lean) · **A full desk, voice too**: voice calls carried over the network to a headset at the desktop · Mail and files only: every colonist job still goes to the radio desk | **A full desk, voice too** (past the agent's lean) |
| 2 | What is a patient record? | **A real file per person**: injuries, treatments, operations and readings written in as they happen, with doctors' notes; a doctor who has read it treats a little better; lost with the store's disks (the agent's lean) · A read-only history, with no writing and no gain · Not now, it was only an example | **A real file per person** |
| 3 | Which devices work while a caravan or vehicle is moving? | **Pocket terminal and phone**; the laptop stays an at-camp desk (the agent's lean) · All three on the move · In a vehicle only | **Pocket terminal and phone** |
| 4 | How does a device choose its way home? | One way-finder, best wins (the agent's lean) · **Best wins, player may pin one**: a choice per device to hold one way, for cost or to stay unheard · Each device its own way | **Best wins, player may pin one** (past the agent's lean) |
| 5 | Where does a patient record live with no computer? | **A paper chart at the bed**, in D'thorga Medical, a file too once there is a store (the agent's lean) · Computers only · Paper only at first | **A paper chart at the bed** |
| 6 | What does a device show when the way home is down? | **What it last fetched**, marked with its age; what is written waits (the agent's lean) · Nothing without a link · Mail kept, files not | **What it last fetched** |
| 7 | Which slice first, on the owner's word? | **The networked desk** (the agent's lean) · Patient records · The pocket terminal · The way-finder alone | **The networked desk** |

**Four more, the same day**, first written as open questions and then put to the owner as cards:

| | Question | Offered | The owner's answer |
| --- | --- | --- | --- |
| 8 | What does a doctor gain from having read a patient's chart (RMD12)? | **A little better treatment**: about a tenth better quality [A] for that patient, shown as "chart read", behind its own setting, on (the agent's lean) · Fewer mistakes, same quality: a doctor who has read it never repeats what it warns of · Nothing: a record only | **A little better treatment** |
| 9 | Does voice at a desktop need a fitted part (RMD7)? | **Every desktop**: any powered desktop on a network with a working station carries voice; no part, no picture (the agent's lean) · A fitted part: a headset in a free slot, made at the fabrication bench | **Every desktop** |
| 10 | May a control-room desk switch a machine, or only read it (X15)? | Read only, with switching given its own cards later (the agent's lean) · **Switch too**: a desk may start and stop a machine on its network, and the machine says where it was switched from · Switch, only where a control part is fitted | **Switch too** (against the agent's lean) |
| 11 | How much does a device keep (RMD24)? | **Text, records and a few pictures**: about 64 MB [A], the oldest unpinned going first (the agent's lean) · Text and records only: about 1 MB [A] · By the memory fitted, in a slot | **Text, records and a few pictures** |

**What they change** [A, from the answers]:

- **Card 10 makes the control room a place of work, and a target.** Switching from a desk is a new power for the player, so it is
  graded and given a setting ([X15](#the-networked-desk-meets)). What an enemy at a desk, or a rogue persona core, may do with it is
  **not designed here**: it needs its own cards before either is built.

- **Card 1 makes the radio room a machine room.** With voice too, the radios stand where the antennas are and people work where they
  live. So the station's channels, noise and power matter more, and its room matters less.
- **Card 3 needs mail that can belong to a caravan.** The laptop avoided it by working only at camp. The terminal and the phone cannot.
- **Card 4's pin makes being heard a choice**: a way that is best for speed may be the one that gives a caravan away.
- **Cards 5 and 6 together make age honest**: a chart on paper is always current where it lies; a file on a device says how old it is.

## The rows

Each row says what it **lets**, **stops** and **changes**, and who else **notices** (the shared design rule). Cost says what it
touches and when it runs (the radio's rule: a feature with no cost written is not built). Every figure is authored [A].

### A. The networked desk (slice 1)

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| RMD1 | **What crosses the way out.** A machine on the network reaches other homes, towns and satellites through its gateway station, at the link's real speed (CK28, with CK18's fetching) | **Lets** every later row work. **Stops** nothing. **Changes** the radio room into the colony's exchange. **Noticed by** the station's channels and its pane | A transfer keeps "done so far, speed, last settled" as DL2 does; settled on change | None |
| RMD2 | **A desktop is a mail desk.** The mail window's sending counts a powered desktop whose network has a working gateway as a station does (`SatelliteMail.HasStation`) | **Lets** mail be written and sent from the ward, the workshop or a study. **Stops** nothing. **Changes** where the colony's paperwork is done. **Noticed by** whoever cuts the cable | One lookup of the network's graph, kept until it changes | Low. No setting |
| RMD3 | **Desk work goes to the nearest desk of either kind.** `RadioDeskCall` weighs radio desks and networked desktops together | **Lets** client orders, town goods and mail work be done near where people are. **Changes** the walk the owner described. **Noticed by** the colonist called, and the message naming where they were sent | The same search, over a few more seats | None |
| RMD4 | **Voice at a desktop** [O]. A call is carried over the network to a headset at the desktop. It still takes one channel of its station, and the station's radio, antenna and margin decide the call | **Lets** a doctor take radio advice at the bedside, and the watch be kept from a warm room. **Stops** nothing. **Changes** the radio room into a machine room. **Noticed by** the channel ledger, and by listeners: the call is as loud on the air as before | One more seat per call; no new link sum | Low |
| RMD5 | **The desk falls silent with its station, and says so.** No power at the station, a cut cable, a switch off: the desktop's buttons stay in view, greyed, with the one thing they wait for | **Stops** the network hiding a single point of failure. **Changes** what a raid or a fire in the radio room costs. **Noticed by** every desk at once, and an alert | Read from the graph on change | Moderate: the colony loses its desks together, and can see it coming. It follows from the network; no setting [A] |
| RMD6 | **Mail read at a desktop is the store's copy** (the kit's "read anywhere" card). With no store it is the station's, as today | **Lets** a full store or a failed disk be felt at the desk. **Noticed by** the store's pane | A lookup | None |
| RMD7 | **Every desktop carries voice** [O, card 9]: no headset part is fitted or made. A powered desktop on a network with a working station is enough | **Lets** any desk take a call. **Stops** nothing | None | None |
| RMD8 | **Many desks, one station.** Desks share the station's channels by the ledger's order; a desk that asks when none is free is told so, and waits | **Stops** ten desks being ten radios. **Changes** a busy colony's need for a second station. **Noticed by** the ledger's page | The ledger as built | None |

### B. Patient records (slice 2)

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| RMD9 | **A chart for each patient**, in D'thorga Medical, with no computer needed [O]. It hangs at the bed while somebody is under care, and is kept afterwards | **Lets** a colony keep what happened to its people. **Stops** nothing. **Changes** a patient from a list of conditions into a history. **Noticed by** doctors, the patient, and whoever reads it later | A record per person; a line when something happens. Nothing per tick | Low |
| RMD10 | **Filled by what really happens** (honest data, never dice): an injury and what caused it, a treatment and its quality, an operation, a dose given, a reading taken, who did it and when | **Lets** a fault be traced: the same wound infected twice, the same surgeon. **Stops** an invented line. **Noticed by** the Medical pages that read it | Written at the event that already runs | None |
| RMD11 | **Doctors' notes** [O: "write/read"]. A doctor adds a short note from a fixed set of kinds [A]: watch for, allergic to, do not move, next due | **Lets** one doctor's knowledge reach the next shift. **Changes** hand-overs. **Noticed by** the next doctor, and the patient's alert where a note asks for one | A line | None |
| RMD12 | **Reading it is worth something** [O, card 8]. A doctor who has read the chart since its last line treats that patient a little better (about a tenth better quality [A]); one who has not treats as today | **Lets** continuity of care be earned. **Stops** nothing: with no chart read, care is as it is now. **Changes** who is sent to whom. **Noticed by** the treatment's quality line, which says "chart read" | One comparison when a treatment starts | Low. Its own setting, on [O] |
| RMD13 | **The chart as a file.** With a store, each chart is a file (`IDataFile`) of an honest small size [A: a few kB a page]. Any desk on the network reads and writes it; so does a device, at its link's speed | **Lets** the owner's doctor work from the ward, and a far doctor read it before advising. **Changes** the ward's need for the radio room to none. **Noticed by** the store's pane and file list | A file source registered once; a lookup | None |
| RMD14 | **Paper and file can differ.** A line written at the bed with no network waits on the paper until somebody enters it at a desk [A], or at once where the bed's monitor is on the network | **Stops** the file being magic. **Changes** what a tidy ward is worth. **Noticed by** the chart's own "not yet entered" mark | A count per chart | Low |
| RMD15 | **Lost with the disks, kept on paper.** A failed disk loses the files it held, as the kit's cards say; the paper chart at the bed is untouched, and can be entered again | **Lets** paper be the copy that survives. **Stops** nothing. **Noticed by** the notice of what was lost | None new | Follows the kit's disk rule |

**Whose chart is it?** (**build slice `sv-s2` first**: [its plan](altered-carbon-plans.md#who-is-this-person-sv-s2) is the one answer this asks for; added 27 Dec 2026 from [Altered Carbon tie-ins](altered-carbon-tie-ins.md), SV23 and SV26) [A]. **To settle before
RMD9 is built.** Our records already key a person three ways [C]: by ID number (licence, marks), by load ID (hours of practice) and by the
pawn itself (correspondences). In the owner's game a person can move to a new body (Altered Carbon 2), which is a new pawn with a new ID
number, so each of those three loses them. A chart keyed a fourth way would too. So:

- **A chart has two parts.** The **person's** part (allergies, notes, what they were treated for) follows the mind. The **body's** part
  (wounds, scars, operations, doses) stays with the body, and reads as that body's logbook.
- **"Whose is it" is asked in one place**: the one "who is this person" service that record proposes, never the pawn's ID number directly.

### C. One way-finder (slice 3)

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| RMD16 | **One answer for "from here to there"**: a service that takes two ends (a home, a camp, a caravan, a vehicle, a person) and returns every way between them with its speed, margin and the one thing it waits for. It asks the six services that exist; it adds no link sum of its own | **Lets** every device, desk and letter ask one question. **Stops** a seventh copy of reach. **Noticed by** nothing by itself | Runs when asked, kept for a lease as relay places are (2,500 ticks); never per tick; only for an end that has something to send or an open page | None |
| RMD17 | **No map needed at either end.** `DataWays.Between` asks for a map today; the way-finder's ends are places on the world | **Lets** a moving caravan have a way. **Noticed by** the caravan's own page | As RMD16 | None |
| RMD18 | **Best wins**: the way with the highest speed whose margin is workable; ties go to the way that costs least and is heard least [A] | **Lets** a device work without being told how. **Noticed by** the device's page, which names the way in use | A sort of a short list | None |
| RMD19 | **The pin** [O]. Per device, the player may hold one way or forbid one: satellite only, never satellite, never a town's cells, stay unheard (receive only) | **Lets** cost and secrecy be chosen. **Stops** a device taking the best way where the player forbade it, saying so on its page. **Changes** a scouting party's habits. **Noticed by** those who listen | A filter on RMD18's list | Low |
| RMD20 | **Relays and satellites are ways like any other.** A relay chain is as good as its worst hop, at most three hops, as built; a satellite is a way while it is in view. Where the trouble is reach, **the right relay is the first answer**, and the page says which would do | **Changes** where masts and data relays are worth building. **Noticed by** the relay's channels | As the relay and satellite services | None |

### D. Devices away from home (slices 4 and 5)

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| RMD21 | **Mail that belongs to a caravan.** A letter's home may be a caravan or a vehicle on the world, not only a map (the rework PT2 named, which the laptop's at-camp card avoided) | **Lets** the terminal and the phone work on the move [O]. **Stops** nothing. **Noticed by** the mail's Places pane | The largest piece of slice 4: every place the mail reads a letter's home. Saved letters convert once, by themselves | Low; a save conversion, tested apart |
| RMD22 | **The pocket terminal on the move** (PT6): text through the hand-held its owner wears, or the vehicle's radio where they ride | **Lets** a caravan read and answer mail without halting. **Changes** how often a party must camp. **Noticed by** the towns written to | Asked only when a message is for its owner or its page is open | Low |
| RMD23 | **In the world view** [O: "in the main atlas view"]. A caravan or vehicle with a device has its button there: open the mail, the device's page, its way home | **Lets** all of it be done without entering a map. **Stops** nothing; greyed with its reason when no device has charge or a way | Drawn while selected | None |
| RMD24 | **A device's own memory** [O]: it keeps what it last fetched, each item marked with its age; what is written on it waits, and goes when a way returns | **Lets** reading in a dead spot. **Stops** old news looking current. **Changes** what is fetched before leaving. **Noticed by** the page's age marks | A small list per device: about 64 MB [O, card 11; the figure A], text and records first, a few pictures chosen before leaving, the oldest unpinned going first | None |
| RMD25 | **Large things wait for a fast way.** Text crosses the slow modem in seconds; a picture or a chart with readings takes its real time; the page says how long | **Stops** a film arriving in a pocket over 1,200 bit/s. **Changes** what is worth carrying. **Noticed by** the transfer's line | As DL2 | None |
| RMD26 | **At home, a device joins the local network** where a wireless access point reaches it (CK22, the kit's slice 9), else it uses its radio as anywhere | **Lets** the doctor's terminal work in the ward with no desk at all. **Noticed by** the access point's page, and by anyone listening (CK24) | One link per device and access point, on change | Follows CK24 |
| RMD27 | **The phone and its masts** (PT11 to PT16), as the owner chose on 4 Dec 2026: a real network of masts with a satellite phone beside it, whichever serves. Under the way-finder, a mast is one more way | **Lets** voice and data wherever cells reach. **Changes** where masts are built. **Noticed by** whoever cuts a mast's power | PT11's own | PT14 and PT15 keep their grades |
| RMD28 | **A device that sends can be found.** Each sending is on the air like any other: heard by signals listening and direction finding where they exist | **Stops** a device being a free secret. **Changes** when a party keeps radio silence (the pin, RMD19). **Noticed by** enemies with the gear | The emitter list as built, on change | Moderate: a party found. It follows the existing rules for being heard; no new setting [A] |
| RMD29 | **A device taken gives away what it holds** (joins PT5): its memory, not the home's store | **Changes** what is fetched before a dangerous road. **Noticed by** raiders | With radio mail's slice 6 | **High**: so its setting starts off, as PT5's |

## A record of a thing is one kind of file

**The agent's proposal [A], and the idea most of the cross-links lean on.** A patient's chart, a vehicle's logbook, a machine's log, a
field's soil readings and a person's identity card have one shape: **what happened to this thing, when, and who wrote it**. So the
Framework's kit gains one record-file kind, with lines a mod supplies, and each mod writes only its own lines. A chart is then the
first record, not a special case, and the desk that reads charts reads logbooks the same day.

- **It lives in D'thorga Framework's core**, beside `DataStore.cs`, in the same change as its first user (the chart).
- **Paper first.** A record works with no store, kept by the thing or its mod; the store makes it a file.
- **For a next game:** lines with a time, an author and a kind are game-free; a next game supplies what its things are.

## Cross-links

Proposals [A], in the form of [soft-dependency cross-links](soft-dependency-crosslinks.md) and
[radio ties](radio-ties-with-other-mods.md): what each link **lets**, **stops** and **changes**, and who **notices**. **Kind**: **XML**
(Defs or a tie-in folder only), **C#** (a small change in our code), **tie-in** (an optional assembly or folder, on only when the
other mod is active). **Stands** is what the met record's own status line said on 14 Dec 2026; "not read" means it has none. None is
built; each waits for the owner's word, and most wait for the slice named.

### The patient record meets

| Link | Meets, and how it stands | The link | Lets, stops, changes; who notices | Kind, slice |
| --- | --- | --- | --- | --- |
| X1 | The vitals monitor and readings mailed to a far doctor (`MailedAdvice`); [medical equipment](systems/medical-equipment.md): built | The monitor writes its readings into the chart; the readings mailed away are the chart's page, never a second copy | **Lets** a trend be seen. **Stops** two versions of one reading. **Noticed by** the far doctor | C#, 2 |
| X2 | [Radio advice and relays](radio-advice-and-relays.md): part built | A far doctor who has the chart advises better than one told by voice alone; the chart goes ahead at the link's real speed | **Lets** preparation count. **Changes** when to call. **Noticed by** the adviser's town | C#, 2 |
| X3 | Patient referrals and discharge, MD8 in [mail and data](mail-and-data-connections.md): a record only | The chart is what a referral sends, and the discharge letter is its last page | **Lets** MD8 carry something real. **Noticed by** the referring town | C#, with MD8 |
| X4 | The medevac in [radio friends, school and medevac](archive/radio-friends-school-medevac.md): part built | A medevac called from a device sends the chart ahead, so the ward is ready | **Changes** the minutes before a casualty lands. **Noticed by** the ward | C#, 4 |
| X5 | [Triage and replacement parts](archive/triage-replacement-parts.md): built | The triage mark and the parts fitted are chart lines | **Lets** a later surgeon see what is in somebody | C#, 2 |
| X6 | [Vaccines and prevention](vaccines-and-prevention.md): not read; [care needs](archive/medical-care-needs.md): first build | Who has had what, and when the next is due, read from the chart; an outbreak page for the ward | **Lets** prevention be planned. **Noticed by** the reserve and its alert | C#, 2 |
| X7 | [Radiation](systems/medical-radiation.md): built; [ground fallout](ground-fallout.md): slice 1 built | A lifetime dose history; a dosimeter's readings as lines | **Lets** the player choose who goes in next. **Stops** nothing | C#, 2 |
| X8 | [Fire, smoke and bad air](fire-smoke-and-bad-air.md): built; workplace exposure, MD9: a record only | A real exposure is written in, tied to the machine incident that caused it | **Lets** the source be found. **Noticed by** whoever runs the works | C#, 2 |
| X9 | [The analyser bench](analyser-bench.md): design only; laboratory results, MD2: a record only | Findings arrive as chart pages | **Lets** results be kept with the patient | C#, with the bench |
| X10 | [Care, friends and frenemies by mail](radio-care-mail.md): built | Therapy by mail is noted; a far therapist may be sent the pages the patient allows [A] | **Changes** what a therapist knows. **Noticed by** the patient | C#, 2 |
| X11 | [Identity cards](archive/identity-cards.md): built | The card names whose chart it is; a stranger with a card can have their chart asked for from their home town, by mail | **Lets** a rescued stranger be treated with knowledge. **Noticed by** their town | C#, 4 |
| X12 | [Prisoner transport](vehicle-prisoner-transport.md): not read; [client states](client-states-wars-diplomacy.md): part built | A prisoner's or a client's chart travels with them, or is asked for by mail | **Lets** a hand-over include their care. **Noticed by** the receiving side | C#, later |
| X13 | [The nuclear pulse](nuclear-pulse-and-radio.md): built; the game's solar flare; a power cut; a fire in the server room | **The paper chart is the copy that survives; the file is the copy that travels.** A reason to keep both | **Changes** nothing by code: it follows from RMD14 and RMD15. **Noticed by** the ward on the day the lights go out | None |
| X14 | Hospitality, MD13: a record only; other authors' medical mods on the owner's list | A guest's stay for care adds to their chart; another author's treatments appear as lines where their conditions can be read by name | **Lets** other mods' care be remembered. **Stops** nothing without them | Tie-in, later |

### The networked desk meets

| Link | Meets, and how it stands | The link | Lets, stops, changes; who notices | Kind, slice |
| --- | --- | --- | --- | --- |
| X15 | [The shared machine model](machine-systems.md): part built; [building systems](building-systems.md): built | **A control room**: any machine's tab, log and alert read from a desk on its network, **and the desk may start and stop it** [O, card 10]. The machine's log says which desk switched it. A desk that has lost its network shows the machine greyed, with the reason. **Risk: moderate** [A]: a machine stopped or started with nobody beside it, by the player's own order, seen in its log; so its own setting, on | **Lets** a plant be watched and run from one room. **Stops** nothing. **Changes** where operators sit, and what a cut cable costs. **Noticed by** the operators, the machine's log, and anyone who takes the desk | C#, after 1 |
| X16 | The Fleet page and [vehicle contracts](archive/vehicle-contracts.md): built; service dossiers, MD5: a record only | The yard's office: a vehicle's logbook as a record file; a dossier sent to a depot from the desk | **Lets** MD5 carry something real | C#, with MD5 |
| X17 | [Crewless vehicles](autonomous-vehicles.md): built; [crewless aircraft](autonomous-aircraft.md): part built; [aircraft orders](archive/aircraft-orders.md): designed | An operator's console on the network, not only in the radio room. Control and picture still take their channels | **Lets** operators sit apart from the radios. **Stops** nothing. **Noticed by** the ledger | C#, after 1 |
| X18 | [The comms console](archive/radio-comms-console.md): shape S2 built | Whether a networked desktop counts as a comms console for calls to factions (RMD4 says its voice does) | **Lets** diplomacy from any desk | C#, 1 |
| X19 | Production orders (MD3), ordering goods (MD17), the credit union (MD18), in [mail and data](mail-and-data-connections.md): built or in progress | The counting house: orders, the Ledger and transfers from a desk | **Changes** who does the colony's trade, and where | C#, 1 (RMD3) |
| X20 | [Client states, wars and diplomacy](client-states-wars-diplomacy.md): part built | Orders to client states from any desk; in a war, a cut cable or a taken desk matters | **Noticed by** the client states, and by a raider with wire cutters | C#, 1 |
| X21 | Joint research; Research Papers (MD14); the kit's research help: built | Reads and loans from a study | **Lets** a researcher stay at the bench | C#, 1 |
| X22 | School of the Air in [radio friends, school and medevac](archive/radio-friends-school-medevac.md): built | A classroom desk; a lesson fetched as a file where the school is far | **Lets** school be a room of its own | C#, 1 |
| X23 | [The colony gazette](colony-gazette.md): slices 1 to 3 built; [the broadcast station](radio-broadcast-station.md): design only | The paper read on screen; the station plays from the store's music (CK33) | **Changes** recreation. **Noticed by** listeners | C#, later |
| X24 | [The weather station](weather-station.md): slice 1 built; [soil](farming-soil.md): part built; [remote farms](farming-remote-farms.md): research only | The farm office: forecast, frost warning and soil records (as record files) at a desk by the fields | **Lets** the grower decide without a walk | C#, later |
| X25 | [Recon satellites](recon-satellites.md): first slice built; [the satellite planner](archive/satellite-planner.md): built | Pictures are read at any desktop already; **RS17's distortion on a poor link applies to every screen**, desk and device alike | **Stops** bad information looking good. **Noticed by** whoever reads the screen | C#, with RS17 |
| X26 | [The logbook, QSL cards, SSTV and Morse](archive/radio-logbook-qsl-sstv-morse.md): part built | The station's log kept from another room; an SSTV picture read at any desk | **Lets** the log be a clerk's work | C#, 1 |
| X27 | [The notice layer](notices.md): built | A notice may name the desk or device that can act on it, and open there | **Changes** a notice from news into a task | C#, 1 |
| X28 | [Signal delay](signal-delay.md): LT1 and LT2 built | Voice at a desk through a satellite carries the same delay; the network adds none worth counting [A] | **Noticed by** the link sheet | None new |
| X29 | [Machine noise](radio-machine-noise.md): MN1 built | Desktops, switches and racks near the antennas are noise sources by the existing layers; moving desks away from the radio room quietens it | **Lets** the network pay for itself in a cleaner floor. **Noticed by** every weak contact | XML, 1 |
| X30 | The rogue persona core in [the computers kit](computers-kit.md): built, its setting off | "No way out to the radio" already lowers its chance. Remote access is that way out: convenience has a price | **Changes** whether the rack room is given a gateway. **Noticed by** the core | None new |

### Devices away from home meet

| Link | Meets, and how it stands | The link | Lets, stops, changes; who notices | Kind, slice |
| --- | --- | --- | --- | --- |
| X31 | Vehicles' radio fits, the satellite dome, [vehicle HF](archive/radio-vehicle-hf.md): slice 1 built; [crew machines](vehicle-crew-machines.md): part built | **A vehicle is a moving gateway**: its crew's devices use its radio and antenna, and charge aboard (PT3) | **Lets** a command vehicle be worth its name. **Changes** which vehicle a party takes | Tie-in (Vehicle Framework), 4 |
| X32 | The flying relay in [radio links](systems/radio-links.md): built | An aircraft overhead carries devices' data as it relays voice today | **Lets** a party be reached where no mast stands. **Noticed by** the aircraft's fuel | Tie-in, 4 |
| X33 | [Working boats](working-boats.md) and the coast station: part built | A ship's devices by the marine band and MF; a crew's mail at sea | **Lets** a coaster's crew write home | Tie-in, later |
| X34 | The gravship (Odyssey) | A gravship is a home that moves: its own store and gateway aboard, landing out of reach of the old one | **Changes** what is copied before lifting off. **Noticed by** both stores | Tie-in, later |
| X35 | [Camping and life aboard](systems/camping-and-life-aboard.md): built; the laptop desk | The camp's laptop desk and the pocket devices ask one way-finder | **Stops** two answers for one camp | C#, 3 |
| X36 | [Relay masts and sharing](relay-mast-sharing.md): built; [remote power](archive/remote-power.md): built | Phone base stations share masts through the combiner, and need power in the wild | **Changes** what a mast is worth | XML and C#, 5 |
| X37 | Data relays fitted by caravans (`DataRelays.Fit`): built | The relay a caravan fits on its way out is what carries its own devices on the way back | **Lets** a road be opened for data | None new, 3 |
| X38 | [The satellite kit](satellite-kit.md): built; the planner; sky passes | A device's page says when the next pass gives it a way; the pin "satellite only" | **Lets** a lone traveller plan the hour to write | C#, 3 |
| X39 | [HF](radio-hf.md), [meteor scatter](radio-meteor-scatter.md), [over the horizon](radio-over-the-horizon.md): built in part | Slow text where nothing else reaches; the way-finder weighs them as ways | **Lets** a manpack be the last way home | C#, 3 |
| X40 | Towns' own cells (PT13); [NPC radios](npc-radios.md): slice 1 built; [the living region](living-region.md) | A town's network used by its leave, for goodwill or silver; the town knows you are there | **Lets** a caravan be reached near any rich town. **Noticed by** the town | C#, 5 |
| X41 | Being heard and direction finding in [radar and sensors](systems/radar-and-sensors.md): built; [ground listening](ground-listening.md): design only | A device that sends can be found (RMD28); the pin "stay unheard" (RMD19) | **Changes** a scouting party's habits. **Noticed by** enemies with the gear | C#, 4 |
| X42 | [Jammers](archive/radio-jammers.md) and [electronic warfare](electronic-warfare.md): built in part | Jamming cuts devices as it cuts every link; text holds on longer than voice, as its mode needs less | **Stops** devices being immune. **Noticed by** the device's page, which names jamming as the cause | None new |
| X43 | Code books (ML28) in [radio mail](radio-mail.md): built; wireless overhearing (CK24) | Devices are sealed by the same books; a taken device and its book are lost together | **Changes** which book a party carries. **Noticed by** those who listen | C#, 4 |
| X44 | Rescue on the road (MD17's #3): built | A party in trouble calls with its position from a device; a lost device joins RMD29 | **Lets** help be asked for from where it is needed | C#, 4 |
| X45 | Friends by letter and frenemy notes (PT9): built | Short notes from the road keep a pair alive while one travels | **Noticed by** opinions and the social log | C#, 4 |
| X46 | [Town help by radio](archive/town-help-by-radio.md): built; the trade net and price lists | Asked for from the field; prices checked before choosing the road | **Changes** a trading journey: the route is chosen on the way | C#, 4 |
| X47 | [The survey truck](vehicle-survey-truck.md): not read; survey packages, MD10: a record only | Readings and survey packages sent from the cab as files | **Lets** a survey arrive before the truck does | Tie-in, later |
| X48 | Vanilla Outposts Expanded, MD16: a record only; remote farms | An outpost's statements read on a device on the way there | **Lets** a visit be planned on the road | Tie-in, later |
| X49 | The carried battery; [charge reserve](archive/charge-reserve.md) and [the house battery](archive/house-battery.md): built | A device's charge follows the shared rule: it warns, then shuts, never flat by surprise; it charges in a vehicle from the house battery | **Stops** a dead device with no warning | C#, 4 |
| X50 | [History views](archive/history-views.md): part built | A device's ways home over time, drawn as links and signals already are | **Lets** a dead spot on a road be seen afterwards | C#, later |
| X51 | [Research, letters and payback](research-letters-and-payback.md), RW29: a record only (added 29 Dec 2026) | The board (built as a tab of the Mail and data window in Signals and Society 0.590.0) read at any networked desk, and a notice answered from there | **Lets** the world be read from the workshop | C#, later |
| X52 | The same record, RW19: a record only | A paper's real figure on a screen, drawn from the same records the desk's other pages read | **Lets** a paper be read where its subject is | C#, later |
| X53 | The same record, RW39 and RW40: a record only | An affair that came due, seen from a desk: the first letter, the day, and what came of it | **Noticed by** whoever answers the next letter | C#, later |

### Left out, with the reason

- **Submarines**: on the back burner by the owner's word of 20 Nov 2026. No row.
- **Anything that touches a threat**: no device or desk adds, cancels or resizes a raid.
- **A second speed or routing model**: every row uses the link budget, the ledger and the transfer sum that exist.

## Relays

**What this record needs of relays** (the radio's rule to cross-link them): the way-finder (RMD16, RMD20) treats a relay chain as one
of a device's ways, exactly as [radio advice and relays](radio-advice-and-relays.md#relays) records them: a chain as good as its worst
hop, at most three hops, a relay that carries data only where it has a modem. It needs **nothing new** of them. Where a device has no
way, the page names the relay that would give it one, before any setting is thought of.

## Links with other records

Every record a cross-link names carries a line back to this one. Four more that the rows lean on:

- **[Data over the radio](radio-data-links.md)**: what crosses the way out (RMD1) is its transfer, and the way-finder gives its speeds an end with no map.
- **[Radio on the go](radio-on-the-go.md)** and **[radio everywhere](archive/radio-everywhere.md)**: calls from wherever somebody is; RMD4 and RMD22 are their desk and text halves.
- **[Radio from orbit](radio-from-orbit.md)**: the satellites a device may use or be pinned to (X38).
- **[Radio links](systems/radio-links.md)**: the living page, which lists the way-finder as Planned.
- **[Launch control, Part H](launch-control.md#part-h-reading-the-screen-lc-s10-lc-s11-lc-s12)** (23 Dec 2026, design only): the screens
  of slices 3 to 5 that draw a map or a list of far devices take the kit's colour key (LC69) and never cut a figure (LC70), and are
  read against [its checklist](launch-control.md#reading-the-checklist) when planned.

## Cost

- **The networked desk**: the network's graph is rebuilt only on change, as built; a desk asks it once and keeps the answer. Voice at
  a desk adds a seat to a call that already exists.
- **Records**: a line is written when the thing it records happens. Nothing reads every patient every tick.
- **The way-finder**: runs when asked, for an end that has something to send or an open page, and is kept for a lease. A caravan with
  no device and no mail costs nothing.
- **Devices**: nothing for one shut in a pack. On the move, the world's 250-tick hook that carried radios already use.
- **Measured, never assumed**: each slice is recorded with `python scripts/perf.py` before and after, on the owner's colony, asking
  first. The owner's PC is a best case for players.

## An order of slices

Slice 1 is the owner's choice (card 7); the order after it is the agent's [A].

| Slice | Rows | What it gives | Waits on |
| --- | --- | --- | --- |
| 1. **The networked desk** | RMD1 to RMD8; X18 to X22, X26, X27, X29 | Mail, desk work and voice at any desktop | Nothing: the cable network exists. No new picture |
| 2. **Patient records** | RMD9 to RMD15; the record-file kind; X1, X2, X5 to X8, X10 | The chart on paper and as a file | Slice 1 for the file; the paper needs nothing |
| 3. **The way-finder** | RMD16 to RMD20; X35, X37 to X39 | One answer for every way home; the laptop desk moved onto it | Nothing |
| 4. **The terminal on the move** | RMD21 to RMD26, RMD28; X4, X11, X31, X32, X41, X43 to X46, X49 | Text and mail from a moving caravan, in the world view | Slice 3; a paid picture, on the owner's go; RMD26 waits for the kit's slice 9 |
| 5. **The phone and its masts** | RMD27; X36, X40 | Voice and data by cells and by satellite phone | Slice 4; paid pictures |
| On its own word | RMD29 | A taken device read by others | Radio mail's slice 6, as PT5 |

## Open questions

None on the Decisions page: the four first listed here were answered by card the same day (cards 8 to 11
[above](#the-owners-cards-14-dec-2026)). **Still to be asked before it is built**: what anyone but the player may do at a desk that
switches machines (card 10).

## Limits and unknowns

- **How much of the mail reads a letter's home as a map** was not counted: RMD21's size is unknown until it is. It is work, not doubt.
- **Whether the game's world view can carry the mail window's button on a caravan cleanly** has been read for the laptop's greyed
  button only [C], not for a full page.
- **Every figure is authored**; none has a source. Real hospital practice, real phone networks and real hand-held text terminals were
  not looked up for this record [unverified], beyond what [the pocket computers](radio-pocket-computers.md#sources) already cites.
- **No partner mod's code was read.** X14, X34 and X48 need their comments and public source read first.
- **For a next game:** the record-file kind and the way-finder's shape (ends, ways, best, pin) are game-free. A next game would
  supply its own links, places and things. The desk, the chart's lines and the devices are RimWorld's.

## Who chose what

- **[O]** The whole idea; the ward and the Ham Shack; devices across maps and tiles and in the world view, by satellite or relay.
- **[O]** The first seven cards: a full desk with voice; a real file per person; terminal and phone on the move; best way with a pin; a
  paper chart at the bed; a device shows what it last fetched; the networked desk first.
- **[O]** The four cards that followed: a little better treatment for a chart read; voice at every desktop; a desk that switches
  machines too; a device that keeps text, records and a few pictures.
- **[O]** That there were more cross-links to find than the first plan's five.
- **[A]** Every row, figure, grade and name; the record-file kind; all fifty cross-links and their slices (X51 to X53 were added on 29 Dec 2026 with another record); the order after slice 1;
  the four questions and their leans; X15's grade and setting.

**Linked from [the fine chemicals works](chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): cross-link rows for an unassayed dose, a culture host and a dependency on a chart that travels. That record's cards were answered on 24 Dec 2026; rows here change with the slice that builds them.

**Linked from [D'thorga Genomes](genomes.md)** (29 Dec 2026, design only): the chart's file (RMD13) and a genome's file (GN17) need the same thing of the store, a kind another mod can add; the genome belongs to the body's half of the chart (RMD9; GN23); genome files follow the same disk rule (RMD15; GN22), with the body as the copy that survives.

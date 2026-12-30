# Mail and data from anywhere: the networked desk, patient records and devices far from home (14 Dec 2026)

**Status (30 Dec 2026):** partly built. **Built:** the desk on the network (RMD2 to RMD8), and the laptop (PT1 to PT3). **Not
built:** what crosses the way out (RMD1), patient records (RMD9 to RMD15), the way-finder (RMD16 to RMD20), the pocket terminal
and the phone with its masts (RMD21 to RMD28, PT6 to PT16), a taken device read (RMD29, PT5), and paperwork from bed (PT4).
**Waits on:** the owner's go for each slice.

**Out of date below** (found by reading, 30 Dec 2026; mend each when you next work here, then take its line out):

- RMD20's "at most three hops" is true of repeaters; a chain of microwave links goes further (`backboneMaxHops`, DL25).
- RMD29 waits for radio mail's slice 6: that is built (4 Dec 2026).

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

**Also in this file, each a record of its own until 30 Dec 2026:**

- [A laptop, a pocket terminal and a mobile phone (4 Dec 2026)](#a-laptop-a-pocket-terminal-and-a-mobile-phone-4-dec-2026)

## Read this first

- **Only slice 1, the networked desk, is built.** Every other row waits for the owner's word, a slice at a time. No setting is added, removed or changed.
- **Three things, not one.** (1) **The networked desk**: a desktop on the home's data network does what a radio desk does. (2) **Patient
  records**: a paper chart at the bed, and a file once there is a store. (3) **Devices far from home**: the pocket terminal and the
  phone, on the move, by whichever way home serves best.
- **Reading mail already opens anywhere for the player** [C]. What the Ham Shack still holds is **sending** (a working station on that
  map) and **colonists' desk work** (they walk to a radio desk). The walk the owner described is the colonists' walk.
- **Nothing crosses the data network's way out yet** [C] (the computers kit's CK18 and CK28). The networked desk needs that step first.
- **No patient record exists in any of our mods** [C]. It is new, and it starts on paper so D'thorga Medical gains it with no radio.
- **One way-finder is owed.** No single service answers "from this tile to that one, by which way, at what speed" [C]; six services
  each answer a part. Devices need one answer.
- **This record extends three others and replaces none**: [the pocket computers](#a-laptop-a-pocket-terminal-and-a-mobile-phone-4-dec-2026) (PT rows: what each device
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

**Whose chart is it?** (**build slice `sv-s2` first**: [its plan](../other-mods/altered-carbon-plans.md#who-is-this-person-sv-s2) is the one answer this asks for; added 27 Dec 2026 from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md), SV23 and SV26) [A]. **To settle before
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

Proposals [A], in the form of [soft-dependency cross-links](../archive/soft-dependency-crosslinks.md) and
[radio ties](../radio/radio-ties-with-other-mods.md): what each link **lets**, **stops** and **changes**, and who **notices**. **Kind**: **XML**
(Defs or a tie-in folder only), **C#** (a small change in our code), **tie-in** (an optional assembly or folder, on only when the
other mod is active). **Stands** is what the met record's own status line said on 14 Dec 2026; "not read" means it has none. None is
built; each waits for the owner's word, and most wait for the slice named.

### The patient record meets

| Link | Meets, and how it stands | The link | Lets, stops, changes; who notices | Kind, slice |
| --- | --- | --- | --- | --- |
| X1 | The vitals monitor and readings mailed to a far doctor (`MailedAdvice`); [medical equipment](../systems/medical-equipment.md): built | The monitor writes its readings into the chart; the readings mailed away are the chart's page, never a second copy | **Lets** a trend be seen. **Stops** two versions of one reading. **Noticed by** the far doctor | C#, 2 |
| X2 | [Radio advice and relays](../radio/radio-advice-and-relays.md): part built | A far doctor who has the chart advises better than one told by voice alone; the chart goes ahead at the link's real speed | **Lets** preparation count. **Changes** when to call. **Noticed by** the adviser's town | C#, 2 |
| X3 | Patient referrals and discharge, MD8 in [mail and data](mail-and-data-connections.md): a record only | The chart is what a referral sends, and the discharge letter is its last page | **Lets** MD8 carry something real. **Noticed by** the referring town | C#, with MD8 |
| X4 | The medevac in [radio friends, school and medevac](../archive/radio-friends-school-medevac.md): part built | A medevac called from a device sends the chart ahead, so the ward is ready | **Changes** the minutes before a casualty lands. **Noticed by** the ward | C#, 4 |
| X5 | [Triage and replacement parts](../archive/triage-replacement-parts.md): built | The triage mark and the parts fitted are chart lines | **Lets** a later surgeon see what is in somebody | C#, 2 |
| X6 | [Vaccines and prevention](../medical/medical-care-round-two.md#vaccines-and-prevention-for-healthy-pawns-design-7-nov-2026): not read; [care needs](../archive/medical-care-needs.md): first build | Who has had what, and when the next is due, read from the chart; an outbreak page for the ward | **Lets** prevention be planned. **Noticed by** the reserve and its alert | C#, 2 |
| X7 | [Radiation](../systems/medical-radiation.md): built; [ground fallout](../world/nuclear-strike-effects.md#fallout-in-the-ground-29-nov-2026): slice 1 built | A lifetime dose history; a dosimeter's readings as lines | **Lets** the player choose who goes in next. **Stops** nothing | C#, 2 |
| X8 | [Fire, smoke and bad air](../archive/fire-smoke-and-bad-air.md): built; workplace exposure, MD9: a record only | A real exposure is written in, tied to the machine incident that caused it | **Lets** the source be found. **Noticed by** whoever runs the works | C#, 2 |
| X9 | [The analyser bench](../signals-and-defence/analyser-bench.md): design only; laboratory results, MD2: a record only | Findings arrive as chart pages | **Lets** results be kept with the patient | C#, with the bench |
| X10 | [Care, friends and frenemies by mail](../archive/radio-care-mail.md): built | Therapy by mail is noted; a far therapist may be sent the pages the patient allows [A] | **Changes** what a therapist knows. **Noticed by** the patient | C#, 2 |
| X11 | [Identity cards](../archive/identity-cards.md): built | The card names whose chart it is; a stranger with a card can have their chart asked for from their home town, by mail | **Lets** a rescued stranger be treated with knowledge. **Noticed by** their town | C#, 4 |
| X12 | [Prisoner transport](../vehicles/vehicle-trailers.md#the-prisoner-transport-trailer-13-nov-2026): not read; [client states](../world/client-states-wars-diplomacy.md): part built | A prisoner's or a client's chart travels with them, or is asked for by mail | **Lets** a hand-over include their care. **Noticed by** the receiving side | C#, later |
| X13 | [The nuclear pulse](../world/nuclear-pulse-and-radio.md): built; the game's solar flare; a power cut; a fire in the server room | **The paper chart is the copy that survives; the file is the copy that travels.** A reason to keep both | **Changes** nothing by code: it follows from RMD14 and RMD15. **Noticed by** the ward on the day the lights go out | None |
| X14 | Hospitality, MD13: a record only; other authors' medical mods on the owner's list | A guest's stay for care adds to their chart; another author's treatments appear as lines where their conditions can be read by name | **Lets** other mods' care be remembered. **Stops** nothing without them | Tie-in, later |

### The networked desk meets

| Link | Meets, and how it stands | The link | Lets, stops, changes; who notices | Kind, slice |
| --- | --- | --- | --- | --- |
| X15 (its use at home, for a works, built in Framework 0.1036.0: [running a works](../machines-and-chemistry/running-a-works.md), HM340 to HM343) | [The shared machine model](../machines-and-chemistry/machine-systems.md): part built; [building systems](../archive/building-systems.md): built | **A control room**: any machine's tab, log and alert read from a desk on its network, **and the desk may start and stop it** [O, card 10]. The machine's log says which desk switched it. A desk that has lost its network shows the machine greyed, with the reason. **Risk: moderate** [A]: a machine stopped or started with nobody beside it, by the player's own order, seen in its log; so its own setting, on | **Lets** a plant be watched and run from one room. **Stops** nothing. **Changes** where operators sit, and what a cut cable costs. **Noticed by** the operators, the machine's log, and anyone who takes the desk | C#, after 1 |
| X16 | The Fleet page and [vehicle contracts](../archive/vehicle-contracts.md): built; service dossiers, MD5: a record only | The yard's office: a vehicle's logbook as a record file; a dossier sent to a depot from the desk | **Lets** MD5 carry something real | C#, with MD5 |
| X17 | [Crewless vehicles](../archive/autonomous-vehicles.md): built; [crewless aircraft](../aircraft/autonomous-aircraft.md): part built; [aircraft orders](../archive/aircraft-orders.md): designed | An operator's console on the network, not only in the radio room. Control and picture still take their channels | **Lets** operators sit apart from the radios. **Stops** nothing. **Noticed by** the ledger | C#, after 1 |
| X18 | [The comms console](../archive/radio-comms-console.md): shape S2 built | Whether a networked desktop counts as a comms console for calls to factions (RMD4 says its voice does) | **Lets** diplomacy from any desk | C#, 1 |
| X19 | Production orders (MD3), ordering goods (MD17), the credit union (MD18), in [mail and data](mail-and-data-connections.md): built or in progress | The counting house: orders, the Ledger and transfers from a desk | **Changes** who does the colony's trade, and where | C#, 1 (RMD3) |
| X20 | [Client states, wars and diplomacy](../world/client-states-wars-diplomacy.md): part built | Orders to client states from any desk; in a war, a cut cable or a taken desk matters | **Noticed by** the client states, and by a raider with wire cutters | C#, 1 |
| X21 | Joint research; Research Papers (MD14); the kit's research help: built | Reads and loans from a study | **Lets** a researcher stay at the bench | C#, 1 |
| X22 | School of the Air in [radio friends, school and medevac](../archive/radio-friends-school-medevac.md): built | A classroom desk; a lesson fetched as a file where the school is far | **Lets** school be a room of its own | C#, 1 |
| X23 | [The colony gazette](colony-gazette.md): slices 1 to 3 built; [the broadcast station](../radio/radio-broadcast-station.md): design only | The paper read on screen; the station plays from the store's music (CK33) | **Changes** recreation. **Noticed by** listeners | C#, later |
| X24 | [The weather station](../world/weather-station.md): slice 1 built; [soil](../farming/farming-soil.md): part built; [remote farms](../farming/farming-remote-farms.md): research only | The farm office: forecast, frost warning and soil records (as record files) at a desk by the fields | **Lets** the grower decide without a walk | C#, later |
| X25 | [Recon satellites](../space/recon-satellites.md): first slice built; [the satellite planner](../archive/satellite-planner.md): built | Pictures are read at any desktop already; **RS17's distortion on a poor link applies to every screen**, desk and device alike | **Stops** bad information looking good. **Noticed by** whoever reads the screen | C#, with RS17 |
| X26 | [The logbook, QSL cards, SSTV and Morse](../archive/radio-logbook-qsl-sstv-morse.md): part built | The station's log kept from another room; an SSTV picture read at any desk | **Lets** the log be a clerk's work | C#, 1 |
| X27 | [The notice layer](../screens-and-first-steps/notices.md): built | A notice may name the desk or device that can act on it, and open there | **Changes** a notice from news into a task | C#, 1 |
| X28 | [Signal delay](../radio/signal-delay.md): LT1 and LT2 built | Voice at a desk through a satellite carries the same delay; the network adds none worth counting [A] | **Noticed by** the link sheet | None new |
| X29 | [Machine noise](../archive/radio-machine-noise.md): MN1 built | Desktops, switches and racks near the antennas are noise sources by the existing layers; moving desks away from the radio room quietens it | **Lets** the network pay for itself in a cleaner floor. **Noticed by** every weak contact | XML, 1 |
| X30 | The rogue persona core in [the computers kit](computers-kit.md): built, its setting off | "No way out to the radio" already lowers its chance. Remote access is that way out: convenience has a price | **Changes** whether the rack room is given a gateway. **Noticed by** the core | None new |

### Devices away from home meet

| Link | Meets, and how it stands | The link | Lets, stops, changes; who notices | Kind, slice |
| --- | --- | --- | --- | --- |
| X31 | Vehicles' radio fits, the satellite dome, [vehicle HF](../archive/radio-vehicle-hf.md): slice 1 built; [crew machines](../vehicles/vehicle-crew-machines.md): part built | **A vehicle is a moving gateway**: its crew's devices use its radio and antenna, and charge aboard (PT3) | **Lets** a command vehicle be worth its name. **Changes** which vehicle a party takes | Tie-in (Vehicle Framework), 4 |
| X32 | The flying relay in [radio links](../systems/radio-links.md): built | An aircraft overhead carries devices' data as it relays voice today | **Lets** a party be reached where no mast stands. **Noticed by** the aircraft's fuel | Tie-in, 4 |
| X33 | [Working boats](../boats-and-submarines/working-boats.md) and the coast station: part built | A ship's devices by the marine band and MF; a crew's mail at sea | **Lets** a coaster's crew write home | Tie-in, later |
| X34 | The gravship (Odyssey) | A gravship is a home that moves: its own store and gateway aboard, landing out of reach of the old one | **Changes** what is copied before lifting off. **Noticed by** both stores | Tie-in, later |
| X35 | [Camping and life aboard](../systems/camping-and-life-aboard.md): built; the laptop desk | The camp's laptop desk and the pocket devices ask one way-finder | **Stops** two answers for one camp | C#, 3 |
| X36 | [Relay masts and sharing](../radio/radio-advice-and-relays.md#sharing-a-relay-mast-more-radios-and-what-a-full-mast-costs-6-dec-2026): built; [remote power](../archive/remote-power.md): built | Phone base stations share masts through the combiner, and need power in the wild | **Changes** what a mast is worth | XML and C#, 5 |
| X37 | Data relays fitted by caravans (`DataRelays.Fit`): built | The relay a caravan fits on its way out is what carries its own devices on the way back | **Lets** a road be opened for data | None new, 3 |
| X38 | [The satellite kit](../archive/satellite-kit.md): built; the planner; sky passes | A device's page says when the next pass gives it a way; the pin "satellite only" | **Lets** a lone traveller plan the hour to write | C#, 3 |
| X39 | [HF](../archive/radio-hf.md), [meteor scatter](../archive/radio-meteor-scatter.md), [over the horizon](../archive/radio-over-the-horizon.md): built in part | Slow text where nothing else reaches; the way-finder weighs them as ways | **Lets** a manpack be the last way home | C#, 3 |
| X40 | Towns' own cells (PT13); [NPC radios](../signals-and-defence/npc-radios.md): slice 1 built; [the living region](../world/living-region.md) | A town's network used by its leave, for goodwill or silver; the town knows you are there | **Lets** a caravan be reached near any rich town. **Noticed by** the town | C#, 5 |
| X41 | Being heard and direction finding in [radar and sensors](../systems/radar-and-sensors.md): built; [ground listening](../world/weather-station.md#listening-to-the-ground-seismographs-and-geophones-5-dec-2026): design only | A device that sends can be found (RMD28); the pin "stay unheard" (RMD19) | **Changes** a scouting party's habits. **Noticed by** enemies with the gear | C#, 4 |
| X42 | [Jammers](../archive/radio-jammers.md) and [electronic warfare](../signals-and-defence/electronic-warfare.md): built in part | Jamming cuts devices as it cuts every link; text holds on longer than voice, as its mode needs less | **Stops** devices being immune. **Noticed by** the device's page, which names jamming as the cause | None new |
| X43 | Code books (ML28) in [radio mail](../archive/radio-mail.md): built; wireless overhearing (CK24) | Devices are sealed by the same books; a taken device and its book are lost together | **Changes** which book a party carries. **Noticed by** those who listen | C#, 4 |
| X44 | Rescue on the road (MD17's #3): built | A party in trouble calls with its position from a device; a lost device joins RMD29 | **Lets** help be asked for from where it is needed | C#, 4 |
| X45 | Friends by letter and frenemy notes (PT9): built | Short notes from the road keep a pair alive while one travels | **Noticed by** opinions and the social log | C#, 4 |
| X46 | [Town help by radio](../archive/town-help-by-radio.md): built; the trade net and price lists | Asked for from the field; prices checked before choosing the road | **Changes** a trading journey: the route is chosen on the way | C#, 4 |
| X47 | [The survey truck](../archive/vehicle-survey-truck.md): not read; survey packages, MD10: a record only | Readings and survey packages sent from the cab as files | **Lets** a survey arrive before the truck does | Tie-in, later |
| X48 | Vanilla Outposts Expanded, MD16: a record only; remote farms | An outpost's statements read on a device on the way there | **Lets** a visit be planned on the road | Tie-in, later |
| X49 | The carried battery; [charge reserve](../archive/charge-reserve.md) and [the house battery](../archive/house-battery.md): built | A device's charge follows the shared rule: it warns, then shuts, never flat by surprise; it charges in a vehicle from the house battery | **Stops** a dead device with no warning | C#, 4 |
| X50 | [History views](../archive/history-views.md): part built | A device's ways home over time, drawn as links and signals already are | **Lets** a dead spot on a road be seen afterwards | C#, later |
| X51 | [Research, letters and payback](research-letters-and-payback.md), RW29: a record only (added 29 Dec 2026) | The board (built as a tab of the Mail and data window in Signals and Society 0.590.0) read at any networked desk, and a notice answered from there | **Lets** the world be read from the workshop | C#, later |
| X52 | The same record, RW19: a record only | A paper's real figure on a screen, drawn from the same records the desk's other pages read | **Lets** a paper be read where its subject is | C#, later |
| X53 | The same record, RW39 and RW40: a record only | An affair that came due, seen from a desk: the first letter, the day, and what came of it | **Noticed by** whoever answers the next letter | C#, later |

### Left out, with the reason

- **Submarines**: on the back burner by the owner's word of 20 Nov 2026. No row.
- **Anything that touches a threat**: no device or desk adds, cancels or resizes a raid.
- **A second speed or routing model**: every row uses the link budget, the ledger and the transfer sum that exist.

## Relays

**What this record needs of relays** (the radio's rule to cross-link them): the way-finder (RMD16, RMD20) treats a relay chain as one
of a device's ways, exactly as [radio advice and relays](../radio/radio-advice-and-relays.md#relays) records them: a chain as good as its worst
hop, at most three hops, a relay that carries data only where it has a modem. It needs **nothing new** of them. Where a device has no
way, the page names the relay that would give it one, before any setting is thought of.

## Links with other records

Every record a cross-link names carries a line back to this one. Four more that the rows lean on:

- **[Data over the radio](../archive/radio-data-links.md)**: what crosses the way out (RMD1) is its transfer, and the way-finder gives its speeds an end with no map.
- **[Radio on the go](../archive/radio-on-the-go.md)** and **[radio everywhere](../archive/radio-everywhere.md)**: calls from wherever somebody is; RMD4 and RMD22 are their desk and text halves.
- **[Radio from orbit](../archive/radio-from-orbit.md)**: the satellites a device may use or be pinned to (X38).
- **[Radio links](../systems/radio-links.md)**: the living page, which lists the way-finder as Planned.
- **[Launch control, Part H](../space/launch-control.md#part-h-reading-the-screen-lc-s10-lc-s11-lc-s12)** (23 Dec 2026, design only): the screens
  of slices 3 to 5 that draw a map or a list of far devices take the kit's colour key (LC69) and never cut a figure (LC70), and are
  read against [its checklist](../space/launch-control.md#reading-the-checklist) when planned.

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
  not looked up for this record [unverified], beyond what [the pocket computers](#sources) already cites.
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

**Linked from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): cross-link rows for an unassayed dose, a culture host and a dependency on a chart that travels. That record's cards were answered on 24 Dec 2026; rows here change with the slice that builds them.

**Linked from [D'thorga Genomes](../medical/genomes.md)** (29 Dec 2026, design only): the chart's file (RMD13) and a genome's file (GN17) need the same thing of the store, a kind another mod can add; the genome belongs to the body's half of the chart (RMD9; GN23); genome files follow the same disk rule (RMD15; GN22), with the body as the copy that survives.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (14 Dec 2026):** slice 1, the networked desk, is built (Signals and Society 0.467.0): a desktop on a data cable with a working station sends mail, calls factions, keeps the watch and takes desk errands, through the station and on its channels (RMD2 to RMD8; RMD6 was the store's already). Not built: RMD1's transfers across the way out (CK28), RMD5's alert (the greyed buttons say why instead), and the other desk jobs, which stay at the station; slices 2 to 5 are design only. The owner's seven cards and the four that followed are answered ([below](#the-owners-cards-14-dec-2026)); rows RMD1 to RMD29 and the cross-links X1 to X50 are proposals, each waiting for the owner's word, with the networked desk chosen as the first slice.

## A laptop, a pocket terminal and a mobile phone (4 Dec 2026)

**Status (10 Dec 2026):** **slice 1, the laptop, is built** (Radio Framework 0.364.0, Framework 0.565.0; [as built](#slice-1-as-built-10-dec-2026)), with its paid picture. The four faults of letters to friends were built on 6 Dec (Radio Framework 0.255.0, Framework 0.500.0; [as built](#the-four-faults-as-built-6-dec-2026)). The pocket terminal and the phone are not built; each waits for the owner's word. The owner's four answers are in ([below](#the-owners-answers)), and the two cards of 10 Dec are in [slice 1, as built](#slice-1-as-built-10-dec-2026).

**Where it came from:** with the go for [radio mail's fourth slice](../archive/radio-mail.md#slice-4-as-built) the owner wrote: "Maybe we could introduce a laptop and/or mobile phone (or PDA?) into the game too. I've been mulling that over for sometime now." [O]

**How to read the marks:** **[O]** the owner's words; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in our code or Defs, or in the index of the owner's mods; **[S1] to [S3]** a [source](#sources); **[unverified]** a real-world claim with no source read.

### Read this first

- **The three are different things, not three sizes of one.** A laptop is a **desk** you can carry. A pocket terminal is a **screen for a radio** you carry already. A mobile phone is a **network** that somebody has to build.
- **The agent's lean is that order** [A]: the laptop first, then the pocket terminal, then the phone.
- **None of them is magic.** Each gets only what a radio really brings it, as all our mail does. A laptop with no radio beside it is for reading and writing.
- **All three need pictures we do not have.** Pictures are bought only on the owner's go.

### What exists today

| What | Where it stands | What it means here |
| --- | --- | --- |
| The mail window opens only at a home's radio station [C] | `Window_RadioMail` | Somebody on the road cannot read or ask for anything themselves |
| Letters to the road are read out by voice, or fetched where mail is held [C] | `RoadPost` | It works with no computer at all, and goes on doing so |
| Every FM radio, the hand-held too, has a slow modem of 1,200 bit/s [C] | `Modes.xml` | A pocket terminal needs **no new radio**. The real things work so too: amateurs read their Winlink mail on a hand-held's own small screen [S1] |
| An HF manpack and a satellite manpack [C] | `HF.xml`, the satellites | With a laptop beside them, a caravan has a whole mail desk in the wild |
| Towns, sizes, grades, questions, price lists [C] | `SatelliteMail`, `TownPrices` | All of it is there to be shown on another screen |
| Nothing like these in the owner's mod list [C] | The index of active mods, 4 Dec 2026 | No clash. Vanilla Furniture Expanded has two desk computers for recreation, which stay as they are |

### The rows

#### A. The laptop

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| PT1 | **A laptop** [A]: a case with a screen, about 2 kg, made at the fabrication bench. Carried in somebody's pack or a caravan's goods, or set down on any table | **Lets** the mail be read and written away from the desk. **Stops** nothing. **Changes** who deals with the mail: anyone with a quiet hour, in bed or at a halt. **Noticed by** its carrier, and by whoever robs the caravan | One thing and one comp. Nothing while shut | Low. No setting |
| PT2 | **The mail desk of a caravan.** At a halt, with a laptop and a radio that carries data (a hand-held near home, a manpack by HF or satellite): the whole mail window, with the caravan as the desk | **Lets** somebody on the road ask a town ahead for its prices, and turn off towards the better market. **Changes** a trading journey: the route is chosen on the way. **Noticed by** the towns asked | The largest part of slice 1: today a piece of mail belongs to a home with a map [C], and would have to belong to a caravan too | Low |
| PT3 | **Battery** [A]: a day and a half of use. Charged on a powered table, in a running vehicle, or by a folding solar panel | **Stops** endless use in the wild. **Changes** what is packed | One figure, worked out when it is used | Low. **The pocket terminal has one too**, by [the owner's answer](#the-owners-answers) |
| PT4 | **Work that is only paper, anywhere.** Joint research reads and letters, price lists, the link sheet and the HF week, on the laptop | **Lets** a bedridden researcher still do something for the project. **Noticed by** the research | The windows are there. Research from bed needs a job of its own | Low |
| PT5 | **A laptop that is lost takes its letters along.** Whoever takes it from a caravan can read the last of them | **Changes** what one writes before a dangerous journey. **Noticed by** raiders | Belongs to [radio mail's slice 6](../archive/radio-mail.md#an-order-of-slices), and waits for it | **High**: so its setting starts off, as the owner chose there |

#### B. The pocket terminal

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| PT6 | **A pocket terminal** [A]: a small screen with keys, in the pack, that uses **the hand-held radio its owner wears** | **Lets** a person get a message and not only the colony. **Changes** orders at a distance: they are read, and not missed. **Noticed by** its owner | It asks the radio net what it knows already. Messages are 200 to 300 bytes: a few seconds on the slow modem | Low |
| PT7 | **Text gets through where speech does not.** A message needs less of a signal than talk, and waits until there is one | **Lets** a digital call be answered from a deep mine or a noisy works. **Stops** nothing. **Changes** where relays must stand | The mode is there (the data modem's own least signal) [C] | Low |
| PT8 | **Somebody who cannot hear or cannot speak is on the air like anyone else** [A]. Calls by voice need hearing and talking [C]; text needs neither | **Lets** a deaf colonist keep the radio watch by screen, take advice, and be called to a fire. **Noticed by** the watch, the doctors, and themselves: a small good mood | A check in the listeners' rule, and a screen at the desk | Low. **The agent thinks this row is worth the whole thing** |
| PT9 | **Notes to one another at home.** Friends and couples in reach write short notes at work; a kind one lifts them, a quarrel goes on by text | **Changes** nights apart and long shifts. **Noticed by** opinions, and the social log | The game's own interactions at a distance, drawn now and then for pairs in reach, never every tick | Low. A setting for how often, as for radio friends |
| PT10 | **The lamp in the pocket.** The mail's alert finds a person: whoever the player names as the colony's operator brings it up from where they are | **Changes** little, but it is how it would be | Little | Low |

#### C. The mobile phone

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| PT11 | **A phone needs a cell.** A **base station** stands on a mast, with a set number of calls at once, and is joined to your exchange by microwave or cable | **Lets** everybody be reached, at the price of a network. **Changes** where masts are built: coverage is a map to fill. **Noticed by** whoever climbs up to steal the copper | A new band, a new kind in the channel ledger, and the coverage picture we have for repeaters [C] | Low |
| PT12 | **How far**: one real system stops at about 35 km from its mast, by the time its signals take [S2]. On our world that is a few tiles at most [A] | **Changes** outposts: each road needs its row of masts | A limit by distance on top of the link's own | None |
| PT13 | **Towns with their own cells.** Highly developed factions have them: near such a town your phones work by its leave, for goodwill or silver | **Lets** a caravan be reached wherever people live well. **Noticed by** the town, which knows you are there | A figure in the settlements' radio kits [C] | Low |
| PT14 | **Phones are a distraction** [A]. Somebody with a phone and little love for their work looks at it: a little slower, and in better spirits | **Changes** the choice who gets one. **Noticed by** their work and their mood | A small factor, asked when a job starts | Moderate: so a setting, on |
| PT15 | **Everything stops when the mast does.** Cut the power, or lose the one mast, and a colony that has given up its radios is silent | **Changes** how a raid begins. **Noticed by** everybody at once | None: it follows from PT11 | Moderate. It can be seen coming: the radios still work, and an alert says when a colony has no other way |
| PT16 | **A satellite phone** [A], for one who travels alone: the satellite manpack's work in a pocket, voice and text, with the satellite the player has up | **Lets** one person be called anywhere under the sky. It overlaps the **satellite manpack** we have | A smaller, dearer set with a weaker antenna | Low |

**"What if" rows, marked speculative [A]:** a wrong number from a town forty years gone, on a phone found in a ruin. A colonist whose phone holds pictures of people who are dead, and who will not have it repaired lest they be lost. A
raider's phone taken in a fight, with the last message on it: where their camp is, and somebody asking when they will be home.

### The owner's answers

Given on D'thorga Companion's Decisions page on 4 Dec 2026, with every option as it was offered. **Bold** is the choice. None is open.

| | Question | Offered | The owner's answer |
| --- | --- | --- | --- |
| 1 | Which comes first? | **The laptop** (the agent's lean) · The pocket terminal · The phone and its masts · All three together | **The laptop** |
| 2 | What is a mobile phone here? | A real network of masts (the agent's lean) · Carried by the relays you have · Only a satellite phone · No phone | **In their own words:** "A real network of masts with satellite phone offered as well; whatever's strongest and/or offers the most benefits for what's required in the moment. This is sort of what's happening now, too!" |
| 3 | How is a pocket terminal carried? | **In the pack, beside the radio** (the agent's lean) · On the belt · Built into the hand-held as an upgrade | **In the pack, beside the radio** |
| 4 | Do the laptop and the pocket terminal need charging? | **Yes, both** · Only the laptop (the agent's lean) · No | **Yes, both** |

**What they change** [A, from the answers]:

- **The satellite phone (PT16) joins the phone's slice.** One phone, or two kinds, is left for that slice. Either way **a call takes whichever way serves it best at that moment**, mast or satellite, without being told, as our calls choose among radios today.
- **A pocket terminal has a battery too** (PT3 holds for both): about a day and a half. So that it is never a chore for each colonist, its owner puts it on charge at night by themselves, at any powered bed-side or table, and it warns before it is empty.

### An order of slices

| Slice | Rows | What it gives |
| --- | --- | --- |
| 1. **A laptop in the wild** | PT1, PT2, PT3 | Mail, prices and leads from a halt |
| 2. **Text for people** | PT6, PT7, PT8, PT10 | A terminal in the pocket, and a place on the air for those who cannot hear or speak |
| 3. **Life with them** | PT4, PT9 | Paper work from bed, notes between friends |
| 4. **The phone network** | PT11 to PT16 | Masts, cells, coverage, what goes with it, and the satellite phone |
| On its own word | PT5 | A lost laptop read by others (with radio mail's slice 6) |

### The devices and letters to friends (6 Dec 2026)

**Why this section:** the owner saw their colonists' Personal mail full of notes between their own people, where the design of
[friends by letter](../archive/radio-care-mail.md#who-writes-to-whom-cl36-cl37) wanted contact with people outside the colony above all. The
owner then wrote: "I think something that would help with this, and we were planning to implement anyway, is PDAs, laptops, and
possibly cell-phones if they themselves offer something unique that the others don't or fill a niche themselves." [O]

#### What the owner's colony showed

Read on 6 Dec 2026 from the save PG14 with `scripts/query-save.py components` and the code [C]. **Nothing was changed.**

| Kind | Pairs | Pairs that have swapped a letter | Letters swapped |
| --- | --- | --- | --- |
| Frenemies (our own people, notes by hand) | 14 | 13 | 1 to 3 each |
| Friends by letter (mostly people outside) | **37** | **1** | **1 in all** |

- **Every letter in the owner's Personal folder was a frenemy note** ("…, a note" is the frenemy subject).
- **Friends by letter begin, and are never written to.** On 36 of the 37 pairs the time of the next letter (`writeAt`) is still the
  moment the pair began. Where nothing would carry a letter, that time moves on by 6 hours, so the writing job stops before it asks.
  What stands before that point ([PenPalJobs.cs](../../../src/PhobosRadio/Work/PenPalJobs.cs)): **a free seat at a working radio desk**
  (`RadioAdvice.NearestDesk`), and the recreation pick itself. The owner's terminal showed somebody on the radio watch at the desk.
  **Which of these stops it is not proven** [A]: a look inside the running game, or a Debug line, would say.
- **The dead pairs fill the cap**: 37 of 40 places. A pair where nobody writes never ends; the 20 days' give-up counts only a letter
  under way.
- **One far person is written to by many of ours**: Emi by 10, Mikio by 6, Solaris by 5. Only a pair with the same colonist is refused.
- **Our own people's letters are marked "stranger"**: `OwnPost.From` never makes the writer a known sender, so the mailbox marks the
  first letter from each.
- **The owner's Player.log of 6 Dec 2026 holds no error from any of this**, so it fails quietly. The game stopped writing its own
  messages at 18:41, at its limit, so later lines of that run are missing.

#### What the devices would fix, and what they would not

| Fault | With a laptop or a pocket terminal |
| --- | --- |
| Writing needs a free radio-desk seat | Fixed for whoever carries one: in bed, at a halt, at any table |
| Writing happens only as recreation at a desk | A pocket terminal fits a short message into a spare moment, with no walk |
| A pair falls quiet while one of ours is in a caravan | A laptop on the road (PT2) keeps it going |
| Personal mail is mostly from within the colony | The devices are about reach, so what they carry goes outward |

**Not fixed by any device, and to be fixed anyway** [A]: the dead pairs in the cap, one far person shared by many, and "stranger" on
our own. **Nor would a colony without devices write at all** while a desk is needed, if devices became the only way: a tribal or early
colony would lose friends by letter. **The agent's lean, fairly sure** [A]: a letter by hand needs any table or desk, as the game's
own recreation does, and the devices add speed, reach and new kinds of contact. This is decision `pen-letters-desk`.

#### A place of its own for each

| Device | Its place in letters | What only it does |
| --- | --- | --- |
| **Laptop** (PT1 to PT4) | **Long letters anywhere**: in bed, ill or laid up, or at a halt on the road | **Things sent with a letter**: pictures, and video on tape, as it counts as a screen by CL20's list. Letters from the road keep a pair alive while one travels |
| **Pocket terminal** (PT6 to PT10) | **Short messages, often**, by the hand-held its owner wears; 200 to 300 bytes is seconds at 1,200 bit/s | **Somebody who cannot hear or speak writes as anyone does** (PT8). A message waits until there is a signal, so it goes from mines and noisy works |
| **Mobile phone** (PT11 to PT16) | **Talking, not writing**: a call to a friend at a town with its own cells (PT13), or by satellite phone anywhere | **The only one with a voice**, where hearing and speech allow. A call is worth more closeness than a letter, at the price of masts that can be cut (PT15) |

- **PT9 is frenemy notes already** [A]: "notes to one another at home" is what frenemies do by hand since Radio 0.226.0. The agent's
  lean is that PT9 becomes the same correspondence by terminal, for friends and frenemies, and never a second system. This is
  decision `pt9-notes-at-home`.
- **Contact tilted outward** [A]: notes by hand stay for people at one home; what the devices carry counts as reach, and goes mostly
  to people elsewhere (friends by letter, the colony's other homes, towns). Nothing is forbidden. This is decision `devices-reach-out`.

#### An order, the agent's lean [A]

1. **The four faults first**: writing at any table, pairs that end when nobody writes for about 20 days, a few of ours at most for
   each far person, and our own people known. Small, and they make the feature work. They also show whether the devices are needed
   for the balance, and not only for it to work.
2. **Slice 1, the laptop** (the owner's first choice, 4 Dec 2026): letters and mail from bed and the road.
3. **Slice 2, the pocket terminal**, with PT9 as decided.
4. **Slice 4, the phone network**, where calls to friends are its part in correspondence.

#### The owner's answers (6 Dec 2026)

On the Decisions page, each as the agent leaned [O]:

- `pen-letters-desk`: **at any table or desk.** Built.
- `pt9-notes-at-home`: **one correspondence.** PT9 is frenemy notes by terminal when slice 2 comes, never a second system.
- `devices-reach-out`: **mostly outside the colony.** What the devices carry counts as reach, and goes mostly to people elsewhere.

#### The four faults as built (6 Dec 2026)

Step 1 of the order above, in Radio Framework 0.255.0 and Framework 0.500.0.

| Fault | As built | Figure [A] |
| --- | --- | --- |
| Writing needs a free radio-desk seat | A letter is written on a chair at a table, as the game seats somebody for a meal, or at a radio desk where that is nearer. The chair search is the Framework's `TableSeats`, read from the game's own `Toils_Ingest.TryFindChairOrSpot` | 32 cells, the game's own for a meal |
| Dead pairs fill the cap | Where one of ours leaves a letter unwritten too long, the two lose touch: the pair ends with a line in the station's Log. Never while the writer is away from home. Frenemy notes are left out: they see each other daily | 20 days (`PenPalRule.QuietDays`), counted for older pairs from the first hour they are loaded |
| One far person shared by many | No new pair with somebody out in the world who has that many of ours writing already; pairs already begun are kept | 2 (`PenPalRule.MostOursEach`) |
| Our own marked "stranger" | Everything `OwnPost.From` writes makes its writer known, unless the player blocked them: letters, letters from the road, our vehicles' and places' reports | |

**Cost**: the chair search runs only when somebody with time off has a letter due, once, as for a meal; the rest are a few reads of a
pair already looked at each hour. Not measured.

#### Cost of this part

- **Writing anywhere costs what writing at a desk costs**: the same recreation pick, less the search for a desk.
- **A device shut in a pack costs nothing**, as [below](#cost-1). A terminal is asked only when a message is for its owner.
- **Measured, never assumed**: a recording with `scripts/perf.py` once built, asked of the owner first.

### Slice 1, as built (10 Dec 2026)

The owner, 10 Dec 2026: "Can you get started on #1" (the laptop). **[O]**

#### The owner's two cards (10 Dec 2026)

| | Question | Offered | The owner's answer |
| --- | --- | --- | --- |
| 1 | How does a laptop work for a caravan? | **At camp** (the agent's lean) · On the move too (a rework of the mail, where every letter belongs to a home with a map) · Camp now, move later | **At camp** |
| 2 | Buy the laptop's picture? | **Yes, up to US$0.30** (the agent's lean) · Not yet | **Yes**; two tries cost US$0.11, and the owner picked try 2 |

So **a caravan on the move is no desk**: its button stays in view, greyed, saying to make camp. Camping is the base game's own (`Camp`, a
`WorldObjectDef` of Ludeon's), and since Radio 0.362.0 a camp is a full radio place (`WorldPlaces.PlayersPlace`). That answers this
record's one real risk ("whether mail can belong to a caravan"): it never has to, because at camp the caravan has a map.

#### What was built

| Row | As built | Figure [A] |
| --- | --- | --- |
| PT1 | **Field laptop** (`PhobosRadio_Laptop`): made at the fabrication bench after Fabrication and local radio; Crafting 6, Intellectual 4. Carried in a colonist's inventory. Its button, Open the mail, is on the colonist (D'thorga Framework's `PawnCommands`, as for a hand-held carried in a pack) | 2 kg; 15 steel, 10 plasteel, 4 components; 9,000 work |
| PT2 | **A laptop desk** (`LaptopDesks`): at a place of the player's with no working station, a colonist who is awake, on their feet and has hands, carrying a laptop with charge and wearing or carrying a radio, makes a desk. Its radios are the mail's ends (`FactionDoctors.MailEnds`, used by data radio, HF and the satellites), built the same way as a caravan's (`CaravanRadios.EndsFrom`, shared). `SatelliteMail.HasStation` counts the desk. Where a station works, the station is the desk and the button opens the mail there. The laptop is the screen: once written, mail goes by the radio's modem, so it keeps going while the laptop is shut | The colonist with the most radios is the desk |
| PT3 | **Battery**: D'thorga Framework's `CompPhobosCarriedBattery` and game-free `CarriedBatteryRule`, with tests. Drawn on only while the mail window is open at the laptop desk. Warns once below its warning share; at its floor it shuts, the window closes and a message says why (the shared rule, "stored charge is never flattened by surprise"). Charges while set down beside anything on a power net with power | 36 h of use; 4 h to charge; warns at 20 %; shuts at 5 % |
| PT8, half | **Typing needs neither hearing nor speech**: the desk asks for hands, not talk | |

**Simplifications [A]**: charging takes nothing from the net (a laptop draws tens of watts); a laptop's radios on the map count from
the map's tile as a caravan's do, with no walls between them and the sky; the HF desk job (somebody sitting at a station for HF's
hours) stays with stations, since nobody sits at a carried radio. **Not built in this slice**: charging in a running vehicle or by a
folding solar panel (PT3's other two ways), and reading or writing from bed (PT4, slice 3).

**Relays**: data radio from a camp goes through the relays that carry data, as a station's mail does
([radio advice and relays, Relays](../radio/radio-advice-and-relays.md#relays)); a hand-held reaches home only near it, so a far camp leans on one.

**Pictures**: the laptop's own (`Things/Laptop.png`, record beside it under `assets/records/`), which its button uses too.

**Tests**: rows 2161 (the desk at camp, the caravan's greyed button) and 2162 (the battery), each with seen-in-play notes
(`radio.laptop.opened`, `radio.laptop.drawn`, `radio.laptop.shut`).

**Cost**: nothing while no laptop is carried or the window is shut. A place with no station is looked over once a rare tick, only when
something asks for its desk (its free colonists' inventories and worn clothes), and kept that long. While the window is open at a
laptop, one battery draw every 250 ticks. Not measured yet: a recording with `scripts/perf.py`, asked of the owner first.

### Cost

- **Nothing runs for a thing that is shut in a pack.** A laptop is worked out when its window is open, a terminal when a message is for its owner.
- **A caravan's desk** (PT2) adds its own ends to the search for a way, at a halt and only while the window is open or a piece of its mail is under way: the same sums as a home's, once every 250 ticks.
- **Notes between people** (PT9) are drawn for a few pairs an hour, over a list the net has already of who is in reach.
- **The phone's coverage picture** would be the repeaters' own, which starts switched off.
- All of it is to be measured with `scripts/perf.py` before it is called cheap, and that asks the owner first.

### Where code would go

- **In the Radio Framework**: the laptop and terminal as Defs with one comp each, and a "desk" that a home's map or a caravan can be, taken out of `Window_RadioMail` and `SatelliteMail`, where today it is always a map.
- **In the Framework's core**: a battery for a carried thing (nothing in it is about radio), in the same change as its first user.
- **Pictures to buy, on the owner's go**: a laptop open and shut, a pocket terminal, a phone, a base station. One each in our own style.

### Limits and unknowns

- **Whether mail can belong to a caravan** has been read for and not tried: a piece knows its home by a `MapParent` [C], and a caravan is not one. This is the one real risk to slice 1, and it is work, not doubt.
- **A caravan's hand-held reaches home only near it.** In the far wild the laptop needs a manpack, and slice 1 is worth most to those who have one.
- **Weights, costs, battery life and sizes** are the agent's and stand for revising. None has a source.
- **How long a real pocket terminal's battery lasts beside a hand-held's** [unverified].

### Links with other records

- **[Mail and data from anywhere](#cross-links)** (14 Dec 2026, design only): RMD21 to RMD29 take the pocket terminal and the phone onto the move, under one way-finder with the owner's pin, with a memory of their own; the laptop stays at camp.
- **[Radio mail](../archive/radio-mail.md)**: what all of it shows, and slice 6 for a laptop that falls into other hands.
- **[Care, friends and frenemies by mail](../archive/radio-care-mail.md#c-tapes-the-shelf-the-wallet-and-the-recorder-step-2)** (design approved 5 Dec 2026): what counts as a screen for a video is a list in XML (its row CL20), so a laptop becomes one by data alone.
- **[Radio advice and relays](../radio/radio-advice-and-relays.md#relays)**: a pocket terminal's text goes by the relays that carry data, and the phone's masts stand beside them.
- **[Radio on the go](../archive/radio-on-the-go.md)** and **[radio everywhere](../archive/radio-everywhere.md)**: calls from wherever somebody is. Text is their quieter half.
- **[Data over the radio](../archive/radio-data-links.md)**: the speeds and sizes.

### Who chose what

- **[O]** That a laptop, a mobile phone or a PDA might come into the game.
- **[O]** By the answers: the laptop first; a network of masts with a satellite phone beside it, whichever serves best; the terminal in the pack; batteries in both.
- **[O]** (6 Dec 2026) That PDAs, laptops and phones would help letters reach outside the colony, each where it offers something the others do not.
- **[O]** (6 Dec 2026, on the Decisions page) A letter by hand at any table or desk; PT9 one correspondence with frenemy notes; the devices' contact mostly outside the colony.
- **[O]** (10 Dec 2026, by card) A caravan's laptop works at camp; the laptop's picture bought, try 2 picked.
- **[A]** Every row, figure, name and default; the rest of the order; the reading of the owner's save of 6 Dec 2026, and the leans of its three decisions.

### Sources

Read on 4 Dec 2026 in the summaries of a web search, not in full.

- **[S1]** IEEE Spectrum, [Hacking Ham Radio for Texting](https://spectrum.ieee.org/ham-radio-text-hacking), and the club pages the same search gave: 1,200 bit/s is packet radio's usual speed on VHF, cheap hand-helds are used for it, and Winlink mail can be read and sent from a hand-held's own screen and
  keys. Which page said which was not checked.
- **[S2]** Wikipedia, [Timing advance](https://en.wikipedia.org/wiki/Timing_advance): the time a GSM phone's signal may take limits a cell to about 35 km.
- **[S3]** A search of the Steam Workshop for phones, laptops and cell masts found none that gives colonists a working phone or laptop. A search that finds nothing proves little.

**Linked from [research, letters and payback](research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): PT4's paper work from bed would include writing a review from a full folder (RW5) and reading the board (RW29).

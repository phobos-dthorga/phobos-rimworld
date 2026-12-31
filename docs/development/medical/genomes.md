# D'thorga Genomes: living things read, kept, sent and written, and a House's line (29 Dec 2026)

**Status (30 Dec 2026):** design only; no mod folder exists. **Built:** nothing in the game. The checks (gn-s1) are done, and
every card is answered. **Not built:** thirteen sketches, gn-s2 to gn-s14. **Waits on:** gn-s2 needs a plan and its own go, and
the slice of the Altered Carbon list that settles who a person is after a new body (sv-s2).

**Where it came from.** The owner, 29 Dec 2026 [O]: "I want to explore a topic or topics that touch upon something new and perhaps grand
while including thematic ideas from areas I've been finding to greatly enjoy in Rimworld quite a bit, lately. Namely, the Altered Carbon 2
mod, topics surrounding genes and genomes around it and the fact that if you die, you can just 'resleeve'". After the first round [O]:
"DNA synthesis, DNA storage, blood lines and heritage, sleeve clones, digital genomes, etc. this could make for a VERY interesting mod of
its own with perhaps Signals and Society as a hard dependency alongside Framework!" And [O]: "The grim-dark side is an absolute must have
for this kind of thing and Rimworld". On the first plan for this record [O]: "Have you worked this plan with our other, current, designs
and their handoffs in mind? Do any of the other designs and perhaps their handoffs need to be actually changed, added towards, etc.?"
[What that check changed](#cross-links) is marked below.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]**
read in our code, Defs or records, or in another mod's XML, on 29 Dec 2026; **[S]** a named source, read as a search excerpt on 29 Dec
2026 with the paper itself not opened; **[R]** read in the game's or another mod's code by the checks (`gn-s1`) on 29 Dec 2026, with the
file and line in [what the checks found](#what-the-checks-found-29-dec-2026); **[unverified]** a claim with no source read. **The checks
settled every [unverified] about the game and other mods.** The five left (GN40, GN62, GN76, GN79) are about the real world, were never
among the checks, and stay marked until a source is read.

## Read this first

- **Nothing here is built, and nothing is built without the owner's word**, a slice at a time. The first slice, [the checks](#the-checks-gn-s1),
  only reads.
- **One idea under all of it** [A]: a person is three things of very different size.

  | | Size | On our links | What it costs to make again |
  | --- | --- | --- | --- |
  | **A genome** | About 775 MB raw [A: 3.1 billion letters at two bits each]; about 4 MB as differences from a reference [S: Christley and others] | Hours by an old modem; never a problem by microwave | Nearly nothing: a file is copied |
  | **A mind** | About 2 TB [O: card `sv-mind-size`, [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md)] | Days on microwave; never by HF | A stack and a store |
  | **A body** | Not data | Cannot be sent, only grown | Weeks, and what the growing takes |

  Our mods move data honestly and keep machines honestly. This mod adds **reading, keeping, sending and writing living things** the same way.
- **It is a mod of its own** [O], **D'thorga Genomes** [O: the name, by card], needing D'thorga Framework, D'thorga Signals and Society
  and **Biotech** [O]. [Why a new mod](#why-a-new-mod).
- **The grim side sits beside each part** [O], under the rules the owner set for the fine chemicals works' dealings
  ([part four](../machines-and-chemistry/chemistry-fine-chemicals.md), cards of 24 Dec 2026), not asked again: [the rules](#the-grim-rows-follow-rules-already-set).
- **Material is taken by scanners, not swabs** [O], with an aftereffect by how hard the machine reads. **Corpses and prisoners are a main
  source** [O].
- **Writing works as the Gene Data Center does** [O]: power, work time by a gene's complexity, a researcher at a keyboard, no reagents.
  D'thorga Chemistry is **a possible later tie**, not part of this design [O].
- **Gene Data Center is kept, not replaced** [O]: the player runs our data cable to it from their server racks. Its database is left as it
  is [O].
- **The game's own inheritance is left alone.** It is dice, and the owner's rule that a vanilla default stands covers it. What this mod
  works out (quality, kin, the inbreeding figure) is never rolled.
- **Every row states its cost**, as the radio's first rule asks (`src/PhobosRadio/AGENTS.md`): what it touches, how often, and what makes
  it run again. Nothing here ticks for every pawn.

### Why a new mod

The owner's rule of 7 Nov 2026 is "fewer, broader mods": a new feature joins an existing mod as a part, and "a new mod needs a different
audience or different hard dependencies, and says why in its design record" (`src/AGENTS.md`). Three reasons [A, on the owner's word]:

- **A hard dependency no mod of ours has**: Biotech. None of our mods' About files requires it today [C].
- **A different audience**: players who play with genes, of whom many will want nothing else of ours but what it stands on.
- **The owner asked for it as a mod of its own** (29 Dec 2026).

### The grim rows follow rules already set

Kept from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md), FC36 to FC42:

- **The decent route always exists, and always costs more** [A, in that record].
- **Cruelty wins on speed and loses on something the player cares about** [O, card `fc-cruelty`].
- **Each dark act is the player's own order, and has a setting of its own** [O, card `fc-dark-settings`: "One each"].
- **A deed is known only by who really saw it** (FC42): the one ordered to do it, a prisoner later released, a visitor in the room, the
  colony's own gazette. Honest data, never a roll.
- **What others do in return sits behind "Others deal as you do", which starts off** [O, card `fc-both-ways`].
- **Anyone may be ordered; a prisoner costs less** [O, card `fc-prisoner-exception`].

## What is there already

| What | The finding | Matters for |
| --- | --- | --- |
| **Gene Data Center** (Eclair155; in the owner's list since 25 Dec 2026) [C: its Def's own description] | Digitising a genepack destroys it and adds each new gene to a colony gene database. Any gene assembler joined by its gene data pipes can use every gene; data never becomes a genepack again. Work time is summed over the new genes, longer for complex and archite ones, done by a researcher at its keyboard. The database has no size limit, never deteriorates, belongs to the colony and not the building (unusable without power, safe if the building is destroyed). One a map; 2,000 W; research after Archogenetics, cost 6,000. **Its database is one for the whole game, shared by every map's data center; its licence is CC0 1.0; it has no public source** [R] | GN31 to GN34, GN37, GN38 |
| **Its activity** [C: `workshop-research.py report`, 29 Dec 2026] | Updated 25 Dec 2026, its author answering the same day, 11,668 subscribers. One comment of a clash with Altered Carbon 2 (rooms counted as laboratories). **The installed build mends it** [R]: it tells Altered Carbon its pipes are not laboratory buildings | GN31 |
| **The game's scanners** [R] | One building class runs both. A softscanner takes 3 hours and leaves **scanning sickness** for 4 days; a ripscanner takes 3 hours and destroys the brain. Colonists, slaves and prisoners may be put in; guests and babies may not. The gene extractor takes 12 hours, picks genes by dice and leaves "genes regrowing" for 12 to 20 days | GN1 to GN6 |
| **Gene Ripper** (in the owner's mod list) [C: its About file; its code not read] | A gene extractor that lets the player choose the gene and kills the person. Altered Carbon patches it. The nearest thing in the owner's game to the rip scan | GN4 |
| **Other mods that make genes** [S: a web search, 29 Dec 2026; none read] | Gene Fabrication (crafts genes with neutroamine, 65,481 subscribers, declares 1.7), Genepack Reprocessor, RIMSPR: Craftable Genepacks. None is in the owner's list | GN37 |
| **Altered Carbon 2** [C: its Defs] | Its own scanning sickness (`AC_ScanningSickness`) and its neural connector (`AC_NeuralConnector`), a machine a person enters. What else it does is in [our record of it](../other-mods/altered-carbon-tie-ins.md) | GN6, GN42 |
| **Our store** [C] | `IDataFile` in `src/PhobosFramework/Computing/DataStore.cs`: a key, a label, a size, a kind, kept or not. **The kinds are a closed list of three**: `DataFileKind { Picture, Mail, Copy }`. Disks have room (CK14), a home server holds the colony's files (CK15), and files are lost with their disks (RMD15). The computers kit stays in the Framework's core as a kit for others [O: card `fh-computers-kit`, 28 Dec 2026] | GN17, GN22 |
| **Our racks, cable and links** [C] | The server rack, the desktop and the data cable are Signals and Society's. Modems: 6.1 bit/s (weak-signal digital), 1,200 bit/s, 9,600 bit/s, 128 kbit/s, and microwave at 40 Mbit/s ([data links](../archive/radio-data-links.md)). A truck beats the old modem above 13 MB over 100 tiles (its F10). Fetching across the way out is not built (CK28's second half) | GN27, GN28 |
| **The Identity tab** [C] | A tab on every human with a row of cards, each a Def (`PhobosIdentityCardDef`). A stranger's cards stay closed until somebody looks through their things ([identity cards](../archive/identity-cards.md); the player guide's Identity chapter) | GN16 |
| **Who is this person** [C] | Slice `sv-s2` of [the Altered Carbon plans](../other-mods/altered-carbon-plans.md), with the owner's go and not built: one table of which body holds which person, and a guard that makes every new use say whether it follows the mind or stays with the body | GN23 |
| **The knowledge kit** [C] | Who knows what about whom, since when and how ([faction attacks](../world/faction-attacks.md), FA21 to FA24). Each way of learning is a Def; three exist in `Knowledge.xml` | GN25, GN26, GN36 |
| **The one systems model** [C] | A Machine tab for every machine, running days in place of dice, stepped work ([machine systems](../machines-and-chemistry/machine-systems.md): `ms-s2`, `ms-s10`, `ms-s11`, built). "Lots", what a machine made and from what, is a sketch (`ms-s13`) | GN1, GN40 |
| **Joint research** [C] | The field "genes and the mind" exists ([data links](../archive/radio-data-links.md), DL82) | GN37 |
| **The game's own records** [C: [the gazette](../mail-and-data/colony-gazette.md)] | Births, deaths and marriages are the game's records, gathered already for each issue (GZ1) | GN51 |

## The rows

**Columns.** *What it does for play* answers the four questions of the shared rules: what it lets, what it stops, how it changes play, and
who else notices. *Cost* is what it touches, how often, and what makes it run again. *Risk* is the agent's grade [A] and the default its
setting would take; nothing is a setting yet.

### A. Material (GN1 to GN15)

| # | Row | What it is | What it does for play | Cost | Risk |
| --- | --- | --- | --- | --- | --- |
| GN1 | **The scanner** | A machine a person enters or is carried to, as the game's own scanners are [O]. One building, under the one systems model: a Machine tab, running days, stepped work | **Lets** a living thing become a file. **Stops** nothing. **Changes** what a body, living or dead, is worth. **Noticed by** the person, the room, the power grid | One machine's steps while it runs; nothing while idle | None |
| GN2 | **Soft scan** | A living person, read gently. Gives an ordinary read: the simple genes. Then scanning sickness | **Lets** a volunteer be read with no lasting harm. **Stops** a full file at one sitting. **Changes** a file into something built over weeks. **Noticed by** the person, for days | Once an order | Low: days of sickness, seen coming. On |
| GN3 | **Deep scan** | A living person, read hard: everything in one pass, and a heavier, longer sickness [A: authored] | **Lets** speed be bought with a person's days. **Noticed by** the person, the doctor | Once an order | Moderate: a person laid up, by the player's order. On |
| GN4 | **Rip scan** *(grim)* | A living person, read to destruction: a perfect file at once, and tissue for a culture (GN10). **Death**, as the game's ripscanner gives it: the brain destroyed, and the colony's thoughts as for an execution [R] | **Lets** a file by morning. **Stops** nothing but the person's life. **Noticed by** whoever carried them in, the colony's beliefs, a prisoner later released | Once an order | **High** to the one read, by the player's own order. Its own setting; the agent's default is on, as that record's dealings |
| GN5 | **Dead scan** | A corpse carried to the machine. A file as good as the body is fresh (GN7) | **Lets** every raid leave something. **Stops** nothing. **Changes** what is done with the dead before they are buried or burned. **Noticed by** the colony, by its beliefs about the dead | Once an order | None |
| GN6 | **Sickness is the brake** | Nobody is read again until scanning sickness has cleared. The game's own condition, never one of ours; Altered Carbon's own counts the same. **Matched by data** [A, from R]: every scanner in the game names the condition it leaves in one field of its Def, so the brake counts any condition some scanner names there: the game's, Altered Carbon's (3 days, milder), and any other mod's | **Stops** one person being read flat out. **Changes** the decent route into several scans over weeks. **Noticed by** the order, greyed out with its reason | A look at the person's conditions when an order is given | None |
| GN7 | **Quality from the body** | A read's quality comes from the game's own data: fresh, rotting or dried out, and how cold it was kept. No dice. **The game holds both figures** [R]: how long the body has been dead, and how far it has rotted, which stands still below 0 °C and runs at full speed from 10 °C. A human body is fresh for 2.5 days of rot and dried out after 5. It keeps no record of past temperature beyond that | **Lets** a freezer be worth the power. **Stops** a year-old skeleton reading like a fresh body. **Noticed by** the file's own line | Read once a scan | None |
| GN8 | **A gene's complexity is its length** | The game gives each gene a complexity, a whole number that is 1 unless its Def says otherwise, and a count of archite capsules [R]. A long gene needs a better read. So a poor body yields its simple genes and loses its complex ones | **Lets** a partial file still be worth having. **Stops** a perfect gene from a ruin. **Noticed by** the card: each gene held, or missing with its reason | Worked out once a scan | None |
| GN9 | **The reference rule** | The 4 MB figure holds only where the reference genome is already held [S: Christley and others]. So **the first body of any xenotype gives the big file** (about 775 MB), and every later person of it is small | **Lets** the first of a new people be a prize. **Stops** a stranger's file being small for free. **Changes** which body is carried home first | A lookup when a file is made | None |
| GN10 | **A living culture** | Tissue from a person, kept growing: any number of later reads of that one person, with nobody in the machine [A]. Real parallel: cells taken from Henrietta Lacks in 1951 without asking still grow, and her family learned of it in 1975 [S: the Embryo Project] | **Lets** one person be read for ever. **Stops** nothing. **Noticed by** whoever tends it; the person, if they learn | One slow machine; a line when it is fed | Low |
| GN11 | **The held as stock** *(grim)* | Prisoners soft-scanned in turn as each one's sickness clears (decent, slow), or rip-scanned (by morning) | **Lets** a whole raid be on file. **Changes** what a prisoner is kept for. **Noticed by** the prisoners; a released one is a witness (FC42) | The orders' own | As GN2 and GN4 |
| GN12 | **The field after a raid** *(grim)* | The dead are a harvest, and the fresh ones go first | **Changes** the hour after a fight. **Noticed by** colonists who see their own dead carried to the machine | None new | None; the colony's beliefs decide what it costs |
| GN13 | **A reader in a doorway** [A: the agent's addition; O: kept, card `gn-doorway`] | A weak scanner at a gate or in a guest room reads everyone who passes, poorly. A trader who calls all year is read in full | **Lets** strangers be read unasked. **Stops** nothing. **Noticed by** only one who really sees the machine | One read when somebody passes; nothing else | Moderate: goodwill, if seen. On |
| GN14 | **A field reader on a vehicle** [A; O: kept, the same card] | A fitting that reads the dead where they fell, at lower quality. Only where a vehicle mod of ours is loaded | **Lets** a far battlefield be read. **Noticed by** nobody | Once an order | None |
| GN15 | **Two genomes in one body** [A; O: "Yes, and with Anomaly too", card `gn-two-genomes`] | A scan sometimes reads two, and says so, never why. A transplanted organ does it [A: authored from the real case of a mother whose test said her children were not hers, S: the Embryo Project]. **With Anomaly loaded, something hidden in a person may read as a second genome** [O]. **How that DLC hides it** [R]: a metalhorror is a condition the health tab does not show until the game marks it seen; only the game's own surgical inspection finds it, only once that creature's trace has been studied enough, and an infected surgeon lies. The game also lets a mod ask whether a person carries one. **Our scan is an alarm only** [O: "Our alarm only", card `gn-two-genomes-anomaly`, 29 Dec 2026]: the roll says two genomes were read, and never why. The creature stays hidden as the game has it, and the game's own inspection is still the way to be sure. A scan run by an infected person reports one genome, as the game's infected surgeon lies. We never tell the game it was found, and never wait for its trace to be studied. The tie is optional, because Anomaly is not required [A] | **Lets** an honest alarm exist that may be innocent. **Stops** a scan being a perfect accuser. **Noticed by** the doctor, the roll | Worked out once a scan | Low |

### B. Files and the roll (GN16 to GN26)

| # | Row | What it is | What it does for play | Cost | Risk |
| --- | --- | --- | --- | --- | --- |
| GN16 | **The genome is a card** | A card on the Identity tab, as a licence is. Front: whose it is and how well read. Back: each gene held or missing, the reference it rests on, when and how it was read. **A stranger's card is closed until they are scanned or somebody has looked through their things** | **Lets** a person's file be found where their other papers are. **Stops** a second window for one person. **Noticed by** anyone who opens the tab | Drawn only while the tab is open | None |
| GN17 | **The genome is a file** | An `IDataFile` in the home's store, with its honest size. **It needs a kind another mod can add**: the store's kinds are fixed in code today. The patient chart (RMD13) needs the same, and whichever is built first opens it for every mod | **Lets** a genome be kept, copied and sent as any file. **Stops** files with no size. **Noticed by** the store's pane | A file source registered once; a lookup | None |
| GN18 | **Four kinds of content** | A reference (big), a person (small), a gene pattern (to write from), a mark (GN40) | **Lets** the player see what a disk holds | None | None |
| GN19 | **The roll** | One window: every file held, whose, how good, who is kin to whom. A row opens that person's card. [How it meets the seven lines](#the-roll-and-the-seven-lines-of-a-screen) | **Lets** the colony's knowledge of blood be read in one place. **Noticed by** the player | Built when opened; kept until a file changes | None |
| GN20 | **Kin from files** | Two files compared show kinship, worked out and never rolled. The game's own relations say who is family; where blood disagrees, **both are shown** | **Lets** a secret be found. **Stops** nothing. **Changes** what is known about a stranger. **Noticed by** whoever reads the roll | Worked out for the files compared, when asked; kept | Low |
| GN21 | **The inbreeding figure** | For any two people, the figure their child would have, from the tree [A: Wright's coefficient, to be named with its source when planned]. Real yardstick: the Spanish Habsburgs rose from 0.025 to 0.254 in 16 generations, with poorer child survival [S: Alvarez and others; later reviews call the evidence indirect]. **Shown only**; what it does to health is GN59. **The game has a figure of its own** [R]: a child's chance of the game's "inbred" gene, from the closest relation between its parents (0.8 for a parent, child or sibling, down to 0.1 for a second cousin). **The roll shows both, each named** [O: "Both, each named", card `gn-inbred-gene`, 29 Dec 2026]: for any two people, our figure from the whole tree, and the game's chance that their child is born with the inbred gene | **Lets** a match be judged before a child. **Noticed by** the roll, the couple's cards | Worked out when a pair is looked at | None |
| GN22 | **Lost with the disks** | Files follow the computers kit's rule: a failed disk loses what it held (RMD15). **The body is the paper copy**: it can be scanned again, if it still exists. A copy may also ride in an object (GN41) or be sent to a far station (GN27) | **Lets** a copy be worth making. **Stops** the roll being magic. **Noticed by** the notice of what was lost | None new | Follows the kit's disk rule. Gene Data Center's own database is never lost [O: left as it is] |
| GN23 | **The body keeps the genome; the mind keeps the name** | After a new sleeve, the file stays with the body it was read from, and who someone is to a house by name and by mind goes with them. Listed as the body's under the guard of `sv-s2` (SV92). **Whatever keys the file (a person's number, load ID or `ThingID` text) is listed there as the body's, with its reason; none is used unlisted** (added 29 Dec 2026, after joint research was found naming people by `ThingID` text: [the plans](../other-mods/altered-carbon-plans.md), SV92) | **Lets** the roll stay true through a resleeve. **Stops** a person's file following them into a body it does not describe | A lookup through `PersonOf` | None |
| GN24 | **Kin secrets** *(grim)* | What a comparison shows can be told, sold or held over someone | **Lets** a hold on a person or a house. **Noticed by** only who read the roll, and whoever they tell | None | Moderate: a person's mood or a house's goodwill, by the player's own act. Its own setting, on |
| GN25 | **The register of the enemy's blood** *(grim)* | Every raid's dead and held go on the roll. Comparing them shows which of the dead was the chief's child. Then: the body sent home, a ransom asked, or silence. **Through the knowledge kit**: "read from a body" as a way of learning | **Lets** a death be known for what it was. **Changes** what is done with an enemy's dead. **Noticed by** that faction, by what the colony then does | A way of learning's own cost: a line when learned | Low |
| GN26 | **Found through kin** *(grim)* | One person's file exposes their family. Real parallel: in 2018 a killer was found through distant relatives who had given samples to a family-history site, none of whom had agreed to that [S: NPR]. In play: a "health census" of a client town | **Lets** a town's people be known through a few. **Noticed by** the town, if it learns what the census was for | As GN25 | Moderate: trust, if found out. Its own setting, on |

### C. Keep and send (GN27 to GN36)

| # | Row | What it is | What it does for play | Cost | Risk |
| --- | --- | --- | --- | --- | --- |
| GN27 | **A file on our links** | A data-link transfer, a kind the channel ledger already has; never a new use of the radio. **A 4 MB genome**: 61 days by weak-signal digital (and by moonbounce), 7 hours at 1,200 bit/s, 56 minutes at 9,600, 4 minutes at 128 kbit/s. **A 775 MB reference**: 60 days at 1,200 bit/s, 7.5 days at 9,600, 13.5 hours at 128 kbit/s, under 3 minutes by microwave [A: arithmetic on the modems' figures] | **Lets** a genome reach a camp, the submarine, the gravship or a town. **Stops** an instant copy between places. **Noticed by** both stations' panes | As a transfer costs today | None |
| GN28 | **The reference must be at both ends** | A small file is useless where the reference is not held (GN9). The first one goes by a fast link or by truck, which beats the old modem above 13 MB | **Changes** what is carried on the first trip to a far place | A lookup | None |
| GN29 | **Sealed or heard** | A file sent sealed by code book is safe. Sent unsealed it is quicker to set up, and **anyone listening has it** ([electronic warfare](../signals-and-defence/electronic-warfare.md)) | **Lets** a careless sender be robbed. **Noticed by** the listener, and the sender only if told | As a listener's own | Moderate: a secret lost. On |
| GN30 | **A gene sold as a file cannot be unsold** | The buyer can copy it, so its price falls as copies spread [A: a sketch; "a good that is a file" is new to [trade stock](../world/trade-stock.md) and [the living economy](../world/living-economy.md)] | **Lets** a gene be sold once dearly, or kept secret | Not designed | Not graded |
| GN31 | **A cable to Gene Data Center** [O] | The player runs our data cable from a server rack to their data center. **A scanned person's genes can then enter their database with no extractor and no genepack.** Optional, in its own tie-in folder, found by name; where their mod is absent GN38 does the job. **Their code has a way in that needs no patch** [R]: one open method takes a genepack, adds each gene they lack and uses the pack up. So the tie makes a genepack in code that the player never sees. That method checks neither power nor the pipes, so **our tie checks both itself** [A]. Their database is one for the whole game, so a gene entered at one map is held at all | **Lets** a scan feed the assembler. **Stops** nothing of theirs. **Noticed by** their database page, our store's pane | A port on the network graph, rebuilt on change | Low |
| GN32 | **Their database and the world** | A gene of theirs as a file on our links: sent, sold, heard if unsealed; and a gene bought or taken as a file, entered | **Lets** genes travel, which theirs cannot. **Noticed by** both ends | As GN27 | As GN29 |
| GN33 | **The rack's mind helps the keyboard work** [A] | A persona core in the rack's mind slot speeds work a mind helps. **Their keyboard work reads two things only** [R]: the worker's research speed and the room's assembly speed (three quarters outdoors). Nothing there is a place for a machine to help. So **the rack's mind speeds our own writing only** [O: "Our own writing only", card `gn-rack-mind`, 29 Dec 2026]: the work this mod adds, writing a gene from a file (GN37). Their digitising is left alone, as their database is (GN34) | **Lets** a core be worth fitting here | None new | None |
| GN34 | **Their database is left as it is** [O] | No size, never lost. The cable only adds. Another author's balance is theirs | **Stops** our rules being bolted onto their mod | None | None |
| GN35 | **A face from a heard file** *(grim)* | A genome sent unsealed and overheard gives a body with that face (GN48), with no scan | **Lets** a listener become a forger. **Noticed by** nobody until the face is seen | None new | Under GN29 |
| GN36 | **A roll worth a raid** *(grim)* | A rival's roll or database is a prize; ours is one to them, **only if they have really seen it** (FA16, FA24), and only under "Others deal as you do" | **Lets** hiding the racks be a defence. **Noticed by** raiders who stood on the map | At a plan's making, as [faction attacks](../world/faction-attacks.md) | **High**: the colony's files. Under "Others deal as you do", off |

### D. Write (GN37 to GN50)

| # | Row | What it is | What it does for play | Cost | Risk |
| --- | --- | --- | --- | --- | --- |
| GN37 | **Writing as the data center does** [O] | A gene held as a file is made usable by **power, work time by its complexity, and a researcher at a keyboard**. No reagents. **Late and dear** [O]: late research, in the joint field "genes and the mind", and long work. **Their figure** [R]: the hours the game's own table of creation hours gives for the gene's complexity (3 hours at none, 5 at 4, 8 at 8, 23 at 20), plus 3 hours for each archite capsule, three times over for an archite gene, and then five times the whole. Ours starts from the same sum [A] | **Lets** a gene read from a body be used. **Stops** genes being free for the reading. **Changes** what a dead raider's file is worth. **Noticed by** the bench, the research tree | A work order | Low |
| GN38 | **One database, never two** | Where Gene Data Center is loaded, written genes go into theirs (GN31). Where it is not, our own small writer feeds the game's gene assembler the same way | **Stops** two places to look for a gene | A lookup at load | None |
| GN39 | **Archite genes still need capsules** | As the base game has it | **Stops** the rarest genes being cheap | None | None |
| GN40 | **A mark** | A short text written into a child or a sleeve, such as the House's motto, "Audeamus". The same mark is how made work is traced; stripping one takes skill [A]. Real basis: the 2010 synthetic cell carried its makers' names in its DNA [unverified] | **Lets** the House sign its work, and a forgery be caught. **Noticed by** anyone who reads the body | A line in the file | None |
| GN41 | **An object that carries data** | A file written into a thing's own material: a House signet holding the roll, a keepsake holding a letter. Real basis: DNA sealed in glass beads inside a printed object held its own blueprint, read from a clipping and copied through five generations [S: Koch and others]. Real writing is slow: five bytes took 21 hours end to end in 2019 [S: University of Washington]. **Game speeds are authored and said so** [A], as the owner's "future compression" answer did for a mind | **Lets** a copy survive the store. **Stops** nothing. **Noticed by** nobody who does not read the object | A work order; a line on the item | Low |
| GN42 | **A sleeve from one's own file** (with Altered Carbon) | A body grown from a person's own genome: their own face back after a death. **Once built it is one of the bodies the doctors choose from** by standing order, after a person's own body and before a ready sleeve ([SV171](the-dead-brought-back.md#a-body-best-first-stage-2)). **A file has no age**, so the sleeve is as young as chosen. **Their gestator already copies a body that is on the map, living or dead** [R]; ours adds the copy with no body present, through the same open way in. **A body of one's own genome does not ease sleeve shock** [R]: their shock is a roll that reads nothing of the body. It does spare three of their mood thoughts, for the wrong gender, race and xenotype. We add no easing of our own [A: their balance is theirs, as GN34] | **Lets** a person return looking like themselves. **Noticed by** everyone who knew the face | A work order of theirs, with our file as its pattern | Low |
| GN43 | **Editing an embryo** | A change that breeds on. The game's implanted genes are not inherited [R]: a child's genes are rolled from its parents' born genes only, and archite genes are left out of that roll. This is inherited. **The game rolls an embryo's genes once, when it is made, and the embryo carries them to the birth** [R], so an edit changes that carried list and the birth then makes them the child's born genes. **The game's own dice are untouched**: only what the parents carry changes | **Lets** the House's line be written a generation at a time. **Noticed by** the child's card, the tree | A work order | Moderate: a child's whole life, by the player's order. On |
| GN44 | **A child of two files** [O: yes, at the far end] | An embryo composed from two stored genomes, with neither parent present. A child of a founder ten years dead. **A parent the save no longer holds is kept by the game as a name and a gender only** [R], with no genes: the file is then the only genome there is, and how the child is tied to such a parent is settled when `gn-s9` is planned | **Lets** a line continue past a death. **Noticed by** the family, the tree, the gazette | A work order | Moderate. On |
| GN45 | **A gift with a slow flaw** *(grim)* | A gene written wrong on purpose and given away. Twin of the spoiled batch (FC41) | **Lets** a rival be weakened. **Noticed by** anyone who really reads it; the mark (GN40) names us unless stripped | None new | Under that record's dealings |
| GN46 | **An inherited leash** *(grim)* | A need written into a client's children that only the colony can meet. The leash (FC40), passed down | **Lets** a hold no treaty gives, for generations. **Noticed by** the client, when the supply falters or the file is read | None new | **High**: a people. Its own setting, off |
| GN47 | **Castes** *(grim)* | People bred for one job | **Lets** a workforce be designed. **Noticed by** the colony's beliefs, and those bred | None new | Its own setting, on |
| GN48 | **The borrowed face** *(grim)* | A body grown from a rival's file, worn into their town; or a captive copied before going home, so two exist. The voice and the Morse fist give it away ([SV59, SV68](../other-mods/altered-carbon-tie-ins.md)) | **Lets** an agent pass, for a while. **Noticed by** their radio operators | None new | Waits on the owner's word for spies (card `sv-spies`: sketches only) |
| GN49 | **Orders in a button** *(grim)* | A code book or an agent's orders written into an object (GN41). No search finds it unless they read the object | **Lets** a secret cross a border. **Noticed by** only a reader of objects | None new | As GN48 |
| GN50 | **The stolen heir** *(grim)* | An heir to a rival house made from scans stolen from its ruler (GN44). **The blood is true, so no test exposes it** | **Lets** a claim be made that cannot be disproved by blood. **Noticed by** that house, by its custom (GN53) | None new | With GN68; its own setting, on |

### E. The House's line (GN51 to GN63)

| # | Row | What it is | What it does for play | Cost | Risk |
| --- | --- | --- | --- | --- | --- |
| GN51 | **The tree** | The colony's families, from the game's own relations and from files. Where they differ, both are shown (GN20) | **Lets** a line be seen whole. **Noticed by** the roll | Built when opened; kept | None |
| GN52 | **Four kinds of heir** | **By blood** (the genome), **by mind** (the same person in a new body), **by name** (adopted: Rome's adopted emperors, and Japan's adult adoption, where one working paper finds adopted heirs replace the weakest blood heirs [S: NBER working paper 16874]), and **by gift** (the game lets a person pass their xenotype and all their implanted genes to another, replacing the other's own [R]: who made whom is a second tree. **The game keeps no record of who gave to whom** [R], so that tree holds only gifts made while this mod is in the game, noted as each happens) | **Lets** the House choose what it is. **Changes** who a death hands things to | A line on a card | None |
| GN53 | **Three proofs, weighed by custom** [O] | A claim to be an heir rests on blood, mind and recognition, counted apart. Each house honours them differently; a claim is as strong as the proofs it holds, by that house's custom | **Lets** a claim be judged, and argued. **Stops** one test settling everything | Worked out when a claim is looked at | None |
| GN54 | **Naming an heir** | The House names its heir, of any kind, on the roll | **Lets** the name pick, which blood never can. **Noticed by** the gazette, the family | A line | None |
| GN55 | **A ruler who never dies** | With stacks, a ruler outlives every heir, and nothing is ever handed on | **Changes** what a long reign means. **Noticed by** the heirs' mood [A: a sketch] | Not designed | Not graded |
| GN56 | **Blood and mind come apart** | A child conceived in a sleeve has the sleeve's genes and the mind's family | **Lets** the roll tell the truth where the family tree and the blood differ | None new | None |
| GN57 | **A clone is a new person** | A body grown from a dead person's file, with no mind of theirs, is a stranger with a familiar face. **Never a return** [A: the genome is the least "you" of the three, as identical twins show] | **Stops** a clone being treated as the dead come back. **Noticed by** the family, both ways | None new | None |
| GN58 | **Titles** | Whether the House's heir and a Royalty title's heir are one. **The game's heirs** [R]: each title holder has one heir for each faction. The game picks the oldest living relative, by that faction's own order of relations and from the holder's faction first; failing that, whoever in the faction the holder likes most. The player changes it only through the Empire's quest. A mod can read and set it. **They are apart, shown side by side** [O: "Apart, shown side by side", card `gn-heir-title`, 29 Dec 2026]: the roll shows the House's heir and the title's heir; where they differ it says so, and that difference is the player's to mend through the Empire's quest. We read the title's heir and never set it | **Lets** two heirs that disagree be seen, and be a story. **Stops** the Empire's quest being skipped. **Noticed by** the roll [A] | Read when the roll is opened [A] | None: it only reads [A] |
| GN59 | **What inbreeding does** [O: "Shown only", card `gn-inbreeding`] | Nothing of ours: the figure is shown (GN21) and we change no child's health. Authored effects behind a setting were offered and not chosen. It has no slice. **The game does something by itself** [R]: by the chance in GN21 a child is born with its "inbred" gene (a slow learner, half fertility, slower immunity). That is the game's own, and stands | **Lets** a match be judged. **Stops** nothing | None | None |
| GN60 | **Succession by real death** *(grim)* | Where a ruler never dies, an heir inherits only by destroying the stack | **Lets** the darkest succession. **Noticed by** whoever really saw it | None new | Its own setting; with GN55 |
| GN61 | **Heirs held** *(grim)* | A ruler keeps every heir's backup "for their safety" ([SV71](../other-mods/altered-carbon-tie-ins.md)) | **Lets** a ruler be safe from heirs | None new | With that row |
| GN62 | **Struck from the roll** *(grim)* | A disgraced member's file and mark deleted, as Rome struck names from its records [unverified] | **Lets** a person be unmade on paper. **Noticed by** the family, the gazette if it prints it | A line | Low |
| GN63 | **A clone of the dead, ordered** | A parent asks for a clone of a lost child, or a spouse. The game holds the grief; the clone is still a new person (GN57) | **Lets** a hard choice. **Noticed by** the family, with mixed feelings | None new | Low |

### F. Other houses, a later part (GN64 to GN75)

**The owner: "Yes, as a later part"** [O]. The colony's own line comes first. These reach **courts and civil wars, which
[client states](../world/client-states-wars-diplomacy.md) left "for later" on 12 Dec 2026 (DY6)**; the owner opened them **as sketches only**
on 29 Dec 2026 [O: card `gn-courts`], so each is planned only on a later word.

| # | Row | What it is | What it does for play | Cost | Risk |
| --- | --- | --- | --- | --- | --- |
| GN64 | **A ledger with no pawns** | For each faction's ruling house: its ruler, heirs and kin, as lines in a ledger. No extra people are made. **The ruler is already a person in the game** [R], kept for ever, with genes and relations of their own; the heirs and kin are what the ledger adds | **Lets** other houses have families. **Noticed by** the diplomacy page | A few lines a faction; changed by events, never by a scan | None |
| GN65 | **A past from the world's seed** | Old marriages, feuds and carried flaws, composed once from the seed. **An exception to "honest data, not dice", named here**: the game holds no data for a house's past, as it holds none for the odd signal's message ([huge telescopes](../archive/radio-huge-telescopes.md), HT14). Everything after the first day follows from what happens | **Lets** a world begin with history | Once a world | None |
| GN66 | **Marriage as a treaty** | A proposed kind of treaty beside those of DP1. A child of two houses is a claim on both | **Lets** peace be made by family. **Noticed by** both houses, their friends, the gazette | As a treaty | Low |
| GN67 | **"Neither reads the other's people"** | A proposed treaty clause. A scan of a guest is an insult; a reading found out is a proposed entry in the trust ledger (DS7) | **Lets** restraint be promised, and broken. **Noticed by** only who saw | As a treaty | Moderate: trust. On |
| GN68 | **Who follows** | When a ruler dies, the house's custom picks among its heirs (GN53). Two strong claims are a civil war. **Today the game makes a new stranger the ruler** [R], with a letter; no heir or kin is looked at. How ours takes that place is asked when this part is planned | **Lets** a death far away change the map. **Noticed by** every neighbour | At a ruler's death | A sketch only [O: card `gn-courts`] |
| GN69 | **Pretenders** | A stranger claims to be a house's lost heir. The colony can check, and decides what to say. Real cases: a butcher from Wagga Wagga claimed an English baronetcy in 1866 and was jailed for perjury in 1874 [S: Australian Dictionary of Biography]; a woman's claim to be Anastasia was undone by DNA matched through a living relative [S: Discover]. **With sleeves, blood alone proves nothing** | **Lets** the colony be a judge, or a liar. **Noticed by** the house and the claimant | When one arrives | Moderate: a client's peace. On |
| GN70 | **A flaw carried by marriage** | A carried flaw passes from house to house with its marriages. Real parallel: haemophilia B from Queen Victoria through royal marriages to the Russian heir [S: Rogaev and others] | **Lets** a marriage have a cost seen only by reading | A line when a child is made in the ledger | Low |
| GN71 | **Cadet houses** | A branch of the House founded where a colonist of its blood or name governs a client (CS5) or settles in its town ([settling people](../world/settling-people-with-clients.md), NC8). In time it may be a rival | **Lets** the House spread. **Noticed by** the client's page, the tree | A line | None |
| GN72 | **A claimant made to order** *(grim)* | GN50, sent to press a claim | As GN50 | None new | As GN50 |
| GN73 | **A flaw married in on purpose** *(grim)* | GN70, chosen | **Lets** a slow, deniable harm. **Noticed by** only a reader | None new | Its own setting, on |
| GN74 | **Kingmaker by a lie** *(grim)* | Telling a house its true heir is false, or its false heir true | **Lets** the colony pick a neighbour's ruler. **Noticed by** whoever can check | None new | Its own setting, on |
| GN75 | **A census of a client's blood** *(grim)* | GN26, at the scale of a state | As GN26 | As GN26 | As GN26 |

### G. Sketches for later (GN76 to GN80)

Recorded so they are not lost. None has a slice but GN76.

| # | Row | What it is |
| --- | --- | --- |
| GN76 | **The Chemistry tie** [O: "a possible future idea"] | With D'thorga Chemistry, writing takes real reagents. Real chemistry: each letter added succeeds about 99% of the time, so yield is that figure to the power of the length; at 99.5% a step, 120 letters gives half a batch, and about 200 is the practical top [S: Sigma-Aldrich; a Stanford chart]. Wet solvent harms a step [S, no figure found]. Longer genes are stitched from short pieces [unverified] |
| GN77 | **The ark** | A cold vault for seeds, animals and people; tiles surveyed from water and soil; what pollution takes is gone unless banked. Not picked by the owner on 29 Dec 2026 |
| GN78 | **The body's ledger** | A body's genome wears with dose and chemicals; medicines act by the patient's genes. Not picked; it would have to use [medical radiation](../systems/medical-radiation.md)'s figures, never a second model |
| GN79 | **Messages to and from the stars** | A genome sent as the 1974 Arecibo message sent the nucleotides' formulas [unverified]; and the telescopes' odd signal (HT14) ending in instructions to build a living thing, as in the BBC's "A for Andromeda" of 1961 [unverified] |
| GN80 | **A mind kept in DNA** | 215 petabytes a gram has been shown, on a 2 MB file [S: Erlich and Zielinski], so a 2 TB mind is about 9 micrograms [A: arithmetic]. Slow to write and read; lasts without power |

## The roll and the seven lines of a screen

How the roll window (GN19) and the genome card (GN16) would meet the shared rule for every screen [A]:

| Line | How |
| --- | --- |
| 1. Each part has a name | The list, the tree, the comparison, the card |
| 2. No meaning rests on colour alone | A read's quality is a word ("whole", "partial", "fragments") beside its bar; kin is a word beside its line |
| 3. A figure is never cut, and says its unit | Sizes in MB, the inbreeding figure with its two names, dates in the game's own form |
| 4. A step shows its answer | Comparing two files says the kinship in one sentence |
| 5. One thing has one name | "Genome" for the file and the card; "the roll" for the window; the same in every letter |
| 6. The keys that work are shown | As the kit's lists do |
| 7. An empty screen says the next thing to do | "No genomes held. Scan somebody at a scanner." |

## Risk and settings

Each grade is a proposal [A] until the owner confirms it. **Nothing here is a setting yet.**

| Rows | What can be lost, how much at once, and whether it is seen coming | Grade | Setting |
| --- | --- | --- | --- |
| GN2, GN3 | Days of a person's work, by the player's own order, said before it starts | Low to moderate | On |
| GN4 | A person, by the player's own order | High to the one read | Its own; the agent's default is on, as the fine chemicals' dealings |
| GN22 | Files, with a failed disk | As the computers kit's disk rule | That rule's |
| GN29 | A secret, to a listener, when the player chose to send unsealed | Moderate | On |
| GN36 | The colony's files, taken in a raid | High | Under "Others deal as you do", off |
| GN43, GN44 | Nothing is lost; a person is made | Moderate, for its weight | On |
| GN46 | A people's freedom, for generations | High | Its own, off |
| GN24, GN26, GN45, GN47, GN50, GN60, GN73, GN74 | Each by the player's own order, with its whole consequence | As that record's dealings | One each |
| GN67, GN69 | Trust, or a client's peace | Moderate | On |

## Cost to run

- **Nothing ticks for every pawn or every map.** A scan is an order; a file changes when it is made, copied or lost.
- **Kin and the inbreeding figure are worked out when the roll or a card is opened**, for what is shown, and kept until a file changes.
- **The machines cost what any machine under the one systems model costs**, and nothing while idle.
- **Transfers are data-link transfers as built**; no link sum of our own.
- **Other houses' ledger changes by events** (a death, a marriage, a claim), never by a scan of the world.
- **Measured, never assumed**: each slice records its figures with `python scripts/perf.py` before it is called done, as the radio's rules ask.

## The checks (`gn-s1`)

| # | Row | What is read, and why |
| --- | --- | --- |
| GN81 | **The checks** | **Gene Data Center**: its code, its licence, where a fault is reported, and whether its database spans maps (GN31 to GN34). **The base game**: the scanners and scanning sickness (GN1 to GN6); a gene's complexity (GN8); a corpse's rot and temperature (GN7); relations, embryos and passing on implanted genes (GN43, GN44, GN52); faction leaders and Royalty's heirs (GN58, GN64). **Altered Carbon**: how a sleeve is grown, and whether a body of one's own genome eases sleeve shock (GN42); their next version, read again. **D'thorga Medical**: whether its care reaches scanning sickness. **Anomaly**: what can hide in a person, and how the game keeps it hidden (GN15). **The Workshop**: that no mod is already called "Genomes" (a first web search on 29 Dec 2026 found none) |

### What the checks found (29 Dec 2026)

Done on the owner's go of 29 Dec 2026 for `gn-s1`. **Reading only**: nothing in the game is built and no mod folder is made.

- **Every check has an answer but two**, and each of those says why: [the Workshop name](#6-the-workshop) (Steam's own search would not
  answer) and Altered Carbon's next version (there is none yet).
- **Three findings change what a row said**: the game already rolls an "inbred" gene (GN21, GN59); Altered Carbon already copies a body
  that is on the map (GN42); a faction's ruler is already a person in the game (GN64).
- **What was read**: the game is build 1.7.5041, and the other mods are the builds installed on the owner's PC. Gene Data Center has no
  public source, so its one assembly was decompiled; the game's types and Altered Carbon's were read the same way. All of it stays in the
  ignored `.local/decompiled/`, and is told here in our own words. A file and line below is a place in those folders
  (`RimWorld-1.7`, `GeneDataCenter-1.7-2026-12-27`, `AlteredCarbon-1.7`).
- **"Not found" means looked for and absent**; "not read" means nobody looked.

#### 1. Gene Data Center

| Asked | Found | Read in | Not found, or not read |
| --- | --- | --- | --- |
| **Does its database span maps** | **Yes: one database for the whole game.** It belongs to the game, not to a map or a building. Every data center, on any map, shows the same one. Each gene is kept as a genepack of one gene, so the game's own assembler reads it as it reads a gene bank. One data center a map, counted for the player's faction | `GameComponent_GeneData.cs:8`, `:259`; `CompGeneDataCenter.cs:28`; `PlaceWorker_OnePerMap.cs:8`; its Workshop page says the same | Nothing sends a gene between colonies or games: it is one save's database |
| **A way in for our cable** (GN31) | **One open method takes a genepack, adds each gene they lack, and uses the pack up.** Two more say whether a gene is held and how many of a set are new. No patch is needed | `GameComponent_GeneData.cs:142` (`Store`), `:76`, `:111` | No event, hook or Def field for another mod. The method checks neither power nor pipes: their keyboard job does. No way out: data never becomes a genepack but by a dev-mode button (`CompGeneDataCenter.cs:201`) |
| **How its work is counted** (GN37) | Hours from the game's own creation-hours table by the gene's complexity, plus 3 for each archite capsule, times 3 for an archite gene; then times 5. Only genes not yet held count | `CompGeneDigitizer.cs:86`, `:96`; `RimWorld.GeneTuning.cs:7` | It takes no archite capsules and no reagents |
| **What its work reads** (GN33) | The worker's research speed, times the room's assembly speed, times three quarters outdoors or unroofed. It trains Intellectual | `JobDriver_DigitizeGenepack.cs:44`; `CompGeneDigitizer.cs:110` | Nothing a machine of ours could feed: no stat of the building, no linked facility |
| **Power** | Without power the keyboard work stops, and the assembler is handed a powered data center on its pipes before an unpowered one | `CompGeneDigitizer.cs:69`; `GeneNet.cs:84` | Whether the game's assembler then refuses an unpowered one's genes is the game's own rule, not read |
| **Altered Carbon** | The installed build tells Altered Carbon that its pipes are not laboratory buildings, and warns in the log if that changes | `AlteredCarbonCompat.cs:9` | - |
| **Its one setting** | "Allow genepacks with several genes" to be digitised: on, or off where ReSplice: Core is loaded | `GeneDataCenterSettings.cs:14` | - |
| **Licence** | **CC0 1.0 Universal**: a `LICENSE` file in the mod's own folder. Its author gives up their rights in it, so its code may be read, used and built on | The file itself, read in full | Its Workshop page states no licence |
| **Public source** | **None.** Its author's GitHub account, `clair155`, holds four other mods and the page's pictures, and no repository for this one | `gh` on that account; `source-repos.py`; the Workshop page's own links | Discord, GitLab and other places were not searched |
| **Where a fault is reported** | **Its Workshop comments.** Its author answered every report there within a day in December 2026 | `workshop-research.py report` | No tracker, and no other address on its page |

#### 2. The game

| Asked | Found | Read in | Not found, or not read |
| --- | --- | --- | --- |
| **The subcore scanners** (GN1 to GN5) | One class runs both. It takes a colonist, a slave or a prisoner, never a guest or a baby, and only with power and its ingredients loaded. A scan is 7,500 ticks, 3 hours, for both. At the end it gives the condition its Def names; where its Def says "destroy brain" it kills by one cut to the brain and gives the colony's thoughts for an execution by ripscanner | `RimWorld.Building_SubcoreScanner.cs:164` to `:225`, `:253`, `:283`; `RimWorld.BuildingProperties.cs:370`; Biotech's `Buildings_Production.xml` | What a power cut does part way through was not read |
| **Scanning sickness** (GN2, GN6) | Four days: it starts at 4 and falls 1 a day, 2 for a mechanitor. Consciousness, moving and manipulation at three quarters, vomiting about every day and a half, and a mood of -8. **The scanner refuses anyone who has it**, and names the game's own condition in code | `Building_SubcoreScanner.cs:215`; the Def as patched (`query-defs.py patched ScanningSickness --type HediffDef`) | It cannot be tended, and nothing in the owner's 415 mods removes it: the patched Defs name it only as two scanners' condition, its mood thought and an icon |
| **The gene extractor** (GN31) | 30,000 ticks, 12 hours. It picks genes by dice, never an archite one, and leaves "genes regrowing" for 12 to 20 days; a second use inside that time kills | `RimWorld.Building_GeneExtractor.cs:29`, `:225` to `:262`, `:311`; `RimWorld.GeneTuning.cs:36` | - |
| **A gene's complexity** (GN8) | A whole number on each gene's Def, 1 unless it says otherwise, beside its metabolism and its archite capsules | `Verse.GeneDef.cs:169` to `:173` | The game has no "length" of a gene: that is ours [A] |
| **A corpse's rot and temperature** (GN7) | A corpse holds when it died. Its rot is a count that grows by the air's rot rate: nothing below 0 °C, full from 10 °C, a straight line between. A human body is fresh until 2.5 days of rot, rotting until 5, then dried out | `Verse.Corpse.cs:14`, `:55`; `RimWorld.CompRottable.cs:18`, `:35`, `:101`; `Verse.GenTemperature.cs:459`; `RimWorld.ThingDefGenerator_Corpses.cs:179` | No history of temperature is kept: only the rot it added up to. A body frozen from the first hour reads as fresh for ever |
| **Relations** (GN20, GN51) | Stored relations (parent, spouse and the like) and worked-out ones (sibling, cousin). Each kind says whether it is by blood. **The game tells the parent by blood from the parent who gave birth.** A relation to a person the save has dropped is kept as a name and a gender | `RimWorld.Pawn_RelationsTracker.cs:63`, `:65`, `:102`, `:475`; `RimWorld.ParentRelationUtility.cs:35`, `:124`; `RimWorld.RelationshipRecord.cs:16`; `RimWorld.PawnRelationDef.cs:28` | A dropped person's genes are gone |
| **Inheritance, and implanted genes passing on** (GN43) | A child's genes are rolled from the parents' born genes only: half a chance for a gene one parent has, certain for one both have, tried up to 50 times until its metabolism fits. Implanted genes and archite genes take no part. The parents' relation then gives a chance of the "inbred" gene | `RimWorld.PregnancyUtility.cs:482` to `:576`, `:584`; Biotech's relation Defs (`inbredChanceOnChild`) and its `Inbred` gene | - |
| **Embryos** (GN43, GN44) | An embryo is a thing that carries its gene list, rolled once when it is made, and names its two parents. The pregnancy carries the list on, and the birth makes it the child's born genes | `RimWorld.HumanEmbryo.cs:21`, `:264`; `Verse.Hediff_Pregnant.cs:210`; `PregnancyUtility.cs:246` | Whether an embryo may name a parent the save has dropped was not read |
| **Implanted genes given to another** (GN52) | One method copies the giver's xenotype and every implanted gene onto another person, clearing theirs; the receiver falls into a coma and the giver takes the shock of losing them | `RimWorld.GeneUtility.cs:165`, `:190` | **No record of who gave to whom.** Only a quest signal is sent, and only for a person a quest watches |
| **Faction leaders** (GN64, GN68) | A leader is a real person, kept for ever. When one dies the game makes a new person of a leader kind, sends a letter and a quest signal | `RimWorld.Faction.cs:26`, `:902`, `:1143`, `:1195` | No heir, family or succession of any kind |
| **Royalty's heirs** (GN58) | Each holder has one heir for each faction, kept on the holder. The picking rule is a class a title or a faction may replace. At death a title that can be inherited passes to the heir. The player's only way to change it is a quest | `RimWorld.Pawn_RoyaltyTracker.cs:22`, `:591`, `:600`, `:958`; `RimWorld.RoyalTitleInheritanceWorker.cs:11`; `RimWorld.QuestPart_ChangeHeir.cs:52`; `RimWorld.RoyalTitleDef.cs:23`, `:42` | - |

#### 3. Altered Carbon 2

Read in the installed Workshop build, last updated 29 Oct 2026.

| Asked | Found | Read in | Not found, or not read |
| --- | --- | --- | --- |
| **How a sleeve is grown** (GN42) | Three ways, all at the gestator. **A new sleeve**, designed in a window: looks, age, a quality gene, and a xenogerm it uses up. **A copy of a body**: the player points at a living adult or a corpse; looks and genes are copied, the age is chosen, and implanted genes need a matching xenogerm. **A corpse made good**: any corpse with a head that is not dried out, its stack out; time and cost grow with what is missing, and double if it is rotting | `Building_SleeveGestator.cs:452`, `:504`, `:548`, `:574`, `:621`; `Window_SleeveCustomization.cs:170` to `:196`, `:424`, `:765` | No way to grow from anything but a person, a corpse or the window. The method that starts a growth is open, so a tie needs no patch |
| **Does a body of one's own genome ease sleeve shock** (GN42) | **No.** Sleeve shock is given to everyone but a born "sleever", at a strength rolled from 0.2 to 1, and nothing about the body is read. A body of the stack's own gender, race and xenotype does spare three mood thoughts | `Recipe_InstallNeuralStack.cs:317` to `:329`, `:360` to `:381`; `AC_Utils.cs:1279` | - |
| **Their next version, read again** | **No answer yet**: no Workshop build is newer than 29 Oct 2026. Their public source has moved on since, and is not what the game loads. `gn-s6` still waits on it | `workshop-research.py details` | - |

#### 4. D'thorga Medical

| Asked | Found | Read in | Not found, or not read |
| --- | --- | --- | --- |
| **Does its care reach scanning sickness** | **No.** Its fourteen care needs answer breathing, pain, a disease racing immunity, toxins, vacuum, radiation, a condition some item cures, prevention, vaccines, and five long-term ones (a part's reservoir, a mind near a break, an addiction, old wounds, a missing part). Scanning sickness gives no pain, has no immunity, does not touch breathing, cannot be tended, and no item cures it. Bed rest does nothing to it either: it clears by the day | `mods/PhobosMedical/Common/Defs/Phobos/Dosing/CareNeeds.xml`; `src/PhobosMedical/Dosing/Needs/CareNeedWorker.cs`; the Def | Nothing names it in our mods, `src/` or `config/`. **Care softens it and never shortens it** [O: "Soften it, never shorten it", card `gn-sickness-care`, 29 Dec 2026]: bed rest and fluids ease what it does to the person, and its length is untouched, so the brake (GN6) holds. It is planned with sleeve shock's care (SV27, sketch slice `sv-s10` of [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md)) as one piece of work, not in `gn-s2` [A: the agent's reading of the card's words] |

#### 5. Anomaly

| Asked | Found | Read in | Not found, or not read |
| --- | --- | --- | --- |
| **What can hide in a person** (GN15) | **A metalhorror**: a condition with the creature's own "biosignature". **Organ decay not yet diagnosed.** **A creepjoiner's coming harm**, which is not a condition at all: the game keeps it on the person's own record, with the day it falls due. **A duplicate**: the obelisk's copy carries a number shared with its original, and the same genes | `Verse.Hediff_MetalhorrorImplant.cs:61`; Anomaly's `Hediffs_Local_Chronic.xml`; `RimWorld.Pawn_CreepJoinerTracker.cs:20`; `RimWorld.Pawn_DuplicateTracker.cs:9` | Entities that are not inside a person (a revenant, a sightstealer) were left out |
| **How the game keeps it hidden** | A condition has a "seen" mark, and a stage may say it never shows by itself. The health tab lists only what is seen. The game's surgical inspection asks each hidden condition what it finds: a metalhorror answers only once its biosignature has been studied enough, and an infected surgeon reports nothing. Once seen and aware of it, the creature comes out | `Verse.Hediff.cs:179`, `:377`; `Verse.HediffComp_SurgeryInspectableMetalhorror.cs:11`; `Hediff_MetalhorrorImplant.cs:121`, `:238` | - |
| **What a mod may ask** | Whether a person carries one, in one open call. A second call tells the game it was detected, and **rolls the game's own dice** for whether the creature notices | `RimWorld.MetalhorrorUtility.cs:105`, `:131` | - |

#### 6. The Workshop

| Asked | Found | Read in | Not found, or not read |
| --- | --- | --- | --- |
| **Is a mod called "Genomes"** | **None found, and the check is not complete.** Two web searches of the Workshop found no mod of that name. The nearest are **Genomics** (Workshop 3019723795: an Ideology belief about mapping genes, last updated April 2024 for 1.4 and 1.5, 1,367 subscribers) and a patch for Vanilla Genetics Expanded with "ALL Genomes" in its title, where a "genome" is that mod's item for animal hybrids. Nothing in the owner's 415 mods has "genom" in its name or package ID | `WebSearch`, twice; `workshop-research.py details 3019723795`; `query-defs.py sql` on the mod list | **Steam's own search answered HTTP 500 to every try on 29 Dec 2026**, so the Workshop itself was not searched. A search summary named a "Genomics (Continued)" whose page was not found. **A search by hand in Steam would finish this.** **The owner keeps the name D'thorga Genomes** (card `gn-name-near`, 29 Dec 2026) |

### Cards the checks raised

Six, **all answered by the owner on 29 Dec 2026**, on D'thorga Companion's Decisions page, and each as the agent leaned [A]. None waits in
`config/decisions.json`. Every option offered is kept in [the owner's answers](#the-owners-answers-29-dec-2026).

| Card | The question | The owner's answer [O] | For |
| --- | --- | --- | --- |
| `gn-two-genomes-anomaly` | With Anomaly, what does a scan of a person carrying a metalhorror do? | **Our alarm only**: the roll says two genomes and the creature stays hidden as the game has it | `gn-s14` |
| `gn-inbred-gene` | Should the roll show the game's own chance of its "inbred" gene beside our figure? | **Both, each named** | `gn-s2` |
| `gn-sickness-care` | Should D'thorga Medical's care do anything for scanning sickness? | **Soften it, never shorten it**, planned with sleeve shock's care (SV27) | `gn-s2`, and `sv-s10` for the care itself |
| `gn-rack-mind` | Their keyboard work has no place for a machine to help. What becomes of GN33? | **Our own writing only**; theirs is left alone | `gn-s4` |
| `gn-heir-title` | Are the House's heir and a Royalty title's heir one? | **Apart, shown side by side**, and the roll says where they differ | `gn-s7` |
| `gn-name-near` | "Genomics" is an older mod's name. Keep "D'thorga Genomes"? | **Keep D'thorga Genomes** | `gn-s2` |

**Not asked as cards, and why**: how a house's custom takes the place of the game's new ruler (GN68) and how a child is tied to a
parent the save has dropped (GN44) are for parts with no plan yet, so each is asked when its slice is planned.

## Cross-links

**Checked on 29 Dec 2026**, twice. The second check read `design-progress plan` (15 slices ready, in 6 waves) and `list`, `queue-list --all`
(none waiting), `decisions list` (none waiting), `claims list`, the saved handoffs in `.local/handoff/`, the code's and the radio's rules,
and each record below.

### What the second check changed in this design

| Found | What it changed |
| --- | --- |
| The Identity tab already takes cards as Defs | The genome is a card (GN16); no new window for one person |
| The radio's first rule: a design states its cost | Every row has a cost |
| The owner's rule of 7 Nov 2026, "fewer, broader mods" | [Why a new mod](#why-a-new-mod) is written |
| The computers kit's disk rule (RMD15) | GN22 follows it; a card asking whether files can be lost was dropped |
| The knowledge kit holds what each side knows | GN25, GN26 and GN36 go through it, in a slice of their own (`gn-s12`) |
| The one systems model | GN1's machines use it |
| The store's kinds are fixed in code | GN17 says what must open, and that the patient chart needs the same |

### Text added to another design, with this record

| Design, and where it stands | What was added |
| --- | --- |
| [Altered Carbon: the plans](../other-mods/altered-carbon-plans.md), `sv-s2` (**has a go, not built**) | A row in its "Mind or body" table and a line under it (GN23). **Nothing `sv-s2` builds changes** |
| [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md) | A line: the genome file is part of a sleeve's logbook (SV26); SV34 and SV68 are taken further here |
| [Computers kit](../mail-and-data/computers-kit.md) (CK16's copies not built) | At CK16: the roll is among what a mirror guards. A line: a file from another mod needs a kind it can add (GN17) |
| [Mail and data from anywhere](../mail-and-data/remote-mail-and-data.md) (slices 2 to 5 not built) | A line: the chart's file and the genome's need the same opening (RMD13); the genome belongs to the body's half (RMD9); the same disk rule (RMD15) |
| [Faction attacks](../world/faction-attacks.md) | A line: two proposed ways of learning at FA22; a roll really seen as a prize at FA16 |
| [Client states](../world/client-states-wars-diplomacy.md) | At DY6: courts and civil wars are opened as sketches only (card `gn-courts`, answered 29 Dec 2026). A line: marriage and the no-reading clause as proposed kinds of treaty (DP1); a reading found out in the trust ledger (DS7); cadet houses from a governor (CS5) |
| [Settling people](../world/settling-people-with-clients.md) (design only) | A line: cadet houses stand on NC8 |
| [The fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md) | A row in "What each other record gains": the later tie (GN76), the dealings rules reused, a leader's file as a different hold |
| [Machine systems](../machines-and-chemistry/machine-systems.md) | A line: the scanner and sequencer are machines under it; a mark is a lot (`ms-s13`) |
| [Data links](../archive/radio-data-links.md) | A line: the mod's research falls in "genes and the mind" (DL82); a genome's sizes for the payload table when `gn-s3` is planned |
| [The colony gazette](../mail-and-data/colony-gazette.md) | A line: a claim and a named heir as new facts (GZ1); a kin secret printed is known to who reads it (GZ12) |
| [Identity cards](../archive/identity-cards.md), [huge telescopes](../archive/radio-huge-telescopes.md), [keepsakes and duplicates](../archive/identity-keepsakes-and-duplicates.md) (built, archived) | A "linked from" line each |
| [Other authors' mods](../third-party-sources.md) | A row for Gene Data Center |

**A saved handoff changed** (not in git): the computers kit's, `.local/handoff/2026-12-13-computers-kit-after-arrays.md`, under CK16's
copies: ask in the same cards how another mod's files join the store.

### Checked, and nothing changes

- **The setup wizard** (`fwc-s2`, has a go): a mod that needs Signals and Society is on its "whole D'thorga world" side, as D'thorga
  Industry is.
- **Framework homes**: D'thorga Genomes would be the computers kit's second user, so a kind opened in the core for it is within the rule
  (`rules/libraries.md`). All other code starts in the new mod.
- **`sv-s3`, `sv-s4`, `sv-s6`, the submarine's slices, the F-35B's, the ramp bombs, the tests' slices**: no shared files, no shared rows.

### Earlier choices this touches

- **"Fewer, broader mods"** (7 Nov 2026): met by its own exception, with the reason written above.
- **DY6, "left for later"** (12 Dec 2026): opened **as sketches only**, by the owner's answer to card `gn-courts` (29 Dec 2026).
- **Spies as sketches only** (card `sv-spies`, 27 Dec 2026): GN48 and GN49 stay under it.
- **The round-two card's "fine chemicals reagents"** is replaced by the owner's later answer, "as the data center does". "Late and dear" stands.

### Waits

| Slice | Waits on |
| --- | --- |
| `gn-s2` | `gn-s1`; **`sv-s2`**, so its key is sorted under that slice's guard. It is the one slice planned after the checks [O: card `gn-first-steps`] |
| `gn-s3` | Fetching across the way out (CK28's second half; remote mail's slices) |
| `gn-s6` | `sv-s2`; Altered Carbon's next version, read again |
| `gn-s10` | Settling your own people (NC8); the kinds of treaty (DP1). Card `gn-courts` is answered: sketches only |
| `gn-s12` | **`sv-s19` and `sub-wm-s1`**, which both have a go and change the same `Knowledge.xml` |
| `gn-s13`, `gn-s14` | `gn-s2` only. Their cards are answered: both readers are kept; two genomes come from transplants, and with Anomaly, where the scan is our alarm only (card `gn-two-genomes-anomaly`) |

### Thought through ahead [A]

- **Gene Data Center updates, or its author goes quiet.** The tie is optional, in its own folder, found by name, and switches itself off
  with one log line. A patch that exists only because they offer no data hook gets a row in the patch watch when it is built.
- **Altered Carbon absent**: sleeves from files and the mind's proof drop out; the rest stands. **Biotech absent**: the mod does not load.
- **The next mod that adds files to the store**: the kind is opened once, for every mod.
- **Secrets.** A genome is a file about a person and their kin. Every row that moves one says who could read it.
- **Removal from a save.** Files and the roll are ours alone. Each writing row says, before it is built, what stays in the game if the
  mod goes: a written gene stays a gene; an edited child stays as born.
- **Power cuts and strangers.** A scan interrupted loses the scan, never the person. A stranger's card stays closed until read.
- **Speed slipping back.** [Cost to run](#cost-to-run), and a recording for each slice.
- **Other games.** "A living thing as a file with a size, a quality and kin" is game-free. **What a next game needs:** its own reader of
  a body, and its own idea of kin.

### What building it would need

None of this is done here: a mod folder and project, a row in `products`, the tie-in register, a `LICENSE`, the brand's public page with
"dthorga", trade stock rows for each new item (`rules/trade.md`), pictures by the art rules, guide pages with their covers lines, the
welcome kit's first steps, the machines in the noise model, readers for `query-save.py`, and rows in the test list.

## The owner's answers (29 Dec 2026)

Asked by card in the session that wrote this record [O]; the last eleven rows were answered on D'thorga Companion's Decisions page the
same day, the last six of them after the checks. Every option offered is kept, the chosen one first.

| Question | Chosen | Not chosen |
| --- | --- | --- |
| Which directions | **Read, write and send; the House's line** (and by name: DNA synthesis, DNA storage, bloodlines and heritage, sleeve clones, digital genomes) | Keep: the ark · The body's ledger |
| The grim side | **Beside each direction** | A part of its own · Leave it out for now |
| Is Biotech required | **Yes, require Biotech** | No, work without it |
| May a genepack be written from a file | **Yes, late and dear** | Yes, freely once researched · No, files are for reading only |
| Other factions' ruling houses | **Yes, as a later part** | Yes, from the start · No, the colony's line only |
| Which of round three's ideas are kept | **All four**: material from the dead and the held; pretenders and proof; found through kin, and kin secrets; flaws carried by marriage, and cadet houses. With a correction: "Rimworld likes to use scanners (see: subcore encoder, subcore ripscanner, which are both vanilla or even neural connector from Altered Carbon 2) to 'do the deed' and sometimes, depending on the 'intensiveness', an aftereffect like, 'Scanning Sickness', is sometimes simulated/left in-place too" | — |
| The first working slice | **Material and files** | The foundry first · The House's line first |
| Does it need D'thorga Chemistry | **Optional tie**, "perhaps defaulting to a similar operation of the Gene Data Centre from one of my other mods instead? Oh oh, I was thinking all this time how we were going to migrate away from that, instead, we could just have the player build a data cable out to it from their server racks!" | Chemistry required · No tie at all |
| The name | **D'thorga Genomes** | D'thorga Bloodlines · D'thorga Heredity · Decide later |
| How it writes without Chemistry | **As the data center does**, "and actually, keep that as the way going forward for now. We'll keep the D'thorga Chemistry tie-in as a possible future idea." | Files feed the assembler only · Gene Data Center does the writing |
| Gene Data Center's database, once cabled | **Leave theirs as it is** | A setting, off by default · On our disks, always |
| What proves an heir | **Three proofs, weighed by custom** | Blood and mind together · Blood alone |
| A child of two files | **Yes, at the far end** | Only with living parents' scans · No |
| After the checks, which parts are planned first (card `gn-first-steps`). Planning is not building: each plan asks for its own go | **Material and files only** | Material and files, then writing · Material and files, then the cable · None for now |
| May courts and civil wars be opened (card `gn-courts`) | **As sketches only** | Keep them shut · Open, and plan them |
| The doorway reader and the field reader, both the agent's additions (card `gn-doorway`) | **Both** | The doorway reader only · The field reader only · Neither |
| Should a high inbreeding figure do something to a child's health (card `gn-inbreeding`) | **Shown only** | With effects, behind a setting |
| Should a scan sometimes read two genomes in one body (card `gn-two-genomes`; the agent's lean was transplants only) | **Yes, and with Anomaly too** | Yes, from transplants · No |
| With Anomaly, what should a scan of a person carrying a metalhorror do (card `gn-two-genomes-anomaly`) | **Our alarm only** | Only once its trace is studied · Tell the game too · Leave Anomaly out |
| Should the roll show the game's own chance of its "inbred" gene beside our figure (card `gn-inbred-gene`) | **Both, each named** | The game's chance only · Our figure only |
| Should D'thorga Medical's care do anything for scanning sickness (card `gn-sickness-care`) | **Soften it, never shorten it** | Nothing · Care shortens it |
| What becomes of "the rack's mind helps the keyboard work", GN33 (card `gn-rack-mind`) | **Our own writing only** | Speed their keyboard too · Drop the row |
| Are the House's heir and a Royalty title's heir one and the same (card `gn-heir-title`) | **Apart, shown side by side** | The House's choice asks the Empire · One heir |
| An older Workshop mod is called "Genomics". Keep the name (card `gn-name-near`) | **Keep D'thorga Genomes** | D'thorga Bloodlines · D'thorga Heredity |

Also said [O]: "I'm thinking though that corpses, enemy prisoners, etc. will be a good source of 'material', whatever that might be."

## Sources

Read as search excerpts on 29 Dec 2026; the papers themselves were not opened. None endorses this design.

- Scott Christley, Yiming Lu, Chen Li and Xiaohui Xie, "Human genomes as email attachments", Bioinformatics 25(2), 2009:
  [the authors' project page](https://ics.uci.edu/~dnazip). A genome as about 4 MB of differences from a reference.
- Yaniv Erlich and Dina Zielinski, "DNA Fountain", Science, 2017:
  [Columbia University's announcement](https://datascience.columbia.edu/news/2017/researchers-store-computer-operating-system-and-short-movie-on-dna/).
  215 petabytes a gram.
- Microsoft and the University of Washington, 2019:
  [the university's announcement](https://www.washington.edu/news/2019/03/21/first-fully-automated-dna-data-storage/). "hello" written and
  read back by an automated system; the 21 hours is as press reports gave it.
- [Sigma-Aldrich's article on oligonucleotide synthesis](https://sigmaaldrich.com/technical-documents/articles/biology/dna-oligonucleotide-synthesis.html)
  and [a Stanford synthesis chart](https://med.stanford.edu/content/dam/sm/sgtc/documents/Chemical_DNA_Synthesis_Chart_3-9-10_revised_PW.pdf).
  Yield from coupling efficiency and length.
- Gonzalo Alvarez, Francisco Ceballos and Celsa Quinteiro, "The Role of Inbreeding in the Extinction of a European Royal Dynasty",
  PLoS ONE 4(4), 2009: [the paper](https://pmc.ncbi.nlm.nih.gov/articles/PMC2664480).
- Julian Koch and others, "A DNA-of-things storage architecture to create materials with embedded memory", Nature Biotechnology 38, 2020:
  [the paper](https://www.nature.com/articles/s41587-019-0356-z.pdf).
- Evgeny Rogaev and others, "Genotype Analysis Identifies the Cause of the 'Royal Disease'", Science 326, 2009:
  [the abstract](https://ui.adsabs.harvard.edu/abs/2009Sci...326..817R).
- [The Australian Dictionary of Biography on Arthur Orton](https://adb.anu.edu.au/biography/orton-arthur-4341), the Tichborne claimant.
- [Discover on the Romanov remains](https://www.discovermagazine.com/how-scientists-identified-the-remains-of-the-romanovs-43547).
- [The Embryo Project on Lydia Fairchild](https://embryo.asu.edu/pages/case-lydia-fairchild-and-her-chimerism-2002) and
  [on Henrietta Lacks](https://embryo.asu.edu/pages/henrietta-lacks-1920-1951).
- [NPR on the 2018 genealogy case](https://www.npr.org/sections/thetwo-way/2018/04/27/606624218).
- National Bureau of Economic Research working paper 16874, on adopted heirs in Japanese family firms (its authors not read here):
  [the paper](https://nber.org/system/files/working_papers/w16874/w16874.pdf).
- [Gene Data Center](https://steamcommunity.com/sharedfiles/filedetails/?id=3861825968) by Eclair155: its Def, read in the owner's game;
  and, by the checks, its code and its `LICENSE` file (CC0 1.0 Universal). Its author does not endorse this design.
- Ludeon Studios' RimWorld 1.7.5041 with Biotech, Royalty and Anomaly, and
  [Altered Carbon 2: ReSleeved](https://steamcommunity.com/sharedfiles/filedetails/?id=2196278117) by Helixien: read by the checks in
  the builds installed, and told in our own words. What we infer from them is marked [A].
- [Genomics](https://steamcommunity.com/sharedfiles/filedetails/?id=3019723795), a Workshop mod with a near name: its page only.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): GN41's keepsake would hold a letter to be opened in five years (RW33, RW61) where this mod is in the game; the waiting is that record's. Slice `gn-s8` is unchanged.

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026, design only): `gn-s3` sends a genome sealed or heard: a heard transfer would be kept as an intercept file like any other (SI7). `gn-s3` gained a wait, in words, for slice `si-s2`; nothing else here changes.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (29 Dec 2026):** a design record only. No mod folder exists and nothing in the game is built. Rows GN1 to GN81; the list is
`config/designs/gn.json` (fourteen slices: the checks, `gn-s1`, and thirteen sketches with no go). **The checks are done**
([what they found](#what-the-checks-found-29-dec-2026)): they only read. **No card waits**: the six questions the checks raised
([the cards](#cards-the-checks-raised)) were answered that day, as the five before them were
([the owner's answers](#the-owners-answers-29-dec-2026)). An answer is not a go: `gn-s2` still needs a plan and its own go. No setting is added, removed or changed.

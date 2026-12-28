# A laptop, a pocket terminal and a mobile phone (4 Dec 2026)

**Status (10 Dec 2026):** **slice 1, the laptop, is built** (Radio Framework 0.364.0, Framework 0.565.0; [as built](#slice-1-as-built-10-dec-2026)), with its paid picture. The four faults of letters to friends were built on 6 Dec (Radio Framework 0.255.0, Framework 0.500.0; [as built](#the-four-faults-as-built-6-dec-2026)). The pocket terminal and the phone are not built; each waits for the owner's word. The owner's four answers are in ([below](#the-owners-answers)), and the two cards of 10 Dec are in [slice 1, as built](#slice-1-as-built-10-dec-2026).

**Where it came from:** with the go for [radio mail's fourth slice](radio-mail.md#slice-4-as-built) the owner wrote: "Maybe we could introduce a laptop and/or mobile phone (or PDA?) into the game too. I've been mulling that over for sometime now." [O]

**How to read the marks:** **[O]** the owner's words; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in our code or Defs, or in the index of the owner's mods; **[S1] to [S3]** a [source](#sources); **[unverified]** a real-world claim with no source read.

## Read this first

- **The three are different things, not three sizes of one.** A laptop is a **desk** you can carry. A pocket terminal is a **screen for a radio** you carry already. A mobile phone is a **network** that somebody has to build.
- **The agent's lean is that order** [A]: the laptop first, then the pocket terminal, then the phone.
- **None of them is magic.** Each gets only what a radio really brings it, as all our mail does. A laptop with no radio beside it is for reading and writing.
- **All three need pictures we do not have.** Pictures are bought only on the owner's go.

## What exists today

| What | Where it stands | What it means here |
| --- | --- | --- |
| The mail window opens only at a home's radio station [C] | `Window_RadioMail` | Somebody on the road cannot read or ask for anything themselves |
| Letters to the road are read out by voice, or fetched where mail is held [C] | `RoadPost` | It works with no computer at all, and goes on doing so |
| Every FM radio, the hand-held too, has a slow modem of 1,200 bit/s [C] | `Modes.xml` | A pocket terminal needs **no new radio**. The real things work so too: amateurs read their Winlink mail on a hand-held's own small screen [S1] |
| An HF manpack and a satellite manpack [C] | `HF.xml`, the satellites | With a laptop beside them, a caravan has a whole mail desk in the wild |
| Towns, sizes, grades, questions, price lists [C] | `SatelliteMail`, `TownPrices` | All of it is there to be shown on another screen |
| Nothing like these in the owner's mod list [C] | The index of active mods, 4 Dec 2026 | No clash. Vanilla Furniture Expanded has two desk computers for recreation, which stay as they are |

## The rows

### A. The laptop

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| PT1 | **A laptop** [A]: a case with a screen, about 2 kg, made at the fabrication bench. Carried in somebody's pack or a caravan's goods, or set down on any table | **Lets** the mail be read and written away from the desk. **Stops** nothing. **Changes** who deals with the mail: anyone with a quiet hour, in bed or at a halt. **Noticed by** its carrier, and by whoever robs the caravan | One thing and one comp. Nothing while shut | Low. No setting |
| PT2 | **The mail desk of a caravan.** At a halt, with a laptop and a radio that carries data (a hand-held near home, a manpack by HF or satellite): the whole mail window, with the caravan as the desk | **Lets** somebody on the road ask a town ahead for its prices, and turn off towards the better market. **Changes** a trading journey: the route is chosen on the way. **Noticed by** the towns asked | The largest part of slice 1: today a piece of mail belongs to a home with a map [C], and would have to belong to a caravan too | Low |
| PT3 | **Battery** [A]: a day and a half of use. Charged on a powered table, in a running vehicle, or by a folding solar panel | **Stops** endless use in the wild. **Changes** what is packed | One figure, worked out when it is used | Low. **The pocket terminal has one too**, by [the owner's answer](#the-owners-answers) |
| PT4 | **Work that is only paper, anywhere.** Joint research reads and letters, price lists, the link sheet and the HF week, on the laptop | **Lets** a bedridden researcher still do something for the project. **Noticed by** the research | The windows are there. Research from bed needs a job of its own | Low |
| PT5 | **A laptop that is lost takes its letters along.** Whoever takes it from a caravan can read the last of them | **Changes** what one writes before a dangerous journey. **Noticed by** raiders | Belongs to [radio mail's slice 6](radio-mail.md#an-order-of-slices), and waits for it | **High**: so its setting starts off, as the owner chose there |

### B. The pocket terminal

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| PT6 | **A pocket terminal** [A]: a small screen with keys, in the pack, that uses **the hand-held radio its owner wears** | **Lets** a person get a message and not only the colony. **Changes** orders at a distance: they are read, and not missed. **Noticed by** its owner | It asks the radio net what it knows already. Messages are 200 to 300 bytes: a few seconds on the slow modem | Low |
| PT7 | **Text gets through where speech does not.** A message needs less of a signal than talk, and waits until there is one | **Lets** a digital call be answered from a deep mine or a noisy works. **Stops** nothing. **Changes** where relays must stand | The mode is there (the data modem's own least signal) [C] | Low |
| PT8 | **Somebody who cannot hear or cannot speak is on the air like anyone else** [A]. Calls by voice need hearing and talking [C]; text needs neither | **Lets** a deaf colonist keep the radio watch by screen, take advice, and be called to a fire. **Noticed by** the watch, the doctors, and themselves: a small good mood | A check in the listeners' rule, and a screen at the desk | Low. **The agent thinks this row is worth the whole thing** |
| PT9 | **Notes to one another at home.** Friends and couples in reach write short notes at work; a kind one lifts them, a quarrel goes on by text | **Changes** nights apart and long shifts. **Noticed by** opinions, and the social log | The game's own interactions at a distance, drawn now and then for pairs in reach, never every tick | Low. A setting for how often, as for radio friends |
| PT10 | **The lamp in the pocket.** The mail's alert finds a person: whoever the player names as the colony's operator brings it up from where they are | **Changes** little, but it is how it would be | Little | Low |

### C. The mobile phone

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

## The owner's answers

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

## An order of slices

| Slice | Rows | What it gives |
| --- | --- | --- |
| 1. **A laptop in the wild** | PT1, PT2, PT3 | Mail, prices and leads from a halt |
| 2. **Text for people** | PT6, PT7, PT8, PT10 | A terminal in the pocket, and a place on the air for those who cannot hear or speak |
| 3. **Life with them** | PT4, PT9 | Paper work from bed, notes between friends |
| 4. **The phone network** | PT11 to PT16 | Masts, cells, coverage, what goes with it, and the satellite phone |
| On its own word | PT5 | A lost laptop read by others (with radio mail's slice 6) |

## The devices and letters to friends (6 Dec 2026)

**Why this section:** the owner saw their colonists' Personal mail full of notes between their own people, where the design of
[friends by letter](radio-care-mail.md#who-writes-to-whom-cl36-cl37) wanted contact with people outside the colony above all. The
owner then wrote: "I think something that would help with this, and we were planning to implement anyway, is PDAs, laptops, and
possibly cell-phones if they themselves offer something unique that the others don't or fill a niche themselves." [O]

### What the owner's colony showed

Read on 6 Dec 2026 from the save PG14 with `scripts/query-save.py components` and the code [C]. **Nothing was changed.**

| Kind | Pairs | Pairs that have swapped a letter | Letters swapped |
| --- | --- | --- | --- |
| Frenemies (our own people, notes by hand) | 14 | 13 | 1 to 3 each |
| Friends by letter (mostly people outside) | **37** | **1** | **1 in all** |

- **Every letter in the owner's Personal folder was a frenemy note** ("…, a note" is the frenemy subject).
- **Friends by letter begin, and are never written to.** On 36 of the 37 pairs the time of the next letter (`writeAt`) is still the
  moment the pair began. Where nothing would carry a letter, that time moves on by 6 hours, so the writing job stops before it asks.
  What stands before that point ([PenPalJobs.cs](../../src/PhobosRadio/Work/PenPalJobs.cs)): **a free seat at a working radio desk**
  (`RadioAdvice.NearestDesk`), and the recreation pick itself. The owner's terminal showed somebody on the radio watch at the desk.
  **Which of these stops it is not proven** [A]: a look inside the running game, or a Debug line, would say.
- **The dead pairs fill the cap**: 37 of 40 places. A pair where nobody writes never ends; the 20 days' give-up counts only a letter
  under way.
- **One far person is written to by many of ours**: Emi by 10, Mikio by 6, Solaris by 5. Only a pair with the same colonist is refused.
- **Our own people's letters are marked "stranger"**: `OwnPost.From` never makes the writer a known sender, so the mailbox marks the
  first letter from each.
- **The owner's Player.log of 6 Dec 2026 holds no error from any of this**, so it fails quietly. The game stopped writing its own
  messages at 18:41, at its limit, so later lines of that run are missing.

### What the devices would fix, and what they would not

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

### A place of its own for each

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

### An order, the agent's lean [A]

1. **The four faults first**: writing at any table, pairs that end when nobody writes for about 20 days, a few of ours at most for
   each far person, and our own people known. Small, and they make the feature work. They also show whether the devices are needed
   for the balance, and not only for it to work.
2. **Slice 1, the laptop** (the owner's first choice, 4 Dec 2026): letters and mail from bed and the road.
3. **Slice 2, the pocket terminal**, with PT9 as decided.
4. **Slice 4, the phone network**, where calls to friends are its part in correspondence.

### The owner's answers (6 Dec 2026)

On the Decisions page, each as the agent leaned [O]:

- `pen-letters-desk`: **at any table or desk.** Built.
- `pt9-notes-at-home`: **one correspondence.** PT9 is frenemy notes by terminal when slice 2 comes, never a second system.
- `devices-reach-out`: **mostly outside the colony.** What the devices carry counts as reach, and goes mostly to people elsewhere.

### The four faults as built (6 Dec 2026)

Step 1 of the order above, in Radio Framework 0.255.0 and Framework 0.500.0.

| Fault | As built | Figure [A] |
| --- | --- | --- |
| Writing needs a free radio-desk seat | A letter is written on a chair at a table, as the game seats somebody for a meal, or at a radio desk where that is nearer. The chair search is the Framework's `TableSeats`, read from the game's own `Toils_Ingest.TryFindChairOrSpot` | 32 cells, the game's own for a meal |
| Dead pairs fill the cap | Where one of ours leaves a letter unwritten too long, the two lose touch: the pair ends with a line in the station's Log. Never while the writer is away from home. Frenemy notes are left out: they see each other daily | 20 days (`PenPalRule.QuietDays`), counted for older pairs from the first hour they are loaded |
| One far person shared by many | No new pair with somebody out in the world who has that many of ours writing already; pairs already begun are kept | 2 (`PenPalRule.MostOursEach`) |
| Our own marked "stranger" | Everything `OwnPost.From` writes makes its writer known, unless the player blocked them: letters, letters from the road, our vehicles' and places' reports | |

**Cost**: the chair search runs only when somebody with time off has a letter due, once, as for a meal; the rest are a few reads of a
pair already looked at each hour. Not measured.

### Cost of this part

- **Writing anywhere costs what writing at a desk costs**: the same recreation pick, less the search for a desk.
- **A device shut in a pack costs nothing**, as [below](#cost). A terminal is asked only when a message is for its owner.
- **Measured, never assumed**: a recording with `scripts/perf.py` once built, asked of the owner first.

## Slice 1, as built (10 Dec 2026)

The owner, 10 Dec 2026: "Can you get started on #1" (the laptop). **[O]**

### The owner's two cards (10 Dec 2026)

| | Question | Offered | The owner's answer |
| --- | --- | --- | --- |
| 1 | How does a laptop work for a caravan? | **At camp** (the agent's lean) · On the move too (a rework of the mail, where every letter belongs to a home with a map) · Camp now, move later | **At camp** |
| 2 | Buy the laptop's picture? | **Yes, up to US$0.30** (the agent's lean) · Not yet | **Yes**; two tries cost US$0.11, and the owner picked try 2 |

So **a caravan on the move is no desk**: its button stays in view, greyed, saying to make camp. Camping is the base game's own (`Camp`, a
`WorldObjectDef` of Ludeon's), and since Radio 0.362.0 a camp is a full radio place (`WorldPlaces.PlayersPlace`). That answers this
record's one real risk ("whether mail can belong to a caravan"): it never has to, because at camp the caravan has a map.

### What was built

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
([radio advice and relays, Relays](radio-advice-and-relays.md#relays)); a hand-held reaches home only near it, so a far camp leans on one.

**Pictures**: the laptop's own (`Things/Laptop.png`, record beside it under `assets/records/`), which its button uses too.

**Tests**: rows 2161 (the desk at camp, the caravan's greyed button) and 2162 (the battery), each with seen-in-play notes
(`radio.laptop.opened`, `radio.laptop.drawn`, `radio.laptop.shut`).

**Cost**: nothing while no laptop is carried or the window is shut. A place with no station is looked over once a rare tick, only when
something asks for its desk (its free colonists' inventories and worn clothes), and kept that long. While the window is open at a
laptop, one battery draw every 250 ticks. Not measured yet: a recording with `scripts/perf.py`, asked of the owner first.

## Cost

- **Nothing runs for a thing that is shut in a pack.** A laptop is worked out when its window is open, a terminal when a message is for its owner.
- **A caravan's desk** (PT2) adds its own ends to the search for a way, at a halt and only while the window is open or a piece of its mail is under way: the same sums as a home's, once every 250 ticks.
- **Notes between people** (PT9) are drawn for a few pairs an hour, over a list the net has already of who is in reach.
- **The phone's coverage picture** would be the repeaters' own, which starts switched off.
- All of it is to be measured with `scripts/perf.py` before it is called cheap, and that asks the owner first.

## Where code would go

- **In the Radio Framework**: the laptop and terminal as Defs with one comp each, and a "desk" that a home's map or a caravan can be, taken out of `Window_RadioMail` and `SatelliteMail`, where today it is always a map.
- **In the Framework's core**: a battery for a carried thing (nothing in it is about radio), in the same change as its first user.
- **Pictures to buy, on the owner's go**: a laptop open and shut, a pocket terminal, a phone, a base station. One each in our own style.

## Limits and unknowns

- **Whether mail can belong to a caravan** has been read for and not tried: a piece knows its home by a `MapParent` [C], and a caravan is not one. This is the one real risk to slice 1, and it is work, not doubt.
- **A caravan's hand-held reaches home only near it.** In the far wild the laptop needs a manpack, and slice 1 is worth most to those who have one.
- **Weights, costs, battery life and sizes** are the agent's and stand for revising. None has a source.
- **How long a real pocket terminal's battery lasts beside a hand-held's** [unverified].

## Links with other records

- **[Mail and data from anywhere](remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): RMD21 to RMD29 take the pocket terminal and the phone onto the move, under one way-finder with the owner's pin, with a memory of their own; the laptop stays at camp.
- **[Radio mail](radio-mail.md)**: what all of it shows, and slice 6 for a laptop that falls into other hands.
- **[Care, friends and frenemies by mail](radio-care-mail.md#c-tapes-the-shelf-the-wallet-and-the-recorder-step-2)** (design approved 5 Dec 2026): what counts as a screen for a video is a list in XML (its row CL20), so a laptop becomes one by data alone.
- **[Radio advice and relays](radio-advice-and-relays.md#relays)**: a pocket terminal's text goes by the relays that carry data, and the phone's masts stand beside them.
- **[Radio on the go](radio-on-the-go.md)** and **[radio everywhere](archive/radio-everywhere.md)**: calls from wherever somebody is. Text is their quieter half.
- **[Data over the radio](radio-data-links.md)**: the speeds and sizes.

## Who chose what

- **[O]** That a laptop, a mobile phone or a PDA might come into the game.
- **[O]** By the answers: the laptop first; a network of masts with a satellite phone beside it, whichever serves best; the terminal in the pack; batteries in both.
- **[O]** (6 Dec 2026) That PDAs, laptops and phones would help letters reach outside the colony, each where it offers something the others do not.
- **[O]** (6 Dec 2026, on the Decisions page) A letter by hand at any table or desk; PT9 one correspondence with frenemy notes; the devices' contact mostly outside the colony.
- **[O]** (10 Dec 2026, by card) A caravan's laptop works at camp; the laptop's picture bought, try 2 picked.
- **[A]** Every row, figure, name and default; the rest of the order; the reading of the owner's save of 6 Dec 2026, and the leans of its three decisions.

## Sources

Read on 4 Dec 2026 in the summaries of a web search, not in full.

- **[S1]** IEEE Spectrum, [Hacking Ham Radio for Texting](https://spectrum.ieee.org/ham-radio-text-hacking), and the club pages the same search gave: 1,200 bit/s is packet radio's usual speed on VHF, cheap hand-helds are used for it, and Winlink mail can be read and sent from a hand-held's own screen and
  keys. Which page said which was not checked.
- **[S2]** Wikipedia, [Timing advance](https://en.wikipedia.org/wiki/Timing_advance): the time a GSM phone's signal may take limits a cell to about 35 km.
- **[S3]** A search of the Steam Workshop for phones, laptops and cell masts found none that gives colonists a working phone or laptop. A search that finds nothing proves little.

**Linked from [research, letters and payback](research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): PT4's paper work from bed would include writing a review from a full folder (RW5) and reading the board (RW29).

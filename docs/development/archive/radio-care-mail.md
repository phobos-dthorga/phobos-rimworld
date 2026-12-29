# Care, friends and frenemies by radio mail, with tapes and a recorder (5 Dec 2026)

**Status (5 Dec 2026):** the design is approved by the owner, as four steps. **Step 1 is built**: the lists (CL1 to CL3, Framework 0.464.0 and Radio 0.219.0; recorded in [Radio mail](radio-mail.md#lists-that-can-be-searched-ordered-and-filtered)) and the Care folder (CL4, CL5, Framework 0.465.0 and Radio 0.220.0; [as built](#the-care-folder-as-built)). **Of step 2, the tapes are built** (CL11, CL12, CL15, CL16, CL20 to CL22, CL28 and CL29, and the recording and playing of CL18 at the radio stations; Framework 0.466.0 and Radio 0.221.0; [as built](#tapes-as-built)), **and so are the shared correspondence and therapy by mail** (CL6 and CL7 as far as therapy needs them, CL23 to CL27 and CL30; Framework 0.467.0 and Radio 0.222.0; [as built](#therapy-as-built)). **The recorder, the camera and the tape shelf are built too** (CL13, CL14, CL17 to CL19; Framework 0.468.0 and Radio 0.223.0; [as built](#the-shelf-the-recorder-and-the-camera-as-built)), so step 2 is whole. **Step 3 is built** (CL10 and CL31 to CL35; Framework 0.469.0 and Radio 0.224.0; [as built](#by-themselves-as-built)). **Of step 4, friends and sweethearts are built** (CL9, CL36 to CL39 and the setting of card 6; Framework 0.470.0 and Radio 0.225.0; [as built](#friends-and-sweethearts-as-built)). **Frenemies are built** (CL40; Radio 0.226.0; [as built](#frenemies-as-built)). **The mail is open to other modders** (CL43, CL44; Framework 0.471.0 and Radio 0.227.0; [as built](#open-to-others-as-built)). **So all four steps are built.**

**Where it came from:** the owner, on 4 Dec 2026: "I think one feature we can provide when it comes to mail and data, and a very useful one at this, also in addition to a patient's medical readings, is psychological therapy! And the value of what is given in reply can be adjusted by what the storyteller feels worthwhile at any given time. This will go towards potentially even breaking a pawn out of a mental state or even coma, instantaneously. I think too we could potentially open the door to having colonists manage some of these things to themselves, gated behind a setting [...] We'll also get to see the emails that are sent back and forth. I'm just wondering though, whether we should categorize such emails in their own folder" [O].

It grew while it was planned, each time on the owner's word [O]:

- "We could maybe reuse the tapes that are in the design record for the radio DJ ideas", and "We'll need to design a recorder, I think."
- "I would like to design a specific tape shelf of our own design that has a much, much, higher capacity [...] unless we maybe copy that manilla folder idea all over again and adapt it to our needs here. We could even do that in addition. It'd be like those CD folders of years past".
- "We need the ability to sort by various factors in other areas of Mail & Data, I have noticed. The ability to Filter might need expanding too from its very first inception."
- "we should have colonists additionally make friends, pen pals, etc. autonomously with the Mail & Data feature [...] We should try and genericize this kind of 'general design' too so that others can implement their own, similar features and ideas too into Mail & Data whether it's the new code we are implementing, or pre-existing code."
- "we need to take care of performance and its tuning at every turn. This has the potential to cripple computers less powerful than mine, very easily."
- And once building had begun: **"I think, honestly, this is our biggest hero feature. It's a culmanation of nearly everything we've strived for in the past 1.5 months."**

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in our code; **[G]** read in the game's code; **[unverified]** a claim with no source read.

## Read this first

- **Four steps, each whole by itself**: (1) lists and the Care folder, (2) the shared correspondence, tapes, the recorder and therapy, (3) colonists arranging it by themselves, (4) friends, sweethearts and frenemies.
- **It is tested in game once, at the end** [O]. **Performance recordings come after step 2 and after step 4** [O]; steps 1 and 3 are held to their counting tests until then.
- **With every switch on and nothing happening, it must cost nothing each tick.** The owner minds constant lag most, and their computer is the best case.
- **Nobody is ever sent near a violent person.** A tape reaches them by a recorder in the room or over their own radio.
- **A dead person's voice is never played by itself.** Only on the player's order.
- **Romance is only between adults of 18 or more, and never with a counsellor** [A, a guard of ours beside the game's own rules]. Children may have pen pals, as friends.
- **The player always decides who comes or goes**, by a letter with buttons.
- **Six pictures are paid art and wait for the owner's go by card, with the price.** Until then recording and playing work at the radio stations, and tapes sit in the game's bookcases.
- **Every figure here is authored by the agent**, for the owner to revise.

## What exists today [C]

- **Nothing of ours touches a person's mind.** A patient's readings go to a far doctor by mail (`MailedAdvice`), and that is the pattern therapy is built on.
- **The mail has one list of letters**, with a search and three switches (All, Unread, Pinned) until Radio 0.219.0.
- **Two kinds of friend by radio exist already**: a radio friend (`RadioFriends`) and a caravan's pen friend (`RadioPenFriends`). Each keeps its own saved data. Neither writes letters the player can read.
- **Tapes exist only as a design**: [the radio station for music and talk](../radio/radio-broadcast-station.md), rows BR25 to BR27, BR30 and BR31.
- **A manila folder holds joint research papers** (`PaperFolder`, `JointPapers`): one thing on a shelf that holds many, names itself and can be renamed.
- **The game's breakdown code is patched by nine of the owner's mods already**, ten patches in all on `TryStartMentalState` [C, by `scripts/query-patches.py` on 4 Dec 2026]. So this design adds none there.

## The owner's choices

Every card, with every option offered. **(R)** marks the one the agent recommended.

### Card 1: the folder, the worth of a reply, comas, and what colonists may arrange

| Question | Options | The owner's answer |
| --- | --- | --- |
| Where therapy letters and readings go | **A quiet Care folder (R)**: out of the inbox, its alert and its lamp, with its own count. **Care folder, normal alerts**. **A filter only**: one list, with a button to hide them. **A folder for every sort**: Care, Reports, Research, Towns, Strangers | "A quiet care folder, though I still think a filter as an idea is worth merit on its own grounds too." So both |
| What a reply is worth | **Skill, plus rare breakthroughs (R)**: skill and trust decide the usual help, the storyteller the chance of a breakthrough. **The storyteller decides it all**. **Skill decides it all** | "Skill, plus rare breakthroughs, and I think the type of reply could have an effect too. When bandwidth is plentiful, and/or the situation dire enough, a video could be provided that has a much higher boost. You're free to expand on this too." |
| Which comas a letter or voice may end | **Of the mind; others shortened (R)**. **Only the catatonic breakdown**. **Any coma, as a rare miracle** | Of the mind; others shortened |
| What colonists may arrange by themselves | **Therapy and readings, free only (R)**: allies and other homes only. **The same, and may spend goodwill**, down to a limit. **Therapy only** | The same, and may spend goodwill |

### Card 2: the kind of reply, how it reaches them, violent breakdowns, how much to build

| Question | Options | The owner's answer |
| --- | --- | --- |
| Letter, voice or video | **Best the link carries, you may cap it (R)**. **You choose each time**. **The counsellor decides alone** | Best the link carries, you may cap it |
| How a reply reaches the person | **Somebody brings it to them (R)**, and it works when they finish. **It works on arrival**. **On arrival in a crisis only** | Somebody brings it to them |
| Violent breakdowns | **Yes, at a distance and less often (R)**: voice or video over their radio or a set in the room, half the chance. **No, only the harmless ones**. **Yes, the same as any other** | "Yes, at a distance and less often, though I think timing is important here. These events are often short but consequential in effect, so maybe the reuse of prior material is more important. You are free to expand on this" |
| How much to build | **All of it, in three steps (R)**. **Folder and therapy first**. **Design record only** | All of it, in three steps. It has grown to four since |

### Card 3: the recorder and video

| Question | Options | The owner's answer |
| --- | --- | --- |
| What the recorder is | **A small set you place and can move (R)**. **A hand-held one that is carried**. **Both, as a ladder**: the placed set first, the hand-held one with the station's field tapes. **An upgrade for the radio station** | Both, as a ladder |
| How video is watched and recorded | **Watch on any television; towns film (R)**. **The same, and colonists film too**: a camera upgrade on the recorder. **A screen built into the recorder** | "The same, and colonists film too. Though add the possibility for computers to do playback as well." |

### Card 4: lists

Recorded with its options in [Radio mail](radio-mail.md#lists-that-can-be-searched-ordered-and-filtered): the bar on everything on the radio station, one Filter button with tags, tick boxes that can be dragged across, and order and filters both remembered.

### Card 5: friends

| Question | Options | The owner's answer |
| --- | --- | --- |
| How far a friendship by letter may go | **Letters, gifts and visits (R)**. **The same, and romance**, by the game's own rules of attraction. **Letters and mood only** | The same, and romance |
| Who colonists may write to by themselves | **Anybody they have a reason to know (R)**. **Only people they have met**. **Anybody at a friendly town** | "Anybody in the world, really! We could even expand to making individual frenemies between or own colonists" |
| How it is switched on and off | **One for each kind (R)**, with each person's own choice. **One for everything** | One for each kind |

### Card 6: performance

| Question | Options | The owner's answer |
| --- | --- | --- |
| A setting for how busy the mail is | **Three buttons (R)**: Quiet, Normal, Lively. **Buttons, and the figures** behind an Advanced fold. **No setting** | "Three buttons and we'll determine by performance recordings I'll make whether more advanced settings for tuning are required." |
| How often a recording is asked for | **After each step (R)**. **After steps 2 and 4**. **Once, at the end** | After steps 2 and 4 |

## The four questions

| Question | Answer |
| --- | --- |
| What it lets the player do | Help a mind as they help a body, prepare on calm days for bad ones, give fast links a human use, and watch their people make friends and rivals across the world |
| What it stops them doing | Nothing |
| How it changes what they do | A breakdown is something to answer, not only to wait out. A good link, a recorder in the right room and a shelf of tapes become worth planning for |
| What outside it notices | The patient, whoever brings or records a tape, the town that answers, the far friend and their faction's goodwill, the radio log, the storyteller's pace, and the game's own relationships |

**Risk: low** [A]. What can be lost is goodwill, down to a limit the player sets (20), and a tape shelf to fire, which the shelf says. So every switch starts **on**, by the shared rule.

## How it plays

- **A letter** (2 kB) goes by anything. **A voice recording** (90 kB) just fits HF. **A video** (22 MB) needs a satellite, microwave or fast data radio [A; HF carries 120 kB at most, C].
- **The same counsellor** answers each person every time, and trust grows with each exchange. The letters quote that person's real worst memory.
- **An ordinary reply** lifts mood for 4 days. **A breakthrough** ends a breakdown at once. For somebody who is only low, it cancels their worst memory.
- **Voice and video replies are kept as tapes.** Tapes go stale when overplayed and freshen with rest. Copies share the wear.
- **A tape can be asked for ahead of time**, "for a bad day". This is the owner's point about timing: a violent breakdown is short, so what helps is material already at hand.
- **In a violent breakdown nobody has to walk in.** The tape plays on a recorder in their room, or over their own radio. Otherwise somebody takes the tape to the station first.
- **Friends write of what really happened to them**, and answer each other. The player reads along in a quiet Personal folder.
- **Frenemies** think much and little of each other at once. They tease, compete, send back each other's gifts and, when it matters, turn up.

## The rows

### A. Lists and folders (step 1)

| Row | What | Built |
| --- | --- | --- |
| CL1 | **One shared bar on every list of the radio station**: search, order with its direction, a Filter button with grouped tick boxes, and what is ticked as tags | Radio 0.219.0, Framework 0.464.0 |
| CL2 | **Order and filters remembered with the game**, for each list; a forgotten tick can never hide a row unnoticed | The same |
| CL3 | **Tick boxes on letters that can be dragged across**, with read, unread, pin, unpin and throw away for many | The same |
| CL4 | **A quiet Care folder**, with its own count; only a breakthrough or somebody getting worse tells you outside it | Radio 0.220.0, Framework 0.465.0 |
| CL5 | **Readings called back before they leave give their goodwill back**: a fault found on the way | The same |

### B. The shared correspondence (step 2, built first)

| Row | What |
| --- | --- |
| CL6 | **One thing underneath**: two people who write to each other, grow closer and remember. A counsellor is one kind, a pen pal another, a frenemy a third. In the Framework, with nothing about radio, therapy or friendship in it (`PhobosCorrespondenceDef`) |
| CL7 | **A worker for what XML cannot say**: who may be a partner, when a letter is due, what is true to write of, what an arrival does, when it ends. The shipped kinds are ordinary workers, with no private way in |
| CL8 | **Each pair is kept in the save**: who, stage, trust, the last letters, what was told already. One look a game hour, spread over the pairs |
| CL9 | **How a letter travels is asked of a carrier** (`IMailCarrier`). The Radio Framework gives one; a note between two people at one home needs none |
| CL10 | **Settings and each person's choice are made from the Def**, so a kind another mod adds gets its own switch by itself |

### C. Tapes, the shelf, the wallet and the recorder (step 2)

| Row | What |
| --- | --- |
| CL11 | **A tape is a book** [G], so it sits in the game's bookcases from the first day. One small patch so nobody reads a tape as a novel |
| CL12 | **A tape wallet holds 24 tapes in one place on any shelf**: a zip-up case with sleeves, after our manila folder. Costs nothing, names itself, can be renamed, loses nothing. One button gathers every tape for one person |
| CL13 | **A tape shelf of our own holds 240 places** on two tiles: tapes, wallets and recorded lessons only. Full of wallets it would hold 5,760 tapes |
| CL14 | **The shelf looks as full as it is**, in a few steps of fullness, never drawn spine by spine |
| CL15 | **A window to find a tape**, on shelves, wallets and the recorder, with the shared bar. Keyboard throughout |
| CL16 | **A tape in a wallet plays like any other.** Nobody takes it out first |
| CL17 | **Fire takes the shelf and all in it**, and the shelf says so |
| CL18 | **The recorder**: a small placed set that records a colonist's voice and plays any tape to the room. Runs on its own batteries, holds 4 tapes. The hand-held one comes with the station's field tapes |
| CL19 | **The camera** is one upgrade, with its part drawn on the recorder. Colonists film for each other |
| CL20 | **What counts as a screen is an XML list**: televisions, computers, comms consoles, hi-tech benches, our terminals. They must have power |
| CL21 | **Tapes wear gently**: staler with each play, fresher with rest; copies share the wear (BR30) |
| CL22 | **A tape goes to another home** by the mail, as data |

### D. Therapy by mail (step 2)

| Row | What |
| --- | --- |
| CL23 | **Therapy is the first kind of correspondence**: the counsellor, the trust and the cap are kept by it |
| CL24 | **The best reply the link carries in time**, and the player may cap it: letter, voice or video |
| CL25 | **Somebody brings it**, friends first, and it works when they finish. A person who is well reads theirs |
| CL26 | **A breakthrough** ends a breakdown at once, paced by the storyteller's kindness (`StoryKindness`): only after real losses, only where the storyteller itself eases off, never several in a row |
| CL27 | **Comas of the mind**: a catatonic breakdown can end; harmless timed comas get shorter. Organ failure, new genes and regeneration are left alone |
| CL28 | **Violent breakdowns from a distance**, by a tape already at hand, at half the chance |
| CL29 | **A dead speaker's tape** plays only on the player's order, and helps or hurts by who they were to the listener (BR26) |
| CL30 | **Therapy never uses up the eight letters a home may have under way** |

### E. By themselves (step 3)

| Row | What |
| --- | --- |
| CL31 | **People look after each other by mail**: somebody under strain writes for themself, a friend or doctor for one who has broken down, a doctor sends a patient's readings |
| CL32 | **They may spend goodwill down to a limit the player sets** (20) |
| CL33 | **Tapes play by themselves in a breakdown** |
| CL34 | **Recording in recreation time**, for a partner, parent, child or friend with no fresh tape |
| CL35 | **Each person's own choice**: follow the setting, never, or only our own people |

### F. Friends, sweethearts and frenemies (step 4)

| Row | What |
| --- | --- |
| CL36 | **Pen pals with anybody in the world**: a radio friend, a visitor, somebody they healed, family, a colonist at another home, a researcher, a stranger who answers a notice. People in hostile factions too, by way of a neutral town that talks to both |
| CL37 | **One friendship, not two**: a radio friend or caravan pen friend goes on by letter as the same person |
| CL38 | **What comes of it**: mood, small gifts, comfort after a loss, visits, an invitation, falling out, mourning. Once in a long while one asks to join |
| CL39 | **Romance by the game's own rules**, with our guard of 18 or more for both. A couple who meet by letter become the game's own lovers only when they meet in person |
| CL40 | **Frenemies between your own colonists, and anybody else.** At one home by notes, with no radio. When one is in trouble the other helps first and complains later |

### G. Open to other modders (all steps)

| Row | What |
| --- | --- |
| CL41 | **A kind of correspondence is a Def**, with a worker if it does something new |
| CL42 | **A folder, an order or a filter** can be added to a named list by one call. Built for orders and filters in step 1 |
| CL43 | **Old code as well as new**: the road letters' manners, what a town can be asked and the researchers' letters are gone through once for what is closed without a reason |
| CL44 | **A guide of its own**, `docs/modding/mail-and-data.md`, whose examples are real files a test loads |

## Starting figures

All authored by the agent [A], for the owner to revise.

| What | Figure |
| --- | --- |
| Boost by kind of reply | Letter x1, voice x1.25, **video x1.75** (a video with no screen counts as voice) |
| Mood from a reply | +2 to +6 by skill and trust, times the kind: at most about +10, for 4 days |
| Breakthrough | 3% + up to 12% for skill and trust, times the kind, + up to 15% from a kind storyteller. Never over 40% |
| Harmless comas | 10 to 25% of what is left, times the kind |
| A replayed tape, or a violent breakdown | Half the chance, times how fresh the tape is |
| Tape wear | A quarter staler each play; half of that is gone after 10 days; never worth under 20% |
| A colonist's own tape | 60% what the listener thinks of the speaker, 40% Social skill. Breakthrough at most 10% |
| Longest wait for a reply | Voice 12 h, video 24 h; double in a crisis, but never longer than the breakdown has left |
| Recorder | 25 steel, 2 components, Construction 3, the local radio research. Holds 4 tapes |
| Camera upgrade | 20 steel, 3 components, Construction 4, the software radio research |
| Tape shelf | 240 places, 2 tiles. 60 steel and 20 wood, Construction 4, the local radio research |
| Tape wallet | 24 tapes |
| Pen pals for each colonist | 2, or 3 for a sociable one. 40 in all |
| Letters between pen pals | One each way about every 6 days. The last 20 of each pair are kept; pinned ones always |
| Mood from a friend's letter | +2 to +5 for 3 days by how close they are; a frenemy's barb is -2 for a day |
| Asks to join | At most once in 60 days for the whole colony |
| Frenemies | At most one for each colonist |
| Letters colonists send by themselves | At most one an hour for each home, and one every 5 days for each person |
| The lowest goodwill they may spend down to | 20 |

## Cost

**Every line is a reading of the code or a plan, not a measurement.** The radio's rule: a design states its cost before it is built.

| Part | What it touches, and how often | What makes it run again |
| --- | --- | --- |
| **Anything not in use** | Nothing. Each part sleeps until it has something: a tape, an unread reply, a correspondence, an open window | A kind switched off runs nothing at all |
| **Lists** (built) | The rows are put in order only on a change; only rows on screen are drawn; a row's words are made once | A new row, a search, an order, a tick |
| **"Quickest answer now"** (built) | A few towns a frame, for 1.5 ms at most, only while that order is chosen and the window is open | The order chosen; an answer a game hour old |
| **Noticing a breakdown** | Only people who have a tape or an unread reply waiting, every 250 ticks. Nobody when there is none | A tape made, a reply come |
| **The hourly look** | A fixed 4 pairs each time, in turn. At each home, a few reads for each colonist, and 4 places asked about at most (built, Radio 0.224.0) | The game hour |
| **Letters' words** | Made once, when the letter is written | Never |
| **Moods** | Memories only: given once, and they end by themselves. No thought the game asks about all day | Never |
| **Shelves, rooms, links** | Searched only when a breakdown starts, a letter comes or a button is opened | Those |
| **240 tapes on one shelf** | **Nothing while they stand there**: the shelf leaves the game's round of places to haul from ([how](#what-240-loose-tapes-on-one-shelf-would-cost)). A wallet's 24 are one thing to it | The shelf's contents |
| **The shelf's picture** | A few steps of fullness | Its contents |
| **Far people kept** | A healthy far person is put to rest by the game within 15,000 ticks and then hardly looked at; one with a condition to follow is looked at every tick [G, `WorldPawns.WorldPawnsTick`]. So the caps stand | The game's own |
| **Patches** | One new patch in all, a single test of a thing's type | How often the game calls it is read first |
| **Other mods' kinds** | Each worker is timed by name in dev mode; a slow one is named once in the log | |
| **Saves** | Letters and pen pals are capped. The agent's estimate, not measured: under 2 MB more at the caps | |

**How it is kept honest:**

- **Counting tests in the gate**, with no clocks: an order is not worked out twice when nothing changed (built, in `ListViewRuleTests`); the hourly look touches no more than its fixed number; the breakdown look touches nobody with no tapes or replies; a switched-off kind runs nothing.
- **A dev action "fill to the caps"**, for a test colony: 40 pen pals, 800 letters, 240 tapes.
- **The owner's recordings after steps 2 and 4.** A constant cost found is fixed before the next step starts.

## Settings

| Setting | Default | Step | Why |
| --- | --- | --- | --- |
| **People look after each other by mail** (built, Radio 0.224.0) | On | 3 | Risk low. It is the switch of the counselling kind, made from its Def |
| **The lowest goodwill they may spend down to** (built, Radio 0.224.0) | 20, of 0, 20, 40, 60 and never any | 3 | Card 1 |
| **People make friends by letter** (built, Radio 0.225.0) | On | 4 | Card 5; made from the kind's Def |
| **People have their frenemies** (built, Radio 0.226.0) | On | 4 | Card 5; made from the kind's Def |
| **How busy the mail is** (built, Radio 0.225.0) | Normal, of Quiet, Normal, Lively | 4 | Card 6. Quiet is about half the pen pals and letters, Lively about double. **Since 0.582.0 it also holds every letter nobody asked for** (the owner's card 1 of 29 Dec 2026, [RW28](../mail-and-data/research-letters-and-payback.md#as-built)): one every 2 days, one a day or two a day at each home |
| **The most a counsellor sends back** (built, Radio 0.222.0) | A video, of A letter, Their voice, A video | 2 | Card 2: "the best the link carries in time; you can cap it" |

Step 1 added no setting. Each list's order and ticks belong to the colony and are kept in the save.

## The Care folder as built

Radio 0.220.0 with Framework 0.465.0, 5 Dec 2026; test rows 1839 and 1840. No setting is new.

- **A row of folders stands above the inbox's list**: Inbox, then Care, each with how many of its letters are still to be read. A folder is a Def in XML (`PhobosMailFolderDef`), and a kind of mail names its folder.
- **Care is quiet**: its letters light no lamp, show no letter at the side and count in no alert. They wait in the folder, which shows its own count.
- **A doctor's advice about a patient goes there.** Old advice letters move too, as a letter's folder is read from its kind.
- **Each folder has its own order and ticks**, remembered with the game under its own list name [A]. The plan said only that the bar works the same in each; one shared choice would have lost a tick on a sort of letter the other folder does not hold.
- **A letter opened from an alert or from a letter at the side changes to its folder.**
- **When the mailbox is full, read mail of a quiet folder goes first**, before the inbox's read routine letters. Unread and pinned letters stay, as everywhere.
- **Told outside the folder** [A, narrower than the plan]: advice that comes when **the patient has died, or is in danger of their life as it comes**. The plan said "since the letter was sent"; how the patient was when it was sent is not kept, and the state as it comes is what the player needs. A breakthrough comes with therapy, in step 2.
- **A sender whose mail you set to "not kept" stays not kept**, in any folder. Any other choice for a sender gives way to a quiet folder.
- **The goodwill fault** (CL5) [C]: a patient's readings to a neutral doctor took their goodwill through their own code, which the call-back knew nothing of. A piece of mail now remembers what its own kind took (`goodwillSpent`), and calling it back before it has left returns exactly that. Any kind another mod adds can use the same.
- **Cost** [C], not measured: each folder's unread count is counted with the mail's other counts, only when the mail changes. The row's words are made again only then. Nothing runs while the window is shut.

| Question | Answer |
| --- | --- |
| What it lets the player do | Keep letters about their people's health out of the way until they want them |
| What it stops them doing | Being told of each such letter. They choose when to look, unless it is grave |
| How it changes what they do | Routine care mail is read in one sitting, not letter by letter as it comes |
| What outside it notices | The alert, the lamp and the letter stack no longer show quiet mail; the mailbox's limit lets it go first |

## Tapes as built

Framework 0.466.0 with Radio 0.221.0, 5 Dec 2026; test rows 1841 to 1852. No setting is new. Step 2 became two commits, as either half could ship without the other: tapes first, then the correspondence and therapy.

- **The Framework keeps tapes; the Radio Framework records and plays them.** `Tapes/` in the Framework knows nothing of radio or therapy, so the radio station for music and talk can use it as it is.
- **Recording works at the three radio stations**, as the plan says it would until the recorder has its picture: right-click, **Record a tape for...**, an hour. It shares the recorded lesson's code, so being called away loses nothing.
- **The words are put together from what is true**: who the two are to each other, whether the speaker talks well, the home and the weather. They are kept with the tape and never made again.
- **The ways a tape takes** are a game-free rule (`TapeRouteRule`), tried in an order that keeps people away: their own room, their own radio, their radio once somebody has fetched the tape, and only then somebody going in. By itself nobody is ever sent into a violent person's room; the player's own order may, and the list says so.
- **The wallet and the manila folder share one base** (`PhobosBookHolder<T>`, `BookHolders`). The folder keeps its class, its Def and its three saved names, held by a test. The hauling work that fills folders moved to the Framework and serves both.
- **One new patch**, on the game's check for a book to read. It is put in when the first tape of a session is made or loaded, so a game with no tape in it is as the game wrote it. It refuses before the game works out a path, so it costs a search less than a book does.

**Differences from the plan, all the agent's [A]:**

- **A tape is not carried when it is played.** Whoever fetches it walks to where it is kept, and it stays there. Nothing can be lost by being called away, and it is back in its place by itself [simplification].
- **Four hours between two tapes for one person, and ten days between two by one person for the same other.** The plan's wear alone let a colony play five in an hour.
- **Only breakdowns the game says came of the person's own mood can end.** A state put on them by a psychic power, a drug or a creature is none of a voice's business.
- **The dead**: opinion 20 or more is dear, −20 or less unwelcome. Dear and lost 15 days or more ago: +5. Sooner: −6. Unwelcome: −3. Between the two, nothing. It asks first and says which is likely.
- **A tape's mood lasts three days**, a day less than a counsellor's reply will.
- **Only a colonist's home plays tapes**: nobody is played one in a caravan or on a visit.

**What it costs** [C], not measured: with no tape in the game, two counts are read every 250 ticks. With some, only those who have one made for them are looked at, in the same beat (`WatchRule`, with a counting test). A tape has no ticking of its own, and one in a wallet is not on the map at all. Shelves and rooms are searched when a button is pressed or a breakdown starts.

### What 240 loose tapes on one shelf would cost

[G], read on 5 Dec 2026 in the game's 1.7 code; nothing measured:

- **A bookcase is somewhere things are hauled from as well as to.** `ListerHaulables.HaulSourcesCheckTick` goes through up to four such places **every tick**, and asks of **every book in each** whether a better place for it exists. With few bookcases the same ones come round each tick, so 240 loose tapes would be asked about in every tick of the game.
- **A bookcase draws each book in it, every frame it is in view.**
- **So 240 loose tapes would be exactly the constant cost this design must not have.** A wallet of 24 is one book to both.

**What was first made of it** [A]: that the shelf would have to hold wallets and far fewer loose tapes. **That was wrong, and the plan's 240 stand.** Read further the same day [G]: the game's own outfit stand can say that nothing is to be hauled from it (`IHaulSource.HaulSourceEnabled`), and then `ListerHaulables.ShouldBeHaulable` refuses at its first question. And what is not in `HaulDestinationManager`'s list of such places is not gone through at all. So our shelf does both, and is drawn into the map's mesh.

### The shelf, the recorder and the camera as built

Framework 0.468.0 with Radio 0.223.0, 5 Dec 2026; test rows 1867 to 1875. No setting is new.

- **One class for the shelf and the recorder** (`Building_PhobosTapeShelf`, a `Building_Bookcase`, in the Framework). What differs is data: places, pictures, what it takes. Both Defs are the Radio Framework's, as their research is.
- **How full it looks** is a game-free rule (`TapeShelfRule.Step`): empty, then six steps, the first from one tape on. The map's mesh is made again only when the step changes.
- **Its tab** draws only the lines in sight; the game's draws them all, each frame. **Its right-click menu** leaves tapes out once there are more than 12 things on it.

**Differences from the plan, and details it left open, all the agent's [A]:**

- **Haulers never take from a shelf**, which is what makes it free. So two ways out were needed: **Take down** (in the tapes window and its own tab, as the game's bookcase does, forbidden so that it is not put straight back), and **Put in a shelf or recorder**.
- **The recorder takes nothing by itself.** The plan gave it four places; which four is the player's to say, or the place by somebody's bed fills with a stranger's tapes. Its Storage tab can be ticked to change that.
- **A new tape is laid beside the recorder**, as at a station, and hauled to where tapes are kept.
- **Taken down, more than eight loose tapes are put in wallets first**, each person's together. **Broken by a blow it does the same; burnt, everything goes** (CL17), and a message says how many.
- **The recorder's batteries never run out** [simplification]. A colony would only be asked to carry batteries about.
- **The camera's picture turns with the recorder**, so a look of an upgrade can now say that it turns.
- **Another home sends a video once it has a camera.** A town is taken to have one.
- **A room's reading bonus counts a tape shelf as a bookcase** [G]: it goes by the share of its places taken, so 240 tapes do what 10 books would. Left as the game has it.

**The QSL wall took every book**, found on the way: the bookcase it is made from names the whole category of books, and a Def's own list is added to that. Its Def now leaves the category out.

**What it costs** [C], not measured: a shelf or a recorder has no ticking of its own, is in none of the lists the game goes through by itself, and looks at one count when something is put in or taken out. Each person who looks for a book to read still goes through every bookcase's books once, ours too; a tape is refused at the first question.

| Question | Answer |
| --- | --- |
| What it lets the player do | Prepare on a calm day for a bad one, and answer a breakdown instead of waiting it out |
| What it stops them doing | Nothing. An hour of somebody's day is the price |
| How it changes what they do | Who wears a radio, and where tapes are kept, comes to matter. A friendship is worth something at the worst moment |
| What outside it notices | The breakdown itself, the listener's mood, the radio log, the mail between homes, the haulers |

## The shared correspondence as built

Framework 0.467.0, 5 Dec 2026. It is the part of CL6 to CL10 that therapy stands on, and no more: what only pen pals and frenemies need is built with them, in steps 3 and 4, when there is something to try it on [A].

- **A kind is a Def** (`PhobosCorrespondenceDef`) with a worker. The Def says how many pairs there may be, how much closer one exchange brings two people, and the stages of trust by name. Nothing in it is about radio, therapy or friendship.
- **A pair** is one of the colony's people and somebody else: their trust (0 to 1), how often they have exchanged something, when it began and was last used, when it is next due, what was told already, and a line of data for the kind's own use. All of it is saved.
- **It ends** when either has died, or the colony's one has left, or the worker says so. A far person can be kept alive by the game for as long as the pair lasts, and is let go with it.
- **A worker that throws** is named once in the log, and its kind is left alone for the rest of the session. The other kinds go on.
- **Cost** [C], not measured: one look each game hour, at four pairs in turn, however many there are (`CorrespondenceRule.Turn`, with a counting test). With no pairs, it is a count.

**Left for steps 3 and 4** [A]: who may be somebody's partner (`Partners`), who begins by themself, the settings and each person's choice made from the Defs (CL10), the carrier (CL9), and the last letters of each pair (part of CL8; the mail keeps a counsellor's answers until then).

## Therapy as built

Radio 0.222.0 with Framework 0.467.0, 5 Dec 2026; test rows 1853 to 1866. One setting is new: **The most a counsellor sends back**.

### Who writes, and who answers

- **Four kinds of mail**: somebody's troubles, and a tape for a bad day, each to a town and to another home. A fifth sends a tape with pictures to another home.
- **Free colonists at that home**, babies left out, the worst off first: broken down, unconscious, low, well enough. Each has at most one open at a time, and that is its whole limit: it never uses one of the eight letters a home may have under way (CL30).
- **What they wrote is kept as it was when it was sent** [A]: how they were, and the memory that weighed most. So an answer never speaks of something that came after it was asked.
- **The terms are those of a call to that faction's doctor** [A], from one place for both (`MailedHelpTerms`): nothing from an ally, goodwill from others, nothing at all from a hostile one. What was paid comes back when a piece is called back before it has left.
- **The same counsellor each time.** Each faction has one, apart from its doctor and its mechanic, with Social at that faction's level. At another home it is whoever talks best, with Social 4 or more [A], and the same one again while they are there. If nobody there can answer by then, what comes back says so.

### What comes back

- **The form is chosen as the answer is written** (`TherapyFormRule`): a video if it would be here within 24 hours, else a voice within 12, else a letter. In a breakdown both may take twice as long, and never longer than the breakdown has left. A way whose time is not known counts as none.
- **The setting is the most, and a tape for a bad day is always at least a voice** [A], as a letter could not be played.
- **Another home sends at most a voice** until there is a camera (CL19).
- **An answer about somebody broken down is written within 1 to 3 hours**, before all the others [A].
- **It goes to Care.** It is told outside the folder when the patient has broken down as it comes, or has died [A].
- **A voice or a video becomes a tape beside the station.** It is kept as any other.

### How it reaches them (CL25)

| Who | How |
| --- | --- |
| Somebody well | They go themself, as the game's own patient work, but never in great danger |
| Broken down, unconscious, or in bed for their health, with a tape that can reach them | It starts by itself, in their room or over the radio they wear, or somebody takes it to a station |
| The same, with a letter, or with nothing to play the tape on | Somebody fetches the page and **reads the words out to them** [A] |
| Somebody violent | **Nobody goes near.** Only a tape from a distance, with no more than half the chance |

- **Friends at once, whether they are doctors or haulers; other doctors after an hour** [A].
- **Whoever reads follows a patient who wanders**, and goes on from where it stopped when they are called away. Nobody is booked by it, so the patient can be tended meanwhile.
- **An answer waits for 15 days** [A], and the words of a burnt tape can still be read out.
- **The voice of a counsellor who has died only comforts or hurts**, as any other (CL29).

### What it is worth

All authored [A], none of it a model of any treatment. They stand in `TherapyRule`, with tests.

| What | Figure |
| --- | --- |
| How good a counsellor is to this patient | 70% their Social, 30% trust. Each exchange adds a tenth of the trust there can be |
| Kind | Letter ×1, voice ×1.25, video ×1.75 with a screen |
| Mood | +2 to +6, times the kind, for 4 days. A tape's freshness counts |
| Words that get through | 3% to 15%, times the kind, and up to 15% more from a kind storyteller; never over 40%. Half for words heard before, or for somebody violent |
| A harmless coma | 10 to 25% of what is left, times the kind |

- **A breakdown ends at once**, and the game gives the calm it gives after any. For somebody who is only low, **their worst memory goes**, never one the game holds for good.
- **The storyteller's kindness** (`StoryKindness`, CL26) is the twin of `StoryMercy`: there only after real losses, only where that storyteller eases off themself, and never twice within the days they leave between two threats. One roll decides, and the kindness counts as spent only where it made the difference. No storyteller is named, and where nothing is known of one, nothing is added.

### The letters

The game's grammar puts them together from `PhobosRadio_CounselWords`, with each patient's own worst memory in the game's words for it, how it was with them, how well the two know each other, and how skilled the writer is. `tests/test_care_letters.py` writes every state, sort and stage, and refuses one with a gap in it. **All the words are agent-authored and wait for the owner's review**, and none of them is advice for anybody's own life.

### What it costs

[C], not measured. With no answer waiting it is a count every 1,000 ticks, and a count when somebody looks for patient, doctor or hauling work. With some, only those few are looked at. Writing an answer costs two estimates of its way and one run of the grammar. No patch was added.

| Question | Answer |
| --- | --- |
| What it lets the player do | Answer a breakdown or a black week instead of waiting it out, and have somebody far away who knows one of their people |
| What it stops them doing | Nothing |
| How it changes what they do | A fast link to a good town is worth something to a mind, not only to trade. Whoever talks well matters at the other home too |
| What outside it notices | The breakdown, the mood, the coma, the town's goodwill, the Care folder, the radio log, doctors and haulers, the storyteller's pace |

**Differences from the plan** [A]: therapy's worker is an ordinary kind of mail with the correspondence beneath it, so there is no `TherapyCorrespondence.cs`; the words are read out where there is nothing to play a tape on; and somebody with patient work switched off does not go for their own answer.

## By themselves as built

Framework 0.469.0 with Radio 0.224.0, 5 Dec 2026; test rows 1876 to 1880 and 1883 to 1887. Two settings are new: **People look after each other by mail**, on, and **The lowest goodwill they may spend down to**, 20.

### The shared half (CL10, CL35)

- **A kind says in its Def that people take it up by themselves** (`byThemselves`), with its switch's label and tip and whether it starts on. From that alone it gets a switch, a column in the window of who writes, and its worker's `Look` at each home, once a game hour, only while it is on.
- **The switches are kept by the Framework**, for every mod's kinds in one place, and **shown with the radio's mail settings** where the radio is there [A]. Without it they stand on the Framework's own page.
- **Each person's choice** is saved, and only where it differs: as in the settings, only to our own people, never. It holds for what they do and for what is done for them [A].
- **The window says what each kind is doing at that home**, or what keeps it from doing anything (`Doing`). So a feature that acts by itself never fails without a word.

### Who writes (CL31)

- **The hour's look finds the one person most in need** [A]: a breakdown, then a patient in danger, then somebody low. It picks where to, and leaves a letter **to be written**. Somebody then sits down at a station for half an hour and writes it, and it goes as the same mail the player sends, on the same terms.
- **At most one waits at each home**, so at most one is written an hour. It is dropped when it is needed no more, and after 8 hours [A].
- **Low** is under the game's own line for a small breakdown, and not on the way back over it. **In danger** is an illness their body is losing to, or any other condition that threatens life now; never wounds or lost blood, which a letter is too slow for [A].
- **Five days between two letters for one person**, counted apart for a mind and a body, whoever sent the last [A]. One called back counts too.
- **Not asked for**: a tape for a bad day, and a letter about somebody in a harmless coma. Those stay the player's.

### Where to, and what it costs (CL32)

- **Whoever has answered this person before**, then another home of ours, then allies, then others; the nearest first (`CareMailRule.Order`).
- **Whether mail gets there is the one dear question**, so four places at most are asked about in a look. Where none of the four can be reached, the next four have their turn an hour later. A world here has about 465 towns.
- **Goodwill** is spent only where it stays at the chosen limit or above. Allies and our own homes ask nothing.

### Tapes (CL33, CL34)

- **As somebody breaks down**, the freshest tape made for them that they have not heard plays at once, where it can reach them. Otherwise it waits as work: for any doctor, and for friends who haul. Looked at again each hour while the breakdown lasts, as they may hear another after four hours.
- **Never by itself**: a dead person's voice; somebody the listener does not care for; a tape worth under half, which is left to rest [A]; and no way that takes anybody near a violent person.
- **Recording in recreation time** for a partner, then family, then friends, only for somebody with **no fresh tape from anybody** [A]. So each person ends up with one or two, and a shelf does not fill by itself. It counts as social recreation.

### What it costs to run

[C], not measured.

| When | What |
| --- | --- |
| **Each tick** | One modulo, as before |
| **Each game hour, for each home, switched on** | A few reads for each colonist |
| **Only where somebody needs a letter** | The towns put in order once, each faction's terms asked once, and four estimates at most |
| **Somebody looks for work** | A count of nought, where nothing waits |
| **Somebody looks for recreation** | Who is here, and the tapes there are, only where somebody dear is here |
| **Switched off** | Nothing at all |

Counting tests: `ALookAsksAboutAFewPlaces_HoweverManyThereAre_AndComesToAllInTurn` and `AnHoursLookTouchesNoMoreThanItsFew_HoweverManyThereAre`.

| Question | Answer |
| --- | --- |
| What it lets the player do | Leave a hard week to the people living it, and see that they do |
| What it stops them doing | Nothing. Any part of it is turned off for one person, or for all |
| How it changes what they do | Friends are worth something beyond their own mood, and so is a station with a chair, a recorder in a bedroom, and goodwill kept above a limit |
| What outside it notices | Whoever writes, records or reads; the town's goodwill; the Care folder; the radio log |

**Differences from the plan** [A]: it is the worker's `Look` at a home, and not its `Due` for a pair, as somebody who has never written has no pair; and a letter is **written by somebody at a desk**, not sent by itself.

## Friends and sweethearts as built

Framework 0.470.0 with Radio 0.225.0, 5 Dec 2026; test rows 1888 to 1900. Two settings are new: **People make friends by letter**, on, and **How busy the mail is**, Normal.

### How a letter goes (CL9)

- **A carrier is asked, never the radio** (`IMailCarrier`, `MailCarriers`). The Framework has one for two people at the same home. The radio's (`RadioCarrier`) sends by whatever carries mail: between two of our homes, or by way of the friend's own town, else of one at war with neither. It asks three towns at most.
- **One letter between two people at a time, and whose turn it is, is saved**, so nothing is written twice. What has not arrived after 20 days is given up and written again [A].
- **At most 12 letters of this sort are under way at a home**, both ways together. The rest wait to be written [A].

### Who writes to whom (CL36, CL37)

- **Once an hour each home may have one look**, by chance, so that each person with room for a friend looks about once in 20 days [A]. Whom they know comes first: a radio friend or a caravan's, then family, lovers, people who were here, and those dear to them at another home. 15 in 100 look for a stranger all the same [A].
- **A stranger is one of the game's own people** where the world holds one that fits, and is made only where it holds none. People of hostile factions answer a quarter as often [A].
- **Young people write only to the young they know, or to family** [A]. Under 18, nobody writes to a stranger. Counsellors and faction leaders are nobody's pen pal [A].
- **One friendship, not two.** `RadioFriends` and `RadioPenFriends` keep their own saved data. An hour's talk is worth a little trust, a letter is worth an hour's talk, and whoever calls a faction by radio asks for the friend they write to first.

### What they write

- **The colony's one writes by hand, in recreation time**, half an hour at a desk. What about: a loss first, then the last thing the game's own tales remember them by within 20 days that was not written of yet, then nothing much. Twenty topics stand in XML.
- **The friend answers what was told.** Both letters come as one message.
- **The words** are one pack in XML, agent-authored, for the owner's review. `tests/test_pen_letters.py` puts every state together.

### What comes of it (CL38)

| What | Figure [A] |
| --- | --- |
| Mood from a letter | +2, +3, +4, +5 by closeness, +6 from a sweetheart, 3 days; two letters at once at most |
| What the two think of each other | +12 a letter, 45 at most, and a point goes each day |
| Chance in one letter | Gift 12%, invitation 8%, visit 7%, asks to join 8%, quarrel 4% for two who get on neither well nor badly. The rest are only letters |
| The least days between | Gifts 20, visits or invitations 30, somebody asking to join 60 for the whole colony |
| Who may visit | Within 60 tiles by land, a faction not at war with you |
| After a quarrel | Mood -3, opinion -15 for 20 days. The next letter makes up or ends it, by how the two get on |

- **A visit is put off** while there is danger or weather that could harm them, and dropped after 15 days.
- **A yes to somebody who asks to join needs no letter of its own.** A no brings one sad letter, and they do not ask again. No answer in 15 days is a no.
- **Two who live at one home for 5 days stop writing**, quietly. **Stop their letters** is a button, and those two do not begin again.

### Love (CL39)

- **Our own rule is asked first, in one place** (`PenPalRule.MayLove`): both 18 or more, and neither is a counsellor of the other or of any faction. Then the game's own: attraction, traits, beliefs, blood.
- **From friends on, each answer may bring them a step closer**, by the game's own chance, the smaller of the two ways. Two steps, and they are sweethearts on paper.
- **They become the game's lovers only when they meet.** They are asked again then, as a letter may be a month old.
- **Somebody with a partner** falls for nobody else by letter, unless their beliefs allow it [A].

### What it costs to run

[C], not measured.

| When | What |
| --- | --- |
| **Each tick** | Nothing |
| **Each game hour** | Four pairs, in turn; for each home a few reads for each pair, and the colonists counted who have room |
| **About once in 20 days for each colonist with room** | One search for somebody to write to |
| **Somebody looks for recreation** | A walk over the pairs, at most 40, and one look at the way where it is their turn. Where nothing would take it, that is not asked again for six hours |
| **A letter** | One run of the grammar, one walk over the game's tales, three towns at most |
| **Moods and opinions** | Memories, which end by themselves |
| **Far people** | At most 40 kept by the game. Each is let go when it ends |
| **Switched off** | Nobody looks and nobody writes. What was agreed before, such as a visit, still happens |

Dev action **Friends by letter: fill to the caps**, for a recording at the worst case.

| Question | Answer |
| --- | --- |
| What it lets the player do | Follow their people's own lives, and bring home somebody who is already loved there |
| What it stops them doing | Nothing |
| How it changes what they do | A caravan has a reason to pass one town and not another, and a neutral town between two enemies is worth keeping |
| What outside it notices | Moods and opinions, the friend's own person in the world, caravans, guests, the colony's numbers, the radio log |

**Differences from the plan** [A]: lively or quiet changes how many friends there are and how often people look for one, not how fast a letter is answered, as half the friends are half the letters already.

## Frenemies as built

Radio 0.226.0, 5 Dec 2026; test rows 1901 to 1909. One setting is new: **People have their frenemies**, on. Every figure is authored by the agent [A], for the owner to revise.

### Who (CL40)

- **The game's own opinion, the good and the bad apart** (`Frenemies.RegardOf`): what each social thought and each relation adds or takes. Two who are nothing to each other and two who think much of both have the same sum, so the sum alone cannot tell.
- **At least 10 good and 10 bad, from both**, and neither's sum at -30 or less. Never a couple. The young only with the young, which is our own rule of 18 again.
- **One look an hour for each home**: one colonist by chance, compared with at most 8 others. One frenemy each, 20 pairs in all.
- **Somebody far away** becomes one in one way only: a friendship by letter that is over goes on as this, at 50 in 100, where the two were at least friends. Nobody begins with a stranger.

### The notes

| Kind | When | Mood of whoever reads it, 1 day |
| --- | --- | --- |
| **Barb** | What is left when it is none of the others | -2, and an opinion of -6 for 12 days |
| **Good** | 15 in 100 of the rest, and 3 more for each level of Social | +2, for both |
| **Dare** | 15 in 100 | +1 |
| **Kind** | Up to 40 in 100, by how much of what they think is good | +3 |
| **Grumble** | After they have carried the other to a bed | +3 |
| **Thanks** | The answer to a grumble, always | +3 |

- **At one home a note is left by hand**: no walk, no desk and no radio, when both are awake and able. The social log has it. The next is 2 to 4 days later.
- **Apart, it goes as a friend's letter does**, by the same carriers and at the same pace.
- **What it is about** is what the reader has done of late, from the game's own tales, or nothing in particular.
- **The words are one pack in XML**, and `tests/test_frenemy_notes.py` puts every state together.

### When one is in trouble

- **They fetch the other** (`WorkGiver_PhobosFrenemyRescue`): the game's own rescue on its own terms, as an emergency, under Hauling. Doctors already rescue as their own work, and this is for everybody else.
- **The complaint follows the game's own memory of being rescued**, so it comes whoever gave the order. Once in two days at most.
- **For care letters and tapes a frenemy counts as a friend** (`Frenemies.CaresFor`, one place, asked by the three that asked for friends before).

### What becomes of them

After 6 notes: **friends** where each has a sum of 40, or at least 10 good with no more than 5 bad left; **enemies** where both sums are -30 or less. Friends who live apart go on as friends by letter. **A death** leaves the other with -7 for 15 days, and it counts as a loss when somebody asks what weighs on them.

### What it costs to run

[C], not measured.

| When | What |
| --- | --- |
| **Each tick** | Nothing |
| **Each game hour, for each home** | One colonist's opinions of at most 8 others, and theirs of them. For each pair there, a walk over two people's memories |
| **A note** | One run of the grammar and one walk over the game's tales, about every 3 days for each pair |
| **Somebody looks for work while one of ours lies hurt out of bed** | A walk over the pairs. The game asks first whether anybody lies so at all |
| **Switched off** | Nobody looks and nobody writes |

| Question | Answer |
| --- | --- |
| What it lets the player do | See two people who quarrel as more than a number, and count on them when it matters |
| What it stops them doing | Nothing |
| How it changes what they do | Two who get on badly are not always worth keeping apart |
| What outside it notices | Moods and opinions, the social log, the game's rescue, care letters and tapes |

**Differences from the plan** [A]: they do not send back each other's gifts, as frenemies give none; the complaint stands in its place.

## Open to others as built

Framework 0.471.0 and Radio 0.227.0, 5 Dec 2026; test rows 1910 to 1912. No setting is new. What stays closed, and the two figures for a slow worker, are the agent's choice [A].

### What somebody can add, and how (CL41 to CL43)

| They want to add | By | Built in |
| --- | --- | --- |
| A kind of correspondence, or of friends and frenemies | A Def; a worker for whom, or for something new | Framework 0.467.0 to 0.470.0, Radio 0.225.0 and 0.226.0 |
| A letter the world writes | `WorldLetterDef`, as before. **The tools its worker needs were closed, and are open now** | Radio 0.227.0 |
| A button under somebody else's letters | `PhobosMailButtonDef` and `PhobosMailButton` | Framework 0.471.0 |
| A folder; an order or a filter for a list | `PhobosMailFolderDef`; `PhobosLists` | Framework 0.464.0 and 0.465.0 |
| A tape, a player, a screen | Their Defs and extensions | Framework 0.466.0 |
| A way for letters to travel | `IMailCarrier` | Framework 0.470.0 |
| A manner of writing, with code | A class from `LetterMannerDef` or `JointMannerDef` | Radio 0.227.0 |
| A kind of mail like one of ours | A class from our worker: 23 of them are no longer sealed | Radio 0.227.0 |

**How old code was gone through (CL43)**: our own workers were copied into a project outside the mod and compiled. What they could not reach was opened, or stays closed for a reason:

| Still closed | Why |
| --- | --- |
| The inner steps of friends by letter and of frenemies | The order of the steps is what holds the limits (18 or more, never a counsellor, the caps). A kind changes its figures and its `Partners` |
| `Answered` of prices, news, leads and the week of HF, `Checked` and `Lesson` of joint research, the echo | Each is the last step of one letter of ours, and no help to another |

### A fault in somebody's worker

- **`OthersCode` is the one place that asks a Def's worker** in the mail (`Rules/AskedCodeRule.cs`, tested without the game). One that throws is named once with its mod and rests until a save is loaded. Before this, a fault in one letter of the world's stopped all of them, each hour, with a red line each time [C].
- **A slow one is named once**: 5 ms or more, three times, in dev mode only. It goes on.

### The example mod (CL44)

`examples/DthorgaMailExample`. **The gate builds it against our two mods as they are now**, so a change that would break other people's code fails there first. `tests/test_mail_example.py` holds every marked example in the guide to its file word for word, and checks its names, classes, texts and words.

### What it costs to run

[C], not measured.

| When | What |
| --- | --- |
| **Each tick** | Nothing |
| **Each call to a worker** | One look into a set that is empty, and in dev mode the clock twice |
| **A letter is opened** | A walk over the added buttons, of which the mods shipped here have none |

| Question | Answer |
| --- | --- |
| What it lets the player do | Have more kinds of letters and friends, from anybody's mod |
| What it stops them doing | Nothing |
| How it changes what they do | Not at all, by itself |
| What outside it notices | The log, where a mod has a fault |

## Pictures

**Seven were bought on 5 Dec 2026, one try of each, for US$0.38**, after the owner's card "Buy all 8, one try (Recommended)" (about US$0.50, never over 1.20). Offered beside it: the three sides of the shelf first, two tries each, or no pictures yet. They are the shelf from its front, back and end, the recorder, the camera, the wallet and a cassette. **The eighth, a tape's spine, was drawn by script for nothing** [A], and so are the rows of spines on the shelf and the tape and the wallet as they stand in a bookcase.

`assets/phobos-framework/compose_tapes.py` cuts them out and puts them together. The requests are `assets/phobos-framework/requests/tapes-paid.json` and `tapes-2-paid.json`. **The owner picked all seven** on the Companion's Picks page (5 Dec 2026). The favourite star of step 1 is drawn in code and needs none.

## Limits and unknowns

- **That 240 loose tapes cost nothing while they stand is read in the game's code, not measured.** The dev action **Tapes: fill to 240** fills a shelf for a recording.
- **The game's romance check can be asked for two who have never met** [G, `InteractionWorker_RomanceAttempt.SuccessChance`, `RelationsUtility.RomanceEligible`]. It allows love from 16; ours asks 18 first.
- **A hostile faction's person reached by a neutral town** needs a town that talks to both. Where there is none, such a pen pal cannot begin.
- **No source on therapy by letter was read.** The figures are for play, not a model of any real treatment.

## Links with other records

- **[Mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X10: therapy by mail noted in the patient's chart, and the pages a patient allows sent to a far therapist.
- **[Mail that answers back](radio-mail-answers.md#b-answer-becomes-a-reply)** (7 Dec 2026, design only): trust between this home and a town's voice, and between two of our homes, would be built on the shared correspondence here, with a place as one end (MA14, MA15); and a picture of who writes to whom (MA58 to MA62).
- **[Radio mail](radio-mail.md)**: the inbox, the mail's roads and the lists this builds on. Its section on lists holds step 1 as built.
- **[A radio station for music and talk](../radio/radio-broadcast-station.md)**: tapes, the archive, wear and copies (BR25 to BR27, BR30, BR31) are built here first, in the Framework, for the station to use.
- **[A laptop, a pocket terminal and a phone](../mail-and-data/remote-mail-and-data.md#a-laptop-a-pocket-terminal-and-a-mobile-phone-4-dec-2026)** (design only): a screen for video by data alone (CL20).
- **[Radio advice and relays](../radio/radio-advice-and-relays.md#relays)**: a reply's kind depends on the link, so a relay that brings a fast link to a far home is what brings it video. Nothing new is asked of relays.

## Who chose what

- **[O]** Therapy by mail, a folder, colonists by themselves behind a setting; the answers to the six cards; tapes from the station's design; a recorder; a shelf of far higher capacity and the wallet; lists across the station; friends, romance, anybody in the world, frenemies; open to other modders for old and new code; performance at every step; three buttons; recordings after steps 2 and 4.
- **[A]** Every row, figure, size and default; the four steps and their order; the shared correspondence as one thing underneath; the guard of 18; how each part is kept cheap; the names in code.

## Sources

No source outside the game and our own code was read for this record. Read on 4 and 5 Dec 2026, by `scripts/query-code.py` and `scripts/query-patches.py`:

- **[G] The game's code** (Ludeon Studios, RimWorld 1.7): `Widgets.Checkbox` and its painting, read; `WorldPawns.WorldPawnsTick`, read; `JobDriver_VisitSickPawn`, read for its chair and facing; the catatonic breakdown, read as far as that it only adds a condition. `RelationsUtility.RomanceEligible` is named from memory and not read yet.
- **[G] For tapes**, read on 5 Dec 2026: `Book`, `Building_Bookcase`, `BookUtility.IsValidBook` and its callers, `ListerHaulables.HaulSourcesCheckTick`, `MentalState` (`causedByMood`, `RecoverFromState`) and `HediffComp_Disappears`.
- **[G] For the shelf**, read on 5 Dec 2026: `ListerHaulables` and `HaulDestinationManager` whole, `Building_OutfitStand` as far as how it refuses haulers, `ITab_ContentsBooks`, `RoomStatWorker_ReadingBonus` and `Graphic_Multi.Init`.
- **[G] For therapy**, read on 5 Dec 2026: `JobGiver_Work` as far as how it asks a work giver with no thing of its own, `MentalState.RecoverFromState`, `Thought_Memory.permanent`, and the thoughts on the game's `PawnRelationDef`s.
- **[C] Our code**: `MailedAdvice`, `SatelliteMail`, `PhobosMail`, `MailboxRule`, `PaperFolder`, `JointPapers`, `RadioFriends`, `RadioPenFriends`, `PeopleMet`, `HfMail`, read where this record names them.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026): "How busy the mail is" is the one budget for all mail nobody asked for since 0.582.0 (RW28); a post day (RW36) would be a choice within it.

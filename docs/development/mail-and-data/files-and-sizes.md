# Files and their sizes

**Status (1 Jan 2027):** designed from the owner's cards of 1 Jan 2027, all six slices with their go and none built yet. Two sessions may build side by side: `df-s1` to `df-s3` (mail) and `df-s4` to `df-s6` (computers). The last asks its own cards first. The slices are in `config/designs/df.json`.

**In one line:** everything that is data says how big it is, a letter weighs what it holds, you choose how good a copy to send, and a home's files are things you can see, keep, copy and lose.

- **Mods**: D'thorga Signals and Society (mail, pictures, recordings), D'thorga Framework (the computers kit's store and files), D'thorga Industry (survey sheets).
- **Marks**: [O] the owner's choice, [A] an agent's figure or choice, for the owner to revise.

## What is wrong today

The owner, 1 Jan 2027, with a picture of the mail window: "there's not many places where the size of the email, for instance, is mentioned. I want things like file sizes to be more important to the gameplay and just sizes, files, and data in general to be more prominent and part of realism in general."

- **Sizes already decide a great deal**: how long a piece takes, whether HF will carry it, whether a satellite has room, and what a home's store holds.
- **They are hardly ever shown.** What is under way says "at 48 kbit/s" and never of how much. The inbox can be sorted by size, and shows none.
- **No page lists a home's files.**
- **Every letter weighs a flat 2 kB**, whatever it says.
- **A 500 GB disk never fills** with such letters.

## The owner's cards (1 Jan 2027)

| Question | Chosen [O] | Also offered |
| --- | --- | --- |
| What sizes and files should do in play | **All four**: a Files window for each home; choose the quality before you send; copies and backups; letters weigh what they hold | Each was a separate choice |
| What should make storage matter | **Big things worth recording**: sizes stay true, and what fills disks is what you choose to keep, each useful while you keep it | Smaller disks; leave storage roomy |

**Earlier answers that still hold**: with no store, everything works as today (a station with a small memory that fills was offered and not chosen); a full store does what its setting says; a failed disk loses its files; never a second routing or bandwidth model.

## Rows

| Row | What | Whose |
| --- | --- | --- |
| DF1 | **Every row that stands for data says its size**: inbox, under way, sent, standing orders, waiting to print, mailbags, tapes, recon pictures, intercept logs, survey sheets, the station's own line, and the mail map's tips | [O] |
| DF2 | **A piece that is crossing says how much is across**: "6.2 of 14.5 kB across, at 48 kbit/s". By steps, it is the step it is on | [O] |
| DF3 | **The long part of a wait is named.** A survey sheet crosses in seconds and the town takes four hours over it, so the row says both, and nobody blames the radio | [A] |
| DF4 | **"By in steps" is put right**, and its relatives: "by no satellite yet", "by by hand", and a list of places after "by" | [A] |
| DF5 | **A letter weighs its real words**: each character, a small heading, and whatever is attached at its own size. The figure a Def gives is the guess used before it is written. Letters already sent keep theirs | [O] |
| DF6 | **Quality: small, normal or full**, for pictures, voice, video and survey sheets. Normal is today's size and worth, so nothing changes until you choose. Small gets through a slow link tonight and does less; full waits for a fast one and does more. Each choice shows its size, the way it would go and when it would be there. The last choice for each kind is remembered | [O], figures [A] |
| DF7 | **The Files window**, one for each home: name, kind, size, age, which disk, how many copies. Put in order by any of them; print, delete, keep for good, copy. A bar shows what takes the room, by kind. Opened from the store, the station and the mail window | [O] |
| DF8 | **A warning before the store is full**, with about how many days are left at the pace of the last ten. Silent while there is room | [O] |
| DF9 | **Kinds of file are open to any mod**, as Defs in place of a closed list: genome files (GN17), a patient's chart (RMD13) and codes (SI7) all wait for it | [A] |
| DF10 | **Copies** (CK16, CK18): on a second rack, on a tape, or at another home. Chosen by kind or file by file, and kept up to date at the link's real speed. After a loss the nearest copy comes back by itself, in its own time. A tape is a thing: it can be carried, stolen or burnt | [O] |
| DF11 | **Big things worth recording**, each with its true size and a use while it is kept. The choices are below, for cards | [O] |
| DF12 | **A size in terabytes** reads as one | [A] |

### What could be recorded (DF11), for the owner's cards

| Recording | True size | What keeping it does |
| --- | --- | --- |
| **The raw picture** a satellite took, before it is made small to send | Gigabytes | A better reader, or a later discovery, reads it again and finds more |
| **Radio spectrum**, as a software radio hears it | 4 MB a second for a width of 1 MHz at 16 bits, about 14 GB an hour | Go back and find the call nobody heard |
| **Radar**, hour by hour | [A] some GB a day | Where the last raid came from, and which way they always come |
| **A scan of a patient** | Hundreds of MB | A doctor who can compare two sees what has changed |
| **The data behind research** | [A] tens of GB a project | A little help with the next project of its kind; worth something to a partner |

## The four questions

- **Where does the player see it?** On every row that is data, in the Files window, and in the choice before sending.
- **What do they do about it?** Send small tonight or full tomorrow; keep, copy or delete; build a larger store because they want what it holds.
- **What does it cost?** Time on the link, room on a disk, a tape, a second rack.
- **What if they never open it?** Mail goes as it does today, and nothing is lost that is not lost now.

## What it costs to run

- **A size on a row** is a figure already held. It is put into words when the row is, never each frame.
- **A letter's weight** is counted once, as it is written.
- **The Files window** lists files while it is open, and again only when the store changed.
- **The warning** reads the sum the store already makes every 250 ticks.
- **Copies** go through the store's own look: no second clock.
- **A recording** is one record with a size that grows, never a stream kept in the save.

## For another game

Sizes in words, a letter's weight, the three qualities, the days left and where copies lie are sums with no game in them, in `Rules/`. A next game gives its own links and its own disks.

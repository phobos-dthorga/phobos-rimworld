# One notice layer for all (13 Dec 2026)

**Status (30 Dec 2026):** built; other systems join it as they are touched. **Built:** the layer, its kinds, the quiet line, the
Senders page by system, gathered notices, and reports that keep their latest 50 (NT1 to NT5, NT7, NT8). **Still going:** each
system's old letters and messages move when a session next works on it (NT6). **Not built:** a report counting those left.

The owner asked for it on the card about how a finished computer job tells the colony: "We could maybe do something similar to the Mail &
Data here in terms of message priorities and perhaps further, unify this kind of thing into one sort of framework." Their following cards
chose the widest of three: **one notice layer for all**, with its own record first.

## Why

Our mods tell the player that something happened in four ways, each chosen by hand at each place in the code: the game's letters (about
145 places), the game's messages at the top of the screen (919 places, most of them replies to a click such as "needs fuel"), our 22
standing alerts, and the mail (45 places), which alone lets the player say how loud each sender is. A busy colony therefore gets letters it
cannot quieten, and two systems can tell of the same kind of thing in two different ways.

The mail already had what a layer needs: four grades (Routine, Priority, Immediate, Flash), five ways to tell (opens by itself, a letter,
the lamp, the inbox only, not kept), a choice of those for each sender on the mailbox's Senders page, the colony's own places as senders,
and quiet folders. So the layer is built under it, and the mail keeps what is kept.

## The rows

| Row | What | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- |
| NT1 | **A kind of notice is a Def** (`PhobosNoticeKindDef`): its words, the system it belongs to (`groupLabel`, such as "computers"), its grade, how it tells until the player chooses (`telling`, or as its grade says), whether it is kept, and whether its line is bad news. Another mod adds its own kinds in XML | **Lets** every system say what kind of thing happened, once. **Noticed by**: the Senders page | A Def lookup | None |
| NT2 | **The mail keeps them.** Each kind is a sender of the colony's own, with its row on the Senders page from the game's start, so the player chooses how loud it is before the first one comes. A kept notice waits in a quiet **reports** folder, its line as the subject | **Lets** the player quieten one kind without losing the rest. **Changes** the Senders page into the one place for loudness. **Noticed by**: the Senders page, the reports folder | A look over the senders when one is sent | Low: a new folder and rows in the mailbox |
| NT3 | **A quiet line** (`Message`): a new way to tell, for mail and notices alike: a line at the top of the screen that does not pause the game, and the message waits in the mail with no lamp. A routine notice tells this way until the player chooses; a Priority one comes as a letter, Immediate and Flash open by themselves, as mail does | **Lets** routine news be seen without a stack of letters. **Noticed by**: the top of the screen | None | None |
| NT4 | **Grouped by system** on the Senders page: a "the colony's own reports, by system" filter, and each row says its system and, under the mouse, what the kind is | **Lets** the player find "computers" among a hundred correspondents. **Noticed by**: the Senders page | None | None |
| NT5 | **What counts** [O]: event letters and messages, things that happened. A reply to a click stays as it is, and so do the standing alerts | **Stops** a silenced reply hiding why nothing happened | None | None |
| NT6 | **The pace** [O]: the computers kit's notices now; every other system's the next time a session works on it, so nothing is churned for its own sake. The shared model's message and letter effects take a `notice` (Framework 0.646.0), so a machine's stages move by XML alone | **Changes** nothing for a system until it is moved. **Noticed by**: each system's changelog | None | None |
| NT7 | **A gathered notice** (built, Framework 0.978.0, `PhobosNotices.Gathered`; SI61 of [signals intelligence](../signals-and-defence/signals-intelligence.md), slice `si-nf-s1`): one headline, a line for each thing it tells of, and several places to jump to, sent as one quiet line and kept as one report. Any system may send one; the recon report is its first user | **Lets** a system that reads many things at once tell them together. **Stops** one batch of work filling the top of the screen and the reports folder. **Changes** what silence means for such a kind: no line now means nothing changed. **Noticed by**: the player alone | Nothing between notices | None |
| NT8 | **Reports keep the latest 50 of each kind** [O, 29 Dec 2026; the 50 is the agent's figure] (built, Framework 0.978.0, `NoticeRule.KeptOfAKind`; SI63, the same slice): an older report of a kind goes by itself, read or not; a pinned one stays. Letters are kept as before | **Lets** the mailbox go on taking letters whatever one kind of report does. **Stops** unread reports filling the box, as 850 recon work-ups did in the owner's save. **Changes** the rule that unread mail never goes, for reports only. **Noticed by**: the player, told once in a message the first time old ones go | One count when a report arrives | Removes mail by itself: medium. A constant, with no setting unless the owner asks for one |

## The owner's cards of 13 Dec 2026

Each card as put: the chosen option first, then the others.

| Card | Chosen | Not chosen |
| --- | --- | --- |
| **When a computer finishes a job, how does the colony hear of it?** | The owner's words, in place of a choice: "We could maybe do something similar to the Mail & Data here in terms of message priorities and perhaps further, unify this kind of thing into one sort of framework." | **A quiet message** (the agent's lean) and a line on the machine's pane, a work-up's findings in the radio log. **A letter** for each finished job. **Only the pane** and the radio log |
| **How far the one framework goes** | **One notice layer for all**: a Framework notice layer that mail, computer jobs, machine warnings and other systems' messages all go through, mail one user of it; its own record first | **Jobs and the kit's notices** (the agent's lean): finished jobs and the kit's other notices as mail messages, graded in their Defs. **Finished jobs only**: the rest stays as it is |
| **Who sends a computer's notices** | **One per kind of job** (the agent's lean): "Recon work-ups", "Research help", and the kit's own kinds | **One per computer**: fine control, but a big rack room fills the Senders page. **One for all**: "Home computers", one loudness |
| **The layer's shape** | **A layer under the mail** (the agent's lean): a notice with a kind Def; the layer decides how it tells; kept ones are read in the mailbox; mail works as it did | **The mailbox is the layer**: every notice a stored mail message from a system sender. **Beside the mail**: its own settings and history window, two places to look |
| **What counts as a notice** | **Event letters and messages** (the agent's lean), not replies to clicks, not alerts | **Those, plus our alerts**, each a kind the player may quieten. **Everything we show**, click replies too |
| **Where the player sets loudness** | **The mailbox's Senders page** (the agent's lean), grouped by mod and system | **The mod settings page**, a Notices section, reachable outside a game. **Both**, kept in step |
| **The pace** | **Kit first, then as touched** (the agent's lean), "a check lists the letters not yet moved" | **A sweep, mod by mod**, many sessions. **Letters now, messages as touched**: all 145 letters in one round |

## As built (Framework 0.646)

- `src/PhobosFramework/Notices/PhobosNotices.cs`: the kind Def, a `Notice`, the keeper's interface and `PhobosNotices.Send`. The layer
  uses nothing of the mail or the radio (`tests/test_notices_apart.py`), so the computers kit, which may not use the mail, sends notices
  through it. Without a keeper it shows only.
- `src/PhobosFramework/Rules/NoticeRule.cs` (game-free, `NoticeRuleTests`): a written loudness by name, the usual way for a grade (a routine
  notice a quiet line), and a notice's sender key.
- `src/PhobosFramework/Mail/MailNotices.cs`: the mail as keeper. `PhobosMail.Deliver` takes the kind's usual way where the player has no
  choice; `MailboxRule.Lit` says which ways count toward the lamp and the alert.
- `mods/PhobosFramework/Common/Defs/Phobos/Framework/Notices.xml`: the reports folder, the report kind of mail, and the kit's three kinds.
  The kit's `ComputingNotices` names them; `Computing.xml`'s wear and heat stages send theirs through the layer.
- The code guard `computing-notices` (`config/code-guards.json`) keeps the computers kit on the layer: no letter or event message by hand
  in `src/PhobosFramework/Computing`, a reply to a click excepted.
- The Senders page (`Window_RadioMail.Senders.cs`): the quiet line among the ways to tell, the filter by system, and a system's pill.

**Cost**: nothing between notices; at a notice, a look over the mail's senders and the same work as a message delivered before.

**The letters not yet moved**: for now, a search, not a tool: `LetterStack.ReceiveLetter(` and `Messages.Message(` outside a reply to a
click (`RejectInput`), by project. A report in phobos-modkit that counts them per system, so a session sees what is left of the system it
works on, is the next small step [A].

## What a next game would need

The rule (`NoticeRule`, `MailboxRule`'s grades and ways) is game-free and would carry over as it is. A next game needs its own `Show` (its
own letter and line at the top of the screen) and a keeper where it has a mailbox; the kind Def is the game's own Def type.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X27: a notice may name the desk or device that can act on it, and open there.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): every new unasked letter is a kind on this layer, and the one budget (RW28) sits above each kind's loudness; the board (RW29) never raises a notice.

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026; built the same day, Framework 0.978.0): NT7 and NT8 above, from the owner's words on the flood of recon notices ("the notifications to the top-left of the screen are just SPAMMING you"). A computer's job may also finish with nothing to tell (SI62). Two other kinds could flood the same way and do not today: "store full", told once for every file refused, and launch telemetry, told line by line. By NT6's pace each takes the gathered notice the next time its system is worked on.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (13 Dec 2026):** the layer is built (Framework 0.646.0, Radio Framework 0.432.0; [as built](#as-built-framework-0646)), with
the computers kit's notices on it: the home's store full, a part worn, slowing or failed, and parts too hot. Every other system's notices
move the next time a session works on that system (the owner's card below). Slice 7's job notices (a job done, memory short) come with
slice 7. **NT7 and NT8 are built** (Framework 0.978.0, 29 Dec 2026): a gathered notice, whose first user is the recon report, and reports
that keep the latest 50 of a kind.

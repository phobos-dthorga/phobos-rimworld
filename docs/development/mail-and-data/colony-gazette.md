# The colony gazette: newspapers printed from what really happened (11 Dec 2026)

**Status (30 Dec 2026):** partly built. **Built:** the chipper, pulp and paper, the colony's own newspaper, the duplicator and
rotary press, the evening on the air, selling, towns that learn from it, and the towns' own newspapers (GZ1 to GZ11, GZ13 to GZ20,
GZ22 to GZ25, GZ27 to GZ31). **Not built:** enemies who learn from it (GZ12), a computer's printer (GZ21) and paper by chemistry
(GZ26). **Waits on:** the owner's go for those three.

**Where it came from:** on 11 Dec 2026 the agent suggested three new directions. One was "a colony gazette": a newspaper printed from the
world's honest data. The owner chose it for a design record ("we'll work on a design record for #2"). They set aside the agent's first
pick, an analytical chemistry lab ("it'd interfere too much with too many vanilla systems and for what players have come to expect from
the game"). Mid-way through the cards the owner added [O]: "We'll also have to deal with old copies somehow so that we don't have piles
of nuisance items/objects unnecessarily building up all over the place, possible furniture items that allow the printing of said news
items, perhaps different grades of printers with some being more singular in nature and others more aimed at mass-printing, etc." On
paper [O]: "A small paper step, and I think we could build a wood-chipper too, which is something I have wanted to introduce for various
reasons for sometime now. Plus, given our chemistry mod for those wanting more depth, we could do a tie-in with that, perhaps gated by a
setting or settings."

**How to read the marks:**
- **[O]** the owner's words or choice.
- **[A]** the agent's proposal or figure, for the owner to revise.
- **[C]** read in our code or the game's, with the file named.
- **[gen]** general knowledge, unsourced, to be checked before a figure is used.
- **[chem]** textbook chemistry from the agent's own knowledge, **for the owner, a chemist, to check**.

## Read this first

- **Every story happened** [O, the shared rule "honest data, not dice"]. A paper prints only what the game holds:
  - the living economy's towns (harvests, frost, prices, people leaving, contracts, coastal trade);
  - the sky the colony watched;
  - raids beaten, and colonists' deeds;
  - mail, contests and weather.
  **No story is invented and no headline is rolled.**
- **Only what was seen or heard** [A, the rule the almanac already follows (AL5, EC6)]. A town the colony never heard from is "a town to
  the north". A gap stays a gap. A town's paper knows what *that town* heard, which needs no dice.
- **The paper is the frequent one; the almanac stays the yearly one** [O, card 3]. An issue every 5 days is three a quadrum and twelve a
  year. [The almanac](../archive/living-economy-next.md#a-yearly-almanac-al) (AL1 to AL6, built) is the year's summary and a book; the gazette is the
  week's news and a sheet of paper.
- **Every issue is kept in the Ledger, so a paper copy is only for reading** [O, card 2]. That is why old copies can be pulped, burnt or
  left to yellow without losing anything: the four ways the owner chose all apply ([old copies](#b-old-copies-never-piles-gz13-to-gz17)).
- **A real chain, made short** [O, card 7]: a wood chipper, a pulp vat, a paper press. The chipper is **wanted for its own sake too**, so it
  is built first and can stand alone. **Pulp can be made by hand without it** [O, GZ-a]: at a crafting spot or a suitable crafting
  station, by default; the chipper and the vat make it faster and with less waste.
- **Three mods share the chain** [O, GZ-a]: **pulp** as a material in **D'thorga Framework**; the **wood chipper** in **D'thorga Farming**;
  the **paper press** (and the gazette) in the **Radio Framework**. With D'thorga Chemistry loaded there is a deeper way to paper: the soda process. It uses soda ash and
  lime that Chemistry already makes.
- **Newsprint yellows because it is mostly ground wood** [chem]. Mechanical pulp keeps the wood's lignin, and lignin darkens in light and air.
  So "copies yellow and crumble" is the honest behaviour of cheap paper, and the chemical way's paper lasts longer.
- **One behaviour starts off** [A]: enemies learning from your paper. Its risk is high
  ([settings and risk](#settings-and-risk)).
- **The towns' own papers come after the colony's** [O, card 1].

## What exists today

| What | Where it stands | What it means here |
| --- | --- | --- |
| The almanac: a named year, the year's facts, a Ledger page and a book item [C] | `AlmanacRule.cs`, `AlmanacBook.cs`, `MainTabWindow_PhobosLedger.Almanac.cs` | The pattern: a game-free rule turns saved facts into ranked lines. A `Book` subclass is read for recreation. The Ledger keeps the archive |
| The living economy's saved history, quadrum by quadrum, with causes [C] | `EconomyRule.cs`, `LivingEconomy.*` | Most of the region's news. **The paper reads 5-day periods, finer than the quadrum**: see GZ1 |
| How things changed: graphs, time strips and trails [C] | [history views](../archive/history-views.md), `HistoryRing`, `TimeStrip` | A paper can carry a small graph of a price or a harvest (GZ5) |
| Broadcast evenings: a colonist on the air once a day [C] | `RadioBroadcast` in `Services/RadioWorld.cs`, its recreation in `Work/RadioEvenings.cs` (RN12) | Reads the latest issue (GZ9) |
| Propaganda stations, and our evening as the answer [C] | `RadioPropaganda.cs` | Towns' papers with a slant (GZ27) follow the same ideoligion lines |
| The broadcast station record [O, design only] | [radio-broadcast-station.md](../radio/radio-broadcast-station.md) | When built, its news hour reads the paper too |
| The game's tales: deeds remembered for art descriptions [gen, to read in the code] | `TaleManager`, `TaleDef` | A likely source of colonists' deeds (GZ1). **Read `TaleRecorder` before relying on it** |
| Vanilla Books Expanded's newspaper [C, query-defs 11 Dec 2026] | Not on the owner's mod list now | No overlap to avoid. The [tie-in register](../tie-in-register.md) keeps its row |

## The four questions

- **Lets** the player read their colony's and their region's last five days as a story, put a colonist on the front page, and sell the
  news. Later, read what the towns say about themselves and about you.
- **Stops** nothing the player could do before. It adds a small cost: paper, ink, an editor's hours.
- **Changes** what the colony's measured world is for: told every week, not only graphed. It also gives wood a new use: chips, pulp, paper.
- **Noticed by:**
  - colonists, who read it (recreation) and are proud to be in it (mood);
  - friends of those named;
  - towns that buy it (goodwill and silver) and learn from it (what their traders bring);
  - enemies who get a copy (behind a setting);
  - listeners of the evening broadcast;
  - haulers who take old copies away;
  - the Ledger's archive;
  - with Chemistry, the ground and water near a careless pulp mill.

## The rows

Ids GZ1 to GZ31. Every figure is [A] unless marked.

### A. The colony's paper (GZ1 to GZ12)

| Row | What | Lets, stops, changes, noticed by | Cost | Risk |
| --- | --- | --- | --- | --- |
| GZ1 | **An issue's facts.** Every 5 days, one pass gathers what happened since the last issue, each fact with its cause: the economy's town days, the sky's marks, raids and their end, deeds from the game's records, letters in and out, contests, the weather station's extremes, and births, deaths and arrivals. **The 5-day period is new**: the economy saves by quadrum today, so its day-by-day causes for the period are read from what it keeps for the open quadrum [A, to check in `LivingEconomy`] | **Noticed by** GZ2 to GZ12 | One pass every 5 days | None |
| GZ2 | **The editor.** A colonist writes the issue at a printer (GZ18 and on). It is a work job of the Intellectual kind (the game's own writing work type, or ours). It takes hours by the issue's length. **Skill decides how many stories fit and how clearly they are told**, not a dice roll for quality: more skill gives more stories and a fuller front page | **Changes** how a writer spends their day | A job, as any bill | None |
| GZ3 | **The front page.** The largest story by a measured size: lives saved or lost, silver gained or lost, a town fallen or saved. A rule table orders the kinds, with ties broken by a fixed order, as AL2 names a year. **No dice** | **Lets** the player see the week's biggest thing at a glance | Trivial | None |
| GZ4 | **The paper's name** [O, GZ-e]. The player names it at the first issue, with "The <colony name> Gazette" filled in; renamable later, as the almanac's year is | **Lets** the paper be the colony's own | None | None |
| GZ5 | **What an issue looks like.** Drawn on the UI kit as a newspaper page: the name, date and issue number; the front-page story with the colonist's portrait; then columns for the region, the sky, prices with a small graph (HV's `Sparkline`), letters, and the weather. Each line is clickable to its town, its mark or its letter, as the almanac's are | **Lets** news be read where it is kept | Drawn only while open | None |
| GZ6 | **The archive keeps as many years as the almanac** [O, GZ-d as corrected the same day]. A Ledger page lists the kept issues by date, newest first, and opens each as GZ5 draws it. **One setting holds both**: the almanac's "Years the almanac and the newspaper keep" (default 20, made a player setting on the owner's word of 11 Dec 2026). An issue older than that drops out with its year. The saved record is the issue's lines with their causes, about 0.5 KB an issue [A, to measure] | **Stops** a lost copy from losing the news | ~6 KB a kept year: ~120 KB at the default 20 | None |
| GZ7 | **Printed copies** [O, card 2]. Items printed in a batch at a printer (GZ18 to GZ21), as many as the bill asks and the paper allows. Each copy carries its issue. Read for recreation as a book is: the almanac's `AlmanacBook` is the pattern. **News is news once**: a reader who has read this issue gains little from it again. A new issue is the fresh read | **Noticed by** readers | The game's own reading job | None |
| GZ8 | **Front-page pride** [O, card 4]. The colonist the front-page story names gets a good mood for some days ("In the paper"), and their friends a smaller one. Once an issue; it does not stack past the newest. **Only from a copy someone has read, or the issue read on air**: the colony must actually see it | **Noticed by** the named colonist and friends | One thought each issue | None |
| GZ9 | **Read on the evening air** [O, card 4]. The broadcast evening (RN12) reads the latest issue's front page and region news. Caravans in reach and towns that listen hear it. Later the broadcast station's news hour reads it too | **Noticed by** listeners, and GZ11 | Nothing new: RN12's own | None |
| GZ10 | **Copies sold to towns** [O, card 4]. A friendly town in radio or trade reach buys copies: a caravan sells them, or a trader buys them. Price is the paper, ink and work, with a small margin. **A town buys at most a few of each issue**, by its size. A copy of an old issue sells for little. A little goodwill for a town that reads you regularly. **Never beats the vanilla economy** (the balance rule) | **Lets** a print shop earn a modest living | At a trade | None |
| GZ11 | **Towns learn from it** [O, card 4]. A town that bought or heard an issue knows what it printed: your prices and what you said you need. Its next caravan to you leans its goods toward those needs, through the economy's own stock. A town knows only issues it really got (GZ10, GZ9) | **Changes** what traders bring, by what you print | At a caravan's making | None |
| GZ12 | **Enemies learn too** [A; what they learn, O, GZ-f]. A hostile faction that gets a copy knows what it printed: a copy captured from a caravan, or the evening broadcast heard in its reach. **Two things**: *when* (who is away, a caravan out, the wall under repair) and *what to target* (what the issue named: a new press, a stockpile of medicine, a prize sold). The raid comes when the issue said the colony was weak, and goes for what it named. **Behind a setting, off** (high risk). **The storyteller rule** (`src/AGENTS.md`): it never sends, sizes or cancels a raid; it shifts only *when* a raid the storyteller already chose comes and *what* its raiders go for | **Stops** careless printing in wartime | At a raid's making | **High: off** |

### B. Old copies: never piles (GZ13 to GZ17)

The owner chose all four ways [O, card 5]. Together: a copy is read, sits in a rack, is pushed off by newer issues, and goes to the
pulper or the stove. One left out in the rain yellows away by itself.

| Row | What | Lets, stops, changes, noticed by | Cost | Risk |
| --- | --- | --- | --- | --- |
| GZ13 | **Old after two newer issues.** A copy is "old" once two newer issues are out: ten days. An old copy is still readable, for little joy (GZ7). Old copies are a stockpile filter of their own, so the player can keep them anywhere or nowhere | **Stops** piles, without hiding anything | A check when an issue comes out | None |
| GZ14 | **The news rack.** A small furniture rack that holds the newest few issues (five, 2 by 1, the owner's card of 12 Dec 2026), where readers take them and put them back. An issue pushed off the end is marked old (GZ13). A colony with no rack keeps copies on shelves | **Lets** reading have a place, as a bookcase does | None per tick | None |
| GZ15 | **Pulped back into paper.** Haulers take old copies to the pulp vat (GZ23), where most of their paper comes back as pulp: **about four parts in five** [A; repulping loses fibre and fines, [gen]]. **Nothing is made from nothing**: what goes in is what was printed | **Changes** an old copy into the next issue's paper | A haul job, as any | None |
| GZ16 | **Old copies as kindling.** Old copies are a small fuel for campfires and fuelled stoves. Paper is about 15 to 17 MJ a kilogram [gen], about as wood, so a copy is worth very little. **Nothing worth hauling far for**, as it really is | **Lets** a stove take a stack | None | None |
| GZ17 | **Copies yellow and crumble.** A copy wears away through **the game's own deterioration**: outdoors, faster in rain, as cloth does. Copies from the chemical way (GZ26) deteriorate more slowly. A crumbled copy's news is still in the Ledger | **Stops** a forgotten copy outside from lasting for ever | The game's own | None |

### C. Printers: from one copy to hundreds (GZ18 to GZ21)

Three grades and a computer printer [O, card 6]. **An upgrade and its picture agree** (the shared rule): what a printer is fitted with is
drawn on it.

| Row | What | Copies | Power and needs | Research [A] |
| --- | --- | --- | --- | --- |
| GZ18 | **Typewriter desk.** The editor types the issue, and the copies with carbon paper: a top copy and a few carbons [gen: about four to six legible]. **The single one**: a colony's own paper, no more | 1 + up to 4 an issue | None. Paper and carbon paper | Early (an industrial start, or a short project) |
| GZ19 | **Stencil duplicator.** Hand-cranked. The editor cuts a stencil on the typewriter, and the duplicator prints from it with ink. A stencil lasts for hundreds of copies [gen]; in play, dozens a batch. **The middle**: enough for the colony and a few towns | Dozens a batch | None (hand-cranked; a motor is an upgrade, drawn on it). Paper, ink, a stencil | Middle |
| GZ20 | **Rotary press.** Large and powered. **Mass printing**, made for selling (GZ10): hundreds a batch. Needs a room and a crew of two (feeding paper, taking copies), **two pairs of hands at one machine**, said in its code as the rule asks | Hundreds a batch | Powered. Paper, ink. Gives off noise (the machine-noise layers) | Late |
| GZ21 | **Computer printer** [O, card 6]. A part for the computers kit's desktop ([computers kit](computers-kit.md); its slice 5 makes the desktop). The editor writes at the desktop, which keeps the issue as a file (slice 6), and the printer prints it. Quiet, middle-sized batches, a little power | Dozens a batch | The desktop's power, a printer part, paper, toner or ink | Needs the computers kit's desktop |

**Ink** [A]: lampblack (soot from burning oil or wood) in a vegetable oil. That is a real, old printing ink [chem]. It is made at a small
bench or bought. **The duplicator's ink and the press's ink are the same item** in play: a simplification.

### D. Paper: chips, pulp and sheets (GZ22 to GZ26)

| Row | What | Real basis | In play |
| --- | --- | --- | --- |
| GZ22 | **The wood chipper** [O], in **D'thorga Farming** [O, GZ-a]. Logs in, chips out. **Wanted for its own sake**: chips are also **boiler and stove fuel** and **mulch for fields** [O, GZ-b]. Fuel or powered; loud | A chipper turns logs to chips with little loss [gen]. Chips carry about 12.5 GJ a tonne at 30% moisture ([steam research](../archive/steam-and-diesel-electric-research.md)); mulch keeps soil moist and cool [gen] | Wood → wood chips, nearly all the mass. Chips burn in fuelled boilers and stoves; spread on a field, they slow its drying (Farming's field care) |
| GZ22a | **Pulp by hand** [O, GZ-a], **by default**: wood beaten and soaked into pulp at a crafting spot or a suitable crafting station, with no chipper. Slow and wasteful; the chipper and vat are the better way | Paper was first made from fibres beaten by hand [gen] | Wood → less pulp than the vat gives [A: about two thirds], and many hours |
| GZ23 | **Pulp vat** (mechanical pulp). Chips are ground wet into pulp. Takes old copies too (GZ15) | Mechanical (groundwood) pulping keeps about 90 to 95% of the wood [gen]; it is what newsprint is mostly made of [chem] | Chips + water → pulp, most of the mass. Power or a hand crank |
| GZ24 | **Paper press.** Pulp is pressed and dried into sheets: **newsprint**, the paper item every printer takes | The water goes out as a press squeezes and as sheets dry [gen] | Pulp → newsprint. Slow drying, faster in a warm room |
| GZ25 | **Carbon paper and stencils** [A]: small items from newsprint and ink (and wax, which the game has from some mods; else a simplification) | Carbon paper is paper coated with a pigment in wax [gen] | Made at the ink bench |
| GZ26 | **The chemical way, with D'thorga Chemistry** [O; its setting, O, GZ-c]: the **soda process**. Chips are cooked in caustic soda in a digester. **The caustic soda is made from Chemistry's soda ash and slaked lime**: Na₂CO₃ + Ca(OH)₂ → 2 NaOH + CaCO₃, causticising [chem]. The pulp is stronger and keeps less lignin, so its paper lasts and yellows slowly (GZ17). The waste, **black liquor**, is dissolved lignin with spent soda. It goes into Chemistry's ground and water model if it is let out. It can be burned in a recovery boiler for heat and soda back, as real mills do [chem] | Soda pulping keeps about half the wood as pulp [gen]. Kraft pulping adds sodium sulphide, which Chemistry does not make yet [chem]; caustic soda made at home is sketched as the cell hall (HM57 in [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md)) | **A second recipe, not a replacement**: the simple way stays. Behind a setting, **on when Chemistry is loaded** |

**The mass balance** (GZ23 and GZ26, [A]): a kilogram of chips gives about 0.9 kg of pulp mechanically, or about 0.5 kg by the soda process.
The rest of the soda process's mass is in the black liquor, as lignin and other wood matter with the spent soda. Never more paper out than
the wood could give.

### E. The towns' own papers (GZ27 to GZ31)

[Built in Signals and Society 0.617.0](#the-towns-own-papers-the-owners-answers-and-the-build-gz27-to-gz31-30-dec-2026); where that differs from these rows, it is what holds.

| Row | What | Lets, stops, changes, noticed by |
| --- | --- | --- |
| GZ27 | **A town prints its own** if it has the means: an industrial town, not a tribe. It prints from its own economy (its harvests, prices, frost, people leaving), with **its slant**: its ideoligion chooses which stories lead, by a rule table on its memes, never by changing a fact | **Lets** the player hear a town in its own voice |
| GZ28 | **What a town knows** is what reached it: its own measured world, and news by the radio's and the economy's listening rules, with its age. Two towns can disagree honestly | **Changes** the region into many voices, with no dice |
| GZ29 | **How it reaches you**: by radio mail (a digest), carried by a caravan for sale, or read on its own air | **Noticed by** the Ledger's archive, under the town's name |
| GZ30 | **You in their paper**: a town that heard of your deeds (a rescue, a raid beaten nearby, a trade) prints them. Your colonists who read it feel it as GZ8 | **Noticed by** the named colonist |
| GZ31 | **Their papers sold to you**, read for recreation and kept, by the same old-copies rules | **Lets** reading be varied |

## Settings and risk

| Setting [A] | Mod | Risk and why | Default |
| --- | --- | --- | --- |
| **"Enemies learn from your newspapers"** (GZ12) | The gazette's mod | **High**: a raid timed to when your fighters are away can cost lives at once, and the player may not see the link between an issue and the raid | **Off** |
| **"Paper can be made the chemical way"** (GZ26) | D'thorga Chemistry | Low to moderate: black liquor let out harms ground and water slowly, by Chemistry's own model, which warns | **On** [O, GZ-c] |

None of the others puts the player's things or people at risk, so none has its own setting. A yellowed copy loses nothing: the Ledger
keeps its news.

## Cost [A]

- **An issue**: one pass over the period's facts every 5 days, about as the almanac's yearly pass but over a shorter span.
- **Reading, hauling, burning, yellowing**: the game's own jobs and deterioration. **Nothing new runs per tick.**
- **The rack** marks copies old when a new issue comes out: one pass over copies, every 5 days.
- **Save**: about 0.5 KB an issue in the Ledger [to measure], 12 a year, for as many years as the almanac keeps: about 120 KB at the default 20. Copies on the map are ordinary items.
- **A `perf.py` recording** is asked of the owner only if a slice changes this answer.

## Where the code goes [A]

- **`GazetteRule`** (game-free, D'thorga Framework `Rules/`, with tests): the period's facts to ranked stories, the front page, the old
  mark, and the slant table (GZ27). As `AlmanacRule` turns a year into lines.
- **The gazette** (the editor, issues, copies, the Ledger page, reading, the rack, the evening's reading, selling, towns learning): **the
  Radio Framework**. Its news comes from the radio, and the Ledger and the almanac are there, the owner's choice (GZ-a).
- **Pulp, and pulp by hand** (GZ22a): **D'thorga Framework**, as a material any of our mods can use [O, GZ-a].
- **The wood chipper** (GZ22) with chips as fuel and mulch: **D'thorga Farming** [O]. **The pulp vat** (GZ23) goes with it, since it takes
  chips [A].
- **The paper press** (GZ24), ink and carbon paper: **the Radio Framework**, with the gazette [O].
- **The chemical way**: D'thorga Chemistry, with patches that load only when the paper's mod is also loaded (the tie-in load-order rule).
- **The computer printer** (GZ21): a part Def in the computers kit, in the Radio Framework's content, after the kit's slice 5.

## An order of slices [A]

1. **The chipper alone** (GZ22): wood chips, as fuel and mulch, in Farming.
2. **Paper** (GZ22a, GZ23 to GZ25): pulp (by hand by default), the pulp vat, the paper press, ink, carbon paper.
3. **The colony's paper** (GZ1 to GZ8, GZ13 to GZ18): the editor at a typewriter, issues, the archive, copies, the rack, and all four
   ways of old copies.
4. **More printing** (GZ19, GZ20, GZ9 to GZ11): the duplicator, the press, the evening air, selling, towns learning.
5. **The chemical way** (GZ26) and **enemies learning** (GZ12, off).
6. **The computer printer** (GZ21), after the computers kit's slices 5 and 6.
7. **The towns' papers** (GZ27 to GZ31): built, slices `tp-s1` to `tp-s3` in `config/designs/tp.json`.

**Sounds** [O, 11 Dec 2026: "Catalogue now, make when built"]: S248 to S256 in the [sound catalogue](../art-and-sound/sound-catalogue.md#planned-not-built-sounds-wait-for-the-feature), made locally as the chemistry works' were, each when its machine is built.

**Art needed** (real art before the first test, the owner's rule): the chipper, the pulp vat, the paper press, the typewriter desk, the
duplicator, the rotary press, the news rack, the ink bench; and as items: chips, pulp, newsprint, ink, carbon paper, a stencil, and a
newspaper with its yellowed look.

## What a next game would need

A list of the period's facts with their causes (an event log), a reading recreation, items, and the four ways to clear them. The rule is
game-free: what is RimWorld's is where facts come from, and how reading and deterioration work.

## The chipper as built (GZ22, 12 Dec 2026)

**The owner's answers, by card, 12 Dec 2026** [O], each with every option offered:

| Question | Options offered | The owner's answer |
| --- | --- | --- |
| How it is driven | Electric, fuelled upgrade (Recommended) · Electric only · Fuelled only · A tractor's shaft drives it | Electric, fuelled upgrade |
| How logs go in | Bill first, hopper upgrade (Recommended) · A colonist at a bill only · A hopper only | Bill first, hopper upgrade |
| Its noise | Loud, and people notice (Recommended) · Loud as a sound only · Quiet | Loud, and people notice |
| Mulch | Through the soil's own sums · A flat 2.5 % yield share · Both | "Through the soil's own sums, and for regular farming without our soil layers, we need something much more generous than just 2.5%." |
| Pictures | Yes, up to US$2 · One chipper try, up to US$1.50 · Not yet | One chipper try, up to US$1.50 |

The owner then picked every picture (one try each) and the sounds (running loop try 248, bite try 250) on the Companion's Picks page, 12 Dec 2026.

**What was built** (agent's choices [A] unless marked):

- **The wood chipper**, a 3 by 2 building, not turned, after Electricity, under Architect > D'thorga > Farming. A **Chip wood** bill turns 10 logs into 10 units of chips
  in 600 ticks of work, unskilled Crafting work; 1.5 kW while it bites, 40 W at rest. One colonist works it: a chipper has one feed tray, so its bills are one pair of
  hands (the many-hands rule's exception).
- **Wood chips**: 0.4 kg a unit, as a log, worth 1.0 against the log's 1.2, rotting twice as fast outside. **They burn wherever logs do**: one patch adds them to every
  fuel list that names logs, the game's and any mod's (123 such lists in the owner's mods on 12 Dec 2026, all on buildings), and one unit burns as long as one log, as
  it holds the same wood.
- **The engine upgrade** [O: the fuelled upgrade] (after Machining): the game's own fuel tank, 15 chemfuel, 7 a day of work, as the chemfuel generator burns for the same
  power. Without the engine the tank asks for nothing and shows nothing, and the chipper's own bill work never sends anyone for fuel (the game's would, for any table
  with an empty tank). An engine taken off leaves its fuel beside the chipper. Its picture covers the electric motor's pad.
- **The feed rollers upgrade** [O: the hopper upgrade]: while nobody works at it, the rollers pull 3 logs a look (every 250 ticks) from hoppers beside it and drop the
  chips under the chute; the hopper's own storage settings say what it holds.
- **Loud** [O]: D'thorga Framework's new loudness part (`CompPhobosLoud`, `LoudnessRule`), 105 dB at a metre [A; a chipper at work is about 100 to 110 dB(A) up close,
  gen]. Every 250 ticks while it runs, each colonist or guest within 80 squares hears it less by distance (20 log10 of the metres, 1.5 m a square) and 30 dB when they
  are in another room [A: one wall counted, however many stand between]; a sleeper who hears 45 dB or more wakes (the WHO's guideline for sleep, 1999), and one awake who hears 85 dB or more gets **deafening machinery**, a mood of
  −3 for about three and a half hours (NIOSH's exposure limit; the EU's upper action value). Their hearing scales it; deaf people hear nothing.
- **Mulch** [O]: [farming-soil.md](../farming/farming-soil.md#mulch-as-built-farming-0140-12-dec-2026).

**Its later systems** (blades that dull, a motor that wears) come when it joins the [shared systems model](../machines-and-chemistry/machine-systems.md) as one of its first machines.

## The paper as built (GZ22a, GZ23, GZ24, 12 Dec 2026)

**The owner's answers, by card, 12 Dec 2026** [O], each with every option offered:

| Question | Options offered | The owner's answer |
| --- | --- | --- |
| How the pulp vat is driven | Hand crank, motor upgrade (Recommended) · Electric only · Electric, hand crank when unpowered | Hand crank, motor upgrade |
| How the press dries the sheets | The press holds a batch (Recommended) · Press, then a drying rack · A bill, warmth speeds it | **Press, then a drying rack** (against the agent's lean) |
| When ink, carbon paper and stencils come | With the printers (Recommended) · All three now · Ink now, the rest later | With the printers |
| Pictures and sounds | Up to US$1, sounds now (Recommended) · Up to US$1, sounds tonight · Not yet | Up to US$1, sounds now |

RimWorld was open, so the sounds were made on the processor beside the game (`art-run.py --cpu`), as the owner asked for in such cases on
10 Nov 2026; the pictures cost US$0.25 of the US$1 cap.

**What was built** (agent's choices [A] unless marked):

- **Wood pulp** (D'thorga Framework [O, GZ-a]): a unit holds one log's fibre, 0.4 kg dry, at about 30 % solids, so 1.3 kg. **Beat pulp
  by hand** at the crafting spot or the stonecutter's table (whose stone and mallets suit it): 10 logs to 6 units in 6000 work, two thirds
  of the vat's yield [the record's figure]. Wet fibre moulds, so pulp rots in 10 days unless kept cold.
- **The pulp vat** (D'thorga Farming): a Hollander beater, 3 by 2, no research and no power. **Beat pulp**: 10 chips to 9 pulp [gen:
  mechanical pulping keeps 90 to 95 % of the wood] in 1500 work. **Cranked by hand** at 40 % of the motor's pace, through the game's own
  speed for a table worked without power; the **vat motor** upgrade [O] (after Electricity, 750 W) wants power only while fitted, so an
  unfitted vat on a powered line draws nothing (D'thorga Framework's `CompPhobosUpgradeMotor`, the game's own "wants power" switch). With
  **Dubs Bad Hygiene** it draws 20 litres an hour of work from the plumbing and its bills wait without water, with its own hidden pipes
  beneath it (the rule for anything that takes water); in Dubs' lite mode, or without Dubs, water is taken as there.
- **The paper press** (the Radio Framework [O]): a hand screw press, 2 by 2. **Press paper**: 10 pulp to 10 wet paper in 1200 work.
  Pressing loses a few fines, taken as none (a simplification). One colonist at a time, as for the chipper and the vat: one screw, one
  crank (the many-hands rule's exception).
- **The drying rack** [O]: 3 by 1, storage that takes only wet paper, two stacks a cell, so the game's own haulers fill it, several at
  once, and carry off the newsprint. Sheets **dry by the warmth there** (D'thorga Framework's `DryingRule`): the pace is the water vapour
  air can hold (Tetens' formula, over ice below freezing) against a mild 20 °C, so about half at 10 °C, nearly twice at 30 °C, a tenth when
  frozen, held under four times; **nothing dries in rain or snow** on an unroofed rack. Simplifications: the air's humidity is the same
  everywhere, and wind and sun are left out. About **24 hours in a mild room** [A]. Progress is kept on the stack, so sheets carried off
  and hung again go on. Wet paper off a rack never dries, and moulds in six days.
- **Newsprint**: a tied bundle of about 25 broadsheet sheets, 0.4 kg, a log's fibre. **It burns wherever logs do**, one unit as long as
  a log [gen: paper is about 15 to 17 MJ a kilogram, as wood is], by the same kind of patch as the chips (GZ16's kindling, early).
- **Sounds**: S250 (the vat), S251 (by hand) and S252 (the press), the owner's picks on the Picks page, 12 Dec 2026: tries 251, 253
  and 252 (Framework 0.619.1, Farming 0.15.1). All three have quiet between their beats, so they play whole and again while a bill is
  worked, as the game's smithing does; the vat's was to be a loop until its pick had a gap a loop refuses.
- **What a next game would need** (the shared rule): `DryingRule` is game-free; the rest is RimWorld's storage, bills and power.

## The colony's paper: what was checked and the owner's answers (12 Dec 2026)

**GZ1's "to check", answered** [C, `EconomyRule.cs` `EconomyQuadrum`; `LivingEconomy.cs`]: the living economy keeps **less** than the row
assumed. For the open quadrum each town holds one set of running totals (growth, frost lost and saved, trade, trade by sea, robbed, spill,
hits, people lost, war days, neighbours fallen, stormbound, a new owner, a nuclear strike), with no record of which day. So a 5-day issue
needed saved data of its own, and the owner chose how (card 1 below).

**What else was checked** [C, `query-defs.py`, 12 Dec 2026]:
- RimWorld 1.7 has **no writing work type and no recipe that writes books** (the only book-writing recipes in the owner's list are
  Enhanced Ideology's ideobooks). Five of the Radio Framework's jobs already sit under the game's Research work type ("Intellectual").
- **No soot, charcoal, lampblack or wax** exists in the owner's game, ours or another mod's.
- **The game's own tales are dated and cover most of the colony's news**: `Raid`, `MajorThreat`, `KilledMajorThreat`, `KilledColonist`,
  `GaveBirth`, `Recruited`, `Marriage`, `CraftedArt`, `CompletedLongCraftingProject`, `FinishedResearchProject`, `GainedMasterSkill...`,
  `TamedAnimal`, `TradedWith`, `CaravanAmbushDefeated`, `Aurora`, `Eclipse`, `MeteoriteImpact`. Read at the issue, they need **no new
  saved data**.
- **There is no "crafting table" in vanilla** (the owner's catch): the crafting spot and named benches only.

**The owner's answers, by card, 12 Dec 2026** [O], each with every option offered:

| Question | Options offered | The owner's answer |
| --- | --- | --- |
| How a 5-day issue gets its region news | **Events + totals** (Recommended): each trade, robbery, hit, fallen town and arrival noted as it happens into a short list cleared at each issue; harvest and frost from the difference in each town's totals since the last issue · Totals by difference only · No new saved data ("so far this season") | **Events + totals** |
| Which work the editor's job sits under | **Intellectual** (Recommended): the game's Research work type, as five radio jobs are · A work type of ours ("Writing") · Crafting | **Intellectual** |
| Research for the typewriter desk | **A short project of ours** (Recommended): "Typewriting", industrial, cheap · No research, as the press · After the game's Machining | **A short project of ours** |
| How carbon paper is made | **Crafting-spot bill** (Recommended): newsprint and a little wood, burnt for its soot · Made at the typewriter desk · Bought only | **A crafting-spot bill**, and "I would still like some kind of (powered) furniture alternative for more advanced colonies though" |
| The powered way to make carbon paper | **Ink and coating bench** (Recommended): a powered bench of ours with heated rollers, carbon paper now and ink in slice 4 · A bill at the game's electric tailoring bench · A bill on the typewriter desk | **Ink and coating bench** |
| What a printed copy is | **One item per issue** (Recommended), as the almanac's book · A plain "newspaper" item, opening the newest issue | **One item per issue**, "and we can perhaps reuse our folder concept here for research papers and the like" |
| The news rack: size and issues held | 1x1, newest 3 (Recommended) · **2x1, newest 5** · 1x1, the player sets the count | **2x1, newest 5** (against the agent's lean) |

**What the answers change in the rows:**
- **GZ1**: the economy notes its events to the gazette as they happen (a short saved list, cleared at each issue), and the gazette keeps each
  heard town's totals as they stood at the last issue, for harvest and frost by difference. The colony's own news comes from the game's tales.
- **GZ14**: the rack is 2 by 1 and holds the newest **five** issues (25 days).
- **GZ25** (carbon paper) comes now, two ways: by hand at the crafting spot, and at **the ink and coating bench**, powered, which slice 4
  gives ink and stencils as well. The record's "ink bench" is this bench.
- **GZ7**: a copy is a book of its issue, and **a newspaper file** gathers back issues in one place on a shelf, as the research papers'
  manila folder does (D'thorga Framework's `PhobosBookHolder`).

## The colony's paper as built (GZ1 to GZ8, GZ13 to GZ18, GZ25, 12 Dec 2026)

The owner's cards for this slice are in [the section above](#the-colonys-paper-what-was-checked-and-the-owners-answers-12-dec-2026). RimWorld was
open, so the sounds were made on the processor beside the game; the pictures cost US$0.24 of the US$1 cap (five, one try each). Each picture and
sound shipped was the agent's stand-in until the owner picked on the Picks page, the same day: every picture's one try, the pages
sound's try 263, and the typewriter's try 263 in place of the stand-in 262 (Radio Framework 0.405.1).

**What was built** (agent's choices [A] unless marked):

- **The rules** are game-free (D'thorga Framework's `GazetteRule`, with its tests): an issue every **5 days**; **3 stories for a novice editor, up
  to 13 for a master** (3 + half the Intellectual skill); the front page by **lives first, then a tier (raids, threats beaten, towns fallen,
  nuclear strikes and new owners before the rest), then silver**, ties by kind, day and name, so the same facts give the same paper. A late
  editor reaches back **15 days** at most. Harvest news when a heard town's growth is **15 %** from its ordinary over the period (the
  economy's own cause threshold), frost when frost took any.
- **What is told** [O, card 1]: the economy notes each event as it happens (a trader party, a robbery, a trade, a town hit, a new owner, people
  lost, a nuclear strike, a town fallen, a ship turned back by storm) into a short saved list cleared at each issue; the gazette keeps each heard
  town's totals at the last issue for harvest and frost by difference (a smaller total means the quadrum turned, so all of it is new). **Heard
  towns only**, except a big event (a raid, a threat, a fall, a strike, a new owner) at an unheard town, told as "a town to the north", with no
  name. Births, deaths and weddings come from the radio's life news; deeds, raids, threats beaten and the sky's events from the game's tales,
  marked by kind in XML (`GazetteTaleExtension` on each TaleDef, so another mod's tale can join); arrivals and departures from the colonists
  at the last issue against now. Nothing is made up.
- **The typewriter desk** [O]: 2 by 1, after **Typewriting** (500 points, industrial, after Smithing [A]), WoodLog 40, Steel 30, a component.
  Its bills wait until an issue is due (the Framework's bill gate) and its inspect text says when. **Type an issue with carbons**: one newsprint
  and one carbon paper, **five copies** (a top copy and four carbons, the low end of four to six legible [gen]), 3500 work; **Type an issue**:
  one newsprint, one copy, 2500 work. Intellectual skill [O, card 2], the game's Research work type. The first issue asks for the paper's name
  [O, GZ4], "The <colony> Gazette" filled in; it is renamed from the Ledger.
- **Carbon paper** [O, cards 4 and 5]: by hand at a crafting spot, one newsprint and a log burnt for soot, 4 sheets in 1500 work; at the **ink
  and coating bench** (2 by 1, 400 W, after Typewriting and Electricity), 5 sheets in 600 work.
- **A copy** [O, card 6]: a book of its issue, 0.08 kg (a fifth of a newsprint bundle), worth 0.6 silver, deteriorating at 3 (the game's own,
  outdoors). **Reading** sets its joy for each reader before the game reads it (no Harmony): **1 for fresh news, 0.25 once read or old**; read
  through after about an hour (2500 reading ticks), when it is marked read. **Front-page pride** [O, GZ8]: the first reading of an issue whose
  front story is a deed, a big kill or a wedding gives its colonist "In the paper" (+4 for 4 days) and their friends "{0} in the paper" (+2
  for 2 days).
- **The Ledger's Gazette page** [O, GZ6]: every issue, newest first, drawn as a typed page (the UI kit's typed-paper colours), the front story
  with its colonist's portrait, each line taking the camera to whom or where it tells of, and the region's output by quadrum; kept for the
  almanac's years. **Measured size**: about **0.75 KB a full issue** (the rule's test holds it under 1 KB), so 20 years (240 issues) is about
  **180 KB**; the readers of the last ten issues are kept for "news is news once".
- **Old copies** [O, card 5]: old after **two newer issues**, when a copy is drawn yellowed. Three of the game's own special filters, under
  Books, serve every way out, so a stockpile, a rack, a refueller and a bill ask one question: **allow old newspapers** and **allow fresh
  newspapers** in any storage tab, and a hidden one for the rack. **The news rack** [O, card 7]: 2 by 1, storage like the game's shelf, whose
  fixed filter takes the newest five issues only, so haulers carry older copies off it by the game's own hauling; five copies a cell [A].
  **Kindling** [GZ16]: every fuel list that names logs takes old copies, **never fresh ones** (else colonists burn the nearest, unread),
  each a fifth of a log (the Framework's fuel-per-unit part, a prefix on `CompRefuelable.Refuel` that counts them before the game's own
  one-per-item). **Pulping back** [GZ15], with D'thorga Farming: 25 old copies to **4** pulp at the vat (about four fifths), 600 work; kept
  in the Radio's `Mods/PhobosFarming` folder, which owns the copy, so Farming has no new version. **The newspaper file** [O, card 6's note]: a
  box file holding up to 40 old copies, one book on a shelf, filled from a button on an old copy (or on a file) and emptied by another,
  through the Framework's book holders as the research papers' folder is.
- **Cost**: nothing per tick. Once a game day the notes older than 15 days are let go. An issue is one pass over the notes, the period's tales,
  the colonists and the heard towns. The filters are two integer comparisons a copy, and the paper's store is kept, not looked up.
- **Sounds**: S253 (typing, played whole and again while an issue is typed) and S256 (pages turned, once as a reader opens a copy), on the
  processor, offered on the Picks page.
- **What a next game would need** (the shared rule): `GazetteRule` is game-free (ranking, fitting, keeping, harvest by difference); the
  rest is RimWorld's tales, books, storage filters, bills and Ledger.

## More printing: what was checked and the owner's answers (12 Dec 2026)

**What was checked in the code** [C, 12 Dec 2026], before the cards:
- **The broadcast evening is `RadioBroadcast`** (`src/PhobosRadio/Services/RadioWorld.cs`), with its recreation in
  `src/PhobosRadio/Work/RadioEvenings.cs`, so the "What exists today" row is right about the file and only lacked its folder.
  `EveningCall.cs` is a private call to someone close who is away (RN8), not the broadcast.
- **Nothing in our economy shapes what a caravan carries** today: the living economy keeps each town's totals and its shop
  (`TownGoods.Stock`, the settlement's own trader stock), and road parties stock themselves as the game does. So GZ11 needs a way of its own.
- **The game has no soot, oil or wax** (checked in slice 3, and again for wax, ink and stencils with `query-defs.py`). Chemfuel is
  0.05 kg and 2.3 silver a unit; newsprint is 0.4 kg and 2.2 silver; a copy is 0.08 kg and 0.6 silver, five to a bundle.
- **A bill's ingredients can follow the bill** without Harmony: the game asks the recipe's worker for each count with the bill in hand
  (`RecipeWorker.GetIngredientCount`), and its "do X times" count is the bill's own (`Bill_Production.repeatCount`). The work of a batch
  cannot (the bill's work amount is not the worker's to answer), so a batch takes the same work however many it prints: setting up a run
  is most of a short one's time [A, a simplification].
- **A bill's work is one figure on the worker's job** (`JobDriver_DoBill.workLeft`, public), so a second pair of hands can take it down
  too, with no patch.
- **A powered work table already shows in the radio's machine noise** by its class (`MachineNoise.xml`: a work table, clicks of its
  motors, quiet while nobody works it), so the press needs no tag of its own there.
- **A recipe cannot be hidden by a setting** with any hook the game asks (its availability reads research and memes only), so the
  stencil setting changes the Defs at start-up, and takes effect after a restart.

**The owner's answers, by card, 12 Dec 2026** [O], each with every option offered:

| Question | Options offered | The owner's answer |
| --- | --- | --- |
| How an issue reaches the duplicator and the press | **Stencil typed at desk** (Recommended): the editor types the issue onto a stencil at the desk, or a stencil of the newest issue later, and the duplicator prints from it; the press prints the newest issue straight from the desk's copy · No stencil step: both print the newest issue directly · Stencils for both: the press needs a plate made from a stencil | **Stencil typed at desk**, "with the option for players who wish to disable said step as a setting available for them" |
| Research | **Two projects** (Recommended): Duplicating after Typewriting, Rotary printing after Duplicating and Machining · One project · No new research | **Two projects** |
| How many copies a batch prints | **The bill sets it, capped** (Recommended): the bill's own count, up to 25 a batch at the duplicator and 200 at the press, as the paper and ink allow · Fixed 25 and 200 · Fixed 50 and 500 | **The bill sets it, capped** |
| What ink is made from | **Chemfuel and wood soot** (Recommended): chemfuel as the mineral oil and wood burnt for its soot; the stencil's wax from chemfuel · Wood only, by hand too · Chemfuel only | **Chemfuel and wood soot**, then the owner's note: "Simply use wood as the stand-in for soot. Unless we can opt for some kind of other simplification?" |
| The soot, asked again on that note | **Chemfuel alone** (Recommended): lampblack is by name the soot of oil burnt in lamps, so one input · Wood for soot and chemfuel · Wood, or a loaded mod's charcoal | "Alright, we'll consume chemfuel as a bill for lampblack and maybe even wax, I feel that makes up for the replacement of two ingredients instead. We'll need new art then, possibly." |
| Who buys copies | Traders and caravans (Recommended) · **Also by radio subscription**: a town that hears you on the air subscribes by radio mail, a small payment an issue · Visiting traders only | **Also by radio subscription** (against the agent's lean) |
| What a town learns, and what it changes | Needs, from its shop (Recommended): the issue prints what the colony is short of, and the town's next caravan brings more of it, moved from its own shop · **Needs and your prices**: as that, and its traders pay a little closer to the prices you print · Goodwill only | **Needs and your prices** (against the agent's lean) |
| Split the slice | **4a now, 4b next** (Recommended): ink, stencils, the duplicator and the press now; the evening air, selling and towns learning next · All at once · 4b first | **4a now, 4b next** |

**What the answers change in the rows:**
- **GZ19**: a stencil is typed at the desk and printed from at the duplicator; **a setting, on by default, keeps that step** ("The duplicator prints from typed
  stencils"), and with it off the duplicator prints the newest issue with no stencil, as the press does.
- **GZ25**: **lampblack and wax are their own items, each made from chemfuel** at the ink and coating bench; ink is lampblack ground into
  chemfuel, and a stencil sheet is newsprint waxed on the bench's heated rollers. The carbon paper bills stay as built.
- **GZ10**: towns in reach of the evening air may **subscribe by radio mail** besides buying from traders and caravans (4b).
- **GZ11**: a town learns **your needs and your prices** (4b).

### The printers' design and cost (4a) [A unless marked]

**Items** (one item sheet of pictures):
- **Lampblack** [chem]: the soot of chemfuel burnt in a smoky flame and caught on a cold plate. **10 chemfuel (0.5 kg) give 2 units
  (0.05 kg each, 0.1 kg)**: a fifth of the oil's mass caught as soot. Old lampblack yields were low, the rest burning away as gas; the fifth is
  authored, **for the owner, a chemist, to check**.
- **Paraffin wax** [chem, a simplification]: the heavy waxes separated from chemfuel. **5 chemfuel (0.25 kg) give 1 unit (0.1 kg)**. Real
  paraffin wax comes from crude oil's heavy ends, not a refined fuel; chemfuel stands in for the oil it was made from.
- **Printing ink** [chem]: lampblack ground into a mineral oil, as newspaper ink really is (carbon black in mineral oil, about a fifth
  pigment). **1 lampblack and 4 chemfuel give 5 tins** of 0.05 kg each. **A tin prints 25 copies** [gen: about 2 g of ink a copy of four
  broadsheet pages].
- **Stencil sheets**: newsprint drawn through warm wax on the bench's rollers. **1 newsprint and 1 wax give 10 sheets.** Real stencils
  were waxed tissue of long fibres [gen]; newsprint stands in.
- **A stencil**: a sheet typed with an issue at the desk, carrying its issue as a copy does. It **prints one batch** (up to 25 copies)
  and is used up [A; in life a stencil lasted hundreds, gen]. A stencil of an old issue (two newer out) is refused by the duplicator's
  bills, by the game's own special filter, as old copies are by fuel.

**Research** [O: two projects]: **Duplicating** (800, industrial, after Typewriting and Electricity, since its ink and stencils come from
the powered bench) gives the duplicator, lampblack, wax, ink, stencil sheets and the desk's stencil bill. **Rotary printing** (1500,
industrial, after Duplicating and Machining) gives the press.

**The duplicator** (GZ19): a drum on a stand, 2 by 1, cranked by hand. **One pair of hands**: one crank (the many-hands rule's exception).
- **Print copies from a stencil**: the bill's count is copies; a batch prints up to **25**, taking a stencil, a newsprint for each
  five copies and a tin of ink for each 25 (both rounded up), and the copies are of the stencil's issue. 1500 work, the game's
  crafting skill [A].
- **The duplicator motor** (after Electricity, 150 W [gen: a small electric duplicator]) drives it at full pace while powered; by hand it
  goes at 40 % (the game's own speed for a table worked without power, as the pulp vat). Drawn on it (the rule that an upgrade and its
  picture agree), through D'thorga Framework's `CompPhobosUpgradeMotor` as the vat's motor is.
- **With the stencil setting off**: no stencil is taken and the copies are of the newest issue; its bills wait until there is one.

**The rotary press** (GZ20): 3 by 2, powered (2 kW [gen: a small sheet-fed press's motors]), after Rotary printing.
- **Print copies**: the bill's count is copies; a batch prints up to **200**, a newsprint for each five and a tin for each 25, of the
  newest issue. 6000 work.
- **Two pairs of hands** [O, GZ20]: by `ManyHandsRule`, a 3 by 2 machine takes two colonists, one feeding the paper and one taking the
  copies off. The colonist at the bill feeds; a second, sent by a work giver of D'thorga Framework's, stands at the press and takes the
  same job's work down beside them, so two print a batch in half the time. **One alone still prints, at half the pace** [A: a bill that
  waits for a second worker could wait for ever, and the record's "needs a crew of two" read as "is made for"].
- **Needs a room**: its bills wait while it stands outdoors, or in a room open to the sky, and its inspect text says so. Read when the
  game asks whether its bills may be worked, from the room the game already keeps for its cell.
- **Loud** [gen: printing presses run at about 85 to 95 dB(A) up close]: **92 dB at a metre** through `CompPhobosLoud`, as the chipper.

**Cost**:
- **Nothing per tick** while nobody works them. A worked duplicator or press is the game's own bill work.
- The press, while worked: its loudness looks at people once every 250 ticks (the chipper's part); its helper's job is one subtraction a
  tick on the feeder's work figure. The helper's work giver looks at the map's presses only (by Def, the game's own list), and a press's
  feeder through the game's reservation of the press.
- The room is the game's own, read only when bills are asked about.
- The stencil setting runs once, at start-up.
- **Save**: a stencil carries its issue as a copy does (about 0.75 KB), and there are only a few.
- **No `perf.py` recording is asked**: nothing here runs per tick for a map.

**Hundreds of copies and old copies** (the hand-off's question): slice 3's ways take any copy, so a press's 200 are dealt with as five
were. A batch of 200 is 16 kg of paper; the rack holds the newest five issues, five copies a cell, and the rest go to stockpiles,
the vat (25 old copies to 4 pulp) or the stove. **A press is for selling** (4b): with a town buying only a few of each issue, a colony
that prints 200 of every issue will pile them up, and that is the player's choice of bill count, which the bill shows. Nothing is made
from nothing: 200 copies are 40 bundles of newsprint.

**The balance check** (mods/AGENTS.md, for 4b to finish): a copy's value (0.6 silver) is set by slice 3. Five copies (3.0) take one bundle
of newsprint (2.2) and a fifth of a tin of ink, so a printed copy is worth about a third more than its paper, which is the work. Whether
selling copies beats the vanilla economy is decided by how many a town buys (GZ10), in 4b.

## More printing as built (4a: GZ19, GZ20, GZ25's ink and stencils, 12 Dec 2026)

Built in the Radio Framework 0.406.0 with D'thorga Framework 0.621.0, as the design above says, with these differences and additions:

- **The setting is "The duplicator prints from typed stencils"** (Radio settings, on by default, takes effect after a restart), not
  "Stencils for the duplicator". With it off, the start-up step takes the stencil out of the print bills and takes the stencil bills
  off every table.
- **The desk gates each bill, not the whole desk**: the stencil bill may be worked once the paper has an issue, while the issue bills
  still wait until one is due. D'thorga Framework's bill gate gained a per-bill answer, read by one postfix on the game's
  `Bill_Production.ShouldDoNow` for our own work tables only. A stencil typed while an issue is due writes that issue first.
- **Copies now stack, 25 to a stack, by issue** [A]. The game's books never stack, and a press's 200 copies would have lain one to a
  cell. Copies of the same issue and paper stack; a split stack keeps its issue. Slice 3's ways take a stack as they took one copy.
- **The file keeps one copy of each issue** [A]: "File old copies" files one of each issue not already in a file (including a wanted
  book) and leaves the rest of a stack for the rack, the vat or the stove; with nothing new to file, it says so.
- **A batch's work is fixed**, 1500 at the duplicator and 6000 at the press, however many copies the bill asks for (the
  simplification above). The bill's count goes down by every copy a batch printed.
- **The press's second pair of hands** is D'thorga Framework's new bill crew (`BillCrew.cs`): any work table with the crew comp takes
  a helper for each hand beyond the first, by `ManyHandsRule` from its footprint. The helper stands at the side of the table away from
  the feeder, works at the feeder's job with their own crafting speed, and learns the bill's skill.
- **The motor sits on the plate under the crank** (drawn at 0.3 of a cell), checked laid on the duplicator's picture.
- **Pictures** (US$0.237, five images, the owner's picks on the Picks page): the duplicator, its motor and the press, and two item
  sheets (lampblack, wax and ink; stencil sheet and stencil), each cut by `scripts/art/cut_sheet.py`.
- **Sounds** (S254, S255): made on the processor beside the running game, three tries each; the owner picked try 272 for the duplicator and 273
  for the press (the Picks page, shipped in 0.406.1), in place of the stand-ins (271 of each) of 0.406.0.
- **Test rows 2306 to 2316**; the duplicator's prints, the press's prints and the bill crew note themselves when seen.
- **Still a design (4b):** the evening air (GZ9), selling copies with radio subscriptions (GZ10), towns learning your needs and
  prices (GZ11). The relays cross-link waits for GZ9.

## The evening air, selling and towns learning: the owner's answers and the design (4b, 12 Dec 2026)

**What was checked in the code** [C, 12 Dec 2026]:
- **Who hears a broadcast**: `RadioDiplomacy.InReach(map)` lists one town of each faction that talks that the home's stations reach by voice,
  **relays included** (`FactionDoctors.ReachFor` through `RelayNodes.BestChain`), kept an hour; the station's reach list and the world map's
  contact arcs read the same list. The evening ends in `RadioBroadcast.End`, which already tells the colony's caravans in reach.
- **A town's payment has a way already**: the supply contracts pay a town's dues to the colony's caravan there, else into an account the
  colony keeps with its people, else the town owes them until one of those exists (`SupplyContracts.Pay`, `Daily`).
- **A trader's better price has a way already**: `TraderCalls.PriceFor` raises what a caravan pays for goods it wants, never above what
  the same trader would sell them for, so nothing can be bought back at a profit.
- **The trade window gives each issue its own row**: rows are grouped by `CanStackWith` (`TransferableUtility.TransferAsOne`), and copies stack
  by issue since 4a, so a row can be held to a town's few copies of that issue.
- **A town's shop is its trader's stock** (`TownGoods.Stock`), made by the game when first asked; **a town's size** is D'thorga Framework's
  `TownKinds` (village, town, large town, city).
- **An issue prints no needs or prices yet**: 4b adds both.

**The owner's answers, by card, 12 Dec 2026** [O], each with every option offered (all seven took the agent's lean):

| Question | Options offered | The owner's answer |
| --- | --- | --- |
| How many copies of each issue a town buys | **By size, 2 to 6** (Recommended): a small town 2, a big one up to 6, older issues for a tenth, the trade row stops there · 5 each, any town · By size, 10 to 25 | **By size, 2 to 6** |
| What a subscribed town pays an issue | **By size, 5 to 15** (Recommended): it prints its own copies, so it pays for the news, not the paper; five towns at 10 come to about 10 silver a day · Copies' worth, 1 to 4 · Flat 10 | **By size, 5 to 15** |
| What an issue prints as the colony's needs | **Worked out, you can change** (Recommended): up to three goods the colony is honestly short of, from its stock against its people; strike one or add your own · You pick them · Worked out only | **Worked out, you can change** |
| How much more a town that read it pays for the goods you print for sale | **A tenth more** (Recommended): ×1.1, never above what they would sell the same thing for · A quarter more (×1.25, a trader's own wants) · A twentieth more | **A tenth more** |
| How much a caravan brings of your needs, and from where | **A quarter of its shop** (Recommended): moved out of the town's own shop, so nothing is made from nothing · Half of its shop · A fixed amount, made | **A quarter of its shop** |
| Which towns hear an issue on the evening air | **Those your radio reaches** (Recommended): one town of each friendly faction your stations reach by voice, the station's reach list · Every town in a set range · Only subscribed towns | **Those your radio reaches** |
| Goodwill for a town that reads you regularly | **+1 every 6 issues** (Recommended) · +1 every issue · None | **+1 every 6 issues** |

### The design (4b) [A unless marked]

**GZ9, the evening air.** When a broadcast evening ends (one heard long enough to count, the game's own rule for the colony's caravans), the
newest issue is read on it:
- **The colony hears it**: the front-page pride (GZ8) comes from it, once an issue, as from the first copy read.
- **The towns in reach hear it** [O: those your radio reaches]: each town `InReach` lists, not hostile, learns the issue (its needs and its
  prices, GZ11). A better antenna or a relay reaches more ([relays](../radio/radio-advice-and-relays.md#relays)).
- **A town that hears it may ask to subscribe** [O: also by radio subscription]: the first time a town hears an issue, it writes asking for
  the paper (a letter with Subscribe and Not now, its price in it). One town asks per evening, the nearest. A town told "not now" asks again
  ten issues later.
- The Log says who read which issue, and how many towns heard it.

**GZ10, selling copies.**
- **Subscribers** [O: by size, 5 to 15]: at each evening the newest issue is read, every subscribed town in reach gets it, once an issue, and
  pays: a village 5 silver, a town 8, a large town 11, a city 15, by the supply contracts' way (to the colony's caravan there, else the
  colony's account with its people, else owed). A subscribed town out of reach that evening gets nothing and pays nothing. **+1 goodwill
  every 6 issues paid** [O]. The Ledger's Gazette page lists subscribers, each with an end button.
- **Copies to traders** [O: by size, 2 to 6]: a town's trader (its caravan on the colony's map, or the town itself when the colony's caravan
  visits) buys at most a village 2, a town 3, a large town 4, a city 6 of each issue, counted across visits; the trade window's row stops
  there. **A copy of an old issue sells for a tenth.** A town that buys an issue learns it, as one that heard it.

**GZ11, towns learn your needs and your prices.**
- **The issue prints the colony's needs** [O: worked out, you can change]: up to three goods it is short of, from the stock its homes count
  (the game's own resource counter) against its people, by a table of goods in XML (`GazetteNeedDef`): medicine, food, components, steel,
  chemfuel, cloth and wood, each with an amount a colonist and a least amount. The shortest first. **On the Ledger's Gazette page the player
  sets each good to "if short", "always" or "never"**; "always" goods come first.
- **The issue prints what the colony has plenty of, for sale**: the three goods whose stock is worth the most, leaving out silver, the needs
  and goods traders do not buy.
- **A caravan from a town that knows an issue no older than three issues** brings, for each need, **a quarter of what its town's shop holds
  of it**, taken out of the shop [O]. A town with none of it brings none, and the caravan's message says what it brought. Its traders pay
  **a tenth more** for the goods the issue printed for sale [O], by the traders' own price rule (never above their own price), and so does the
  town when the colony's caravan trades there.

**Cost** (performance first):
- **Nothing per tick.**
- **Once an issue** (five days or more): one read of each home's resource counter, which the game keeps already, for about seven goods and
  the three most valuable stocks.
- **Once a broadcast evening**: the reach list, kept an hour and already worked out for the station's tab and the world map; a short walk
  over the towns in it.
- **In the trade window**: one look per row and price, at a small set kept for the session's trader; the town a caravan comes from is looked
  up once per trader.
- **Once a trader caravan arrives**: one look at its town's shop. Where the shop's goods cannot be read (Radio 0.572.2, `SellerGoods`), the caravan
  brings nothing more and no message says what it had; one red error names the item or the town. No error may leave that patch: the game would send a
  queued caravan again each tick ([the mistakes page](../../modding/mistakes.md#an-error-after-an-incident-sends-it-again)).
- **Save**: one short line a town that knows the paper (its issue, subscription and copies bought of the last few issues), and the player's
  choices for the needs: a few hundred bytes in all.
- **No `perf.py` recording is asked**: nothing runs per tick, per frame or across a map.

**The balance check** (mods/AGENTS.md): five subscribed towns at about 10 silver an issue bring about 10 silver a day, for one colonist's
evening at the desk and the issue's writing; copies to traders are at most 6 an issue at 0.6 silver. **Neither beats the vanilla economy**:
a crafting colonist makes far more a day. What the colony gains most is the needs brought and the tenth more paid, both from goods that
exist already. Nothing is made from nothing: a caravan's extra goods leave its town's shop.

### 4b as built (12 Dec 2026)

Built in the Radio Framework 0.407.0 with D'thorga Framework 0.622.0 as designed above, with these details [A]:
- **The goods' table** (`GazetteTowns.xml`): medicine 3 a colonist (at least 6), food 16 nutrition a colonist (about ten days; at least 30;
  a caravan brings raw food), components 2 (6), steel 40 (150), chemfuel 15 (50), cloth 20 (50), wood 50 (150). A stock is offered for
  sale only when worth 100 silver or more.
- **A caravan acts on its town's issue** while it is no more than three issues old; its town is its faction's town nearest the colony.
  It is caught as the game makes it, by a prefix and postfix on the game's trader caravan incident that never skip it.
- **The trade window's copy row** stops at the town's few through postfixes on the row's own limits; the tenth for an old copy and the
  tenth more for goods for sale are in the traders' one price rule (`TraderCalls.PriceFor`).
- **A subscription's later payment** shares the supply contracts' line, now worded "has paid what it owed you".
- **Test rows 2317 to 2326**; each but the last notes itself when seen.

## The towns' own papers: the owner's answers and the build (GZ27 to GZ31, 30 Dec 2026)

**What it is:** large towns print newspapers of their own. Four ways bring them to the colony, and what they print about it is felt. Built in Signals and Society 0.617.0, slices `tp-s1` to `tp-s3`. It is also
SI5 of [signals intelligence](../signals-and-defence/signals-intelligence.md) (slice `si-s3.6`): the cheapest ear is their newspaper.

### The owner's answers

By card, 30 Dec 2026 [O], each with every option offered; the chosen one is in bold.

| Question | Options offered |
| --- | --- |
| What should this session do? | **Design, then build (Recommended)** · Design only for now · Only what they broadcast · Leave it waiting |
| Can a town's paper print something that isn't so? | **Leaves out, never lies (Recommended)** · Shrinks its own losses · Claims victories too |
| Which towns print? | **Large towns and cities (Recommended)**, and each faction's main town whatever its size; tribal and medieval ones never · Every town but villages · Main towns only |
| How may papers reach the colony? (any number) | **Swapped for your gazette** · **Sold by traders** · **Read out on the air** · **Carried by raiders** |
| What comes of being written about? | **Moods and a little goodwill (Recommended)** · Moods only · Nothing but reading |

### The parallel

- **Editors swapped papers for nothing.** The United States' Post Office Act of 1792 let printers send each other their newspapers free of postage
  ([Smithsonian National Postal Museum](https://postalmuseum.si.edu/exhibition/binding-the-nation/the-post-and-the-press)). Here a town that takes the colony's paper sends its own back, and prints a line of ours.
- **An enemy's papers are bought openly.** In the Second World War, American librarians in neutral Lisbon bought newspapers and books of the Axis countries for the intelligence services
  ([American Heritage](https://www.americanheritage.com/librarians-war), [Time](https://time.com/5752115/world-war-ii-librarians/)). Here a trader carries an enemy town's paper, and an enemy reads its own out for all to hear.

That a gap in a paper tells a careful reader something is our own use of it, not those sources'.

### The rules [A unless marked]

- **Every line is true** [O]. A town prints what [its notice board](research-letters-and-payback.md) would say of itself and its neighbours, the war news it would know of, and what it has heard the colony did. It can be wrong
  only by being late.
- **Its slant puts some topics first and leaves others out**, by its people's beliefs (GZ27): six slants in `Defs/Radio/TownPapers.xml`, by meme. A town that fits none prints all it has room for. No Ideology, no slants.
- **Our reader sees the gap**: "Not a word about the 6 people they have lost." It is said only of what the slant left out, never of what found no room, and only where the colony has heard how that town fares.
- **Room**: five stories for a village or small town, seven for a large town, nine for a city, two of one topic at most, and one small notice besides.
- **A town prints every five days**, each on a day of its own. The issue is made when it first comes near the colony, and tells of that day [a simplification: an issue nobody of ours meets is never made].
- **What the colony did** is news for 20 days: a raid beaten off, a missile that struck a town which knows whose it was, and help a town had. The people it befell know the next day; others within 40 tiles hear as their boards do.
- **It is read once by those who live there** [a simplification: goodwill moves when the issue reaches the colony]. The town's faction, and others with a town within 12 tiles that are no enemy of it, think a point better or
  worse of the colony: **once a quadrum for each faction** [O], and never below -70. A raid beaten is good news only to the raiders' enemies.
- **No notice comes for any of it.** A paper waits in the Ledger, and on the intercept desk's button.

| Way in [O] | What comes | When |
| --- | --- | --- |
| Read on the air | The front page. Friend or enemy, in clear | Between 18:00 and 22:00 by the town's clock, if somebody at home listens and makes it out; four an evening for each home. A faction's main town reads on shortwave too |
| Swapped | The whole paper, straight to the Ledger | Once for each of our issues, on the evening it is read to a town that takes it |
| Sold by traders | A copy to read, rack, burn or pulp | The three printing towns nearest the trader within 40 tiles, and the nearest hostile to the colony |
| Carried by raiders | A copy | On whoever has the raid's radio: their town's, or their main town's |

### The four questions

- **Lets** the player hear a town in its own voice, know an enemy's side of a fight, and learn how a far town fares without a spy.
- **Stops** nothing.
- **Changes** the trader's bag, the evening watch and the dead raider's pockets into sources. Deeds near other towns now have readers.
- **Noticed by** the colonist named, who is proud; the factions who read it; the Ledger; the intercept desk.

**Risk: low.** The worst is a point of goodwill in a quadrum for each faction, with a floor. So there is no setting of its own.

### The screen, in seven lines

1. **Who opens it, and why:** the player, from the intercept desk, the Ledger or a copy, to see what others print. 2. **The one thing it must show:** the page. 3. **What can be done:** choose a paper; click a story to go to its
place or person. 4. **Empty:** says the three ways papers come. 5. **Too much:** the list and the page scroll; 60 issues are kept, three of a town. 6. **Refused:** the desk's button is grey and says why. 7. **Colour
never alone:** an enemy's paper has a red edge and a tooltip, a new one the word.

### Cost and saved data

- **Nothing ticks.** An issue is one look at one town's notices; those made in one moment share the pass over the world's market. Once a day the towns that print are listed; each look of the ears then compares two numbers for each. The dev action **Papers: what every printing town would
  print now** gives the time for all of them. No figure is measured in the owner's game yet.
- **Saved**: up to 60 issues of about 1 KB each [A], the deeds of 20 days, and a number for each faction. `python scripts/query-save.py lists town-papers` and `paper-deeds` read them. Safe to add mid-game; an older version
  drops them, and the copies with them.

### What a next game would need

Towns with facts of their own and a slant to choose by; `TownPaperRule` (ordering, room, the gap, goodwill) is game-free. The sources of the facts and the ways in are RimWorld's.

### Left out

- **The digest by radio mail** (GZ29): the swap brings the whole paper, so there is nothing to shorten.
- **The academy's pages** (RW25) are `rw-s15`, which no longer waits for this.
- **An almanac of their claims against what was so**: nothing they print is untrue.

## The owner's answers (11 Dec 2026, by card)

Every option offered is here; what was chosen is bold.

| The question | Options | Chosen |
| --- | --- | --- |
| 1. Who writes the papers? | **Both, colony's first** · Colony's own paper only · Towns' papers only | **Both, colony's first** (the agent's lean) |
| 2. What is a paper in play? | **Printed copies + archive** · A Ledger page only · Printed copies only | **Printed copies + archive** (the agent's lean) |
| 3. How often does an issue come out? | **Every 5 days** · Every day · Once a quadrum · Editor decides | **Every 5 days** (the agent's lean) |
| 4. What else should a paper do? (any) | Front-page pride · Copies sold to towns · Towns learn from it · Read on the evening air | **All four** |
| 5. Old copies: how do we keep them from piling up? (any) | Pulped back into paper · A news rack holds them · Old copies as kindling · Copies yellow and crumble | **All four** |
| 6. What grades of printing furniture? | Three grades · Two grades · **Three + computer printer** | **Three + computer printer** (against the agent's lean of three) |
| 7. What are copies made from? | A small paper step · Wood straight to copies · Use another mod's paper | **A small paper step, plus a wood chipper wanted for its own sake, and a tie-in with D'thorga Chemistry, perhaps behind a setting or settings** (the owner's own answer) |

## The owner's answers on the Decisions page (11 Dec 2026)

Every option offered is here; what was chosen is bold.

| Id | Question | Options | Chosen |
| --- | --- | --- | --- |
| GZ-a | Where do the chipper and paper live? | D'thorga Farming · The Radio Framework, with the gazette · A new small mod | **D'thorga Farming** (the agent's lean), with the owner's note: "The paper press itself should go to Radio Framework, and the concept of Paper Pulp goes to Framework, maybe? Because without the Wood Chipper, players will have the option to make pulp by hand at suitable crafting stations or even the crafting spot, just by default." |
| GZ-b | What else should wood chips do? (any) | Boiler and stove fuel · Mulch for fields · Bedding for animals · Only paper for now | **Boiler and stove fuel, and mulch for fields** (the agent's lean) |
| GZ-c | The chemical way: behind a setting? | A setting, on when Chemistry is loaded · A setting, off · No setting | **A setting, on when Chemistry is loaded** (the agent's lean) |
| GZ-d | How many issues does the Ledger keep? | All · The last 5 years · The last year | **The last year** (against the agent's lean of all). **Corrected by the owner the same day**: "the Almanac and the number of years it is archived for are already a setting as determined by the player. I just thought the setting for newspaper archival years were to now be based off that as well." The almanac's 20 years was a fixed figure in code (`AlmanacRule.YearsKept`, the owner's card of 10 Dec), so on the owner's card it becomes a player setting, and the paper follows it |
| GZ-e | The paper's name? | The player names it at the first issue · A name of ours, renamable · No name | **The player names it at the first issue** (the agent's lean) |
| GZ-f | Enemies learning: what can they learn? | Raid timing only · Timing and what to target · Nothing; drop GZ12 | **Timing and what to target** (against the agent's lean of timing only) |

**Linked from [mail and data from anywhere](remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X23: the paper read on a screen at any desk.

**Linked from [the F-35B](../aircraft/vehicle-f35b.md)** (23 Dec 2026, design only): a strike, a raid thinned in the air, a lost jet and a pilot brought home are stories the gazette may tell, from what was seen (JS15: strike reports are built, Framework 0.940.0; the gazette does not read them yet).

**Linked from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): story kinds for a cure given or withheld and a poisoning traced. That record's cards were answered on 24 Dec 2026; rows here change with the slice that builds them.

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV56: a sleeve's death is not an obituary; returns, copies and arrivals by link are news; the paper is a witness to dealings.

**Linked from [D'thorga Genomes](../medical/genomes.md)** (29 Dec 2026, design only): births, deaths and marriages are gathered already (GZ1); a claim to be an heir and a named heir would be new facts (GN54, GN69). A kin secret printed is known to whoever reads the issue (GZ12; GN24).

**Linked from [research, letters and payback](research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026): **GZ28 governs the board** (RW29): each notice holds what its poster knows, with its age, and two towns may disagree honestly. The towns' digest (GZ29) would be read there. **The colony's own paper prints a pick of the board in each issue** [O, card `rw-board`, 29 Dec 2026: "Both", a live tab of the Mail and data window and the gazette]: each printed notice says its age, and the pick is as old as its issue. [Built in Signals and Society 0.590.0](research-letters-and-payback.md#rw-s5-the-board-signals-and-society-05900): two to six a page, kept in the issue's saved line as its ninth field. The towns' papers (GZ29) came in 0.617.0, whole, with no digest. The academy's pages (RW25) can go in them. The colony as a town's subject of study (RW7) reads only the facts GZ1 gathers.

**Linked from [the stock market](../world/stock-market.md#checked-against-the-other-designs)** (31 Dec 2026, design only): papers print the price table and the odds; they leave out and never lie, so no false news moves a price (slices `sx-s4` and `sx-s8`).

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (12 Dec 2026):** **slices 1 to 3 are built**: [the wood chipper](#the-chipper-as-built-gz22-12-dec-2026) (GZ22), in D'thorga Farming 0.14.0 with D'thorga Framework 0.618.0; [the paper](#the-paper-as-built-gz22a-gz23-gz24-12-dec-2026) (GZ22a, GZ23, GZ24), in Framework 0.619.0, Farming 0.15.0 and the Radio Framework 0.404.0; and [the colony's own paper](#the-colonys-paper-as-built-gz1-to-gz8-gz13-to-gz18-gz25-12-dec-2026) (GZ1 to GZ8, GZ13 to GZ18, and GZ25's carbon paper), in the Radio Framework 0.405.0 with Framework 0.620.0, its pictures bought (US$0.24); the owner's picks are in from 0.405.1. **Slice 4a is built** ([more printing](#more-printing-as-built-4a-gz19-gz20-gz25s-ink-and-stencils-12-dec-2026): the stencil duplicator GZ19, the rotary press GZ20, ink and stencils GZ25), in the Radio Framework 0.406.0 with Framework 0.621.0, its pictures bought (US$0.237). **Slice 4b is built** ([the evening air, selling and towns learning](#4b-as-built-12-dec-2026): GZ9, GZ10, GZ11), in the Radio Framework 0.407.0 with Framework 0.622.0. Still a design: GZ12, GZ21, GZ26 and the towns' own papers (GZ27 to GZ31). The owner answered seven cards and six questions on the Decisions page on
11 Dec 2026 ([cards](#the-owners-answers-11-dec-2026-by-card), [the Decisions page](#the-owners-answers-on-the-decisions-page-11-dec-2026)).
Each slice waits for the owner's word.

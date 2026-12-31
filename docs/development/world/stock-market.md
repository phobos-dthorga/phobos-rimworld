# A stock market, and betting on the world (31 Dec 2026)

**Status (1 Jan 2027):** built are the market (sx-s1 to sx-s4, Signals and Society 0.630.0), and shares in your own colony, betting and the betting habit (sx-s7 to sx-s9,
0.631.0). Their test rows, 4130 to 4164, wait for the owner. **Waits on:** a go for being found out (sx-s5) and for betting against a town (sx-s6). Two sketches are left.

**Where it came from:** the living economy's row [EC14](living-economy.md#the-rows), from the owner's words of 9 Dec 2026, "perhaps a stock market even", and
their card the same day, "yes, ours, a later slice". On 31 Dec 2026 they asked for the full design with question cards.

**The marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in our code; **[measured]** from a
replay of the owner's newest save; **[S]** a source says so ([sources](#real-parallels-and-their-sources)); **[gen]** general knowledge, not checked.

## Read this first

- **A share is a share of a town, not only of a faction** [O]. EC14 first said a faction. Replayed over 22 game years, a faction's output moves about 1 in 100 a quadrum, since its
  towns' weather cancels out. Its shares would sit still. **A town's shares move, and each move has a cause.** Factions stay as the steady place to store silver [O].
- **Nothing here is rolled.** Prices, payouts and bets are settled by what really happened. **What becomes of your shares in a war is the storyteller's pick** [O], from what the facts allow.
- **It can't be a money machine.** A cap for each town and a cost to buy and sell hold it. Buying every dip in six towns earned about 43 silver a year [measured].
- **You are paid from silver the town really has.** A poor town may be unable to buy your shares back.
- **Know first, act first.** Prices move on public news. A colony that listens well hears it before the market does.
- **You may profit from harm you cause, and be found out** [O].
- **Three things start switched off**: betting against a town, bets on people's lives, and holders with real power over your colony.
- **RimPacts and Vanilla Trading Expanded are off** in the owner's list. Vanilla Trading Expanded has a stock market of its own, moved by dice: EC15 covers it if it is ever switched on.

## What was built, where it differs (1 Jan 2027)

- **A window of its own, the Market**, not a page [O]: the Ledger's Market tab has four figures and the way in. See [the screen](#the-screen-the-market).
- **News takes at most one quadrum's leftovers off a price** [A]. SX3 took the event's whole cost, which could take a year's from one strike, and then give most of it back at the turn.
- **On the tape at once**: a strike, a conquest, a nuclear burst. War days and a neighbour's fall count in the price as they add up, with no line of their own.
- **A faction's papers are worth the sum of its towns' shares as it holds them now**, so a conquest moves both sides' papers by itself.
- **"Can pay" is any credit union you belong to** that works and has the silver, since your enemy's own is closed to you (SX12).
- **Blood** (SX12) is, within a year: a settlement or a caravan of theirs attacked, or one of theirs killed, by the game's own record; or a strike you were known for.
- **A payout under one silver waits** until it is a whole one. All of a quadrum's payouts into one account are one entry, so one statement.
- **An old game has prices at once**: the economy's kept outputs give each town up to eight quadrums of past.

**The colony, betting and the habit** (0.631.0), each [A]:

- **An old game has books at once too**: the game's own history of its wealth gives the growth of the last quadrums. Its trade and its dead are not known, so no bet counts those.
- **A whole faction puts in at most a fourth** of what its towns had left over, so a town's own silver stays the better offer.
- **What a holder asks is met as any call for supplies is.** Goods are paid for in full; help after a strike is a gift.
- **A breach ends early** once half the colony is its own again.
- **Which questions**: at most six an exchange, those whose past says least (nearest a chance of 0.35), one a town, at most two of a kind. The same world always asks the same.
- **What anybody wins goes to the account it was staked from**, also a colonist's.
- **Settled slips stay up for a quadrum.** Switching betting off gives open stakes back.
- **Which question a colonist backs** goes by who they are; which side, by their mood.
- **The one who sits with them** is a doctor, or a friend among their hauling: the same shape as our other care, and no new work type.
- **At a break the silver goes on the longest odds open.** With no book open they hold it for the next one.
- **Not in it**: the trace a bet against yourself leaves (SX31), which comes with sx-s5.

## What was measured

A replay (`python scripts/economy-replay.py`) of the owner's newest save on 31 Dec 2026: 469 towns, 16 factions, 89 quadrums. The price rules were tried on its results with a throwaway
script; sx-s1 builds them into the tool. **A save keeps no past strikes or wars**, so this is weather and trade alone, and real play will be rougher.

| Output against its usual | Typical | Liveliest 1 in 20 |
| --- | --- | --- |
| A faction, how far it strays | about 1 in 100 | one very small faction, 7 in 100 |
| A town, its worst quadrum | 5.5 below in 100 | 29 below in 100 |
| A town, its best quadrum | 4.8 above in 100 | 30 above in 100 |

**A town's share, starting at 100, over 20 game years**, by the rule of SX2:

| | Lowest | Highest |
| --- | --- | --- |
| A typical town | 91 | 114 |
| The liveliest 1 in 20 | 40 | 188 |

**Staged on a steady town**, since a save has none (an approximation; output cut by the economy's own damage figures):

| What happens | Price just after | A year later |
| --- | --- | --- |
| One strike | 94 | 96, then normal |
| Four strikes in one quadrum | 75 | 82, then above normal |
| At war for a year, two strikes a quadrum | 84, down to 45 | recovering over the next year |
| A nuclear strike | 75 | 94, then above normal |
| Taken by another faction | 75 | 86, then above normal |

**Two faults found and answered here:**

- **Chasing the worst-hit town on the whole planet earned 178 in 100 a year**, because a price that looks at the last year bounces back. A cap for each town and few towns in reach end
  it: with six towns, 1,000 silver in each and a 5 in 100 cost each way, buying every dip earned **43 silver a year in the middle case and 262 in the best of 300** tried.
- **A town that lost a third of its people read as worthless for half a year**, since its living costs were still those of the larger town. SX2 counts living costs by the people there now.

## The rows

### A. Prices

| Row | What | Lets, stops, changes, noticed by |
| --- | --- | --- |
| SX1 | **What is for sale** [O]. **Town shares**: a part of what one town has left over. **Faction papers**: the same for all a faction's towns together, dull and steady, a place to store silver | **Lets** you back a town or shelter silver. **Changes** which towns you care about. **Noticed by** the town, whose silver it is |
| SX2 | **What a share is worth.** A town lives on most of what it makes. **What is left over** belongs to its holders. Left over = output, less 0.8 of the usual output for the people it has now, never below zero [A]. Price = the last four quadrums' leftovers, at a yearly payout of 4 in 100 [A]. Every share starts at 10 silver [A]. This is why a small fall in output is a large fall in price, as it is for a real firm | **Lets** a frost matter to your purse |
| SX3 | **When it moves** [O]. At each quadrum's turn, from what the town made. **Between turns only on public news**: a strike, a siege, a conquest, a nuclear burst, a declared war. News takes off what that event costs in the economy's own figures, and the turn puts in the true sum | **Changes** the worth of hearing first |
| SX4 | **What you know.** The price you see is the last one that reached you, with its date. A far town's is older. The setting that shows every town's economy shows its price too | **Noticed by** your radio watch |

### B. Buying, selling and being paid

| Row | What | Lets, stops, changes, noticed by |
| --- | --- | --- |
| SX5 | **Through your credit union** [A]. A town sells its own shares and its faction's papers to members of its credit union. Order from the Ledger, by the radio desk, or with a caravan there. The silver leaves your account | **Changes** what an account is for |
| SX6 | **Exchanges** [A]. Large towns and cities, and each faction's main town, run an exchange: the towns that print newspapers. Theirs sells shares in every town within 40 tiles [A] that is no enemy of it | **Lets** a small region be one market. **Noticed by** the exchange town |
| SX7 | **Limits** [A]. At most 1,000 silver paid into one town at a time and 5,000 into one faction's papers; 5 in 100 to buy and 5 in 100 to sell. An order may name the worst price you accept | **Stops** it out-earning work |
| SX8 | **Payouts.** Each quadrum, your part of what was left over, into your account. It averages about 2.6 in 100 a year after costs [measured], a little above a deposit's 2 and far below a loan's 12, so buying shares with borrowed silver loses on the average | **Lets** silver earn quietly |
| SX9 | **Real silver.** What you pay goes into the town's vault, as a deposit does. What you are paid comes from the vault and then its shop's silver. Short, it buys back what it can, and the rest of your order waits | **Stops** silver from nothing. **Changes** a bad year: that is when nobody can buy |
| SX10 | **Outside your colony's wealth**, as deposits are, so shares do not draw larger raids [A] | **Lets** you shelter silver, at the market's risk |

### C. War and conquest

The owner, 31 Dec 2026: "What happens in the real world? I feel there should be multiple options, perhaps determined by the storyteller", and of conquest, "See my answer from before ^ ^" [O].

**What happens in the real world** is nearly always two steps: first everything is frozen, then somebody decides. So here too:

| Row | What |
| --- | --- |
| SX11 | **The freeze is at once.** The day a town's faction turns hostile, or a town changes hands, its shares can't be sold and payouts are set aside in its books. **Why this is not the storyteller's**: it answers a fact the same day, and you are told |
| SX12 | **What becomes of them is the storyteller's.** Each fate below is an ordinary incident any storyteller may pick, and only while its facts hold. Our code says which are possible, never which comes or when. No dice of ours |
| SX13 | **If no storyteller picks one**: peace gives back the shares and all that was set aside. After a conquest, the new owners honour them a year on [A], unless they are your enemy |
| SX14 | **A destroyed town takes its shares with it** [A, said to the owner in the card]. A faction's papers fall by that town's part, and are worthless when its last town is gone |

**After relations break:**

| Fate | Possible when | The real parallel |
| --- | --- | --- |
| **Held until peace** | Always. It is what the freeze already is | Britain, 1914: payouts due to enemies went to a custodian and were held [S] |
| **You may leave, at half price** | The faction has a town that can pay, and your quarrel is not over blood [A] | Russia, from 2022: owners from "unfriendly" countries could sell only at half the value or less, with approval [S] |
| **Taken for good** | You attacked them first, or killed their people | The United States, 1918: a custodian could sell enemy-owned firms, Bayer's American company among them [S] |

**After a conquest:**

| Fate | Possible when | The real parallel |
| --- | --- | --- |
| **Honoured in full** | The conqueror is no enemy of yours | Whether private rights survive a change of ruler is argued over still: no one theory explains it [S] |
| **Half honoured** | The town was badly damaged, or its vault is short | A settlement for part of the value is a common end to such claims [gen] |
| **Struck out** | The conqueror is your enemy, or lives by raiding | New rulers have repudiated the old ones' papers, as after Russia's revolution [gen] |

**Four questions.** **Lets** peace be worth silver, and a treaty be a way to get it back. **Stops** a sale once it is too late. **Changes** who you quarrel with. **Noticed by** the storyteller,
the town's books, the Ledger, and a letter that says what became of them.

### D. Knowing first, and being found out

| Row | What |
| --- | --- |
| SX15 | **The edge is honest.** Hear of the frost, the siege or the raid before it is public, and trade on it. In the 1700s, English shares were traded in Amsterdam, and the news came by mail boat twice a week. A study found that those with word from London traded on it early [S] |
| SX16 | **Your own harm** [O]. You may sell, or bet against a town, and then strike it. **The town's books show who sold, how much and when** |
| SX17 | **How it is found out.** Two facts must meet in one town: they know the strike was yours, and you sold within a quadrum before it [A]. Then goodwill falls, and that faction's exchanges won't deal with you for a year [A]. Struck unseen, you are never named. **Never a roll** |
| SX18 | **It works both ways.** Somebody else who sells before a raid leaves the same trace. A large sale nobody can explain shows on the exchange, and **is a real warning to a colony that watches** |

### E. Betting against a town

The owner: "Absolutely, and betting on things is a huge part of modern society today. We should learn from this and add it to Rimworld where we can" [O].

| Row | What |
| --- | --- |
| SX19 | **How it works.** An exchange lends you shares. You sell them, and must buy them back later. If the price fell, the difference is yours. While it runs you owe the payouts on them |
| SX20 | **You can lose more than you put in.** One and a half times their worth is set aside from your account [A]. If the price climbs past that, the exchange buys them back at once and you owe the rest, as a loan by the credit union's own rules. At most 500 silver in one town [A]. **Risk: high. Setting "Bet against towns", off** |

### F. Shares in your own colony

The owner: "Yes, and soon" [O].

| Row | What |
| --- | --- |
| SX21 | **You sell a part of yourself.** Up to half the colony [A], at an exchange or by radio, for silver at once. Who buys is honest: towns that have the silver and trade with you |
| SX22 | **What you owe** [O: "Maybe a bit of both from the first two, to make it fairer and a little less able to cheese from?"]. Your **earnings** are the average of two figures over the last year: silver taken in from sales less silver spent buying, and the growth of your goods and buildings (never your people). Each stops at zero. **Holders get their part of a tenth of it each year** [A], **and never more than their part of the silver you really took in**, so a new hall can't leave you owing silver you don't have. Spending it all before the count shows as growth. Selling the furniture shows as silver in and growth lost |
| SX23 | **Your price** follows your earnings by SX2's rule. A raid that burns the barn lowers it. Buy yourself back when you are cheap, if they will sell |
| SX24 | **Holders ask** [O]. A town with a tenth or more [A] may ask: sell us steel first, don't arm our enemy, send help. **You may always refuse**; your price and their goodwill fall. What a holder asks comes from what it is short of or afraid of. When it asks is the storyteller's |
| SX25 | **Real power over you** [O: "for those who really want to amp up the challenges, a setting"]. Past half in other hands, the owners' demands must be met. Refused, your colony is in breach: payouts double, their side stops trading, and it is one more reason a raid may have. **It never makes a raid, its day or its size.** The half in SX21 becomes no limit. **Risk: high. Setting "Holders can rule you", off** |

### G. Betting on what happens

| Row | What |
| --- | --- |
| SX26 | **A pool, not a bookmaker** [A]. Everybody's stakes go into one pool, the house keeps 15 in 100 [A], and the winners share the rest. So nobody sets the odds and nobody pays from nothing. The machine that adds up such pools was made famous by an Australian engineer, George Julius [S] |
| SX27 | **Who else bets.** The town's people, by how many they are and how the town fares. They bet by what has happened before: a town in hard times one quadrum in ten is thought to have one chance in ten. **You win by knowing more than the past does** |
| SX28 | **The book opens when a quadrum turns and closes five days in** [A], before anybody can see how it ends. At most 200 silver on one question [A], and a large stake spoils your own odds |

**What may be bet on** [O: all four]:

| Row | Kind | Such as | Settled by | Setting |
| --- | --- | --- | --- | --- |
| SX29 | **The world's fortunes** | Will Evene's harvest fail? Do hard times come? Which town goes under first? | The economy's own turn | "Betting", **on** |
| SX30 | **Wars and sieges** | Will the town hold? Is there peace by winter? | Who holds the town; who is at war | With SX29 |
| SX31 | **Your own colony** | Will they lose anybody this quadrum? Will they be in hard times? **You see the odds they give you**, and may back yourself. Betting against yourself leaves the same trace as SX16 | Your colony's own records | With SX29 |
| SX32 | **People's lives** | Will this person see the spring? | A person the game truly follows: today your own people and those you hold, since no faction leader has health of their own | "Bets on lives", **off**. Risk: high. Follows the [dealings rules](../machines-and-chemistry/chemistry-fine-chemicals.md#part-four-dealings): your own order, and witnesses |

Two real lessons shape this part. Betting on American presidents was so large from 1868 to 1940 that at times it passed the trade in shares, and newspapers printed the odds daily [S].
And Britain banned insuring the life of somebody you had no interest in, in 1774, because it had become a way to gamble [S].

### H. The harm betting does

[O: "Yes, a betting habit".]

| Row | What |
| --- | --- |
| SX33 | **Colonists bet a little for fun**, on the same books, from a sum you allow each person [A: 10 silver a quadrum; none is a choice]. It is recreation, and a win or a loss is felt for a day |
| SX34 | **A habit grows from what they really did**: how often they bet and how much they lost. No roll. Their card shows it coming: "Bets more than they meant to" |
| SX35 | **What it does.** They ask for more, feel low when they can't, and at a mental break may take silver from the store to stake it. The break is the game's own, with one more kind to choose from |
| SX36 | **The way out.** Time away from it, and somebody who sits with them: a talk every few days, best from a friend. It fades, and comes back sooner than it first came. **They are never the joke**: the words say what it is like, and nothing mocks them |

**Four questions.** **Lets** a small bet be a good evening. **Stops** nobody. **Changes** what silver left lying about means. **Noticed by** the person, their friends and whoever helps them.
**Risk: moderate**, slow and seen coming. **Setting "A betting habit", on.**

## The screen: the Market

**The owner, by card, 1 Jan 2027:** "Trading Hall (Recommended) buuuut I fell a Map of Markets would be right at home as an alternative overlay, too! Give a real feel to how the world breathes and
lives", in "Its own big window (Recommended)". So one window, 1,560 by 920 at the most, with a switch between two views [A: one window, since both answer "where do I put my silver"]:

- **The board**: dark wood and brass, letters on split flaps that turn over in a wave, and a paper tape along the top.
- **The map**: the land at night. Each town is a light by its fortunes, its trade runs as lines, news spreads as rings, and the traders and ships you know of move. **Nothing on it is made up.**
- **On the right, always**: the town picked, its graph with a letter for each cause, what you hold, and the order, whose button says all of it in one sentence.
- **Three pages along the head**: Shares, Betting, Your colony.
- **Betting is a tote board** [O]: the questions, the odds each way on flaps, bars for the silver on each side and a clock to the close. On the right the bet, your slips and your people.
- **Your colony** is its price, what it earns and owes, a bar of who holds it, and one sentence to sell or buy back.
- **Drawn with no pictures**: boxes, letters and the kit's soft dot. The scenes `market-board`, `market-frozen`, `market-none`, `market-betting`, `market-slips`, `market-people` and
  `market-colony` draw it with the game closed.

As first designed, a page in the Ledger; the parts below still hold:

- **Prices**: a row for each town you have heard of, with its price, its date, a small line of its past, and what last moved it. Click for the whole graph, with a mark for each cause.
- **Yours**: what you hold, what you paid, what it would fetch now, what has been set aside.
- **Bets**: open questions with the odds, your stakes and the closing day.
- **You**: who owns part of your colony, what they are owed, what they ask.

| The seven lines | How this meets them |
| --- | --- |
| Each part has a name | Prices, Yours, Bets, You |
| No meaning by colour alone | Up and down have an arrow and a sign beside the colour; a frozen share says "Frozen" |
| A figure says its time and unit | "11.4 silver, heard 6 days ago" |
| The last step says it all | "Buy 40 shares in Evene for at most 480 silver, with 24 to the exchange" |
| One name everywhere | A share, a paper, a payout. Never "stock", which the game uses for goods |
| Keys shown | Along the foot: Up and Down, Page Up and Page Down, M |
| An empty page says what next | "Join a town's credit union to buy a share in the town" |

**A button that can't be used stays in view with its reason**: "Frozen: Evene is at war with you."

## Risk, settings and defaults [A for each grade]

| Setting | Risk | Starts |
| --- | --- | --- |
| Shares (needs the credit unions and the living economy) | Moderate: silver lost in a bad year, seen coming | On |
| Bet against towns | High: more than you put in | Off |
| Shares in your colony | Moderate: only if you sell some | On |
| Holders can rule you | High | Off |
| Betting | Moderate | On |
| A betting habit | Moderate | On |
| Bets on lives | High | Off |

**Switched off with shares held**: they are bought back at their last price into your account, so no silver is lost to a setting [A].

## Cost

- **Per tick: nothing.** At a quadrum's turn, one sum for each town, about 470, from figures already in memory. On news, one sum for one town.
- **Betting**: a handful of questions in each exchange you deal with, made when the page or a colonist first asks, settled at the turn.
- **Saved**: a line for each holding, open order, bet and holder of yours. For each town, its starting share count, its last four leftovers, and one price a quadrum for its graph. The economy keeps only
  8 quadrums of a town's output [C], too few to work old prices out again. Ten years of prices is about 200 bytes a town, so about 100 KB in the owner's world [A, by hand].
- **While the window is open** [A, by hand]: about two hundred letters and sixty strips a frame for the board; two or three soft dots a town in view for the map.
- To be measured in the game, on the owner's word.

**Pictures: one**, the betting board, 384 px square, about 0.2 MB in graphics memory packed [A, by hand]. The windows are drawn from the UI kit and add nothing.

## Checked against the other designs

| Design | What it means | What changes there |
| --- | --- | --- |
| [Living economy](living-economy.md) | EC14 is this record. EC15 stays there | Its status, EC14's row and slice 5 point here |
| [World industry](world-industry.md), IN37, slice wi-s6 | "Will you buy a share in our foundry?" is a share in one hall. It uses SX2, SX7 to SX9 and the same book of holders, **never a second kind of share** | wi-s6 comes after sx-s2 |
| [Amortis](../machines-and-chemistry/amortis.md), slice hm-s20 | "It owns a little of everybody" is Amortis as a holder in the same book, and a likely buyer of your colony (SX21, SX25) | hm-s20 comes after sx-s2; its list was held by another session on 31 Dec 2026, and is told |
| [Signals intelligence](../signals-and-defence/signals-intelligence.md), SI40, slice si-s15 | The economic ear is what makes SX15 worth having | A line there |
| [The gazette](../mail-and-data/colony-gazette.md) | Papers print the price table and the odds. Papers leave out and never lie, so no false news moves a price | A line there |
| [Mail and data](../mail-and-data/mail-and-data-connections.md), MD18 | Accounts, the vault, loans and statements are used as they are. Payouts ride in the statement already sent: no new letters nobody asked for | Nothing |
| [Where our mods keep the clock](storyteller-timers.md) | SX12 and SX24 are incidents. SX11 and SX28's dates have their reasons written here | Nothing |
| [Client states](client-states-wars-diplomacy.md) | A client's shares are like any town's. A broken-away client is a faction that turned hostile, or not | Nothing |
| [Faction attacks](faction-attacks.md) | SX17 needs what a faction knows of who struck it; SX25 is a reason, never a raid | Nothing. **To check when sx-s5 is planned**: that what it knows of a strike can be asked by town |
| Hospitality: Casino (Adamas), in the owner's list | Betting there is on games in the colony, ours on the world | Nothing. To read before sx-s9, so two habits never fight |

## Slices

| Slice | What | After | State |
| --- | --- | --- | --- |
| `sx-s1` | **Prices to watch**: SX1, SX2 and SX4's sums, in the replay tool too, with the board and the map | - | **Built**, 0.630.0 |
| `sx-s2` | **Buy, sell and be paid**, with the freeze: SX5, SX7 to SX11, SX13, SX14 | s1 | **Built**, 0.630.0 |
| `sx-s3` | **What becomes of them**: SX12's fates | s2 | **Built**, 0.630.0 |
| `sx-s4` | **News and exchanges**: SX3's news, SX6, SX15 | s2 | **Built**, 0.630.0 |
| `sx-s5` | **Found out**: SX16 to SX18 | s4 | Planned |
| `sx-s6` | **Bet against a town**: SX19, SX20 | s5 | Planned |
| `sx-s7` | **Shares in your colony**: SX21 to SX24; then SX25 behind its setting | s2 | **Built**, 0.631.0 |
| `sx-s8` | **Betting**: SX26 to SX31. The trace of a bet against yourself comes with s5 | s1 | **Built**, 0.631.0 |
| `sx-s9` | **The betting habit**: SX33 to SX36 | s8 | **Built**, 0.631.0 |
| `sx-s10` | **Bets on lives**: SX32 | s5, s8 | Sketch: whose lives the game truly follows |
| `sx-s11` | **Others invest too**: factions hold shares in one another and in halls, Amortis first | s2 | Sketch: whether it makes war dearer to start |

**The order** [O, 1 Jan 2027]: s1 to s4 in one landing, then s7 to s9 in the next.

## Where the code goes, and what a next game needs

- **D'thorga Signals and Society**, where the economy and credit unions are. The price, the pool and the earnings are game-free rules with tests. World industry would be the second mod to use the shares'
  rule, and the change that adds it moves the rule to the Framework.
- **A next game supplies**: places with a measured output and people, an account to pay from, and events that are public. The rules carry over as they are.

## The cards, 31 Dec 2026

Each as put; the chosen option first where one was chosen, else the owner's words.

| Asked | The owner's answer | Offered |
| --- | --- | --- |
| A share of what | "Towns, and factions would still be good for storing wealth at the very least. Plus there's still future features we are making that can change things up. We also have that new ruthless mega-corporation we are designing ^ ^" | Towns (the agent's lean); towns, and factions as the safe choice; factions only, as first sketched |
| Shares when a faction turns enemy | "What happens in the real world? I feel there should be multiple options, perhaps determined by the storyteller." | Held until peace (lean); seized for good; five days to sell at half price |
| Shares when a town is conquered | "See my answer from before ^ ^" | The new owners honour them (lean); honour half; all lost |
| Profit from your own harm | **Yes, and it can be found out** (lean) | Yes, and nobody notices; no, it's blocked |
| When prices move | **Each quadrum, and on big news** (lean) | Each quadrum only; every day |
| Betting against a town | "Absolutely, and betting on things is a huge part of modern society today. We should learn from this and add it to Rimworld where we can." | Later and off by default (lean); in the first version; never |
| Shares in your colony | **Yes, and soon** | A later sketch (lean); no |
| What to bet on | **All four**: the world's fortunes, wars and sieges, your own colony, people's lives | Any number of them |
| Harm to those who bet | **Yes, a betting habit** (lean) | Only the colony bets; fun only |
| What your payouts come from | "Maybe a bit of both from the first two, to make it fairer and a little less able to cheese from?" | Silver really taken in (lean); growth of the colony's wealth; a fixed sum |
| What your holders may do | "Ask, with a price for refusing, and for those who really want to amp up the challenges, a setting to enable having real power over you." | Ask (lean); only be paid; real power |

**The owner set no default for betting against a town.** It starts off by the shared rule for high risks [A].

## The cards, 1 Jan 2027

| Asked | The owner's answer | Offered |
| --- | --- | --- |
| How much to build now | **The market, then the colony and betting** (lean) | The market and your colony only; just the market; only prices to watch |
| The Market's look | "Trading Hall (Recommended) buuuut I fell a Map of Markets would be right at home as an alternative overlay, too! Give a real feel to how the world breathes and lives. Thoughts?" | A trading hall (lean); a night terminal; a map of markets |
| Where it opens | **Its own big window** (lean) | A page inside the Ledger; its own button on the bottom bar |
| Betting's look | **A race-day tote board** (lean) | A chalkboard in a back room; on the map of markets |
| Where colonists bet | **Both**: a slip at any table, and a board you can build that is more fun and lets several bet together | A slip at any table (lean); only at a board you build |
| What each may bet in a quadrum | **10 silver** (lean), with a button for none, 5, 10, 25 or 50 | None, until you allow it; asked once, by letter |
| The most a breakdown takes | **By how bad the habit is** (lean): about 50 silver at first, 500 at worst, if it lies where they can get at it | At most 100; all they can carry |
| The board's picture | **Number 1** (lean): brighter bars, a larger lamp, slips behind a brass rail | Number 2: quieter, more used |

## Real parallels and their sources

Read as search summaries on 31 Dec 2026, not in full. What the game does with each is ours, and no source endorses it.

- **Enemy payouts held**: [House of Commons, 25 November 1914](https://api.parliament.uk/historic-hansard/commons/1914/nov/25/clause-2-payment-of-dividends-etc), on the Trading with the Enemy bill.
- **Leaving at half price**: [Linklaters, October 2023](https://linklaters.com/insights/blogs/foreigninvestmentlinks/2023/october/leaving-russia-the-snowballing-price-of-exits). The Moscow Times
  reported [60 in 100 and a 35 in 100 exit tax, October 2024](https://www.themoscowtimes.com/2024/10/11/russia-hikes-exit-tax-sales-discount-for-foreign-companies-rbc-a86658).
- **Enemy-owned firms sold**: [Smithsonian Magazine](https://www.smithsonianmag.com/history/us-confiscated-half-billion-dollars-private-property-during-wwi-180952144/) and
  [a United States court decision naming the Bayer sale](https://www.leagle.com/decision/1962514307f2d2071482).
- **Rights after a change of ruler**: [Daniel Costelloe, Vanderbilt, 2023](https://scholarship.law.vanderbilt.edu/vjtl/vol56/iss5/2).
- **News by mail boat**: Peter Koudijs, ["Those Who Know Most"](https://www.nber.org/papers/w18845), on Amsterdam in the 1700s.
- **Election betting**: Paul Rhode and Koleman Strumpf, ["Historical Presidential Betting Markets"](https://ideas.repec.org/a/aea/jecper/v18y2004i2p127-142.html).
- **Bets on lives**: the [Life Assurance Act 1774](https://www.legislation.gov.uk/apgb/Geo3/14/48).
- **The pool and its machine**: the [Computer History Museum on the totalisator](https://computerhistory.org/blog/racetrack-betting-mechanized/).
- **Victoria's own**: Bendigo's exchange listed over a thousand mining companies in 1871, and special trains brought buyers from Melbourne ([Wikipedia](https://en.wikipedia.org/wiki/Bendigo_Stock_Exchange)).
  Kept for flavour: a mining town's exchange is a fine place for a rush.

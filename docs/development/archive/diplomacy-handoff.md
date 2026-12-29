# Hand-off: diplomacy, slice 7 of client states, wars and diplomacy, step 1 (15 Dec 2026)

**The owner asked for this** (15 Dec 2026): "Write a hand-off for diplomacy step 1". The session "Wars of ours handoff" built wars of ours'
step 5 and put the diplomacy review to the owner as fourteen cards on 14 Dec 2026; it wrote this file. The record is
[client-states-wars-diplomacy.md](../world/client-states-wars-diplomacy.md): read its
[Slice 7: diplomacy, a design review](../world/client-states-wars-diplomacy.md#slice-7-diplomacy-a-design-review-14-dec-2026) first (rows DP1 to
DP14, every card as put, the owner's answers), then [Slice 6 as built](../world/client-states-wars-diplomacy.md#slice-6-as-built), step 5, which this
step stands on.

**Status (15 Dec 2026):** step 1 is designed in full (DS1 to DS14, the owner's ten answers S1 to S10, in the record's
[Slice 7, step 1: designed](../world/client-states-wars-diplomacy.md#slice-7-step-1-designed-15-dec-2026)); passage waits for territories of ours, a
slice of its own. **Step 1 is built** (Signals and Society 0.480.0, Framework 0.694.0; the record's
[as built](../world/client-states-wars-diplomacy.md#step-1-as-built-signals-and-society-04800-framework-06940)); the trade treaty's stock and verdict
wait for step 2. **Check first** for another session already at it:
`python -m phobos_modkit claims list` (from `external/phobos-modkit/python`), `git log --oneline -20`, and the record's slice 7 section.

## What step 1 is (the owner's card 14, "WA11 with treaties first")

1. **WA11, client states in wars** (slice 6's last row): a client joins the colony's war when its loyalty is above half and it has a town
   within reach of the foe; otherwise it stays out and says why (its governor's report). Joining weighs on its burden (CS6) as a levy does. A
   war against a client comes from tension like any war; its call for help (CS11) reaches the colony, which may join it as its own war (a
   cause, WA7). A client declares war only on the colony's order (an ask, CS10).
2. **The trust ledger** (DP4, card 4): a saved list of what was kept and broken, each entry fading over years; trust read from it, on a
   scale of -100 to 100, nought for a stranger. **Both ways** (card 9's note): the faction's trust in the colony, and the colony's in them.
3. **The five treaties** (DP1, card 1): non-aggression, trade, passage, defence and alliance. Tribute is a later step.
4. **Signing** (DP3, DP6, cards 3 and 6): past a goodwill line and a trust line for the kind, they sign, with no dice; below, the answer says
   which line is short and by how much. **Talk counts more than a letter**: at the radio desk (`RadioDeskCall`) or by an envoy (a colonist
   travelling as a caravan), the speaker's Social skill shifts the trust needed a little; a courier's letter has no skill and needs 5 more
   trust [A].
5. **Terms** (DP5, card 5): chosen at signing, with buttons for 1, 2 or 5 years (an alliance also "until ended"); a longer term needs a
   little more trust; renewed by asking, with a notice a quadrum before it ends.
6. **The Diplomacy page** (DP13, card 13): its own page on the Ledger beside Client states, shown from the start, no research. Treaties,
   trust both ways, the offers to come, and RimPacts' old treaty record (`Dialog_PhobosTreatyRecord`, MV4). Proposing needs a radio desk
   that reaches them, or an envoy; greyed with the reason otherwise.

**Not in step 1** (each its own later step, card 14): defence calls both ways, the automatic call by a free colonist (card 7), refusals
and their breaks (card 8), others breaking treaties and its setting (card 9); offers from need and embargo (cards 10, 11); corridors and
truces (card 12); defence pacts between other factions, then every kind over time (card 2); tribute (card 1). **Design step 1 so each can
plug in later without a rework**: a treaty's kind should say what it does through one seam the later steps read.

## Design it in full first, then ask

Slice 6 was designed in full before building; do the same. Write a "Slice 7, step 1: designed" section in the record with rows (numbered
on from DP14, or DS1 onwards), each answering the rules' four questions (`external/phobos-modkit/rules/designs.md`), **then put the open
choices to the owner as question cards** (AskUserQuestion, up to four a round, the lean first and marked; the owner's way since 20 Nov
2026), and **record every option offered**, as slice 7's review did. Then build, once the owner says go. The open points, each [A] until
answered:

- **What goes in the ledger, and how much each weighs**: a treaty kept to its end; a treaty broken; a mail promise or supply contract kept or
  missed (`MailPromises.End` in Framework's `Mail/MailPromises.cs` is where every promise ends, kept or broken, so a Framework event there
  is the seam); a call for help answered or ignored (`ClientCalls.Answered` and `Protection`); a favour repaid (`RadioFavours`). Wrongs
  already have their own ledger (`GameComponent_PhobosWars.Wrongs`, step 5): decide whether a wrong also takes trust.
- **How fast an entry fades**: years, linear or halving; honest data, no drift of its own.
- **What each treaty does, in full.** Non-aggression: the pair closed to WA1's wars both ways, and to WA7's declarations, for its term.
  Trade: read by traders and the trade net (prices, how often caravans come, what they bring), honest from the economy. Passage: the
  colony's caravans and ships unharmed on their roads and seas (ground traffic LR32 to LR38, the sea LR39 to LR45), theirs over the colony's
  land. Defence and alliance: in step 1 they are signed and shown; **what they bind** (calls, joining wars, WA12's allies in ordinary wars)
  comes in step 2, so step 1 says what a player sees meanwhile.
- **Who notices** (the fourth question): the other side's enemies, whose tension with the colony rises with a defence treaty or an alliance
  (a new part in `WarTensionRule`); the radio log; the gazette.
- **WA11's details**: what "within reach of the foe" measures (the fronts' distance, `WarFronts`); how much joining adds to the burden; what
  the governor's report says when a client stays out. **Today every client state fights on the colony's side automatically**:
  `WarFronts.OnSide` (`src/PhobosRadio/Services/WorldWar/WarFronts.cs`, near line 52) and `ColonyWars.Fell` both count them.
- **The page's look**: the kit's pages and buttons (`ClientsPage` in `ClientStatesUI.cs` is the pattern), every button with an icon, every
  greyed one with its reason.

## The bug hunt's answers, already built (15 Dec 2026)

A bug hunt over the past days' work ([bug-hunt-2026-12-14.md](bug-hunt-2026-12-14.md)) left ten questions. **The owner answered all
ten, and their answers are built** (Framework 0.688.4, Signals and Society 0.475.3, commit 72e79a4dd). **Five touch this step**:
design to them, as they stand now:

| Card | The owner's answer, as built | What it means for step 1 |
| --- | --- | --- |
| `bh-declare-hostile` | The colony may declare a war of ours on a faction already hostile; plain hostility is not a war | A treaty may be proposed to a hostile faction too, and non-aggression is how hostility ends without a war |
| `bh-colony-war-truce` | A war of the colony's with the other bloc ends with the World War's peace, on close terms: towns back, goodwill back, a letter | Treaties may be offered after that peace, as after any other |
| `bh-foe-in-own-bloc` | A faction at war with the colony is never drawn into the colony's bloc; it goes to the other side | An alliance must never pull the colony's foe onto its side either |
| `bh-occupied-client` | A client whose towns are all occupied stays a client until the peace | WA11: such a client counts on the colony's side but has no towns to call up or fight from |
| `bh-handon-calls` | A client town handed to another client takes its open calls and set-aside goods with it | The ledger's calls follow the town: an answered or ignored call is booked to the client that holds it then |

## What is built that step 1 stands on

| Need | Where it is |
| --- | --- |
| Talks at the desk | `RadioDeskCall.Choose` and `Send` with a `DeskErrand` (held by the `radio-desk-call` code guard); `ColonyWarErrand` in `ColonyWars.cs` is the newest pattern. Since Radio 0.467.0 a desktop on the data network is one of the desks it chooses |
| Reaching a faction | `RadioDiplomacy.RequestReach(map, faction, null)`, which reaches hostile factions too (parley) |
| A courier, and a word weighed when it arrives | `ColonyWars.Send`, `Deliver` and `ColonyWarWord` (saved on the war engine), with `ClientOrders.RiderTicks(town, home)` |
| Goodwill | Only through `Faction.TryAffectGoodwillWith` (vanilla precedence), as step 5's `WarRelations.DeclareWithColony` and `RestoreWithColony` do. **Never set it directly** |
| The game's military aid | `FactionDialogMaker.RequestMilitaryAidOption`: an ally (goodwill 75), 25 goodwill a call, once a day [C]. Step 2 builds on it |
| The war list and its saved store | `GameComponent_PhobosWars` (`src/PhobosFramework/WorldMap/WorldWars.cs`): wars, wrongs, the old treaty record (`PhobosTreatyRecord`, `Treaties`, `Record`). A treaty of ours is a new kind of saved fact; decide whether it lives here (the Framework, beside the wars) or in the Radio |
| Tension | `WarTensions` and `WarTensionRule` (WA1), the colony's pairs included |
| Client states | `ClientStates` (`Burden`, loyalty facts in `ClientStates.Service.cs`), `ClientCalls` (CS11), `ClientOrders` (CS10, CS12) |
| What the colony really trades | `MarketMemory`, the trade net (`RadioTradeNet`), the living economy |
| Ledger pages | `LedgerPages.Register(new LedgerPage(...))` (`src/PhobosFramework/Kit/LedgerPages.cs`); `ClientsPage` and the harbour's page are examples |
| Settings | `src/PhobosRadio/RadioMod.cs`: the field, `Scribe_Values`, the Companion's `Tick` list and the window; each new setting in all four, plus a row in `config/setup-coverage.json` (the wizard's coverage test fails without one) and a row in the mod's README settings table |
| Figures | `WarFigures` on the radio's rules Def (`wars`); a `TreatyFigures` beside it would keep the lines and terms in one place |
| Dev actions | `src/PhobosRadio/Debug/WorldWarDebugActions.cs` |

## Gotchas

- **The game has no treaties.** A treaty is ours to keep and show, and must never change the game's own reading of who is hostile (its
  lines at -75 and 75).
- **The storyteller rule**: a treaty never adds or sizes a raid; an ally's help is fighters like the game's military aid (step 2).
- **Performance first** (`src/PhobosRadio/AGENTS.md`): nothing per tick; treaties are a short saved list, read at a quadrum's turn, when a
  war begins or ends, or when a window opens. Say the cost in the record, as slice 6's "Cost, as built" does.
- **Honest data, never dice**: every yes and no comes from goodwill, the ledger and the treaty's lines, and says which.
- **Every player text in Keyed XML** with named placeholders; run the words judge on the new texts
  (`python -m phobos_modkit words list --root ../../.. --shown-by <file>`).
- **Seen notes need evidence rows**: every `Seen.Wants` and `Seen.Note` key needs a row in `config/test-evidence.json`, or
  `tests/test_test_evidence.py` fails **every session's gate**, not only yours. Add the rows in the same breath as the code.
- **Never write "untested"**, anywhere.

## Practical notes (from the sessions of 14 Dec 2026)

- **Work in the owner's D: checkout**, never a worktree, unless the work truly needs one, and then say so.
- **Several sessions share the tree and its index.** Commit with explicit paths, `python scripts/check-all.py && git commit -F msg -- path1
  path2`; a new file needs `git add -- path` first. Never stage others' files, and never `git add -A`. **Never add
  `config/workshop-publishing.json`** unless your work is an upload record.
- **Another session's unfinished work can fail your gate** (a build break, an unmapped seen key): message its session and agree an order;
  never edit their files. If yours blocks theirs, park it (a patch in the scratchpad) and put it back with its evidence rows and test rows
  together, so the tree passes at once.
- **Versions move fast** (Framework 0.689.1, Signals and Society 0.476.1 by 15 Dec 2026). Take the next free ones with a claim
  (`claims take "phobos-rimworld Framework 0.X.0" --by <session>`), test rows too, set them with `python scripts/release.py constants --set
  ... --expect ... --apply`, and fetch again just before committing. Release the claims once pushed.
- **Python from script files only**: the owner's guard blocks `python -` (it has filled the disk twice). Write a script with the Write tool,
  run `python -I script.py ARGS </dev/null`.
- **The changelog is the in-game News** (`mods/AGENTS.md`): the first Added item's bold opening is the headline, a plain sentence;
  modders' lines under "For modders".
- **Report every setting** added, with its label, what it does, its default and where it is, in the reply that delivers it
  (`python scripts/mod-settings.py changes --since REV`).
- **Measuring with `perf.py` waits for the owner's word**, and a save first. Step 3's and step 5's measures still wait.
- **The owner compiles and installs in Companion**: end with what is committed and pushed, its versions, and that it is ready there.

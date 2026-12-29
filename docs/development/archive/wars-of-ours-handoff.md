# Hand-off: wars of ours, slice 6 of client states, wars and diplomacy (13 Dec 2026)

**Status (14 Dec 2026):** **steps 1 to 5 are built and pushed**: steps 1 to 3 by the session "Wars of ours" (WA1, WA2: Radio Framework 0.456.0, Framework
0.664.0; WA3, WA13's first two settings: Radio Framework 0.458.0, Framework 0.667.0; WA4, WA5: Radio Framework 0.459.0, Framework 0.668.0;
and step 4, WA6, by the session "Wars of ours step 4": Radio Framework 0.463.0, Framework 0.671.0, which also fixed step 3's occupied
towns; and step 5, WA7 to WA9 and WA13's third setting, by the session "Wars of ours handoff": Radio Framework 0.468.0, Framework
0.676.0; the record's [Slice 6 as built](../world/client-states-wars-diplomacy.md#slice-6-as-built) says what differs from below). **A new session
starts at step 6** (WA11, clients in wars), **which now goes with diplomacy's step 1** (the owner's card 14, 14 Dec 2026): read
[the diplomacy hand-off](diplomacy-handoff.md) instead. [Starting step 5](#starting-step-5-14-dec-2026) and
[Starting step 4](#starting-step-4-14-dec-2026) still hold practical notes. Step 6 is not built, and the measures with perf.py after steps 3 and 5 wait for the owner's word. **All eight of its cards are answered**, so building can go on without asking. What it stands on is built and pushed:
- slice 3, a World War of ours (WW1 to WW12), whole by Radio Framework 0.428.0 with D'thorga Framework 0.641.0;
- slice 4, the move off RimPacts (MV1 to MV7), whole by Radio Framework 0.450.0, with its pictures in 0.451.0 and its save check in
  phobos-modkit 1.237.0.

The design is [client-states-wars-diplomacy.md, slice 6](../world/client-states-wars-diplomacy.md#slice-6-wars-of-ours-designed-13-dec-2026). That
section's rows, its cost, its run on the owner's world and its answers table are the specification. This page says what to know first, what
is built that slice 6 stands on, and what to build in what order.

This hand-off comes from the session that built slice 4 and designed slice 6 (named "RimPacts conversion"). **The owner asked for it** (13 Dec
2026): "Create a handoff for another session to get building with Slice #6. This session has already grown quite large." Read only what each
step names, and use the tools before reading code.

## Starting step 5 (14 Dec 2026)

**The owner asked for this** (14 Dec 2026): "Create a handoff for another session to begin step 5". The session "Wars of ours step 4" built
step 4 and wrote this section. The gotchas further down still hold; so do the practical notes under Starting step 4.

### Where things stand

- **Step 4 is built** (Radio Framework, now named **D'thorga Signals and Society** for players, 0.463.0; Framework 0.671.0): wars between two
  other factions end from weariness, a cause answered, or a side beaten, with WW7's terms and a 60-day truce. What differs from the design is
  in the record's [Slice 6 as built](../world/client-states-wars-diplomacy.md#slice-6-as-built), step 4. **The owner's card `wa6-cause-answered`
  is answered** ("A quarter of the foe's facing towns", as built) and off the list.
- **Step 4 also fixed a fault of step 3**: occupations were all kept on the World War. **Each war now keeps its own towns**
  (`PhobosWar.occupiers`); `GameComponent_PhobosWars.Occupy(town, occupier, fell, war)` takes the war a town fell in. Use that overload for
  every town the colony takes or loses in its own wars.
- **The owner's game**: save **PG23**, moved off RimPacts on 14 Dec 2026 (its save checks are clean), with the World War of ours (the Rim
  Accord against the Red Horizon Bloc) and one carried war (Faction_46 against Faction_48). The owner was told it is safe to turn **"Wars may
  begin among the world's factions"** back on.
- **Versions move fast**: when this was written main had **Framework 0.674.0 and Signals and Society 0.466.0**. Fetch, take the next free
  versions with a claim, and fetch again just before committing.
- **Work in the owner's D: checkout** (the owner, 14 Dec 2026, now a rule in `AGENTS.md`): edit, commit and push there, never a K: worktree
  or another clone, unless the work truly needs one, and then say so.
- **A new record touches this step**: [Mail and data from anywhere](../mail-and-data/remote-mail-and-data.md), cross-link **X20**: orders to client states
  from any desk on the data network, and in a war a cut cable or a taken desk matters. Nothing there is built; read X20 before deciding where
  a declaration or a peace may be sent from, so step 5 does not block it.

### What step 5 needs (WA7, WA8, WA9, and WA13's third setting)

The rows are WA7 to WA9 in the record's slice 6 table, with cards 3, 4 and 5. In short:

- **WA7, a cause, then a declaration.** The colony may declare war on a faction that has given it a cause **within the last year**: raided
  one of its maps; took or holds a town of its client; attacked its caravan or its people at a town; or is at war with its client or its
  ally. Declared **at the radio desk** to the faction's nearest town with a set (the message travels, CS12), or **from the Ledger by
  courier**. No silver price, no spy. **Other factions may declare on the colony** (card 3, on): from their tension with it, told by radio
  before it comes, behind the setting **"Factions may declare war on the colony"** (on, risk moderate). It never adds a raid.
- **WA8, the score**: moved **only by deeds** (card 5, no daily drift): a town taken by the colony's side +18, by the colony's own people +25,
  a defence or a raid repelled +5, a town the colony held lost -20, a client's town lost -25 [A]. Shown on the war's line in the Ledger.
- **WA9, peace at the desk** (card 4): asked at the radio desk and **accepted from facts**, never a roll: the foe accepts when its weariness
  (WA6) passes its line or the score is **30 or more**, and **offers peace itself at 30**. Terms from the score: **won**, reparations from what
  the foe really has (its towns' savings, LR29, and goods) and the colony's held towns through WW7's window (to a client, an ally, or back);
  **close**, a white peace, occupations given back; **lost**, the colony pays from its own silver or gives back what it holds. Then the same
  **60-day truce** (`WarFigures.truceDays`).
- **WA4's last line comes here too**: a battle the colony or a client fights on a map counts at once in an ordinary war, as in a World War.

**What is there to build on** (read before writing anything):

| Need | Where it is now |
| --- | --- |
| Calling someone to the desk | `RadioDeskCall.Choose` and `Send` with a `DeskErrand` (`src/PhobosRadio/Services/RadioDeskCall.cs`), held by the `radio-desk-call` code guard. `ClientOrderErrand` in `ClientOrders.cs` is the pattern |
| A message that travels, or a rider | `ClientOrders.Send` (by radio from the desk, else by rider; CS12) |
| A war on the list | `GameComponent_PhobosWars.Begin(a, b, now, cause)`, `war.starter`, `war.before`. **`WarRelations.Declare` and `Restore` refuse the colony** on purpose: the colony's goodwill moves through the game's own goodwill changes, so its letters, quests and thresholds follow |
| Tension with the colony | `WarTensions` already measures pairs with the colony (`WarTension.Colony`, `Other`); `StandingOf` returns `Colony` for them, which step 5 replaces with a real standing |
| Fronts | `WarFronts` already counts the colony's client states on its side, and never makes the colony's homes fronts. `WorldWarKeeper.Hold` (the colony holding a town it beat) is the World War's only: an ordinary war needs its own, through `Occupy(..., war: war)` |
| Weariness and terms | `WarPeace.Stand` (private; `Stands()` is public) gives each side's weariness; `WarPeace` deliberately skips any war with the colony (`EndedHere`). `WorldWarKeeper.Hand` hands a town over for good |
| Where a raid came from (for the cause "raided one of its maps") | `RaidHomePatches` (`src/PhobosFramework/WorldMap/RaidHomePatches.cs`) already knows a raid's home town. Nothing yet keeps a ledger of wrongs done to the colony |
| What a town has saved | LR29: `TownChangeRule` and `TownRadioDefs` ("what a town has saved towards"); the living economy's towns |
| The war's line in the Ledger | `ClientStatesUI.cs` (`ClientsPage`, `ClientIcons`, `WorldWarSides`) |
| Settings | `src/PhobosRadio/RadioMod.cs`: the field near line 425, `Scribe_Values` near 564, the Companion's `Tick` list near 727, and the window. Each new setting goes in all four places, with its explanation |
| Dev actions | `src/PhobosRadio/Debug/WorldWarDebugActions.cs` |
| The figures | `WarFigures` (`src/PhobosFramework/Rules/WarTensionRule.cs`) on the radio's rules Def (`wars`), every one [A] |

**Open points the next session decides**, each marked [A] in the record (or put on a card in `config/decisions.json` where the owner
would want to choose):

- **A ledger of wrongs done to the colony**, kept a year: what counts as each cause, and where each is noticed (a raid's arrival with its
  home town, a client's town falling, an attack on a caravan or on colonists at a town). Keep it small and saved, as the loss ledger is.
- **How the colony's goodwill turns hostile when it declares** and comes back at peace, through the game's own goodwill changes (vanilla
  precedence), never by setting it directly as `WarRelations` does between other factions.
- **The bands of the score** for won, close and lost, and how big the reparations are from the foe's real savings and goods.
- **How long the radio warns before another faction declares on the colony**, and from what tension (WA1's parts with the colony as one
  side are already measured).
- **Client states stay on the colony's side automatically for now** (step 3 built it that way). Step 6 makes joining depend on loyalty and
  reach (WA11): say in the record that step 5 leaves it as it is.
- **Where a declaration and a peace may be sent from**, with X20 in mind (above): the desk for now, with a seam a networked desk can use.

**Tell it** (WA10): a declaration either way, a deed that moves the score (quietly, on the war's line), an offer of peace and its terms, by
the notice kind `PhobosRadio_WarNews`, the radio log's world news and the gazette. **Seen notes** with variants and values for each, their
rows and evidence. **Dev actions**: declare on a faction with a cause, have a faction declare on the colony, move the score, and ask for
peace now.

**Report every setting** you add in the reply that delivers it (`python scripts/mod-settings.py changes --since REV`). **Measure after step
5** with `python scripts/perf.py`, on the owner's colony, after asking them and asking them to save (the hand-off's plan, and step 3's
measure still waits too).

### Practical notes from step 4's session

- **Several sessions share the D: checkout and its git index.** Commit with explicit paths, `git commit -F msg -- path1 path2`, so another
  session's staged files never ride in yours, and chain it on the gate.
- **The gate checks the working tree first, then what is staged**, so another session's unfinished work can fail your gate (their tests,
  their unmapped seen-note keys, an index line too long). Message the session that owns it, and agree an order; never edit their files. A
  shared file holding two sessions' changes goes in one commit that names both.
- **A gate step that fails reading a file or an assembly** is often another session building or stashing at that moment: run it again.

## Starting step 4 (14 Dec 2026)

**The owner asked for this** (14 Dec 2026): "Create a handoff for another session to begin Step #4, please, as this session has grown quite
large." The session "Wars of ours" built steps 1 to 3 and wrote this section; the gotchas below it still hold.

### Where the owner's game stands

- **The owner's save PG22 is still on RimPacts** when this is written, with RimPacts' World War active (the Rim Accord against the Red
  Horizon Bloc) and one war the move would carry (Faction_46 against Faction_48, a pirate war). The owner force-researched Statecraft to reach the
  Ledger's Client states page and may move off RimPacts at any time. **If they report a fault in the move, it comes before step 4**:
  `python scripts/triage-log.py` first.
- **The owner turned "Wars may begin among the world's factions" off** until step 4 lands, because a war of ours can begin but not yet end.
  **When step 4 is pushed, tell them it is safe to turn it back on** (the Radio Framework's settings, "Calling other people" page, "Other
  factions" section).
- **Radio Framework 0.460.0** is the coast station's (AIS) and carries one fix of ours: the Client states page shows while RimPacts can be
  moved off or old treaties are on the record (`src/PhobosRadio/UI/ClientStatesUI.cs`, `ClientsPage`). Fetch first: take the next free
  version after whatever main holds, with a claim. Other sessions raise Radio and Framework versions often (the fd-fuel session held
  Framework 0.666.0 and could not be messaged, so 0.667.0 and 0.668.0 were used).

### What step 4 needs (WA6, card 6)

The row is WA6 in the record's slice 6 table. In short: each side's weariness as a World War bloc's (WW6), plus **its cause answered** for
the side that began it; a side past its line asks for peace, a side whose cause is answered offers it; terms by WW7's rule (the side that
asked gives back what it holds, the other keeps its occupations for good); a faction left with no towns is beaten; then a truce of **60
days** [O], for the colony's wars too.

**What is there to build on** (all read before writing anything):

| Need | Where it is now |
| --- | --- |
| Weariness, asking, the end | `WorldWarRule`: `BlocWeariness`, `HardRunAfter`, `AsksForPeace`, `Weary`, `End`, `TruceHolds` (`src/PhobosFramework/Rules/WorldWarRule.cs`, near line 200). The World War's use of them: `WorldWarKeeper.Weariness` and `Peace` (`src/PhobosRadio/Services/WorldWar/WorldWarKeeper.cs`, lines 158 to 231) |
| Ending a war, its truce | `GameComponent_PhobosWars.End(war, now, truceTicks)` and `InTruce` (`src/PhobosFramework/WorldMap/WorldWars.cs`, near line 324); `PhobosWar.truceEnds` |
| Goodwill to give back | `PhobosWar.before` (a `PhobosGoodwillBefore`, saved as "before"), set by `WarRelations.Declare` when a war of ours begins. Carried wars have none (`before` null): leave their goodwill to the game |
| Who began it, and why | `PhobosWar.starter` (saved as "starter") and `cause` (the cause word from `WarTensionRule.CauseWord`: "border", "losses", "hunger", "faith", "goodwill"; a carried war's cause is RimPacts' own text or empty) |
| Occupied towns | `TownHolders.Occupied` and `OccupierOf`; `GameComponent_PhobosWars.Occupy` writes a fall (and the old losses' ledger) |
| Losses a side has had | `WarTensions`' old-loss ledger, and `WorldWarKeeper.LostShares` for World War blocs |
| Where it runs | `GameComponent_PhobosWarEngine`'s quadrum turn: WarShares, then `WorldWarKeeper.Turn(shares)`, then `WarFronts.Turn(this, shares)`, then `WarTensions.Turn`, then Grow. **The ending belongs after `WarFronts.Turn`** (a fall this quadrum counts) and before tension (so a peace's truce is seen by this quadrum's `Begin`) [agent's lean] |
| The figures | `WarFigures` on the radio's rules Def (`wars`; `RadioDefs.cs`), every one [A]. A 60-day truce is `truceDays` or the like, there |

**Open points the next session decides, each marked [A] in the record's "Step 4" lines:**

- **An ordinary war has no list of starting towns**, unlike a World War bloc (`PhobosBloc.startingTowns`). The agent's lean: count a side's
  own towns the foe holds now (`TownHolders.OccupierOf(town) == foe` over towns whose `Faction` is the side), out of the side's towns plus
  those, which needs nothing new saved. Saving the towns at the war's start is the other way.
- **The hard-times run per side** (WW6's "quadrums with most of its towns in hard times") needs saving per war and side, as the bloc's
  `hardRun` is; the engine's `sieges` dictionary (saved as "PhobosWarEngine_Sieges") shows the pattern for a small saved table.
- **"Cause answered"** per cause word: the agent's lean is "border": the starter holds at least one of the foe's towns it faced; "losses":
  the starter's own towns the foe held at the start are back (or none are held now); "hunger", "faith", "goodwill": answered once it holds
  any of the foe's towns. Say in the record that this is a reading of the design, for the owner.
- **Step 2's "losing" reads only World War blocs** (`WarTensionRule.Losing` fed by `LostShares`): once ordinary wars have weariness, a
  faction losing an ordinary war should count as losing too (hope needs "no war it is losing").
- **Peace gives `before` back** through `WarRelations` (a new `Restore`, using the game's Set and Recalculate, never for the player), so
  relations return through the game's own thresholds. A town given back at peace is no loss (`Occupy`'s `fell` false).

**Tell it** (WA10): a peace and its terms in the radio log's world news, a notice of kind `PhobosRadio_WarNews` (as `WarTensions.TellBegun`
does), and the gazette (a new `WarStage`, e.g. "Peace", with its line in `PhobosRadio_Gazette.xml`). **Seen notes**: one for a peace asked,
one for terms settled, with variant (asked, offered, beaten) and values; add rows and evidence (a generic key used by two rows needs a
"shared" entry or narrowing by variant). **A dev action** "Wars: end a war now (test)" helps the owner's test.

**The colony's wars** get their truce here too, but their peace (asked at the desk, the score) is step 5. Keep this step to wars between two
other factions plus the shared truce figure; say so in the record.

### Practical notes from the last session

- **Python runs from script files only**: write it into the scratchpad and run `python -I script.py "$(pwd)" </dev/null`. A lone `python -`
  or a heredoc into Python is refused by the owner's guard hook.
- **Files mix CRLF and LF.** Edit by script with `splitlines(keepends=True)`, or keep each file's own ending; row inserts into
  `docs/development/in-game-test-pass.md` failed once on this.
- **Versions**: `python scripts/release.py constants --set PhobosFramework.version=X --expect PhobosFramework.version=OLD --set
  PhobosRadioFramework.version=Y --expect PhobosRadioFramework.version=OLD --apply`. Changelog entries go under "## [Unreleased]", with no
  backticks.
- **Claims**, from `external/phobos-modkit/python`: `python -m phobos_modkit claims take "phobos-rimworld Radio Framework X" --by NAME` (no
  `--root`). Take "wars of ours slice 6" (released for you on 14 Dec 2026), and claim the test rows too.
- **The gate**: `python scripts/check-all.py > gate.md && git add <named files> && git commit -F msg`. **Never add
  `config/workshop-publishing.json`**: it is the owner's upload record. Run `python scripts/doc-tables.py --write` after setting or text
  changes; the words tool's judge (`python -m phobos_modkit words judge ...` from `external/phobos-modkit/python`) for new player texts.
- **Shared files** (`config/test-evidence.json`, `docs/development/in-game-test-pass.md`, the Radio CHANGELOG) are often dirty with another
  session's work: message its holder and agree who commits what. Never stage part of a file.
- **Rule tests** live in `tests/PhobosFramework.Rules.Tests/WarTensionRuleTests.cs` (68 WarTension and WorldWar tests passed after step 3).
- **If the power is cut** (the owner's 'parents' at the breaker), run `python -m phobos_modkit power-cut --no-fsck` from
  `external/phobos-modkit/python` before anything else, then re-run the gate.

## Read this first (gotchas)

- **The owner's test of the move off RimPacts (rows 2443 to 2449) had not reported back when this was written.** If a fault in the move is
  reported, it comes before slice 6: read `Player.log` with `python scripts/triage-log.py` first. The "RimPacts conversion" session holds the
  claim "RimPacts move slice 4" until that test is done; message it, or take the claim over once it has ended.
- **After the move, ordinary wars stand still until this slice is built** [C]. The move carries RimPacts' wars between two factions onto our
  list (MV4), but only the World War has fronts, weariness and a peace of ours. The owner's autosave of 13 Dec 2026 holds one such war
  (Faction_46 against Faction_48, a pirate war) beside 26 truces. Step 3 below gives carried wars their fronts; nothing needs a fix before it.
- **Once wars of ours run, hostility alone stops meaning war** [C]. `FactionWars.AtWar` (`src/PhobosFramework/WorldMap/FactionWars.cs`) reads
  our list once it is kept (`FactionWars.Listed`); before the move every hostile pair counts. So the economy's war days, the living sky's
  strikes and supply contracts' enemies follow real wars only. **`FactionWars.AtWar` stays the one seam for who is at war**: the traffic at sea
  session's slice I3 (LR60, blockades) reads it, and `TownHolders.Occupied` and `OccupierOf` keep their shape. **Message that session if
  either has to change.**
- **One system at a time.** All of slice 6 stands down while RimPacts runs and the move has not carried its wars:
  `WorldWarKeeper.StandsDown` (`src/PhobosRadio/Services/WorldWar/WorldWarKeeper.cs`, line 41). Every new quadrum turn and button checks it.
- **The storyteller rule holds** (`src/AGENTS.md`). A war between other factions is the world's. A war on the colony makes the foe hostile,
  which already lets the storyteller choose its raids. **Ours never adds, sizes or brings forward a raid**, and the colony's own homes are
  never fronts (WW5).
- **Honest data, not dice.** Nothing in slice 6 rolls: tension, hope, fronts, weariness and the score are all measured. The record's "Where
  randomness stays" table lists the only exceptions (map battles, names, who a levy's fighters are).
- **The pirates' answer (card 2):** permanent enemies stay the game's hostility. They never start a war of ours, never take towns, and are
  left out of tension's pairs. Nine of the owner's 45 meeting pairs are with a permanent enemy.
- **Faith of conquest means Supremacist or Raider memes.** The colony's own faith (Ideo_39 in PG22) is Supremacist, with the Chthonian cult
  structure, so every pair with the colony scores the faith part. Read memes from the ideo's own memes, never from its name.
- **The colony's tension is inflated for now**: it holds 43 towns, 42 of them occupied in the World War, which count as losses to their owners
  and press on many borders. That is honest; it falls at the World War's peace (WW7). Do not tune the figures down to hide it.
- **Radio rules: performance first.** Read `src/PhobosRadio/AGENTS.md`. The cost is stated in the record (once a quadrum over 45 meeting pairs
  and the listed wars' fronts; nothing per tick). **Ask the owner, and ask them to save, before recording their game** with `scripts/perf.py`.
- **A feature that needs someone at a desk calls the best colonist to one** (`RadioDeskCall`, `src/PhobosRadio/Services/RadioDeskCall.cs`, held
  by a code guard). Declaring war (WA7) and asking for peace (WA9) go through it. "Nobody is at the desk" is never a refusal by itself.
- **Three settings are designed (WA13); report each when built**: its label, what it does, its default and where it is (the Radio Framework's
  settings, beside **Client states** and **World Wars may begin**). The owner's words for the first: **"This should most definitely be a
  setting with explanations given for each and 0.5 is the default."** Each choice needs its own explanation in the settings window.
- **Take claims before a version or a test row, and fetch again just before committing.** Other sessions raise the Framework and Radio versions
  often: when this was written, main had D'thorga Framework 0.661.1 and Radio Framework 0.452.1.
- **Practical gotchas from the last session:**
  - Python through a Bash heredoc or a lone `python -` is refused: write scripts into the scratchpad and run them with
    `python -I script.py "$(pwd)" </dev/null`.
  - Doc index lines in `docs/development/README.md` are at most 160 characters (the gate checks it).
  - Changelog entries take no backticks. After a merge of another session's version bump, run `python scripts/release.py constants --check`.
  - Never write "untested". The owner installs everything in the Companion: end with what is pushed and its version, never an offer to install.
  - In-world text never names a mod: write "the old treaties", never "RimPacts", in anything a player reads.

## The scratch run, to check the built code against

The tension figures were tried on the owner's save PG22 before building. The script is kept at `K:/phobos-rimworld/scratch/tension_run.py`
(with `show_pairs.py` beside it). Run it as `python -I K:/phobos-rimworld/scratch/tension_run.py REPO PG22 key=value ...`; each `key=value`
overrides one figure. It reads the save's index (`K:/phobos-modkit/cache/rimworld-saves/PG22.sqlite`) and the patched Defs read-only, and
writes `tension_pairs.json` beside itself.

What it found, at the default line of 0.5: **45 pairs meet within 40 tiles; 7 other pairs pass the line and 4 of them have hope; 4 factions
could declare on the colony** (Anlium 0.71, the Cannibal Lineup 0.67, Moinmoil 0.51, Hinistia 0.50). The tensest pairs are Esdio and Moinmoil
(0.80) and the Cannibal Lineup and the Ryūmon Protectorate (0.75). The full table is in the record.

**After step 1, run the built rule over the same figures** (a unit test, or a dev action that writes each pair's parts to the log) and compare
it with the script's `tension_pairs.json`. A difference is either a bug or a simplification in the script (it uses each town kind's average
size rather than each town's own draw); say which.

## What is built that slice 6 stands on

| Piece | Where | What to use |
| --- | --- | --- |
| The war list (WW1) | `GameComponent_PhobosWars`, `src/PhobosFramework/WorldMap/WorldWars.cs` | Sides, begun, cause, ended, truce end. Carried wars are on it already; `CarriedFromRimPacts` says the move ran |
| Who is at war | `FactionWars` (`AtWar`, `Listed`), `src/PhobosFramework/WorldMap/FactionWars.cs` | The one seam (gotcha above) |
| Who holds a town (WW2) | `TownHolders`, `src/PhobosFramework/WorldMap/TownHolders.cs` | `Occupied`, `OccupierOf`: an occupied town's holder, apart from its owner (WA5) |
| A town changing hands, as news | `TownOwners`, `src/PhobosRadio/Services/TownOwners.cs` | WA2's old losses are written from each change of holder between two factions |
| The rules, game-free | `WorldWarRule` and `WorldWarFigures`, `src/PhobosFramework/Rules/WorldWarRule.cs` | `TownStrength`, `Reach`, `Fronts`, `Falls`, `BlocWeariness`, `AsksForPeace`, `Weary`, `End`, `KeptByOccupier`, `TruceHolds`, `PairKey`. Tension, hope and the score join them as rules of their own (a new `WarTensionRule` or the like), game-free |
| The figures | `RadioDefs.cs` near line 1416 (`worldWar = new()`) | The pattern for a new `wars` figures block, every figure marked [A] for the owner to tune |
| The war engine's quadrum turn | `WorldWarKeeper.cs` (`GameComponent_PhobosWarEngine`) and `WorldWarKeeper.Growth.cs` | The one place all of this runs. **`Growth.cs` near line 50 holds WW4's stand-in, "every pair of hostile neighbours"**: retired by step 2 |
| Town kinds and their size | `TownKinds`, `src/PhobosFramework/WorldMap/TownKinds.cs`; `PhobosTownKindDef` | People and tech level for a town's strength |
| The economy's verdict | `EconomyPlace` in `src/PhobosFramework/Rules/EconomyRule.cs` | Recession for the hunger part; a siege (EC5) measured from supply that stops arriving |
| Client states | `src/PhobosRadio/Services/ClientStates/` (`ClientStates.cs`, `ClientCalls.cs`, `ClientOrders.cs`) | Loyalty and burden for WA11; a call for help (CS11); an order that travels (CS10, CS12) |
| The move's carry | `RimPactsMove.Wars.cs`, `RimPactsOccupation.cs` | How a carried war looks on our list |
| The Ledger and its war lines | `ClientStatesUI.cs` (`ClientsPage.Button`, `ClientIcons`, including `WorldWarSides`) | Buttons with an icon, a refusal and a tooltip; the war score's line (WA8) |
| Settings | `src/PhobosRadio/RadioMod.cs`: the field near line 417, `Scribe_Values` near 555, the Companion's `Tick` list near 714, the window near 943 | Each new setting goes in all four places. A choice of three needs a picker, not a check |
| Debug actions | `src/PhobosRadio/Debug/WorldWarDebugActions.cs` | Add "start a war between two factions", "end a war", "show tension" for the owner's tests |
| The news | The radio log's world news (`RadioLog.Add(RadioLogKind.World, ...)`), the gazette's `War` kind | As slice 3's news is written (WW11) |

## The steps, in order

Each step is its own commit. Each carries:
- its changelog entries (Radio Framework, and D'thorga Framework where a rule or the war list changes), and test rows claimed first;
- its evidence in `config/test-evidence.json`, and its `Seen.Note` calls (`src/AGENTS.md`);
- its rows in the record marked built, with a "Slice 6 as built" section there, and the record's status line updated.

Read `external/phobos-modkit/rules/designs.md` and `external/phobos-modkit/rules/words.md` before starting.

1. **WA2 and WA1: old losses and tension.** A small saved ledger of losses per pair, written from `TownOwners`' changes of holder and fading
   over three years [A]. Then tension once a quadrum for each pair within 40 tiles, from its five parts as the record's WA1 row now states them
   (border full at 12 facing towns, hunger as recession beside not-recession, losses full at 4, faith only with a faith of conquest, goodwill).
   A client and its patron are never a pair; permanent enemies are left out. Past half, the pair's goodwill falls a little each quadrum [A].
   Show each part where the pair is shown, and add the "show tension" debug action. **Check it against the scratch run** (above). No war
   begins yet.
2. **WA3, WA13 and WA10's first lines: a war begins.** When tension passes the line of **"How warlike the world is"** (Quiet 0.6, **Grudges and
   hard borders 0.5, the default**, Restless 0.4, each explained) and the side that would start it has hope (a quarter stronger along their
   shared front, no truce, no war it is losing), it declares, with its cause named from the largest part. Add all three settings now:
   **"How warlike the world is"**, **"Wars may begin among the world's factions"** (on) and **"Factions may declare war on the colony"** (on,
   used in step 5). Retire WW4's stand-in in `WorldWarKeeper.Growth.cs`: a World War then grows only from wars on our list. The radio and the
   gazette tell a pair past half and a war begun.
3. **WA4 and WA5: fought by fronts.** Each listed war's fronts by `WorldWarRule.Fronts`, each side a faction with its client states. A faction at
   several wars splits its strength by the towns each front faces. A town that holds two quadrums in a row with its supply cut is besieged
   (EC5). A won town is occupied until peace, through `TownHolders`; no razing. **This also gives the carried wars their fronts**, so the owner's
   carried war starts to move here.
4. **WA6: ending from exhaustion.** Each side's weariness as `BlocWeariness`, plus its cause answered for the side that began it. A side past its
   line asks for peace; a side whose cause is answered offers it. Terms by WW7's rule. Then a truce of **60 days, one year** [O], for ordinary
   wars and the colony's.
5. **WA7, WA8 and WA9: the colony's own wars.** A cause within the last year (a raid on its maps, a client's town taken or held, its caravan or
   people attacked, a war on its client or ally), declared at the radio desk or by courier from the Ledger, through `RadioDeskCall`. Other
   factions may declare on the colony from their tension with it, told by radio first, behind the setting. The score moves only by deeds
   (+18, +25, +5, -20, -25 [A]), shown on the war's line in the Ledger. Peace asked at the desk and accepted from facts (weariness past its line,
   or a score of 30 or more; the foe offers at 30); terms from the score, reparations from what the foe really has.
6. **WA11: client states in wars.** A client joins the colony's war when its loyalty is above half and it has a town within reach of the foe,
   or says why it stays out; joining weighs on its burden. A war against a client reaches the colony as a call for help. A client declares
   war only on the colony's order.

**WA12 needs no code**: allies join only by treaty, which waits for the diplomacy slice (DY1). Check only that a World War still grows from
listed wars through goodwill (WW4) once step 2 retires the stand-in.

**WA10 rides along** with each step: each new event writes its radio line and gazette item in the commit that makes the event.

**Measure after steps 3 and 5** with `python scripts/perf.py`, on the owner's colony, asking them first and asking them to save.

## After slice 6

- **Slice 5**, restless and free (CS3, CS7: towns asking to join, breaking away, independence), was designed in rows but has no cards yet.
- **Slice 7**, diplomacy (DY1 to DY5), is to be designed in full first, with its cards.
- **Then RimPacts can go**, on the owner's word (slice 8).
- The look as a Companion page from the save (slice 4's last piece) was set aside as the agent's lean; it waits for the owner.

Each slice waits for the owner's word.

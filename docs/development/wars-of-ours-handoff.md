# Hand-off: wars of ours, slice 6 of client states, wars and diplomacy (13 Dec 2026)

**Status (13 Dec 2026):** being built by the session "Wars of ours". **Steps 1 to 3 are built** (WA1, WA2: Radio Framework 0.456.0, Framework
0.664.0; WA3, WA13's first two settings: Radio Framework 0.458.0, Framework 0.667.0; WA4, WA5: Radio Framework 0.459.0, Framework 0.668.0;
the record's [Slice 6 as built](client-states-wars-diplomacy.md#slice-6-as-built) says what differs from below). Steps 4 to 6 are not, and
step 3's measure with perf.py waits for the owner's word. **All eight of its cards are answered**, so building can go on without asking. What it stands on is built and pushed:
- slice 3, a World War of ours (WW1 to WW12), whole by Radio Framework 0.428.0 with D'thorga Framework 0.641.0;
- slice 4, the move off RimPacts (MV1 to MV7), whole by Radio Framework 0.450.0, with its pictures in 0.451.0 and its save check in
  phobos-modkit 1.237.0.

The design is [client-states-wars-diplomacy.md, slice 6](client-states-wars-diplomacy.md#slice-6-wars-of-ours-designed-13-dec-2026). That
section's rows, its cost, its run on the owner's world and its answers table are the specification. This page says what to know first, what
is built that slice 6 stands on, and what to build in what order.

This hand-off comes from the session that built slice 4 and designed slice 6 (named "RimPacts conversion"). **The owner asked for it** (13 Dec
2026): "Create a handoff for another session to get building with Slice #6. This session has already grown quite large." Read only what each
step names, and use the tools before reading code.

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

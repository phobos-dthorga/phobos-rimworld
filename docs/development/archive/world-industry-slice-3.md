# World industry, slice 3: towns act (plan, 18 Dec 2026)

**Status (22 Dec 2026):** **slice 3 is built, all seven pieces.** Pieces 4 to 6 came together on 22 Dec 2026 (slices `wi-s3.4` to `wi-s3.6`): D'thorga
Industry 0.2.0, Framework 0.860.0 and Signals and Society 0.543.0; what was chosen in building them is under each piece. Its cost in the
running game is not measured yet: that waits for the owner's yes. Earlier: **the owner gave the go for slice 3 on 20 Dec 2026** [O], by starting the session that builds piece 0 from
its button; the go is recorded in `config/designs/wi.json`, which says piece by piece what is built. **Piece 0 is built**: D'thorga
Industry 0.1.0, the mod's frame (slice `wi-s3.0`). **Piece 1 is built**: Framework 0.815.0, `PlanLifeRule` (slice `wi-s3.1`). **Piece 2 is built**: Framework 0.820.0, the initiative kit (slice `wi-s3.2`). **Piece 3 is built**: Framework 0.824.0 and Signals and Society 0.532.0, a town's purse (slice `wi-s3.3`). The plan was written on the owner's word of 18 Dec 2026: "Write a plan for world
industry slice 3, 'Towns act' ... Plan only, no building". Each piece is built on the owner's go. **The owner answered all seven `wi3-`
cards the same night** ([the answers](#the-owners-answers-18-dec-2026)): six as the agent leaned; **slice 3 is built after slice 2's
pieces 1 and 6** (prices, and deals felt in towns' fortunes); and halls come in **small, medium and large**. **Both are built** (piece 1, Framework
0.779.0; piece 6, Framework 0.783.0 and Signals and Society 0.520.0, 18 Dec 2026), so nothing held slice 3 back once the owner gave the go.

**The answer, in one go:** slice 3 starts **D'thorga Industry** and gives towns a mind of their own. Towns look at their goods once a
quadrum, and now and then build, grow or close a **hall inside the town** (a tannery, a foundry, a gunsmith), paid from **a purse of their
own**, with **the reason always kept and told**. The choosing is one **initiative kit** in D'thorga Framework, which the attack planner
shares, so there is never a third planner. It is built in **seven pieces**; the first three change nothing in play.

The scope is item 3 of [the world industry record's slices](../world/world-industry.md#slices-proposed-a): **IN1 to IN9 and IN46**. Every row
named here is in that record ([Part A](../world/world-industry.md#part-a-the-initiative-kit-in1-to-in8), [Part B](../world/world-industry.md#part-b-goods-and-what-towns-make-in9-to-in15),
[Part G](../world/world-industry.md#part-g-who-notices-in46-to-in50)).

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal, for the owner to revise; **[C]** read in our
code or the game's on 18 Dec 2026; **[sum]** worked out by hand; **[measured]** from a tool run.

## Read this first (gotchas)

- **It never sends a threat** (IN6; `src/AGENTS.md`, the storyteller rules). No choice can ask for a raid, its size or its timing. A
  code guard holds it (piece 2).
- **No dice** (IN3; the shared rule "honest data, not dice"). The highest score wins; a tie falls by a seed from the world and the town,
  through the Framework's `SeededPickRule` [C], as the raid's home town does.
- **There is never a third planner** (IN1). The attack planner's sums for a plan's life move into one rule first (piece 1), **changing
  nothing in play**, and both kits use it.
- **Towns' savings exist only for radios today** [C]. `TownSavings` in Signals and Society keeps what a town puts by towards its next
  radio, keyed to its radio record. **Halls must not spend the radio money**, or radios and halls starve each other. So slice 3 needs a
  purse of its own (piece 3; the owner's answer to card `wi3-purse`).
- **Halls change what towns make, not prices.** A hall's work adds to its town's goods by `GoodsTownRule.Makes`'s own `hallWork` slot
  [C], never more than 25 in 100 of the town's output (IN11). Prices, stock and trips move only once slice 2 is built
  ([what waits on slice 2](#what-waits-on-slice-2)).
- **Installing it must not move the economy** (IN13). A town's usual share is set the first quadrum; a hall's goods count as a change
  from it, as a good harvest does. **Removing it must not cause a slump either** (see [saves](#saves-and-removal)).
- **Performance first** (`src/PhobosRadio/AGENTS.md`, the owner, 23 Nov 2026: "performance is our outmost concern"). Nothing runs
  per tick. The cost of every piece is [written below](#what-it-costs-to-run), and is measured before and after, **on the owner's yes,
  with the game saved first**.
- **Check "D'thorga Industry" is free on the Workshop before its first upload.** Among the owner's installed mods, the only name with
  "Industr" in it is "Munitions Industries for VFE - Factory" [measured, 18 Dec 2026]; the whole Workshop is not searched by our tools.

## What the owner has already chosen

From [the owner's answers of 17 Dec 2026](../world/world-industry.md#the-owners-answers-17-dec-2026). [O]

| Question | The owner's answer | What it means for slice 3 |
| --- | --- | --- |
| Its own mod? | **Yes: D'thorga Industry**, with D'thorga Framework and Signals and Society as hard dependencies | Piece 0 makes it |
| Its description line | **"Manufacturing, trade and enterprise across a living world."** | The About file and the Workshop page open with it |
| Where other factions' halls are | **Inside towns**, plus a few real places | Slice 3 builds the inside-town halls; real places are slice 4 |
| What towns may do by themselves | **All four**: build, grow and close halls; open mines, farms and camps; make deals; come to you with offers | Slice 3: build, grow and close. The rest is slices 4 and 6 |
| How goods are divided | **About 20 families**; a hall works in one, or names one good in it | A hall kind names a family, and may name one good |
| How quickly towns act | **Ordinary**, about every two game years, and "Up to the player what they desire as a setting" | The setting **How busy towns are** |
| What is built first | **Watch only** (slice 1, built) | Slice 1 is on main (commit 66a7c4825) |

## The new mod: D'thorga Industry

**Why a mod of its own** [O, 17 Dec 2026]: its art and its audience differ from the radio's. **The parts every mod can use stay out of
it** (the record's table): the kit and the sums go in D'thorga Framework; prices and the living economy stay in Signals and Society; hall
kinds, their texts and their pages go in D'thorga Industry.

### Its setup (piece 0)

As D'thorga Submarines was set up on 16 Dec 2026 (commit 63d0dfa68) [C]. Every name is [A] until the owner says otherwise, except the
mod's name and description line [O].

| What | Where | What it holds |
| --- | --- | --- |
| Folder | `mods/PhobosIndustry/` | `About/About.xml`, `LoadFolders.xml` (a `1.7` folder and `Common/`), `CHANGELOG.md`, `README.md` |
| Package ID | `PhobosDthorga.Industry` | `mods/AGENTS.md`'s rule; never changed once published. Also the Harmony ID, though slice 3 needs no Harmony |
| Dependencies | `modDependencies` | D'thorga Framework, D'thorga Signals and Society (hard, [O]); nothing optional yet |
| Code | `src/PhobosIndustry/PhobosIndustry.csproj`, `IndustryMod.cs` | Its settings and its logger (`Logs.For`, a static field named `Logger`) |
| Product | `config/products.json` | Id `rimworld-industry`, names `["D'thorga Industry"]`, folder `PhobosIndustry`, changelog, package ID, `inRows: ["Industry"]`, paths `src/PhobosIndustry/**` |
| Workshop | `config/workshop-publishing.json`, `workshop/PhobosIndustry/page.bbcode`, a line in `workshop/README.md` | The page opens with the description line and carries "dthorga" (`brand.md`); **agents never upload** |
| Indexes | `docs/README.md`, `docs/development/building.md`, `docs/player-guide/getting-started.md` | One line each; the guide's table of what each mod needs is filled by `python scripts/doc-tables.py --write` |
| Its README | Before the first section | The description line, "dthorga", what it needs, and whether removal is safe |

### Trade stock

**Slice 3 makes no item and no building**, so it adds no row to `config/trade-stock.json` and the gate's "trade stock" step has nothing
new to check [A]. Halls inside towns are lines in a saved book, not things. **The first thing D'thorga Industry ships that can be carried
or packed up gets its row in the same commit** (`external/phobos-modkit/rules/trade.md`); slice 4's surveying kit or slice 5's hall
fittings are the likely first. When that comes, a trade tag of its own (`DThorga_IndustryGoods`) is a question for the owner then, since
the eight tags are the owner's (card `ts-tags`, 14 Dec 2026).

## How it fits together

```mermaid
flowchart TB
  subgraph FW[D'thorga Framework]
    PL[PlanLifeRule: stages by dates] --> AR[AttackPlanRule: attack plans]
    PL --> IR[InitiativeRule: score, line, pick, tie by seed]
    IR --> IC[GameComponent_PhobosInitiatives: the ledger, one look a day for that day's towns]
    TP[TownPurses: a town's money for works]
    IH[IndustryHalls: hall work and inputs by town]
  end
  subgraph SS[D'thorga Signals and Society]
    LE[Living economy, each quadrum] -->|a share of output| TP
    WI[WorldIndustry pass: makes, needs, deals] -->|asks| IH
    GZ[Gazette]
    LG[Ledger: Industry page]
  end
  subgraph IND[D'thorga Industry]
    HK[PhobosHallKindDef: about 20 kinds]
    CH[Choices: build, grow, close a hall] --> IC
    HB[GameComponent_PhobosHalls: the halls book] --> IH
  end
  IC -->|pays from| TP
  IC -->|a choice ends| HB
  HB -->|opened, grown, closed, slowed| GZ
  HB -->|reasons and why not| LG
```

## The pieces, in build order

Each piece is its own version and changelog entry, its test rows claimed first and its seen notes mapped in `config/test-evidence.json`
in the same change (`src/AGENTS.md`). The gate passes before each commit. Version numbers are taken by claim at the build, never now.

| Piece | Rows | Mods | Changes play? | Waits on |
| --- | --- | --- | --- | --- |
| 0. The mod's frame | - | Industry 0.1.0 | No | The owner's go, **after slice 2's pieces 1 and 6** [O] |
| 1. One rule for a plan's life | IN1 | Framework | **No**: the attack planner moves onto it | - |
| 2. The initiative kit | IN1 to IN4, IN6 | Framework | No: no choice exists yet | Piece 1 |
| 3. A town's purse | IN4 | Framework, Signals and Society | No: it only fills | Piece 2 |
| 4. Halls in towns | IN9, IN11, IN12, IN15 | Industry, Signals and Society | **Yes**: towns build halls, and make more of a family | Pieces 0 to 3 |
| 5. Telling | IN5, IN46 | Industry, Signals and Society | Only what is told | Piece 4 |
| 6. You can push | IN7, IN8 | Industry, Signals and Society | Yes, on your order | Piece 4 |

### Piece 0: the mod's frame (D'thorga Industry 0.1.0)

**Built** (D'thorga Industry 0.1.0, 20 Dec 2026). Its settings class is empty, so the mod has no settings window yet; the
section **Towns act** comes with the pieces that use it. No Workshop preview picture yet: its tries are being made for the owner to pick.

The files in [its setup](#its-setup-piece-0), with settings that do nothing yet and a changelog that says so for players. **Rules:**
`mods/AGENTS.md` (package ID, brand, About), `external/phobos-modkit/rules/brand.md` ("dthorga" on every public page),
`external/phobos-modkit/rules/licences.md` (before its first public page), `external/phobos-modkit/rules/builds.md` (adding a project).

### Piece 1: one rule for a plan's life (IN1)

**What the two kits share** [C, read in `Rules/AttackPlanRule.cs` and `Rules/AttackReasonRule.cs`]:

| Shared part | The attack planner today | One rule for both |
| --- | --- | --- |
| Stages by their dates | `AttackPlanRule.Next`: look, gather, ripe, each for its days, gather longer by distance | `PlanLifeRule.Next(stageIndex, since, now, durations)` over a list of stages |
| A stage at a past tick | `AttackPlanRule.StageAt` | `PlanLifeRule.StageAt` |
| Afoot or ended | `Afoot`, `ToldEnded` | `PlanLifeRule.Afoot`, `ToldEnded` |
| One at a time, and a world cap | `MayMake(afootByFaction, afootInWorld, worldCap)` | `PlanLifeRule.MayMake` |
| The best of several, never random | `AttackReasonRule.Pick`: felt most, then nearer, then older | `InitiativeRule.Pick` (piece 2): scored most, then the seed |

**Files:** `src/PhobosFramework/Rules/PlanLifeRule.cs` (new, game-free); `Rules/AttackPlanRule.cs` keeps its public names and calls the
new rule, so `PlanStage` stays saved by name and **no saved key moves** (`tests/test_attack_plan_save_keys.py`). Tests in
`tests/PhobosFramework.Rules.Tests/PlanLifeRuleTests.cs`; the attack planner's own tests pass unchanged, which is the proof that nothing
moved. **A code guard** (`config/code-guards.json`, id `plan-life`): a stage-by-date sum outside `PlanLifeRule` fails the commit
(`external/phobos-modkit/rules/one-place.md`).

**Built** (Framework 0.815.0, 20 Dec 2026) [measured]: `python scripts/attack-replay.py totals` over the owner's newest save gave the
same output, byte for byte, before and after the move (75 plans, 35 raids from a plan, 31 stood down ripe too long, 27.6 days from gathering
to raid), and so did `--sweep ripeDays=-1,0,10,60`, `--sweep lookDays=0,1,7` and `totals --set ripeDays=-1 --set lookDays=0` (a ripe plan
that waits for ever, and no days of looking). The attack planner's tests pass unchanged. `PlanLifeRule.Forever` stands for a stage that never
moves on by its dates, as a negative `ripeDays` did [A]. The attack plan replay now compiles `PlanLifeRule.cs` beside `AttackPlanRule.cs`.
Rows 2571 and 2572 (a plan's stages, and one that stands down) already watch what this piece must leave unchanged, so it adds no row [A].

### Piece 2: the initiative kit (IN1 to IN4, IN6)

**What it is:** an actor looks at its choices once a quadrum; each choice is a Def saying its cause, cost, stages and end; the best one
above its line starts, is paid for, and runs through its stages. No choice exists yet, so nothing happens in play.

| File (all `src/PhobosFramework/`; the `Initiatives/` ones in `src/PhobosRadio/` since Framework 0.950.0) | What it holds |
| --- | --- |
| `Rules/InitiativeRule.cs` | Game-free, with tests: score against a line; the highest wins; ties by `SeededPickRule` with the world's seed and the actor's ID (IN3); one piece of work at a time (IN4); the least gap between starts, by how busy towns are |
| `Initiatives/PhobosInitiativeDef.cs` | A choice: `workerClass`, `line` (the least score to start), `cost` (silver), `stages` (each a key, its days, more days per level), and its words. **No field can name an incident, a raid or a threat** (IN6) |
| `Initiatives/InitiativeWorker.cs` | The one small class a modder writes (IN52): `Score(actor)`, `Why(actor)` (the reason in words), `WhyNot(actor)` (what is missing), `Begin`, `OnStage`, `End` |
| `Initiatives/InitiativeActor.cs` | The contract: an ID, a tile, a faction, a purse. **A town only, in slice 3**; a camp or a client state later, with no new field |
| `Initiatives/GameComponent_PhobosInitiatives.cs` | The ledger: each actor's work afoot, its stage since when, the reason kept, the last "why not", and when it last started something. Saved |
| `Initiatives/InitiativePace.cs` | The pace a player chose (off, slow, ordinary, busy), registered by a mod's setting; the Framework's own default is ordinary |

**When it runs:** once a day, on the ledger's own day pass, the towns whose day it is: each town has a day of the quadrum from its ID,
so about **31 towns a day** in the owner's world of 469 [sum: 469 / 15]. Each is scored for every choice it may take. **How busy towns
are** sets the least gap between one town's starts [A]: busy one game year, ordinary two [O], slow four; off, no town starts anything.
That is a fixed gap, never a chance.

**Rules it follows:** `src/AGENTS.md` (shared code lives once; game-free rules in `Rules/` with tests; derived state never saved; every
saved key prefixed `Phobos` and pinned); the shared `one-place.md`. **A code guard** (`config/code-guards.json`, id `initiative-no-threat`):
nothing under `Initiatives/` or a choice's worker may name `IncidentWorker`, `IncidentDef`, `RaidStrategyDef` or `StorytellerUtility`
(IN6). The attack planner's own guard (FA111) still holds every forced raid.

**Built** (Framework 0.820.0, 20 Dec 2026), with these choices of the agent's [A], for the owner to revise:

- **The pace's names**: the enum is `InitiativePaceKind` (off, slow, ordinary, busy) in `Rules/InitiativeRule.cs`, so the game-free rule can
  read it; `Initiatives/InitiativePace.cs` is its registry.
- **The ledger keeps one book an actor** (`PhobosInitiativeBook`): its work afoot (`PhobosInitiativeWork`: the choice by defName, its stage
  by key and since when, its level, its reason, and its stages reached with their ticks, as an attack plan keeps them), when it last
  started, what it last did and why, and its last "why not" (which choice, the worker's words, the silver short, and when). A book is made
  only when a town has something to keep, so with no choice installed there are none.
- **The pass runs at tick 2333 of each day** (the attack planner's is 1777), moves every town's work afoot on, and lets the towns whose day
  of the quadrum it is look (`InitiativeRule.DayOf`: the town's ID modulo 15). A town gone ends its work unfinished and drops its book.
- **A worker that throws is passed over** for that answer, with one error in the log, so another mod's worker never stops the pass.
- **"Why not"** is kept for the highest-scored choice below its line when its worker says what it lacks, and for a cleared choice the town
  cannot pay for, with the silver it is short.
- **Until piece 3, nobody keeps a purse**, so a choice that costs anything waits, short by all of it.
- **The code guard `initiative-no-threat`** refuses `IncidentWorker`, `IncidentDef`, `IncidentDefOf`, `IncidentParms`, `RaidStrategyDef` and
  `StorytellerUtility` in `Initiatives/`, `InitiativeRule.cs` and `src/PhobosIndustry/`; `tests/test_initiative_save_keys.py` refuses a choice
  field named for a raid, a threat, an incident, an attack, an assault, a siege or the storyteller.
- **No test row** [A]: nothing happens in play, and the plan's row "The kit loads, and nothing happens" would be noted by nothing. The
  gate's builds, the rules tests and the save-keys test hold the kit until piece 4 gives it a choice.

### Piece 3: a town's purse (IN4)

**What it is:** each town puts by a little of its output for works. A choice is paid from it; a town too poor waits, and says what it
lacks.

| File | What it holds |
| --- | --- |
| `src/PhobosRadio/Initiatives/TownPurses.cs` (in the Framework until 0.950.0) | The contract: what a town has, `Pay`, `Put`; registered by the mod that fills it, and empty without one |
| `src/PhobosRadio/Services/LivingEconomy/WorksPurse.cs` | Signals and Society fills it on the living economy's quadrum turn: a share of the town's output, less in hard times, nothing while fallen. Saved as one line a town |
| `src/PhobosRadio/Rules/PurseRule.cs` | Game-free: how much goes in from output and verdict, the most it holds, what a gift adds |

**The figures** [A, for the replay to set]: **2 in 100 of a quadrum's output** goes in, and a purse holds at most **two years of that**.
So a town of the middle size (about 8,051 silver a quadrum [measured, the record]) puts by about 160 a quadrum, and a small hall
costing about 800 waits five quadrums [sum]. **The purse is its own** (the owner, card `wi3-purse`, 18 Dec 2026): radios keep their
savings, and installing D'thorga Industry changes nothing about them.

**Built** (Framework 0.824.0, Signals and Society 0.532.0, 20 Dec 2026), with these choices of the agent's [A], for the owner to revise:

- **The purses are saved on a component of their own**, `GameComponent_PhobosWorksPurses` in `WorksPurse.cs` (keys `PhobosWorksPurses_Lines`,
  one "ID:silver" line a town, and `PhobosWorksPurses_FilledFor`), pinned by `tests/test_works_purse_save_keys.py`, not beside the usuals in
  `GameComponent_PhobosIndustry` as the table below planned. It keeps the purse apart from world industry's pass, which another session was
  changing that day, and from its setting: purses fill whenever the living economy runs.
- **It fills once a day after the economy's turn** (tick 2711 of each day): finding the economy's quadrum moved on, it takes each town's
  output for the quadrum just closed and its verdict from the economy's own record, so the living economy's turn itself is untouched. The
  first look after installing only notes the quadrum.
- **Hard times put by half the share** (1 in 100), and **a town "fallen"** is one another faction holds (`TownHolders.Occupied`): nothing goes
  in then. A town whose purse is already above its most (it shrank) keeps what it has; a town gone loses its purse.
- **Where it shows**: one line on the Ledger's Industry page, only for a town heard from this quadrum, as a far town's purse is not heard of
  (IN47). `TownPurses` names the Framework's contract `ITownPurseKeeper`.
- **Row 2901, "Towns save up"**, is noted by `radio.works-purse` with the number of towns that have a purse.

### Piece 4: halls in towns (IN9, IN11, IN12, IN15)

**What it is:** the first choices that use the kit. A town builds a hall where it has the inputs and a neighbour lacks the goods; grows
it from small to medium to large while it does well; and closes it when it does badly. The hall's work adds to what its town makes, and its inputs to
what the town needs.

| File | What it holds |
| --- | --- |
| `mods/PhobosIndustry/Common/Defs/Phobos/Industry/HallKinds.xml` | About twenty `PhobosHallKindDef`s, one a family (a tannery for fibre and leather, a foundry for metals, a gunsmith for weapons, a cannery for meals and preserves); a kind may name one good. Each says its family, its least place and tech level (IN14), its cost and its work worth for each size: small, medium, large |
| `mods/PhobosIndustry/Common/Defs/Phobos/Industry/HallChoices.xml` | Three `PhobosInitiativeDef`s: **build a hall**, **grow a hall**, **close a hall**, each with its stages (build: plans, builds, opens) |
| `src/PhobosIndustry/Halls/PhobosHallKindDef.cs` | The Def, with its config errors (a family that does not exist, a good not in its family) |
| `src/PhobosIndustry/Halls/HallChoiceWorkers.cs` | The three workers: scores from facts already kept (the town's spare, its partners' short, the ground's factor, its purse) |
| `src/PhobosFramework/Rules/HallRule.cs` | Game-free, with tests: a hall's work worth by its size, its inputs from the recipes table, slowing when inputs fall short (IN15), the score to build, grow or close |
| `src/PhobosIndustry/Halls/GameComponent_PhobosHalls.cs` | The halls book: town, kind, good, level, opened, how its inputs were met these last quadrums. Saved, one line a hall |
| `src/PhobosFramework/WorldMap/IndustryHalls.cs` | The contract Signals and Society asks: each town's hall work by family, and its halls' inputs. Empty without D'thorga Industry |
| `src/PhobosRadio/Services/LivingEconomy/WorldIndustry.cs` | Its makes-and-needs step passes the halls' work to `GoodsTownRule.Makes` (`hallWork`) and their inputs to `Needs` (`hallInputs`), both slots that exist today [C] |

**The scores** [A, every weight for the replay to set]:

| Choice | Scores higher when | Never when |
| --- | --- | --- |
| Build a hall | The town has the family's inputs to spare; its partners are short of the family; its ground suits it; its purse can pay | It is below the kind's place or tech level; it already has its most halls; it lacks an input outright |
| Grow a hall | Its hall met its inputs and sold its goods three quadrums running | It is already large; the purse cannot pay |
| Close a hall | Its inputs were met under its line for three quadrums, or nobody buys its goods | Never by chance; war and a fallen town end a hall by themselves |

**What it does to the sums:** a hall's work worth is the honest 5 to 35 in 100 a recipe's work adds, by family [measured, the record's
trial]. **All a town's halls together add at most 25 in 100 of its output** (IN11, `GoodsTownFigures.HallCap` [C]). Short of inputs, a
hall works at the share it got: "working at 60 in 100: no hides since Evene's deal broke" (IN15). **The watch-only test
(`tests/test_world_industry_watch_only.py`) still holds**: halls change makes and needs, never a price, a verdict, stock or a trip, until
slice 2 says otherwise.

**The owner's answers** (18 Dec 2026): **a town may have halls by its size**, a village 1, a town 2, a city 3 (card `wi3-hall-count`),
and "I still like the idea though of there being small, medium, and large halls". **So a hall's three levels are its size**, small,
medium and large, named so on its page and in its texts [A, the agent's reading of that note]: a town grows a hall before it builds
another. **A hall closes by itself** when its inputs are met under its line, or nobody buys its goods, three quadrums running (card
`wi3-close-line`), and its reason is told.

**Built** (22 Dec 2026: Industry 0.2.0, Framework 0.860.0, Signals and Society 0.543.0). The agent took the owner's go for slice 3 (20 Dec
2026) and their starting the session for pieces 4 to 6 as piece 4's own go. Choices of the agent's [A], for the owner to revise:

- **Seventeen kinds of hall**, none for crops, timber, animal goods or salvage: those come from the land, which is slice 4. Two kinds share fibre and leather (the
  tannery and the weaving mill). **A kind names no single good yet**: nothing would read it.
- **An eighteenth kind came on 28 Dec 2026**: the **shipyard** (Industry 0.11.0), only in a town by the water, whose goods a caravan can buy
  ([her yard](strategic-submarine-yard.md#as-built-who-sells-what-yd24-to-yd26-28-dec-2026)).
- **Only the work is new worth.** What a hall is made from leaves its families and comes back in the product (`HallRule.Run`), and its
  own family is left out of its inputs. Where the recipes give no work worth the name (tannery, weaving mill, fuel works, chemical works), the Def says 15 in 100.
- **People come first, then what the town's deals have promised, then its halls**, which share the rest. Without the second, halls tripled
  the broken deals in the replay.
- **A town's fortunes go by its people's basket alone, and by its halls' work against its usual.** So a new hall is never a shortage, its
  first quadrums are a gain, and the gain wears off.
- **Figures**: goods 250, 600 and 1,200 silver a quadrum; cost 200, 500 and 1,000; plans 5 days and building 20, enlarging 20, winding down 5.
  The plan's 800 silver for a small hall was too dear: a middling town puts by about 160 a quadrum.
- **The build score**: inputs within reach x how short somebody near is x payback x ground. **What a town buys in counts as short**, so towns
  make for themselves what they used to import (import replacement: Jane Jacobs, *The Economy of Cities*, 1969; the weight is ours). A neighbour's hall of the same kind takes a quarter off each time,
  so neighbours take up different trades. A kind whose main input nobody near has scores nothing.
- **First works are spread over one least gap**, by each town's seed, or every town would build in the same season.
- **Closing does not wait for the least gap**, but at **Off** nothing starts, closing included. An occupied town closes its halls.
- **After a load**, a town whose facts are not worked out yet is asked again the next day.
- **Removal**: Signals and Society saves which towns had halls (`PhobosIndustry_HallTowns`). With no mod keeping halls, their deals in those goods end as
  nobody's fault and those towns start a new usual.
- **The three workers are in one file** with their shared facts; the news and the page's words are in `HallNews.cs`, which the plan did not name.

### Piece 5: telling (IN5, IN46)

**What it is:** every opening, growing, slowing and closing says why, and so does a town that would build and cannot.

| Where | What is told | File |
| --- | --- | --- |
| The Ledger's Industry page | A town's halls, each with its size (small, medium, large) and how its inputs are met; what it works on, and why; **why not** ("would build a mill; 340 silver short") | `src/PhobosRadio/UI/IndustryPage.cs` reads `IndustryHalls` and the ledger |
| The radio log | An opening or closing in a town the colony has heard from, once, five lines at most a quadrum, then a count | As slice 1's broken deals do |
| The gazette (IN46) | Openings, closures and shortages with their reasons, for towns the colony has heard of | `src/PhobosRadio/Services/Gazette/Gazette.cs`: new `GazetteKind`s for halls, one public call D'thorga Industry makes |

**Found out by listening** (IN47's rule): a town the colony has not heard from shows nothing, and a far town's news is as old as what
was last heard. Every text is in `Languages/English/Keyed`, stays in the game's world (`mods/AGENTS.md`: never a mod's name) and is checked
with `words list --in mods/PhobosIndustry` (`external/phobos-modkit/rules/words.md`). **The owner's answers** (18 Dec 2026): reasons show on **the Ledger's Industry page and on
the world map**, as one line for the selected town (card `wi3-reasons-shown`); the gazette prints **heard towns only, at most three hall
stories an issue**, the nearest first and the rest as a count (card `wi3-gazette`).

**Built** (22 Dec 2026, the same versions). A hall slowing is told when its inputs fall below 70 in 100 after a quadrum above it [A]. The page
shows a town's halls only when it was heard this quadrum; the map's line shows for any town the colony has heard from [A]. A buyer the colony has not heard from is "a
neighbour", never named. The log's five lines a quadrum are apart from the broken deals' five [A].

### Piece 6: you can push (IN7, IN8)

**What it is:** your gift can help a town towards a hall, and the reason it opens then names you. **IN7's other users** (radios, client
works) move onto the kit later, one at a time with no change in behaviour, as the record says: not in slice 3 [A]. **A gift fills the town's purse** (the owner, card `wi3-push`, 18 Dec 2026): part of a gift goes to its purse for works, and a
hall that opens sooner because of it names you in its reason. Choosing which hall waits for slice 6's offers.

**Built** (22 Dec 2026, the same versions): **25 in 100 of a gift's worth** goes to the purse, up to the most it holds, and only while a mod
keeps halls [A]. The town's own silver is spent first, so a reason names you only when the town could not have paid without you. What the
gift does for its radio is untouched. The Industry page says how much of the purse came from you.

## Settings

All in D'thorga Industry's settings window, under a section **Towns act** [A]. **The owner is told of each in the reply that delivers it**
(the root `AGENTS.md`).

| Setting, as the window shows it | What it does | Default | From |
| --- | --- | --- | --- |
| **Towns build halls** | Towns may build, grow and close halls of their own. Off: halls already standing stay and work; no new choice starts | On | The record's master switch [A] |
| **How busy towns are**: off, slow, ordinary, busy | The least time between one town's starts: four years, two, one; off starts nothing | Ordinary | [O] |

Slice 1's **World industry (watch only)**, in Signals and Society, still turns the whole pass off; halls then neither work nor are built.
Slice 2's plan renames it **World industry**, keeping its key `worldIndustry`.

## Saves and removal

| Saved | Where | Keys pinned by |
| --- | --- | --- |
| The ledger: each actor's work afoot, stage, since, stages reached, reason, why not, last start | `GameComponent_PhobosInitiatives` (Framework) | `tests/test_initiative_save_keys.py` (new) |
| Each town's purse, one line a town | Signals and Society's `GameComponent_PhobosIndustry`, beside the usuals | `tests/test_world_industry_save_keys.py` (new, or the slice 1 test if one exists by then) |
| The halls book, one line a hall | `GameComponent_PhobosHalls` (Industry) | `tests/test_hall_save_keys.py` (new) |

- **About 30 KB in the owner's save** [sum]: 469 purses at about 20 bytes, a few hundred halls at about 60, and the ledger's afoot work.
- **Safe to add to a running game**: purses start empty; the first quadrum only sets usuals (IN13); no hall opens before a purse can pay.
- **An older save of ours loads**: no purse line starts empty; no halls book means no halls.
- **Removing D'thorga Industry**: its halls vanish, and the ledger drops work for a choice Def that no longer exists, with one load line.
  **Without care, every town with a hall would lose up to 25 in 100 of its goods against its usual, and read it as a slump.** So the
  pass, finding a town's halls gone, takes that day's supply as its usual (IN13), as slice 1 already does when a setting is turned down.
  Nothing else of the player's is held in a hall in slice 3 (your own halls are slice 5), so **removal is safe**, and the README says so.
- **Turned off while playing**: halls standing stay; no new start. Turned back on, towns carry on from their ledger.

## What it costs to run

`src/PhobosRadio/AGENTS.md`: a design states its cost before it is built. Every figure is [sum] for the owner's world (469 towns), to be
measured.

| Work | When | How much |
| --- | --- | --- |
| Per tick, per frame | Never; the Industry page only while open | - |
| Scoring choices | Once a day, that day's towns | About 31 towns x 3 hall choices = about 93 scores a day, a few an in-game hour |
| Stages moving on | On the same day pass, only work afoot | A few dozen date checks |
| Filling purses | Once a quadrum, on the living economy's pass | 469 sums |
| Hall work into makes and needs | Inside slice 1's makes-and-needs step | One added array a town with halls |
| Telling | On an event | One line |

- **What it adds to slice 1's pass is small**: slice 1 measured 1.4 ms for the partner lists and 3.4 ms for a quadrum's settling and
  deliveries [measured, the record]; halls add a sum to a step that already runs.
- **Before and after** with `python scripts/perf.py`, on the owner's yes, game saved first, once piece 4 is in. The figures go in this
  record.

## Replay checks before it ships

`python scripts/economy-replay.py` already runs families and deals over a save's past [C]. Piece 4 teaches it the purses and the hall
choices through the same rules (`PurseRule`, `HallRule`, `InitiativeRule`), with `--set` and `--sweep` for their figures.

| Check | Holds when |
| --- | --- |
| Halls appear at a sensible pace | At ordinary, about one start a town every two years; at the end of the owner's save's past, most towns have one or two halls |
| No hall without its inputs | No hall stands where its town and partners had none of an input for its whole life |
| Nothing from nothing | Every town's hall work stays at or under 25 in 100 of its output |
| The world does not slump | The share of towns in hard times stays about where it is without halls (48 of 469 in the owner's world today [measured, the record]) |
| Halls are not for ever | Some close, and each closing has a reason in the replay's list |
| Removal | Dropping every hall at one quadrum moves no town into hard times |

**What the replay said** (22 Dec 2026, the owner's save's past of 84 quadrums and 469 towns, through the same rules) [measured]:

| Check | Without halls | With halls |
| --- | --- | --- |
| Towns in hard times, on average | 47.6 | 53.0 |
| Halls standing at the end | - | 788: 563 small, 93 medium, 132 large |
| Towns with 0, 1, 2 and 3 halls | - | 17, 188, 192 and 72 |
| Halls' work, the most of any town's output | - | 7 in 100 (the cap is 25) |
| Inputs met, and goods sold | - | 78 and 83 in 100 |
| Halls that never had their inputs | - | 0 |
| Deals in force at the end | 4,586 | 10,339 |

- **Hard times rise a little**, by about five towns in 469: more deals mean more to break. The owner may want fewer; `industry.goodsScale`
  and `industry.buildLine` are the figures to try.
- **Removal** at quadrum 60 brought no slump: the average over the whole past was 51.9, and it went back to about what it is without halls.
- **Fifteen of the seventeen kinds were built.** No armoury and no mason's yard, and one gunsmith: the replay's world is at peace and its
  ground neutral, so few lack weapons and nobody lacks stone.
- **Once towns are full, they rarely start anything** (7.6 years between one town's starts): the setting's pace rules only the first years.

## Test rows

Numbers are claimed when each piece is built (a row's number is used once: `scripts/AGENTS.md`). Rows for pieces 1 to 3 check that
**nothing changed**; the owner plays them as part of ordinary play.

| Piece | Row | Check | Expected |
| --- | --- | --- | --- |
| 1 | **Raids still come with their plans** | Play until an enemy with a cause raids, with the seen-in-play setting on | The raid names its home town and reason as before; Your colony's wars lists the plan's stages as before |
| 2 | **The kit loads, and nothing happens** | Load the colony, play a quadrum | No new letter or message; the log has no error from the kit |
| 3 | **Towns save up** | Play past the turn of a quadrum; open a heard town on the Ledger's Industry page | The town shows what it has put by for works, and its radio savings are as before |
| 4 | **A town opens a hall** | Play a year at **busy**, with the seen-in-play setting on | At least one heard town opens a hall; its Industry page lists the hall, its size and its inputs; the town makes more of that family |
| 4 | **A hall slows when its input is cut** | Find a town whose hall's input comes by a deal; break the deal (an embargo, a war) | The hall shows the share it works at and the input it lacks |
| 5 | **The gazette prints a hall's news** | Print an issue after a heard town opened or closed a hall | The story names the town, the hall and the reason |
| 5 | **A town says why it cannot** | Open a heard town that scores a hall but lacks the silver | The page says what it would build and how much it is short |
| 6 | **A gift helps a town build** | Gift a heard town that is short for a hall | The hall opens sooner, and its reason names your gift |
| All | **Removal is safe** | On a copy of a save, remove D'thorga Industry and load | It loads without errors; no town falls into hard times that quadrum |

## What waits on slice 2

[Slice 2's plan](world-industry-slice-2.md) (prices, stock and trips by goods; parties carrying real loads: IN18 to IN23, with EC8, EC9
and EC12) has six pieces. The two sessions agreed on 18 Dec 2026 that slice 2's plan commits first.

**No piece of slice 3 needs slice 2's code** [A]: the kit, the purse and the halls work on slice 1's makes and needs. But until slice 2's
pieces are built, **a hall is seen and not felt**: it changes what its town makes and what its partners settle for, and nothing a player
trades. **Slice 2's plan proposes that slice 3 wait for its pieces 1 and 6** (commit 47050e372), so that a hall's town is felt in prices
and fortunes from the start. **The owner chose that order** (card `wi3-before-slice-2`, 18 Dec 2026: "After slice 2's prices and
fortunes"), over the agent's lean of either order. **So piece 0 of slice 3 starts only once slice 2's pieces 1 and 6 are built**, and halls
are felt in trade from their first day. **Slice 2's piece 1 is built** (D'thorga Framework 0.779.0, Signals and Society 0.519.0, 18 Dec
2026): the price table, `GoodsPriceRule` and `GoodsPrices`. **Piece 6 is still to come**, so slice 3 still waits. The owner answered
slice 2's six cards with its leans; its other names below are planned, not built.

| Part of the halls' story | Needs slice 2's | What it adds there |
| --- | --- | --- |
| A hall's town sells its family cheaply ("cheap beside the hall that makes it") | Piece 1, the price table (`GoodsPriceRule`, `GoodsPrices`), and piece 2, prices in the trade window | Halls' work counts as made in the price target, with no change of ours |
| Its traders stock what the hall makes | Piece 3, stock and silver at restock (`GoodsStockRule`) | The same |
| A hall's inputs come by a party you can see; a raided caravan starves **that** hall | Pieces 4 and 5, parties carrying a manifest (`GoodsManifestRule`, `GoodsManifest`), trips following the deals (`TripDemandRule`) | IN15's "no hides since the road was cut" names the lost party |
| A town grows richer from its hall, and poorer when it slows | Piece 6, deals felt in towns' fortunes (`OutputChange`, `EconomyCause.GoodsShort`) | Hall work above the usual counts as a gain, capped there |
| A hall closes because nobody buys at a price | Piece 1 | The close score reads the price, beside "nobody buys" |
| The setting's label | Slice 2 renames **World industry (watch only)** to **World industry** (key `worldIndustry` kept) | Nothing of ours |

**One thing slice 2's piece 6 makes matter more**: once a town's fortune follows its goods against its usual, losing its halls at once
would read as a slump. Piece 4's removal guard ([saves](#saves-and-removal)), taking that day's supply as the usual, is needed from
then on. `tests/test_world_industry_watch_only.py` is retired or narrowed by slice 2's piece 6; until then, piece 4 keeps it passing.

## What another game would need

`PlanLifeRule`, `InitiativeRule`, `PurseRule` and `HallRule` are game-free. **A next game supplies** actors with an ID, a place and
money; facts to score (its own goods and neighbours); and somewhere to tell the reason. Ostranauts' stations or Project Zomboid's
survivor groups would fit [A]. The kit moves to phobos-modkit's shared rules only once a second game uses it.

## The owner's answers (18 Dec 2026)

The seven `wi3-` cards, answered on D'thorga Companion's Decisions page the night the plan was written, and removed from
`config/decisions.json`. [O] The options not taken are kept, so a choice can be looked at again.

| Card | Question | Answer | Not taken |
| --- | --- | --- | --- |
| `wi3-purse` | Where a town's money for works comes from | **A purse of its own**, from a share of output | Share the radio savings; labour only, as client works |
| `wi3-hall-count` | How many halls one town may have | **By its size**: a village 1, a town 2, a city 3, and "I still like the idea though of there being small, medium, and large halls" | Three for every town; one each |
| `wi3-close-line` | When a hall closes by itself | **Inputs short or nobody buys, three quadrums running** | Only when its inputs fail; never by itself |
| `wi3-reasons-shown` | Where a town's reasons and "why not" show | **The Ledger's Industry page and the world map** | The Ledger's page only |
| `wi3-gazette` | How much hall news the gazette prints | **Heard towns only, at most three stories an issue** | Every heard town's news; only towns near you |
| `wi3-push` | What your push does in slice 3 | **A gift fills its purse**, and the reason names you | A gift for one hall you choose; leave pushing to slice 6 |
| `wi3-before-slice-2` | Whether slice 3 may be built before slice 2 | **After slice 2's prices and fortunes** (its pieces 1 and 6) | Either order (the agent's lean) |

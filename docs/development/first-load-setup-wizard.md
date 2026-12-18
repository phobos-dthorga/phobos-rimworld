# A setup wizard on first load (9 Nov 2026, designed 28 Nov 2026)

**Status (10 Dec 2026):** round two built in D'thorga Framework 0.571.0: questions by topic, chosen by the mods it finds and by earlier
answers, after one play style and a list of what we found ([round two](#round-two-questions-from-what-it-finds-10-dec-2026)); test rows
732 to 734 and 2183 to 2185. Tie-in lines only where they matter (the owner's word, 10 Dec 2026): 44 lines,
built in 0.574.0. Every registered setting is asked or kept to the settings window with a reason, held by a check (Framework 0.575.0 and 0.576.0, Radio 0.376.0): 100 settings, 96 asked. Pictures of each step are ready to take on the owner's word (0.579.0). Round one, a page per mod, was built in 0.362.0 (28 Nov
2026), on the owner's six answers ([answers](#the-owners-answers-28-nov-2026)); [as built](#as-built-framework-03620) says what it did.

How Framework services works now: [systems/framework-services.md](systems/framework-services.md); this record keeps the wizard's history.

## Read this first

- **Two jobs, one window**: **introduce** our mods to a new player, and **set up** the choices that must be made before a colony
  (the owner, 28 Nov), above all how our mods change other authors' mods (the owner, 9 Nov).
- **The hardest constraint**: some choices need a restart (D'thorga Vehicle Systems' **Which vehicles** and **Parts for building**), and
  the Radio's **Metres per map cell** should be set before a colony. So the wizard's natural moment is **the main menu, before any
  colony is loaded** [A].
- **It only drives settings that already exist.** UI presents, services decide: every choice in the wizard writes the same setting its
  mod's settings page writes, and the settings page stays the master. Skipping the wizard leaves today's defaults.
- **Generic from the start** (the shared rule, "build for every game from the start"): the pages are **data**, each mod adding its own,
  so a new setting is a row, not a rewrite. This also answers the 9 Nov worry that a wizard written early is rewritten with every option.
- Marks: **[O]** the owner's words or choice, **[A]** the agent's proposal, for the owner to revise.

## The owner's words

- **9 Nov 2026** [O]: when the time is right, offer the player a wizard the first time they load a game with our mods, to customise how
  they wish to play. "Above all, it covers how our mods affect third-party mods."
- **19 Nov 2026** [O], for D'thorga Farming (SL8): "We'll also have a wizard at first-run that helps get the player started": the
  preset (**Field care** the default), where the rules apply (**paddocks by default**, every growing zone a separate option, off by
  default) and the switches ([farming soil](farming-soil.md)).
- **28 Nov 2026** [O]: "we also need to create a genericized wizard screen which will help new players become introduced to our mods
  and help them get setup." Then, by card: "Design record next".
- **10 Dec 2026** [O], before public release: "it should live in Framework, or the bulk of it anyway, and the functionality of it
  should be such that it is based therein from what mods of ours (as well as third-party ones that are noticed) it detects from your
  running game. It will then dynamically generate questions and their pathways for the player from such." Also: take into account
  the features about to be built, ask the other open sessions, and make extensive use of the UI kit.

## What it would hold [A]

The settings each mod's README already asks a player to decide before a colony (its "Read this first"), with the player guide's
[settings to decide before a colony](../player-guide/getting-started.md#settings-to-decide-before-a-colony). This is the list on
28 Nov 2026, not a final inventory: each mod's pages are its own data, kept with its settings.

| Mod | Introduce | Set up | Touches other authors' mods | Restart |
| --- | --- | --- | --- | --- |
| **D'thorga Framework** (Vehicle Systems) | What vehicle systems add; standby power; the D'thorga Architect tab | **Which vehicles**, **Parts for building**, **How engines and drivetrains work**, aircraft too heavy to lift off, jump-starts, **Destroyed parts need replacing**, boilers, **How much to show**, the gas effects | Yes: parts on every Vehicle Framework vehicle, repairs, drivetrain, fuel, hover | Two of them |
| **D'thorga Radio Framework** | Stations, hand-helds, coverage, calling factions | **Metres per map cell**, the display mode (Plain, Operator, Engineer), radio terminals' noise, allies' raid warnings | No | No; but before a colony |
| **D'thorga Medical** | Care needs, the gases, the equipment | **Tox gas acts fast** (off: slow-acting), **People in pain fetch their own painkillers**, fires heating the air in the open, how far doctors may go without orders; which pieces are on without their optional mods | Through gases | No |
| **D'thorga Farming** | Paddocks, soil, machines | The preset (Field care), where the rules apply, **Hands may help on new paddocks**, a driver failing a harvest | Vehicle Framework machines | No |
| **D'thorga Patches** | What it fixes, by mod present | InterRim Ballistic Missile's blast settings; the Harrier's runway | Yes: by design | No |
| **D'thorga Vehicles**, Factory Additions, Water Tap | One card each | Little or nothing | Their hosts | No |

The Framework's **Keep the game's log going after its message limit** (on; it changes the game's limit for every mod) belongs on the
Framework's page too, as the 9 Nov table had it. The player guide's table is the wizard's first draft: each of its rows becomes a choice.

## How it would work [A]

### Pages as data

- **One wizard, hosted by D'thorga Framework**, which every one of our mods already depends on. Each mod adds pages; the wizard shows the
  pages of the mods that are active, in load order, after a welcome page.
- **A page is a Def in the mod's XML** (`PhobosSetupPageDef`, name for the owner to revise): its title, a short introduction, the mod's
  own preview picture, and its choices. **A choice names a setting** by a stable id that the mod registers once in C# (how to read it,
  how to write it, whether it needs a restart). The wizard never knows a mod's settings class.
- **Presets first, details on request** (the owner's standing preference for buttons and round values over sliders): a page offers two
  or three named choices ("as the game plays", the recommended one, a harsher one), with "show me each setting" opening the rows.
- **Pages that touch other authors' mods say so**, naming those mods, as the settings window already does: a window of settings, not
  text met in play, so the "in-world text only" rule does not apply to it [A, for the owner to confirm].
- **Restart choices are gathered at the end**: "These take effect after a restart", with the game's own restart prompt.

### When it opens

- **On the main menu**, the first time the game starts with one of our mods active, once per install. It opens again by itself
  **only for what is new**: a mod of ours newly active, or a page whose choices changed since it was last seen (a version on the page).
  A **"Setup and introduction" button** in the Framework's settings opens it at any time.
- **Loading a colony made before the wizard existed** changes nothing: the colony keeps its settings, and the wizard opens as above.

### The introduction, in play [A]

The game has its own teacher: the **Learning Helper** (its `ConceptDef` lessons, shown when the player first meets a thing). Our
mods could add lessons of their own, so the introduction continues in play where the wizard's cards stop, instead of a longer wizard.
An option, below.

## The four questions

- **What it lets the player do**: make the choices that matter before a colony, in one place, in plain words; meet each mod once.
- **What it stops**: starting a colony with a restart-only setting at a default the player would not have chosen; reading six READMEs
  to find which choices change other authors' mods.
- **How it changes play**: nothing in play itself; the first start is longer by a minute, and can be skipped.
- **What outside notices**: nothing in the game [A, stated as a choice]: it writes settings only. The Learning Helper option would add
  lessons to the game's own Learning Helper.

**Risk**: none to the player's things; it writes only settings they choose, and skipping keeps the defaults.

## Cost [A]

Nothing at all in play: the window exists only while open on the main menu. Reading the pages' Defs costs what any Def costs at start-up.

## What a next game would need

The page format (a page: title, introduction, picture, choices naming settings by id, presets, restart flag) is game-free data. A next
game needs: its own window (a Project Zomboid panel in Lua, an Ostranauts screen), its own way to read and write a setting by id,
and its own "first start" moment. The pages' text and presets carry over in form. **D'thorga Companion could show the same pages out of
game** (it already has Settings → Setup for its own setup), writing a game's settings file while the game is closed, which removes the
restart problem entirely; that is an option below, not a lean, because a player from the Workshop may not have the Companion.

## Questions for the owner

To be put as cards; each with the agent's lean.

1. **When it opens**: on the main menu, once per install, and again only for what is new (the agent's lean); at the first load of each
   colony; or both.
2. **Where it lives**: in the game, hosted by the Framework (the agent's lean); in D'thorga Companion, out of game; or both, from the
   same pages.
3. **How a page asks**: presets first, each setting on request (the agent's lean); every setting asked in turn; presets only.
4. **The introduction**: a short card per mod with its picture and a link to the player guide (the agent's lean); add our own Learning
   Helper lessons in play as well; or the wizard setting up only, no introduction.
5. **When to build**: the frame and the pages now, since pages as data keep up with new settings (the agent's lean); at the first
   public beta gate, as the 9 Nov view had it; or the frame now with Farming's page alone (SL8) first.
6. **Naming other mods**: allowed in the wizard as in the settings window (the agent's lean), or only "other vehicle mods" in
   general.

## The owner's answers (28 Nov 2026)

Each card as put, the chosen option first and marked; every choice was the agent's lean.

| # | Card | Chosen | Not chosen |
| --- | --- | --- | --- |
| 1 | When it opens | **The main menu, once per install**, and again only for what is new; a button in the Framework's settings reopens it | At each colony's first load. Both |
| 2 | Where it lives | **In the game**, hosted by D'thorga Framework | In D'thorga Companion, out of game. Both, from the same pages |
| 3 | How a page asks | **Presets first, each setting on request** | Every setting in turn. Presets only |
| 4 | The introduction | **A card per mod**: its preview picture, a few lines, a link to its player guide chapter | Cards plus our own Learning Helper lessons in play. No introduction |
| 5 | When to build | **The frame and the pages now** | The frame with Farming's page alone first. At the public beta gate |
| 6 | Naming other mods | **Yes, as the settings window does** | General words only ("other vehicle mods") |

## As built (Framework 0.362.0)

- **Where it is**: `src/PhobosFramework/Setup/` (the page Def, the settings registry, the service and the window) and the game-free
  `Rules/SetupRule.cs` with its tests. Each mod registers its settings in its Mod constructor and adds a `SetupPages.xml`.
- **Pages without presets** [A]: D'thorga Framework's and Medical's choices do not fall into easier and harsher sets, so their pages
  show their settings as rows; Vehicle Systems (Lighter, Full, Harsher), Radio and Farming (Gentler or Easier, Standard, Harsher) have
  presets. **A setting no preset sets is always shown** (Which vehicles, the display modes, metres per cell), so a restart-only choice
  is never hidden behind "Show each setting".
- **Skip puts back** [A]: anything changed on the pages goes back to what it was when the wizard opened, so "skip keeps today's
  settings" holds even after a preset was pressed.
- **Round values for metres per cell** [A]: 0.5, 1, 2, 3, 5, 10, 20 and 30 m, as the owner prefers buttons and round values; the
  settings window's slider still takes any half metre.
- **Farming's soil preset** (SL8's Field care, paddocks by default) joins Farming's page when soil is built; the page has the
  settings that exist now.
- **Keyboard**: Enter goes on, Escape goes back.
- **A next game**: the page format and the rule are game-free; the window and the settings registry are RimWorld's.

## Round two: questions from what it finds (10 Dec 2026)

**Why a rework, not a fresh start.** The first wizard detected nothing (a page showed because its mod loaded; "other mods" was free
text shown whether that mod was loaded or not), covered few settings (29 registered; the Radio showed 9 of about 55), drew with its own
step list, scroll views and restart prompt instead of the UI kit, and had three preset vocabularies. Kept: the setting registry, the
session (Skip puts everything back), the seen versions, and the window's place on the main menu.

### The owner's answers (10 Dec 2026, by card)

Every choice was the agent's lean.

| # | Card | Chosen | Also offered |
| --- | --- | --- | --- |
| 1 | Grouping | **By topic**: a step per subject, with questions from any of our mods | By mod, as in round one. By mod inside topics |
| 2 | Play style | **One style up front** (Gentle, Standard or Harsh) picks a first answer to every later question | Presets per topic. No styles |
| 3 | What we found | **Every tie-in, one plain line**, grouped under our mod, folded by default | Only tie-ins with a choice or a stand-down. No list, questions only |
| 4 | A mod added later | **Reopen with only what it brings**: its card, lines and questions | A note on the main menu with a button. Nothing automatic |

**Answer 3 asked again, after the count** (10 Dec 2026, by card): with about 110 lines to write, many alike ("aircraft loadouts"),
the owner first kept every tie-in, then changed it the same day to **only the ones that matter** (the agent's lean): "otherwise
we'll be doing a huge dump of info on the player". Also offered: every tie-in, as chosen; none, dropping the list.

**A tie-in has a line when it does one of three things** [A, the agent's reading of "the ones that matter"]: **we fix a fault in
their mod**; **we change how their mod plays** (what it costs, what it does, what it risks); or **ours steps back for theirs**.
What only adds to theirs in a way a player would expect (loadouts for its vehicles, a bill for its goods, tanker contents) has
no line; the READMEs and the player guide keep it.

The six other sessions open on 10 Dec 2026 were asked what they were about to build; none touches the wizard's files, and their
settings are among the questions still to add (below).

### How it works

- **Steps**: Welcome; **What we found** (a card per mod of ours, then a line per other author's mod loaded, under the mod of ours it
  belongs to); **How do you like to play?** (the first time, and when opened from the settings); a step per topic with questions to
  ask; a review of the changes; Finish (with the restart prompt where a setting needs one).
- **Data** (written up for other modders in [framework modding](../framework-modding.md#setup-wizard-questions-framework-05710)):
  `PhobosSetupPageDef` is now a mod's card only; `PhobosTieInDef` a line about another mod; `PhobosSetupTopicDef` a step;
  `PhobosSetupQuestionDef` a question, shown only while its mods are loaded (`whenMods`, `whenAnyMod`, `unlessMods`) and after the
  answers it waits on (`whenAnswers`): **the pathway**. An answer sets registered settings, or nothing when it only leads on.
- **The rules are game-free** (`Rules/SetupRule.cs`, unit-tested): which questions are shown in order, which answer a style picks
  (the tagged one, else the recommended, else the first), and the pathway's errors (waiting on a question not asked before it, or on
  an answer it does not have), logged at start-up.
- **Six topics** [A]: Before you start; Vehicles and travel; Radio and the wider world; Trade and towns; Health; Fields, weather and
  power. A topic with nothing to ask is passed over. Trade and towns has no question yet.
- **Built on the UI kit**: KitSteps (the step list), KitChoice (answer cards and strips) and KitRestart (one restart prompt, shared
  with the settings window) are new kit pieces with gallery entries; the window uses KitScroll, KitRows and KitButtons throughout.

### Agent defaults [A], for the owner to revise

- **Versions are per question**: raising one asks that question again on its own, keeping the earlier answer as its first pick.
- **The style fills only what nobody has chosen**: a question whose settings are all at their defaults takes the style's answer; a
  setting the player already moved (in the settings window or the first wizard) stands, unless they press a style on its step. Without
  this, everyone who finished the first wizard would have had their choices quietly reset to Standard on updating.
- **A question that drops off the pathway gives back what it set**, and is not marked seen, so it is asked again when it returns.
- **Answers that only lead on are remembered** (with the settings, not the save), so a follow-up stays on the pathway next time.
- **The display modes are one question**, How much detail do you want to read?, setting the Vehicle Systems, Radio and Medical modes
  together (all Plain by default); each can still be set alone in its mod's settings.
- **Farming's soil is the first pathway**: Which fields have a soil to care for? is asked only after Can a field's soil be cared
  for? is answered Field care.
- **D'thorga Chemistry's machine wear is off for the Gentle style** (its question's gentle value); Standard and Harsh keep it on.
- **The old presets became answers**: Vehicle Systems' Lighter, Full and Harsher, the Radio's Gentler, Standard and Harsher and
  Farming's Easier, Standard and Harsher are each one question's three answers, tagged gentle, standard and harsh, so nothing a preset
  set is lost. Farming's soil settings, which every preset set alike, became questions of their own.
- **The coverage check fails the gate**, not only report: the owner's answer, below.

### The owner's answers on coverage (10 Dec 2026, by card)

1. **Settings kept to the settings window: keep all four out** (the agent's lean). Other options offered: ask the mail one too, in a
   performance question; ask all four.
2. **The coverage check: fails the gate** (the agent's lean). Other option offered: only report.
3. **Settings that need a restart: ask them** (the owner's pick; the agent leaned to leaving them out with no check). Built in
   Framework 0.576.0: transport helicopters' hook and searchlight (only with Transport Helicopters), the Lightning on batteries
   (only with D'thorga Vehicles and Vanilla Vehicles Expanded - Tier 3) and keeping Vehicle Framework's own Health tab, each keeping
   its default for every style. Writing patched Defs, a dev aid, stays out. Other options offered: leave them out with no check;
   ask them and build a gate check that every restart setting is in the wizard.
4. **Bundled questions: as built** (the agent's lean). Other options offered: split questions of five or more settings; one
   question per setting.

### Still to come

1. **Tie-in lines, only the ones that matter: built** (Framework 0.574.0 and five mods, 10 Dec 2026). 44 lines, each read against
   its code: Patches 23 (its fault fixes, the aircraft built from parts, the radiation from other mods' weapons), Vehicle Systems 7,
   Medical 4, Vehicles 4, Factory Additions 3, Radio 2 and Farming 1. **One line per other mod** [A]:
   where several of our tie-in folders touch one mod (the Harrier's cost, rearming and bombs), their line joins them. Lines live in
   one `SetupTieIns.xml` per mod of ours, not in each tie-in folder [A]: the wizard checks the mods are loaded itself. Three lines
   were taken back as additions (Chemistry's and Water Tap's plumbing, Medical's oxygen equipment). Legion's line shows only with
   D'thorga Medical, whose model its radiation needs. `tests/test_setup_tie_ins.py` checks that every line's mods are in the register
   and that **every fault we fix has a line**; which other tie-ins change how a mod plays stays a judgement, made in the change that
   adds the tie-in.
2. **A coverage check: built** (Framework 0.575.0, 10 Dec 2026). `tests/test_setup_coverage.py` reads every `Tick` or `Choice`
   registration in the C# and every setting the questions name: each registered setting is asked, or listed in
   `config/setup-coverage.json` with the reason it stays in the settings window; each named setting is registered; no setting is set
   by two questions. It fails the gate [A]. **Not built**: the check that every setting needing a restart is registered. The settings
   windows mark their restart rows (`restart: true`), but a row names its setting only by a translated label, so tying one to a
   setting ID needs more than a pattern [A]. Every restart row is asked since Framework 0.576.0 (the owner's card, below),
   except writing patched Defs (a dev aid) and each vehicle kind's own tick (Which vehicles covers them).
3. **Questions for what was not asked: built** (Framework 0.575.0, Radio 0.376.0). 96 settings were registered then, 92 asked; with the four restart settings of 0.576.0, 100 and 96. Eight were
   registered for it: real aircraft speeds, enemy air defences firing at your aircraft, the crewless pair (ignore air defences, most
   risk), the crewless radio link and how long it circles, and the supply truck's reach and what it does out of reach. "Overheard
   mail" is the Radio's **Enemies may read plain mail**, asked under Others listening in. **The groups are the agent's [A]**, each
   Standard answer the settings' defaults, so a Standard player keeps every setting as it was:
   - *Radio and the wider world*: how busy the world is (flights, traders on the road, towns' radios changing, missiles between
     factions: Still, Quiet, Standard, Lively), how towns' radios differ, every town's radios known, colonists use their radios by
     themselves (seven settings), warnings (four; Harsh drops the word-of-mouth warnings), air defence against inbound raids, others
     listening in (six, graded moderate; Harsh turns them all on), batteries and links in the weather (three), the console needing
     reach (Harsh on), telescope research (Harsh a trickle), the telescope radar's two settings, answering a signal from the stars,
     strangers writing, and Ideology's and Anomaly's broadcasts, each only with its expansion.
   - *Trade and towns* (its first questions): trading by radio (four settings), saving ambushed couriers (high risk, on, the owner's
     word of 9 Dec 2026), banking (three), a living economy, and research together, with going quiet as its follow-up.
   - *Vehicles and travel*: real speeds, air defences (high risk, Harsh on), then the crewless risk only for a player who turns them
     on; the crewless link, then its circling time; the supply truck's reach, then what it does when out of reach. The link and the
     truck questions show only with the Radio.
   - *Before you start*: marking what changed.
   **Kept to the settings window [A]**: strong signals spoiling television, the most a counsellor sends, how busy the mail is (a
   performance knob), and following towns that change hands (only with a conquest mod). RimPacts following ours waits for that tie-in.
4. **Pictures of each step: ready to take** (Framework 0.579.0). The `setup` set in `config/pictures.json`; `python scripts/pictures.py take --set setup --apply`
   starts RimWorld on a copy of the owner's mod list and settings, so it waits for the owner's word, never while they play. `SetupPictures` opens the
   whole wizard, saves each step as `NN-KEY.png` into `docs/development/images/setup-wizard`, then closes it with `SetupSession.Discard`: no
   setting changes and nothing counts as seen. A step taller than the window shows its top part only [A].

### What a next game would need, round two

The question format, the pathway and style rules (`SetupRule`) and the tie-in lines are game-free data and code. A next game needs its
own window, its own way to read and write a setting by ID, its own list of loaded mods by ID, and its own first-start moment, as in
round one. The rules could move to phobos-modkit's C# side if a second C# game takes them up.

## History

- **9 Nov 2026**: recorded for later ("Status: recorded for later"), with an example table of choices that change other authors'
  content and the agent's view that it should wait until the settings had settled, at the public beta gate at the latest. Its open
  points (per install or per colony, one wizard or one per mod, skipping, restart choices, the four questions, player text) are
  answered above as proposals.
- **19 Nov 2026**: Farming's SL8 made it the wizard's first use.
- **28 Nov 2026**: the owner asked for it as a generic wizard and for this design.
- **10 Dec 2026**: round two, on the owner's request for questions and pathways built from the mods found, and four cards; built in
  Framework 0.571.0.
- **18 Dec 2026**: the owner found the wizard falling behind the settings. The rule went into `src/AGENTS.md`, and the coverage check now
  reads every saved key of every settings class: 340 were never registered, 10 of them state (`notASetting`), 330 the backlog
  (`notYetRegistered` in `config/setup-coverage.json`), which may only shrink [A].
  The Framework went first (0.789.0): 21 of its 62 asked, 41 kept to the settings window with reasons; the backlog is 268.
- **19 Dec 2026**: the Radio next (Signals and Society 0.522.0): of its 44, the two that shape how the world's towns go are asked
  (World Industry and how far its deals reach), 42 kept to the settings window with reasons, the agent's choices for the owner to
  revise; the backlog is 224.
- **19 Dec 2026**: D'thorga Medical next (0.53.0): of the 76 settings of burns and smoke, dosing, triage and radiation, the twelve that
  shape how a colony goes are asked under Health, 64 kept to the settings window with reasons, the agent's choices for the owner to
  revise; the backlog is 148.
- **19 Dec 2026**: Vehicle Systems next (Framework 0.794.0): of its 111, the 59 that shape how a colony goes (wear, aircraft engines,
  dangers, crews, workshop, enemies, airdrops, sling loads, depots) are asked in nine grouped questions under Vehicles and travel, each
  Lighter, As built or Harsher; 52 kept to the settings window with reasons, the agent's choices for the owner to revise; the backlog is 37.
- **19 Dec 2026**: the rest last (Farming 0.21.0, Factory Additions 0.22.0, Patches 0.65.0): of the 37, five are asked, each only while
  the mod it concerns is loaded (the Agricultural Frame's hay with Dead Man's Switch - Legion, factory water with Dubs Bad Hygiene, mech
  recharger power with Biotech); 32 kept to the settings window with reasons (fixes to other authors' mods, missile strikes and their
  speed budgets, aircraft handling, the save bridge's list), the agent's choices for the owner to revise. The backlog is empty.

# The D'thorga welcome kit: news, setup and first steps kept current by script (14 Dec 2026)

**Status (14 Dec 2026):** the generator (phobos-modkit 1.244.0), the News window's For modders tab and the setup cards' What it does
lists (Framework 0.681.0), the upload history back-filled from the receipts, and the new-colony settings page (Framework 0.682.0) are
built, and so is the first-steps letter (Framework 0.683.0, with first steps for nine of our ten mods). The modders' guide
(`docs/modding/welcome-kit.md`) and example mod (`examples/DthorgaWelcomeExample`) are written; the kit's names are promised on the
stability page from Framework 0.685.0 (the owner's card of 14 Dec 2026, "Promise them now").

**Also in this file, each a record of its own until 30 Dec 2026:**

- [A setup wizard on first load (9 Nov 2026, designed 28 Nov 2026)](#a-setup-wizard-on-first-load-9-nov-2026-designed-28-nov-2026)
- [The news window: big news for our players, open to every modder (11 Dec 2026)](#the-news-window-big-news-for-our-players-open-to-every-modder-11-dec-2026)

## Read this first

- **What it is**: how a mod meets its players, kept current with every Workshop change by script, never by hand or by AI tokens (the
  owner's ask of 14 Dec 2026: "I prefer deterministic scripts over having to use AI tokens every time"). Four parts: the **News** window
  on the main menu, the **setup wizard** and its mod cards, the **settings page among a new colony's steps**, and the **first-steps
  letter** in a new colony.
- **A kit, for other modders too** (the owner, the same day: "Can any of this be made a kit in a similar vain to how we have made the UI
  Kit ...? I wish for other modders to make and extend with regards to our work from this as well"), drawn with the UI kit.
- **Where the words come from**: the News from each mod's `CHANGELOG.md` and the catalogue's upload history; the cards' What it does
  lists from each `workshop/<Mod>/page.bbcode`; the new-colony page from the setup wizard's own questions. Nothing is written twice.
- **Never committed in our mods**: `Defs/PhobosWorkshopNews.xml` and `Defs/PhobosSetupFeatures.xml` are written by `deploy.py` into
  installed copies and by `workshop.py prepare` into uploads (git ignores them). The rules for writing changelogs and Workshop pages
  that feed them are in `mods/AGENTS.md`.
- **Companion's own kit pin decides what an upload from Companion carries.** Its uploads of 14 Dec 2026 ran its pin of v1.240.0 and so
  carried no News; the Companion session moved it to 1.245.0 (Companion 0.176.1).

## The owner's answers (14 Dec 2026, by card)

| Question | Answer |
| --- | --- |
| Each upload's news | **Opens by itself** on the main menu (major); Show a mod's big news when it updates keeps it closed |
| A new colony | **A first-steps letter**, and **"a wizard of some kind too that, given a new game and its start, should guide the player through setting up their individual settings to their liking"** |
| Steam's For modders sections | **A separate tab** |
| The past | **Every past upload, archive only**: rebuilt from the receipts, none opens by itself |
| Its shape | **A kit for other modders**, using the UI kit |

## The four questions

- **What it lets the player do**: read every update of every mod in the game, as its Workshop change note said, without leaving the main
  menu; see what each mod does on its setup card; set the D'thorga settings while starting a colony, the one moment most players think
  about them; and, once slice 5 is built, read the first things worth doing in a new colony.
- **What it stops them doing**: nothing. The new-colony page greys the answers that need a restart, since the game cannot restart part
  way through starting a colony; they stay in view with their reason and are set from the main menu.
- **How it changes the way they do things**: the news and the cards can no longer fall behind the mods, so players can trust them; the
  settings come to them at the start of a colony rather than waiting in the mod settings window.
- **What outside the thing notices**: the News window and the setup wizard (on the main menu), the game's own new-colony steps (one page
  among them), and, with slice 5, a letter in the colony's letter stack. Nothing in play: these are all outside a colony's own story, by
  design.

## Risk

**None** (agent's grade, for the owner to confirm): nothing the player owns or anyone in a colony is touched. The page changes a setting
only when the player picks an answer, and Next passes it by. So both new settings start on.

## How it is built

| Part | Where | Built |
| --- | --- | --- |
| The generator: News pages from a changelog and the upload history, card features from a Workshop page | phobos-modkit `phobos_modkit.welcome` (game-free), `games/rimworld/welcome.py` (RimWorld's renderer), `steam/publish/welcome_files.py` | kit 1.244.0 |
| The upload history | the catalogue's `uploads`, appended by the uploader, filled from the receipts by `workshop.py uploads --backfill` | kit 1.244.0 |
| Installed copies carry the files | `scripts/deploy.py`, `write_welcome_files` | Framework 0.681.0 |
| The For modders tab | `PhobosNewsDef.modderSections`, `Window_PhobosNews` (`KitViews`) | Framework 0.681.0 |
| What it does on each card | `PhobosSetupFeaturesDef`, `SetupView` (`KitRows`) | Framework 0.681.0 |
| The new-colony page | `Page_PhobosColonySetup`, `ColonySetup`, a postfix on `Scenario.GetFirstConfigPage`; `SetupView` shared with the wizard's window; `SetupSession(noRestart: true)` | Framework 0.682.0 |
| The first-steps letter | `PhobosFirstStepsDef`, `GameComponent_PhobosFirstSteps`; each mod's `FirstSteps.xml` | Framework 0.683.0 |
| The modders' guide and example | `docs/modding/welcome-kit.md`, `examples/DthorgaWelcomeExample`, a bundled `dthorga-welcome.py` | not yet |

### News pages

One page per Workshop upload (the first upload holds its own version alone, as Steam's change note did), and one for the versions since
the last upload, which is the one that opens by itself. Each page merges its versions' sections in the shared order, drops repeated lines
and "No setting is new or changed.", and keeps "For modders" apart for its tab. **The headline is the bold opening of the newest
version's first Added item**, else its first Changed, else its first Fixed, never one for modders. The defName is
`PhobosWorkshopNews_<Mod>_<version>`, so a page read before its upload stays read after it. A mod with no upload history (another
modder's) gets one page per version, the newest opening by itself.

### The new-colony page

- **Where**: right after the game's storyteller page, before the world (the owner's card of 14 Dec 2026, "After the storyteller, before the world"). Found by walking the chain
  the game builds; where another mod has rebuilt the steps without the game's storyteller page, nothing is added. No other active mod
  patches `Scenario.GetFirstConfigPage` (`query-patches.py who`, 14 Dec 2026).
- **What**: the same steps and questions as the setup wizard, every question at once, as when the wizard is opened from the settings,
  without the welcome and the mod cards; a first step says what the page is and that **the settings are the same for every colony**.
  The steps and the questions are drawn by `SetupView`, which the wizard's window draws too, so there is **no second set of questions to
  keep current**.
- **Buttons**: the game's own Back and Next (agent's choice: it reads as one of the game's steps), which go through the page's steps
  first; **Keep my settings** in the middle puts back anything changed and goes on.
- **Restart**: an answer that needs a restart is greyed, with its reason in its tooltip (the UI kit's `KitChoice.Card` gained `refused`
  for it), and the play style and a first showing skip it too (the owner's card of 14 Dec 2026, "Greyed, with the reason").
- **Left behind**: choosing a scenario again builds the steps again, and the page from before puts its settings back unwritten. A player
  who changes answers here and then leaves the colony's steps for the main menu keeps those changes for the rest of that game session,
  unwritten, as the game's own settings windows would (an approximation, recorded rather than worked around).
- **Setting**: **Offer the D'thorga setup when starting a colony** (D'thorga Framework, General page, Setup section; on). The wizard asks
  it in its Basics topic.

### The first-steps letter

- **What**: one letter, **First steps**, two in-game hours after a new colony starts (agent default: after the game's own first letters),
  with a line per step from every loaded mod's `PhobosFirstStepsDef`, by its `order`, then load order. An old colony loaded with this
  version gets none: only `StartedNewGame` sets it waiting, and that is saved (`PhobosFirstSteps_Pending`).
- **Words**: in the colony's own words; a letter in play never names a mod or a setting. A step names the things and research it speaks
  of as `{KEY}` placeholders, filled from those Defs' labels, so a rename never leaves it stale; the load check refuses a name its text
  never uses. A step naming a Def from a mod not loaded (written with `MayRequire`) is left out rather than shown with a hole.
- **Our steps** (agent-authored, for the owner's review): Framework (smoke in roofed rooms), Medical (the gas alarm), Signals and
  Society (what decides who hears whom), Weather (barometer, screen), Chemistry (the lime kiln), Farming (the paddock), Water Tap (the
  bottle tap), Factory Additions (the belts switch), Vehicles (setting up, air brakes). Patches has none: it only fixes other mods.
- **Upkeep** (kit 1.247.0): `python scripts/workshop.py welcome <Mod>` and `show <Mod>`, and so the Companion's Publish card, say
  when a mod's first steps last changed in git and how many Added items, not for modders, came in versions dated after, for a look
  before a release. A report, never a gate failure: a new feature need not be a first step.
- **Setting**: **Send a first-steps letter in a new colony** (D'thorga Framework, General page, Setup section; on). The wizard asks it in
  its Basics topic.

### For other modders

- **The guide**, [The D'thorga welcome kit](../../modding/welcome-kit.md), opens with its gotchas and follows the example mod word for word.
- **The example**, `examples/DthorgaWelcomeExample`: a changelog with a For modders section, its news made from it, a card with
  hand-written features, one question on a setting its code registers, two first steps on vanilla Defs, and a greeting the setting
  turns on and off. The gate builds its code and checks its Defs; `tests/test_welcome_example.py` holds the guide to its files and
  its news to its changelog.
- **The generator for modders**, `dthorga-welcome.py`, is published at the reference site's root like the schema checker, bundled
  from the pinned kit at every site build (`config/reference-site.json`'s `downloads`). **Changed from the plan** (agent's choice):
  the plan committed a bundled copy held by `bundle --check`, but the bundle names the kit's version, so every pin move would have
  needed it bundled again by hand. The example's test bundles it afresh and runs it alone, as a modder would.

## What a next game would need

The generator's core is game-free: a next game needs its own renderer beside `games/rimworld/welcome.py` (Project Zomboid's PhobosLib
would take a Lua table), and its catalogue's `"welcome": true`. The in-game parts are each game's own.

## Choices settled

All four, by the owner's cards of 14 Dec 2026, each the agent's lean: the name **the D'thorga welcome kit**; the new-colony page
**after the storyteller, before the world**; answers needing a restart **greyed, with the reason**; and the kit's names **promised
now**, on the stability page from Framework 0.685.0.

## A setup wizard on first load (9 Nov 2026, designed 28 Nov 2026)

**Status (10 Dec 2026):** round two built in D'thorga Framework 0.571.0: questions by topic, chosen by the mods it finds and by earlier
answers, after one play style and a list of what we found ([round two](#round-two-questions-from-what-it-finds-10-dec-2026)); test rows
732 to 734 and 2183 to 2185. Tie-in lines only where they matter (the owner's word, 10 Dec 2026): 44 lines,
built in 0.574.0. Every registered setting is asked or kept to the settings window with a reason, held by a check (Framework 0.575.0 and 0.576.0, Radio 0.376.0): 100 settings, 96 asked. Pictures of each step are ready to take on the owner's word (0.579.0). Round one, a page per mod, was built in 0.362.0 (28 Nov
2026), on the owner's six answers ([answers](#the-owners-answers-28-nov-2026)); [as built](#as-built-framework-03620) says what it did.

How Framework services works now: [systems/framework-services.md](../systems/framework-services.md); this record keeps the wizard's history.

### Read this first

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

### The owner's words

- **9 Nov 2026** [O]: when the time is right, offer the player a wizard the first time they load a game with our mods, to customise how
  they wish to play. "Above all, it covers how our mods affect third-party mods."
- **19 Nov 2026** [O], for D'thorga Farming (SL8): "We'll also have a wizard at first-run that helps get the player started": the
  preset (**Field care** the default), where the rules apply (**paddocks by default**, every growing zone a separate option, off by
  default) and the switches ([farming soil](../farming/farming-soil.md)).
- **28 Nov 2026** [O]: "we also need to create a genericized wizard screen which will help new players become introduced to our mods
  and help them get setup." Then, by card: "Design record next".
- **10 Dec 2026** [O], before public release: "it should live in Framework, or the bulk of it anyway, and the functionality of it
  should be such that it is based therein from what mods of ours (as well as third-party ones that are noticed) it detects from your
  running game. It will then dynamically generate questions and their pathways for the player from such." Also: take into account
  the features about to be built, ask the other open sessions, and make extensive use of the UI kit.

### What it would hold [A]

The settings each mod's README already asks a player to decide before a colony (its "Read this first"), with the player guide's
[settings to decide before a colony](../../player-guide/getting-started.md#settings-to-decide-before-a-colony). This is the list on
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

### How it would work [A]

#### Pages as data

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

#### When it opens

- **On the main menu**, the first time the game starts with one of our mods active, once per install. It opens again by itself
  **only for what is new**: a mod of ours newly active, or a page whose choices changed since it was last seen (a version on the page).
  A **"Setup and introduction" button** in the Framework's settings opens it at any time.
- **Loading a colony made before the wizard existed** changes nothing: the colony keeps its settings, and the wizard opens as above.

#### The introduction, in play [A]

The game has its own teacher: the **Learning Helper** (its `ConceptDef` lessons, shown when the player first meets a thing). Our
mods could add lessons of their own, so the introduction continues in play where the wizard's cards stop, instead of a longer wizard.
An option, below.

### The four questions

- **What it lets the player do**: make the choices that matter before a colony, in one place, in plain words; meet each mod once.
- **What it stops**: starting a colony with a restart-only setting at a default the player would not have chosen; reading six READMEs
  to find which choices change other authors' mods.
- **How it changes play**: nothing in play itself; the first start is longer by a minute, and can be skipped.
- **What outside notices**: nothing in the game [A, stated as a choice]: it writes settings only. The Learning Helper option would add
  lessons to the game's own Learning Helper.

**Risk**: none to the player's things; it writes only settings they choose, and skipping keeps the defaults.

### Cost [A]

Nothing at all in play: the window exists only while open on the main menu. Reading the pages' Defs costs what any Def costs at start-up.

### What a next game would need

The page format (a page: title, introduction, picture, choices naming settings by id, presets, restart flag) is game-free data. A next
game needs: its own window (a Project Zomboid panel in Lua, an Ostranauts screen), its own way to read and write a setting by id,
and its own "first start" moment. The pages' text and presets carry over in form. **D'thorga Companion could show the same pages out of
game** (it already has Settings → Setup for its own setup), writing a game's settings file while the game is closed, which removes the
restart problem entirely; that is an option below, not a lean, because a player from the Workshop may not have the Companion.

### Questions for the owner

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

### The owner's answers (28 Nov 2026)

Each card as put, the chosen option first and marked; every choice was the agent's lean.

| # | Card | Chosen | Not chosen |
| --- | --- | --- | --- |
| 1 | When it opens | **The main menu, once per install**, and again only for what is new; a button in the Framework's settings reopens it | At each colony's first load. Both |
| 2 | Where it lives | **In the game**, hosted by D'thorga Framework | In D'thorga Companion, out of game. Both, from the same pages |
| 3 | How a page asks | **Presets first, each setting on request** | Every setting in turn. Presets only |
| 4 | The introduction | **A card per mod**: its preview picture, a few lines, a link to its player guide chapter | Cards plus our own Learning Helper lessons in play. No introduction |
| 5 | When to build | **The frame and the pages now** | The frame with Farming's page alone first. At the public beta gate |
| 6 | Naming other mods | **Yes, as the settings window does** | General words only ("other vehicle mods") |

### As built (Framework 0.362.0)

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

### Round two: questions from what it finds (10 Dec 2026)

**Why a rework, not a fresh start.** The first wizard detected nothing (a page showed because its mod loaded; "other mods" was free
text shown whether that mod was loaded or not), covered few settings (29 registered; the Radio showed 9 of about 55), drew with its own
step list, scroll views and restart prompt instead of the UI kit, and had three preset vocabularies. Kept: the setting registry, the
session (Skip puts everything back), the seen versions, and the window's place on the main menu.

#### The owner's answers (10 Dec 2026, by card)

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

#### How it works

- **Steps**: Welcome; **What we found** (a card per mod of ours, then a line per other author's mod loaded, under the mod of ours it
  belongs to); **How do you like to play?** (the first time, and when opened from the settings); a step per topic with questions to
  ask; a review of the changes; Finish (with the restart prompt where a setting needs one).
- **Data** (written up for other modders in [framework modding](../../framework-modding.md#setup-wizard-questions-framework-05710)):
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

#### Agent defaults [A], for the owner to revise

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

#### The owner's answers on coverage (10 Dec 2026, by card)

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

#### Still to come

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

#### What a next game would need, round two

The question format, the pathway and style rules (`SetupRule`) and the tie-in lines are game-free data and code. A next game needs its
own window, its own way to read and write a setting by ID, its own list of loaded mods by ID, and its own first-start moment, as in
round one. The rules could move to phobos-modkit's C# side if a second C# game takes them up.

### History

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

## The news window: big news for our players, open to every modder (11 Dec 2026)

**Status (11 Dec 2026):** built in D'thorga Framework 0.610.0 and 0.611.0 (NW1 to NW10 below): the Def type, the window, the archive, the
setting, the main menu's News button, the example mod and the modders' guide. Framework's own first news is major, and the names are
promised to modders, on the owner's cards of 11 Dec 2026, and the screens run takes its picture (N5, 0.611.1). **From 0.681.0 (14 Dec
2026) our mods' update news is generated, never hand-written**: the welcome kit (phobos-modkit 1.244.0) makes one page per Workshop upload
from each changelog, the past uploads archived and what came since opening by itself, with a For modders tab (`modderSections`);
`deploy.py` writes it into installed copies and `workshop.py prepare` into uploads. Its design record is [welcome-kit.md](welcome-kit.md).
**Until 0.691.1 (15 Dec 2026) it never opened by itself**: it was opened before the game made the main menu
([the mistake](../../modding/mistakes.md#a-window-that-never-opens-at-start-up)). **From 0.692.0 the main menu queue opens it**, after
the setup wizard, as one `PhobosMainMenuWindowDef` among any mod's ([for modders](../../framework-modding.md#a-window-on-the-main-menu-at-start-up-framework-06920)).
**From phobos-modkit 1.258.0 (15 Dec 2026) the pages read for players**: versions' openings and items' credit brackets stay out, and
the changelogs' old items are reworded by hand ([the owner's answers](#the-owners-answers-on-what-the-update-news-shows-15-dec-2026-by-card)).

### Read this first

- **What it is**: a window on the main menu that shows a mod's big news once, one piece to a page, like Vehicle Framework's update log;
  everything read waits in an archive. **Any mod writes its news as XML Defs, with no code** ([the modders' guide](../../modding/news.md),
  [`examples/DthorgaNewsExample`](../../../examples/DthorgaNewsExample/README.md)).
- **Where to find it**: Options, Mod settings, D'thorga Framework, Setup section: **Read the news**, and the tick **Show a mod's big news
  when it updates** (on).
- **Every choice below is the agent's default** unless it says otherwise, for the owner to revise. The owner's answers are at the end.

### The owner's words

11 Dec 2026, with a picture of Vehicle Framework 1.7.2537's update window: "We need something like this for Framework, to give major news
updates to our players. It should be extensible and easily usable by other modders."

### What Vehicle Framework does, and what we do differently

Vehicle Framework's update log (SmashPhil's `UpdateLog` project, MIT; read in its public source, `Source/UpdateLog`, not copied) reads one
tagged text file per mod, shows it on the main menu or on loading a game, and can download pictures from the web. Ours differs on purpose:

| | Vehicle Framework | Ours |
| --- | --- | --- |
| How news is written | A text file with its own tags, one per mod | **XML Defs**, one per piece of news, as any modder already writes (agent's choice: Defs are checked at load, translated with DefInjected, and read by our offline checker) |
| Pictures | From the mod's folder, or **downloaded from the web** | **From the mod's own textures only**, else its preview picture (agent's choice: a mod that calls out to the web at start-up is a privacy question we need not raise) |
| When it opens | Main menu, new game, or loaded game, by the mod's choice | **Main menu only** (agent's choice: news never interrupts a colony) |
| Many mods at once | One window with each mod's log | One window, **one piece of news to a page**, with Previous and Next |
| Afterwards | Reopened from the mod's own settings | **An archive of every mod's news**, from D'thorga Framework's settings |

### How it works (NW1 to NW9)

- **NW1, the Def** (`Phobos.Framework.News.PhobosNewsDef`): headline (`label`), opening paragraph (`description`), `version`, `date`,
  `major`, `revision`, `banner`, `sections` (heading, text, lines) and `links` (label, URL). Its load check refuses one with no headline,
  one that says nothing, an empty section, and a link that is not `http` or `https`.
- **NW2, what opens by itself** (`NewsRule.AtStartup`, game-free, with tests): major news not read at its revision. **A mod new to the
  player shows only its newest**, the older counted as read; on a new install every mod is new, so a new player sees each mod's newest,
  after the wizard (the owner's card, N2; 0.610.0 showed a new player none). Minor news never opens by itself.
- **NW3, after the wizard**: the window waits while the setup wizard is open and opens as it closes, however it closes.
- **NW4, only on the main menu**, and never in a game started for one of the tools' runs (GR1's start-up check, GR3's screens, the kit's and
  the wizard's pictures), which want the main menu to themselves.
- **NW5, read is remembered** in D'thorga Framework's settings by defName at the revision read, never in a save: it holds across every
  colony, and a mod with news is safe to add or remove at any time. A page counts as read once it is on screen.
- **NW6, the window**: the picture across the top (the news's banner, else the mod's preview), the mod's name centred with its link buttons
  at the right, the version and day, the headline, then the sections. Previous and Next at the foot, **greyed with their reason at the
  ends** rather than hidden. A click outside does not close it, so news is not lost to a stray click; its X does.
- **NW7, the archive**: every mod's news, mod by mod in the load order, each mod's newest first, with an **All news** list to go to one.
- **NW8, the setting**: **Show a mod's big news when it updates**, on. Off, news still waits in the archive. The setup wizard can offer it
  (registered as `framework.showNews`).
- **NW9, for modders**: the guide, the XML-only example mod with its test, and the gate's check of the example's Defs. Its names are
  promised from 0.611.0 (the owner's card, N4).
- **NW10, the main menu's News button** (0.611.0; the owner's card, N3), under the game's Mods, opening the archive. The game builds its menu
  as a fresh list each frame with no way in, so a Harmony prefix on `OptionListingUtility.DrawOptionListing` adds it, as UI Rethemed's
  main bar adds its own after Options; both insert by the game's own labels. Only on the main menu, and nothing is added where another
  mod has rebuilt the menu without a Mods entry. Text only, as the game's own entries are.
- **NW11, in the screens run** (0.611.1; the owner's word, N5): GR3 opens the archive on its copy of the save and keeps a picture, `news`,
  in `config/game-runs.json`. In any game the tools start, nothing is counted as read, so the run never uses up the owner's news.

### The four questions

- **What it lets the player do**: learn of a mod's big change, such as a new feature or something to do before carrying on with a colony,
  without reading a Workshop page; and read any mod's past news at any time.
- **What it stops them doing**: nothing. It stops them **missing** a change that matters, such as a step before loading a save.
- **How it changes the way they do things**: after an update, they read what changed on the main menu, once, before starting play.
- **What outside the thing notices**: **nothing in a game, by choice**: the window lives on the main menu, outside any colony.

**Risk**: none; it touches no colony, thing or person. So its setting starts on (the shared design rules).

**Mod names on screen**: the window names mods, versions and settings. The rule that text read in play stays in the game world does not
reach it: it is on the main menu, outside play, like the mod settings window and the changelog, where the rule allows mod names.

### Cost

Nothing while playing. At start-up, one pass over the news Defs. The window draws only while open.

### What a next game would need

The rule (`NewsRule`: what opens, what counts as read, the archive's order, version comparison) is game-free and would move to
phobos-modkit's shared C# unchanged if another game's library wanted it. What another game needs of its own: its Def or data type, its
window, where read news is kept, and its main menu's moment to open. Project Zomboid's PhobosLib would write the same three parts in Lua.

### The owner's answers (11 Dec 2026, by card)

Each answer went against the agent's lean, and each is built in 0.611.0.

| Question | Agent's lean | The owner's answer |
| --- | --- | --- |
| N1, Framework's first news | Read it first, then make it major | **Make it major now**, as written |
| N2, a new player | No news at first | **Each mod's newest news, after the wizard** |
| N3, a button on the main menu | Not yet | **Yes, a News button** (NW10) |
| N4, promise the names | After the owner sees it in game | **Promise them now** (the stability page) |

**N5, the screens run** (asked on the Decisions page): the owner's answer, 11 Dec 2026, was "Yes, add it to the screens run", with the
agent's lean (NW11).

### The owner's answers on what the update news shows (15 Dec 2026, by card)

Seen by the owner on Signals and Society 0.481.0's page: a line repeated for every version, and openings written for the owner ("The
owner's answers to the bug hunt's questions..."). Asked: "Yes, reword them into words for players". Three cards followed; the chosen
option is first and marked in each.

**N6, version openings** (426 such lines across eight mods):

1. **Leave openings out of News (chosen; the agent's lean).** The kit keeps only each mod's newest "Needs ..." sentence; the changelogs
   stay as written (phobos-modkit 1.256.4).
2. Reword all 426 in the changelogs: a one-line intro for players per version, but the owner's record loses who asked, when and the
   design link, and a long job by hand.
3. Out of News, plus a player line: as the first, with a line a version marks for players (starting "For players:") that the News
   shows.

**N7, items that speak to the owner** (1,766 items across ten mods: credits such as "(the owner's choice of 21 November 2026)",
record codes, file paths, "the owner's picks"):

1. **Rule, then hand-reword (chosen; the agent's lean).** The kit drops from the News the brackets that are only credits, codes, files,
   slices or dates, keeping where a setting is and whether it is on (phobos-modkit 1.258.0: 1,453 brackets); the items still speaking
   to the owner in a sentence (788) are reworded by hand in the changelogs, bold openings kept. Credits that leave an item stay in the
   design records; an "Agent-authored, for the owner's review" label moves to its version's opening paragraph.
2. Rule only: the changelogs stay as written, and about 800 items still show the owner in the News.
3. Hand-reword all 1,766 items, with no kit rule.
4. A players' line per item: credits kept in a part the News leaves out, the kit rule for old items, and a words warning for new ones.

**N8, new entries**:

1. **Yes, add the rule (chosen; the agent's lean).** phobos-modkit's `rules/changelogs.md`, for every repository: a mod's changelog
   items are written for players, and who asked goes in the entry's opening or the design record. The welcome report warns when the
   next page still speaks to maintainers.
2. No new rule: the News filter alone deals with it.

# The D'thorga welcome kit: news, setup and first steps kept current by script (14 Dec 2026)

**Status (14 Dec 2026):** the generator (phobos-modkit 1.244.0), the News window's For modders tab and the setup cards' What it does
lists (Framework 0.681.0), the upload history back-filled from the receipts, and the new-colony settings page (Framework 0.682.0) are
built, and so is the first-steps letter (Framework 0.683.0, with first steps for nine of our ten mods). The modders' guide
(`docs/modding/welcome-kit.md`) and example mod (`examples/DthorgaWelcomeExample`) are written; the kit's names are promised on the
stability page from Framework 0.685.0 (the owner's card of 14 Dec 2026, "Promise them now").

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

- **The guide**, [The D'thorga welcome kit](../modding/welcome-kit.md), opens with its gotchas and follows the example mod word for word.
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

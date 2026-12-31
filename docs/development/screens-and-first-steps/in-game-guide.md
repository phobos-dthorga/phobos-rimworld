# The in-game guide: our player guide, opened from the thing in front of you (15 Dec 2026)

**Status (31 Dec 2026):** built. **Built:** the guide window, its key and marks, the link check, the bottom-bar button, the
"?" on machines and windows, and the ways in from the News, the setup cards and the first-steps letter; and, from the
[audit of 31 Dec](wizard-guide-settings-audit.md), the reports of things with no page and of stale pages (IG11, IG12), Learning
Helper lessons (IG14) and "Different from vanilla" (IG10). **Not built:** a Companion page for stale pages. **Waits on:** nothing.

## Read this first

- **What it is**: the player guide we already keep (`docs/player-guide/`, 55 pages, about 9,800 lines) shown **inside RimWorld**,
  opened at the right page from the building, item or vehicle in front of the player. It is aimed at players who add our mods to
  a running colony and already know RimWorld well (the owner's ask, 15 Dec 2026: "more for players who come across our mods in
  the middle of a game, and are more of an 'advanced' type of a player").
- **Never written twice** (the owner, the same day: "I especially want it to be kept up-to-date and relevant as we keep adding new
  features"). The in-game guide is made from the Markdown pages at build time, the way the welcome kit makes its News from the
  changelogs ([welcome-kit.md](../archive/welcome-kit.md)). A fix to a page reaches GitHub and the game together. **Nobody edits the in-game
  copy**: it is never committed.
- **Kept current by checks, not by memory**: a coverage report (every player-facing Def of ours points at a page), a stale-page report
  (code or Defs a page covers changed after the page did), a link check, and the figures still filled from the Defs by
  `doc-tables.py`.
- **Opens at the gotchas.** Every way in lands on the page's "Read this first" section, or on the section that page names for the thing.
- **Costs nothing in play**: no ticking, nothing in the save. What the player has read is kept in the mod's settings, so removing
  the mod leaves saves untouched.
- **The info card's tabs are fixed in the game's code** (read with `query-code.py show Dialog_InfoCard.DoWindowContents`: Stats,
  Character, Health, Records and Permits are built in one method, with no list to add to). A sixth tab means patching a method that
  many other mods patch too. A **Guide button** drawn after that method runs (a Harmony postfix) is far lighter, and is what this
  record proposes.

## The four questions

- **What it lets the player do**: select a radar (or any of our things), press a key or a button, and read its gotchas, its figures and
  how to get the most from it, without leaving the game or searching GitHub. Search the whole guide from one window. See which pages
  are about things already in this colony, and which pages changed since they last read them.
- **What it stops them doing**: nothing.
- **How it changes the way they do things**: a player who meets one of our machines mid-game learns its rules where they meet it,
  before a roof over a radar or a jammer drowning their own convoy teaches them the hard way. Veterans get a "Different from vanilla"
  section that says where their RimWorld instincts will mislead them.
- **What outside the thing notices**: nothing in a colony's story, by design: like the News window and the setup wizard, the guide sits
  outside the world. If the owner chooses the Learning Helper lessons (card `ig-learning-helper`), the game's own Learning Helper
  notices the first radar built and offers its lesson.

## Risk

**None** (agent's grade, for the owner to confirm): nothing the player owns or anyone in a colony is touched. So the guide needs no
setting to switch it off; its key can be unbound in the game's controls like any other.

## How it works

```mermaid
flowchart LR
    MD["docs/player-guide/*.md<br/>(one source)"] --> GEN["kit generator<br/>(phobos-modkit, game-free)"]
    DEFS["Our Defs"] --> TAB["doc-tables.py<br/>fills the figures"] --> MD
    GEN --> XML["PhobosGuideDef XML<br/>(written by deploy.py, never committed)"]
    XML --> WIN["Guide window<br/>(Framework, UI kit)"]
    KEY["Key press on a selected thing"] --> WIN
    BTN["Guide button on the info card"] --> WIN
    NEWS["News, settings, setup wizard,<br/>first-steps letter"] --> WIN
    MD --> CHK["Checks: coverage, stale pages, links"]
```

| Row | Part | What it does | Where |
| --- | --- | --- | --- |
| IG1 | **Covers line** | Each page names, in comments at its foot (`<!-- guide covers: NAMES at ANCHOR -->`), the Defs it covers (names or patterns such as `PhobosRadio_Radar*`) and the heading each opens at, else its "Read this first". It sits beside the words, so it is edited in the same commit (agent default). Built in slice 1: where two lines both match, an exact name beats a pattern, and the longer pattern beats the shorter (`GuideRule.PlaceFor`). The source folders a page describes join it with the stale-page report (slice 2). | `docs/player-guide/*.md` |
| IG2 | **Generator** | Reads the pages and writes one `PhobosGuideDef` per page: its sections, paragraphs, lists, tables and pictures, with links between pages kept as links. A table's column of pictures becomes each row's picture (kit 1.352.0; [the fittings catalogue](fittings-catalogue.md), FG7). Mermaid diagrams and HTML comments are left out; a link outside the guide becomes a button that opens the web page. | phobos-modkit `phobos_modkit.guide` (game-free), `games/rimworld/guide.py` (RimWorld's renderer) |
| IG3 | **Shipped, never committed** | `deploy.py` and `workshop.py prepare` write `Defs/PhobosGuide.xml` into the installed copy and the upload, as they do the welcome kit's files; git ignores it. The pages' pictures go in as textures and are encoded with the rest. | `scripts/deploy.py` |
| IG4 | **Translatable** | Guide Defs are translated with DefInjected, like any Def (agent default). A translator never touches Markdown. | the Def's fields |
| IG5 | **Guide window** | A page list with a search box, and the page on the right: headings, bold, lists, tables with a picture for each row (Framework 0.971.0), pictures. Opens at a named section. Drawn with the UI kit; built on open and cached, so it costs nothing while closed. | `PhobosFramework`, beside the News window |
| IG6 | **A key press** | Select one of our things and press the guide key: its page opens at its section. With nothing of ours selected, the window opens at the page list. Rebindable in the game's controls. | a `KeyBindingDef` in the Framework |
| IG7 | **Guide button on the info card** | A small button in the info card's top line, only for our Defs, opening the same section. A postfix, not a new tab (see "Read this first"). | a Harmony postfix on `Dialog_InfoCard.DoWindowContents` |
| IG8 | **Other doors** | "Read the guide" from the News window, the settings window, each setup card and the first-steps letter. | the welcome kit's windows |
| IG9 | **Marks** | In the page list: a mark on pages about things in this colony now, and on pages changed since this player last opened them (a revision per page, as the News has). What was read is kept in the mod's settings, never the save. | the window |
| IG10 | **Different from vanilla** | A short section on each page, for veterans: where our thing breaks a RimWorld habit ("unlike vanilla, a roof over the radar stops it"). Written by hand, page by page, as pages are next touched (agent default). | `docs/player-guide/*.md` |
| IG11 | **Coverage report** | Lists every player-facing Def of ours (buildings, items, vehicles, research, work types) whose page and section no covers line names. A report first; a gate failure once coverage is whole (card `ig-coverage-gate`). | phobos-modkit `guide coverage` |
| IG12 | **Stale-page report** | Lists pages whose covered Defs or folders changed in commits after the page's own last change, with the commits. Shown on a Companion page as a to-do list. Strictness is card `ig-stale-check`. | phobos-modkit `guide stale`; a Companion page |
| IG13 | **Link check** | Every link between pages, and every section a covers line names, must exist. `check-doc-links.py` already checks anchors; the covers line joins it. | the gate |
| IG14 | **Learning Helper lessons** (the owner's yes) | A `ConceptDef` per complex machine, offered the first time one appears in the colony, linking to its page. Veterans often switch the Learning Helper off, so it is only an extra door. | card `ig-learning-helper` |

## What players already have, and what this adds

| Already built | What it does | What the guide adds |
| --- | --- | --- |
| The setup wizard and its cards | Settings and what each mod does, at the main menu | A "Read the guide" button per card |
| The News window | What each update changed | A link from a change to the page it touched |
| The first-steps letter | The first things worth doing in a new colony | Links into the pages it mentions; nothing for a running colony, which the guide covers |
| The player guide on GitHub | Everything, outside the game | The same, inside it, opened from the thing |

## Pages that stay on the web

Some pages are about our work rather than the game, and are left out of the in-game guide by a line in the generator's list (agent
default; card `ig-how-much`): `tested-in-game.md`, and any page or paragraph about GitHub, uploads or building from source.

## Slices

1. **The guide itself**: IG1 to IG6, IG9, with covers lines on the pages that have the most complex machines first (radio, radar,
   vehicles, medical).
2. **The checks**: IG11 to IG13 in phobos-modkit. **Built** (kit 1.380.0: `guide coverage`, which the gate runs, and `guide stale`,
   a report); the Companion page for stale pages is not.
3. **More doors**: IG14, **built** for the twelve most complex machines (slice wz-s7); IG7, IG8 and IG15, the Guide gizmo, were built with slice 6.
4. **Different from vanilla**: IG10. **Built** at the foot of fourteen pages (slice wz-s8); others as each is next touched.

5. **A window names its page**: IG16 (below); the owner's yes of 23 Dec 2026 is given. **Built** with launch control's
   slice `lc-s10`, its first user (Framework 0.869.0).
6. **Easy to find**: IG17, IG19, IG20 and IG21 (below), with IG7, IG8 and IG15. **Built** (Framework 0.870.0).

## A window names its page (23 Dec 2026)

Proposed by the agent [A] from [launch control's Part H](../space/launch-control.md#part-h-reading-the-screen-lc-s10-lc-s11-lc-s12), where the
owner found a screen of ours hard to read and nothing on it could open its page. **Built in Framework 0.869.0**, with its first user, launch
control (`docs/player-guide/reading-launch-control.md`): the covers line needed no change in phobos-modkit, `KitWindow.GuideName` names the window, and it is
looked up once, as the window first draws. The coverage report (IG11, built 31 Dec 2026) lists windows with no page too. **The owner's answer to the card
`ig-window-page`, 23 Dec 2026: "Yes, every window may"** [O] (the lean; the other options were "Only Launch control" and "No ? on
windows").

| # | Row | What it is | Where |
| --- | --- | --- | --- |
| IG16 | **A window names its page** [A] | A covers line may name a window as it names a Def (`<!-- guide covers: window NAME at ANCHOR -->`), and a window of the UI kit that gives that name draws a small "?" on its title, which opens the page at that section. A window that names no page draws nothing. The coverage report (IG11) then lists our windows with no page. Cost: one lookup when the window opens | the kit's window titles; the generator; `guide check` |

**First user**: launch control's "Reading launch control" page (LC72). **A next game** needs its own windows to give a name; the
covers line and the checks are game-free already.

**What a next game needs** (the shared rule): the covers line, the generator's parsing and both checks are game-free. A next game
needs its own renderer (as `games/rimworld/guide.py`), its own window, and its own idea of a "player-facing" thing for the coverage
report.

## Easy to find (23 Dec 2026)

**Built in Framework 0.870.0** (Signals and Society 0.548.0 for its machines), on the owner's go of 23 Dec 2026: asked for the go, to build it in its own
session after `lc-s10`, they said "Propose it as a new session, please" [O]. What differs from the design is in [as built](#easy-to-find-as-built).

Asked whether launch control should have a guide page, the owner answered (card `lc-read-help`, 23 Dec
2026): "Oh wow, there really is a Guide! I had no idea XD We gotta make it so much more obvious there's one than having to go all the
way into the settings to find it. I quite like DMS Codex's approach to things when regarding this." [O]

### Easy to find: read this first

- **The guide had two ways in, and neither was seen** [code, before this slice]. A key, Backslash (`Guide.xml`), which no screen names; and a
  button, "Open the D'thorga Guide", in the Framework's settings (`FrameworkMod.cs`). The owner had met neither.
- **The doors of slice 3 were not built** (IG7, IG8, IG14, IG15), so the News window, the setup cards and the first-steps letter did
  not open it either.
- **The fix is a button that is always in view**, as DMS Mech Codex has, and one line that says so once.
- **No setting is added** [O]. The agent leaned to a switch that hides the bottom-bar button; the owner chose the button always
  shown: "If enough people complain about wanting the button to be hidden when we go public, we'll add a setting then XD".
- **Nothing in a save, no ticking**: a button, a tab and a message cost nothing while the guide is closed.

### Easy to find: what DMS Mech Codex does

DMS 机械体图鉴 / DMS Mech Codex, by **fancy** (Steam Workshop item
[3835110210](https://steamcommunity.com/sharedfiles/filedetails/?id=3835110210); updated 4 Dec 2026, RimWorld 1.7; in the owner's
mod list). Studied on 23 Dec 2026 from its Def as the game loads it [tool: `query-defs.py`], and from its Workshop comments and the
author's own notes [tool: `workshop-research.py`]. **Its code was not read**, and none of it is used: this is how it presents
itself, in our own words.

| What it does | How we know | What we take from it [A] |
| --- | --- | --- |
| **A button on the bottom bar**, "DMS Codex", beside Work, Research and the rest; one click opens it from anywhere in a colony | Its one Def, a `MainButtonDef` with a window of its own, placed late in the bar | IG17: the same for the D'thorga Guide. We ship one such button already (the Radio's Credit Union), so the way is known |
| **A tab on a selected thing**: selecting a weapon, a modification or a module shows a "DMS Codex" tab listing what can use it | The author's note of 4 Dec 2026 on version 1.1.0; not seen in its files by us | IG19 asks: our things already have a key (IG6) and a chosen "?" on the main button (IG15), not yet built |
| **Its name says what it is**, and its button's tip says what is inside | The Def's label and description | IG17's tip says what the guide holds and names the key |
| **Built while the game loads**, after players said opening it stuttered | The author's note of 4 Dec 2026, answering a comment of 17 Nov 2026 | Ours is built when first opened and kept (IG5). Should the owner find that slow with 55 pages, this is the known cure |
| A player asked for **a switch to hide the bottom-bar button** | A comment of 19 Dec 2026 | IG18: no switch for now, by the owner's choice; this comment is the sign to watch for on our own page |
| A player reported **a cost while the codex was closed** | A comment of 5 Dec 2026; one player's report, not measured by us | Ours does nothing while closed, and IG17 to IG21 keep it so |

### Easy to find: the rows

All [A] but where marked [O]: the owner answered the three cards on 23 Dec 2026 ([below](#easy-to-find-the-cards)).

| # | Row | What it is | Where |
| --- | --- | --- | --- |
| IG17 | **A button on the bottom bar, always shown** [O, card `ig-find-bar`] | "D'thorga Guide", a `MainButtonDef` that opens the guide's window: at the page of what is selected if it is ours, else at the page list. Its tip: what the guide holds, and "Backslash opens it at whatever you have selected" with the key as bound | a Def in the Framework; no code but the window's opening |
| IG18 | **A switch to hide the button: not built** [O] | The owner chose no switch (card `ig-find-bar`, 23 Dec 2026). Kept as a row so it is known: should players of the public mod ask for it, it is one setting in the Framework, "Show the D'thorga Guide on the bottom bar", on by default | nothing now |
| IG19 | **A way in from a selected thing** [O, card `ig-find-tab`] | No new tab [O]. The "?" on the main button (IG15) and the info card's button (IG7) are built sooner, with this slice, so every one of our complex machines shows a way in when selected | slice 3's rows, moved forward |
| IG20 | **Said once** [O, card `ig-find-first-time`: one message, once] | The first time a colony is played with the guide present, one message at the top left: "The D'thorga Guide explains every machine of ours. Open it from the bottom bar, or press Backslash on anything selected." Kept in the mod's settings, as what was read is, so it is said once for the player, not once a save | the guide's game component |
| IG21 | **Every "?" names the guide** | A window's "?" (IG16), the main button's "?" (IG15) and the info card's button (IG7) share one tip that names the D'thorga Guide and its key, so each use teaches where the rest is. The News window, each setup card and the first-steps letter get their "Read the guide" (IG8) with this slice | the kit's tip; the welcome kit's windows |

**What the player can do with it**: find the guide without being told it exists. **What it stops**: nothing. **How it changes
play**: the guide is one click from anywhere, as the owner's other reference mod is. **What else notices**: nothing in a colony.
**Risk**: none (agent's grade); no setting is added.

**What a next game needs**: the tip's words and the "said once" rule are game-free; the button is that game's own
way of putting a button in view.

### Easy to find: as built

All [A], for the owner to revise.

- **The "?" sits at the top left of a machine's main button**, not the right: a switch keeps its tick there. It works on a greyed button, takes no
  tile, and is left off where a page does not cover the thing. A button squeezed small (GB6) has none.
- **Which machines have it (IG15)**: the radio stations (Radio calls), a radar and the radar console (the scope), a fire-control radar (Hold fire), the
  jammers and the jamming console, the telescopes, the satellite silo (Launch), the strike and interceptor silos (Launch control), the desktop and
  server rack (Add a job), the chemistry plants (their panel), the transformer (its mode) and every vehicle with a systems page. **A vehicle no page
  names, another author's too, opens the page on vehicle systems.** The generator hall has no main button of its own; the key and the info card open its page.
- **New covers lines** give a page to the jammers, the chemistry plants, the transformer, the Fossor, the X-1 test hull and the two missile silos.
- **The bottom bar's button has no icon**, as the bar would show that in place of the name. Pressed again, it closes the guide.
- **The one message waits until nothing holds the game paused over the colony**, so the opening letter does not hide it. It is said in a running colony too.
- **A setup card opens its own page**. The Framework's card names Getting started, which stays on the web: it opens the guide at its list, and keeps its web button.
- **The first-steps letter stays** after Read the guide is pressed.
- **Cost while closed**: the bar draws one more button, and the listener for the key looks at one flag. A thing's page is looked up once and kept.

### Easy to find: the cards

Asked on 23 Dec 2026 in `config/decisions.json`. Every option offered is in the card; the lean is the agent's.

**Answered the same day** [O]: `ig-find-bar`, "Should the D'thorga Guide have a button on the bottom bar, as DMS Codex has?" Options:
Yes, with a switch to hide it (lean) · Yes, always shown · A small icon at the bottom right instead · No, the "?" marks are enough.
**The owner: "Yes, always shown"**, with: "If enough people complain about wanting the button to be hidden when we go public, we'll
add a setting then XD". Against the lean: IG17 is always shown and IG18 is not built.

**The other two, answered the same day, each as leaned** [O]:

| Card | Question | Options | Answer [O] |
| --- | --- | --- | --- |
| `ig-find-first-time` | Should the game say once that the guide is there? | One message, once for the player (lean) · A line in the News window only · Nothing | **One message, once** |
| `ig-find-tab` | When one of our things is selected, how is its page offered? | The "?" on its main button and the info card's button, built now (lean) · A "Guide" tab as well, as DMS Codex has · A tab instead of both | **The "?" and the info card's button, built now**: IG15 and IG7 move forward from slice 3 into this slice |

## The owner's answers (15 Dec 2026, by card)

| Card | Question | Answer |
| --- | --- | --- |
| `ig-ways-in` | Which ways in come first? | **Key press, info-card button and a searchable window** |
| `ig-gizmo` | A Guide gizmo on our most complex machines as well? | **Yes, on the dozen most complex**: "We might need to investigate some method of either hiding gizmos under other gizmos, merging gizmos of similar functionality together with minimal loss of features, or some mix thereof. I have been considering this for sometime anyway." |
| `ig-in-world` | May the guide window name our mods? | **Yes: it is outside the world.** Text on things and in lessons stays in-world |
| `ig-how-much` | How much of the guide goes in? | **Every page but those about our own work** |
| `ig-name` | What is the window called? | **D'thorga Guide** |
| `ig-learning-helper` | Lessons in the game's Learning Helper too? | **Yes, later (slice 3), for the dozen most complex machines** |
| `ig-coverage-gate` | Does missing coverage fail the gate? | **Yes, once coverage is whole**; a report until then |
| `ig-stale-check` | How strict is the stale-page check? | **A report and a Companion to-do list**, never a gate failure |

**What the answers change** (agent's reading):

- **IG15, a Guide gizmo** on the dozen most complex machines (radar console, radio desk, relay mast, vehicles and the like) joins
  slice 3. It waits on the owner's wider study of grouping or merging gizmos ([gizmo-crowding.md](gizmo-crowding.md)), and is built
  to fit what that study settles rather than as one more button on its own: the owner chose a small "?" in the corner of the
  machine's main button, taking no tile (GB7, card `gz-guide`).
- The other seven answers match the design as written: IG5 to IG7 come first; IG14 is in slice 3; IG11 becomes a gate failure once
  every player-facing Def has its page; IG12 stays a report.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): a new kind of paper, mail or payback needs its guide page in the slice that builds it.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (15 Dec 2026):** slice 1 built (Framework 0.718.0, phobos-modkit 1.265.0): the covers lines on 15 pages (radio, radar,
the vehicles, medical), the generator, the guide window, its key (Backslash since Framework 0.735.0; F1 clashed with the game's Work tab) and its marks. Slices 2 to 4 (the checks, more doors, "different
from vanilla") wait for the owner's go, but for the doors built sooner. The owner answered all eight cards the same day (below). **Built on 23 Dec 2026:**
IG16, [a window names its page](#a-window-names-its-page-23-dec-2026) (Framework 0.869.0, with launch control's slice `lc-s10`); and
[the guide made easy to find](#easy-to-find-23-dec-2026) (Framework 0.870.0, Signals and Society 0.548.0): IG17, IG19, IG20 and IG21, with IG7, IG8 and
IG15 brought forward from slice 3. **Not built:** IG18, by the owner's choice; IG14, the Learning Helper lessons; and slices 2 and 4.

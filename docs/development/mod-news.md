# The news window: big news for our players, open to every modder (11 Dec 2026)

**Status (11 Dec 2026):** built in D'thorga Framework 0.610.0 and 0.611.0 (NW1 to NW10 below): the Def type, the window, the archive, the
setting, the main menu's News button, the example mod and the modders' guide. Framework's own first news is major, and the names are
promised to modders, on the owner's cards of 11 Dec 2026, and the screens run takes its picture (N5, 0.611.1). **From 0.681.0 (14 Dec
2026) our mods' update news is generated, never hand-written**: the welcome kit (phobos-modkit 1.244.0) makes one page per Workshop upload
from each changelog, the past uploads archived and what came since opening by itself, with a For modders tab (`modderSections`);
`deploy.py` writes it into installed copies and `workshop.py prepare` into uploads. Its design record is [welcome-kit.md](welcome-kit.md).
**Until 0.691.1 (15 Dec 2026) it never opened by itself**: it was opened before the game made the main menu
([the mistake](../modding/mistakes.md#a-window-that-never-opens-at-start-up)). **From 0.692.0 the main menu queue opens it**, after
the setup wizard, as one `PhobosMainMenuWindowDef` among any mod's ([for modders](../framework-modding.md#a-window-on-the-main-menu-at-start-up-framework-06920)).
**From phobos-modkit 1.258.0 (15 Dec 2026) the pages read for players**: versions' openings and items' credit brackets stay out, and
the changelogs' old items are reworded by hand ([the owner's answers](#the-owners-answers-on-what-the-update-news-shows-15-dec-2026-by-card)).

## Read this first

- **What it is**: a window on the main menu that shows a mod's big news once, one piece to a page, like Vehicle Framework's update log;
  everything read waits in an archive. **Any mod writes its news as XML Defs, with no code** ([the modders' guide](../modding/news.md),
  [`examples/DthorgaNewsExample`](../../examples/DthorgaNewsExample/README.md)).
- **Where to find it**: Options, Mod settings, D'thorga Framework, Setup section: **Read the news**, and the tick **Show a mod's big news
  when it updates** (on).
- **Every choice below is the agent's default** unless it says otherwise, for the owner to revise. The owner's answers are at the end.

## The owner's words

11 Dec 2026, with a picture of Vehicle Framework 1.7.2537's update window: "We need something like this for Framework, to give major news
updates to our players. It should be extensible and easily usable by other modders."

## What Vehicle Framework does, and what we do differently

Vehicle Framework's update log (SmashPhil's `UpdateLog` project, MIT; read in its public source, `Source/UpdateLog`, not copied) reads one
tagged text file per mod, shows it on the main menu or on loading a game, and can download pictures from the web. Ours differs on purpose:

| | Vehicle Framework | Ours |
| --- | --- | --- |
| How news is written | A text file with its own tags, one per mod | **XML Defs**, one per piece of news, as any modder already writes (agent's choice: Defs are checked at load, translated with DefInjected, and read by our offline checker) |
| Pictures | From the mod's folder, or **downloaded from the web** | **From the mod's own textures only**, else its preview picture (agent's choice: a mod that calls out to the web at start-up is a privacy question we need not raise) |
| When it opens | Main menu, new game, or loaded game, by the mod's choice | **Main menu only** (agent's choice: news never interrupts a colony) |
| Many mods at once | One window with each mod's log | One window, **one piece of news to a page**, with Previous and Next |
| Afterwards | Reopened from the mod's own settings | **An archive of every mod's news**, from D'thorga Framework's settings |

## How it works (NW1 to NW9)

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

## The four questions

- **What it lets the player do**: learn of a mod's big change, such as a new feature or something to do before carrying on with a colony,
  without reading a Workshop page; and read any mod's past news at any time.
- **What it stops them doing**: nothing. It stops them **missing** a change that matters, such as a step before loading a save.
- **How it changes the way they do things**: after an update, they read what changed on the main menu, once, before starting play.
- **What outside the thing notices**: **nothing in a game, by choice**: the window lives on the main menu, outside any colony.

**Risk**: none; it touches no colony, thing or person. So its setting starts on (the shared design rules).

**Mod names on screen**: the window names mods, versions and settings. The rule that text read in play stays in the game world does not
reach it: it is on the main menu, outside play, like the mod settings window and the changelog, where the rule allows mod names.

## Cost

Nothing while playing. At start-up, one pass over the news Defs. The window draws only while open.

## What a next game would need

The rule (`NewsRule`: what opens, what counts as read, the archive's order, version comparison) is game-free and would move to
phobos-modkit's shared C# unchanged if another game's library wanted it. What another game needs of its own: its Def or data type, its
window, where read news is kept, and its main menu's moment to open. Project Zomboid's PhobosLib would write the same three parts in Lua.

## The owner's answers (11 Dec 2026, by card)

Each answer went against the agent's lean, and each is built in 0.611.0.

| Question | Agent's lean | The owner's answer |
| --- | --- | --- |
| N1, Framework's first news | Read it first, then make it major | **Make it major now**, as written |
| N2, a new player | No news at first | **Each mod's newest news, after the wizard** |
| N3, a button on the main menu | Not yet | **Yes, a News button** (NW10) |
| N4, promise the names | After the owner sees it in game | **Promise them now** (the stability page) |

**N5, the screens run** (asked on the Decisions page): the owner's answer, 11 Dec 2026, was "Yes, add it to the screens run", with the
agent's lean (NW11).

## The owner's answers on what the update news shows (15 Dec 2026, by card)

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

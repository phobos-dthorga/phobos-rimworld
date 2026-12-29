# News for your players: the D'thorga news window

**D'thorga Framework (also spelt dthorga) shows your mod's big news to your players**: a window on the main menu, one piece of news to a
page, with a picture across the top, your mod's name and a button or two to open your pages, the version and day, and headed sections of
text and lists. It opens by itself once, the first time the game starts with news a player has not read; everything waits afterwards in an
archive under **Read the news** in D'thorga Framework's settings. **It needs no code**: a piece of news is one Def in XML. This guide
follows the example mod [`examples/DthorgaNewsExample`](../../examples/DthorgaNewsExample/README.md); every example below is taken word
for word from its files. The design is [docs/development/archive/welcome-kit.md](../development/archive/welcome-kit.md#the-news-window-big-news-for-our-players-open-to-every-modder-11-dec-2026). [Back to the modders' guides](README.md).

## Read this first (gotchas)

- **Your mod needs D'thorga Framework 0.610.0 or later**, loaded before it, and nothing else: no assembly, no Harmony. **0.611.0 or later**
  for a new player to see your news after the setup wizard, and for the News button on the main menu.
- **News is remembered by `defName`**, in each player's D'thorga Framework settings, never in a save. **Never rename a piece of news**
  once published: everybody would see it again. Give each version's news a `defName` of its own, prefixed with your mod's name.
- **To show a piece again** after changing what it says, raise its `revision` (it starts at 1).
- **Who sees what**, so you are not surprised:
  - A player who **adds your mod**, or is **new to D'thorga Framework**, sees only **your newest** big news, after the setup wizard; the
    older is counted as read.
  - A player who **updates** your mod sees **each piece of your big news they have not read**, newest first.
  - **Minor news** (`<major>false</major>`) never opens by itself. It waits in the archive.
  - The window opens **after the setup wizard closes**, never over it, and only on the main menu: a game started straight into a save
    keeps it for the next start. Players can turn it off; their news then waits in the archive.
- **No donation, shop or "please rate" links**: Ludeon's EULA forbids calls to action of any kind in a mod. Links open only `http` and
  `https` addresses, and the game says so at load if one does not.
- **Mod names belong here.** The news window is on the main menu, outside play, like the mod settings window, so your news may name
  mods, settings and versions, as a changelog does.
- **Translating**: every text is a Def's field, translated with `DefInjected` like any other Def's (`label`, `description`, and each
  section's `heading`, `text` and `lines`, each link's `label`).
- **These names are promised from Framework 0.611.0** ([stability](stability.md)): `PhobosNewsDef`, `PhobosNewsSection` and
  `PhobosNewsLink`, their XML fields and what they mean. A field may be added.
- **Text for other modders goes in `modderSections`** (Framework 0.681.0): the same shape as `sections`, shown on the window's own
  **For modders** tab, which appears only on a page that has some.
- **Your news can be made from your changelog** (Framework 0.681.0, phobos-modkit 1.244.0): see
  [News from your changelog](#news-from-your-changelog) below. You then never write update news by hand.

## Your first piece of news

Copy the example's folder into the game's `Mods` folder, enable it after D'thorga Framework, and restart: version 1.1.0's news opens on
the main menu. Its `About.xml` only needs D'thorga Framework loaded first:

<!-- from examples/DthorgaNewsExample/About/About.xml -->
```xml
  <modDependencies>
    <li>
      <packageId>PhobosDthorga.Framework</packageId>
      <displayName>D'thorga Framework</displayName>
      <downloadUrl>https://github.com/phobos-dthorga/phobos-rimworld</downloadUrl>
    </li>
  </modDependencies>
  <loadAfter>
    <li>Ludeon.RimWorld</li>
    <li>PhobosDthorga.Framework</li>
  </loadAfter>
```

A piece of news is a `Phobos.Framework.News.PhobosNewsDef`. Its `label` is the headline, its `description` an opening paragraph, and
`version` and `date` the line under your mod's name:

<!-- from examples/DthorgaNewsExample/Defs/News.xml -->
```xml
  <Phobos.Framework.News.PhobosNewsDef>
    <defName>DthorgaNewsExample_Version110</defName>
    <label>boats can now be towed</label>
    <description>Version 1.1.0 lets any vehicle with a hitch tow a boat on its trailer, to the shore and back.</description>
    <version>1.1.0</version>
    <date>2026-12-11</date>
```

Then its sections, each with an optional `heading`, and a paragraph (`text`), a list (`lines`) or both:

<!-- from examples/DthorgaNewsExample/Defs/News.xml -->
```xml
    <sections>
      <li>
        <heading>New</heading>
        <lines>
          <li>A boat trailer, made at a machining table.</li>
          <li>Drive to the water's edge and the boat slides off by itself.</li>
        </lines>
      </li>
      <li>
        <heading>Before you carry on with a colony</heading>
        <text>Boats on a trailer when you update stay where they are. Unload them first if you would rather they were in the water.</text>
      </li>
    </sections>
```

And buttons beside your mod's name that open a page in the browser:

<!-- from examples/DthorgaNewsExample/Defs/News.xml -->
```xml
    <links>
      <li>
        <label>Source</label>
        <url>https://github.com/phobos-dthorga/phobos-rimworld</url>
      </li>
    </links>
```

Smaller news waits in the archive and never opens by itself:

<!-- from examples/DthorgaNewsExample/Defs/News.xml -->
```xml
    <defName>DthorgaNewsExample_Version100</defName>
    <label>the first version</label>
    <version>1.0.0</version>
    <date>2026-12-01</date>
    <major>false</major>
```

## Every field

| Field | What it does | When left out |
| --- | --- | --- |
| `defName` | What players' settings remember the news by. Never rename it | Required |
| `label` | The headline | Required: the game says so at load |
| `description` | A paragraph under the headline | Nothing; but a piece with neither this nor a section is refused at load |
| `version` | The version it is about, shown as "Version 1.1.0". Your news shows newest first by it, numbers compared as numbers (0.610.0 after 0.99.0) | No version line |
| `date` | The day, as written: `2026-12-11` reads the same in every language | No day |
| `major` | `true` opens by itself on the main menu, once; `false` only waits in the archive | `true` |
| `revision` | Raise it to show the news again to players who read it | `1` |
| `banner` | A picture across the top: a texture path under your mod's `Textures` folder, such as `YourMod/NewsBanner` for `Textures/YourMod/NewsBanner.png`. About 1000 by 400 pixels suits the window; it is shown no taller than 230 | Your mod's `About/Preview.png`, or no picture |
| `sections` | Headed parts: `heading`, `text` and `lines`, each optional, but a section needs `text` or `lines` | Nothing |
| `modderSections` | The same as `sections`, shown only on the **For modders** tab (Framework 0.681.0) | No For modders tab |
| `links` | Buttons that open a page: `label` and an `http` or `https` `url` | No buttons |

Text may use the game's rich text, such as `<b>bold</b>` and `<i>italic</i>`, written in XML as `&lt;b&gt;bold&lt;/b&gt;`.

## News from your changelog

**The welcome kit's generator writes your news from your `CHANGELOG.md`** (phobos-modkit 1.244.0's `rimworld-welcome`; D'thorga's own
mods have it done at every install and upload). It reads a Keep a Changelog file (`## [1.2.0] - 2026-12-14`, then `### Added`,
`### Changed`, `### Fixed` and the like) and writes one `PhobosNewsDef` a version into `Defs/PhobosWorkshopNews.xml`:

- **The headline is the bold opening of the version's first Added item**, else its first Changed, else its first Fixed: start each
  item with a short bold sentence a player understands.
- **A "For modders" section**, or an item opening "For modders:", goes to `modderSections`, for the For modders tab.
- Every version's news opens by itself once, but a player new to your mod sees only the newest; the rest wait in the archive.
  `--check` says whether the file is current, so a build script can refuse a stale one.

How to run it, step by step, with the rest of the kit: [the D'thorga welcome kit](welcome-kit.md). Every option: [the kit's
guide](https://github.com/phobos-dthorga/phobos-modkit/blob/main/docs/welcome-kit.md).

## Checking your news without the game

Our offline checker reads your Defs against D'thorga Framework's classes and names a misspelt field, with the line, before you start the
game:

```
python check-vehicle-schemas.py --mod path/to/YourMod
```

It is one file with nothing to install (Python 3.9 or newer); [your first hour](first-hour.md) says where to get it.

## In the game

- **News**, on the main menu under Mods, and **Read the news**, in Options, Mod settings, D'thorga Framework, open every mod's news, read or not, mod by mod in the load order and
  each mod's newest first. **All news** at the foot lists them all, to go straight to one.
- **Show a mod's big news when it updates**, in the same place, is on by default.
- With **Seen in play** on (D'thorga Framework's developer settings), the window notes itself when it opens.

# D'thorga news example mod

A small, complete RimWorld 1.7 mod that brings its players news in the news window of D'thorga Framework (also spelt dthorga), for you to
copy and rename. It has no code: news is written in XML. [News for your players](../../docs/modding/news.md) walks through it, and its
examples are taken from these files.

## Read this first (gotchas)

- **Needs D'thorga Framework 0.610.0 or later**, loaded before it.
- **There is nothing to build.** Copy, rename and play.
- **Rename before you publish**: the `packageId` first, then the `DthorgaNewsExample` prefix on each `defName`. The news window remembers
  what each player has read by `defName`, so **a renamed piece of news shows again** to everybody.
- **Big news opens once.** To show a piece again after changing it, raise its `revision`; a new version gets a new piece of news.
- **A player who installs your mod for the first time sees only its newest big news**, and nobody new to D'thorga Framework sees any at
  first: the setup wizard welcomes them instead.
- **No donation or shop links**: Ludeon's EULA forbids calls to action of any kind in a mod.
- **Safe to add to and take out of a save at any time.** News is kept in D'thorga Framework's settings, never in a save.

## What it shows

| File | What it is |
| --- | --- |
| `Defs/News.xml` | **Version 1.1.0's news**, big, with two sections and a link, and **version 1.0.0's**, smaller, which waits in the archive |
| `About/About.xml` | The mod itself, loaded after D'thorga Framework |

## Try it

1. **Copy the `DthorgaNewsExample` folder** into the game's `Mods` folder (where `RimWorld.exe` is; on Steam,
   `steamapps\common\RimWorld\Mods`).
2. **Enable it after D'thorga Framework**, and restart the game.
3. **Turn on Development mode** (Options), and read the log for red lines that name `DthorgaNewsExample`.

## What to look for in game

- **On the main menu, version 1.1.0's news opens by itself**: your mod's name, the headline, "Version 1.1.0, 2026-12-11", its two
  sections, and a **Source** button that opens the page in your browser.
- **Restart the game: it does not open again.**
- **Open Options, Mod settings, D'thorga Framework, and press Read the news**: both pieces are there, newest first, with every other mod's.

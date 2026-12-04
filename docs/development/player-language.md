# Writing READMEs and in-game text

How the mods' words should read: READMEs, Workshop pages, settings, and the text players meet in the game.
It follows the Phobos Ostranauts and Phobos Kenshi guides, adapted to RimWorld.

## Who reads it

- **Players**, most of whom know nothing about radio. They want to know what to build, what it costs, and
  why a contact failed.
- **The owner**, who reads fast but finds dense text hard, and learns by re-reading. So the text does the
  reading for them:
  - put the things that bite first;
  - keep the detail, but make it easy to scan;
  - restate a key detail where it matters again instead of saying "see above".
- **Modders** extending the framework, who need exact Def fields, units and examples.

## The README shape

1. **Title and one line**: what the mod does, in the player's words.
2. **Version line**: "Version N, <date>. Not yet tested in game." until the owner says otherwise.
3. **Read this first (gotchas):**
   - requirements (Harmony, D'thorga Framework, DLCs, other mods) and where it goes in the load order;
   - the game versions it supports (RimWorld 1.7 only, since 8 November 2026);
   - whether it is safe to add to and remove from a save, and what to do first;
   - settings to decide before starting a colony;
   - **whether it is tested in game.**
4. **What it adds**, in a few plain bullets, linking the player guide's chapter for detail, with a table where there are numbers.
   No version-tagged feature lists ("(0.125.0)", "Since 0.144.0"): what a version brought is in the changelog (the owner's audit,
   23 Nov 2026).
5. **Settings**: a table written by hand for players, kept true to `docs/development/settings-reference.md`.
6. **Links**: the guide's chapter, the changelog, and the mod's page for modders in `docs/modding/`, which holds the Defs and
   fields to extend, a short XML example, and the checks done with dates, saying plainly what was not checked.

## Style

- **Answer first.** Short sentences, plain words.
- **Bold** for must-dos and anything the reader must not miss.
- Tables for comparisons and numbers, with units in the headers.
- Name things as the game names them: research projects, Architect categories, letters, gizmos, the
  Inspect pane.
- Say what was **not** checked as plainly as what was.

## In-game text

- **The game's own register:** plain, matter-of-fact, a little dry, sometimes darkly funny. Letters say
  what happened, what it means and what the player can do, with the letter colour the game would use (red
  for threats, yellow for caution, blue for good news, grey for information).
- **Radio voice:** factions and named contacts may have character, and real operating habits (call signs,
  signal reports, sign-offs) are welcome flavour. Keep jargon out of anything a player must act on, and
  explain a term the first time it appears.
- **Display modes:**
  - **Plain** never shows a decibel: signal bars and a reason in plain English ("the hill between you
    blocks the signal");
  - **Operator** shows SNR and margin, with band names such as "20 m";
  - **Engineer** shows the full link budget, line by line.

  The reason is the same in every mode; only the depth changes.
- **Gizmos and refusals:** every command says what it did; a disabled gizmo says why; a building's inspect
  text names the one thing it waits for (power, an antenna, a clear sky).
- **Descriptions** of radios and antennas give real, accurate specifications in a form a colonist would
  read. A description never hides a hazard or promises something the code doesn't do.
- Text a player reads in play stays in the game world (owner, 5 November 2026): no mod names, signals or settings in descriptions,
  tooltips, job reports, refusals or messages; they describe what is happening to the colonist and what to do about it. The mod
  settings window, dev actions and the load line may name them.
- **Player text never lives in C#.** What code shows comes from `Languages/English/Keyed`, with keys prefixed `Phobos` and
  complete messages with named placeholders (`{COUNT}`, never `{0}`: `check-mod-layout.py` refuses numbered ones). A Def's own
  labels and descriptions stay in its XML, for translators to override with `DefInjected`.
- **Creative text written by Claude** (contact stories, faction voices, letters) is labelled
  agent-written in the changelog, and held for the owner's review.

## Checking the texts (5 Dec 2026)

The owner asked for every translatable text to be checked "for their accuracy, notability, etc." The kit's `words` asks three things of each
text: **is it true, is it worth saying, and is it plain?** It shows the code beside the text and keeps the answers
([how](https://github.com/phobos-dthorga/phobos-modkit/blob/main/docs/words.md)). What the first look found, so that new texts avoid it:

- **Our own notes in a player's text**: "(authored)", "(approximate)", a version number. "About" is enough for a player; the label goes in a
  comment beside the figure. `config/words.json` now lists these as words to avoid.
- **A quoted choice that is called something else**: quote the game's words as the game writes them.
- **Texts left behind** when a refusal became a warning: take the text out in the commit that stops asking for it.

## Vehicle tabs (8 Nov 2026)

The vehicle systems' two inspector tabs follow the display mode like everything else. **Dashboard** is for every mode: gauges,
warning lights, the waiting line and the switches, with no figure a Plain-mode player must read (figures appear on the gauges only
in Operator and Engineer). **Systems** is the Engineer's view and is hidden in Plain mode: every figure and stage, every part's
health, the engine's gear and speed in Operator, and in Engineer the graphs, the flows an hour, kilowatts, mass and the hover
margin. The reason for anything is the same in both tabs; only the depth differs. **Health** (0.26.0) is for every mode, laid out
like a colonist's: Plain shows bars and the game's own words (good, worn, poor, failing); Operator adds percentages and armour;
Engineer adds the figures behind each stat.

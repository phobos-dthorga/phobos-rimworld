# D'thorga world line example mod

A small, complete RimWorld 1.7 mod that lays a line of its own across the world map with D'thorga Framework (also spelt dthorga), for
you to copy and rename: a bell wire between your homes. [World lines: a line of your own](../../docs/modding/world-lines.md) walks
through every part of it, and its examples are taken from these files.

## Read this first (gotchas)

- **Needs D'thorga Framework 0.853.0 or later**, loaded before it. That brings Harmony.
- **Build the code before you start the game**: in `Source`, run `dotnet build -p:DthorgaMods="<your Mods folder>"`. You need the .NET
  10 SDK. Without the built assembly the game says in red that it cannot find the class.
- **Rename before you publish**: the `packageId` first, then the `DthorgaLineExample` prefix everywhere, the namespace too. Never
  change either once players have your mod in a save: it holds the names of both Defs.
- **Never ship our DLL with your mod.** The project file leaves it out already.
- **Taking it out of a save**: every bell wire is gone, and the log names the missing Defs once. Nothing else changes. Try it on a
  throwaway colony first.

## What it shows

| File | What it is |
| --- | --- |
| `Defs/BellWire.xml` | **The line and what it is laid with**: work, wear, enemies, where it may go, its colour and its cost |
| `Source/BellWireWorker.cs` | **What it does**: the bell at one home when another is attacked, and a figure on the line's card |
| `Languages/English/Keyed/DthorgaLineExample.xml` | The words the code shows, and two in place of the kit's own |

It has no pictures of its own, so it shows the Framework's. Every figure is an example.

## Try it

1. **Copy the `DthorgaLineExample` folder** into the game's `Mods` folder (where `RimWorld.exe` is; on Steam, `steamapps\common\RimWorld\Mods`).
2. **Build it**, as above.
3. **Enable it after D'thorga Framework.**
4. **Turn on Development mode** (Options), load a throwaway colony, and read the log for red lines that name `DthorgaLineExample`.

## What to look for in game

- **Select your home on the world map** and press **Plan new bell wire**. Without Electricity it is grey and says so. Click a tile, read
  what the route takes, and plan it: a dashed blue strip shows the way.
- **A caravan with steel and wood** has **Lay the planned bell wire**. To skip the work, use the dev action **World lines: finish every
  planned line and mend every fallen one, but power lines**.
- **Its window** opens with **Bell wire: all of it**, once some is planned.
- **The dev action World lines: bring down a stretch, but no power line** breaks a tile: a letter, an alert, and a red strip.
- **With two homes joined**, a raid on one rings the bell at the other within an hour.

## Where next

- [World lines: a line of your own](../../docs/modding/world-lines.md), and [what you can rely on](../../docs/modding/stability.md).
- The reference site, with every field of every class: <https://phobos-dthorga.github.io/phobos-rimworld/>.

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights
reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

# D'thorga machine example mod

A small, complete RimWorld 1.7 mod with a generator that runs on D'thorga Framework's machine model (also spelt dthorga), for you to copy
and rename. It has no code. [Machines](../../docs/modding/machines.md) walks through it, and its examples are taken from these files.

## Read this first (gotchas)

- **Needs D'thorga Framework 0.863.0 or later**, loaded before it. That brings Harmony.
- **There is nothing to build.** Copy, rename and play.
- **Rename before you publish**: the `packageId` first, then the `DthorgaMachineExample` prefix everywhere, and the three readings' names.
  Never change them once players have your mod in a save.
- **Taking it out of a save** removes the generators, as with any mod's buildings. Try it on a throwaway colony first.
- **Its wear follows the player's settings**: with **Parts of working machines wear** off, the filter and the engine stay as new.

## What it shows

| File | What it is |
| --- | --- |
| `Defs/Generator.xml` | **The building**: the game's chemfuel generator with the Framework's power, heat and machine comps |
| `Defs/EngineSystem.xml` | **What it does**: a filter that clogs, an engine that wears, its temperature, and the builders' two services |
| `Languages/English/Keyed/DthorgaMachineExample.xml` | The message when the engine seizes |

It has no pictures of its own, so it shows the game's generator. Every figure is an example.

## Try it

1. **Copy the `DthorgaMachineExample` folder** into the game's `Mods` folder (where `RimWorld.exe` is; on Steam, `steamapps\common\RimWorld\Mods`).
2. **Enable it after D'thorga Framework**, and restart the game.
3. **Turn on Development mode** (Options), load a throwaway colony, and read the log for red lines that name `DthorgaMachineExample`.

## What to look for in game

- **Build an example generator** (Power), fuel it and join something to it. Its pane gives its watts, how much is used, and its fuel a day.
- **Its Machine tab** shows the filter, the engine's wear and its temperature, with graphs that grow each hour.
- **With dev mode on, select it and use "Machines: set a reading of the selected machine..."**. Put the filter at 75%: it gives 850 W, and a
  builder comes to clean it. Put the engine's wear at 100%: it stops, a message says so, and a builder brings steel and a component.
- **In a room above 40 °C at full load**, the engine runs hot and wears faster.

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights
reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

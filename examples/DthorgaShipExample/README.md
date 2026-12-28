# D'thorga ship example mod

A small, complete RimWorld 1.7 mod with a barge that is built stage by stage in a dry dock, and a small dock to build it in, on D'thorga
Framework (also spelt dthorga), for you to copy and rename. It has no code. [Ships in a dock](../../docs/modding/ships-in-a-dock.md) walks
through it, and its examples are taken from these files.

## Read this first (gotchas)

- **Needs Vehicle Framework, D'thorga Framework 0.945.1 or later and D'thorga Vehicles 0.182.0 or later**, loaded before it.
- **There is nothing to build.** Copy, rename and play.
- **Rename before you publish**: the `packageId` first, then the `DthorgaShipExample` prefix everywhere. Never change them once players have your
  mod in a save.
- **Taking it out of a save** removes the barges, their frames and the small gates, as with any mod's things. **Drain a small dock first**: its water
  is D'thorga Vehicles' and would stay with no gate to pump it out. Try it on a throwaway colony.

## What it shows

| File | What it is |
| --- | --- |
| `Defs/BargeFrame.xml` | **The frame**: the barge's first two stages, on the dock floor, with a picture for the first |
| `Defs/Barge.xml` | **The ship**: an ordinary boat that names its frame, with a last stage of its own, and its blueprint off the build menu |
| `Defs/SmallDock.xml` | **A dock of your own**: a gate five cells wide with its pumps built in |

It has no pictures of its own, so it shows D'thorga Vehicles' flatbed trailer and dock gate. Every figure is an example.

## Try it

1. **Copy the `DthorgaShipExample` folder** into the game's `Mods` folder (where `RimWorld.exe` is; on Steam, `steamapps\common\RimWorld\Mods`).
2. **Enable it after D'thorga Vehicles**, and restart the game.
3. **Turn on Development mode** (Options), load a throwaway colony by the sea, and read the log for red lines that name `DthorgaShipExample`.

## What to look for in game

- **Build a small dock**: dig a basin 5 cells wide and 10 long at the shore, lay dock floor over it, wall both sides and the head, and build the
  example small dock gate at its seaward end. Give it power.
- **Select the gate and press Lay down: example barge.** Its tooltip lists three stages. The frame lies right behind the gate.
- **Build the first stage**, or press **DEV: Finish this stage**. Its picture takes the place of the game's frame look.
- **Build the second.** The frame turns into the barge, and the gate won't open until the barge's own last stage is done.
- **Do the last stage, load chemfuel and put a crew aboard, then open the gate.** Nobody can wade out to it once the dock is flooded. The barge floats, and sails.
- **With D'thorga Submarines installed**, this gate's button for the strategic submarine is grey: the dock is too small for her. In D'thorga Vehicles' large
  dock both can be built, one at a time.

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights
reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

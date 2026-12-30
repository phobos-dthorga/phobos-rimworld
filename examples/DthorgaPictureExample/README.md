# D'thorga picture example mod

A small, complete RimWorld 1.7 mod with a kiln twelve cells long whose picture is laid out from small parts by D'thorga Framework (also spelt
dthorga), for you to copy and rename. It has no code. [Picture layouts](../../docs/modding/picture-layouts.md) walks through it, and its
examples are taken from these files.

## Read this first (gotchas)

- **Needs D'thorga Framework 0.1015.0 or later**, loaded before it. That brings Harmony.
- **There is nothing to build.** Copy, rename and play.
- **Rename before you publish**: the `packageId` first, then the `DthorgaPictureExample` prefix everywhere, the texture folder too.
  Never change them once players have your mod in a save.
- **Taking it out of a save** removes the kilns, as with any mod's buildings. Try it on a throwaway colony first.
- **Its pictures are plain test parts**, drawn by a script with a letter on each. Draw your own.

## What it shows

| File | What it is |
| --- | --- |
| `Defs/Kiln.xml` | **The building and its layout**: eight parts in fourteen places, a fire that shows with the power, and a chimney to fit |
| `Defs/KilnFrame.xml` | **The same kiln built in stages**, showing the same layout piece by piece |
| `Textures/DthorgaPictureExample/KilnParts.png` | The sheet: every part once |
| `Textures/DthorgaPictureExample/KilnWhole.png` | One picture of the whole, for the blueprint and the icon |

## Try it

1. **Copy the `DthorgaPictureExample` folder** into the game's `Mods` folder (where `RimWorld.exe` is; on Steam, `steamapps\common\RimWorld\Mods`).
2. **Enable it after D'thorga Framework**, and restart the game.
3. **Turn on Development mode** (Options), load a throwaway colony, and read the log for red lines that name `DthorgaPictureExample`.

## What to look for in game

- **Build the example kiln** (Misc). It is one long kiln: five lengths marked S, three tyres marked T over them, a pier under each.
- **Give it power, then switch it off.** The mouth of the hood is lit (L) while it has power, and dark (C) without.
- **Fit the example chimney** from its Upgrades button. The window shows it before you order it, and the map once it is fitted.
- **Build "example kiln, built in stages"** (Misc). First three piers stand, then the shell and tyres, then both ends, and it is the kiln.

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights
reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

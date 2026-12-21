# D'thorga UI kit example mod

A small, complete RimWorld 1.7 mod whose page is drawn with the UI kit of D'thorga Framework (also spelt dthorga), for you to copy and
rename. [The D'thorga UI kit](../../docs/modding/ui-kit.md) walks through every part of it, and its
examples are taken from these files.

## Read this first (gotchas)

- **Needs D'thorga Framework 0.844.0 or later** (0.475.0 without its Map view), loaded before it. That brings Harmony.
- **Build the code before you start the game**: in `Source`, run `dotnet build -p:DthorgaMods="<your Mods folder>"`. You need the .NET
  10 SDK. Without the built assembly the game says in red that it cannot find the window class.
- **Rename before you publish**: the `packageId` first, then the `DthorgaUiExample` prefix everywhere, the namespace too.
- **Never ship our DLL with your mod.** The project file leaves it out already.
- **Taking it out of a save**: its button simply goes. Nothing of it is saved.

## What it shows

| File | What it is |
| --- | --- |
| `Defs/MainButtons.xml` | **A button on the bottom bar** that opens the roster |
| `Source/MainTabWindow_Roster.cs` | **The roster**, a `KitMainTab`: a title, a quiet line, a strip of views, a section bar, rows in a scroll view, a pill, an edge, a **Look** button refused with its reason beside it, and a flat map (`KitMap`) with one mark |
| `Source/Dialog_RosterNote.cs` | **A note about one person**, a `KitDialog`: its title clear of the close X, a quiet line, an empty line, a thin bar |
| `Languages/English/Keyed/DthorgaUiExample.xml` | Every word the page shows |

## Try it

1. **Copy the `DthorgaUiExample` folder** into the game's `Mods` folder (where `RimWorld.exe` is; on Steam, `steamapps\common\RimWorld\Mods`).
2. **Build it**, as above.
3. **Enable it after D'thorga Framework.**
4. **Turn on Development mode** (Options), load a throwaway colony, and read the log for red lines that name `DthorgaUiExample`.

## What to look for in game

- **A Roster button on the bottom bar.** Its page lists the colony's people, every other row shaded, the selected one lit, and a
  coloured edge on anyone who needs tending. **Everyone** and **Hurt** switch the list, and the choice is kept until the game closes.
- **Map** shows the country round the colony, painted within a second or so, with the colony marked. Drag it, turn the wheel over it, or
  press **Fit**; a click on the mark goes to it on the world map.
- **Look** moves the camera to the person and selects them. For someone away in a caravan it is greyed out, with **Away from the
  colony's maps** beside it.
- **Pressing a name** opens a note that pauses the game, with their age and a bar for their mood; a click outside closes it.

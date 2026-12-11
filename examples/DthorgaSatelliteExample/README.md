# D'thorga satellite kit example mod

A small, complete RimWorld 1.7 mod that puts a beacon in orbit with the satellite kit of D'thorga Framework (also spelt dthorga), for
you to copy and rename. It needs no radio: that is its point. [The D'thorga satellite kit](../../docs/modding/satellite-kit.md) walks
through every part of it, and its examples are taken from these files.

## Read this first (gotchas)

- **Needs D'thorga Framework 0.607.0 or later**, loaded before it. That brings Harmony.
- **Build the code before you start the game**: in `Source`, run `dotnet build -p:DthorgaMods="<your Mods folder>"`. You need the .NET
  10 SDK. Without the built assembly the game says in red that it cannot find the beacon's classes.
- **Rename before you publish**: the `packageId` first, then the `DthorgaSatelliteExample` prefix everywhere, the namespace too.
  **Never rename a class once a save holds one**: a beacon in orbit is saved under its class's full name.
- **Never ship our DLL with your mod.** The project file leaves it out already.
- **Taking it out of a save** loses any beacon in orbit and any pad, with a line in the log for each; nothing else is touched.
- **The kit's names may still change** until the stability page promises them ([stability](../../docs/modding/stability.md)).

## What it shows

| File | What it is |
| --- | --- |
| `Defs/Beacon.xml` | **The beacon**, an item made at a machining table whose payload extension names its kind, and **the beacon pad**, loaded with it as its fuel |
| `Defs/Orbit.xml` | **The beacon's kind** (how high, its colour on the planner) and **its world object**, with one part |
| `Source/WorldObject_Beacon.cs` | **The beacon in orbit**, on the kit's base: its kind, height and lap |
| `Source/WorldObjectComp_BeaconMark.cs` | **Its part**: a ring round the ground beneath it while selected, and a line naming that ground |
| `Source/CompBeaconPad.cs` | **The pad's Launch button**, on the kit's launcher part |
| `Languages/English/Keyed/DthorgaSatelliteExample.xml` | Every word it shows |

## Try it

1. **Copy the `DthorgaSatelliteExample` folder** into the game's `Mods` folder (where `RimWorld.exe` is; on Steam,
   `steamapps\common\RimWorld\Mods`).
2. **Build it**, as above.
3. **Enable it after D'thorga Framework.**
4. **Turn on Development mode** (Options), load a throwaway colony, and read the log for red lines that name `DthorgaSatelliteExample`.

## What to look for in game

- **A beacon pad under Misc** in the Architect menu, and an **orbital beacon** bill at a machining table.
- **Colonists load a beacon into the pad** as they would fuel. Until then, **Launch beacon** is greyed out, with the reason.
- **Launch beacon** spends it, smoke rises from the pad, and a message points at the beacon on the world map. With a roof over the pad,
  the button says so instead.
- **On the world map the beacon circles the planet**, about a lap every 95 minutes of game time. Selected, it rings the ground beneath it
  and names it in its pane.
- **With D'thorga Radio Framework also loaded**, its satellite planner draws the beacon's track and footprint on its globe in the
  beacon's own gold. It shows in no cover or launch window, because the beacon gives no sky to work its passes out by.

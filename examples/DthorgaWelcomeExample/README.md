# D'thorga welcome example mod

A small, complete RimWorld 1.7 mod that meets its players through the welcome kit of D'thorga Framework (also spelt dthorga), for you
to copy and rename: news made from its changelog, a card and a question in the setup wizard, and two steps in a new colony's
first-steps letter. [The D'thorga welcome kit](../../docs/modding/welcome-kit.md) walks through it, and its examples are taken from
these files.

## Read this first (gotchas)

- **Needs D'thorga Framework 0.683.0 or later**, loaded before it.
- **Build the code before you start the game**: in `Source`, run `dotnet build -p:DthorgaMods="<your Mods folder>"`. You need the .NET
  10 SDK. The code is only the question's setting and the greeting; everything else is XML. Without the built assembly the wizard
  leaves the question out.
- **Never edit `Defs/News.xml` by hand.** It is made from `CHANGELOG.md` by `dthorga-welcome.py`: change the changelog, then make it
  again (below).
- **Rename before you publish**: the `packageId` first, then the `DthorgaWelcomeExample` prefix everywhere, the namespace and the
  setting's name (`welcomeExample.greeting`) too. Players' read news and answers are kept by those names, so **a renamed piece of
  news shows again, and a renamed question is asked again**.
- **Never ship our DLL with your mod.** The project file leaves it out already.
- **No donation or shop links**: Ludeon's EULA forbids calls to action of any kind in a mod.
- **Safe to add to and take out of a save at any time.** News and answers are kept in D'thorga Framework's settings, the greeting
  saves nothing, and the first-steps letter simply leaves its steps out.

## What it shows

| File | What it is |
| --- | --- |
| `CHANGELOG.md` | **Two versions, in Keep a Changelog's form**: the news is made from it, with a For modders line for that tab |
| `Defs/News.xml` | **The news, made by the script**: version 1.1.0's page and version 1.0.0's |
| `Defs/Card.xml` | **Its card in the setup wizard**, with two features written by hand |
| `Defs/Question.xml` | **One question**, asked in the setup wizard and again when a new colony starts |
| `Defs/FirstSteps.xml` | **Two steps for the first-steps letter**, naming a campfire and electricity by their Defs |
| `Source/WelcomeExampleMod.cs` | **The question's setting**, registered for the wizard and shown in the mod's settings window |
| `Source/GameComponent_Greeting.cs` | **The greeting** the setting turns on and off |
| `Languages/English/Keyed/DthorgaWelcomeExample.xml` | Every word the code shows |

## Make the news again

1. **Download [`dthorga-welcome.py`](https://phobos-dthorga.github.io/phobos-rimworld/dthorga-welcome.py)** from the reference site:
   one file, rebuilt from the kit on every change. It needs **Python 3.10 or newer** and nothing else.
2. **In this folder, run**:

   ```text
   python dthorga-welcome.py news --changelog CHANGELOG.md --prefix DthorgaWelcomeExample_News --out Defs/News.xml
   ```

3. **Add `--check`** to the same line in your build script: it writes nothing, and fails when the news is out of date.

## Try it

1. **Copy the `DthorgaWelcomeExample` folder** into the game's `Mods` folder (where `RimWorld.exe` is; on Steam,
   `steamapps\common\RimWorld\Mods`), and **build it** (above).
2. **Enable it after D'thorga Framework**, and restart the game.
3. **Turn on Development mode** (Options), and read the log for red lines that name `DthorgaWelcomeExample`.

## What to look for in game

- **On the main menu, version 1.1.0's news opens by itself**: "Your colonists are greeted when a new colony lands", its Added and
  Changed sections, and a **For modders** tab with the setting's name.
- **Open the setup wizard** (D'thorga Framework's settings, **Setup and introduction**): the example's card lists **A greeting** and **Two
  first steps** under "In a new colony", and the Basics step asks **Should your colonists be greeted when a new colony lands?**
- **Start a new colony**: after the storyteller, the D'thorga setup page asks the same question again.
- **Once the colony lands**: the message "The colonists breathe the air of their new home.", and, a couple of hours later, the
  first-steps letter, with "Build a campfire before the first night" and "Research electricity early" among every other mod's steps.
- **Untick the greeting** in the mod's settings, or answer **Off**: a new colony is not greeted.

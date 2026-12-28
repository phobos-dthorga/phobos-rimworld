# D'thorga mail example mod

A small, complete RimWorld 1.7 mod that adds to the mail of D'thorga Radio Framework (also spelt dthorga), for you to copy and
rename. One half is XML only, and the other has a little C#. [Mail and data for
modders](../../docs/modding/mail-and-data.md) explains every part of it, and its examples are taken from these files.

## Read this first (gotchas)

- **Needs D'thorga Radio Framework**, loaded before it. That brings D'thorga Framework, Vanilla Expanded Framework and Harmony.
- **Build the code before you start the game**: in `Source`, run `dotnet build -p:DthorgaMods="<your Mods folder>"`. You need the .NET
  10 SDK. Without the built assembly the game says in red that it cannot find the classes.
- **Want no code?** Copy `About` with `Defs/Friends_NoCode.xml`, `Defs/Paper_NoCode.xml`, `Defs/LongAffair_NoCode.xml` or `Defs/Notice_NoCode.xml` alone. None needs the rest.
- **Rename before you publish**: the `packageId` first, then the `DthorgaMailExample` prefix everywhere, the namespace too. Never change
  either once players have your mod in a save.
- **Never ship our two DLLs with your mod.** The project file leaves them out already.
- **Taking it out of a save**: its friends by letter end, and letters already in the inbox lose their buttons. Try it
  on a throwaway colony first.

## What it shows

| File | What it is | Code? |
| --- | --- | --- |
| `Defs/Friends_NoCode.xml` | **A kind of friends by letter**, with its own words, figures and subjects. It gets a switch in the settings by itself | No |
| `Defs/Friends_WithWorker.xml`, `Source/FellowBelievers.cs` | **Another, which chooses who may write to whom**: people of one belief (needs Ideology to do anything) | 10 lines |
| `Defs/Button.xml`, `Source/ReadItOut.cs` | **A button under letters that are ours**: "Read it out", with a mood for everybody at home | 15 lines |
| `Source/MyMailLists.cs` | **An order and a filter** for the list of towns in the mail window | 15 lines |
| `Defs/Paper_NoCode.xml` | **A joint research paper of its own**, an outline written early in a project | No |
| `Defs/LongAffair_NoCode.xml` | **A letter that comes to something a year later**: a bet that the colony won't last, and what became of it | No |
| `Defs/Notice_NoCode.xml` | **Two notices for the towns' boards**: a small one that claims nothing, and one that hangs only in a town having a bad season | No |
| `Defs/WorldLetter.xml`, `Source/LostMule.cs` | **A letter towns write of their own accord**, with two answers, goodwill, and a second letter with food in it | 40 lines |

Every figure is an example.

## Try it

1. **Copy the `DthorgaMailExample` folder** into the game's `Mods` folder (where `RimWorld.exe` is; on Steam, `steamapps\common\RimWorld\Mods`).
2. **Build it**, as above.
3. **Enable it after D'thorga Radio Framework.**
4. **Turn on Development mode** (Options), load a throwaway colony with a radio station, and read the log for red lines that name
   `DthorgaMailExample`.

## What to look for in game

- **Settings**: D'thorga Radio Framework's settings, under **Mail**, have **People watch the sky by letter** and **Believers write to each
  other**.
- **The button**: open a letter home, or one from a friend by letter. **Read it out** stands beside its own buttons. Pressed, it is greyed
  out for a day and says why.
- **The list**: in the mail window, **Write**. The order button has **Farthest**, and the filter has **Their means**.
- **The letter**: the dev action **Mail: one of everything the world writes** has the lost mule among the rest. Answer it, and **Mail: what
  comes of the world's letters, now** brings the second one.

- **The bet**: it is among those letters too. Let it come, then use **Mail: what waits comes true now**, and the second one is on its way.
- **The notices**: the mail window's **Board** tab. The dev action **Mail: log the towns' boards** writes every notice into the log with its Def's name.
- **The paper**: the dev action **Joint research: make sample papers** puts one of every kind on a few projects where you click, the outline among them.

## Where next

- [Mail and data for modders](../../docs/modding/mail-and-data.md): every list, folder, kind of letter, tape and screen.
- [D'thorga Radio Framework for modders](../../docs/modding/radio-framework.md), and [what you can rely on](../../docs/modding/stability.md).
- The reference site, with every field of every class: <https://phobos-dthorga.github.io/phobos-rimworld/>.

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights
reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

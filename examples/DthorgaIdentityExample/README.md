# D'thorga identity example mod

A small, complete RimWorld 1.7 mod that adds two cards to the Identity tab of D'thorga Framework (also spelt dthorga), for you to copy
and rename. **Not yet tested in game.** [Identity cards: adding a card of your own](../../docs/modding/identity-cards.md) walks
through every part of it, and its examples are taken from these files.

## Read this first (gotchas)

- **Needs D'thorga Framework**, loaded before it. That brings Harmony.
- **Build the code before you start the game**: in `Source`, run `dotnet build -p:DthorgaMods="<your Mods folder>"`. You need the .NET
  10 SDK. Without the built assembly the game says in red that it cannot find the classes.
- **Rename before you publish**: the `packageId` first, then the `DthorgaIdentityExample` prefix everywhere, the namespace too. Never
  change either once players have your mod in a save.
- **Never ship our DLL with your mod.** The project file leaves it out already.
- **Taking it out of a save**: its cards simply stop showing. Nothing of it is saved. Not yet tested, so try it on a throwaway colony.

## What it shows

| File | What it is |
| --- | --- |
| `Defs/Cards.xml` | **Two kinds of card**: one only the colony's own people carry, one any stranger may |
| `Source/GuildCardWorker.cs` | **A crafters' guild card** on the usual landscape front, with an empty sleeve until crafting 10 |
| `Source/TravelPassWorker.cs` | **A travel pass** strangers carry from their faction: a front of its own, a mark, and a message when it is first found |
| `Languages/English/Keyed/DthorgaIdentityExample.xml` | Every word the cards show |

Every figure is an example.

## Try it

1. **Copy the `DthorgaIdentityExample` folder** into the game's `Mods` folder (where `RimWorld.exe` is; on Steam, `steamapps\common\RimWorld\Mods`).
2. **Build it**, as above.
3. **Enable it after D'thorga Framework.**
4. **Turn on Development mode** (Options), load a throwaway colony, and read the log for red lines that name `DthorgaIdentityExample`.

## What to look for in game

- **A colonist's Identity tab** has a **guild card** after the identity card: an empty sleeve that says how far their crafting has to
  go, or from crafting 10 a card with their home's land on it, gilt from crafting 18.
- **A stranger's Identity tab**, once a colonist has looked through their things (or the dev action **Identity: read selected strangers
  now**), has a **travel pass**: a band of their faction's colour on perforated paper, with the faction's icon. A message says it was
  found, once for each stranger.

## Where next

- [Identity cards: adding a card of your own](../../docs/modding/identity-cards.md), and [what you can rely on](../../docs/modding/stability.md).
- The reference site, with every field of every class: <https://phobos-dthorga.github.io/phobos-rimworld/>.

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights
reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

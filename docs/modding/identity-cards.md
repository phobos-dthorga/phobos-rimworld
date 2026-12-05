# Identity cards: adding a card of your own

**Every person in RimWorld gets an Identity tab from D'thorga Framework (from 0.472.0): a row of cards, each a picture on the front and lines
of words on the back.** Your mod can add a kind of card with one Def and a small class, without D'thorga Radio Framework and without touching
the tab. The design is [docs/development/identity-cards.md](../development/identity-cards.md). [Back to the modders' guides](README.md).

## Read this first (gotchas)

- **Your mod needs D'thorga Framework** (load it after the Framework) and a reference to `PhobosFramework.dll` with `Private=false`.
- **Your worker only reads.** It is asked for cards whenever the tab gathers them (at most once a game hour while it is open, or when
  something changes); it must never change the game while it is asked. Do things in `FirstRead` only.
- **It is asked safely**: a worker that throws is named once in the log with your mod and rests until a save is loaded again; the rest of
  the tab goes on.
- **A stranger's cards show only once a colonist has looked through their things.** Set `strangersToo` to `false` for a card only the
  colony's own people carry.
- **Pictures are kept by `Key` for the whole session**, at most 48 of them. Make the key unique to the card and to anything its front
  shows (the person's ID number and a callsign, say), so a changed card is painted again.

## The Def

```xml
<Phobos.Framework.Identity.PhobosIdentityCardDef>
  <defName>MyMod_GuildCard</defName>
  <label>guild card</label>
  <description>Membership of the crafters' guild.</description>
  <workerClass>MyMod.GuildCardWorker</workerClass>
  <!-- Where it stands in the row: the identity card is 0, the radio licence 10, letters 30. -->
  <order>20</order>
  <!-- Whether a stranger may carry one (true by default). -->
  <strangersToo>false</strangersToo>
</Phobos.Framework.Identity.PhobosIdentityCardDef>
```

`listsOtherCards` (false by default) ends a card's back with a line for every other card: the identity card's own.

## The worker

```csharp
using System.Collections.Generic;
using Phobos.Framework.Identity;
using Verse;

namespace MyMod;

public class GuildCardWorker : PhobosIdentityCardWorker
{
    public override void Cards(Pawn pawn, bool ours, List<IdentityCard> into)
    {
        if (pawn.skills?.GetSkill(SkillDefOf.Crafting).Level is not >= 10) return;   // nothing to say: no card
        var card = new IdentityCard
        {
            Key = "guild:" + pawn.thingIDNumber,
            Title = Def.LabelCap,
            Headline = pawn.LabelShortCap,
            Subline = "MyMod_GuildMaster".Translate(),
            Seed = pawn.thingIDNumber,
            Tile = pawn.Tile,                 // the usual front: the land at this tile
            IssuedAt = -1,                    // ticks since the world began, or -1
        };
        card.Back.Add(new IdentityLine("MyMod_Rank".Translate(), "MyMod_Master".Translate()));
        into.Add(card);
    }
}
```

- **`Cards(pawn, ours, into)`** adds none, one or several cards. `ours` is whether the person is the colony's own.
- **An empty sleeve**: set `Empty = true` and say why in `Subline` ("no licence yet"). Use it only where an empty slot says something.
- **The front**: by default `Paint` draws the land at `Tile`, seeded by `Seed`, under the sky at the hour of `Tick`, framed on the paper of
  `Tech` (`Gilt` for a gold edge), tinted by `Tint`. Override `Paint(IdentityCard card)` to draw your own: return
  `CardLandscape.Width` by `CardLandscape.Height` (256 by 176) colours, bottom row first. `CardLandscape` has `Pixels`, `Tint`, `Border`
  and `Perforate` to start from, and `CardArtRule` the game-free ridges, skies, stocks and signatures.
- **Marks**: add an `IdentityMark(icon, colour, tip)` to `Marks` for a small icon on the front's top right.
- **`FirstRead(pawn, reader)`** is called once for each stranger, when a colonist first looks through their things: write a log line or
  send a letter there. Never for the colony's own.
- **`IdentityCards.Changed()`** tells an open tab to gather again, when something your card reads has changed.

## What else is open

| Member | What it is |
| --- | --- |
| `IdentityCards.Readable(pawn)`, `Ours`, `Searched` | Whether a person's cards may be read, are the colony's own, or have been looked through |
| `IdentityCards.For(pawn)` | Their cards as the tab shows them (the service's own list: read it and let it go) |
| `IdentityCards.Search(pawn, reader)` | Marks a stranger looked through, as a colonist's job does at its end |
| `IdentityCards.DateAt(ticks, tile)` | A day as the game writes it, by the calendar at a place |
| `IdentityCardWorker.HomeOf(pawn, ours)` | The tile a person comes from, as the identity card draws it |
| `CardPictures` | A small cache of pictures by key, the oldest let go, for your own windows |
| `Correspondences.Past` | The last 100 correspondences that ended, by ID numbers and names, as the letters card reads them |

These are listed with the other promises on the [stability page](stability.md).

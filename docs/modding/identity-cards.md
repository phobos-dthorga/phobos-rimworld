# Identity cards: adding a card of your own

**Every person in RimWorld gets an Identity tab from D'thorga Framework (from 0.472.0): a row of cards, each a picture on the front and lines
of words on the back.** Your mod can add a kind of card with one Def and a small class, without D'thorga Radio Framework and without touching
the tab. This guide goes from nothing to two cards of your own, following the example mod
[`examples/DthorgaIdentityExample`](../../examples/DthorgaIdentityExample/README.md): copy it, rename it, build it, and see it in the tab.
Every example below is taken word for word from its files. The design is
[docs/development/archive/identity-cards.md](../development/archive/identity-cards.md). [Back to the modders' guides](README.md).

## Read this first (gotchas)

- **The tab shows by itself once your card is loaded** (from 0.889.0). With no mod adding cards it stays hidden until the game holds something for it.
- **Your mod needs D'thorga Framework** (load it after the Framework) and a reference to `PhobosFramework.dll` with `Private=false`.
  **Never ship our DLL with your mod**: the example's project leaves it out already.
- **A card needs a little C#.** You need the .NET 10 SDK to build it. Without the built assembly the game says in red that it cannot find
  your worker class.
- **Your worker only reads.** It is asked for cards whenever the tab gathers them (at most once a game hour while it is open, or when
  something changes); it must never change the game while it is asked. Do things in `FirstRead` only.
- **It is asked safely**: a worker that throws is named once in the log with your mod and rests until a save is loaded again; the rest of
  the tab goes on.
- **A stranger's cards show only once a colonist has looked through their things.** Set `strangersToo` to `false` for a card only the
  colony's own people carry.
- **Pictures are kept by `Key` for the whole session**, at most 48 of them. Start the key with your mod's name, and make it unique to the
  card and to anything its front shows (the person's ID number and a callsign, say), so a changed card is painted again.
- **A card can be kept in somebody's personal effects** (Framework 0.473.0), after their body is gone, and painted again from its plain
  fields alone: **`Data` is not kept**, so your `Paint` must work without it. A mark is kept by its `Source` Def (an `IdentityMark` with
  `Source = someDef`, whose `Icon` it shows); a mark without one is dropped.
- **Rename before you publish**: the `packageId` first, then the `DthorgaIdentityExample` prefix everywhere, the namespace too. Never
  change either once players have your mod in a save.

## 1. Copy the example

Copy the whole `examples/DthorgaIdentityExample` folder into the game's `Mods` folder (on Steam, `steamapps\common\RimWorld\Mods`). Its
layout:

```text
DthorgaIdentityExample/
  About/About.xml                              who the mod is, what it needs, its load order
  Defs/Cards.xml                               the two kinds of card
  Languages/English/Keyed/
    DthorgaIdentityExample.xml                 every word the cards show
  Source/
    DthorgaIdentityExample.csproj              builds the code into 1.7/Assemblies
    GuildCardWorker.cs                         a card on the usual front
    TravelPassWorker.cs                        a card with a front of its own
```

## 2. Depend on D'thorga Framework

In `About/About.xml`, list the Framework and load after it. It brings Harmony as its own dependency.

<!-- from examples/DthorgaIdentityExample/About/About.xml -->
```xml
<modDependencies>
  <li>
    <packageId>PhobosDthorga.Framework</packageId>
    <displayName>D'thorga Framework</displayName>
    <downloadUrl>https://github.com/phobos-dthorga/phobos-rimworld</downloadUrl>
  </li>
</modDependencies>
<loadAfter>
  <li>Ludeon.RimWorld</li>
  <li>PhobosDthorga.Framework</li>
</loadAfter>
```

## 3. Build against the Framework

The project in `Source` references the Framework's assembly where the Framework is installed, and never copies it:

<!-- from examples/DthorgaIdentityExample/Source/DthorgaIdentityExample.csproj -->
```xml
<DthorgaMods Condition="'$(DthorgaMods)' == ''">../../../mods</DthorgaMods>
...
<Reference Include="PhobosFramework" HintPath="$(DthorgaMods)/PhobosFramework/1.7/Assemblies/PhobosFramework.dll" Private="false" />
```

**Build it** in `Source` with `dotnet build -p:DthorgaMods="<the game's Mods folder>"`. The assembly lands in `1.7/Assemblies`, where
the game looks for it. A Workshop copy of the Framework lives in `steamapps\workshop\content\294100\<its item number>` instead: point
`DthorgaMods` at `steamapps\workshop\content\294100`, and change `PhobosFramework` in the `HintPath` to the item number.

## 4. The Def

One `PhobosIdentityCardDef` for each kind of card. Name your worker class in full, namespace included.

<!-- from examples/DthorgaIdentityExample/Defs/Cards.xml -->
```xml
<!-- A card for the colony's own people only: a stranger never carries it. -->
<Phobos.Framework.Identity.PhobosIdentityCardDef>
  <defName>DthorgaIdentityExample_GuildCard</defName>
  <label>guild card</label>
  <description>Membership of the crafters' guild, from crafting 10.</description>
  <workerClass>DthorgaIdentityExample.GuildCardWorker</workerClass>
  <!-- Where it stands in the row: the identity card is 0, the radio licence 10, letters 30. -->
  <order>20</order>
  <strangersToo>false</strangersToo>
</Phobos.Framework.Identity.PhobosIdentityCardDef>

<!-- A card only strangers carry: its worker gives the colony's own people none. -->
<Phobos.Framework.Identity.PhobosIdentityCardDef>
  <defName>DthorgaIdentityExample_TravelPass</defName>
  <label>travel pass</label>
  <description>A pass from the bearer's own faction, letting them travel its roads.</description>
  <workerClass>DthorgaIdentityExample.TravelPassWorker</workerClass>
  <order>40</order>
</Phobos.Framework.Identity.PhobosIdentityCardDef>
```

| Field | Default | What it does |
| --- | --- | --- |
| `workerClass` | (none: no cards) | The class that finds a person's cards of this kind and paints their fronts |
| `order` | 100 | Where its cards stand in the row, the lowest first. Ours go up in tens, so yours can stand between |
| `strangersToo` | true | Whether a person not of the colony can carry it at all |
| `listsOtherCards` | false | Ends the card's back with a line for every other card the person carries: the identity card's own |

## 5. A card on the usual front: the guild card

A worker overrides `Cards(pawn, ours, into)` and adds none, one or several cards to `into`. `ours` is whether the person is the colony's
own. This one gives a colonist a guild card from crafting 10, and an empty sleeve below it:

<!-- from examples/DthorgaIdentityExample/Source/GuildCardWorker.cs -->
```csharp
public class GuildCardWorker : PhobosIdentityCardWorker
{
    const int Joins = 10, Master = 18;

    public override void Cards(Pawn pawn, bool ours, List<IdentityCard> into)
    {
        // Nothing to say, so no card: somebody who can never craft.
        if (pawn.skills?.GetSkill(SkillDefOf.Crafting) is not { TotallyDisabled: false } crafting) return;
        // Unique to this card and this person, and to all its front shows.
        string key = "DthorgaIdentityExample.guild:" + pawn.thingIDNumber;
        if (crafting.Level < Joins)
        {
            // An empty sleeve says how far they still have to go.
            into.Add(new IdentityCard
            {
                Key = key,
                Title = Def.LabelCap,
                Empty = true,
                Subline = "DthorgaIdentityExample_NotYet".Translate(crafting.Level.Named("LEVEL"), Joins.Named("NEEDED")),
            });
            return;
        }
        var card = new IdentityCard
        {
            Key = key,
            Title = Def.LabelCap,
            Headline = pawn.LabelShortCap,
            Subline = "DthorgaIdentityExample_Member".Translate(),
            // The usual front: the land at this tile, seeded by Seed, under the sky at the hour of Tick, on the paper of Tech.
            Seed = pawn.thingIDNumber,
            Tile = IdentityCardWorker.HomeOf(pawn, ours),
            Tick = Find.TickManager.TicksAbs,
            Tech = Faction.OfPlayer.def.techLevel,
            Gilt = crafting.Level >= Master,
            Tint = pawn.story?.favoriteColor?.color,
        };
        card.Back.Add(new IdentityLine("DthorgaIdentityExample_Crafting".Translate(), crafting.Level.ToString()));
        ...
        into.Add(card);
    }
}
```

- **No card at all** when there is nothing to say. **An empty sleeve** (`Empty = true`, with the reason in `Subline`) only where an empty
  slot says something itself, as "no licence yet" does.
- **The front**: `Title` runs along its top edge and names it in the row; `Headline` stands large (a name, a callsign); `Subline` under it.
- **The usual picture** is drawn from `Seed`, `Tile` and `Tick`, framed on the paper of `Tech` (`Gilt` for a gold edge), tinted by `Tint`.
  `IdentityCardWorker.HomeOf(pawn, ours)` gives the tile a person comes from, as the identity card draws it.
- **The back** is a list of `IdentityLine(label, value)`. Set `IssuedAt` (ticks since the world began) for a date the identity card's
  back can name; leave it `-1` for none.

## 6. A front of your own, and the first reading: the travel pass

Override `Paint` to draw the front yourself, and `FirstRead` to do something the first time a colonist reads a stranger's cards:

<!-- from examples/DthorgaIdentityExample/Source/TravelPassWorker.cs -->
```csharp
public override void Cards(Pawn pawn, bool ours, List<IdentityCard> into)
{
    if (ours || pawn.Faction is not { } faction || faction.IsPlayer) return;
    var card = new IdentityCard
    {
        Key = "DthorgaIdentityExample.pass:" + pawn.thingIDNumber,
        Title = Def.LabelCap,
        Headline = pawn.LabelShortCap,
        Subline = "DthorgaIdentityExample_IssuedBy".Translate(faction.Name.Named("FACTION")),
        Tech = faction.def.techLevel,
        Tint = faction.Color,
    };
    // A small icon on the front's top right, with a tip.
    if (faction.def.FactionIcon is { } icon) card.Marks.Add(new IdentityMark(icon, faction.Color, faction.Name));
    ...
}

/// <summary>A front of its own: 256 by 176 colours, bottom row first, painted once for each key and kept.</summary>
public override Color[] Paint(IdentityCard card)
{
    Color colour = card.Tint ?? Color.grey;
    (Color paper, Color ink, Color edge, _) = PaperStock.Of(card.Tech, colour, card.Gilt);
    int width = CardLandscape.Width, height = CardLandscape.Height, band = height / 4;
    var pixels = new Color[width * height];
    for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            pixels[y * width + x] = y < band ? colour : y == band ? ink : paper;
    CardLandscape.Perforate(pixels, edge, 6);
    return pixels;
}

/// <summary>Once for each stranger, when a colonist first looks through their things: the only place a worker may change the game.</summary>
public override void FirstRead(Pawn pawn, Pawn? reader)
{
    if (pawn.Faction is not { } faction || faction.IsPlayer) return;
    Messages.Message("DthorgaIdentityExample_PassFound".Translate(pawn.LabelShort.Named("PERSON"), faction.Name.Named("FACTION")),
        MessageTypeDefOf.NeutralEvent, historical: false);
}
```

- **`Paint(card)`** returns `CardLandscape.Width` by `CardLandscape.Height` (256 by 176) colours, bottom row first. It is called once for
  each `Key`, and the picture kept. Put what it needs on the card (here `Tint` and `Tech`; anything else in `Data`).
- **Painting helpers** (namespace `Phobos.Framework.Interface`): `PaperStock.Of(tech, colour, gilt)` gives a people's paper, ink and edge;
  `CardLandscape` has `Pixels` (the usual landscape), `Tint`, `Border` and `Perforate`; `CardArtRule` (namespace `Phobos.Framework.Rules`)
  has the game-free ridges, skies, stocks and signatures they are drawn with.
- **`Marks`**: an `IdentityMark(icon, colour, tip)` puts a small icon on the front's top right. Give it `{ Source = def }` where the icon
  is a Def's `Icon`, so it is kept with the card in somebody's personal effects.
- **`Mirrored`, `Cracks` and `Muted`** are done to the front after `Paint`, for every kind of card: a copy's papers, a copy's hidden
  fault, a dead person's card kept (Framework 0.473.0).
- **`FirstRead(pawn, reader)`** is called once for each stranger, when a colonist first looks through their things (`reader`, or `null`
  from a dev action): write a log line, send a message or a letter there. Never for the colony's own. A kind with `strangersToo` set to
  `false` is never asked.
- **`IdentityCards.Changed()`** tells an open tab to gather again, when something your card reads has changed outside the game's hour.

## 7. The words

Every word a card shows comes from a Keyed file, so it can be translated:

<!-- from examples/DthorgaIdentityExample/Languages/English/Keyed/DthorgaIdentityExample.xml -->
```xml
<DthorgaIdentityExample_NotYet>Crafting {LEVEL} of {NEEDED}: not yet a member</DthorgaIdentityExample_NotYet>
<DthorgaIdentityExample_Member>Member of the crafters' guild</DthorgaIdentityExample_Member>
...
<DthorgaIdentityExample_PassFound>{PERSON} carried a travel pass from {FACTION}.</DthorgaIdentityExample_PassFound>
```

## 8. See it in game

1. **Enable the example after D'thorga Framework**, turn on **Development mode** (Options), and load a throwaway colony.
2. **Select a colonist and open the Identity tab.** The **guild card** stands after the identity card (and after the radio licence, with
   D'thorga Radio Framework): an empty sleeve that says "Crafting 6 of 10", or, from crafting 10, a card with their home's land on it.
   Raise a colonist's crafting with the dev tools to see the sleeve fill.
3. **Select a visitor, a trader or a prisoner**, or a raider's body, and press **Look through their things** in the tab. Or select the
   stranger and use the dev action **Identity: read selected strangers now**. The message "... carried a travel pass from ..." comes once,
   and the **travel pass** is in their row: a band of their faction's colour on perforated paper.
4. **To try the first reading again**, use **Identity: forget selected strangers were read**.
5. **Read the log** for red lines naming `DthorgaIdentityExample`. A worker that throws is named there once, and its cards are left out.

## What else is open

| Member | What it is |
| --- | --- |
| `IdentityCards.Readable(pawn)`, `Ours`, `Searched` | Whether a person's cards may be read, are the colony's own, or have been looked through |
| `IdentityCards.For(pawn)` | Their cards as the tab shows them (the service's own list: read it and let it go) |
| `IdentityCards.Search(pawn, reader)` | Marks a stranger looked through, as a colonist's job does at its end |
| `IdentityCards.DateAt(ticks, tile)` | A day as the game writes it, by the calendar at a place |
| `IdentityCards.Changed()` | Tells an open tab to gather its cards again |
| `IdentityCardWorker.HomeOf(pawn, ours)` | The tile a person comes from, as the identity card draws it |
| `CardPictures` | A small cache of pictures by key, the oldest let go, for your own windows |
| `Correspondences.Past` | The last 100 correspondences that ended, by ID numbers and names, as the letters card reads them |
| `Keepsakes.Marked(pawn)`, `Toggle`, `KeptAlready` | Whether a person's effects are to be kept, marking them, and whether they were (0.473.0) |
| `PhobosPersonalEffects.Cards` | The cards kept in somebody's effects, made again from their values |
| `Duplicates.IsCopy(pawn)`, `SetOf`, `OwnPapers`, `CopiedAt`, `Fault` | Anomaly's copies: who is one, of whom, and its hidden fault, 0 to 1 |
| `Duplicates.Made` | Raised once for each copy of a person, the tick after: the person copied, then the copy |

These are listed with the other promises on the [stability page](stability.md). Every field of every class is on the reference site:
<https://phobos-dthorga.github.io/phobos-rimworld/>.

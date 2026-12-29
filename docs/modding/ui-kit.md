# The D'thorga UI kit: screens like ours, for your mod

**D'thorga Framework (from 0.475.0) draws every one of our windows, tabs and pages with one kit, and your mod can use it too**: a
window that keeps itself on the screen and never kills the log when something throws, rows shaded as ours are, buttons that say why
they are refused, and one palette. This guide follows the example mod [`examples/DthorgaUiExample`](../../examples/DthorgaUiExample/README.md), a roster on the bottom bar:
copy it, rename it, build it, and see it in the game. Every example below is taken word for word from its files. The design is [docs/development/archive/ui-kit-2026-12-06.md](../development/archive/ui-kit-2026-12-06.md).
[Back to the modders' guides](README.md).

## Read this first (gotchas)

- **Your mod needs D'thorga Framework 0.475.0 or later** (load it after the Framework) and a reference to `PhobosFramework.dll` with
  `Private=false`. **Never ship our DLL with your mod**: the example's project leaves it out already.
- **The kit's names are promised from 0.475.0**: everything in the namespace `Phobos.Framework.Kit` keeps its name and meaning, and
  anything we mark obsolete stays until the next version that raises the first number ([stability](stability.md)).
- **See every piece in the game**: in Development mode, the dev action **Framework: open the UI kit gallery** opens a window with each
  piece drawn as a sample. The gallery's pictures for this guide are taken by the game itself, so **they may lag behind the kit for a
  while**; the gallery in your game is always the kit as it is.
- **Pick the base by what the screen does.** A `KitPanel` stays open while the player plays (a click on the map does not close it); a
  `KitDialog` asks something, so it pauses the game and closes on a click outside, as the game's own dialogs do.
- **Your screen only shows**: read the game and hand the player's choice to one call of your own code. Never change the game from a
  draw method; the kit draws every frame.
- **A drawing fault is caught for you**: the bases run your draw method behind a guard. A throw is logged in full once, under your
  class's full name, and the screen rests for five seconds with a short line in place of its body, then tries again; a screen that
  keeps failing is mentioned again now and then, never every frame.
- **A refused button says why beside it** (`KitButtons.ActInRow`), not only in a tooltip; put every word in your language files.

## The pieces

| Piece | What it is for |
| --- | --- |
| `KitPanel`, `KitDialog` | Windows: a title line clear of the close X (`Title`), a size kept on the screen (`WantedSize`), your `DrawBody` behind the guard |
| `KitTab`, `KitWorldTab` | An inspector tab on the map and on the world map: a height kept above the inspect pane (`Width`, `WantedHeight`), your `DrawTab` behind the guard |
| `KitMainTab` | A page on the bottom bar (`WantedSize`, `DrawBody`) |
| `KitScroll` | A scroll view sized by what was drawn last frame: `Begin`, draw, `End(height)`; `InView` skips rows out of sight |
| `KitRows` | One row look (`Row`, shaded every other row, lit when selected), `SectionBar` (a heading too long for it is cut to fit, its whole text a tooltip, from 0.689.1), `Pill`, `Tag`, `Edge`, meters, `Toggle`, `Switch`, `Tile` |
| `KitButtons` | `ActInRow` and `Act`: a button greyed with its reason when refused; `Reason` draws the words |
| `KitViews` | A strip of views whose choice is remembered per window or per thing until the game closes |
| `KitTiles` | A grid of figure tiles. A tile's `Next` shows what its figure would become (0.910.0) |
| `KitText` | `Title`, `Quiet` (the softer grey) and `Empty` ("nothing here") lines; `Spread`, three labels at the left, middle and right of a line that never run into each other (the middle one takes a second line when they do not fit; `SpreadHeight` says how tall, to keep the room first), a label cut short showing its whole text as a tooltip (Framework 0.689.1) |
| `KitColours` | The palette: `Quiet`, `Dim`, `Good`, `Caution`, `Bad`, and `Planned` for what is ordered or only pointed at (0.910.0) |
| `KitIcons` | Picture lookups that show our mark, never the game's red X, when a file is missing |
| `KitGuard` | The guard the bases use, for a screen of another kind |
| `KitSteps` | A list of steps down the side of a window: those done, the one you are on lit, those to come; a click returns the step chosen (Framework 0.571.0). With `KitStep`s instead of labels, each shows its answer under its name and green means answered; `BackNext` draws Back and Next at a step's foot, with the reason Next is grey (Framework 0.869.0) |
| `KitKey`, `KitKeyEntry` | What each colour of a picture means: a sample drawn as the picture draws it (a bar, a line or a mark) and its words. `Draw` takes as many lines as it needs; `Line` keeps to one and counts the rest (Framework 0.869.0) |
| `KitTerm`, `KitWording` | One term with its name in each display mode, each a language key; keep a screen's terms in one table and ask it from every text (Framework 0.869.0) |
| `KitTerms`, `KitDefinedTerm` | A term with the one explanation it has: `TipOn` gives a place on the screen its tip, with its name, what it means and what else it is called (Framework 0.873.0) |
| `KitFaces` | The mark of a kind, a shape with a letter in it, so nobody has to tell kinds apart by colour. Give the same `KindMarkFace` to a lane (`KitLane.Face`), a map's mark (`KitGlobeMark.Face`) and the key (`KitKeyEntry.Face`). `KindMarkRule.Settle` gives out shapes and letters that cannot be mistaken for each other (Framework 0.873.0) |
| `KitChoice`, `KitMark` | Answers to a question: `Card`, a card with a title, a line of text, marks such as "recommended" and the game's own radio button, edged in gold when chosen (`HeightOf` sizes it); `Strip`, short answers side by side (`StripHeight`) (Framework 0.571.0); `Card`'s `refused` greys a card that cannot be picked, its reason in the tooltip (0.682.0) |
| `KitRestart` | The one prompt for settings that need a restart: at the main menu it offers to restart now, in a game it says to save first (Framework 0.571.0) |
| `ChoiceLetter_PhobosOffer` | A letter that asks the player something, with the game's own countdown |
| `KitTimeStrip`, `KitSpan` | A time strip: spans of a stretch of time in their colours, the gaps none covers marked, divisions and a line for now; `Covered` and `LongestGap` sum them (the core's `SpanRule`) |
| `KitSpectrum`, `KitSpectrumPanel`, `KitPeak`, `KitBar` | A spectrum strip: a row of panels, each a stretch of frequencies with its signals as glowing peaks, a floor line, and bars laid over it; one may be selected, and a click on a panel is returned |
| `KitWaterfall` | A waterfall: push a row of strengths (0 to 1) a few times a second, newest at the top; one picture sent to the graphics card per push, let go with `Dispose` when the window closes. Pass your own colour ramp where your colours mean something (the Radio Framework's Waterfall tab passes its palette); `Clear` starts it afresh |
| `KitMap`, `KitMapPicture`, `KitGlobeLine`, `KitNearestTile` | A flat map of the planet in your own window, painted in spare time, with the globe's own marks and lines on it (Framework 0.844.0, promised from 0.847.0; see "A flat map on a budget" below) |
| `KitBudget`, `KitSlowBox` | Long work done a little each frame, and the box that says it is slow (Framework 0.844.0, promised from 0.847.0) |
| `Dialog_PhobosOrder`, `KitOrder`, `KitOrderRow` | An order with one choice in it: the answers in a row, the sum each comes to, why one is refused, what to know first, Go and Cancel (Framework 0.922.0, on trial) |
| `KitGlobe`, `KitGlobeMark` | The world map: arcs, rings and lines on the globe; blips and rough patches with labels, hover cards and a click that selects them; jumps to a thing, a world object, a tile or a point (see "Marks on the globe" below) |
| `KitLamps`, `KitLamp`, `KitLampState` | A row of named checks, each ready, waiting, not ready or not known, with a shape as well as a colour, and the first refusal's reason in words beside them (`Row`, `HeightOf`; `Summary` for one short line, `Words` for text alone) (Framework 0.843.0) |
| `KitPadTile`, `KitTileMeter`, `KitTilePill`; `KitBoard`, `KitBoardGroup` | One machine as a tile, and a board of them in groups: it scrolls, draws only the tiles in view, and tells you which tile was selected or jumped to, by mouse, the arrow keys or Enter (Framework 0.843.0; no number keys since 0.846.2) |
| `KitTimeLanes`, `KitLane`, `KitTimeStretch`, `KitTimeMark`, `KitTimeHold` | Several lanes over one stretch of time, given in the game's ticks: stretches in colour, moments with how long each may wait, hatched holds with their reasons, a line for now; `SpanChoice` offers 1, 3, 10 or 60 days (Framework 0.843.0), and `SpanChoiceWidth` is the room it takes; a lane's `Faint` draws its name faint (Framework 0.851.0) |
| `KitCountdown` | The time to a moment, in the game's own words: to come, now, held with its reason and what its limit leaves, or held past it; large or as a line (Framework 0.843.0) |
| `KitEdgePanel`, `KitEdge` | A `KitPanel` that takes a side of the screen, clear of the alerts, the letters, the clock and the bar at the foot (`Side`, `WantedWidth`; `StillWanted` closes it when its business is over) (Framework 0.843.0). With `Tall` it stands left of the clock and runs down to the bar (Framework 0.871.0) |
| `KitDials`, `KitDial`, `KitDialMark` | A figure as a lit ring with its words in the middle: `Colour` for its meaning, `Marks` for limits on the rim, `Next` for what it would become, no number for none (Framework 0.910.0) |
| `KitSlots`, `KitSlot`, `KitSlotState`, `KitSlotAct` | A slot that takes a part: picture, name, what it gives, its life left, and a button with room of its own; `Draw` says what was clicked (Framework 0.910.0) |
| `KitStage` | `Picture`: a thing on a lit drawing board; `Board`: the board behind your figures (Framework 0.910.0) |
| `KitBanner` | How a thing stands, in one sentence with a lamp's mark; `HeightOf` gives the room (Framework 0.910.0) |
| `KitTrace` | A `HistoryRing` as a small filled graph, a level stretch in one stroke (Framework 0.910.0) |
| `KitOffers`, `KitOffer`, `KitOfferLine` | Offers side by side: who makes each, its terms as lines, a sentence and a button with its refusal written out; `Draw` says which was taken (Framework 0.925.0) |
| `KitEase` | Moves a drawn figure to its target in a third of a second, even while paused: pass `To(name, share)` to a dial (Framework 0.910.0) |

## What the pieces look like

Taken by the game itself from the gallery (6 Dec 2026, Framework 0.477.0, at the interface scale of the PC that took them). **They may
lag behind the kit for a while**: the gallery in your game is always the kit as it is.

![The colours: two greys, then good, caution and bad](images/kit/palette.png)

![A title, a quiet line and an empty list](images/kit/text.png)

![A section bar, and rows with pills and tags](images/kit/rows.png)

![Buttons, and one refused with its reason](images/kit/buttons.png)

![A strip of views, remembered until the game closes](images/kit/views.png)

![A grid of figure tiles](images/kit/tiles.png)

![A segment meter, a thin bar, toggles and a switch](images/kit/meters.png)

![The mark shown where a picture is missing](images/kit/icons.png)

The time strip (`timestrip`, Framework 0.484.0), the spectrum strip (`spectrum`), the waterfall (`waterfall`, both Framework 0.496.0), the flat map (`map`, Framework 0.844.0), the steps (`steps`) and the answers (`choices`, both Framework 0.571.0) have
no picture yet: they come with the next picture run. The gallery shows them.

The pieces for a board of machines (Framework 0.843.0) have none yet either: the board (`padboard`), the lamps (`lamps`), time in lanes
(`timelanes`), the countdown (`countdown`) and the window at the screen's edge (`edgepanel`).

## 1. Copy the example

Copy the whole `DthorgaUiExample` folder into the game's `Mods` folder and change its `packageId`, name and author first.

<!-- from examples/DthorgaUiExample/About/About.xml -->

```xml
<?xml version="1.0" encoding="utf-8"?>
<!--
  A template for your own mod's screens on the D'thorga UI kit (also spelt dthorga). Copy the whole DthorgaUiExample folder, then change the packageId, name and author below
  before anything else: the packageId is your mod's identity, and saves and other mods' load orders hold it, so choose it once. See README.md beside this folder.
-->
<ModMetaData>
  <!-- Change this first: YourName.YourModName, letters and dots only. Never change it once you have published. -->
  <packageId>YourName.DthorgaUiExample</packageId>
  <name>D'thorga UI kit example (rename me)</name>
  <author>Your name</author>
  <modVersion>0.1.0</modVersion>
  <description>An example mod that draws a page with the UI kit of D'thorga Framework (also spelt dthorga), to copy and rename.

- A roster on the bottom bar: the colony's people in rows, a strip of views, and a button refused with its reason beside it.
- A note about one person, as a dialog that pauses the game.

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.</description>
  <supportedVersions>
    <li>1.7</li>
  </supportedVersions>
  <!-- D'thorga Framework brings Harmony as its own dependency. -->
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
</ModMetaData>
```

## 2. The project

It builds against the Framework's assembly without shipping it.

<!-- from examples/DthorgaUiExample/Source/DthorgaUiExample.csproj -->

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <!-- The example's code, against D'thorga Framework. Build with "dotnet build"; the assembly lands in 1.7/Assemblies, where the game looks for it. -->
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <AssemblyName>DthorgaUiExample</AssemblyName>
    <RootNamespace>DthorgaUiExample</RootNamespace>
    <OutputPath>../1.7/Assemblies/</OutputPath>
    <AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>
    <!-- The folder that holds the Framework. In your own copy set it to the game's Mods folder, or pass -p:DthorgaMods=... -->
    <DthorgaMods Condition="'$(DthorgaMods)' == ''">../../../mods</DthorgaMods>
  </PropertyGroup>
  <ItemGroup>
    <!-- Never shipped with your mod: it comes from the Framework. -->
    <Reference Include="PhobosFramework" HintPath="$(DthorgaMods)/PhobosFramework/1.7/Assemblies/PhobosFramework.dll" Private="false" />
    <!-- The game's own reference assemblies. Inside this repository the shared build files bring them. -->
    <PackageReference Include="Krafs.Rimworld.Ref" Version="1.7.4998-unstable" Condition="'$(GameVersion)' == ''" />
  </ItemGroup>
</Project>
```

## 3. A button on the bottom bar

The game's own `MainButtonDef`, naming the page's class.

<!-- from examples/DthorgaUiExample/Defs/MainButtons.xml -->

```xml
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <!-- A button on the bottom bar that opens the roster, a page built on the D'thorga UI kit. Its window class is in Source. -->
  <MainButtonDef>
    <defName>DthorgaUiExample_Roster</defName>
    <label>roster</label>
    <description>The colony's people, drawn with the D'thorga UI kit: an example to copy.</description>
    <tabWindowClass>DthorgaUiExample.MainTabWindow_Roster</tabWindowClass>
    <order>100</order>
  </MainButtonDef>
</Defs>
```

## 4. The page

A `KitMainTab`. It gathers the people to show each frame into a list it keeps, so nothing is made anew while it draws; a long list draws
only the rows in sight.

<!-- from examples/DthorgaUiExample/Source/MainTabWindow_Roster.cs -->

```csharp
using System.Collections.Generic;
using Phobos.Framework.Kit;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace DthorgaUiExample;

/// <summary>
/// A page on the bottom bar built on the D'thorga UI kit: the colony's people in rows, a strip of views, and a button refused with
/// its reason beside it, and a flat map with a mark of its own. It only reads the game: its buttons move the camera and open a note, and never change anything.
/// </summary>
public sealed class MainTabWindow_Roster : KitMainTab
{
    const float RowHeight = 30f;
    const float ButtonWidth = 90f;
    const float NameWidth = 220f;

    static readonly KitView[] Views =
    {
        new("everyone", "DthorgaUiExample_ViewEveryone"),
        new("hurt", "DthorgaUiExample_ViewHurt"),
        new("map", "DthorgaUiExample_ViewMap"),
    };

    readonly KitScroll scroll = new();
    readonly List<Pawn> shown = new();
    readonly List<KitGlobeMark> marks = new();
    KitMap? map;

    protected override Vector2 WantedSize => new(640f, 520f);

    protected override void DrawBody(Rect inRect)
    {
        Rect under = KitText.Title(inRect, "DthorgaUiExample_Title".Translate());
        float y = under.y;
        y += KitText.Quiet(new Rect(inRect.x, y, inRect.width, 40f), "DthorgaUiExample_About".Translate()) + 6f;
        string view = KitViews.Strip(new Rect(inRect.x, y, inRect.width, KitViews.Height), "DthorgaUiExample.Roster", Labelled());
        y += KitViews.Height + 8f;
        if (view == "map")
        {
            DrawMap(new Rect(inRect.x, y, inRect.width, inRect.yMax - y));
            return;
        }

        Gather(view == "hurt");
        y = KitRows.SectionBar(y, inRect.width, null, "DthorgaUiExample_Section".Translate(), shown.Count.ToString());
        Rect list = new(inRect.x, y, inRect.width, inRect.yMax - y);
        if (shown.Count == 0)
        {
            KitText.Empty(list, (view == "hurt" ? "DthorgaUiExample_NobodyHurt" : "DthorgaUiExample_Nobody").Translate());
            return;
        }

        Rect inside = scroll.Begin(list);
        for (int i = 0; i < shown.Count; i++)
        {
            float top = i * RowHeight;
            if (scroll.InView(top, RowHeight)) DrawRow(new Rect(0f, top, inside.width, RowHeight), i, shown[i]);
        }
        scroll.End(shown.Count * RowHeight);
    }

    /// <summary>A flat map of the country round the colony, with one mark; a click on the mark goes to it on the globe.</summary>
    void DrawMap(Rect rect)
    {
        if (Find.AnyPlayerHomeMap is not { } home)
        {
            KitText.Empty(rect, "DthorgaUiExample_NoHome".Translate());
            return;
        }
        if (map == null)
        {
            // Made once, when the view is first opened: the ground is painted in spare time and then kept.
            map = new KitMap(rect.width / (rect.height - KitMap.FootHigh), 640);
            map.Show(new[] { home.Tile });
            marks.Clear();
            marks.Add(new KitGlobeMark(home.Parent, Find.WorldGrid.GetTileCenter(home.Tile), home.Tile)
            {
                Label = home.Parent.LabelCap, LabelShow = KitLabelShow.Always, Colour = KitColours.Good, Real = home.Parent,
            });
        }
        KitGlobeMark? clicked = null;
        map.Draw(rect, (inside, click) =>
        {
            clicked = map.Marks(marks, inside, click);
            return clicked != null;
        });
        if (clicked != null) KitGlobe.Select(clicked);
    }

    /// <summary>The map's pictures are let go with the page.</summary>
    public override void PostClose()
    {
        base.PostClose();
        map?.Free();
        map = null;
    }

    /// <summary>One person's row: their name (press it for a note), a pill saying whether they are drafted, and a Look button.</summary>
    static void DrawRow(Rect row, int index, Pawn pawn)
    {
        KitRows.Row(row, index, selected: Find.Selector.IsSelected(pawn));
        if (pawn.health.HasHediffsNeedingTend()) KitRows.Edge(row, KitColours.Caution);
        Rect name = new(row.x + 10f, row.y, NameWidth, row.height);
        using (new TextBlock(TextAnchor.MiddleLeft)) Widgets.Label(name, pawn.LabelShortCap);
        if (Widgets.ButtonInvisible(name)) KitWindow.Open(new Dialog_RosterNote(pawn));

        bool drafted = pawn.Drafted;
        KitRows.Pill(row.x + NameWidth + 20f, row.y + (row.height - KitRows.PillHeight) / 2f,
            (drafted ? "DthorgaUiExample_Drafted" : "DthorgaUiExample_Free").Translate(), drafted ? KitColours.Caution : KitColours.Good);

        string? refused = pawn.Spawned ? null : "DthorgaUiExample_Away".Translate();
        if (KitButtons.ActInRow(row, ButtonWidth, "DthorgaUiExample_Look".Translate(), refused))
            CameraJumper.TryJumpAndSelect(pawn);
    }

    /// <summary>The people to show: the colonist bar's, in its order, and only the hurt ones in that view.</summary>
    void Gather(bool hurtOnly)
    {
        shown.Clear();
        foreach (Pawn pawn in Find.ColonistBar.GetColonistsInOrder())
            if (!hurtOnly || pawn.health.HasHediffsNeedingTend()) shown.Add(pawn);
    }

    static IReadOnlyList<KitView> Labelled()
    {
        var views = new KitView[Views.Length];
        for (int i = 0; i < Views.Length; i++) views[i] = Views[i] with { Label = Views[i].Label.Translate() };
        return views;
    }
}
```

## 5. A dialog

A `KitDialog` with a title: the base draws the title and the close X, and hands `DrawBody` the room under them.

<!-- from examples/DthorgaUiExample/Source/Dialog_RosterNote.cs -->

```csharp
using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace DthorgaUiExample;

/// <summary>
/// A note about one person, as a kit dialog: it pauses the game, closes on a click outside or Escape, and has its title at the top
/// clear of the close X. It only reads.
/// </summary>
public sealed class Dialog_RosterNote : KitDialog
{
    readonly Pawn pawn;

    public Dialog_RosterNote(Pawn pawn) => this.pawn = pawn;

    protected override Vector2 WantedSize => new(420f, 220f);

    protected override string Title => pawn.LabelShortCap;

    protected override void DrawBody(Rect body, Rect whole)
    {
        float y = body.y;
        y += KitText.Quiet(new Rect(body.x, y, body.width, 30f),
            "DthorgaUiExample_NoteAge".Translate(pawn.ageTracker.AgeBiologicalYears.Named("AGE"))) + 10f;

        float? mood = pawn.needs?.mood?.CurLevelPercentage;
        if (mood == null)
        {
            KitText.Empty(new Rect(body.x, y, body.width, 30f), "DthorgaUiExample_NoteNoMood".Translate());
            return;
        }
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
            Widgets.Label(new Rect(body.x, y, body.width, 24f), "DthorgaUiExample_NoteMood".Translate());
        y += 26f;
        Color colour = mood < 0.25f ? KitColours.Bad : mood < 0.5f ? KitColours.Caution : KitColours.Good;
        KitRows.ThinBar(new Rect(body.x, y, body.width, 6f), mood.Value, colour);
    }
}
```

## 6. The words

Every word is keyed, with named blanks, so a translator can change it.

<!-- from examples/DthorgaUiExample/Languages/English/Keyed/DthorgaUiExample.xml -->

```xml
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <!-- Every word the roster shows. -->
  <DthorgaUiExample_Title>The roster</DthorgaUiExample_Title>
  <DthorgaUiExample_About>The colony's people, as the colonist bar lists them. Press a name for a note about them.</DthorgaUiExample_About>
  <DthorgaUiExample_ViewEveryone>Everyone</DthorgaUiExample_ViewEveryone>
  <DthorgaUiExample_ViewHurt>Hurt</DthorgaUiExample_ViewHurt>
  <DthorgaUiExample_ViewMap>Map</DthorgaUiExample_ViewMap>
  <DthorgaUiExample_NoHome>There is no home to show on a map yet.</DthorgaUiExample_NoHome>
  <DthorgaUiExample_Section>People</DthorgaUiExample_Section>
  <DthorgaUiExample_Nobody>Nobody is in the colony yet.</DthorgaUiExample_Nobody>
  <DthorgaUiExample_NobodyHurt>Nobody needs tending.</DthorgaUiExample_NobodyHurt>
  <DthorgaUiExample_Drafted>drafted</DthorgaUiExample_Drafted>
  <DthorgaUiExample_Free>free</DthorgaUiExample_Free>
  <DthorgaUiExample_Look>Look</DthorgaUiExample_Look>
  <DthorgaUiExample_Away>Away from the colony's maps.</DthorgaUiExample_Away>
  <DthorgaUiExample_NoteAge>{AGE} years old.</DthorgaUiExample_NoteAge>
  <DthorgaUiExample_NoteMood>Mood</DthorgaUiExample_NoteMood>
  <DthorgaUiExample_NoteNoMood>Has no mood to show.</DthorgaUiExample_NoteNoMood>
</LanguageData>
```

## A board of machines

**Promised from Framework 0.843.0's pieces on, since launch control uses them** (Framework 0.847.0, Radio 0.538.0; [stability](stability.md)).
The example mod does not use them; the gallery's samples do, and launch control's screen does, in
[`KitGalleryBoards.cs`](../../src/PhobosFramework/Kit/KitGalleryBoards.cs), to copy.

**Watch for these first:**

- **Set `closeOnAccept = false` in your window**, or the game closes it on Enter before the board sees the key. A `KitEdgePanel` has it off
  already.
- **The arrow keys also move the camera**, as the game's camera reads them for itself. Set `preventCameraMotion = true` in a window that
  wants them to itself.
- **No number keys.** The game's speed buttons take 1 to 3 (and 4 in dev mode) before any window is drawn, so a board can't use them.
- **The keys work while your window has the keyboard** (after a click in it) and no text box in it does. Pass `keys: false` for a second board.
- **Make the tiles when something changes, not each frame.** The board draws what you hand it, and keeps nothing.
- **Give lamps in the order your code asks its checks**: the first refused one is the one put in words. A check nothing works out yet is
  `NotModelled`, never `Good`.
- **Every time is one of the game's ticks** (`Find.TickManager.TicksGame`), so a countdown stands still while the game is paused.

A window at the screen's edge with a board in it and its timeline under it, from your own lists `groups` and `lanes`:

```csharp
public sealed class Window_Pads : KitEdgePanel
{
    readonly KitScroll boardScroll = new(), lanesScroll = new();
    KitBoardPlace? selected;
    int days = 1;

    protected override string Title => "YourMod_Pads".Translate();

    // For the world map alone: it closes itself when the player leaves it.
    protected override bool StillWanted => WorldRendererUtility.WorldSelected;

    protected override void DrawBody(Rect body, Rect whole)
    {
        float lanesHeight = KitTimeLanes.HeightOf(lanes.Count);
        var board = new Rect(body.x, body.y, body.width, body.height - lanesHeight - KitViews.Height - 12f);
        KitBoardEvent did = KitBoard.Draw(board, groups, boardScroll, selected);
        if (did.Act == KitBoardAct.Selected) selected = did.Place;
        if (did.Act == KitBoardAct.Jump) JumpTo(did.Place!.Value);

        KitTimeLanes.SpanChoice(new Rect(body.x, board.yMax + 6f, body.width, KitViews.Height), ref days);
        KitTimeLanes.Draw(new Rect(body.x, body.yMax - lanesHeight, body.width, lanesHeight), lanes,
            Find.TickManager.TicksGame, days * GenDate.TicksPerDay, lanesScroll);
    }
}
```

One tile of it, with its checks, its fuel and what it does next:

```csharp
new KitPadTile("Pad 1", picture,
    Lamps: new[] { new KitLamp("Loaded", KitLampState.Good), new KitLamp("Weather", KitLampState.Waiting, "lightning nearby") },
    Meters: new[] { new KitTileMeter("Fuel", 0.6f, KitColours.Good) },
    Foot: "Survey flight") { Countdown = new KitCountdown(launchTick) }
```

A tile that belongs to the one before it (a trailer, to what pulls it) sets `Companion`; one out of reach sets `Dimmed`. One whose picture is
more than a texture sets `DrawPicture`, which draws it in the rectangle it is given (Framework 0.845.0).

## A flat map on a budget

**`KitMap` paints a stretch of the planet flat in your own window**, with night over its dark half, and lets the player drag it, zoom it and
fit it again (Framework 0.844.0; first the mail's map). **Its names are promised** from Framework 0.847.0, the version our launch screen first uses them in
([stability](stability.md)). `FlatMapLayout.Strip` draws the whole planet as one strip of longitude and latitude, as launch control's step
for where a launch goes does; the default, `Round`, is the mail's map.

The example's **Map** view, above, is the whole of it: make one, `Show` it the tiles it must hold, `Draw` it with your marks over it, and
**`Free` it when your window closes** (it holds two pictures).

| Piece | What it is for | What it costs |
| --- | --- | --- |
| `KitMap` | The map in a rectangle, with its foot of buttons. `Draw(rect, over, legend)`: `over` draws your marks and says whether one took the player's click; open ground clicked comes to the middle and is returned. `At` and `Towards` say where a tile is, for marks of your own look; `TileAt` (Framework 0.852.0) says which tile is at a place, for a click that picks one | At rest, one picture and your marks. Not drawn, nothing |
| `KitMapPicture` | The ground alone, for a window that moves it in its own way. `Painted` tells you when a picture is done | 2 ms a frame at most while painting, 10 ms while the game is paused; some fifteen frames at the full width of 960. Ask for fewer pixels for a small map |
| `KitMap.Marks`, `Lines` | **The marks the globe takes, on the flat map**: a list of `KitGlobeMark`, and of `KitGlobeLine` (`Arc`, `Straight`, `Ring`), described once. `KitGlobe.Mark` and `KitGlobe.Draw` show the same ones on the game's globe | A stroke for each 1.5 degrees of an arc, 72 for a ring |
| `KitMap.Colours` | **Your own ground**: a function from a tile to a colour, or none for that tile to keep its biome's. Give a number that changes when your colours do, and the map is painted again only then. Night stays over it | Your function, once for each run of points in a tile, as it is painted |
| `KitBudget` | **Any long work of a screen, in spare time**: `Begin` it with a function that does one small step and says whether more is left, and `Run` it from your drawing. `Done` and `Slow` say how it goes | The same 2 and 10 ms, yours to change. Work nobody draws takes no time |
| `KitSlowBox` | The box over a picture that is slow to come, with how far it is and that pausing helps. `KitMap` draws its own | Only while shown |
| `KitNearestTile` | Which tile a point of the planet lies in, for painting a picture of your own: it walks from the last one, so ask it for neighbouring points in turn | A few sums a point |

- **Keep a step small.** The budget cannot stop in the middle of one: a step of 5 ms makes a frame of 5 ms.
- **For one long job with no window open**, use the Framework's queue (`FrameWorkQueue`) instead.
- **Keep your colours few** in lines you also draw on the globe: it makes a material for each.
- **A launch window or a best heading** for something in orbit (`SpaceWindowSearch`, in the satellite kit) runs on the same budget and shows its
  best so far.

## What else is open

- **An inspector tab**: derive from `KitTab` (or `KitWorldTab` on the world map), give `Width` and `WantedHeight`, and draw in
  `DrawTab`. A map tab and a world tab that show the same thing can share one static draw method with no guard of its own: each base
  guards its own side.
- **A letter that asks**: `ChoiceLetter_PhobosOffer`, with the game's countdown in its title.
- **The gallery's pieces**: `KitGallery.Pieces` lists them, and `KitGallery.DrawPiece` draws one, so your own screen can show a sample.
- **Marks on the globe**: from your own `WorldComponent`'s `WorldComponentUpdate`, while the planet is shown, hand the kit a
  `KitGlobeMark` for each thing (`KitGlobe.Mark`): its `Key` (the same object each frame), its point and tile, a `Blip` or a rough
  `Patch` a few tiles wide, its colour, a `Label` shown always, on hover or while its `Home` is selected, and a `Hover` card built only
  while the mouse is over it. A click selects its `Real` thing or world object if it has one; otherwise the kit's one selected-mark
  object stands in for it, follows it by its key, and shows your `IKitGlobeSelection`'s inspect text and buttons in the game's own info
  pane. That object is never saved. Draw lines with `KitGlobe.Arc`, `Ring` and `Line` from the same update, in a material from
  `KitGlobe.LineMaterial(colour)`; `KitGlobe.Loop` draws a closed line whose distance differs with the bearing, whole, dashed or dotted (0.922.0, on trial). Any screen can go somewhere with `KitGlobe.JumpTo` (a point, a tile, or a `GlobalTargetInfo`). A brief flash at a place that may move
  (`KitGlobe.Flash(() => worldObject.DrawPos, colour)`) swells a little and fades over about a second; nothing is saved.

using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>A figure on a line's card: what it is, how much, and more about it for whoever points at it.</summary>
public sealed record WorldLineTile(string Label, string Value, string? Tip = null, Color? Ink = null);

/// <summary>Lines as cards in a window (Framework 0.853.0; the power lines' own from 0.455.0). Presentation only.</summary>
public static class WorldLineCards
{
    public const float RowHeight = 34f, CardHeight = 84f, TileHeight = 40f, Gap = 4f, CardGap = 8f, ButtonHeight = 26f, ButtonWidth = 150f;
    /// <summary>What a card's title and its buttons' room take, and how wide each of its three figures is.</summary>
    const float TitleHeight = 32f, TilesAt = 36f, PillRoom = 170f;

    static readonly Color TitleInk = new(1f, 0.85f, 0.5f);

    /// <summary>A button at the right of a row; the next goes to its left.</summary>
    public static bool Button(ref float right, float y, string label, string tip, string? refusal = null)
    {
        var rect = new Rect(right - ButtonWidth, y, ButtonWidth, ButtonHeight);
        right -= ButtonWidth + 6f;
        return KitButtons.Act(rect, label, refusal, tip);
    }

    /// <summary>A row's ground, with its state as a coloured edge.</summary>
    public static Rect Row(float y, float width, float height, Color edge)
    {
        var row = new Rect(0f, y, width, height);
        Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.03f));
        KitRows.Edge(row, edge);
        return row;
    }

    public static void Words(float x, float y, float width, float height, string text, Color? colour = null)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, colour ?? Color.white)) Widgets.Label(new Rect(x, y, width, height), text.Truncate(width));
    }

    /// <summary>A card's ground, its title, its state as a pill, and up to three figures. Returns where its buttons go, down the window.</summary>
    public static float Card(string title, string state, Color colour, IReadOnlyList<WorldLineTile> tiles, float width, float y, float titleReserve = PillRoom)
    {
        Row(y, width, CardHeight, colour);
        Words(12f, y, width - titleReserve - 10f, TitleHeight, title, TitleInk);
        KitRows.Pill(Mathf.Min(width - titleReserve, 20f + Text.CalcSize(title).x), y + (TitleHeight - KitRows.PillHeight) / 2f, state, colour);
        float x = 8f, wide = (width - 16f - 2f * ButtonWidth - 6f - 3f * Gap - 8f) / 3f;
        foreach (WorldLineTile tile in tiles)
        {
            KitRows.Tile(new Rect(x, y + TilesAt, wide, TileHeight), tile.Label, tile.Value, tile.Ink ?? Color.white, tile.Tip);
            x += wide + Gap;
        }
        return y + CardHeight - ButtonHeight - 14f;
    }

    /// <summary>A line's card: its state, its figures, and its buttons to show it, drop its plan, or have it taken down or kept. <paramref name="stands"/> is what to say of one that is up and whole.</summary>
    public static float Run<TStretch>(WorldLineNet<TStretch> net, WorldLineRun<TStretch> run, (string Text, Color Colour) stands, IReadOnlyList<WorldLineTile> tiles, float width, float y) where TStretch : WorldStretch, new()
    {
        WorldLineTexts texts = net.Texts;
        (string state, Color colour) = !run.Built ? (texts.Of("RunPlanned"), PhobosWidgets.Off) : run.Fallen > 0 ? (texts.Of("RunFallen", run.Fallen.Named("COUNT")), PhobosWidgets.Bad)
            : run.TakeDown ? (texts.Of("RunLeaving"), PhobosWidgets.Caution) : stands;
        float right = width - 8f, buttons = Card(texts.Of("RunTitle", net.PlaceName(run.From).Named("FROM"), net.PlaceName(run.To).Named("TO")), state, colour, tiles, width, y);
        if (!run.Built)
        {
            if (Button(ref right, buttons, texts.Of("Drop"), texts.Of("DropTip"))) net.Remove(run.Stretches);
        }
        else if (run.TakeDown)
        {
            if (Button(ref right, buttons, texts.Of("KeepLine"), texts.Of("KeepLineTip"))) net.Remove(run.Stretches, remove: false);
        }
        else if (Button(ref right, buttons, texts.Of("TakeDown"), texts.Of("TakeDownTip", net.Kind.takeDownReturns.ToStringPercent().Named("SHARE")))) net.Remove(run.Stretches);
        if (Button(ref right, buttons, texts.Of("Show"), texts.Of("ShowTip")))
            CameraJumper.TryJump(new GlobalTargetInfo((run.Stretches.Find(static stretch => stretch.down) ?? run.Stretches[run.Stretches.Count / 2]).a));
        return y + CardHeight + CardGap;
    }

    /// <summary>How long a line is and what it is laid with.</summary>
    public static WorldLineTile Laid<TStretch>(WorldLineTexts texts, WorldLineRun<TStretch> run, string? tip = null) where TStretch : WorldStretch =>
        new(texts.Of("TileWire"), texts.Of("TileWireValue", run.Stretches.Count.Named("TILES"), run.First.material!.label.Named("WIRE")), tip ?? texts.Of("TileWireTip", WorldPlaces.DistanceText(run.Stretches.Count).Named("DISTANCE")));

    /// <summary>What a planned line still takes.</summary>
    public static WorldLineTile Needs<TStretch>(WorldLineTexts texts, WorldLineRun<TStretch> run) where TStretch : WorldStretch =>
        new(texts.Of("TileNeeds"), WorldLineTexts.Cost(run.Cost), texts.Of("TileNeedsTip"));
}

/// <summary>Every line of one kind written in XML, in a window (Framework 0.853.0). Presentation only. Read again when something changes, and at most every 250 ticks.</summary>
public class Window_PhobosWorldLines : KitPanel
{
    readonly WorldLineNet net;
    readonly KitScroll scroll = new();
    int readTick = -99999, readVersion = -1;
    List<WorldLineRun<WorldStretch>> runs = new();

    Window_PhobosWorldLines(WorldLineNet net)
    {
        this.net = net;
        doCloseButton = true;
    }

    protected override Vector2 WantedSize => new(780f, 560f);

    public static void Open(WorldLineNet net) => Open(new Window_PhobosWorldLines(net));

    protected override string Title => net.Texts.Of("Title");

    protected override void DrawBody(Rect body, Rect whole)
    {
        // Another save was loaded, or none is.
        if (WorldComponent_PhobosWorldLines.Of(net.Kind) != net)
        {
            Close();
            return;
        }
        int now = Find.TickManager.TicksGame;
        if (readVersion != net.Version || now < readTick || now - readTick >= WorldLineNet.Step)
        {
            (readTick, readVersion) = (now, net.Version);
            runs = net.Runs().OrderBy(static run => run.Fallen == 0).ThenBy(static run => run.Built).ToList();
        }
        Rect view = scroll.Begin(new Rect(body.x, body.y, body.width, body.height - CloseButSize.y - 8f));
        float y = KitRows.SectionBar(0f, view.width, net.Kind.pictures.Window, net.Texts.Of("SectionLines"), runs.Count.ToString());
        if (runs.Count == 0) y += KitText.Empty(new Rect(4f, y, view.width - 8f, WorldLineCards.RowHeight), net.Texts.Of("NoLines"));
        foreach (WorldLineRun<WorldStretch> run in runs) y = WorldLineCards.Run(net, run, (net.Texts.Of("RunStands"), PhobosWidgets.Good), Tiles(run), view.width, y);
        scroll.End(y + 8f);
    }

    List<WorldLineTile> Tiles(WorldLineRun<WorldStretch> run)
    {
        var tiles = new List<WorldLineTile> { WorldLineCards.Laid(net.Texts, run) };
        if (!run.Built) tiles.Add(WorldLineCards.Needs(net.Texts, run));
        else
        {
            if (net.Kind.fallChancePerDay > 0f) tiles.Add(new WorldLineTile(net.Texts.Of("TileSeenTo"), net.Texts.Of("TileSeenToValue", run.YearsUntended.ToString("0.0").Named("YEARS")), net.Texts.Of("TileSeenToTip")));
            if (OthersCode.Ask(net.Kind, () => net.Worker.Tile(run), null) is { } own) tiles.Add(own);
        }
        return tiles;
    }
}

/// <summary>Says which stretches of the lines written in XML are down, until somebody sees to them (Framework 0.853.0).</summary>
public class Alert_PhobosWorldLines : Alert
{
    readonly List<GlobalTargetInfo> where = new();
    readonly List<string> said = new();

    public Alert_PhobosWorldLines() => defaultPriority = AlertPriority.Medium;

    public override string GetLabel() => "PhobosLines_Alert".Translate();

    public override TaggedString GetExplanation() => "PhobosLines_AlertText".Translate() + "\n\n" + string.Join("\n", said);

    public override AlertReport GetReport()
    {
        where.Clear();
        said.Clear();
        if (WorldComponent_PhobosWorldLines.Current is not { } lines) return false;
        foreach (WorldLineNet net in lines.Nets)
            foreach (WorldStretch stretch in net.All)
            {
                if (!stretch.down || stretch.takeDown) continue;
                where.Add(new GlobalTargetInfo(stretch.a));
                said.Add("  - " + net.Texts.Of("AlertFallen", WorldPlaces.Describe(stretch.a).Named("PLACE")));
            }
        return where.Count == 0 ? false : AlertReport.CulpritsAre(where);
    }
}

using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Interface;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// An issue of the colony's paper drawn as a page (Radio 0.405.0; docs/development/colony-gazette.md, GZ5): the paper's name and date line, the front-page
/// story with the portrait of the colonist it names, then the colony's, the region's and the sky's news, each line taking you to whom or where it tells
/// of, and the region's output over the quadrums. Typed paper and ink are the Framework's <see cref="PaperRule.Typing"/>. Presentation only.
/// </summary>
public static class GazettePage
{
    const float Margin = 14f, Line = 24f, Portrait = 72f, Graph = 46f;

    static Color Paper => PaperStock.ToColour(PaperRule.Typing.Paper);
    static Color Ink => PaperStock.ToColour(PaperRule.Typing.Ink);
    static Color Rule => PaperStock.ToColour(PaperRule.Typing.Edge);

    /// <summary>Draws the issue in <paramref name="area"/>, scrolling when it is longer.</summary>
    public static void Draw(Rect area, GazetteIssue issue, string paper, ref Vector2 scroll)
    {
        Widgets.DrawBoxSolid(area, Paper);
        Rect inner = area.ContractedBy(Margin);
        float width = inner.width - 16f;
        var view = new Rect(0f, 0f, width, Height(issue, paper, width));
        Widgets.BeginScrollView(inner, ref scroll, view);
        using (new TextBlock(Ink))
        {
            float y = 0f;
            using (new TextBlock(GameFont.Medium, TextAnchor.MiddleCenter)) Widgets.Label(new Rect(0f, y, width, 34f), paper);
            y += 34f;
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter)) Widgets.Label(new Rect(0f, y, width, 20f), GazetteWords.DateLine(issue));
            y += 22f;
            Widgets.DrawBoxSolid(new Rect(0f, y, width, 2f), Rule);
            y += 8f;
            if (issue.Front is not { } front)
            {
                Widgets.Label(new Rect(0f, y, width, Line), "PhobosGazette_QuietWeek".Translate());
            }
            else
            {
                y = DrawFront(front, width, y);
                foreach (GazetteSection section in new[] { GazetteSection.Colony, GazetteSection.Region, GazetteSection.Sky })
                {
                    List<GazetteStory> stories = issue.stories.Skip(1).Where(s => s.Section == section).ToList();
                    if (stories.Count == 0) continue;
                    using (new TextBlock(GameFont.Small, TextAnchor.LowerLeft)) Widgets.Label(new Rect(0f, y, width, Line), GazetteWords.Section(section).Colorize(Ink));
                    y += Line;
                    Widgets.DrawBoxSolid(new Rect(0f, y, width, 1f), Rule);
                    y += 4f;
                    foreach (GazetteStory story in stories) y = DrawStory(story, width, y);
                    y += 6f;
                }
            }
            y = DrawBoard(issue, width, y);
            y = DrawWants(issue, width, y);
            DrawOutput(new Rect(0f, view.height - Graph, width, Graph));
        }
        Widgets.EndScrollView();
    }

    static float Height(GazetteIssue issue, string paper, float width)
    {
        float h = 64f + Graph + 10f;
        if (issue.board.Count > 0) h += Line + 10f + issue.board.Sum(each => NoticeHigh(issue, each, width) + 2f);
        if (issue.Front is not { } front) return h + Line;
        using (new TextBlock(GameFont.Medium)) h += Mathf.Max(Portrait, Text.CalcHeight(GazetteWords.Line(front), width - Portrait - 10f)) + 12f;
        foreach (GazetteStory story in issue.stories.Skip(1)) h += Mathf.Max(Line, Text.CalcHeight(GazetteWords.Line(story), width)) + 2f;
        if (issue.wanted.Count > 0 || issue.plenty.Count > 0) h += Line + 4f + 2f * Line + 6f;
        return h + 3 * (Line + 10f);
    }

    static float DrawFront(GazetteStory front, float width, float y)
    {
        float textX = 0f;
        if (Gazette.PawnOf(front.Key) is { } pawn)
        {
            GUI.DrawTexture(new Rect(0f, y, Portrait, Portrait), PortraitsCache.Get(pawn, new Vector2(Portrait, Portrait), Rot4.South));
            textX = Portrait + 10f;
        }
        string headline = GazetteWords.Line(front);
        float height;
        using (new TextBlock(GameFont.Medium))
        {
            height = Mathf.Max(Portrait, Text.CalcHeight(headline, width - textX));
            var rect = new Rect(textX, y, width - textX, height);
            Widgets.Label(rect, headline);
            Clickable(new Rect(0f, y, width, height), front);
        }
        return y + height + 12f;
    }

    static float DrawStory(GazetteStory story, float width, float y)
    {
        string line = GazetteWords.Line(story);
        float height = Mathf.Max(Line, Text.CalcHeight(line, width));
        var rect = new Rect(0f, y, width, height);
        Widgets.Label(rect, line);
        Clickable(rect, story);
        return y + height + 2f;
    }

    static float NoticeHigh(GazetteIssue issue, GazetteNotice notice, float width) => Mathf.Max(Line, Text.CalcHeight(GazetteWords.Notice(issue, notice), width));

    /// <summary>What the editor picked from the towns' notice boards (Radio 0.590.0), each line taking you to its town.</summary>
    public static float DrawBoard(GazetteIssue issue, float width, float y)
    {
        if (issue.board.Count == 0) return y;
        using (new TextBlock(GameFont.Small, TextAnchor.LowerLeft)) Widgets.Label(new Rect(0f, y, width, Line), "PhobosGazette_BoardSection".Translate().Colorize(Ink));
        y += Line;
        Widgets.DrawBoxSolid(new Rect(0f, y, width, 1f), Rule);
        y += 4f;
        foreach (GazetteNotice each in issue.board)
        {
            var rect = new Rect(0f, y, width, NoticeHigh(issue, each, width));
            Widgets.Label(rect, GazetteWords.Notice(issue, each));
            Clickable(rect, TownOf(each.Key));
            y = rect.yMax + 2f;
        }
        return y + 6f;
    }

    /// <summary>The colony's needs and its goods for sale (GZ11), under one heading, when the issue printed them (from Radio 0.407.0).</summary>
    static float DrawWants(GazetteIssue issue, float width, float y)
    {
        if (issue.wanted.Count == 0 && issue.plenty.Count == 0) return y;
        using (new TextBlock(GameFont.Small, TextAnchor.LowerLeft)) Widgets.Label(new Rect(0f, y, width, Line), "PhobosGazette_TradeSection".Translate().Colorize(Ink));
        y += Line;
        Widgets.DrawBoxSolid(new Rect(0f, y, width, 1f), Rule);
        y += 4f;
        string none = "PhobosGazette_Nothing".Translate();
        Widgets.Label(new Rect(0f, y, width, Line), "PhobosGazette_Wanted".Translate((issue.wanted.Count > 0 ? issue.wanted.Select(GazetteTowns.LabelOf).ToCommaList(true) : none).Named("GOODS")));
        y += Line;
        Widgets.Label(new Rect(0f, y, width, Line), "PhobosGazette_ForSale".Translate((issue.plenty.Count > 0 ? issue.plenty.Select(GazetteTowns.LabelOf).ToCommaList(true) : none).Named("GOODS")));
        return y + Line + 6f;
    }

    /// <summary>A line that takes you to whom or where it tells of, when they can still be found.</summary>
    static void Clickable(Rect rect, GazetteStory story) => Clickable(rect, TargetOf(story));

    static void Clickable(Rect rect, GlobalTargetInfo target)
    {
        if (!target.IsValid) return;
        if (Mouse.IsOver(rect)) Widgets.DrawHighlight(rect);
        TooltipHandler.TipRegion(rect, "PhobosGazette_LineTip".Translate());
        if (Widgets.ButtonInvisible(rect)) CameraJumper.TryJumpAndSelect(target);
    }

    static GlobalTargetInfo TargetOf(GazetteStory story)
    {
        if (Gazette.PawnOf(story.Key) is { } pawn) return pawn;
        return story.Heard ? TownOf(story.Key) : GlobalTargetInfo.Invalid;
    }

    internal static GlobalTargetInfo TownOf(string key) => key.Length > 1 && key[0] == 't' && int.TryParse(key.Substring(1), out int id)
        && Find.WorldObjects.Settlements.FirstOrDefault(s => s.ID == id) is { } town ? town : GlobalTargetInfo.Invalid;

    /// <summary>The region's output over the quadrums kept (HV's sparkline), when the living economy has measured two or more.</summary>
    static void DrawOutput(Rect rect)
    {
        if (!RadioMod.Settings.livingEconomy || LivingEconomy.World is not { outputs.Count: >= 2 } world) return;
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y - 4f, rect.width, 1f), Rule);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft)) Widgets.Label(new Rect(rect.x, rect.y, 220f, rect.height), "PhobosGazette_RegionOutput".Translate());
        List<float> values = world.outputs.Select(static v => (float)v).ToList();
        PhobosWidgets.Sparkline(new Rect(rect.x + 224f, rect.y + 4f, rect.width - 224f, rect.height - 8f), values, 0f, Mathf.Max(1f, values.Max() * 1.1f), Ink);
    }
}

/// <summary>An issue in a window of its own, from a copy or the Ledger.</summary>
public class Window_GazetteIssue : KitPanel
{
    readonly GazetteIssue issue;
    readonly string paper;
    Vector2 scroll;

    public Window_GazetteIssue(GazetteIssue issue, string paper)
    {
        this.issue = issue;
        this.paper = paper;
    }

    protected override string? Title => GazetteWords.Title(paper, issue.number);

    protected override Vector2 WantedSize => new(640f, 760f);

    protected override void DrawBody(Rect body, Rect whole) => GazettePage.Draw(body, issue, paper, ref scroll);
}

/// <summary>
/// The Ledger's Gazette page (GZ6): the issues kept, newest first, for as many years as the almanac keeps, each opened as its page; and the paper's name, to
/// change. Shown once the first issue is typed.
/// </summary>
[StaticConstructorOnStartup]
public static class GazetteLedger
{
    public const string PageKey = "gazette";
    const float ListWidth = 260f, Row = 28f;
    static int chosen = -1;
    static Vector2 listScroll, pageScroll;

    static GazetteLedger()
    {
        LedgerPages.Register(new LedgerPage(PageKey, () => "PhobosGazette_LedgerPage".Translate().Resolve(), () => "PhobosGazette_LedgerPageTip".Translate().Resolve(),
            Draw, static () => GameComponent_PhobosGazette.Current is { Issues.Count: > 0 }));
    }

    static List<FloatMenuOption> NeedOptions() => DefDatabase<GazetteNeedDef>.AllDefsListForReading.Select(static need => new FloatMenuOption(
        "PhobosGazette_NeedOption".Translate(need.LabelCap.Named("GOOD"), ModeWord(GazetteTowns.ModeOf(need)).Named("MODE")),
        () => GazetteTowns.Cycle(need))).ToList();

    static string ModeWord(GazetteNeedMode mode) => mode switch
    {
        GazetteNeedMode.Always => "PhobosGazette_NeedAlways".Translate(),
        GazetteNeedMode.Never => "PhobosGazette_NeedNever".Translate(),
        _ => "PhobosGazette_NeedIfShort".Translate(),
    };

    static void Draw(Rect area)
    {
        if (GameComponent_PhobosGazette.Current is not { } store || store.Issues.Count == 0) return;
        IReadOnlyList<GazetteIssue> issues = store.Issues;
        if (issues.All(i => i.number != chosen)) chosen = issues[issues.Count - 1].number;
        var list = new Rect(area.x, area.y, ListWidth, area.height - 3 * 32f - 4f);
        var view = new Rect(0f, 0f, list.width - 16f, issues.Count * Row);
        Widgets.BeginScrollView(list, ref listScroll, view);
        for (int i = 0; i < issues.Count; i++)
        {
            GazetteIssue issue = issues[issues.Count - 1 - i];
            var row = new Rect(0f, i * Row, view.width, Row - 2f);
            if (issue.number == chosen) Widgets.DrawHighlightSelected(row);
            else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
            using (new TextBlock(TextAnchor.MiddleLeft))
                Widgets.Label(row.ContractedBy(4f, 0f), "PhobosGazette_LedgerRow".Translate(issue.number.Named("NUMBER"), GazetteWords.Date(issue.fromDay).Named("DATE")).Resolve().Truncate(row.width - 8f));
            if (Widgets.ButtonInvisible(row)) chosen = issue.number;
        }
        Widgets.EndScrollView();
        var rename = new Rect(area.x, area.yMax - 30f, ListWidth, 28f);
        if (Widgets.ButtonText(rename, "PhobosGazette_Rename".Translate())) Find.WindowStack.Add(new Dialog_RenameGazette(new GazetteName()));
        TooltipHandler.TipRegion(rename, "PhobosGazette_RenameTip".Translate());
        // GZ11: what the next issue asks for, good by good: if short, always, never.
        var asks = new Rect(area.x, area.yMax - 94f, ListWidth, 28f);
        if (Widgets.ButtonText(asks, "PhobosGazette_AsksButton".Translate())) Find.WindowStack.Add(new FloatMenu(NeedOptions()));
        TooltipHandler.TipRegion(asks, "PhobosGazette_AsksTip".Translate());
        // GZ10: the towns that take the paper, each to end.
        List<Settlement> subscribers = GazetteTowns.Subscribers();
        var subs = new Rect(area.x, area.yMax - 62f, ListWidth, 28f);
        if (Widgets.ButtonText(subs, "PhobosGazette_SubscribersButton".Translate(subscribers.Count.Named("COUNT")), active: subscribers.Count > 0))
            Find.WindowStack.Add(new FloatMenu(subscribers.Select(static town => new FloatMenuOption("PhobosGazette_EndOption".Translate(town.LabelCap.Named("TOWN"),
                GazetteRule.Subscription(GazetteTowns.SizeOf(town)).Named("FEE")), () => GazetteTowns.End(town))).ToList()));
        TooltipHandler.TipRegion(subs, subscribers.Count > 0 ? "PhobosGazette_SubscribersTip".Translate() : "PhobosGazette_NoSubscribers".Translate());
        if (issues.FirstOrDefault(i => i.number == chosen) is { } shown)
            GazettePage.Draw(new Rect(list.xMax + 10f, area.y, area.width - ListWidth - 10f, area.height), shown, Gazette.Name, ref pageScroll);
    }
}

/// <summary>The paper's name as the game's rename window sees it: the player's, or "The <colony> Gazette"; an empty or unchanged name gives that back.</summary>
public sealed class GazetteName : IRenameable
{
    public string BaseLabel => Gazette.DefaultName;

    public string RenamableLabel
    {
        get => Gazette.Name;
        set => Gazette.Rename(value);
    }

    public string InspectLabel => RenamableLabel;
}

public sealed class Dialog_RenameGazette : Dialog_Rename<GazetteName>
{
    public Dialog_RenameGazette(GazetteName name) : base(name) { }

    protected override int MaxNameLength => 48;

    /// <summary>An empty name gives the paper back "The <colony> Gazette".</summary>
    protected override AcceptanceReport NameIsValid(string name) => true;
}

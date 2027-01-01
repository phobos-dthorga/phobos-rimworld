using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The Ledger's Almanac page (AL3, AL5, AL6 from Radio 0.380.0; docs/development/living-economy-next.md): the living economy's years, newest first, each named by what moved the
/// most silver world-wide (or by the player, the owner's answer), and told in a few measured lines. A town the colony never heard of is told as a far-off
/// town. Presentation only: the lines are rebuilt when the economy's figures change, and renaming goes through the game's own rename window.
/// </summary>
public sealed partial class MainTabWindow_PhobosLedger
{
    const string ViewAlmanac = "almanac";

    /// <summary>Opens the Ledger at its Almanac page (PC2): the forecast window's way through, the owner's "takes you to or near the Almanac".</summary>
    public static void OpenAlmanac(Map map)
    {
        KitViews.Choose(Strip, ViewAlmanac);
        if (DefDatabase<MainButtonDef>.GetNamedSilentFail("PhobosLedger") is { } tab) Find.MainTabsRoot.SetCurrentTab(tab);
        if (Seen.Wants("radio.almanac-from-forecast", null)) Seen.Note("radio.almanac-from-forecast", null, map.Parent?.LabelCap);
    }

    /// <summary>Opens the Ledger at a page that another mod added (<see cref="Phobos.Framework.Kit.LedgerPages"/>; Radio 0.639.0).</summary>
    public static void OpenPage(string key)
    {
        KitViews.Choose(Strip, key);
        if (DefDatabase<MainButtonDef>.GetNamedSilentFail("PhobosLedger") is { } tab) Find.MainTabsRoot.SetCurrentTab(tab);
    }

    const float AlmanacListWidth = 300f, AlmanacRow = 30f, AlmanacLine = 26f, AlmanacPictureHeight = 200f;

    int almanacFor = -1, almanacChosen = -1;
    readonly List<AlmanacYear> almanacYears = new();
    readonly List<string> almanacLines = new();
    Vector2 almanacScroll;

    void DrawAlmanac(Rect area)
    {
        if (!RadioMod.Settings.livingEconomy || GameComponent_PhobosEconomy.Current is not { } store)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(area, "PhobosLedger_EconomyOff".Translate());
            return;
        }
        if (store.Version != almanacFor)
        {
            almanacFor = store.Version;
            almanacYears.Clear();
            if (store.AlmanacNow is { } now) almanacYears.Add(now);
            almanacYears.AddRange(store.Almanac.Reverse());
            if (almanacYears.All(year => year.year != almanacChosen)) almanacChosen = almanacYears.FirstOrDefault()?.year ?? -1;
            RebuildAlmanacLines();
        }
        if (almanacYears.Count == 0)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(area, "PhobosAlmanac_None".Translate());
            return;
        }
        var list = new Rect(area.x, area.y, AlmanacListWidth, area.height);
        var view = new Rect(0f, 0f, list.width - 16f, almanacYears.Count * AlmanacRow);
        Widgets.BeginScrollView(list, ref almanacScroll, view);
        for (int i = 0; i < almanacYears.Count; i++)
        {
            AlmanacYear year = almanacYears[i];
            var row = new Rect(0f, i * AlmanacRow, view.width, AlmanacRow - 2f);
            if (year.year == almanacChosen) Widgets.DrawHighlightSelected(row);
            else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
            using (new TextBlock(TextAnchor.MiddleLeft))
                Widgets.Label(row.ContractedBy(4f, 0f), (YearTitle(year) + (year.quadrums < AlmanacRule.QuadrumsAYear ? " " + "PhobosAlmanac_SoFar".Translate().Resolve() : "")).Truncate(row.width - 8f));
            if (Widgets.ButtonInvisible(row))
            {
                almanacChosen = year.year;
                RebuildAlmanacLines();
            }
        }
        Widgets.EndScrollView();
        if (almanacYears.FirstOrDefault(year => year.year == almanacChosen) is { } chosen)
            DrawAlmanacYear(new Rect(list.xMax + Gap, area.y, area.width - list.width - Gap, area.height), chosen, store);
    }

    void DrawAlmanacYear(Rect area, AlmanacYear year, GameComponent_PhobosEconomy store)
    {
        float y = area.y;
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(area.x, y, area.width - 130f, 30f), YearTitle(year));
        var rename = new Rect(area.xMax - 120f, y, 120f, 28f);
        if (Widgets.ButtonText(rename, "PhobosAlmanac_Rename".Translate()))
            Find.WindowStack.Add(new Dialog_RenameAlmanacYear(new AlmanacTitle(year, store)));
        TooltipHandler.TipRegion(rename, "PhobosAlmanac_RenameTip".Translate());
        y += 36f;
        float drawn = DrawAlmanacPicture(new Rect(area.x, y, area.width, Mathf.Min(AlmanacPictureHeight, area.height * 0.4f)), year);
        if (drawn > 0f) y += drawn + Gap;
        foreach (string line in almanacLines)
        {
            float height = Text.CalcHeight(line, area.width);
            Widgets.Label(new Rect(area.x, y, area.width, Mathf.Max(AlmanacLine, height)), line);
            y += Mathf.Max(AlmanacLine, height) + 2f;
        }
    }

    static string YearTitle(AlmanacYear year) => LivingEconomy.YearTitle(year);

    /// <summary>The chosen year's lines, written by the economy's service, the same the book and the radio use.</summary>
    void RebuildAlmanacLines()
    {
        almanacLines.Clear();
        if (almanacYears.FirstOrDefault(year => year.year == almanacChosen) is { } y) almanacLines.AddRange(LivingEconomy.AlmanacLines(y));
    }

    /// <summary>
    /// The year's picture (AL6): the world's output and its usual through the quadrums measured, with its hard and good times shaded and named. Nothing
    /// when fewer than two quadrums were measured. Draws on repaint only.
    /// </summary>
    static float DrawAlmanacPicture(Rect area, AlmanacYear year)
    {
        int first = Array.FindIndex(year.output, static v => v >= 0), last = Array.FindLastIndex(year.output, static v => v >= 0);
        if (first < 0 || last - first < 1) return 0f;
        int shown = last - first + 1;
        var outputs = new List<float>();
        var usual = new List<float>();
        var bands = new List<PhobosWidgets.GraphBand>();
        for (int i = 0; i < shown; i++)
        {
            outputs.Add((float)Math.Max(0, year.output[first + i]));
            usual.Add((float)Math.Max(0, year.usual[first + i]));
            EconomyVerdict verdict = year.verdicts[first + i];
            if (verdict == EconomyVerdict.Normal) continue;
            int to = i;
            while (to + 1 < shown && year.verdicts[first + to + 1] == verdict) to++;
            bands.Add(new(i, to, verdict == EconomyVerdict.Boom ? BoomBand : RecessionBand, LivingEconomy.VerdictLabel(verdict)));
            i = to;
        }
        float most = Mathf.Max(1f, Mathf.Max(outputs.Max(), usual.Max())) * 1.15f;
        PhobosWidgets.PeriodGraph(area, new List<PhobosWidgets.GraphSeries>
        {
            new(outputs, "PhobosLedger_EconomyOutput".Translate().Resolve(), OutputLine),
            new(usual, "PhobosLedger_EconomyTrend".Translate().Resolve(), TrendLine),
        }, bands, 0f, most, shown, "PhobosLedger_EconomyQuadrum".Translate().Resolve());
        return area.height;
    }
}

/// <summary>A year of the almanac as the game's rename window sees it: its own name, or the rule's; an empty or unchanged name gives the rule's back.</summary>
public sealed class AlmanacTitle : IRenameable
{
    readonly AlmanacYear year;
    readonly GameComponent_PhobosEconomy store;

    public AlmanacTitle(AlmanacYear year, GameComponent_PhobosEconomy store) => (this.year, this.store) = (year, store);

    public string BaseLabel => "PhobosAlmanac_Title".Translate(LivingEconomy.YearName(new AlmanacYear { year = year.year, name = year.name }).Named("NAME"), year.year.Named("YEAR")).Resolve();

    public string RenamableLabel
    {
        get => year.rename.Length > 0 ? year.rename : BaseLabel;
        set
        {
            year.rename = string.IsNullOrWhiteSpace(value) || value == BaseLabel ? "" : value.Trim();
            store.Changed();
        }
    }

    public string InspectLabel => RenamableLabel;
}

public sealed class Dialog_RenameAlmanacYear : Dialog_Rename<AlmanacTitle>
{
    public Dialog_RenameAlmanacYear(AlmanacTitle title) : base(title) { }

    protected override int MaxNameLength => 60;

    /// <summary>An empty name gives the year back the one its largest cause gave it.</summary>
    protected override AcceptanceReport NameIsValid(string name) => true;
}

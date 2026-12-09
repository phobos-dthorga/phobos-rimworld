using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The Ledger's Almanac page (AL3, AL5; docs/development/living-economy-next.md): the living economy's years, newest first, each named by what moved the
/// most silver world-wide (or by the player, the owner's answer), and told in a few measured lines. A town the colony never heard of is told as a far-off
/// town. Presentation only: the lines are rebuilt when the economy's figures change, and renaming goes through the game's own rename window.
/// </summary>
public sealed partial class MainTabWindow_PhobosLedger
{
    const string ViewAlmanac = "almanac";
    const float AlmanacListWidth = 300f, AlmanacRow = 30f, AlmanacLine = 26f, AlmanacCausesShown = 3;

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
        foreach (string line in almanacLines)
        {
            float height = Text.CalcHeight(line, area.width);
            Widgets.Label(new Rect(area.x, y, area.width, Mathf.Max(AlmanacLine, height)), line);
            y += Mathf.Max(AlmanacLine, height) + 2f;
        }
    }

    static string YearTitle(AlmanacYear year) => year.rename.Length > 0 ? year.rename
        : "PhobosAlmanac_Title".Translate(LivingEconomy.YearName(year).Named("NAME"), year.year.Named("YEAR")).Resolve();

    /// <summary>The chosen year's lines, each a figure the economy measured; a town the colony never heard of is a far-off town (AL5).</summary>
    void RebuildAlmanacLines()
    {
        almanacLines.Clear();
        if (almanacYears.FirstOrDefault(year => year.year == almanacChosen) is not { } y) return;
        static string Who(AlmanacMention m) => m.Heard ? m.Name : "PhobosAlmanac_FarTown".Translate().Resolve();
        static string When(AlmanacMention m) => ((Quadrum)Math.Clamp(m.Quadrum, 0, 3)).Label();
        almanacLines.Add("PhobosAlmanac_World".Translate(y.worldHard.Named("HARD"), y.worldGood.Named("GOOD"), y.quadrums.Named("QUADRUMS")).Resolve());
        var causes = Enumerable.Range(1, y.weights.Length - 1).Where(i => Math.Abs(y.weights[i]) >= 1).OrderByDescending(i => Math.Abs(y.weights[i])).Take((int)AlmanacCausesShown).ToList();
        if (causes.Count > 0)
            almanacLines.Add("PhobosAlmanac_Moved".Translate(causes.Select(i => "PhobosAlmanac_MovedPart".Translate(LivingEconomy.CauseText((EconomyCause)i).Named("CAUSE"),
                ((int)Math.Abs(y.weights[i])).Named("SILVER"), (y.weights[i] < 0 ? "PhobosAlmanac_Lost" : "PhobosAlmanac_Gained").Translate().Named("WAY")).Resolve()).ToCommaList(useAnd: true).Named("PARTS")).Resolve());
        if (y.worst is { Figure: < 0 } worst)
            almanacLines.Add("PhobosAlmanac_Worst".Translate(Who(worst).Named("TOWN"), LivingEconomy.GapText(worst.Figure).Named("GAP"), When(worst).Named("QUADRUM"), LivingEconomy.CauseText(worst.Cause).Named("CAUSE")).Resolve());
        if (y.best is { Figure: > 0 } best)
            almanacLines.Add("PhobosAlmanac_Best".Translate(Who(best).Named("TOWN"), LivingEconomy.GapText(best.Figure).Named("GAP"), When(best).Named("QUADRUM"), LivingEconomy.CauseText(best.Cause).Named("CAUSE")).Resolve());
        if (y.longestBoom is { } boom)
            almanacLines.Add("PhobosAlmanac_Boom".Translate(Who(boom).Named("TOWN"), ((int)boom.Figure).Named("COUNT"), When(boom).Named("QUADRUM")).Resolve());
        foreach (AlmanacMention turned in y.turned)
            almanacLines.Add("PhobosAlmanac_Turned".Translate(Who(turned).Named("FACTION"), LivingEconomy.VerdictLabel((EconomyVerdict)(int)turned.Figure).Named("VERDICT"), When(turned).Named("QUADRUM")).Resolve());
        if (y.frostTowns > 0) almanacLines.Add("PhobosAlmanac_Frost".Translate(y.frostTowns.Named("COUNT")).Resolve());
        if (y.nuclearTowns > 0) almanacLines.Add("PhobosAlmanac_Nuclear".Translate(y.nuclearTowns.Named("COUNT")).Resolve());
        if (y.fallen > 0) almanacLines.Add("PhobosAlmanac_Fallen".Translate(y.fallen.Named("COUNT")).Resolve());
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

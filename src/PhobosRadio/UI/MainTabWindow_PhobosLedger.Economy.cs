using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Interface;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The Ledger's Economy page (Radio 0.367.0; docs/development/living-economy.md, EC6): the world, each faction, and the towns the colony has heard of,
/// each with its times, its output against its usual and a small line of it; the chosen one drawn large over the quadrums, with its trend, its good and
/// hard times shaded and named, and what moved it each quadrum. A town's figures show once heard on the radio, told in a letter or by a trader (the
/// owner's card 9). Presentation only: the rows are rebuilt only when the economy's figures change.
/// </summary>
public sealed partial class MainTabWindow_PhobosLedger
{
    const string ViewEconomy = "economy";
    const float EconomyListWidth = 380f, EconomyRow = 30f;

    static readonly Color BoomBand = new(0.36f, 0.72f, 0.36f, 0.16f), RecessionBand = new(0.85f, 0.35f, 0.30f, 0.18f),
        OutputLine = new(0.45f, 0.70f, 0.95f), TrendLine = new(0.85f, 0.85f, 0.85f, 0.7f);

    sealed record EconomyRowData(string Key, string Name, EconomyPlace Place, bool Town);

    readonly List<EconomyRowData> economyRows = new();
    int economyFor = -1, economyHidden;
    bool economyAllFor;
    string? economyChosen;
    Vector2 economyScroll;

    /// <summary>The rows: the world, the factions, then the towns heard of, nearest a home first.</summary>
    void RebuildEconomy()
    {
        int version = GameComponent_PhobosEconomy.Current?.Version ?? -1;
        if (version == economyFor && economyAllFor == RadioMod.Settings.economyAllKnown) return;
        (economyFor, economyAllFor) = (version, RadioMod.Settings.economyAllKnown);
        economyRows.Clear();
        economyHidden = 0;
        if (LivingEconomy.World is { outputs.Count: >= 1 } world)
            economyRows.Add(new(GameComponent_PhobosEconomy.WorldKey, "PhobosLedger_EconomyWorld".Translate().Resolve(), world, false));
        foreach (Faction faction in Find.FactionManager.AllFactionsVisibleInViewOrder)
            if (!faction.IsPlayer && LivingEconomy.Of(faction) is { outputs.Count: >= 1 } place) economyRows.Add(new(LivingEconomy.KeyOf(faction), faction.Name, place, false));
        List<PlanetTile> homes = SkyPlans.Homes();
        float Nearest(Settlement town) => homes.Count == 0 ? 0f : homes.Min(home => WorldPlaces.TilesApart(home, town.Tile));
        foreach (Settlement town in Find.WorldObjects.Settlements.Where(LivingEconomy.Counts).OrderBy(Nearest))
        {
            if (LivingEconomy.Of(town) is not { outputs.Count: >= 1 } place) continue;
            if (LivingEconomy.KnownCount(place) < 1)
            {
                economyHidden++;
                continue;
            }
            economyRows.Add(new(LivingEconomy.KeyOf(town), town.LabelCap, place, true));
        }
        // Test row 2163: no town the colony has not heard of has a row.
        int towns = economyRows.Count(static row => row.Town), unheard = economyRows.Count(static row => row.Town && LivingEconomy.KnownCount(row.Place) < 1);
        if (economyHidden > 0 && Seen.WantsResult("radio.economy-hidden", unheard == 0))
            Seen.Result("radio.economy-hidden", unheard == 0, null, null, null, new[] { new KeyValuePair<string, double>("shown", towns), new KeyValuePair<string, double>("hidden", economyHidden) });
        if (economyChosen == null || economyRows.All(row => row.Key != economyChosen)) economyChosen = economyRows.FirstOrDefault()?.Key;
    }

    void DrawEconomy(Rect area)
    {
        if (!RadioMod.Settings.livingEconomy)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(area, "PhobosLedger_EconomyOff".Translate());
            return;
        }
        RebuildEconomy();
        if (economyRows.Count == 0)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(area, "PhobosLedger_EconomyNone".Translate());
            return;
        }
        var list = new Rect(area.x, area.y, EconomyListWidth, area.height);
        float footer = economyHidden > 0 ? 40f : 0f;
        var listArea = new Rect(list.x, list.y, list.width, list.height - footer);
        var view = new Rect(0f, 0f, listArea.width - 16f, economyRows.Count * EconomyRow);
        Widgets.BeginScrollView(listArea, ref economyScroll, view);
        for (int i = 0; i < economyRows.Count; i++)
        {
            float top = i * EconomyRow;
            if (!KitRows.InView(top, EconomyRow, economyScroll, listArea.height)) continue;
            DrawEconomyRow(new Rect(0f, top, view.width, EconomyRow - 2f), economyRows[i]);
        }
        Widgets.EndScrollView();
        if (footer > 0f)
            using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
                Widgets.Label(new Rect(list.x, list.yMax - footer + 4f, list.width, footer - 4f), "PhobosLedger_EconomyHidden".Translate(economyHidden.Named("COUNT")));
        if (economyRows.FirstOrDefault(row => row.Key == economyChosen) is { } chosen)
            DrawEconomyDetail(new Rect(list.xMax + Gap, area.y, area.width - list.width - Gap, area.height), chosen);
    }

    /// <summary>The figures of a place the colony may see: all of a faction's and the world's, and a town's as far as it has heard.</summary>
    static int Shown(EconomyRowData row) => row.Town ? LivingEconomy.KnownCount(row.Place) : row.Place.outputs.Count;

    void DrawEconomyRow(Rect row, EconomyRowData data)
    {
        if (data.Key == economyChosen) Widgets.DrawHighlightSelected(row);
        else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
        int shown = Shown(data);
        EconomyPlace place = data.Place;
        EconomyVerdict verdict = shown >= 1 ? place.verdicts[shown - 1] : EconomyVerdict.Normal;
        var trend = place.Trends(RadioRulesDef.Current.economy);
        double gap = shown >= 1 ? EconomyRule.Gap(place.outputs[shown - 1], trend[shown - 1]) : 0;
        using (new TextBlock(TextAnchor.MiddleLeft))
        {
            Widgets.Label(new Rect(row.x + 4f, row.y, 150f, row.height), data.Name.Truncate(146f));
            using (new TextBlock(GameFont.Tiny, VerdictColour(verdict)))
                Widgets.Label(new Rect(row.x + 156f, row.y, 90f, row.height), LivingEconomy.VerdictLabel(verdict) + " " + LivingEconomy.GapText(gap));
        }
        List<float> values = place.outputs.Take(shown).Select(static v => (float)v).ToList();
        if (values.Count >= 2) PhobosWidgets.Sparkline(new Rect(row.xMax - 100f, row.y + 5f, 96f, row.height - 10f), values, 0f, values.Max() * 1.1f, OutputLine);
        TooltipHandler.TipRegion(row, "PhobosLedger_EconomyRowTip".Translate(data.Name.Named("NAME")));
        if (Widgets.ButtonInvisible(row)) economyChosen = data.Key;
    }

    static Color VerdictColour(EconomyVerdict verdict) => verdict switch
    {
        EconomyVerdict.Boom => KitColours.Good,
        EconomyVerdict.Recession => KitColours.Bad,
        _ => KitColours.Quiet,
    };

    /// <summary>The chosen place large: output and trend over the quadrums, its times shaded and named, what moved it marked; and its last quadrums in words.</summary>
    void DrawEconomyDetail(Rect area, EconomyRowData data)
    {
        EconomyFigures f = RadioRulesDef.Current.economy;
        EconomyPlace place = data.Place;
        int shown = Shown(data);
        float y = area.y;
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(area.x, y, area.width, 30f), data.Name);
        y += 32f;
        List<double> trends = place.Trends(f);
        if (shown >= 1)
        {
            string line = "PhobosLedger_EconomyNow".Translate(LivingEconomy.VerdictLabel(place.verdicts[shown - 1]).Named("VERDICT"),
                ((int)place.outputs[shown - 1]).Named("OUTPUT"), ((int)trends[shown - 1]).Named("TREND")).Resolve();
            if (data.Town && place.heardTo >= 0 && !RadioMod.Settings.economyAllKnown && GameComponent_PhobosEconomy.Current is { } store && store.Quadrum > place.heardTo + 1)
                line += " " + "PhobosLedger_EconomyOld".Translate((store.Quadrum - place.heardTo - 1).Named("QUADRUMS")).Resolve();
            Widgets.Label(new Rect(area.x, y, area.width, 24f), line);
            y += 26f;
        }
        if (data.Town && Find.WorldObjects.Settlements.FirstOrDefault(town => LivingEconomy.KeyOf(town) == data.Key) is { } town)
        {
            string loans = "PhobosLedger_EconomyLoans".Translate(LivingEconomy.Hardship(town).ToString("0.00").Named("HARDSHIP")).Resolve();
            if (LivingEconomy.Besieged(town)) loans += " " + "PhobosLedger_EconomyBesieged".Translate().Resolve();
            if (ForecastTrade.LedgerLine(town) is { } forecasts) loans += " " + forecasts;
            if (SeaForecasts.LedgerLine(town) is { } seaForecasts) loans += " " + seaForecasts;
            if (LivingEconomy.PeopleLine(town) is { } people) loans += " " + people;
            if (LivingEconomy.SeaLine(town) is { } sea) loans += " " + sea;
            if (LivingEconomy.GoodsLine(town) is { } goods) loans += " " + goods;
            using (new TextBlock(GameFont.Tiny, KitColours.Quiet)) Widgets.Label(new Rect(area.x, y, area.width, 20f), loans);
            y += 22f;
        }
        float graphHeight = Mathf.Min(260f, area.yMax - y - 120f);
        if (shown >= 2 && graphHeight > 80f)
        {
            var outputs = place.outputs.Take(shown).Select(static v => (float)v).ToList();
            var trendLine = trends.Take(shown).Select(static v => (float)v).ToList();
            var bands = new List<PhobosWidgets.GraphBand>();
            for (int i = 0; i < shown; i++)
            {
                EconomyVerdict verdict = place.verdicts[i];
                if (verdict == EconomyVerdict.Normal) continue;
                int to = i;
                while (to + 1 < shown && place.verdicts[to + 1] == verdict) to++;
                bands.Add(new(i, to, verdict == EconomyVerdict.Boom ? BoomBand : RecessionBand, LivingEconomy.VerdictLabel(verdict)));
                i = to;
            }
            var marks = new List<CurveMark>();
            for (int i = 0; i < shown; i++)
                if (place.causes[i] != EconomyCause.None)
                    marks.Add(new CurveMark(i - (shown - 1), LivingEconomy.CauseText(place.causes[i]).CapitalizeFirst(), place.causes[i] is EconomyCause.GoodHarvest or EconomyCause.TradeUp or EconomyCause.Supplied or EconomyCause.GoodsPlenty ? KitColours.Good : KitColours.Caution));
            float most = Mathf.Max(1f, Mathf.Max(outputs.Max(), trendLine.Max())) * 1.15f;
            PhobosWidgets.PeriodGraph(new Rect(area.x, y, area.width, graphHeight), new List<PhobosWidgets.GraphSeries>
            {
                new(outputs, "PhobosLedger_EconomyOutput".Translate().Resolve(), OutputLine),
                new(trendLine, "PhobosLedger_EconomyTrend".Translate().Resolve(), TrendLine),
            }, bands, 0f, most, shown, "PhobosLedger_EconomyQuadrum".Translate().Resolve(), "", marks);
            y += graphHeight + Gap;
        }
        // What moved it, newest first: the owner's rule that every turn can be traced to its cause.
        using (new TextBlock(GameFont.Tiny))
        {
            for (int i = shown - 1; i >= 0 && y + 18f <= area.yMax; i--)
            {
                int ago = shown - 1 - i;
                string when = ago == 0 ? "PhobosLedger_EconomyLast".Translate().Resolve() : "PhobosLedger_EconomyAgo".Translate((ago + 1).Named("QUADRUMS")).Resolve();
                Widgets.Label(new Rect(area.x, y, area.width, 18f), "PhobosLedger_EconomyWhy".Translate(when.Named("WHEN"), LivingEconomy.VerdictLabel(place.verdicts[i]).Named("VERDICT"),
                    LivingEconomy.GapText(EconomyRule.Gap(place.outputs[i], trends[i])).Named("GAP"), LivingEconomy.CauseText(place.causes[i]).Named("CAUSE")).Resolve());
                y += 18f;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The last prices every town has sent, side by side (Radio 0.191.0; docs/development/radio-mail.md, ML23): a row for each thing, a column for each town, the nearest first. The best
/// price in a row has a frame round it; a town that has had new stock since is faded, as its prices may no longer stand. Presentation only: <see cref="TownPrices"/> keeps them.
/// <para>Cost: nothing while shut. Open, the rows are put together again every <see cref="ReadTicks"/> ticks or when a sheet has come, and only those on screen are drawn.</para>
/// </summary>
public sealed class Window_PriceList : Window
{
    const string Key = "The price list window";
    const int ReadTicks = 250;
    const float NameWide = 250f, TownWide = 122f, RowHigh = 34f, HeadHigh = 78f;
    static readonly Color Soft = new(0.74f, 0.77f, 0.79f), RowFill = new(1f, 1f, 1f, 0.03f);

    sealed record Row(ThingDef Thing, int Have, PriceLine?[] Lines, int Best, PriceTurn[] Turns);

    readonly Map home;
    readonly QuickSearchWidget search = new();
    readonly List<PriceSheet> towns = new();
    readonly List<Row> rows = new();
    bool buying = true;
    int readTick = -99999, version = -1;
    string searched = "";
    Vector2 scroll;
    /// <summary>The thing whose earlier lists are shown below (Radio 0.216.0); null for none.</summary>
    ThingDef? picked;
    readonly PricePastView pastView = new();

    Window_PriceList(Map home)
    {
        this.home = home;
        doCloseX = true;
        doCloseButton = true;
        draggable = true;
        resizeable = true;
        closeOnClickedOutside = true;
        absorbInputAroundWindow = false;
        forcePause = false;
    }

    public override Vector2 InitialSize => new(Mathf.Min(980f, Verse.UI.screenWidth - 40f), Mathf.Min(720f, Verse.UI.screenHeight - 60f));

    public static void Open(Map home)
    {
        Find.WindowStack.TryRemove(typeof(Window_PriceList), doCloseSound: false);
        Find.WindowStack.Add(new Window_PriceList(home));
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (!home.IsPlayerHome || !Find.Maps.Contains(home)) { Close(); return; }
        if (UiGuard.Resting(Key)) { UiGuard.Fallback(inRect); return; }
        try { Draw(inRect); } catch (Exception e) { UiGuard.Report(Key, e); }
    }

    // ---- Reading ----

    void Read()
    {
        int now = Find.TickManager.TicksGame;
        string looked = search.filter.Text;
        if (now - readTick < ReadTicks && now >= readTick && version == TownPrices.Version && searched == looked) return;
        (readTick, version, searched) = (now, TownPrices.Version, looked);
        towns.Clear();
        towns.AddRange(TownPrices.Sheets.Where(static sheet => sheet.town is { Destroyed: false }).OrderBy(sheet => Find.WorldGrid.ApproxDistanceInTiles(home.Tile, sheet.town!.Tile)));
        rows.Clear();
        foreach (ThingDef thing in towns.SelectMany(sheet => sheet.Lines(buying)).Select(static line => line.thing!).Distinct())
        {
            if (looked.Length > 0 && thing.label.IndexOf(looked, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
            PriceLine?[] lines = towns.Select(sheet => sheet.Lines(buying).Find(line => line.thing == thing)).ToArray();
            rows.Add(new Row(thing, HomeReports.InStore(home, thing), lines, AskedRule.Best(lines.Select(static line => line?.price ?? 0f).ToList(), buying),
                towns.Select(sheet => TownPrices.PastOf(sheet.town!, buying)?.Turn(thing.defName) ?? PriceTurn.Same).ToArray()));
        }
        // What can be compared first, and of that by name.
        rows.SortBy(static row => -row.Lines.Count(static line => line != null), static row => row.Thing.label);
        search.noResultsMatched = rows.Count == 0 && looked.Length > 0;
        if (towns.Count > 1 && Seen.Wants("radio.price-compare", null, buying ? "sell" : "pay"))
            Seen.Note("radio.price-compare", null, towns.Count + " towns, " + rows.Count(static row => row.Best >= 0) + " with a best", buying ? "sell" : "pay", new[] { new KeyValuePair<string, double>("towns", towns.Count) });
    }

    // ---- Drawing ----

    void Draw(Rect inRect)
    {
        Read();
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 40f, 34f), "PhobosRadioAsk_PriceListTitle".Translate());
        float y = inRect.y + 38f, x = inRect.x;
        void Side(bool which, string label, string tip)
        {
            float wide;
            using (new TextBlock(GameFont.Tiny)) wide = Mathf.Max(130f, Text.CalcSize(label).x + 24f);
            if (PhobosRows.Toggle(new Rect(x, y, wide, 26f), label, buying == which, tip))
            {
                buying = which;
                readTick = -99999;
                scroll = Vector2.zero;
            }
            x += wide + 6f;
        }
        Side(true, "PhobosRadioAsk_SideSell".Translate().Resolve(), "PhobosRadioAsk_SideSellTip".Translate().Resolve());
        Side(false, "PhobosRadioAsk_SidePay".Translate().Resolve(), "PhobosRadioAsk_SidePayTip".Translate().Resolve());
        search.OnGUI(new Rect(inRect.xMax - 220f, y, 220f, QuickSearchWidget.WidgetHeight), () => readTick = -99999);
        y += 34f;
        float below = picked != null ? PricePastView.Height + 6f : 0f;
        var body = new Rect(inRect.x, y, inRect.width, inRect.yMax - CloseButSize.y - 34f - y - below);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(inRect.x, body.yMax + below + 4f, inRect.width, 20f), "PhobosRadioAsk_PriceListFoot".Translate());
        if (picked is { } thing)
        {
            var past = new Rect(inRect.x, body.yMax + 6f, inRect.width, PricePastView.Height);
            pastView.Draw(past, thing, buying, towns);
            if (Widgets.CloseButtonFor(past)) picked = null;
        }
        if (towns.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Soft)) Widgets.Label(body.ContractedBy(40f), "PhobosRadioAsk_PriceListEmpty".Translate());
            return;
        }
        var outer = new Rect(body.x + NameWide, body.y + HeadHigh, body.width - NameWide, body.height - HeadHigh);
        var view = new Rect(0f, 0f, Mathf.Max(towns.Count * TownWide, outer.width - 16f), rows.Count * RowHigh);
        int first = Mathf.Max(0, (int)(scroll.y / RowHigh)), last = Mathf.Min(rows.Count - 1, (int)((scroll.y + outer.height) / RowHigh));
        // The towns along the top go sideways with the table, the things down its side up and down with it.
        Widgets.BeginGroup(new Rect(outer.x, body.y, outer.width - 16f, HeadHigh));
        for (int i = 0; i < towns.Count; i++) Town(new Rect(i * TownWide - scroll.x, 0f, TownWide - 4f, HeadHigh - 4f), towns[i]);
        Widgets.EndGroup();
        Widgets.BeginGroup(new Rect(body.x, outer.y, NameWide, outer.height - 16f));
        for (int i = first; i <= last; i++) Thing(new Rect(0f, i * RowHigh - scroll.y, NameWide - 6f, RowHigh - 2f), rows[i]);
        Widgets.EndGroup();
        Widgets.BeginScrollView(outer, ref scroll, view);
        for (int i = first; i <= last; i++)
        {
            Widgets.DrawBoxSolid(new Rect(0f, i * RowHigh, view.width, RowHigh - 2f), RowFill);
            for (int t = 0; t < towns.Count; t++) Cell(new Rect(t * TownWide, i * RowHigh, TownWide - 4f, RowHigh - 2f), rows[i], t);
        }
        Widgets.EndScrollView();
    }

    void Town(Rect rect, PriceSheet sheet)
    {
        bool old = TownPrices.AgeOf(sheet) == PriceAge.Old;
        Settlement town = sheet.town!;
        Widgets.DrawBoxSolid(rect, RowFill);
        Widgets.DrawHighlightIfMouseover(rect);
        if (town.Faction is { } faction)
        {
            GUI.color = faction.Color;
            GUI.DrawTexture(new Rect(rect.x + 4f, rect.y + 4f, 16f, 16f), faction.def.FactionIcon);
            GUI.color = Color.white;
        }
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, old ? Soft : Color.white)) Widgets.Label(new Rect(rect.x + 24f, rect.y + 1f, rect.width - 26f, 22f), town.LabelCap.Truncate(rect.width - 28f));
        string age = ((int)Math.Max(0L, Find.TickManager.TicksAbs - sheet.at)).ToStringTicksToPeriod(allowSeconds: false, shortForm: true);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft))
        {
            Widgets.Label(new Rect(rect.x + 5f, rect.y + 22f, rect.width - 8f, 18f), "PhobosRadioAsk_TownAway".Translate(WorldDistance.Text(WorldDistance.Km(home.Tile, town.Tile)).Named("KM")));
            Widgets.Label(new Rect(rect.x + 5f, rect.y + 38f, rect.width - 8f, 18f), "PhobosRadioAsk_TownSilver".Translate(sheet.silver.ToString("N0").Named("SILVER")));
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, old ? PhobosWidgets.Caution : Soft))
            Widgets.Label(new Rect(rect.x + 5f, rect.y + 54f, rect.width - 8f, 18f), (old ? "PhobosRadioAsk_TownOld" : "PhobosRadioAsk_TownAge").Translate(age.Named("TIME")));
        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, (old ? "PhobosRadioAsk_TownOldTip" : "PhobosRadioAsk_TownTip").Translate(town.LabelCap.Named("TOWN"), age.Named("TIME")) + SilverSoFar(town));
        if (Widgets.ButtonInvisible(rect)) CameraJumper.TryJumpAndSelect(town);
    }

    void Thing(Rect rect, Row row)
    {
        Widgets.DrawBoxSolid(rect, RowFill);
        if (row.Thing == picked) Widgets.DrawHighlightSelected(rect);
        Widgets.DrawHighlightIfMouseover(rect);
        Widgets.DefIcon(new Rect(rect.x + 4f, rect.y + 3f, 26f, 26f), row.Thing);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(rect.x + 36f, rect.y - 1f, rect.width - 40f, 22f), row.Thing.LabelCap.Resolve().Truncate(rect.width - 42f));
        using (new TextBlock(GameFont.Tiny, TextAnchor.LowerLeft, Soft)) Widgets.Label(new Rect(rect.x + 36f, rect.yMax - 17f, rect.width - 40f, 18f), "PhobosRadioAsk_YouHave".Translate(row.Have.ToString("N0").Named("COUNT")));
        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, row.Thing.DescriptionDetailed + "\n\n" + "PhobosRadioPast_PickTip".Translate().Resolve());
        if (Widgets.ButtonInvisible(rect)) picked = picked == row.Thing ? null : row.Thing;
    }

    void Cell(Rect rect, Row row, int town)
    {
        if (row.Lines[town] is not { } line) return;
        bool old = TownPrices.AgeOf(towns[town]) == PriceAge.Old, best = row.Best == town;
        string price = (line.from ? "PhobosRadioAsk_PriceFrom" : "PhobosRadioAsk_Price").Translate(TownPrices.Text(line.price).Named("PRICE")).Resolve();
        using (new TextBlock(GameFont.Small, TextAnchor.UpperCenter, old ? Soft : best ? PhobosWidgets.Good : Color.white)) Widgets.Label(new Rect(rect.x, rect.y - 1f, rect.width, 22f), best ? "<b>" + price + "</b>" : price);
        if (buying)
            using (new TextBlock(GameFont.Tiny, TextAnchor.LowerCenter, Soft)) Widgets.Label(new Rect(rect.x, rect.yMax - 17f, rect.width, 18f), "x" + line.count.ToString("N0"));
        Turned(rect, row.Turns[town]);
        if (!best) return;
        GUI.color = PhobosWidgets.Good;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;
        TooltipHandler.TipRegion(rect, (buying ? "PhobosRadioAsk_BestBuyTip" : "PhobosRadioAsk_BestSellTip").Translate());
    }

    /// <summary>The silver a town had on each list so far, the last first.</summary>
    static string SilverSoFar(Settlement town) => TownPrices.PastOf(town, buying: true) is { Lists.Count: > 1 } past
        ? "\n\n" + "PhobosRadioPast_Silver".Translate(string.Join(", ", past.Lists.Reverse().Select(static list => list.Price.ToString("N0"))).Named("SILVER")).Resolve() : "";

    /// <summary>An arrow where a price is well off what it was on the lists before, green where that is good for the colony (Radio 0.216.0).</summary>
    void Turned(Rect rect, PriceTurn turn)
    {
        if (turn == PriceTurn.Same) return;
        bool up = turn == PriceTurn.Dearer;
        var mark = new Rect(rect.xMax - 17f, rect.y + 3f, 13f, 13f);
        GUI.color = up == buying ? PhobosWidgets.Caution : PhobosWidgets.Good;
        GUI.DrawTexture(mark, up ? TexButton.ReorderUp : TexButton.ReorderDown);
        GUI.color = Color.white;
        TooltipHandler.TipRegion(mark.ExpandedBy(4f), (up ? "PhobosRadioPast_Dearer" : "PhobosRadioPast_Cheaper").Translate());
    }
}

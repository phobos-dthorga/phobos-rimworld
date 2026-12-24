using Phobos.Framework.WorldMap;
using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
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
public sealed class Window_PriceList : KitPanel
{
    const int ReadTicks = 250;
    const float NameWide = 250f, TownWide = 122f, RowHigh = 34f, HeadHigh = 78f;
    static readonly Color Soft = KitColours.Quiet, RowFill = new(1f, 1f, 1f, 0.03f);

    /// <summary>The name of the list of things compared, as saves and other mods know it (<see cref="PhobosLists"/>). Its rows are <see cref="PriceRow"/>.</summary>
    public const string ThingsList = "PhobosRadio.Prices.Things";

    readonly Map home;
    readonly List<PriceSheet> towns = new();
    readonly List<PriceRow> rows = new();
    PhobosListBar<PriceRow>? bar;
    bool buying = true;
    int readTick = -99999, version = -1, rowsVersion;
    Vector2 scroll;
    /// <summary>The thing whose earlier lists are shown below (Radio 0.216.0); null for none.</summary>
    ThingDef? picked;
    readonly PricePastView pastView = new();

    Window_PriceList(Map home)
    {
        this.home = home;
        doCloseButton = true;
        resizeable = true;
    }

    protected override Vector2 WantedSize => new(980f, 720f);

    protected override string Title => "PhobosRadioAsk_PriceListTitle".Translate();

    public static void Open(Map home)
    {
        KitWindow.Open(new Window_PriceList(home));
    }

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        if (!WorldPlaces.PlayersPlace(home) || !Find.Maps.Contains(home)) { Close(); return; }
        Draw(inRect);
    }

    // ---- Reading ----

    void Read()
    {
        int now = Find.TickManager.TicksGame;
        if (now - readTick < ReadTicks && now >= readTick && version == TownPrices.Version) return;
        (readTick, version) = (now, TownPrices.Version);
        rowsVersion++;
        towns.Clear();
        towns.AddRange(TownPrices.Sheets.Where(static sheet => sheet.town is { Destroyed: false }).OrderBy(sheet => WorldPlaces.TilesApart(home.Tile, sheet.town!.Tile)));
        rows.Clear();
        foreach (ThingDef thing in towns.SelectMany(sheet => sheet.Lines(buying)).Select(static line => line.thing!).Distinct())
        {
            PriceLine?[] lines = towns.Select(sheet => sheet.Lines(buying).Find(line => line.thing == thing)).ToArray();
            rows.Add(new PriceRow(thing, HomeReports.InStore(home, thing), lines, AskedRule.Best(lines.Select(static line => line?.price ?? 0f).ToList(), buying),
                towns.Select(sheet => TownPrices.PastOf(sheet.town!, buying)?.Turn(thing.defName) ?? PriceTurn.Same).ToArray()));
        }
        // What can be compared first, and of that by name: how the list starts, until another order is chosen.
        rows.SortBy(static row => -row.Listed, static row => row.Name);
        Bar.SetFilters(Filters(), "type");
        if (towns.Count > 1 && Seen.Wants("radio.price-compare", null, buying ? "sell" : "pay"))
            Seen.Note("radio.price-compare", null, towns.Count + " towns, " + rows.Count(static row => row.Best >= 0) + " with a best", buying ? "sell" : "pay", new[] { new KeyValuePair<string, double>("towns", towns.Count) });
    }

    PhobosListBar<PriceRow> Bar => bar ??= new PhobosListBar<PriceRow>(ThingsList, new[]
    {
        ListOrder<PriceRow>.Given("usual", "PhobosRadioList_MostTowns".Translate()),
        new("name", "PhobosRadioList_ByName".Translate(), static (a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase)),
        // The best price is the highest when selling and the lowest when buying, so the bar's turn button is what puts either end first.
        new("best", "PhobosRadioList_ByBestPrice".Translate(), static (a, b) => a.BestPrice.CompareTo(b.BestPrice), reversedFirst: true),
        new("gap", "PhobosRadioList_ByGap".Translate(), static (a, b) => a.Gap.CompareTo(b.Gap), reversedFirst: true),
        new("store", "PhobosRadioList_ByInStore".Translate(), static (a, b) => a.Have.CompareTo(b.Have), reversedFirst: true),
    }, static (row, looked) => ListViewRule.Matches(looked, row.Name, row.Type), static (a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase),
        () => scroll = new Vector2(scroll.x, 0f));

    /// <summary>What can be ticked: whether you have any, whether more than one town lists it, and the types of goods the lists hold now.</summary>
    List<ListFilter<PriceRow>> Filters()
    {
        var filters = new List<ListFilter<PriceRow>>();
        ListViewRule.AddPair(filters, "store", "PhobosRadioList_GroupStore".Translate(), "PhobosRadioList_InStore".Translate(), "PhobosRadioList_NotInStore".Translate(), static row => row.Have > 0);
        ListViewRule.AddPair(filters, "listed", "PhobosRadioList_GroupListed".Translate(), "PhobosRadioList_SeveralTowns".Translate(), "PhobosRadioList_OneTown".Translate(), static row => row.Listed > 1);
        string group = "PhobosRadioList_GroupType".Translate();
        foreach (string type in rows.Select(static row => row.Type).Distinct().OrderBy(static type => type, StringComparer.CurrentCultureIgnoreCase))
            filters.Add(new ListFilter<PriceRow>("type", group, type, type, row => row.Type == type));
        return filters;
    }

    // ---- Drawing ----

    void Draw(Rect inRect)
    {
        Read();
        PhobosListBar<PriceRow> things = Bar;
        things.Refresh(rows, rowsVersion);
        IReadOnlyList<PriceRow> shown = things.Shown;
        float y = inRect.y, x = inRect.x;
        void Side(bool which, string label, string tip)
        {
            float wide;
            using (new TextBlock(GameFont.Tiny)) wide = Mathf.Max(130f, Text.CalcSize(label).x + 24f);
            if (KitRows.Toggle(new Rect(x, y, wide, 26f), label, buying == which, tip))
            {
                buying = which;
                readTick = -99999;
                scroll = Vector2.zero;
            }
            x += wide + 6f;
        }
        Side(true, "PhobosRadioAsk_SideSell".Translate().Resolve(), "PhobosRadioAsk_SideSellTip".Translate().Resolve());
        Side(false, "PhobosRadioAsk_SidePay".Translate().Resolve(), "PhobosRadioAsk_SidePayTip".Translate().Resolve());
        // The bar sits to the right of the two sides: its search box beside them, its order and what is ticked beneath.
        float barWide = Mathf.Min(460f, inRect.xMax - x - 12f);
        y += Mathf.Max(34f, things.Draw(new Rect(inRect.xMax - barWide, y, barWide, 0f)) + 4f);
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
        if (shown.Count == 0 && rows.Count > 0)
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Soft)) Widgets.Label(new Rect(body.x, body.y + HeadHigh, body.width, 60f), "PhobosRadioList_NoneShownRows".Translate());
        var outer = new Rect(body.x + NameWide, body.y + HeadHigh, body.width - NameWide, body.height - HeadHigh);
        var view = new Rect(0f, 0f, Mathf.Max(towns.Count * TownWide, outer.width - 16f), shown.Count * RowHigh);
        int first = Mathf.Max(0, (int)(scroll.y / RowHigh)), last = Mathf.Min(shown.Count - 1, (int)((scroll.y + outer.height) / RowHigh));
        // The towns along the top go sideways with the table, the things down its side up and down with it.
        Widgets.BeginGroup(new Rect(outer.x, body.y, outer.width - 16f, HeadHigh));
        for (int i = 0; i < towns.Count; i++) Town(new Rect(i * TownWide - scroll.x, 0f, TownWide - 4f, HeadHigh - 4f), towns[i]);
        Widgets.EndGroup();
        Widgets.BeginGroup(new Rect(body.x, outer.y, NameWide, outer.height - 16f));
        for (int i = first; i <= last; i++) Thing(new Rect(0f, i * RowHigh - scroll.y, NameWide - 6f, RowHigh - 2f), shown[i]);
        Widgets.EndGroup();
        Widgets.BeginScrollView(outer, ref scroll, view);
        for (int i = first; i <= last; i++)
        {
            Widgets.DrawBoxSolid(new Rect(0f, i * RowHigh, view.width, RowHigh - 2f), RowFill);
            for (int t = 0; t < towns.Count; t++) Cell(new Rect(t * TownWide, i * RowHigh, TownWide - 4f, RowHigh - 2f), shown[i], t);
        }
        Widgets.EndScrollView();
    }

    void Town(Rect rect, PriceSheet sheet)
    {
        bool old = TownPrices.AgeOf(sheet) == PriceAge.Old;
        Settlement town = sheet.town!;
        // Test row 1320: a town drawn as old, how long after its day for new stock, and how many are.
        if (old && Seen.Wants("radio.price-old"))
            Seen.Note("radio.price-old", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("hoursPast", (Find.TickManager.TicksAbs - sheet.restockAt) / (double)GenDate.TicksPerHour),
                new KeyValuePair<string, double>("old", towns.Count(static each => TownPrices.AgeOf(each) == PriceAge.Old)), new KeyValuePair<string, double>("towns", towns.Count) });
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

    void Thing(Rect rect, PriceRow row)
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

    void Cell(Rect rect, PriceRow row, int town)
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

/// <summary>
/// One thing in the price comparison (<see cref="Window_PriceList.ThingsList"/>), with what each town charges or pays for it. Public so that another mod can add an
/// order or a filter to that list (<see cref="PhobosLists"/>); its figures are worked out once, when the lists are read.
/// </summary>
public sealed class PriceRow
{
    public PriceRow(ThingDef thing, int have, PriceLine?[] lines, int best, PriceTurn[] turns)
    {
        (Thing, Have, Lines, Best, Turns) = (thing, have, lines, best, turns);
        Name = thing.label ?? thing.defName;
        Type = thing.FirstThingCategory?.LabelCap.Resolve() ?? "";
        float low = float.MaxValue, high = 0f;
        foreach (PriceLine? line in lines)
        {
            if (line == null) continue;
            Listed++;
            low = Mathf.Min(low, line.price);
            high = Mathf.Max(high, line.price);
        }
        BestPrice = best >= 0 && lines[best] is { } won ? won.price : Listed > 0 ? high : 0f;
        Gap = Listed > 1 ? high - low : 0f;
    }

    /// <summary>The thing.</summary>
    public ThingDef Thing { get; }

    /// <summary>Its name, as the list shows and orders it.</summary>
    public string Name { get; }

    /// <summary>The type of goods it is, by the game's first category for it; empty where it has none.</summary>
    public string Type { get; }

    /// <summary>How many of it the home has in store.</summary>
    public int Have { get; }

    /// <summary>Each town's line for it, in the window's order of towns; null where a town does not list it.</summary>
    public PriceLine?[] Lines { get; }

    /// <summary>Which town has the best price, or under 0 when there is nothing to compare.</summary>
    public int Best { get; }

    /// <summary>Whether each town's price went up or down since its list before.</summary>
    public PriceTurn[] Turns { get; }

    /// <summary>How many towns list it.</summary>
    public int Listed { get; }

    /// <summary>The best price for it, in silver: the highest paid when you sell, the lowest charged when you buy. The only price where one town lists it.</summary>
    public float BestPrice { get; }

    /// <summary>The silver between the dearest and the cheapest town; 0 where only one lists it.</summary>
    public float Gap { get; }
}

using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// One thing on the towns' earlier lists, below the price list (Radio 0.216.0; docs/development/history-views.md, HV5): a line for each town of what it cost, and of how many they had. Presentation only:
/// <see cref="TownPrices"/> keeps them.
/// <para>Cost: laid out when a thing is picked, a list has come or an hour has gone by, while the window is open.</para>
/// </summary>
sealed class PricePastView
{
    public const float Height = 176f;
    const float Labels = 110f, Legend = 190f, TitleHigh = 24f;

    static readonly Color[] Inks = { new(0.55f, 0.78f, 1f), new(0.95f, 0.75f, 0.35f), new(0.55f, 0.9f, 0.55f), new(0.95f, 0.5f, 0.45f), new(0.8f, 0.63f, 1f), new(0.45f, 0.85f, 0.85f), new(0.95f, 0.6f, 0.8f),
        new(0.8f, 0.8f, 0.8f) };
    static readonly Color Soft = KitColours.Quiet;

    sealed record Past(ThingDef Thing, bool Buying, int Version, int Hour, int From, int To, int Every, List<(string Town, Color Ink, string Lists)> Towns, List<StripLine> Prices, float Least, float Most,
        List<StripLine> Counts, float MostCount);

    Past? kept;
    Vector2 scroll, legendScroll;

    public void Draw(Rect rect, ThingDef thing, bool buying, IReadOnlyList<PriceSheet> towns)
    {
        int now = Find.TickManager.TicksGame, hour = now / GenDate.TicksPerHour;
        if (kept is not { } past || past.Thing != thing || past.Buying != buying || past.Version != TownPrices.Version || past.Hour != hour) kept = past = LayOut(thing, buying, towns, now, hour);
        Widgets.DrawBoxSolid(rect, new Color(0f, 0f, 0f, 0.22f));
        Rect inner = rect.ContractedBy(6f);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(inner.x, inner.y, inner.width - 30f, TitleHigh), (buying ? "PhobosRadioPast_TitleSell" : "PhobosRadioPast_TitlePay")
            .Translate(thing.LabelCap.Named("THING")));
        if (past.Prices.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Soft)) Widgets.Label(inner, "PhobosRadioPast_None".Translate());
            return;
        }
        float wide = inner.width - Legend - 8f, y = inner.y + TitleHigh, high = inner.yMax - y - TimeStrip.HeadHeight;
        TimeStrip.Draw(new Rect(inner.x, y, wide, TimeStrip.HeadHeight), System.Array.Empty<StripRow>(), past.From, past.To, Labels, past.Every, tick => tick == past.To ? "PhobosRadar_Now".Translate().Resolve()
            : "PhobosRadio_Ago".Translate((past.To - tick).ToStringTicksToPeriod(allowSeconds: false, shortForm: false, canUseDecimals: false, allowYears: true).Named("TIME")).Resolve(), ref scroll);
        y += TimeStrip.HeadHeight;
        float priceHigh = past.Counts.Count > 0 ? (high - 4f) * 0.55f : high;
        TimeStrip.Line(new Rect(inner.x, y, wide, priceHigh), "PhobosRadioPast_Price".Translate(TownPrices.Text(past.Least).Named("LEAST"), TownPrices.Text(past.Most).Named("MOST")), "PhobosRadioPast_PriceTip".Translate(),
            past.Prices, past.From, past.To, Labels, past.Every, past.Least, past.Most);
        if (past.Counts.Count > 0)
            TimeStrip.Line(new Rect(inner.x, y + priceHigh + 4f, wide, high - priceHigh - 4f), "PhobosRadioPast_Count".Translate(past.MostCount.ToString("N0").Named("MOST")), "PhobosRadioPast_CountTip".Translate(),
                past.Counts, past.From, past.To, Labels, past.Every, 0f, past.MostCount);

        // Whose line is whose.
        var legend = new Rect(inner.xMax - Legend, inner.y + TitleHigh, Legend, inner.height - TitleHigh);
        var view = new Rect(0f, 0f, Legend - 16f, past.Towns.Count * 20f);
        Widgets.BeginScrollView(legend, ref legendScroll, view);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft))
            for (int i = 0; i < past.Towns.Count; i++)
            {
                (string town, Color ink, string lists) = past.Towns[i];
                var row = new Rect(0f, i * 20f, view.width, 20f);
                Widgets.DrawBoxSolid(new Rect(2f, row.center.y - 2f, 12f, 4f), ink);
                Widgets.Label(new Rect(20f, row.y, row.width - 20f, 20f), town.Truncate(row.width - 22f));
                TooltipHandler.TipRegion(row, lists);
            }
        Widgets.EndScrollView();
        if (Seen.Wants("radio.price-past", null, buying ? "sell" : "pay"))
            Seen.Note("radio.price-past", null, thing.label + ", " + past.Towns.Count + " towns", buying ? "sell" : "pay", new[] { new KeyValuePair<string, double>("lists", past.Prices.Max(static line => line.Points.Count)) });
    }

    static Past LayOut(ThingDef thing, bool buying, IReadOnlyList<PriceSheet> towns, int now, int hour)
    {
        var names = new List<(string, Color, string)>();
        List<StripLine> prices = new(), counts = new();
        int first = now;
        float least = float.MaxValue, most = 0f, mostCount = 0f;
        // An hour since the year nought as a tick of the game.
        int Tick(int at) => GenDate.TickAbsToGame(at * GenDate.TicksPerHour);
        string When(int tick) => "PhobosRadio_Ago".Translate(Mathf.Max(0, now - tick).ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve();
        foreach (PriceSheet sheet in towns)
        {
            if (sheet.town is not { } town || TownPrices.PastOf(town, buying) is not { } past || past.Of(thing.defName).Count == 0) continue;
            Color ink = Inks[names.Count % Inks.Length];
            List<PriceAt> each = past.OnEach(thing.defName);
            first = Mathf.Min(first, Tick(each[0].Hour));
            names.Add((town.LabelCap, ink, "PhobosRadioPast_OnLists".Translate(town.LabelCap.Named("TOWN"), past.Of(thing.defName).Count.Named("ON"), each.Count.Named("LISTS")).Resolve()));
            // What was not on a list had no price that day, yet the line goes on: it is a price they ask now and then.
            List<StripPoint> cost = past.Of(thing.defName).Select(at => new StripPoint(Tick(at.Hour), (float)at.Price)).ToList();
            foreach (StripPoint point in cost) (least, most) = (Mathf.Min(least, point.Value), Mathf.Max(most, point.Value));
            string name = town.LabelCap;
            prices.Add(new StripLine(ink, cost, point => "PhobosRadioPast_PointPrice".Translate(name.Named("TOWN"), When(point.Tick).Named("WHEN"), TownPrices.Text(point.Value).Named("PRICE")).Resolve()));
            if (!buying) continue;
            List<StripPoint> had = each.Select(at => new StripPoint(Tick(at.Hour), at.Count)).ToList();
            mostCount = Mathf.Max(mostCount, had.Max(static point => point.Value));
            counts.Add(new StripLine(ink, had, point => (point.Value < 0.5f ? "PhobosRadioPast_PointNone" : "PhobosRadioPast_PointCount")
                .Translate(name.Named("TOWN"), When(point.Tick).Named("WHEN"), point.Value.ToString("N0").Named("COUNT")).Resolve()));
        }
        // So that a price that never moved is a line through the middle, and one that did is not all cliffs.
        float room = Mathf.Max((most - least) * 0.15f, most * 0.05f);
        int span = Mathf.Max(15 * GenDate.TicksPerDay, (int)((now - first) * 1.03f));
        return new Past(thing, buying, TownPrices.Version, hour, now - span, now, TownYearsRule.Every(span / GenDate.TicksPerDay) * GenDate.TicksPerDay, names, prices, Mathf.Max(0f, least - room), most + room, counts,
            Mathf.Max(1f, mostCount));
    }
}

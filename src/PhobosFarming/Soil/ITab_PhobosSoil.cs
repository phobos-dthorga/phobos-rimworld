using System;
using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Soil;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Farming;

/// <summary>
/// A growing zone's Soil tab (Farming 0.9.0): what care adds to its harvest and what would add more, what the last test found, and what may be spread. Presentation
/// only; every change goes through <see cref="SoilCare"/>. The harvest's shares are always shown, so the player sees what their work is worth; the soil's own figures
/// only as the last test found them.
/// </summary>
public class ITab_PhobosSoil : KitTab
{
    const float TabWidth = 460f, Inset = 12f, RowHeight = 24f, BarHeight = 12f, NameWidth = 130f, FigureWidth = 96f;
    const float ScaleFrom = 3.5f, ScaleTo = 8.5f, ScaleHeight = 18f;

    static readonly Color Mark = new(1f, 1f, 1f, 0.95f);
    static readonly Color ClayBar = new(0.55f, 0.42f, 0.24f);

    float contentHeight = 420f;

    public ITab_PhobosSoil() => labelKey = "PhobosFarming_SoilTab";

    protected override float Width => TabWidth;
    protected override float WantedHeight => contentHeight + 2f * Inset;

    Zone_Growing? Zone => SelObject as Zone_Growing;

    public override bool IsVisible => Zone is { } zone && SoilCare.Covers(zone);

    protected override void DrawTab(Rect rect)
    {
        if (Zone is not { } zone || SoilCare.Of(zone) is not { } soil) return;
        float y = Inset, width = TabWidth - 2f * Inset;
        Harvest(zone, soil, ref y, width);
        Found(zone, soil, ref y, width);
        Care(zone, soil, ref y, width);
        contentHeight = y - Inset;
    }

    static void Harvest(Zone_Growing zone, FieldSoil soil, ref float y, float width)
    {
        SoilFigures f = PhobosSoilRulesDef.Current.figures;
        ThingDef crop = zone.GetPlantDefToGrow();
        SoilNeed need = SoilCare.NeedOf(crop);
        SoilShares shares = SoilCare.SharesOf(zone, soil, crop);
        PhobosWidgets.Section(ref y, Inset, width, "PhobosFarming_SoilAdds".Translate(crop.label.Named("CROP"), Plus(shares.Factor - 1).Named("SHARE")).Resolve());
        Step(ref y, width, "PhobosFarming_SoilTilled", shares.Tilled, f.ploughedAdds);
        Step(ref y, width, "PhobosFarming_SoilNitrogen", shares.Nitrogen, f.nitrogenAdds, need.Nitrogen <= 0 ? "PhobosFarming_SoilLegume" : null);
        Step(ref y, width, "PhobosFarming_SoilPhosphorus", shares.Phosphorus, f.phosphorusAdds);
        Step(ref y, width, "PhobosFarming_SoilPotassium", shares.Potassium, f.potassiumAdds);
        Step(ref y, width, "PhobosFarming_SoilAcidity", shares.Acidity, f.acidityAdds);
        Step(ref y, width, "PhobosFarming_SoilHumus", shares.Carbon, f.carbonAdds);
        Step(ref y, width, "PhobosFarming_SoilMulch", shares.Cover, SoilCare.CoverAdds(zone));
        y += 6f;
    }

    static string Plus(double share) => "+" + ((float)share).ToStringPercent("0.#");

    /// <summary>One step of care: its name, how much of its share is earned, and the figure out of the most it can give. Its tooltip says what earns it.</summary>
    static void Step(ref float y, float width, string key, double share, double most, string? instead = null)
    {
        var row = new Rect(Inset, y, width, RowHeight);
        Widgets.DrawHighlightIfMouseover(row);
        TooltipHandler.TipRegion(row, (key + "Desc").Translate());
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(row.x + 4f, y, NameWidth, RowHeight), key.Translate());
        var bar = new Rect(row.x + NameWidth + 4f, y + (RowHeight - BarHeight) / 2f, width - NameWidth - FigureWidth - 12f, BarHeight);
        float met = most <= 0 ? 0f : Mathf.Clamp01((float)(share / most));
        if (instead != null)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, PhobosWidgets.Off)) Widgets.Label(new Rect(bar.x, y, row.xMax - bar.x, RowHeight), instead.Translate());
        }
        else
        {
            KitRows.ThinBar(bar, met, met >= 0.95f ? PhobosWidgets.Good : met > 0.05f ? PhobosWidgets.Caution : PhobosWidgets.Off);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight))
                Widgets.Label(new Rect(row.xMax - FigureWidth, y, FigureWidth - 4f, RowHeight), "PhobosFarming_SoilOutOf".Translate(Plus(share).Named("NOW"), Plus(most).Named("MOST")));
        }
        y += RowHeight;
    }

    static void Found(Zone_Growing zone, FieldSoil soil, ref float y, float width)
    {
        if (soil.reading is not { } reading)
        {
            PhobosWidgets.Section(ref y, Inset, width, "PhobosFarming_SoilUntested".Translate().Resolve());
            y += PhobosWidgets.WrappedLine(Inset + 4f, y, width - 8f, "PhobosFarming_SoilUntestedWords".Translate().Resolve()) + 8f;
            return;
        }
        string ago = (Find.TickManager.TicksGame - reading.tick).ToStringTicksToPeriod(allowSeconds: false);
        PhobosWidgets.Section(ref y, Inset, width, "PhobosFarming_SoilTestedAgo".Translate(ago.Named("AGO")).Resolve());
        PhScale(reading.ph, ref y, width);
        SoilNeed need = SoilCare.NeedOf(zone.GetPlantDefToGrow());
        float tile = (width - 3f * 6f) / 4f, yTile = y;
        Tile(0, SoilNutrient.Nitrogen, "PhobosFarming_SoilNitrogen");
        Tile(1, SoilNutrient.Phosphorus, "PhobosFarming_SoilPhosphorus");
        Tile(2, SoilNutrient.Potassium, "PhobosFarming_SoilPotassium");
        KitRows.Tile(new Rect(Inset + 3f * (tile + 6f), y, tile, 40f), "PhobosFarming_SoilHumus".Translate(), "PhobosFarming_SoilPerCent".Translate(reading.carbon.ToString("0.0").Named("N")),
            ClayBar, "PhobosFarming_SoilHumusFound".Translate().Resolve());
        y += 48f;

        void Tile(int i, SoilNutrient nutrient, string key)
        {
            float there = reading.Of(nutrient), wants = (float)need.Of(nutrient);
            Color colour = wants <= 0f || there >= wants ? PhobosWidgets.Good : there >= wants * 0.5f ? PhobosWidgets.Caution : PhobosWidgets.Bad;
            KitRows.Tile(new Rect(Inset + i * (tile + 6f), yTile, tile, 40f), key.Translate(), "PhobosFarming_SoilGrams".Translate(there.ToString("0.0").Named("N")), colour,
                "PhobosFarming_SoilGramsDesc".Translate(there.ToString("0.0").Named("N"), wants.ToString("0.0").Named("WANTS"), zone.GetPlantDefToGrow().label.Named("CROP")).Resolve());
        }
    }

    /// <summary>The colours of the indicator in the kit, from red through green to blue, with a mark where the field's reading lies and a line under what suits crops.</summary>
    static void PhScale(float ph, ref float y, float width)
    {
        const int Parts = 50;
        var scale = new Rect(Inset, y, width, ScaleHeight);
        for (int i = 0; i < Parts; i++)
        {
            float at = (i + 0.5f) / Parts;
            Widgets.DrawBoxSolid(new Rect(scale.x + scale.width * i / Parts, scale.y, scale.width / Parts + 1f, scale.height), Color.HSVToRGB(0.02f + 0.6f * at, 0.75f, 0.72f));
        }
        Widgets.DrawBox(scale);
        SoilFigures f = PhobosSoilRulesDef.Current.figures;
        float X(double at) => scale.x + scale.width * Mathf.InverseLerp(ScaleFrom, ScaleTo, (float)at);
        Widgets.DrawBoxSolid(new Rect(X(f.goodFromPh), scale.yMax + 2f, X(f.goodToPh) - X(f.goodFromPh), 3f), PhobosWidgets.Good);
        Widgets.DrawBoxSolid(new Rect(X(ph) - 2f, scale.y - 3f, 4f, scale.height + 6f), Color.black);
        Widgets.DrawBoxSolid(new Rect(X(ph) - 1f, scale.y - 2f, 2f, scale.height + 4f), Mark);
        TooltipHandler.TipRegion(scale.ExpandedBy(4f), "PhobosFarming_SoilPhDesc".Translate());
        y = scale.yMax + 7f;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            Widgets.Label(new Rect(Inset + 4f, y, width, RowHeight), "PhobosFarming_SoilPh".Translate(ph.ToString("0.0").Named("PH"), SoilWords.Acidity(ph).Named("ACIDITY")));
        y += RowHeight + 2f;
    }

    static void Care(Zone_Growing zone, FieldSoil soil, ref float y, float width)
    {
        PhobosWidgets.Section(ref y, Inset, width, "PhobosFarming_SoilCareHeading".Translate().Resolve());
        // Four switches in two rows of two, so each label has room in any language.
        float half = (width - 6f) / 2f, right = Inset + half + 6f;
        if (KitRows.Switch(new Rect(Inset, y, half, 24f), "PhobosFarming_GizmoFeed".Translate(), soil.feed, "PhobosFarming_GizmoFeedDesc".Translate())) SoilCare.SetFeed(zone, !soil.feed);
        if (KitRows.Switch(new Rect(right, y, half, 24f), "PhobosFarming_GizmoLime".Translate(), soil.lime,
            "PhobosFarming_GizmoLimeDesc".Translate(SoilCare.RetestDays.Named("DAYS")))) SoilCare.SetLime(zone, !soil.lime);
        y += 28f;
        if (KitRows.Switch(new Rect(Inset, y, half, 24f), "PhobosFarming_GizmoMulch".Translate(), soil.mulch,
            "PhobosFarming_GizmoMulchDesc".Translate(SoilCare.CoverOn(zone).ToStringPercent().Named("COVER"), SoilCare.CoverAdds(zone).ToStringPercent().Named("ADDS"))))
            SoilCare.SetMulch(zone, !soil.mulch);
        if (KitRows.Switch(new Rect(right, y, half, 24f), "PhobosFarming_GizmoTest".Translate(), soil.testNow, "PhobosFarming_GizmoTestDesc".Translate()))
            SoilCare.SetTestNow(zone, !soil.testNow);
        y += 30f;
        foreach (ThingDef goods in SoilGoods.ByHand)
        {
            var row = new Rect(Inset, y, width, RowHeight);
            Widgets.DrawHighlightIfMouseover(row);
            Widgets.ThingIcon(new Rect(row.x + 2f, y, RowHeight, RowHeight), goods);
            bool may = !soil.barred.Contains(goods), was = may;
            Widgets.CheckboxLabeled(new Rect(row.x + RowHeight + 8f, y, width - RowHeight - 10f, RowHeight),
                "PhobosFarming_SoilMaySpread".Translate(goods.label.Named("GOODS"), zone.Map.resourceCounter.GetCount(goods).Named("COUNT")), ref may);
            TooltipHandler.TipRegion(row, Gives(goods));
            if (may != was) SoilCare.SetBarred(zone, goods, !may);
            y += RowHeight;
        }
        y += 4f;
        y += PhobosWidgets.WrappedLine(Inset + 4f, y, width - 8f, Doing(zone, soil)) + 4f;
    }

    /// <summary>What a sack of it holds, as a sack says it: the shares of nitrogen, phosphorus and potassium, and what it does against acid.</summary>
    static string Gives(ThingDef goods)
    {
        SoilGood good = SoilGoods.Of(goods)!;
        var lines = new List<string> { goods.LabelCap.Resolve() };
        if (good.Feeds)
        {
            lines.Add("PhobosFarming_SoilHolds".Translate(Share(good.nitrogen + good.slowNitrogen).Named("N"), Share(good.phosphorus).Named("P"), Share(good.potassium).Named("K")).Resolve());
        }
        if (good.lime > 0) lines.Add("PhobosFarming_SoilLimes".Translate(((float)good.lime).ToString("0.0#").Named("TIMES")).Resolve());
        if (good.Covers) lines.Add("PhobosFarming_SoilCovers".Translate().Resolve());
        return string.Join("\n", lines);

        static string Share(double share) => ((float)share).ToStringPercent("0.#");
    }

    static string Doing(Zone_Growing zone, FieldSoil soil)
    {
        if (SoilCare.WorkOn(zone, soil) is { what: { } what } work)
        {
            float kilograms = work.grams * zone.Cells.Count / 1000f;
            return "PhobosFarming_SoilDoing".Translate(what.label.Named("GOODS"), kilograms.ToString("0.#").Named("KG"), SoilCare.DoneShare(zone, soil, work).ToStringPercent().Named("DONE")).Resolve();
        }
        if (SoilCare.WantsTest(soil)) return "PhobosFarming_SoilAwaitsTest".Translate().Resolve();
        if (soil.lacks is { } lacks) return "PhobosFarming_SoilLacks".Translate(lacks.label.Named("GOODS")).Resolve();
        return (soil.feed || soil.lime || soil.mulch ? "PhobosFarming_SoilContent" : "PhobosFarming_SoilNoOrders").Translate().Resolve();
    }
}

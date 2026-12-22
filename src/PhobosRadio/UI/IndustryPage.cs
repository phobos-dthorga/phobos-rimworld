using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The Ledger's Industry page (Radio 0.518.0; docs/development/world-industry.md, IN47, slice 1 "watch only"): what each town the colony has heard of makes
/// and lacks, by family, its share met against its usual, and how many deals it buys and sells by. <b>Found out by listening</b>, as the Economy page is:
/// a town's figures are those of the last quadrum the colony heard of it, so a far town's are old, and say how old. Its halls and works, why it started them and what it would build but cannot, come from the mod that keeps them (Radio 0.543.0). Your own halls join it in a later slice.
/// Presentation only: rows are rebuilt when the pass or the colony's hearing changes (<see cref="WorldIndustry.Version"/>), never each frame.
/// </summary>
[StaticConstructorOnStartup]
static class IndustryPage
{
    const string Key = "industry";
    const float ListWidth = 330f, Row = 44f, Gap = 10f, Line = 24f;
    /// <summary>How many families a row names as made and as lacked.</summary>
    const int RowFamilies = 3;
    /// <summary>A change from the usual share met smaller than this is "as usual" [A].</summary>
    const double ChangeShown = 0.05;
    /// <summary>A price factor nearer 1 than this is "usual" (Radio 0.519.0) [A].</summary>
    const double PriceShown = 0.02;

    sealed record RowData(string Key, string Name, IndustryHeard Heard, string Line, Settlement Town);

    static readonly List<RowData> rows = new();
    static int rowsFor = -1;
    static string? chosen;
    static Vector2 listScroll, detailScroll;

    static IndustryPage() => LedgerPages.Register(new LedgerPage(Key, static () => "PhobosIndustry_PageLabel".Translate().Resolve(),
        static () => "PhobosIndustry_PageTip".Translate().Resolve(), Draw, static () => Verse.Current.Game != null && WorldIndustry.Enabled));

    static void Rebuild()
    {
        if (rowsFor == WorldIndustry.Version) return;
        rowsFor = WorldIndustry.Version;
        rows.Clear();
        IReadOnlyList<GoodsFamilyFigures> families = GoodsFamilies.Figures;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (!WorldIndustry.Heard.TryGetValue(LivingEconomy.KeyOf(town), out IndustryHeard? heard)) continue;
            string made = Named(families, heard.Sums.Makes, RowFamilies);
            string lacks = Named(families, Lacks(heard.Sums), RowFamilies);
            string line = lacks.Length == 0 ? "PhobosIndustry_RowMakes".Translate(made.Named("MADE")).Resolve()
                : "PhobosIndustry_RowMakesLacks".Translate(made.Named("MADE"), lacks.Named("LACKS")).Resolve();
            rows.Add(new RowData(LivingEconomy.KeyOf(town), town.LabelCap, heard, line, town));
        }
        rows.Sort(static (a, b) => string.CompareOrdinal(a.Name, b.Name));
        if (chosen == null || rows.All(row => row.Key != chosen)) chosen = rows.FirstOrDefault()?.Key;
    }

    /// <summary>Each family's lack, in silver: what is needed less what is at hand, from its share met.</summary>
    static double[] Lacks(IndustryTownSums sums) => sums.Needs.Select((need, i) => need * (1.0 - (i < sums.Met.Length ? sums.Met[i] : 1.0))).ToArray();

    /// <summary>The families with the most of a figure, by label, largest first; none with nothing.</summary>
    static string Named(IReadOnlyList<GoodsFamilyFigures> families, double[] figures, int most) => string.Join(", ",
        Enumerable.Range(0, System.Math.Min(families.Count, figures.Length)).Where(i => figures[i] > 0.5).OrderByDescending(i => figures[i]).Take(most)
            .Select(i => WorldIndustry.FamilyLabel(families[i].Key)));

    static void Draw(Rect area)
    {
        if (!RadioMod.Settings.livingEconomy || !RadioMod.Settings.worldIndustry)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(area, "PhobosIndustry_Off".Translate());
            return;
        }
        Rebuild();
        if (rows.Count == 0)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(area, "PhobosIndustry_None".Translate());
            return;
        }
        if (Seen.Wants("radio.industry-page", null)) Seen.Note("radio.industry-page", null, rows.Count.ToString(), null, new[] { new KeyValuePair<string, double>("towns", rows.Count) });
        var list = new Rect(area.x, area.y, ListWidth, area.height);
        var view = new Rect(0f, 0f, list.width - 16f, rows.Count * Row);
        Widgets.BeginScrollView(list, ref listScroll, view);
        for (int i = 0; i < rows.Count; i++)
        {
            RowData data = rows[i];
            var row = new Rect(0f, i * Row, view.width, Row - 2f);
            if (data.Key == chosen) Widgets.DrawHighlightSelected(row);
            else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
            Widgets.Label(new Rect(row.x + 4f, row.y, row.width - 8f, 22f), data.Name.Truncate(row.width - 8f));
            using (new TextBlock(GameFont.Tiny, KitColours.Quiet)) Widgets.Label(new Rect(row.x + 4f, row.y + 21f, row.width - 8f, 20f), data.Line.Truncate(row.width - 8f));
            if (Widgets.ButtonInvisible(row)) chosen = data.Key;
        }
        Widgets.EndScrollView();
        if (rows.FirstOrDefault(row => row.Key == chosen) is { } shown)
            DrawDetail(new Rect(list.xMax + Gap, area.y, area.width - list.width - Gap, area.height), shown);
    }

    static void DrawDetail(Rect area, RowData data)
    {
        IReadOnlyList<GoodsFamilyFigures> families = GoodsFamilies.Figures;
        IndustryTownSums sums = data.Heard.Sums;
        int count = System.Math.Min(families.Count, sums.Makes.Length);
        int old = (GameComponent_PhobosEconomy.Current?.Quadrum ?? data.Heard.Quadrum + 1) - data.Heard.Quadrum - 1;
        IReadOnlyList<string> works = old <= 0 ? IndustryHalls.Lines(data.Town) : System.Array.Empty<string>();
        var view = new Rect(0f, 0f, area.width - 16f, 32f + Line * (count + 9) + works.Sum(line => Text.CalcHeight(line, area.width - 16f)));
        Widgets.BeginScrollView(area, ref detailScroll, view);
        float y = 0f, w = view.width;
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(0f, y, w, 32f), data.Name);
        y += 32f;
        using (new TextBlock(GameFont.Small, KitColours.Quiet))
            Widgets.Label(new Rect(0f, y, w, Line), (old <= 0 ? "PhobosIndustry_HeardNow".Translate() : "PhobosIndustry_HeardOld".Translate(old.Named("QUADRUMS")))
                + " " + "PhobosIndustry_Deals".Translate(data.Heard.Buys.Named("BUYS"), data.Heard.Sells.Named("SELLS")));
        y += Line + 4f;
        // What it has put by for works (slice 3, piece 3), told only with this quadrum's news, as a far town's purse is not heard of.
        if (old <= 0 && Phobos.Framework.Initiatives.TownPurses.Kept)
        {
            using (new TextBlock(GameFont.Small, KitColours.Quiet))
                Widgets.Label(new Rect(0f, y, w, Line), "PhobosIndustry_WorksPurse".Translate(((float)Phobos.Framework.Initiatives.TownPurses.Has(data.Town)).ToStringMoney().Named("SILVER")));
            y += Line;
            float given = (float)Phobos.Framework.Initiatives.TownPurses.Given(data.Town);
            if (given >= 1f)
            {
                using (new TextBlock(GameFont.Small, KitColours.Quiet)) Widgets.Label(new Rect(0f, y, w, Line), "PhobosIndustry_WorksPurseGiven".Translate(given.ToStringMoney().Named("SILVER")));
                y += Line;
            }
        }
        // Its halls and works (slice 3, piece 5), with the same quadrum's news: their words are the mod's that keeps them.
        foreach (string line in works)
        {
            float tall = Text.CalcHeight(line, w);
            Widgets.Label(new Rect(0f, y, w, tall), line);
            y += tall;
        }
        if (works.Count > 0) y += 6f;
        float c1 = w * 0.26f, c2 = w * 0.13f, cu = w * 0.22f;
        bool priced = data.Heard.Prices is { Length: > 0 };
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
        {
            Widgets.Label(new Rect(0f, y, c1, Line), "PhobosIndustry_ColFamily".Translate());
            Widgets.Label(new Rect(c1, y, c2, Line), "PhobosIndustry_ColMakes".Translate());
            Widgets.Label(new Rect(c1 + c2, y, c2, Line), "PhobosIndustry_ColNeeds".Translate());
            Widgets.Label(new Rect(c1 + c2 * 2, y, c2, Line), "PhobosIndustry_ColMet".Translate());
            Widgets.Label(new Rect(c1 + c2 * 3, y, cu, Line), "PhobosIndustry_ColUsual".Translate());
            Widgets.Label(new Rect(c1 + c2 * 3 + cu, y, w - c1 - c2 * 3 - cu, Line), "PhobosIndustry_ColPrice".Translate());
        }
        y += Line;
        for (int i = 0; i < count; i++)
        {
            if (sums.Makes[i] < 0.5 && sums.Needs[i] < 0.5) continue;
            double met = i < sums.Met.Length ? sums.Met[i] : 1.0, change = i < sums.Change.Length ? sums.Change[i] : 0.0;
            string usual = !sums.Learnt ? "PhobosIndustry_UsualLearning".Translate().Resolve()
                : System.Math.Abs(change) < ChangeShown ? "PhobosIndustry_UsualSame".Translate().Resolve()
                : (change > 0 ? "PhobosIndustry_UsualBetter" : "PhobosIndustry_UsualWorse").Translate(((float)System.Math.Abs(change)).ToStringPercent().Named("SHARE")).Resolve();
            using (new TextBlock(GameFont.Small))
            {
                Widgets.Label(new Rect(0f, y, c1, Line), WorldIndustry.FamilyLabel(families[i].Key).CapitalizeFirst());
                Widgets.Label(new Rect(c1, y, c2, Line), ((float)sums.Makes[i]).ToStringMoney());
                Widgets.Label(new Rect(c1 + c2, y, c2, Line), ((float)sums.Needs[i]).ToStringMoney());
                using (new TextBlock(met < 0.999 ? KitColours.Caution : Color.white)) Widgets.Label(new Rect(c1 + c2 * 2, y, c2, Line), ((float)met).ToStringPercent());
                Widgets.Label(new Rect(c1 + c2 * 3, y, cu, Line), usual);
                if (priced && i < data.Heard.Prices!.Length)
                    Widgets.Label(new Rect(c1 + c2 * 3 + cu, y, w - c1 - c2 * 3 - cu, Line), PriceText(data.Heard.Prices[i]));
            }
            y += Line;
        }
        y += 6f;
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet)) Widgets.Label(new Rect(0f, y, w, Line * 2), "PhobosIndustry_Foot".Translate());
        Widgets.EndScrollView();
        if (priced && Seen.Wants("radio.industry-prices", null))
            Seen.Note("radio.industry-prices", null, RadioMod.Settings.worldIndustryReach.ToString(), null, new[]
            {
                new KeyValuePair<string, double>("low", data.Heard.Prices!.Min()), new KeyValuePair<string, double>("high", data.Heard.Prices!.Max()),
            });
    }

    /// <summary>A price factor as the page shows it: dear, cheap or usual, with its figure ("dear (1.14)").</summary>
    static string PriceText(double factor)
    {
        string figure = factor.ToString("0.00");
        if (factor >= 1.0 + PriceShown) return "PhobosIndustry_PriceDear".Translate(figure.Named("FACTOR")).Resolve();
        if (factor <= 1.0 - PriceShown) return "PhobosIndustry_PriceCheap".Translate(figure.Named("FACTOR")).Resolve();
        return "PhobosIndustry_PriceUsual".Translate(figure.Named("FACTOR")).Resolve();
    }
}

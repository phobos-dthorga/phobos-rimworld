using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A town's years on its tab (Radio 0.214.0; docs/development/history-views.md, HV3): when it was silent, which sets came and went, who held it, what came down on it, what the colony did; and below, on the
/// same times, how its savings went. Only what the colony knows (<see cref="TownYears"/>). Presentation only.
/// <para>Cost: laid out once for a town, and again when a town changed or an hour has gone by, while its tab is open.</para>
/// </summary>
static class TownYearsView
{
    const float Title = 26f, Labels = 150f, Savings = 44f, Top = 10f;

    static readonly Color Silent = new(0.95f, 0.8f, 0.45f), Good = new(0.55f, 0.9f, 0.55f), Own = new(0.6f, 0.78f, 1f), Bad = new(0.95f, 0.45f, 0.4f), Faint = new(0.62f, 0.66f, 0.7f);

    sealed record Years(int Town, int Version, int Hour, int From, int To, List<StripRow> Rows, StripLine? Savings, string SavingsTip);

    static Years? kept;
    static Vector2 scroll;

    public static float HeightFor(Settlement town)
    {
        Years years = Of(town);
        return years.Rows.Count == 0 && years.Savings == null ? 0f
            : Top + Title + TimeStrip.HeightFor(years.Rows.Count) + (years.Savings == null ? 0f : Savings + 4f);
    }

    public static void Draw(Settlement town, Rect rect)
    {
        Years years = Of(town);
        Widgets.DrawLineHorizontal(rect.x, rect.y + Top / 2f, rect.width);
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(rect.x, rect.y + Top, rect.width, Title), "PhobosRadioTown_YearsTitle".Translate());
        Text.Anchor = TextAnchor.UpperLeft;
        int every = TownYearsRule.Every((years.To - years.From) / GenDate.TicksPerDay) * GenDate.TicksPerDay;
        var strip = new Rect(rect.x, rect.y + Top + Title, rect.width, TimeStrip.HeightFor(years.Rows.Count));
        TimeStrip.Draw(strip, years.Rows, years.From, years.To, Labels, every, tick => tick == years.To ? "PhobosRadar_Now".Translate().Resolve() : Ago(years.To - tick), ref scroll);
        if (years.Savings != null)
            TimeStrip.Line(new Rect(rect.x, strip.yMax + 4f, rect.width, Savings), "PhobosRadioTown_YearsSavings".Translate(), years.SavingsTip, new[] { years.Savings }, years.From, years.To, Labels, every, 0f, 1f);
        if (Seen.Wants("radio.town-years")) Seen.Note("radio.town-years", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("marks", years.Rows.Sum(static row => row.Marks.Count)) });
        // Test row 1813: the rows drawn with their marks, and whether the last mark of the owners' row names who holds the town now.
        if (years.Rows.Find(static row => row.Key == "Owners") is { } owners && Seen.Wants("radio.town-years-owners"))
            Seen.Note("radio.town-years-owners", null, town.LabelCap + ": " + string.Join(", ", years.Rows.Select(static row => row.Key + " " + row.Marks.Count)), null, new[]
            {
                new KeyValuePair<string, double>("owners", owners.Marks.Count),
                new KeyValuePair<string, double>("namesHolder", TownHolders.Of(town)?.Name is { Length: > 0 } holder && owners.Marks[owners.Marks.Count - 1].Tip.Contains(holder) ? 1 : 0),
            });
    }

    static string Ago(int ticks) => "PhobosRadio_Ago".Translate(ticks.ToStringTicksToPeriod(allowSeconds: false, shortForm: false, canUseDecimals: false, allowYears: true).Named("TIME")).Resolve();

    static Years Of(Settlement town)
    {
        int now = Find.TickManager.TicksGame, hour = now / GenDate.TicksPerHour;
        return kept is { } held && held.Town == town.ID && held.Version == TownRadios.Version && held.Hour == hour ? held : kept = LayOut(town, now, hour);
    }

    static Years LayOut(Settlement town, int now, int hour)
    {
        TownRadio? held = TownRadios.HeldOf(town);
        List<TownLineDid> did = held?.did.Where(static each => each.Known).ToList() ?? new List<TownLineDid>();
        int today = TownRadios.Today;
        // What is silent now is not over, and reaches to the right edge.
        if (held != null) did.AddRange(held.down.Where(static each => each.known).Select(each => new TownLineDid(TownDid.Silent, each.from, int.MaxValue, true, each.part.defName)));
        TownLineCurve? curve = held?.curve;
        int from = TownYearsRule.From(today, curve == null ? did.Select(static each => each.Day) : did.Select(static each => each.Day).Append(curve.First)) * GenDate.TicksPerDay;

        string Date(int day) => GenDate.DateFullStringAt(GenDate.TickGameToAbs(day * GenDate.TicksPerDay), Find.WorldGrid.LongLatOf(town.Tile));

        var rows = new List<StripRow>();
        void Row(string key, params TownDid[] kinds)
        {
            List<StripMark> marks = did.Where(each => kinds.Contains(each.Kind)).Select(each => MarkOf(each, now, Date)).ToList();
            if (marks.Count > 0) rows.Add(new StripRow(key, ("PhobosRadioTown_Years" + key).Translate(), "", marks));
        }
        Row("Silent", TownDid.Silent);
        Row("Sets", TownDid.Bought, TownDid.Helped, TownDid.Given, TownDid.Taken);
        Row("Owners", TownDid.Owners);
        Row("Struck", TownDid.Struck);
        Row("Yours", TownDid.Gift, TownDid.Trade, TownDid.Mended);

        StripLine? savings = null;
        if (curve != null)
        {
            var points = new List<StripPoint>(curve.Shares.Count + 1);
            for (int i = 0; i < curve.Shares.Count; i++)
            {
                // One figure missed is drawn over; more is a gap.
                if (curve.Shares[i] < 0 && i > 0 && i + 1 < curve.Shares.Count && curve.Shares[i - 1] >= 0 && curve.Shares[i + 1] >= 0) continue;
                points.Add(new StripPoint((curve.First + i * TownYearsRule.Step) * GenDate.TicksPerDay, curve.Shares[i] < 0 ? float.NaN : curve.Shares[i] / 100f));
            }
            if (TownSavings.Along(town) is var (next, saved)) points.Add(new StripPoint(now, Mathf.Clamp01((float)(saved / next.price))));
            savings = new StripLine(Good, points, point => "PhobosRadioTown_YearsSaved".Translate(Date(point.Tick / GenDate.TicksPerDay).Named("DATE"), TownSavings.AlongText(point.Value, 1.0).Named("ALONG")).Resolve());
        }
        return new Years(town.ID, TownRadios.Version, hour, from, now, rows, savings, "PhobosRadioTown_YearsSavingsTip".Translate().Resolve());
    }

    static StripMark MarkOf(TownLineDid did, int now, System.Func<int, string> date)
    {
        int at = did.Day * GenDate.TicksPerDay;
        NamedArgument day = date(did.Day).Named("DATE");
        PhobosTownRadioPartDef? part = DefDatabase<PhobosTownRadioPartDef>.GetNamedSilentFail(did.About);
        NamedArgument about = (part?.label ?? did.About).Named("PART"), set = (part?.SetLabel ?? did.About).Named("SET"), who = did.About.Named("WHO"), silver = TownYearsRule.Amount(did.About).ToString("N0").Named("SILVER");
        if (did.Kind == TownDid.Silent)
        {
            bool still = did.Until == int.MaxValue;
            int until = still ? now : did.Until * GenDate.TicksPerDay;
            return new StripMark(at, Silent, StripShape.Bar, (still ? "PhobosRadioTown_DidSilentStill".Translate(about, day)
                : "PhobosRadioTown_DidSilent".Translate(about, day, date(did.Until).Named("UNTIL"), Mathf.Max(GenDate.TicksPerDay, until - at).ToStringTicksToPeriod().Named("TIME"))).Resolve(), until);
        }
        (Color colour, StripShape shape, TaggedString tip) = did.Kind switch
        {
            TownDid.Bought => (Own, StripShape.Diamond, "PhobosRadioTown_DidBought".Translate(set, day)),
            TownDid.Helped => (Good, StripShape.Diamond, "PhobosRadioTown_DidHelped".Translate(set, day)),
            TownDid.Given => (Good, StripShape.Diamond, "PhobosRadioTown_DidGiven".Translate(set, day)),
            TownDid.Taken => (Bad, StripShape.Diamond, "PhobosRadioTown_DidTaken".Translate(set, day)),
            TownDid.Owners => (Own, StripShape.Diamond, "PhobosRadioTown_DidOwners".Translate(who, day)),
            TownDid.Struck => (Bad, StripShape.Diamond, "PhobosRadioTown_DidStruck".Translate(who, day)),
            TownDid.Gift => (Good, StripShape.Diamond, "PhobosRadioTown_DidGift".Translate(silver, day)),
            TownDid.Mended => (Good, StripShape.Diamond, "PhobosRadioTown_DidMended".Translate(who, day)),
            _ => (Faint, StripShape.Stroke, "PhobosRadioTown_DidTrade".Translate(silver, day)),
        };
        return new StripMark(at, colour, shape, tip.Resolve());
    }
}

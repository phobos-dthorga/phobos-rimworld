using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Forecasts;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The almanac's words and where they go (AL2 to AL5; docs/development/living-economy-next.md, Radio 0.379.0 and 0.380.0): the year's lines, written once here
/// for the Ledger's page, the book and the radio; the year read out on the air at each home that hears the region's towns (AL4); and the book, printed at
/// those homes' desks (the owner's answer: "a Ledger page and a book"). Cost: once a game year, one link sum a home and town until one is heard.
/// </summary>
public static partial class LivingEconomy
{
    /// <summary>How many of the year's lines the radio reads out (AL4) [A]: the world's year, what moved it, and its worst town.</summary>
    const int LinesOnAir = 3;
    /// <summary>How many causes a year's line on what moved it names [A].</summary>
    const int CausesNamed = 3;

    /// <summary>A year's title: the player's own name for it, or "The Year of the Killing Frost (5502)".</summary>
    public static string YearTitle(AlmanacYear year) => year.rename.Length > 0 ? year.rename
        : "PhobosAlmanac_Title".Translate(YearName(year).Named("NAME"), year.year.Named("YEAR")).Resolve();

    /// <summary>
    /// A year's lines, each a figure the economy measured, most telling first: the world's year, what moved it, the worst and best towns, the longest boom,
    /// factions that turned, frosts, strikes and towns fallen. A town the colony never heard of is a far-off town (AL5).
    /// </summary>
    public static List<string> AlmanacLines(AlmanacYear y)
    {
        var lines = new List<string>();
        static string Who(AlmanacMention m) => m.Heard ? m.Name : "PhobosAlmanac_FarTown".Translate().Resolve();
        static string When(AlmanacMention m) => ((Quadrum)Math.Clamp(m.Quadrum, 0, AlmanacRule.QuadrumsAYear - 1)).Label();
        lines.Add("PhobosAlmanac_World".Translate(y.worldHard.Named("HARD"), y.worldGood.Named("GOOD"), y.quadrums.Named("QUADRUMS")).Resolve());
        var causes = Enumerable.Range(1, y.weights.Length - 1).Where(i => Math.Abs(y.weights[i]) >= 1).OrderByDescending(i => Math.Abs(y.weights[i])).Take(CausesNamed).ToList();
        if (causes.Count > 0)
            lines.Add("PhobosAlmanac_Moved".Translate(causes.Select(i => "PhobosAlmanac_MovedPart".Translate(CauseText((EconomyCause)i).Named("CAUSE"),
                ((int)Math.Abs(y.weights[i])).Named("SILVER"), (y.weights[i] < 0 ? "PhobosAlmanac_Lost" : "PhobosAlmanac_Gained").Translate().Named("WAY")).Resolve()).ToCommaList(useAnd: true).Named("PARTS")).Resolve());
        if (y.worst is { Figure: < 0 } worst)
            lines.Add("PhobosAlmanac_Worst".Translate(Who(worst).Named("TOWN"), GapText(worst.Figure).Named("GAP"), When(worst).Named("QUADRUM"), CauseText(worst.Cause).Named("CAUSE")).Resolve());
        if (y.best is { Figure: > 0 } best)
            lines.Add("PhobosAlmanac_Best".Translate(Who(best).Named("TOWN"), GapText(best.Figure).Named("GAP"), When(best).Named("QUADRUM"), CauseText(best.Cause).Named("CAUSE")).Resolve());
        if (y.longestBoom is { } boom)
            lines.Add("PhobosAlmanac_Boom".Translate(Who(boom).Named("TOWN"), ((int)boom.Figure).Named("COUNT"), When(boom).Named("QUADRUM")).Resolve());
        foreach (AlmanacMention turned in y.turned)
            lines.Add("PhobosAlmanac_Turned".Translate(Who(turned).Named("FACTION"), VerdictLabel((EconomyVerdict)(int)turned.Figure).Named("VERDICT"), When(turned).Named("QUADRUM")).Resolve());
        if (y.frostTowns > 0) lines.Add("PhobosAlmanac_Frost".Translate(y.frostTowns.Named("COUNT")).Resolve());
        if (y.nuclearTowns > 0) lines.Add("PhobosAlmanac_Nuclear".Translate(y.nuclearTowns.Named("COUNT")).Resolve());
        if (y.fallen > 0) lines.Add("PhobosAlmanac_Fallen".Translate(y.fallen.Named("COUNT")).Resolve());
        foreach (AlmanacFrost frost in y.frosts) lines.Add(FrostLine(frost));
        return lines;
    }

    /// <summary>A home's frost calendar as the year kept it (PC2): the last whole year's frosts against the usual.</summary>
    static string FrostLine(AlmanacFrost f)
    {
        string Date(int day) => FrostCalendars.DateOfYear(day);
        string Was(int day, string none) => day >= 0 ? Date(day) : none.Translate().Resolve();
        return f.Season switch
        {
            FrostSeason.FrostFree => "PhobosAlmanac_FrostFree".Translate(f.Home.Named("HOME"), f.Years.Named("YEARS")).Resolve(),
            FrostSeason.AllYear => "PhobosAlmanac_FrostAllYear".Translate(f.Home.Named("HOME"), f.Years.Named("YEARS")).Resolve(),
            _ => "PhobosAlmanac_FrostCalendar".Translate(f.Home.Named("HOME"), Was(f.Spring, "PhobosAlmanac_FrostNoSpring").Named("SPRING"),
                Was(f.Autumn, "PhobosAlmanac_FrostNoAutumn").Named("AUTUMN"), Date(f.UsualSpring).Named("USUALSPRING"), Date(f.UsualAutumn).Named("USUALAUTUMN"),
                f.SeasonDays.Named("DAYS")).Resolve(),
        };
    }

    /// <summary>
    /// A year told whole (AL2, AL4): kept, and named in a message. Each home that hears the region's towns on its radio hears the year read out, on its
    /// radio log, and has its almanac to print at a desk; a home that hears none has only the message, as the year's name is public news.
    /// </summary>
    static void YearTold(GameComponent_PhobosEconomy store, AlmanacYear year)
    {
        // Each home's frost calendar as it stands (PC2): its last whole year of frosts and its usual, kept with the year.
        foreach (Map home in Find.Maps)
            if (home.IsPlayerHome && MapComponent_PhobosFrostCalendar.For(home) is { Measured: true, Calendar.years: > 0 } calendar)
                year.frosts.Add(FrostCalendarRule.Kept(home.Parent.LabelCap, calendar.Calendar, calendar.Midsummer));
        store.CloseYear();
        string text = "PhobosAlmanac_YearTold".Translate(year.year.Named("YEAR"), YearName(year).Named("NAME")).Resolve();
        Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.almanac-year", null))
            Seen.Note("radio.almanac-year", null, year.name.ToString(), null, new[] { new KeyValuePair<string, double>("year", year.year) });
        List<Map> homes = Find.Maps.Where(RegionHeard).ToList();
        if (homes.Count == 0)
        {
            RadioLog.Add(RadioLogKind.World, text);
            return;
        }
        List<string> lines = AlmanacLines(year);
        RadioLog.Add(RadioLogKind.World, "PhobosAlmanac_OnAir".Translate(year.year.Named("YEAR"), YearTitle(year).Named("TITLE"),
            string.Join(" ", lines.Take(LinesOnAir)).Named("LINES")).Resolve());
        if (Seen.Wants("radio.almanac-on-air", null))
            Seen.Note("radio.almanac-on-air", null, YearTitle(year), null, new[] { new KeyValuePair<string, double>("homes", homes.Count) });
        foreach (Map home in homes)
            HomePrinting.Wait(AlmanacDefOf.PhobosRadio_MailAlmanac, AlmanacBook.Make(year, home.Parent.Label), home, home.Parent.Label,
                "PhobosAlmanac_ToPrint".Translate(home.Parent.LabelCap.Named("HOME"), YearTitle(year).Named("TITLE")).Resolve());
    }

    /// <summary>Whether a home hears the region on its radio: a station of its own reaches at least one town near it, friendly or neutral, that keeps a radio.</summary>
    static bool RegionHeard(Map map)
    {
        if (!map.IsPlayerHome || RadioNet.For(map).Stations.Count == 0) return false;
        RadioRulesDef rules = RadioRulesDef.Current;
        List<RelayNode> stations = FactionDoctors.StationEnds(map);
        foreach (Settlement town in Verse.Find.WorldObjects.Settlements)
        {
            if (!Counts(town) || town.Faction.HostileTo(Faction.OfPlayer) || WorldPlaces.TilesApart(map.Tile, town.Tile) > SkyHearing.FarthestTiles) continue;
            if (SettlementRadios.EndOf(town) is { } end && stations.Exists(station => LinkBudgetService.EvaluateWorld(station, end, rules) is { Outcome: >= LinkOutcome.Marginal }))
                return true;
        }
        return false;
    }
}

[DefOf]
public static class AlmanacDefOf
{
    public static ThingDef PhobosRadio_AlmanacBook = null!;
    public static SatelliteMailDef PhobosRadio_MailAlmanac = null!;

    static AlmanacDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(AlmanacDefOf));
}

/// <summary>The almanac's printing: a note when one is printed, for the test list.</summary>
public sealed class SatelliteMailAlmanac : SatelliteMailWorker
{
    public override void Printed(Thing content)
    {
        if (Seen.Wants("radio.almanac-book", content)) Seen.Note("radio.almanac-book", content, content.LabelNoCount);
    }
}

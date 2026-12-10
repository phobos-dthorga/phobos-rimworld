using System;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Forecasts;

/// <summary>
/// The planting calendar of a home (PC1 to PC3; docs/development/living-economy-next.md, Framework 0.591.0): each day the home's tile is measured as the
/// living economy measures a town's (the game's seasonal curve, its day-to-day swing and the conditions on the world and the map), and its frost seasons
/// learned by <see cref="FrostCalendarRule"/>. The forecast window and the almanac show it; a letter in spring says when it is safe to sow.
/// <para>Cost: one temperature sum a home a day, and sixty once a load to find the home's warmest day. Saved: one short line a map.</para>
/// </summary>
public sealed class MapComponent_PhobosFrostCalendar : MapComponent
{
    FrostCalendar calendar = new();
    string line = "";
    /// <summary>The season-year a "safe to sow" letter was last sent in, so it comes once a spring.</summary>
    long sowTold = -1;
    /// <summary>The day of the game's year the home is warmest on; worked out once a load, never saved.</summary>
    int midsummer = -1;
    bool faulted;

    public MapComponent_PhobosFrostCalendar(Map map) : base(map) { }

    public static MapComponent_PhobosFrostCalendar? For(Map? map) => RememberedPart.Of<MapComponent_PhobosFrostCalendar>(map);

    public FrostCalendar Calendar => calendar;

    /// <summary>Whether this map has seasons a calendar can learn: a place of the player's on the surface, whose temperature follows its tile.</summary>
    public bool Measured => WorldPlaces.PlayersPlace(map) && !map.IsPocketMap && map.Tile.Valid && map.Tile.LayerDef == PlanetLayerDefOf.Surface
        && map.Biome.constantOutdoorTemperature == null && !map.Biome.inVacuum;

    /// <summary>The home's warmest day of the game's year, found from the game's own seasonal curve.</summary>
    public int Midsummer
    {
        get
        {
            if (midsummer >= 0) return midsummer;
            long ticksAbs = Find.TickManager.TicksAbs, start = ticksAbs - GenLocalDate.DayOfYear(map) * (long)GenDate.TicksPerDay;
            float warmest = float.MinValue;
            for (int day = 0; day < FrostCalendarRule.DaysAYear; day++)
            {
                float t = GenTemperature.GetTemperatureFromSeasonAtTile((int)(start + day * (long)GenDate.TicksPerDay + GenDate.TicksPerDay / 2), map.Tile);
                if (t > warmest) (warmest, midsummer) = (t, day);
            }
            return midsummer;
        }
    }

    /// <summary>Today counted from the home's midwinter, 0 to 59.</summary>
    public int Today => FrostCalendarRule.FromMidwinter(GenLocalDate.DayOfYear(map), Midsummer);

    public override void MapComponentTick()
    {
        // Once a day, at an hour of the map's own, so that homes are not all measured on the same tick.
        if (faulted || (Find.TickManager.TicksGame + map.uniqueID * 211) % GenDate.TicksPerDay != 0) return;
        try { Measure(); }
        catch (Exception e)
        {
            faulted = true;
            FrameworkMod.Logger.Error("The planting calendar of " + map + " stopped: " + e);
        }
    }

    void Measure()
    {
        if (!Measured) return;
        int abs = Find.TickManager.TicksAbs;
        PlanetTile tile = map.Tile;
        float mean = GenTemperature.GetTemperatureFromSeasonAtTile(abs, tile) + Find.World.tileTemperatures.OffsetFromDailyRandomVariation(tile, abs)
            + Find.World.gameConditionManager.ActiveConditions.Sum(static c => c.TemperatureOffset()) + map.gameConditionManager.ActiveConditions.Sum(static c => c.TemperatureOffset());
        bool closed = FrostCalendarRule.Day(calendar, abs / GenDate.TicksPerDay, GenLocalDate.DayOfYear(map), Midsummer, mean, FrostCalendars.Figures);
        if (closed && calendar.years > 0 && Seen.Wants("framework.frost-calendar"))
            Seen.Note("framework.frost-calendar", null, FrostCalendarRule.Season(calendar).ToString(), null,
                new[] { new System.Collections.Generic.KeyValuePair<string, double>("years", calendar.years), new("seasonDays", FrostCalendarRule.SeasonDays(calendar)) });
    }

    /// <summary>The evening look (PC3): with tonight's low foreseen, a letter once a spring when the usual last frost has passed and no frost is ahead.</summary>
    internal void Evening(Forecast forecast)
    {
        if (!FrameworkMod.Settings.sowingLetters || !forecast.HasTemperature || !map.IsPlayerHome || !Measured) return;
        long season = Find.TickManager.TicksAbs / GenDate.TicksPerDay - Today;
        if (sowTold == season || !FrostCalendarRule.SafeToSow(calendar, Today, forecast.TonightLow, FrostCalendars.Figures)) return;
        sowTold = season;
        Find.LetterStack.ReceiveLetter("PhobosCalendar_SowLabel".Translate(), "PhobosCalendar_SowText".Translate(map.Parent.LabelCap.Named("HOME"),
            FrostCalendars.DateOf(FrostCalendarRule.UsualSpringDay(calendar), Midsummer).Named("USUAL"), forecast.TonightLow.ToStringTemperature("F0").Named("LOW"),
            FrostCalendars.DateOf(FrostCalendarRule.UsualAutumnDay(calendar), Midsummer).Named("AUTUMN")), LetterDefOf.PositiveEvent);
        if (Seen.Wants("framework.sow-letter")) Seen.Note("framework.sow-letter", null, map.Parent.LabelCap);
    }

    public override void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) line = calendar.ToLine();
        Scribe_Values.Look(ref line, "PhobosFrostCalendar", "");
        Scribe_Values.Look(ref sowTold, "PhobosFrostCalendarSowTold", -1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) calendar = FrostCalendar.Parse(line);
    }
}

/// <summary>How the forecast window opens an almanac a mod keeps: what to do, the button's own picture, and whether the almanac is kept now (its setting).</summary>
public sealed record AlmanacLink(Action<Map> Open, Texture2D Icon, Func<bool> Kept);

/// <summary>The planting calendar's words and its hooks: the figures it is measured by, and the way through to the almanac.</summary>
public static class FrostCalendars
{
    /// <summary>
    /// The economy's figures (the frost line, the night's drop, how fast a usual is learned). The game's own figures by default; D'thorga Radio Framework
    /// gives its rules' own at start-up, so the colony and the towns are measured alike.
    /// </summary>
    public static Func<EconomyFigures>? FiguresFrom;
    static readonly EconomyFigures Defaults = new();

    public static EconomyFigures Figures => FiguresFrom?.Invoke() ?? Defaults;

    /// <summary>
    /// The way through to the almanac's page and its button's picture (PC2, the owner's answer: the forecast window leads "to or near the Almanac"), where a
    /// mod keeps one: D'thorga Radio Framework fills it at start-up. With none, the forecast window shows no way through.
    /// </summary>
    public static AlmanacLink? Almanac;

    /// <summary>A day from a home's midwinter as the game's date: "9 Aprimay". The last day, the next midwinter, is told as the first of the year after.</summary>
    public static string DateOf(int fromMidwinter, int midsummer)
    {
        return DateOfYear(FrostCalendarRule.DayOfYear(Mathf.Clamp(fromMidwinter, 0, FrostCalendarRule.DaysAYear) % FrostCalendarRule.DaysAYear, midsummer));
    }

    /// <summary>A day of the game's year (0 to 59) as its date: "9 Aprimay".</summary>
    public static string DateOfYear(int day)
    {
        day = (day % FrostCalendarRule.DaysAYear + FrostCalendarRule.DaysAYear) % FrostCalendarRule.DaysAYear;
        return "PhobosCalendar_Date".Translate((day % GenDate.DaysPerQuadrum + 1).Named("DAY"), ((Quadrum)(day / GenDate.DaysPerQuadrum)).Label().Named("QUADRUM")).Resolve();
    }

    /// <summary>
    /// The calendar in one line (PC2): "Killing frost usually ends by 9 Aprimay and returns by 4 Septober: 39 days to grow in the open. This year: the last
    /// came on 11 Aprimay." Null where the home is not measured.
    /// </summary>
    public static string? Line(Map map)
    {
        if (MapComponent_PhobosFrostCalendar.For(map) is not { Measured: true } home) return null;
        FrostCalendar c = home.Calendar;
        int m = home.Midsummer;
        string usual = FrostCalendarRule.Season(c) switch
        {
            FrostSeason.FrostFree => "PhobosCalendar_FrostFree".Translate(c.years.Named("YEARS")).Resolve(),
            FrostSeason.AllYear => "PhobosCalendar_AllYear".Translate(c.years.Named("YEARS")).Resolve(),
            FrostSeason.Seasons => "PhobosCalendar_Usual".Translate(DateOf(FrostCalendarRule.UsualSpringDay(c), m).Named("SPRING"),
                DateOf(FrostCalendarRule.UsualAutumnDay(c), m).Named("AUTUMN"), FrostCalendarRule.SeasonDays(c).Named("DAYS"), c.years.Named("YEARS")).Resolve(),
            _ => "PhobosCalendar_Learning".Translate().Resolve(),
        };
        bool springOver = c.lastAt >= FrostCalendarRule.HalfYear;
        string? now = c.spring >= 0 && c.autumn >= 0 ? "PhobosCalendar_ThisYearBoth".Translate(DateOf(c.spring, m).Named("SPRING"), DateOf(c.autumn, m).Named("AUTUMN")).Resolve()
            : c.spring >= 0 ? (springOver ? "PhobosCalendar_ThisYearSpring" : "PhobosCalendar_ThisYearLatest").Translate(DateOf(c.spring, m).Named("SPRING")).Resolve()
            : c.autumn >= 0 ? "PhobosCalendar_ThisYearAutumn".Translate(DateOf(c.autumn, m).Named("AUTUMN")).Resolve()
            : null;
        return now == null ? usual : usual + " " + now;
    }
}

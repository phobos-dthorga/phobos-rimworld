using System;
using System.Globalization;

namespace Phobos.Framework.Rules;

/// <summary>
/// A place's own frost seasons (PC1; docs/development/living-economy-next.md, "A planting calendar"): this year's last killing frost of spring and first
/// of autumn, and the usual of each, learned year by year. Days are counted from the place's midwinter (0) to its next (60), so a southern place's
/// spring comes in Septober as it should. Saved as one readable line.
/// </summary>
public sealed class FrostCalendar
{
    /// <summary>Season-years learned whole: 0 until the first is.</summary>
    public int years;
    /// <summary>The usual last spring frost and first autumn frost, in days from midwinter. A year without a spring frost counts as midwinter (0) and one
    /// without an autumn frost as the next midwinter (<see cref="FrostCalendarRule.DaysAYear"/>), so a place that never freezes reads as frost-free.</summary>
    public float usualSpring, usualAutumn = FrostCalendarRule.DaysAYear;
    /// <summary>This season-year so far: the last spring frost and first autumn frost seen, -1 for none yet.</summary>
    public int spring = -1, autumn = -1;
    /// <summary>The last whole season-year's, -1 for none known.</summary>
    public int lastSpring = -1, lastAutumn = -1;
    /// <summary>The day of this season-year the place was first measured on, and the last it was (days from midwinter; -1 for none).</summary>
    public int startedAt = -1, lastAt = -1;
    /// <summary>The game's day count at the last measure, so a year missed whole is not taken for a year seen.</summary>
    public long lastDay = -1;

    public string ToLine() => string.Join(";", years.ToString(CultureInfo.InvariantCulture), N(usualSpring), N(usualAutumn), I(spring), I(autumn), I(lastSpring), I(lastAutumn),
        I(startedAt), I(lastAt), lastDay.ToString(CultureInfo.InvariantCulture));

    public static FrostCalendar Parse(string? line)
    {
        var c = new FrostCalendar();
        string[] p = (line ?? "").Split(';');
        if (p.Length < 10) return c;
        c.years = Math.Max(0, R(p[0]));
        c.usualSpring = Math.Clamp(F(p[1]), 0f, FrostCalendarRule.DaysAYear);
        c.usualAutumn = Math.Clamp(F(p[2]), 0f, FrostCalendarRule.DaysAYear);
        (c.spring, c.autumn, c.lastSpring, c.lastAutumn, c.startedAt, c.lastAt) = (R(p[3]), R(p[4]), R(p[5]), R(p[6]), R(p[7]), R(p[8]));
        c.lastDay = long.TryParse(p[9], NumberStyles.Integer, CultureInfo.InvariantCulture, out long day) ? day : -1;
        return c;
    }

    static string N(float value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);
    static string I(int value) => value.ToString(CultureInfo.InvariantCulture);
    static int R(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : -1;
    static float F(string text) => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : 0f;
}

/// <summary>What a place's calendar says, for the words.</summary>
public enum FrostSeason
{
    /// <summary>No year learned whole yet.</summary>
    Unknown,
    /// <summary>A killing frost usually comes in spring and in autumn, with a growing season between.</summary>
    Seasons,
    /// <summary>No killing frost in a usual year.</summary>
    FrostFree,
    /// <summary>Killing frosts all year round: no season to sow in the open.</summary>
    AllYear,
}

/// <summary>
/// The planting calendar's arithmetic, game-free (PC1; docs/development/living-economy-next.md). A day is a killing frost by the economy's own rule
/// (<see cref="EconomyRule.FrostKill"/>: its night's low, the day's figure less <see cref="EconomyFigures.nightDrop"/>, kills some of the ordinary crop),
/// and the usual dates move towards each year's by <see cref="EconomyFigures.frostLearn"/>, as a town's usual frost does. <b>No dice</b>: only measured days.
/// </summary>
public static class FrostCalendarRule
{
    public const int DaysAYear = 60, HalfYear = DaysAYear / 2;
    /// <summary>A half of the year is seen whole when its measures began within this many days of its start and ended within this many of its end, so a
    /// colony founded in late spring does not learn a spring it never saw [A].</summary>
    public const int Slack = 2;

    /// <summary>A day of the game's year (0 to 59) counted from the place's midwinter, given the day of its warmest.</summary>
    public static int FromMidwinter(int dayOfYear, int midsummer) => Wrap(dayOfYear - midsummer + HalfYear);

    /// <summary>The day of the game's year (0 to 59) a day from the place's midwinter falls on.</summary>
    public static int DayOfYear(int fromMidwinter, int midsummer) => Wrap(fromMidwinter + midsummer - HalfYear);

    static int Wrap(int day) => (day % DaysAYear + DaysAYear) % DaysAYear;

    /// <summary>
    /// One day measured: <paramref name="mean"/> is its temperature as the economy samples a town's. A day earlier in the season-year than the last measure,
    /// or a whole year after it, closes the year first. Returns true when a year was closed.
    /// </summary>
    public static bool Day(FrostCalendar c, long gameDay, int dayOfYear, int midsummer, float mean, EconomyFigures f)
    {
        int at = FromMidwinter(dayOfYear, midsummer);
        if (c.lastDay >= 0 && gameDay <= c.lastDay) return false;
        bool closed = false;
        if (c.lastAt >= 0 && (at < c.lastAt || gameDay - c.lastDay >= DaysAYear))
        {
            // Missed a year or more: what was seen of the old one is not a whole year, and nothing of the new one is known before today.
            Close(c, f, whole: gameDay - c.lastDay < DaysAYear);
            closed = true;
        }
        if (c.startedAt < 0) c.startedAt = at;
        if (EconomyRule.FrostKill(mean, f) > 0f)
        {
            if (at < HalfYear) c.spring = at;
            else if (c.autumn < 0) c.autumn = at;
        }
        (c.lastAt, c.lastDay) = (at, gameDay);
        return closed;
    }

    /// <summary>
    /// The season-year closes: each half seen whole moves its usual towards this year's (the first year's is taken as usual), and this year's become last
    /// year's. A half not seen whole leaves its usual as it was.
    /// </summary>
    public static void Close(FrostCalendar c, EconomyFigures f, bool whole = true)
    {
        bool springSeen = whole && c.startedAt >= 0 && c.startedAt <= Slack && c.lastAt >= HalfYear - 1;
        bool autumnSeen = whole && c.startedAt >= 0 && c.startedAt <= HalfYear && c.lastAt >= DaysAYear - 1 - Slack;
        float learn = Math.Clamp(f.frostLearn, 0f, 1f);
        float spring = c.spring >= 0 ? c.spring : 0f, autumn = c.autumn >= 0 ? c.autumn : DaysAYear;
        if (springSeen && autumnSeen)
        {
            if (c.years == 0) (c.usualSpring, c.usualAutumn) = (spring, autumn);
            else
            {
                c.usualSpring += (spring - c.usualSpring) * learn;
                c.usualAutumn += (autumn - c.usualAutumn) * learn;
            }
            c.years++;
            (c.lastSpring, c.lastAutumn) = (c.spring, c.autumn < 0 ? DaysAYear : c.autumn);
        }
        (c.spring, c.autumn, c.startedAt, c.lastAt) = (-1, -1, -1, -1);
    }

    /// <summary>What the usual year holds: unknown until one year is learned whole; frost-free when the usual season runs midwinter to midwinter; all year
    /// when it is under a day long.</summary>
    public static FrostSeason Season(FrostCalendar c) =>
        c.years == 0 ? FrostSeason.Unknown
        : UsualSpringDay(c) <= 0 && UsualAutumnDay(c) >= DaysAYear ? FrostSeason.FrostFree
        : UsualAutumnDay(c) - UsualSpringDay(c) <= 1 ? FrostSeason.AllYear
        : FrostSeason.Seasons;

    /// <summary>The usual last spring frost, in whole days from midwinter.</summary>
    public static int UsualSpringDay(FrostCalendar c) => (int)Math.Round(c.usualSpring, MidpointRounding.AwayFromZero);

    /// <summary>The usual first autumn frost, in whole days from midwinter.</summary>
    public static int UsualAutumnDay(FrostCalendar c) => (int)Math.Round(c.usualAutumn, MidpointRounding.AwayFromZero);

    /// <summary>The usual days between the last spring frost and the first autumn frost, the growing season in the open.</summary>
    public static int SeasonDays(FrostCalendar c) => Math.Max(0, UsualAutumnDay(c) - UsualSpringDay(c) - 1);

    /// <summary>A home's calendar as the almanac keeps it (PC2): its last whole season-year and its usual, as days of the game's year.</summary>
    public static AlmanacFrost Kept(string home, FrostCalendar c, int midsummer)
    {
        int Of(int fromMidwinter) => fromMidwinter < 0 || fromMidwinter >= DaysAYear ? -1 : DayOfYear(fromMidwinter, midsummer);
        return new AlmanacFrost(home, Season(c), Of(c.lastSpring), Of(c.lastAutumn), Of(UsualSpringDay(c)), Of(UsualAutumnDay(c)), SeasonDays(c), c.years);
    }

    /// <summary>
    /// Whether it is safe to sow (PC3): the usual last spring frost has passed, none has come for as many days, autumn is not yet near, and the night
    /// ahead is clear of frost. <paramref name="tonightLow"/> is the forecast's low, NaN where nothing foresees it.
    /// </summary>
    public static bool SafeToSow(FrostCalendar c, int fromMidwinter, float tonightLow, EconomyFigures f) =>
        Season(c) == FrostSeason.Seasons && fromMidwinter < HalfYear && fromMidwinter > UsualSpringDay(c)
        && (c.spring < 0 || fromMidwinter > c.spring) && !float.IsNaN(tonightLow) && tonightLow > f.frostKillWarmest;
}

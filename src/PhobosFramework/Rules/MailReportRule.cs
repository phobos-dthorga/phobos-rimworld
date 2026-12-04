using System;

namespace Phobos.Framework.Rules;

/// <summary>How often one of the colony's own places or vehicles writes (Framework 0.442.0; docs/development/radio-mail.md, slice 3). Saved by name.</summary>
public enum MailOften
{
    /// <summary>Only when something is wrong.</summary>
    OnlyTrouble,
    Daily,
    Weekly,
}

/// <summary>When a report is due (Framework 0.442.0). Whoever reports asks once a day, at their hour. Game-free.</summary>
public static class MailReportRule
{
    public const int DaysAWeek = 7;

    /// <summary>The days after which something still wrong is said again [authored]: often enough not to be forgotten, seldom enough not to nag.</summary>
    public const int SayAgainDays = 3;

    /// <summary>
    /// Whether a report goes today. <paramref name="sinceReport"/> is the days since the last one, and <paramref name="sinceTrouble"/> since the last that told of something wrong;
    /// null for none yet. <paramref name="trouble"/>: something is wrong now; <paramref name="fresh"/>: and it is not what was said last.
    /// </summary>
    public static bool Due(MailOften often, int? sinceReport, int? sinceTrouble, bool trouble, bool fresh)
    {
        if (sinceReport is 0) return false;
        if (trouble && (fresh || sinceTrouble is not { } told || told >= SayAgainDays)) return true;
        return often switch
        {
            MailOften.Daily => true,
            MailOften.Weekly => sinceReport is not { } since || since >= DaysAWeek,
            _ => false,
        };
    }

    /// <summary>The whole days from one tick to another, by the clock: what was said at eight in the morning is a day old at eight the next.</summary>
    public static int DaysBetween(long from, long to, int ticksPerDay) => (int)Math.Max(0, (to - from + ticksPerDay / 4) / ticksPerDay);
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a timing capture holds (docs/development/timing-and-phobos-scope.md, slice ms-s9): Phobos Scope takes its list of sections before it starts and
/// at most 256 of them, so sections are first listened for, and the ones that did not fit or came late share one line. Game-free.
/// </summary>
public static class CapturePlanRule
{
    /// <summary>The most sections with a line of their own, and the most counted kinds; with the few of the capture's own they stay under Scope's 256.</summary>
    public const int MostSections = 140, MostCounts = 100;
    /// <summary>The line for a section first timed once the capture had begun, or past the most.</summary>
    public const string Others = "other sections (first timed during this capture)";
    /// <summary>The longest name Scope takes, in characters; ours are plain text.</summary>
    public const int MostText = 256;

    /// <summary>How long sections are listened for before a capture starts, in seconds: over 1,000 ticks at normal speed, so each slow look comes round.</summary>
    public const double ListenSeconds = 20;
    /// <summary>A capture of totals, and one with every call kept for a timeline, whose 20,000 records fill within seconds on a busy map.</summary>
    public const double TotalsSeconds = 300, TimelineSeconds = 15;

    /// <summary>The sections or kinds that get a line, in the order of their names, each once.</summary>
    public static List<string> Chosen(IEnumerable<string> known, int most) =>
        known.Where(static name => !string.IsNullOrWhiteSpace(name) && name.Length <= MostText && name != Others).Distinct(StringComparer.Ordinal)
            .OrderBy(static name => name, StringComparer.Ordinal).Take(most).ToList();

    /// <summary>A capture's file name: when it began and what it holds, so files sort by time.</summary>
    public static string FileName(DateTime at, bool timeline) => at.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture) + (timeline ? "-timeline.json" : "-totals.json");

    /// <summary>What the capture itself cost, as a share of the time it ran.</summary>
    public static double OwnShare(long sections, double costOfOne, double ran) => ran <= 0 ? 0 : sections * costOfOne / ran;
}

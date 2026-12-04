using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a window or a tab said when the player last looked at it, row by row (Framework 0.461.0; docs/development/history-views.md, HV6), game-free. A look is all the frames it is drawn in without a
/// pause, so whoever draws it need not know when it opens or closes.
/// </summary>
public sealed class LookedAt
{
    /// <summary>Not drawn for this long, in seconds of real time, and the look is over (authored).</summary>
    public const double Pause = 1.5;

    /// <summary>The most letters kept of one row (authored).</summary>
    public const int Longest = 120;

    Dictionary<string, string> before = new();
    readonly Dictionary<string, string> now = new();
    double lastDrawn = double.NegativeInfinity;

    /// <summary>When it was last looked at, in real seconds of this run, or minus infinity.</summary>
    public double LastDrawn => lastDrawn;

    /// <summary>What the rows said when last drawn, for a save.</summary>
    public IReadOnlyDictionary<string, string> Said => now;

    public LookedAt() { }

    public LookedAt(IEnumerable<KeyValuePair<string, string>> said)
    {
        foreach (KeyValuePair<string, string> row in said) now[row.Key] = row.Value;
    }

    /// <summary>
    /// A row is drawn and says this: null when it said so at the last look; else what it said then, "" for a row that was not there. Nothing is new at a first look.
    /// </summary>
    public string? Changed(string row, string says, double realTime)
    {
        if (realTime - lastDrawn > Pause || realTime < lastDrawn) before = new Dictionary<string, string>(now);
        lastDrawn = realTime;
        if (says.Length > Longest) says = says.Substring(0, Longest);
        now[row] = says;
        if (before.Count == 0) return null;
        return !before.TryGetValue(row, out string? then) ? "" : then == says ? null : then;
    }
}

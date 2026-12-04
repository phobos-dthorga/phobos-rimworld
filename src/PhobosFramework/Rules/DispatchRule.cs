using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The sums of a dispatch, game-free (Framework 0.448.0; docs/development/faction-dispatches.md): how much of a thing a value buys, and how long the senders
/// wait for a place that cannot be reached. Figures of one kind of dispatch are in its Def.
/// </summary>
public static class DispatchRule
{
    /// <summary>How long they wait for a target that cannot be reached now (a ship in flight, a deck with no open spot), in ticks, before they give up
    /// and the goodwill returns: two days (authored).</summary>
    public const int PatienceTicks = 120000;

    /// <summary>How many of a thing worth <paramref name="each"/> silver make up <paramref name="silver"/>: the nearest whole number, and one at least.</summary>
    public static int CountFor(double silver, double each) => Math.Max(1, (int)Math.Round(silver / Math.Max(0.1, each), MidpointRounding.ToEven));

    /// <summary>Whether they have waited long enough: <paramref name="since"/> is when the place was first not to be reached, or negative when it never was.</summary>
    public static bool GivesUp(int since, int now) => since >= 0 && (long)now - since >= PatienceTicks;
}

using System;
using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// An aircraft's round between places (Framework 0.307.0; docs/development/autonomous-vehicles.md, step 9; the owner's cards of 26 Nov
/// 2026): stops picked on the world map, a wait set per stop, a leg flown only with the fuel for it and some to spare. Game-free and tested.
/// </summary>
public static class RoundRule
{
    /// <summary>One game hour, in ticks.</summary>
    public const int TicksPerHour = 2500;

    /// <summary>The wait at a new stop, hours: an hour, as a loop's (authored).</summary>
    public const float DefaultWaitHours = 1f;

    /// <summary>The wait at a new stop that trades by radio, hours (Framework 0.404.0; the owner's card of 3 Dec 2026, "Longer wait, then go on"):
    /// a game day, so there is time to open the trade.</summary>
    public const float DefaultTradeWaitHours = 24f;

    /// <summary>How long a truck on a supply run stays where the player sent it by hand, when that is not one of its stops, before it takes up its run
    /// again, hours (Framework 0.408.0; the owner's answer of 3 Dec 2026: a game day, as at a town).</summary>
    public const float DetourWaitHours = 24f;

    /// <summary>
    /// Whether a truck standing still, short of the stop it was making for, has arrived at another of its stops (Framework 0.404.0): it stands on
    /// one, and it has been elsewhere since it last left there. The player sent it back by hand, so it stays its time rather than driving on at once.
    /// </summary>
    public static bool ArrivedAtAnother(int standsOnStop, bool stillWhereItLeft) => standsOnStop >= 0 && !stillWhereItLeft;

    /// <summary>The waits offered for a stop, hours, as preset buttons (the owner's card: set per stop; the choices authored).</summary>
    public static readonly IReadOnlyList<float> WaitChoices = new[] { 0f, 0.5f, 1f, 2f, 4f, 8f, 12f, 24f };

    /// <summary>The fuel a leg must have aboard against what Vehicle Framework says it burns: exactly that (Framework 0.310.0, the owner's
    /// answer on the Decisions page, 26 Nov 2026, over 0.307.0's sixth more).</summary>
    public static readonly double FuelMargin = BingoRule.Round.Margin;

    /// <summary>The fewest stops a round has: there and back.</summary>
    public const int FewestStops = 2;

    /// <summary>The most stops a round has (authored: enough for any supply run, few enough to read in a menu).</summary>
    public const int MostStops = 8;

    /// <summary>
    /// The next stop after <paramref name="at"/> it may fly to (Framework 0.315.0): stops it may not (an ally's town turned hostile) are passed
    /// over; -1 when it may fly to none but where it is.
    /// </summary>
    public static int NextUsable(int at, IReadOnlyList<bool> usable)
    {
        int count = usable.Count;
        for (int step = 1; step <= count; step++)
        {
            int index = ((at < 0 ? -1 : at) + step) % count;
            if (index == at) break;
            if (usable[index]) return index;
        }
        return -1;
    }

    public static int WaitTicks(float hours) => (int)Math.Round(Math.Max(0f, hours) * TicksPerHour);

    /// <summary>Whether there is fuel aboard for the next leg with its margin; an aircraft that takes no fuel always has.</summary>
    public static bool HasFuelFor(double aboard, double needed) => BingoRule.Round.Enough(aboard, needed);

    /// <summary>As <see cref="HasFuelFor(double, double)"/>, with another margin.</summary>
    public static bool HasFuelFor(double aboard, double needed, double margin) => new BingoRule(margin, 0).Enough(aboard, needed);

    /// <summary>Whether its wait at a stop is over.</summary>
    public static bool WaitOver(int now, int waitUntil) => waitUntil >= 0 && now >= waitUntil;

    /// <summary>Whether another stop may be added: under the most, and not the same place as the stop before it.</summary>
    public static bool MayAdd(int stopsSoFar, bool sameAsLast) => stopsSoFar < MostStops && !sameAsLast;

    /// <summary>Whether a round may be flown: at least two stops, and its last not the same place as its first (that would be one stop).</summary>
    public static bool Flyable(int stops, bool lastIsFirst) => stops >= FewestStops && !(lastIsFirst && stops == FewestStops);
}

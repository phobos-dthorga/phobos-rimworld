using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What an aircraft has to do with a strip others want too, first to last: the earlier goes before the later. Worked out, never saved.</summary>
public enum StripStage
{
    /// <summary>On it: touching down, rolling out, or just stopped and not yet off it.</summary>
    OnIt,
    /// <summary>Coming down on it with no engine: it has called Mayday and can go nowhere else.</summary>
    ComingDown,
    /// <summary>Given its turn, and on the straight in to it.</summary>
    Final,
    /// <summary>Asked to land on it, with little more fuel than the way in takes.</summary>
    LowOnFuel,
    /// <summary>Asked to land on it.</summary>
    Asked,
}

/// <summary>One aircraft's claim on a strip.</summary>
/// <param name="Stage">What it is doing there.</param>
/// <param name="Since">The tick it asked to land, or was given its turn: the earlier goes first within a stage.</param>
/// <param name="Id">Its number, which settles two that asked in the same tick.</param>
public readonly record struct StripClaim(StripStage Stage, int Since, int Id)
{
    /// <summary>Whether this one goes before another. Of any two aircraft exactly one does, so a strip is never waited for by everybody.</summary>
    public bool Before(StripClaim other) =>
        Stage != other.Stage ? Stage < other.Stage : Since != other.Since ? Since < other.Since : Id < other.Id;
}

/// <summary>
/// Whose turn it is on a busy strip (D'thorga Framework 0.986.0; docs/development/aeroplane-flight.md, PF13; the owner's card pv-strip-queue, 29 Dec
/// 2026: "Yes, a queue of our own"): one coming down with no engine first, then one low on fuel, then the rest in the order they asked. Whoever is on
/// the strip, or given its turn and on the straight in, is not sent away for one that is low on fuel. Nothing is rolled. Game-free and tested.
/// </summary>
public static class StripQueueRule
{
    /// <summary>
    /// How long a strip stays busy after an aircraft has stopped on it, seconds, for it to be moved off (authored): half the flying time kept in hand
    /// (<see cref="MissionRule.ReserveSeconds"/>), so one that is low on fuel and waits all of it still has half its reserve. After it the aircraft
    /// is parked, and what is parked on a strip blocks it as anything else does.
    /// </summary>
    public const double ClearSeconds = MissionRule.ReserveSeconds / 2;

    /// <summary>
    /// Whether an aircraft is low on fuel for a landing: no more aboard than the way in burns and the flying time every mission keeps in hand
    /// (<see cref="MissionRule.ReserveSeconds"/>: a circuit and a second try). One that burns nothing never is.
    /// </summary>
    public static bool LowOnFuel(MissionRule fuel, double aboard, double wayInCells) => fuel.Bingo(aboard, wayInCells, 0);

    /// <summary>What an aircraft that means to land is, to the others: given its turn, low on fuel, or one that asked.</summary>
    public static StripStage Landing(bool givenItsTurn, bool lowOnFuel) =>
        givenItsTurn ? StripStage.Final : lowOnFuel ? StripStage.LowOnFuel : StripStage.Asked;

    /// <summary>Whether a strip is still busy with an aircraft that stopped on it so many seconds ago, or is taxiing off it.</summary>
    public static bool StillClearing(double secondsSinceStopped, bool taxiing) => taxiing || secondsSinceStopped >= 0 && secondsSinceStopped <= ClearSeconds;

    /// <summary>How many go before this one, and which of them goes first of all (-1 when it is this one's turn).</summary>
    public static (int Ahead, int First) Place(StripClaim mine, IReadOnlyList<StripClaim> others)
    {
        int ahead = 0, first = -1;
        for (int i = 0; i < others.Count; i++)
        {
            if (!others[i].Before(mine)) continue;
            ahead++;
            if (first < 0 || others[i].Before(others[first])) first = i;
        }
        return (ahead, first);
    }
}

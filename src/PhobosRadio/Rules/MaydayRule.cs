using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>A town that would help and heard a Mayday: how far it lies from where the aircraft comes down, and whether it has anybody to send.</summary>
public readonly record struct MaydayFriend(double TilesToPlace, bool CanSend);

/// <summary>Who decides whether a crew with every engine out calls Mayday (Radio 0.595.0; AM10 in docs/development/airmanship.md; the owner's card of 29 Dec 2026).
/// A player's setting, saved by name.</summary>
public enum MaydayCalling
{
    /// <summary>The crew calls at once, wherever they are.</summary>
    Always,
    /// <summary>The crew calls unless <see cref="MaydayRule.CrewCalls"/> says a call would bring enemies sooner than help.</summary>
    CrewJudges,
    /// <summary>The crew never calls by itself: the player orders it.</summary>
    Ordered,
}

/// <summary>
/// What a Mayday from one of the colony's aircraft comes to (Radio 0.594.0; AM3 and AM4 in docs/development/airmanship.md). Pure figures; the radio's own
/// sums say who hears it. All of them are authored.
/// </summary>
public static class MaydayRule
{
    /// <summary>The farthest a town is asked whether it hears a Mayday, tiles: as far as a pilot is listened for. The horizon from an airliner's height ends sooner.</summary>
    public const double FarthestTiles = 40;

    /// <summary>How near a town of theirs must lie to where the aircraft came down for salvagers to set out from it, tiles: about a day's ride.</summary>
    public const double SalvageTiles = 10;

    /// <summary>How long after it came down a Mayday still draws anybody, days.</summary>
    public const double OpenDays = 5;

    /// <summary>The days between two salvage parties, as a share of the days between two of the game's own ambushes in the same country: people who know exactly
    /// where to look come sooner than those who only wait beside a road.</summary>
    public const float AmbushDaysShare = 0.25f;

    /// <summary>What coming to a Mayday does for the two sides' goodwill.</summary>
    public const int Goodwill = 3;

    /// <summary>Who answers: of those with somebody to send, the nearest to where it comes down; else the nearest of the rest. -1 with nobody.</summary>
    public static int Answers(IReadOnlyList<MaydayFriend> friends)
    {
        int best = -1;
        for (int i = 0; i < friends.Count; i++)
        {
            if (best < 0 || friends[i].CanSend && !friends[best].CanSend
                || friends[i].CanSend == friends[best].CanSend && friends[i].TilesToPlace < friends[best].TilesToPlace) best = i;
        }
        return best;
    }

    /// <summary>
    /// Whether a crew left to judge calls Mayday (AM10; authored). They go by the map they know, not by who would really hear: they keep silent only where an enemy town
    /// lies near enough to where they come down to send salvagers (<see cref="SalvageTiles"/>) and no town that would help lies nearer to that place, or as near. A
    /// crew about to crash calls whatever lies below: there will be nothing left to come for. Give <see cref="double.PositiveInfinity"/> for no such town.
    /// </summary>
    public static bool CrewCalls(bool crashes, double enemyTiles, double friendTiles) => crashes || enemyTiles > SalvageTiles || friendTiles <= enemyTiles;

    /// <summary>Whether an aircraft that came down this many ticks ago still draws anybody.</summary>
    public static bool StillDraws(int ticksDown, int ticksPerDay) => ticksDown < OpenDays * ticksPerDay;
}

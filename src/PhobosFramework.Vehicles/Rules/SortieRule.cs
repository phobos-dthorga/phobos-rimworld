using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// A mission to another place in fuel (Framework 0.922.0, slice ar-s3; docs/development/aircraft-attack-runs.md, AR29 and AR30): what each part of it
/// burns, how much time over the place the fuel allows, and how far she reaches, all from the one sum the order itself is judged by, so the rings on the
/// world map and the refusal can never disagree. Game-free: the caller gives what so many tiles burn.
/// </summary>
/// <param name="Fuel">What she burns over a map, and what she keeps back (<see cref="MissionRule"/>).</param>
/// <param name="MapCells">Cells flown over maps on the way out of one and into another.</param>
/// <param name="Aboard">The fuel aboard.</param>
/// <param name="Burn">The fuel so many tiles of the world take.</param>
public readonly record struct SortieRule(MissionRule Fuel, double MapCells, double Aboard, Func<double, double> Burn)
{
    /// <summary>The times over the place the player may keep fuel for, hours of the game (authored: AR30's 5 to 40 minutes would be 3 to 28 seconds of
    /// play, less than one attack run).</summary>
    public static readonly int[] Hours = { 1, 2, 4, 8 };

    /// <summary>The time chosen until the player chooses (authored: near what every mission kept before, 60 seconds).</summary>
    public const int FirstHours = 2;

    /// <summary>The least time a mission sets out with, hours: the first of <see cref="Hours"/>.</summary>
    public const int LeastHours = 1;

    /// <summary>Seconds of flight in an hour of the game, at sixty ticks a second.</summary>
    public const double SecondsPerHour = 2500 / 60.0;

    /// <summary>The farthest a reach is looked for, tiles: more than round any world, for one that burns next to nothing.</summary>
    public const double MostTiles = 4000;

    /// <summary>The mission as a sum: so many tiles there, so many home, and so many hours over the place.</summary>
    public SortieSum Sum(double tilesOut, double tilesHome, double hours)
    {
        double needed = Needed(tilesOut + tilesHome, hours);
        double there = tilesOut <= 0 ? 0 : Burn(tilesOut), over = Fuel.PerSecond * hours * SecondsPerHour;
        return new SortieSum(there, over, needed - there - over, Aboard);
    }

    /// <summary>The fuel to set out with for so many tiles in all and so many hours over the place, with what is kept back.</summary>
    public double Needed(double tiles, double hours) => Fuel.Home(MapCells, Burn(BingoRule.Hold.Tiles(tiles))) + Fuel.PerSecond * hours * SecondsPerHour;

    /// <summary>The most tiles in all, there and home, that leave so many hours over the place; negative when there is not even the fuel to set out,
    /// <see cref="MostTiles"/> for one no distance stops.</summary>
    public double MostTilesFor(double hours)
    {
        if (Needed(0, hours) > Aboard) return -1;
        if (Needed(MostTiles, hours) <= Aboard) return MostTiles;
        double can = 0, cannot = MostTiles;
        for (int i = 0; i < 40 && cannot - can > 0.01; i++)
        {
            double half = (can + cannot) / 2;
            if (Needed(half, hours) <= Aboard) can = half;
            else cannot = half;
        }
        return can;
    }

    /// <summary>
    /// How far she can go one way and still have <paramref name="total"/> left in all once she has flown on home from there: angles at the planet's
    /// middle, radians. Home is <paramref name="away"/> from her, and <paramref name="bearing"/> is how far the way she looks turns from the way
    /// home. With home where she stands it is half the total; otherwise the ring is drawn out towards home. 0 when even home is beyond her, π when no
    /// place on the planet is.
    /// </summary>
    public static double Reach(double total, double away, double bearing)
    {
        if (total <= 0 || total < away) return 0;
        // The farthest any place can make the round is all the way about the planet, less the way between the two.
        if (total >= 2 * Math.PI - away) return Math.PI;
        // Every point whose way out and way home add up to the total, from the cosine rule on a sphere.
        double reach = Math.Atan2(Math.Cos(away) - Math.Cos(total), Math.Sin(total) - Math.Sin(away) * Math.Cos(bearing));
        return Math.Clamp(reach, 0, Math.PI);
    }

    /// <summary>
    /// Whether the pass she is on may be flown out though it is time to go home (AR32: a run in progress is finished first unless fuel forbids): what is
    /// left of it may take no more than half of what she keeps back over the way home, so there is still a circuit to land with.
    /// </summary>
    public static bool MayFinishPass(double secondsLeft, double runPerSecond, double perSecond) =>
        secondsLeft >= 0 && runPerSecond * secondsLeft <= perSecond * MissionRule.ReserveSeconds / 2;
}

/// <summary>A mission's fuel in its parts: there, over the place, home with what is kept back, and what is aboard.</summary>
public readonly record struct SortieSum(double There, double Over, double Home, double Aboard)
{
    public double Needed => There + Over + Home;

    /// <summary>What is left over once all of it is flown; less than nothing when it does not reach.</summary>
    public double Left => Aboard - Needed;

    public bool Enough => Left >= 0;
}

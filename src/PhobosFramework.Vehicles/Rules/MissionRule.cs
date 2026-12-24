namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// The fuel of a mission over a map (Framework 0.892.0; docs/development/aircraft-orders.md, AO1): what an aircraft must keep to get home from
/// over its target, on the same map or across the world. The world's share is <see cref="BingoRule.Hold"/>'s, never a second margin. Game-free.
/// </summary>
/// <param name="PerSecond">Fuel burnt a second flying ahead over a map.</param>
/// <param name="CellsPerSecond">Its speed over a map.</param>
public readonly record struct MissionRule(double PerSecond, double CellsPerSecond)
{
    /// <summary>Flying time kept in hand over the way home, seconds: a circuit and a second try at landing (authored).</summary>
    public const double ReserveSeconds = 60;

    /// <summary>The least time over the target a mission is worth flying for, seconds (authored).</summary>
    public const double LeastOverTargetSeconds = 60;

    /// <summary>The fuel to cross so many cells and still have the reserve.</summary>
    public double OverMap(double cells) => PerSecond * (cells / System.Math.Max(0.1, CellsPerSecond) + ReserveSeconds);

    /// <summary>The fuel to come home: so many cells over this map (to the landing, or to the edge), then what the world flight burns, zero for a
    /// home on this map.</summary>
    public double Home(double cells, double worldBurn) => OverMap(cells) + BingoRule.Hold.Needed(worldBurn);

    /// <summary>The fuel to set out with: out and back over the world, or the cells there and back, and the least time over the target.</summary>
    public double Out(double cells, double worldBurnThereAndBack) => Home(cells, worldBurnThereAndBack) + PerSecond * LeastOverTargetSeconds;

    /// <summary>Whether it is time to turn for home. One that burns nothing never must.</summary>
    public bool Bingo(double aboard, double cells, double worldBurn) => PerSecond > 0 && aboard <= Home(cells, worldBurn);
}

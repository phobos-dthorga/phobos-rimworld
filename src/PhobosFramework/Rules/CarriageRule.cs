using System;

namespace Phobos.Framework.Rules;

/// <summary>How goods go between two towns (IN20, docs/development/world-industry.md): overland, by road, by river, or by harbour to harbour.</summary>
public enum CarriageWay
{
    Overland,
    Road,
    River,
    Harbour,
}

/// <summary>
/// Carriage by weight (IN20): what it costs to move a kilogram over a tile, by the way it goes, and how far a good's worth per kilogram lets it
/// travel. Every rate is the agent's figure [A], for the owner to tune: overland was set so that wood (about 3 silver a kilogram in the game) goes
/// about 20 tiles before carriage adds half its worth, steel about 25, and components past the 60-tile partner reach. A road halves it, a river
/// takes it to 0.4 and a harbour to 0.25, so a good road widens a market.
/// </summary>
public sealed class CarriageFigures
{
    /// <summary>Silver to move one kilogram one tile overland.</summary>
    public double overlandPerKgTile = 0.075;
    /// <summary>The share of the overland rate each better way costs.</summary>
    public double roadShare = 0.5, riverShare = 0.4, harbourShare = 0.25;
    /// <summary>The most carriage may add to a good's worth before nobody would buy it from so far away (half its worth).</summary>
    public double mostShareOfWorth = 0.5;
}

/// <summary>Carriage by weight (IN20): game-free, so a test, the replay and the game agree.</summary>
public static class CarriageRule
{
    /// <summary>The share of the overland rate a way costs.</summary>
    public static double WayShare(CarriageWay way, CarriageFigures f) => way switch
    {
        CarriageWay.Road => f.roadShare,
        CarriageWay.River => f.riverShare,
        CarriageWay.Harbour => f.harbourShare,
        _ => 1.0,
    };

    /// <summary>Silver to carry one kilogram this many tiles this way. Never below nothing.</summary>
    public static double PerKilogram(double tiles, CarriageWay way, CarriageFigures f) =>
        Math.Max(0.0, tiles) * Math.Max(0.0, f.overlandPerKgTile) * WayShare(way, f);

    /// <summary>How far, in tiles, a good of this worth per kilogram travels this way before carriage adds the most share of its worth.
    /// A free way, or a free good, has no limit.</summary>
    public static double Reach(double worthPerKg, CarriageWay way, CarriageFigures f)
    {
        double rate = Math.Max(0.0, f.overlandPerKgTile) * WayShare(way, f);
        if (rate <= 0.0) return double.PositiveInfinity;
        return Math.Max(0.0, worthPerKg) * Math.Max(0.0, f.mostShareOfWorth) / rate;
    }

    /// <summary>Whether a good of this worth per kilogram is worth carrying this many tiles this way.</summary>
    public static bool Carries(double worthPerKg, double tiles, CarriageWay way, CarriageFigures f) =>
        worthPerKg > 0.0 && tiles <= Reach(worthPerKg, way, f);
}

using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a world tile offers people who would live there, as <see cref="LandQualityRule"/> weighs it. <paramref name="GrowingTwelfths"/>: the
/// twelfths of the year warm enough to grow in (0 to 12); <paramref name="Hills"/>: the game's hilliness, 1 flat to 4 mountainous, 5 impassable;
/// <paramref name="PlantDensity"/>: the biome's own (0 to about 1); <paramref name="Pollution"/>: the tile's (0 to 1).
/// </summary>
public readonly record struct LandInputs(double GrowingTwelfths, double RainfallMm, double AverageTempC, double PlantDensity, bool River, bool Coast,
    int Hills, bool Caves, double Pollution, bool Road);

/// <summary>
/// How good a world tile's land is for a town, 0 to 100 (Framework 0.499.0; docs/development/location-matters-lessons.md, LM7, the idea from
/// Location Matters by Black Phoenix), and what that does to the towns drawn there: good land makes bigger kinds more likely and puts a few more
/// people in each, poor land the opposite. Every figure is authored [A], a gameplay simplification, not a model of farming or settlement. Game-free.
/// </summary>
public static class LandQualityRule
{
    /// <summary>Land of this score changes nothing about a town.</summary>
    public const double Middle = 50.0;

    /// <summary>On the best land the biggest kind is this many times as likely as on middling land, and the smallest this many times less [A]: 3.</summary>
    public static readonly double SizeStrength = Math.Log(3.0);

    /// <summary>How far a town's people may be raised or lowered by its land, as a share, on the best or worst [A].</summary>
    public const double PeopleSpread = 0.2;

    // Points for each part [A]; together they reach 100.
    public const double GrowingPoints = 35.0, RainPoints = 20.0, WarmthPoints = 10.0, PlantPoints = 10.0, RiverPoints = 10.0, CoastPoints = 5.0,
        RoadPoints = 5.0, HillPoints = 3.0, CavePoints = 2.0;

    /// <summary>Points taken for a fully polluted tile [A].</summary>
    public const double PollutionPoints = 30.0;

    /// <summary>Rain below this gives nothing, and this much more gives all its points, in mm a year [A].</summary>
    public const double DryMm = 200.0, WetSpanMm = 1300.0;

    /// <summary>The average temperature that gives all the warmth points, and how far from it gives none, in °C [A].</summary>
    public const double KindestC = 18.0, WarmthSpanC = 30.0;

    static double Clamp01(double x) => double.IsNaN(x) ? 0.0 : Math.Max(0.0, Math.Min(1.0, x));

    /// <summary>The land's score, 0 to 100.</summary>
    public static double Score(LandInputs land)
    {
        double score = GrowingPoints * Clamp01(land.GrowingTwelfths / 12.0)
            + RainPoints * Clamp01((land.RainfallMm - DryMm) / WetSpanMm)
            + WarmthPoints * Clamp01(1.0 - Math.Abs(land.AverageTempC - KindestC) / WarmthSpanC)
            + PlantPoints * Clamp01(land.PlantDensity)
            + (land.River ? RiverPoints : 0.0) + (land.Coast ? CoastPoints : 0.0) + (land.Road ? RoadPoints : 0.0) + (land.Caves ? CavePoints : 0.0)
            + land.Hills switch { <= 2 => HillPoints, 3 => HillPoints / 3.0, _ => 0.0 }
            - PollutionPoints * Clamp01(land.Pollution);
        return Math.Max(0.0, Math.Min(100.0, score));
    }

    /// <summary>How far from middling the land is: -1 on the worst, 0 in the middle, 1 on the best.</summary>
    public static double Lean(double score) => Math.Max(-1.0, Math.Min(1.0, (score - Middle) / Middle));

    /// <summary>
    /// What a kind's commonality is multiplied by on this land: kinds of size <paramref name="size"/> of 0 (smallest) to <paramref name="largest"/>.
    /// Bigger kinds grow likelier on good land and rarer on poor; a middle-sized kind is never changed.
    /// </summary>
    public static double SizeFactor(int size, int largest, double score)
    {
        if (largest <= 0) return 1.0;
        double place = 2.0 * Math.Max(0, Math.Min(largest, size)) / largest - 1.0;
        return Math.Exp(SizeStrength * Lean(score) * place);
    }

    /// <summary>What a town's people are multiplied by on this land: 0.8 on the worst to 1.2 on the best.</summary>
    public static double PeopleFactor(double score) => 1.0 + PeopleSpread * Lean(score);

    /// <summary>The land in five grades, 0 poor to 4 rich, for words.</summary>
    public static int Grade(double score) => score < 20.0 ? 0 : score < 40.0 ? 1 : score < 60.0 ? 2 : score < 80.0 ? 3 : 4;
}

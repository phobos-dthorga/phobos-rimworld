using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// Tracks' wear and tension (Framework 0.788.0; docs/development/vehicle-working-machines.md, section 4, "Tracks as built"), game-free. A
/// track's pins and bushings wear with the distance it runs, faster on rough ground and in tight turns, and as they wear the track
/// stretches and hangs slack until a mechanic takes it up. Too slack, it rides off its sprockets and idlers: the track's health falls
/// towards the thrown track the mobility rule already has. Real basis: undercarriage wear follows travel more than hours worked, and slack
/// comes from pitch stretch as pins wear [C]; every figure here is authored, a gameplay choice.
/// </summary>
public static class TrackWearRule
{
    /// <summary>What a war vehicle's tracks wear at, against a working machine's (the record's figure: tanks feel it too, at a third).</summary>
    public const double WarShare = 1.0 / 3.0;

    /// <summary>The least share of its own pace a moving vehicle is counted at (a crawl still covers ground).</summary>
    public const double LeastPace = 0.25;

    /// <summary>The most: flat out over its design speed counts at one and a half.</summary>
    public const double MostPace = 1.5;

    /// <summary>
    /// The distance it covers now, as a share of an hour at its own design speed: nothing while it stands or while it is carried (on a
    /// low loader, or in another vehicle's hold); its measured speed against its design speed while it moves, between
    /// <paramref name="least"/> and <paramref name="most"/>; 1 while it moves at a speed nobody measured (on the world map). Distance in
    /// its own terms, since a map's cells and the world's tiles are not to one scale.
    /// </summary>
    public static double Travel(bool moving, bool carried, double speed, double designSpeed, double least = LeastPace, double most = MostPace)
    {
        if (!moving || carried) return 0;
        if (speed <= 0 || designSpeed <= 0 || double.IsNaN(speed) || double.IsNaN(designSpeed)) return 1;
        return Math.Max(least, Math.Min(most, speed / designSpeed));
    }

    /// <summary>Whether a vehicle is being carried: not on a map, and not travelling under its own power in a caravan.</summary>
    public static bool Carried(bool spawned, bool inCaravan) => !spawned && !inCaravan;

    /// <summary>The share its class wears at: a third for a war vehicle, all of it for anything else.</summary>
    public static double ClassShare(bool war, double warShare = WarShare) => war ? Math.Max(0, warShare) : 1;
}

using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A stretch of a globe between two lines of longitude and two of latitude (Framework 0.852.0; LC28 in docs/development/launch-control.md), in degrees:
/// its west edge, its south edge, and how wide and how high it is. Game-free, with tests.
/// </summary>
public readonly record struct LongLatBox(double West, double South, double Wide, double High)
{
    /// <summary>How far outside its edges a place still counts as in it, in degrees: the corners themselves, whatever the last figure rounds to.</summary>
    const double Slack = 0.001;

    /// <summary>The box with these two places at opposite corners, whichever is which. It goes the shorter way round the globe, so one across the line
    /// where east meets west is as small as it looks.</summary>
    public static LongLatBox Between(double longitudeA, double latitudeA, double longitudeB, double latitudeB)
    {
        double across = Wrap(longitudeB - longitudeA);
        return new LongLatBox(across >= 0 ? Wrap(longitudeA) : Wrap(longitudeB), Math.Min(latitudeA, latitudeB), Math.Abs(across), Math.Abs(latitudeB - latitudeA));
    }

    /// <summary>Whether a place is in it, its edges included.</summary>
    public bool Holds(double longitude, double latitude)
    {
        double east = longitude - West;
        east -= 360 * Math.Floor(east / 360);
        return (east <= Wide + Slack || east >= 360 - Slack) && latitude >= South - Slack && latitude <= South + High + Slack;
    }

    /// <summary>The place at so much of its width from the west and of its height from the south, each 0 to 1.</summary>
    public (double Longitude, double Latitude) At(double across, double up) => (Wrap(West + Wide * across), South + High * up);

    /// <summary>An angle brought into -180 to 180.</summary>
    static double Wrap(double degrees) => degrees - 360 * Math.Floor((degrees + 180) / 360);
}

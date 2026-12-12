using System;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>
/// Track prediction as numbers (Radio 0.448.0; docs/development/computers-kit.md, "Track prediction"): from a moving thing's last two sightings in recon
/// pictures, its pace, where it should be now on the great circle through them, whether it heads for a place, and the margin, which grows with the gap
/// between the pictures and shrinks with more of them. Predicted from what was seen, never from the game's own record of where a thing is going.
/// Points are directions from the planet's centre; any length will do.
/// </summary>
public static class TrackRule
{
    /// <summary>Sightings kept for each thing, and how long one is kept, in days [authored]: the store never grows past them.</summary>
    public const int KeptPerThing = 6;
    public const double ForgetDays = 5;
    /// <summary>How far ahead a road is walked, in tiles [authored].</summary>
    public const int RoadTiles = 60;
    /// <summary>The margin as a share of what lies ahead: a fifth, and a tenth more for every six hours between the two sightings [authored: a simple model,
    /// not a statistical one].</summary>
    public const double MarginBase = 0.2, MarginPerGap = 0.1, GapHours = 6;
    /// <summary>The least margin on the map, in tiles, so a patch never shrinks to a point [authored, for looks].</summary>
    public const double LeastWidthTiles = 1.5;
    /// <summary>The slowest pace that counts as moving, in tiles a day [authored]: below it the thing is taken to be standing still.</summary>
    public const double LeastPace = 0.5;

    /// <summary>Its pace, in tiles a day, from the tiles between two sightings and the hours between them; 0 when no time passed.</summary>
    public static double Pace(double tiles, double hours) => hours > 0 ? tiles / hours * 24 : 0;

    /// <summary>Whether a pace between two sightings is too slow to follow (<see cref="LeastPace"/>): the thing is taken to be standing still.</summary>
    public static bool StandsStill(double tilesPerDay) => tilesPerDay < LeastPace;

    /// <summary>The margin, as a share of the distance ahead and of the time to arrive: (a fifth + a tenth for each six hours between the last two sightings),
    /// over the square root of one less than the sightings.</summary>
    public static double Margin(double gapHours, int sightings) =>
        (MarginBase + MarginPerGap * Math.Max(0, gapHours) / GapHours) / Math.Sqrt(Math.Max(1, sightings - 1));

    /// <summary>How many tiles it has gone since it was last seen, at its pace.</summary>
    public static double Gone(double tilesPerDay, double hoursSince) => Math.Max(0, tilesPerDay * hoursSince / 24);

    /// <summary>The hours to cover a distance at a pace; infinite when it is not moving.</summary>
    public static double HoursTo(double tiles, double tilesPerDay) => tilesPerDay > 0 ? tiles / tilesPerDay * 24 : double.PositiveInfinity;

    /// <summary>The patch's width on the map, in tiles: the margin of the distance it has gone since it was last seen, never under <see cref="LeastWidthTiles"/>.</summary>
    public static double Width(double margin, double tilesGone) => Math.Max(LeastWidthTiles, 2 * margin * tilesGone);

    /// <summary>How plainly the patch shows, from 1 when made to a quarter at its arrival or at twice its margin's day, whichever is sooner.</summary>
    public static double Strength(double hoursSince, double hoursToArrive)
    {
        double over = double.IsInfinity(hoursToArrive) || hoursToArrive <= 0 ? 48 : Math.Min(hoursToArrive, 48);
        return Math.Clamp(1 - 0.75 * hoursSince / over, 0.25, 1);
    }

    /// <summary>Whether a prediction is over: past its arrival, or two days past its last sighting with no arrival [authored].</summary>
    public static bool Over(double hoursSince, double hoursToArrive) =>
        hoursSince > (double.IsInfinity(hoursToArrive) ? 48 : hoursToArrive * (1 + MarginBase));

    /// <summary>The point an angle (radians) beyond <paramref name="last"/> on the great circle from <paramref name="earlier"/> through it, as a unit direction.
    /// The same point when the two are one.</summary>
    public static Vec3 Beyond(Vec3 earlier, Vec3 last, double angle)
    {
        Vec3 b = last.Normalized;
        Vec3 n = earlier.Normalized.Cross(b);
        if (n.Length < 1e-9) return b;
        n = n.Normalized;
        return (b * Math.Cos(angle) + n.Cross(b) * Math.Sin(angle)).Normalized;
    }

    /// <summary>
    /// Whether a place lies ahead on the line from <paramref name="earlier"/> through <paramref name="last"/>, within the margin: its distance off the line no
    /// more than the margin of its distance ahead, or a tile's angle (<paramref name="tileAngle"/>). <paramref name="ahead"/> is the angle to it along
    /// the line, in radians.
    /// </summary>
    public static bool HeadsFor(Vec3 earlier, Vec3 last, Vec3 place, double margin, double tileAngle, out double ahead)
    {
        ahead = 0;
        Vec3 a = earlier.Normalized, b = last.Normalized, p = place.Normalized;
        Vec3 n = a.Cross(b);
        if (n.Length < 1e-9) return false;
        n = n.Normalized;
        double up = p.Dot(n);
        double off = Math.Asin(Math.Clamp(Math.Abs(up), 0, 1));
        Vec3 onLine = (p + n * -up).Normalized;
        // Ahead of the last sighting, going the way it went: on the far side of it from the earlier one.
        double sinAlong = b.Cross(onLine).Dot(n), cosAlong = b.Dot(onLine);
        double along = Math.Atan2(sinAlong, cosAlong);
        if (along <= 0) return false;
        ahead = along;
        return off <= Math.Max(tileAngle, margin * along);
    }
}

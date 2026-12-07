using RimWorld;
using UnityEngine;

namespace Phobos.Radio.Services;

/// <summary>
/// How fast and which way a radar contact goes, from two plots of it (Radio 0.234.0's rule, shared since UA2 in
/// docs/development/autonomous-aircraft.md): the colony's tracks (<see cref="RadarTracks.MotionOf"/>) and a vehicle's own picture both read it,
/// so the two never disagree. A plot is a point on the globe or, over one map, a cell; the speed is in km an hour, the heading in degrees
/// from north.
/// </summary>
public static class RadarMotion
{
    /// <summary>Between two plots on the globe; null where the second is no later than the first.</summary>
    public static (float Kmh, float Heading)? OverWorld(Vector3 from, int fromTick, Vector3 to, int toTick)
    {
        if (toTick <= fromTick) return null;
        (float heading, float tiles) = RadarPlaces.From(from, to);
        return (Kmh(tiles * RadioRulesDef.Current.radarMetresPerWorldTile, toTick - fromTick), heading);
    }

    /// <summary>Between two plots over one map, in cells; null where the second is no later than the first.</summary>
    public static (float Kmh, float Heading)? OverMap(Vector3 from, int fromTick, Vector3 to, int toTick, float metresPerCell)
    {
        if (toTick <= fromTick) return null;
        Vector3 offset = to - from;
        return (Kmh(new Vector2(offset.x, offset.z).magnitude * metresPerCell, toTick - fromTick), HeadingOf(offset.x, offset.z));
    }

    /// <summary>A distance gone in so many ticks, as km an hour.</summary>
    public static float Kmh(float metres, int ticks) => ticks <= 0 ? 0f : metres / 1000f / (ticks / (float)GenDate.TicksPerHour);

    /// <summary>The bearing of an east and north offset, degrees clockwise from north.</summary>
    public static float HeadingOf(float east, float north) => (Mathf.Atan2(east, north) * Mathf.Rad2Deg + 360f) % 360f;
}

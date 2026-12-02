using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// How a boom that turns and tilts is drawn on the map's slant (Radio 0.155.0). Game-free. The map is seen from above and a little from the south, so
/// height shows as a shift up the screen: a boom pointed at the horizon is as long as its picture, and one pointed overhead is short and points up the screen.
/// </summary>
public static class SkyAim
{
    /// <summary>How far up the screen a thing one cell high shows, in cells [authored, for looks].</summary>
    public const double Slant = 0.55;

    /// <summary>The boom's bearing on the screen, in degrees clockwise from up it, and its length as a share of the picture's.</summary>
    public static (double BearingDegrees, double Length) OnScreen(double bearingDegrees, double elevationDegrees)
    {
        double bearing = bearingDegrees * Math.PI / 180.0, up = elevationDegrees * Math.PI / 180.0;
        double right = Math.Sin(bearing) * Math.Cos(up), along = Math.Cos(bearing) * Math.Cos(up) + Slant * Math.Sin(up);
        double length = Math.Sqrt(right * right + along * along);
        return length < 1e-6 ? (0.0, 0.0) : (Math.Atan2(right, along) * 180.0 / Math.PI, Math.Min(1.0, length));
    }
}

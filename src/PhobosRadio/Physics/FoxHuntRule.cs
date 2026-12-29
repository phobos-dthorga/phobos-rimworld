using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// A fox hunt's course (Radio 0.611.0; RN38 in docs/development/radio-life-on-the-air.md): the hunter stops a few times to take a bearing, off the straight line to one side and the other so
/// that the bearings cross, and each stop is nearer. The better their head for it, the fewer stops. Every figure is authored [A]. Game-free.
/// </summary>
public static class FoxHuntRule
{
    /// <summary>How many bearings somebody needs, by their Intellectual: five with none, two from 18.</summary>
    public static int Stops(int skill) => Math.Clamp(5 - Math.Max(0, skill) / 6, 2, 5);

    /// <summary>Where the stop of this number (from 0) lies, from where they set out to where it is hidden: each a like share farther along, aside by a fifth of what is left, left and right in turn.</summary>
    public static (double X, double Z) Stop(double fromX, double fromZ, double foxX, double foxZ, int number, int stops)
    {
        double along = (number + 0.5) / (stops + 0.5), aside = 0.2 * (1.0 - along) * (number % 2 == 0 ? 1.0 : -1.0), x = foxX - fromX, z = foxZ - fromZ;
        return (fromX + x * along - z * aside, fromZ + z * along + x * aside);
    }
}

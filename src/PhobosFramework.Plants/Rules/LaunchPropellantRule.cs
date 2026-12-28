using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Whether a launcher holds enough propellant for a launch (Framework 0.669.0; docs/development/fractional-distillation.md, FD3). A store counts as full when it
/// is within <see cref="Slack"/> of what a launch takes, so a flask's rounding never holds a launch.
/// </summary>
public static class LaunchPropellantRule
{
    /// <summary>Kilograms a store may be short and still count as enough.</summary>
    public const double Slack = 0.05;

    /// <summary>The first propellant held short of what a launch takes, by its place in the lists; -1 when all are enough.</summary>
    public static int FirstShort(IReadOnlyList<double> held, IReadOnlyList<double> needed)
    {
        for (int i = 0; i < needed.Count; i++)
        {
            double have = i < held.Count ? held[i] : 0;
            if (have + Slack < needed[i]) return i;
        }
        return -1;
    }

    /// <summary>How full the stores are for a launch, from 0 to 1 (Framework 0.847.0): the least full of them, each counted full within <see cref="Slack"/>; 1
    /// where nothing is needed.</summary>
    public static float Share(IReadOnlyList<double> held, IReadOnlyList<double> needed)
    {
        double least = 1;
        for (int i = 0; i < needed.Count; i++)
        {
            if (needed[i] <= 0) continue;
            double have = i < held.Count ? held[i] : 0;
            least = System.Math.Min(least, have + Slack >= needed[i] ? 1 : System.Math.Max(0, have) / needed[i]);
        }
        return (float)least;
    }
}

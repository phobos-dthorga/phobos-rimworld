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
}

using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The magazine of a gun in a pod (Framework 0.930.0; docs/development/vehicle-f35b-stores.md, JW17), game-free, with tests: how many things fill it, and
/// what so many of them are in rounds. A gun's Def says what one round takes, a twentieth of a steel or one shell, so both ways round lose nothing.
/// </summary>
public static class GunPodRule
{
    // A share as the game keeps it (0.05f) is not quite what was written.
    const double Slack = 1e-4;

    /// <summary>How many things fill what is missing; the last of them may hold more rounds than still go in, which are lost. None where nothing is missing.</summary>
    public static int ThingsFor(int missing, double thingsPerRound) =>
        missing <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(missing * Math.Max(0, thingsPerRound) - Slack));

    /// <summary>The rounds so many things are, and no more than are missing.</summary>
    public static int RoundsFrom(int things, double thingsPerRound, int missing) =>
        things <= 0 || missing <= 0 ? 0 : thingsPerRound <= 0 ? missing : Math.Min(missing, (int)Math.Floor(things / thingsPerRound + Slack));
}

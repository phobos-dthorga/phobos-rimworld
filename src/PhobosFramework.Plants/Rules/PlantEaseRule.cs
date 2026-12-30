using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How far a machine turns itself down before the batteries on its power line run flat, game-free (Framework 0.1029.0;
/// docs/development/machines-and-chemistry/cell-hall.md, HM152). Where <see cref="ChargeReserveRule"/> puts whole loads out in the order of their ranks, one
/// machine with a setting goes down it a step at a time: to half first, then off.
/// </summary>
public static class PlantEaseRule
{
    /// <summary>
    /// How many steps down it stands now. Nothing goes further down while the batteries gain, however low they are: a battery just built, or one a night drew down,
    /// is no reason to stop a machine its power line can carry. It comes back up only while they gain, a little past where it went down.
    /// </summary>
    /// <param name="share">The batteries' charge, 0 to 1.</param>
    /// <param name="charging">They gain charge now, with what the machine draws as it stands.</param>
    /// <param name="steps">How many steps down its setting has.</param>
    /// <param name="previous">The answer at the last look.</param>
    public static int Steps(double share, bool charging, int steps, int previous)
    {
        int now = ChargeReserveRule.Depth(share, ChargeReserveRule.MachineFloorShare, steps, previous, charging);
        return charging ? Math.Min(now, Math.Clamp(previous, 0, Math.Max(0, steps))) : now;
    }
}

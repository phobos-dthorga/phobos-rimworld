using System;
using Phobos.Framework.Vehicles.Rules;

namespace Phobos.Framework.Rules;

/// <summary>
/// A walk-in machine's sums, game-free (Framework 0.723.0; docs/development/walk-in-machines.md, WR1, WR10 and WR16): how many people work
/// inside it at once, and how loud a running machine is to someone inside it.
/// </summary>
public static class WalkInRule
{
    /// <summary>
    /// How many may work inside at once (WR10, many hands): one at each work point the inside's plan has, never more than the shared rule
    /// gives a machine of its size (<see cref="ManyHandsRule.BySize"/>), and never fewer than one.
    /// </summary>
    public static int Hands(int workPoints, int cells) => Math.Max(1, Math.Min(workPoints, ManyHandsRule.BySize(cells)));

    /// <summary>The hands for a plan, on a machine of <paramref name="cells"/> cells.</summary>
    public static int Hands(CabinPlan plan, int cells) => Hands(CabinLayoutRule.Count(plan, CabinCell.WorkPoint), cells);

    /// <summary>
    /// How loud a running machine of <paramref name="atMetre"/> decibels is to ears that hear <paramref name="hearing"/> of what healthy ears
    /// do, standing inside it (WR16): at the nearest distance the noise rules count, a metre, with no wall between
    /// (<see cref="LoudnessRule"/>). A simplification: inside a real engine room the walls echo and it is louder still.
    /// </summary>
    public static double HeardInside(double atMetre, double hearing) => LoudnessRule.Heard(LoudnessRule.Level(atMetre, 1, 0), hearing);
}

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

    /// <summary>
    /// Whether a team may work on a large repair inside now (Framework 0.724.0; the owner's answer to card wi-inside-while-running, 16 Dec 2026:
    /// "The player can choose"): with the machine switched off, always; switched on, only where its builders may lock it out themselves
    /// (<paramref name="buildersLockOut"/>), the first one in switching it off at its panel. Else the work waits for the player's switch.
    /// </summary>
    public static bool MayWork(bool switchedOn, bool buildersLockOut) => !switchedOn || buildersLockOut;

    /// <summary>Whether the builders going in should switch the machine off now: they may, it is on, and a repair is ready for them.</summary>
    public static bool ShouldLockOut(bool switchedOn, bool buildersLockOut, bool repairReady) => switchedOn && buildersLockOut && repairReady;

    /// <summary>Whether the last one out switches it back on: only what the builders switched off themselves, never the player's own switch.</summary>
    public static bool ShouldSwitchBackOn(bool lockedOutByBuilders, bool switchedOn) => lockedOutByBuilders && !switchedOn;

    /// <summary>
    /// Whether the builders' lock-out still stands (fault-read 16 Dec 2026, A5): it ends once the player has touched the switch since, which
    /// the game shows as a wish the switch does not yet match (<paramref name="playerWantsFlick"/>). From then on the switch is the player's,
    /// and the last one out leaves it as the player asked.
    /// </summary>
    public static bool LockOutStands(bool lockedOutByBuilders, bool playerWantsFlick) => lockedOutByBuilders && !playerWantsFlick;

}

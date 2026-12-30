using Phobos.Framework.Rules;
using RimWorld;

namespace Phobos.Framework.Machines;

/// <summary>
/// Shedding before flat for our buildings (Framework 0.631.0; docs/development/machine-systems.md, MS8): the shared rule "stored charge is
/// never flattened by surprise" (phobos-modkit's rules/designs.md), on the game's power net. As the batteries on a building's net fall toward
/// <see cref="FloorShare"/>, machines that set their own draw switch themselves off in rank order, rank 1 first, by
/// <see cref="ChargeReserveRule"/>, the rule vehicles' loads already keep; they come back by themselves once the batteries charge again. A
/// net with no batteries has nothing to flatten, and sheds nothing.
/// </summary>
/// <remarks>
/// Since Framework 0.722.0 every machine reads its net's batteries from the power-net ledger (MS7, <see cref="PowerNetLedger"/>): one sum a
/// net a look, shared by all on it. The ledger reads nets and never changes what is joined to them, so it never makes the game rebuild one.
/// </remarks>
public static class MachineShedding
{
    /// <summary>How many ranks our buildings shed in [A]: 1 comforts and idle machines, 2 work machines (computers), 3 the last before flat.</summary>
    public const int Ranks = 3;

    /// <summary>The share of the batteries' whole charge by which every rank is out [A]: a tenth, kept for lights and what is never shed.</summary>
    public const double FloorShare = ChargeReserveRule.MachineFloorShare;

    /// <summary>The batteries' charge on a net as a share of what they hold, and whether they are gaining; null with no batteries.</summary>
    public static (double share, bool charging)? Batteries(PowerNet? net)
    {
        if (PowerNetLedger.Read(net) is not { BatteryShare: { } share } sums) return null;
        // Gaining as the game counts it: its sources give more than its users draw (PowerNet.CurrentEnergyGainRate, before its tick scaling).
        return (share, sums.Supply > sums.Draw);
    }

    /// <summary>How many ranks are out now on that charge, from the last answer (<see cref="ChargeReserveRule.Depth"/>).</summary>
    public static int Depth(double share, bool charging, int previousDepth) =>
        ChargeReserveRule.Depth(share, FloorShare, Ranks, previousDepth, charging);
}

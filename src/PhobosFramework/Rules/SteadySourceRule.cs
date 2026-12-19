using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A small source that gives the same watts day and night beside a building's battery (Framework 0.440.0; docs/development/rtg.md): a sealed radioisotope
/// cell. It carries the building's draw first, and what is left goes into the battery. Game-free.
/// </summary>
public static class SteadySourceRule
{
    /// <summary>What the building still needs from elsewhere, and what the source has to spare, in watts.</summary>
    public static (double Short, double Spare) Split(double drawWatts, double sourceWatts)
    {
        double draw = Math.Max(0, drawWatts), source = Math.Max(0, sourceWatts);
        return (Math.Max(0, draw - source), Math.Max(0, source - draw));
    }

    /// <summary>Whether it carries a building by itself, by the most that building ever draws, so that it never drops out as it starts to work.</summary>
    public static bool Carries(double mostWatts, double sourceWatts) => sourceWatts > 0 && mostWatts <= sourceWatts;

    /// <summary>The share of its charge a battery that cut out must have again before it gives power, a tenth above its low warning. Without the wait a
    /// building charged by a source smaller than its draw would come and go with every spoonful.</summary>
    public static double RestartShare(BatteryChemistry chemistry) => Math.Min(0.95, chemistry.LowShare + 0.1);

    /// <summary>
    /// Whether a building's standby battery is cut out, as a depth of the shared stored-charge rule (Framework 0.795.0; docs/development/
    /// machine-systems.md, the finishing plan's step 2: "shedding in one place"): 1 out, 0 giving power. The building is its battery's one load,
    /// so <see cref="ChargeReserveRule"/> runs with one rank, no headroom, the cut-off as its floor and <see cref="RestartShare"/> as the line it
    /// must charge back past. A cracked battery is out, and one at its cut-off exactly gives nothing, as <see cref="StorageBatteryRule.Supplies"/> says.
    /// Not charging, one that went out stays out, as the rule keeps every load it has shed.
    /// </summary>
    public static int CutOutDepth(BatteryChemistry chemistry, BatteryState state, int previousDepth, bool charging)
    {
        if (!StorageBatteryRule.Supplies(state, chemistry)) return 1;
        double margin = Math.Max(0, RestartShare(chemistry) - chemistry.CutoffShare);
        return ChargeReserveRule.Depth(state.Charge, chemistry.CutoffShare, 1, previousDepth, charging, headroom: 0, recoveryMargin: margin);
    }
}

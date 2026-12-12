using System;
using DubsBadHygiene;
using Phobos.Framework.Hygiene;
using Verse;

namespace Phobos.VehicleSystems.Hygiene;

/// <summary>Pumps a septic tank beside the truck. It only draws: the load goes back out as barrels through the item port. The tank counts
/// its load in barrels (Framework 0.632.0, the owner's choice of 12 Dec 2026: one item to one unit), so Dubs' sewage is counted at Dubs'
/// own 25 units to a barrel.</summary>
public class Port_DubsSeptic : TankPort
{
    /// <summary>Units of Dubs Bad Hygiene's sewage to one unit of the tank's load: 25, a barrel's worth.</summary>
    public float sewagePerUnit = 1f;

    public override float Draw(CompPhobosTank tank, float most, out string? reason)
    {
        reason = null;
        if (PlumbingFeed.LiteMode) return 0f;
        float perUnit = sewagePerUnit > 0f ? sewagePerUnit : 1f;
        foreach (Thing thing in Port_DubsPlumbing.ThingsBeside(tank))
        {
            CompSepticTank? septic = thing.TryGetComp<CompSepticTank>();
            if (septic == null || septic.sewageBuffer <= 0f) continue;
            float taken = Math.Min(most * perUnit, septic.sewageBuffer);
            septic.sewageBuffer -= taken;
            return taken / perUnit;
        }
        reason = "PhobosVehicleSystems_TankNoSeptic".Translate().Resolve();
        return 0f;
    }
}

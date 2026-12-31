using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>What drives a plant when its electricity fails: a comp beside it with an engine and a tank (Framework 0.1053.0).</summary>
public interface IPlantStandby
{
    /// <summary>Its engine turns now, so the plant works as if it had its electricity, one step down its own setting.</summary>
    bool Drives { get; }
}

/// <summary>
/// A machine that is the last on its power line to lose its electricity (Framework 0.1053.0; docs/development/machines-and-chemistry/blast-furnace.md, HM211). The game puts out
/// machines at random when a line runs short, and lets none back on that would make it short again: so once this one is out, as few others as may be are put out for it,
/// and the game itself then keeps the line as it stands. Nothing is put out where that would not be enough, or while a solar flare has everything out.
/// </summary>
public static class PowerFirst
{
    /// <returns>How many others went out for it: none while it has its electricity, or where that would not give it any.</returns>
    public static int Take(CompPowerTrader power, System.Func<Thing, bool> alsoFirst)
    {
        if (power.PowerOn || power.PowerNet is not { } net || !FlickUtility.WantsToBeOn(power.parent) || power.parent.IsBrokenDown()
            || net.Map.gameConditionManager.ElectricityDisabled(net.Map)) return 0;
        double wants = -power.EnergyOutputPerTick;
        if (wants <= 0) return 0;
        List<CompPowerTrader> others = net.powerComps.Where(each => each != power && each.PowerOn && each.EnergyOutputPerTick < 0f && !alsoFirst(each.parent)).ToList();
        if (PowerFirstRule.PutOut(net.CurrentEnergyGainRate() + net.CurrentStoredEnergy(), wants, others.Select(static each => (double)-each.EnergyOutputPerTick).ToList()) is not { } goes) return 0;
        foreach (int each in goes) others[each].PowerOn = false;
        power.PowerOn = true;
        return goes.Count;
    }
}

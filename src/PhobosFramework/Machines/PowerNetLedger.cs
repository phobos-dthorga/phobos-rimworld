using System.Runtime.CompilerServices;
using Phobos.Framework.Debug;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// The power-net ledger (Framework 0.722.0; docs/development/machine-systems.md, MS7): each power net summed once a look (its sources'
/// supply, its users' draw, its batteries' charge), and that one sum read by every machine on it: a generator for the share of its output
/// used, a machine that sheds before its batteries run flat, and later a parked vehicle on the net.
/// </summary>
/// <remarks>
/// <para><b>It never makes the game rebuild a net</b> (the owner's newest recording of 10 Dec 2026: its longest stall was a net rebuild). It
/// only reads a net's lists and each comp's figures, the same way the game's own <c>PowerNet.CurrentEnergyGainRate</c> does, and never
/// touches what is joined to a net or asks the map to look at its nets again.</para>
/// <para>Nothing is saved: a sum is kept beside its net for one look (<see cref="FreshTicks"/>) and worked out again after that. A net the game
/// throws away on a rebuild takes its sum with it (a weak table keyed by the net), so nothing grows with the game's rebuilds.</para>
/// </remarks>
public static class PowerNetLedger
{
    /// <summary>How long a net's sum is reused: one look, as every machine looks once in that span.</summary>
    public const int FreshTicks = GenTicks.TickRareInterval;

    sealed class Entry
    {
        public bool summed;
        public int tick;
        public PowerNetSums sums;
    }

    static readonly ConditionalWeakTable<PowerNet, Entry> Entries = new();

    /// <summary>The net's sums, worked out at most once a look; null without a net.</summary>
    public static PowerNetSums? Read(PowerNet? net)
    {
        if (net == null) return null;
        int now = Find.TickManager.TicksGame;
        Entry entry = Entries.GetValue(net, static _ => new Entry());
        if (entry.summed && now - entry.tick < FreshTicks && now >= entry.tick) return entry.sums;
        using (PhobosTiming.Measure("power-net ledger"))
        {
            entry.sums = Sum(net);
        }
        entry.tick = now;
        entry.summed = true;
        return entry.sums;
    }

    /// <summary>Sums one net as the game counts it: a comp's figure counts only while it is on.</summary>
    static PowerNetSums Sum(PowerNet net)
    {
        double supply = 0, draw = 0, stored = 0, storedMax = 0;
        for (int i = 0; i < net.powerComps.Count; i++)
        {
            CompPowerTrader comp = net.powerComps[i];
            if (!comp.PowerOn) continue;
            float output = comp.PowerOutput;
            if (output > 0f) supply += output;
            else draw -= output;
        }
        for (int i = 0; i < net.batteryComps.Count; i++)
        {
            CompPowerBattery battery = net.batteryComps[i];
            stored += battery.StoredEnergy;
            storedMax += battery.Props.storedEnergyMax;
        }
        return new PowerNetSums(supply, draw, stored, storedMax, net.batteryComps.Count);
    }
}

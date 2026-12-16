using System.Collections.Generic;
using System.Text;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// A building machine that gives power (Framework 0.722.0; docs/development/machine-systems.md, MS14, and docs/development/walk-in-machines.md,
/// WR15 and WR17: the generator hall). Its output is its rated watts (<see cref="CompProperties_PhobosMachine.outputWatts"/>) by the factor of
/// the stages in force (<see cref="Effect_PowerOutput"/>), and nothing while a stage stops it or it is switched off; the game's own power plant
/// gives it to the net (<see cref="CompPowerPlantPhobosMachine"/>). Its fuel is burned here, at its looks, by the share of the net's supply
/// that is used (<see cref="PowerNetLedger"/>, <see cref="FuelEnergyRule.BurnShare"/>): a generator on a lightly loaded net burns less, as a
/// real set does, while still offering all it can give, so a net is never left short between looks.
/// </summary>
public partial class CompPhobosMachine
{
    /// <summary>The stages' factor on its output, worked out again with the stages (not saved).</summary>
    float outputFactor = 1f;
    /// <summary>The share of its net's supply used at the last look, from the ledger (a cache, worked out again at each look; not saved).</summary>
    double netLoad;
    /// <summary>What it burned a day at the last look, for its line (a cache, worked out again at each look; not saved).</summary>
    float fuelPerDay;

    /// <summary>What it burned a day at the last look, in its fuel's units: what a resting place's sums burn it at (Framework 0.734.0).</summary>
    public float FuelPerDay => fuelPerDay;

    /// <summary>Whether it gives power: its Def gives it rated watts.</summary>
    public bool IsGenerator => Props.outputWatts > 0f;

    /// <summary>What it would give now, in watts: its rated output by its stages' factor; nothing while stopped or switched off. The game's
    /// power plant gives nothing besides while it has no fuel, is broken down or is off.</summary>
    public float OwnOutput => !IsGenerator || Stopped || !SwitchedOn ? 0f : Props.outputWatts * outputFactor;

    /// <summary>Whether it is giving power to its net now.</summary>
    public bool Generating => IsGenerator && power is { PowerOn: true, PowerOutput: > 0.01f };

    /// <summary>What it gives now as a share of its rated output, 0 to 1.</summary>
    public float OutputShare => Generating ? power!.PowerOutput / Props.outputWatts : 0f;

    /// <summary>The share of its net's supply that was used at the last look, 0 to 1.</summary>
    public double NetLoad => netLoad;

    /// <summary>Burns its fuel for the time since the last look, by the share of what it gives that its net uses.</summary>
    void RunGenerator(double hours)
    {
        if (!IsGenerator) return;
        bool giving = Generating;
        netLoad = PowerNetLedger.Read(power?.PowerNet) is { } sums ? PowerLedgerRule.LoadShare(sums) : 0;
        double share = FuelEnergyRule.BurnShare(netLoad, Props.idleBurnShare, giving);
        fuelPerDay = 0f;
        if (fuel != null)
        {
            float perDayAtFull = fuel.Props.fuelConsumptionRate;
            fuelPerDay = (float)(perDayAtFull * share);
            double burned = FuelEnergyRule.Burned(perDayAtFull, hours / GenDate.HoursPerDay, share);
            if (burned > 0) fuel.ConsumeFuel((float)burned);
        }
        if (giving && Seen.Wants("machines.generator", parent))
        {
            Seen.Note("machines.generator", parent, null, parent.def.defName, new[]
            {
                new KeyValuePair<string, double>("watts", power!.PowerOutput),
                new KeyValuePair<string, double>("load", netLoad),
                new KeyValuePair<string, double>("fuelPerDay", fuelPerDay),
            });
        }
    }

    /// <summary>Its line for the inspect pane: what it gives of its rated output, how much of it the net uses, and what it burns.</summary>
    void GeneratorLine(StringBuilder text)
    {
        if (!IsGenerator) return;
        float given = Generating ? power!.PowerOutput : 0f;
        text.Append("PhobosFramework_GeneratorGives".Translate(
            given.ToString("N0").Named("WATTS"),
            Props.outputWatts.ToString("N0").Named("RATED"),
            ((float)netLoad).ToStringPercent().Named("USED"),
            fuelPerDay.ToString("0.#").Named("FUEL")).Resolve());
    }
}

/// <summary>
/// The game's power plant, giving what its building's machine says (Framework 0.722.0): its rated watts by its stages, through the game's own
/// way of giving power, so the game still takes it to nothing while the building has no fuel, is broken down or is switched off. Its Def's
/// <c>basePowerConsumption</c> is the rated output as a negative number, as the game's own generators write it.
/// </summary>
public class CompPowerPlantPhobosMachine : CompPowerPlant
{
    CompPhobosMachine? machine;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        machine = parent.GetComp<CompPhobosMachine>();
    }

    protected override float DesiredPowerOutput => machine?.OwnOutput ?? -Props.PowerConsumption;
}

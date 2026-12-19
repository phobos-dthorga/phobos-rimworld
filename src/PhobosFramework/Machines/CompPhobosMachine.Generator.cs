using System.Collections.Generic;
using System.Text;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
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

    /// <summary>Whether it is a generator whose output and fuel its machine sets: its Def gives it rated watts.</summary>
    public bool IsGenerator => Props.outputWatts > 0f;

    /// <summary>
    /// Whether it gives power at all (Framework 0.795.0): a generator of the machine's own, or any power plant whose output its own comp sets, as
    /// a radioisotope generator's is. Either reads its net's ledger and has the one power line; only the first burns fuel here.
    /// </summary>
    public bool GivesPower => IsGenerator || power is CompPowerPlant;

    /// <summary>What it gives at its best, in watts: the machine's rated output, or its power comp's own figure (a plant's is negative).</summary>
    public float RatedWatts => IsGenerator ? Props.outputWatts : power is CompPowerPlant plant ? Mathf.Max(0f, -plant.Props.PowerConsumption) : 0f;

    /// <summary>What it would give now, in watts: its rated output by its stages' factor; nothing while stopped or switched off. The game's
    /// power plant gives nothing besides while it has no fuel, is broken down or is off.</summary>
    public float OwnOutput => !IsGenerator || Stopped || !SwitchedOn ? 0f : Props.outputWatts * outputFactor;

    /// <summary>Whether it is giving power to its net now.</summary>
    public bool Generating => GivesPower && power is { PowerOn: true, PowerOutput: > 0.01f };

    /// <summary>What it gives now as a share of its rated output, 0 to 1.</summary>
    public float OutputShare => Generating && RatedWatts > 0f ? power!.PowerOutput / RatedWatts : 0f;

    /// <summary>The share of its net's supply that was used at the last look, 0 to 1.</summary>
    public double NetLoad => netLoad;

    /// <summary>
    /// The share of its full heat it gives its room now, 0 to 1 (fault-read 16 Dec 2026, A4): what it burns, as a share of its burn at full
    /// load, since the fuel's energy is what ends as heat. Nothing while it gives no power (stopped by a stage, stalled, switched off, out of
    /// fuel or broken down). Read live, with the net's load from the last look. A gameplay simplification: all of a set's waste heat goes to
    /// its room, in step with its fuel, with no warm-up or cool-down of the engine itself.
    /// </summary>
    public float HeatShare => (float)FuelEnergyRule.BurnShare(netLoad, Props.idleBurnShare, Generating);

    /// <summary>Whether it gave power at the last look of its stack; null after a load or being set down, so neither makes a cold start's puff.
    /// Looks only, not saved.</summary>
    bool? stackWasGiving;
    static readonly object StackKey = new();

    /// <summary>
    /// Its stack (Framework 0.810.0, FX8 of docs/development/more-effects.md): the vehicles' exhaust rule read from its share of its net's load,
    /// nothing at idle, a grey haze cruising, dark puffs from hard work, and a black puff as it starts. Renewed at each look; a sign of work.
    /// </summary>
    void Stack()
    {
        bool giving = Generating;
        Effects.PhobosBuildingFxRulesDef fx = Effects.PhobosBuildingFxRulesDef.Rules;
        (float halfLength, float halfWidth) = Phobos.VehicleSystems.MachineFx.Half(parent);
        (float forward, float right, float spread) = Phobos.VehicleSystems.MachineFx.Place(halfLength, halfWidth, Phobos.VehicleSystems.FxSpot.Exhaust);
        Effects.FxEmission puff = Effects.FxEmission.Of(FleckDefOf.Smoke, 0f, fx.stackScale);
        puff.forward = forward;
        puff.right = right;
        puff.spread = spread;
        puff.drift = true;
        puff.speed = 0.3f;
        puff.rank = Effects.FxRank.Work;
        if (giving && stackWasGiving == false)
        {
            puff.colour = fx.stackDark;
            Effects.BuildingFx.Burst(parent, puff, fx.coldStartPuffs);
        }
        stackWasGiving = giving;
        if (!giving) return;
        puff.perHour = (float)FxRule.ExhaustRate(netLoad, fx.stackIdleLoad, fx.stackCruisePerHour, fx.stackHardPerHour);
        puff.colour = netLoad >= fx.stackDarkFrom ? fx.stackDark : fx.stackHaze;
        Effects.BuildingFx.Hold(parent, StackKey, puff);
        if (puff.perHour > 0f && Seen.Wants("machines.generator-stack", parent)) Seen.Note("machines.generator-stack", parent, null, netLoad >= fx.stackDarkFrom ? "hard" : "cruising");
    }

    /// <summary>Burns its fuel for the time since the last look, by the share of what it gives that its net uses.</summary>
    void RunGenerator(double hours)
    {
        if (!GivesPower) return;
        bool giving = Generating;
        netLoad = PowerNetLedger.Read(power?.PowerNet) is { } sums ? PowerLedgerRule.LoadShare(sums) : 0;
        // A plant whose own comp sets its output (Framework 0.795.0) burns nothing here: what it gives comes from its comp.
        if (!IsGenerator) return;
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
        if (!GivesPower) return;
        float given = Generating ? power!.PowerOutput : 0f;
        if (!IsGenerator)
        {
            text.Append("PhobosFramework_PowerPlantGives".Translate(
                given.ToString("N0").Named("WATTS"),
                RatedWatts.ToString("N0").Named("RATED"),
                ((float)netLoad).ToStringPercent().Named("USED")).Resolve());
            return;
        }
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

/// <summary>
/// The heat a generating machine gives its room (fault-read 16 Dec 2026, A4): the game's powered heat pusher, which also needs the machine to
/// be giving power, and gives its Def's <c>heatPerSecond</c> by the machine's <see cref="CompPhobosMachine.HeatShare"/>. The game's own asks
/// only that the power comp is on, and a power plant stays "on" while it gives nothing, so a stalled or overheated hall went on heating at
/// full and an overheated hall could never cool.
/// </summary>
public class CompHeatPusherPhobosMachine : CompHeatPusherPowered
{
    /// <summary>The game's rare tick is 250 ticks, against the 60 its heat pushers count a second of heat by (as the game's own comp writes it).</summary>
    const float RareTickSeconds = GenTicks.TickRareInterval / 60f;
    const int PushInterval = 60;

    CompPhobosMachine? machine;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        machine = parent.GetComp<CompPhobosMachine>();
    }

    public override bool ShouldPushHeatNow => base.ShouldPushHeatNow && (machine == null || machine.Generating);

    float Share => machine?.HeatShare ?? 1f;

    // The game's CompHeatPusher pushes its full heat in these two; they are replaced, not extended, so no full push happens besides ours.
    // ThingComp's own CompTick and CompTickRare are empty, so nothing else is skipped.
    public override void CompTick()
    {
        if (parent.IsHashIntervalTick(PushInterval) && ShouldPushHeatNow) Push(Props.heatPerSecond * Share);
    }

    public override void CompTickRare()
    {
        if (ShouldPushHeatNow) Push(Props.heatPerSecond * RareTickSeconds * Share);
    }

    void Push(float heat)
    {
        if (heat > 0f) GenTemperature.PushHeat(parent.PositionHeld, parent.MapHeld, heat);
    }
}

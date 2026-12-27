using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// Heat for any machine as one system of the shared model (Framework 0.631.0; docs/development/computers-kit.md, MH1 to MH6 and MH8;
/// machine-systems.md, MS13, the owner's card of 12 Dec 2026). A heat system's XML says where its machine's watts come from, as three
/// readings it derives from the machine's own system (<see cref="PartsWatts"/>, <see cref="WallWatts"/>, <see cref="Cooler"/>); this worker
/// then settles the rest by <see cref="MachineHeatRule"/> at each look: the parts' temperature, the share of full speed, whether it has
/// stopped for heat, the heat it gives its room, and the warmest room it could run in. The stages in the XML do the rest with the model's own
/// effects: <c>Effect_PushHeat</c> warms the room by the heat it gives (MH1), <c>Effect_StopMachine</c> stops it while too hot (MH4), and the
/// machine's work goes at its speed reading (<c>speedQuantity</c>, MH3).
/// </summary>
/// <remarks>
/// Its parameters are the record's figures (<see cref="MachineHeatFigures"/>): <c>slowsFromC</c>, <c>stopsAtC</c>, <c>slowestShare</c>,
/// <c>restartsBelowC</c> and <c>heatPerWatt</c>; a system leaves any out to take the computers'. With the player's setting "Machines slow
/// and stop when too hot" off (MH8), a machine still warms its room and never slows or stops. Nothing here runs every tick: a look costs a
/// few multiplications, cheaper than asking whether the draw or the room moved by a degree.
/// </remarks>
public class MachineHeatWorker : MachineSystemWorker
{
    /// <summary>What its parts draw now, in watts: derived in the system's XML from the machine's own reading. Nought while it does not run.</summary>
    public const string PartsWatts = "heatPartsWatts";
    /// <summary>What it draws at the wall while it runs, in watts: all of it ends as heat (MH1).</summary>
    public const string WallWatts = "heatWallWatts";
    /// <summary>How many degrees over the room its parts run for each watt they draw (MH2).</summary>
    public const string Cooler = "heatCoolerCPerWatt";
    /// <summary>Its parts' temperature now: the room's while it is stopped or off.</summary>
    public const string PartC = "heatPartC";
    /// <summary>Its share of full speed, 0 to 1 (MH3): the machine's <c>speedQuantity</c>.</summary>
    public const string Speed = "heatSpeed";
    /// <summary>1 while it is stopped for heat (MH4), kept from look to look so it restarts only below the restart point.</summary>
    public const string Stopped = "heatStopped";
    /// <summary>The heat it gives its room, in the game's heat a second (MH1).</summary>
    public const string Given = "heatGiven";
    /// <summary>The warmest room it could run in at its draw, for "what would fix it" (MH6); its stopping point with no draw.</summary>
    public const string WarmestRoom = "heatWarmestRoomC";

    static readonly string[] Needed = { PartsWatts, WallWatts, Cooler, PartC, Speed, Stopped, Given, WarmestRoom };

    /// <summary>The figures this system runs by: its parameters, the computers' figures for any it leaves out.</summary>
    public static MachineHeatFigures FiguresOf(MachineContext context)
    {
        MachineHeatFigures computers = MachineHeatFigures.Computers;
        return new MachineHeatFigures(
            Figure(context, "slowsFromC", computers.SlowsFromC),
            Figure(context, "stopsAtC", computers.StopsAtC),
            Figure(context, "slowestShare", computers.SlowestShare),
            Figure(context, "restartsBelowC", computers.RestartsBelowC),
            Figure(context, "heatPerWatt", computers.HeatPerWatt));
    }

    // Through the context (Framework 0.795.0), so a building's upgrades move these as they move any parameter; one the system leaves out is the computers'.
    static double Figure(MachineContext context, string name, double fallback) =>
        context.Machine.Parameters.ContainsKey(name) ? context.Parameter(name) : fallback;

    /// <summary>The temperature the parts of the machine's heat system run at, and its slowing point; null where it has none.</summary>
    public static (double partC, double slowsFromC)? Of(MachineContext context)
    {
        if (context is not BuildingContext building) return null;
        IReadOnlyList<MachineSystemState> states = building.Comp.States;
        for (int s = 0; s < states.Count; s++)
        {
            if (states[s].Spec.Worker is not MachineHeatWorker) continue;
            int partC = states[s].Spec.QuantityIndex(PartC);
            if (partC < 0) return null;
            MachineContext heat = building.Comp.ContextOf(s);
            return (states[s].values[partC], FiguresOf(heat).SlowsFromC);
        }
        return null;
    }

    /// <summary>Whether machines slow and stop when too hot (MH8), for a kit that works out what its parts would do.</summary>
    public static bool Slows => FrameworkMod.Settings.machinesSlowWhenHot;

    /// <summary>A machine's heat system, or null where it has none.</summary>
    public static MachineContext? In(CompPhobosMachine machine)
    {
        for (int s = 0; s < machine.States.Count; s++)
        {
            if (machine.States[s].Spec.Worker is MachineHeatWorker) return machine.ContextOf(s);
        }
        return null;
    }

    /// <summary>Its parts' temperature, against where it slows and stops, and its speed: the two figures heat comes down to.</summary>
    public override void Dials(MachineContext context, List<KitDial> into)
    {
        MachineSystemState state = context.Machine;
        int partC = state.Spec.QuantityIndex(PartC), speed = state.Spec.QuantityIndex(Speed), watts = state.Spec.QuantityIndex(PartsWatts);
        if (partC < 0 || speed < 0 || watts < 0) return;
        // A machine that draws nothing goes at no speed at all, though heat takes nothing from it: its reading stands at full, ready for when it runs.
        Dials(context, state.values[partC], state.values[watts] > 0 ? state.values[speed] : null, into);
    }

    /// <summary>The same two dials for figures that are not the machine's now: what its parts window works out for other parts. None: dark dials.</summary>
    public static void Dials(MachineContext context, double? partC, double? speed, List<KitDial> into)
    {
        PhobosMachineSystemDef spec = context.Machine.Spec;
        int heat = spec.QuantityIndex(PartC), share = spec.QuantityIndex(Speed);
        if (heat < 0 || share < 0) return;
        QuantitySpec heatSpec = spec.quantities[heat], shareSpec = spec.quantities[share];
        into.Add(MachineDials.Heat(heatSpec.label.CapitalizeFirst(), heatSpec.description, partC, FiguresOf(context), Slows));
        into.Add(MachineDials.Speed(shareSpec.label.CapitalizeFirst(), shareSpec.description, speed));
    }

    public override void UpdateDerived(MachineContext context)
    {
        base.UpdateDerived(context);
        MachineSystemState state = context.Machine;
        PhobosMachineSystemDef spec = state.Spec;
        int parts = spec.QuantityIndex(PartsWatts), wall = spec.QuantityIndex(WallWatts), cooler = spec.QuantityIndex(Cooler);
        int partC = spec.QuantityIndex(PartC), speed = spec.QuantityIndex(Speed), stopped = spec.QuantityIndex(Stopped);
        int given = spec.QuantityIndex(Given), warmest = spec.QuantityIndex(WarmestRoom);
        if (parts < 0 || wall < 0 || cooler < 0 || partC < 0 || speed < 0 || stopped < 0 || given < 0 || warmest < 0) return;
        MachineHeatFigures figures = FiguresOf(context);
        bool slows = Slows;
        double room = context.Host.Ambient;
        double watts = state.values[parts];
        double wouldRun = MachineHeatRule.PartTemperature(room, watts, state.values[cooler]);
        // A stopped machine starts again only once its parts would run below the restart point at the draw it would have (MH4).
        bool stop = watts > 0 && MachineHeatRule.StoppedForHeat(state.values[stopped] >= 0.5, wouldRun, figures, slows);
        Set(state, stopped, stop ? 1 : 0);
        Set(state, partC, stop || watts <= 0 ? room : wouldRun);
        Set(state, speed, stop ? 0 : MachineHeatRule.SpeedShare(wouldRun, figures, slows));
        Set(state, given, stop ? 0 : MachineHeatRule.HeatPerSecond(state.values[wall], figures.HeatPerWatt));
        double limit = MachineHeatRule.WarmestRoomC(watts, state.values[cooler], figures);
        Set(state, warmest, double.IsInfinity(limit) ? figures.StopsAtC : limit);
    }

    static void Set(MachineSystemState state, int index, double value) => state.values[index] = SystemIntegrator.Clamp(value, state.min[index], state.max[index]);

    public override string? Line(MachineContext context)
    {
        MachineSystemState state = context.Machine;
        int stopped = state.Spec.QuantityIndex(Stopped), parts = state.Spec.QuantityIndex(PartsWatts), cooler = state.Spec.QuantityIndex(Cooler);
        if (stopped < 0 || state.values[stopped] < 0.5 || parts < 0 || cooler < 0) return null;
        MachineHeatFigures figures = FiguresOf(context);
        double wouldRun = MachineHeatRule.PartTemperature(context.Host.Ambient, state.values[parts], state.values[cooler]);
        double limit = MachineHeatRule.WarmestRoomC(state.values[parts], state.values[cooler], figures);
        return "PhobosFramework_MachineHeatStopped".Translate(
            ((float)wouldRun).ToStringTemperature("F0").Named("PARTS"),
            ((float)figures.RestartsBelowC).ToStringTemperature("F0").Named("RESTART"),
            ((float)(limit - (figures.StopsAtC - figures.RestartsBelowC))).ToStringTemperature("F0").Named("ROOM")).Resolve();
    }

    /// <summary>The readings a heat system must declare, for its Def's load check.</summary>
    public static IEnumerable<string> Missing(PhobosMachineSystemDef spec)
    {
        foreach (string name in Needed)
        {
            if (spec.QuantityIndex(name) < 0) yield return "a heat system needs a reading called " + name;
        }
    }
}

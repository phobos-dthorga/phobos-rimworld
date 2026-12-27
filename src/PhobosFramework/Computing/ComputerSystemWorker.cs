using System;
using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;
using Verse;

namespace Phobos.Framework.Computing;

/// <summary>
/// A computer as one system of the shared machine model (Framework 0.631.0; docs/development/computers-kit.md, CK1 to CK9, and its section
/// "On the one systems model", the owner's rule of 12 Dec 2026). Its parts are the building's parts by role (<see cref="MachinePart"/>), fitted
/// from items that carry <see cref="PhobosComputerPartExtension"/> into the slots of the building's <see cref="PhobosComputerChassisExtension"/>.
/// At each look it sums them (<see cref="ComputerPartsRule"/>) into its readings: what the parts draw and the wall gives, the cooler's figure,
/// work an hour, memory and room; it wears each part by the hours it runs (<see cref="ComputerWearRule"/>, under the two wear settings, as the
/// reading <see cref="PartWear"/> marked <c>wears = Rises</c>); and its stages on that reading warn, slow and fail a part, each part by the stage
/// its own wear stands in (<see cref="Effect_PartWorking"/>). The heat it makes is its heat system's (<see cref="MachineHeatWorker"/>).
/// </summary>
/// <remarks>
/// Its readings, by name, each declared in the system's XML: <c>computerPartsWatts</c>, <c>computerWallWatts</c>, <c>computerCooler</c>,
/// <c>computerWork</c>, <c>computerMemory</c>, <c>computerStorage</c> and <c>computerPartWear</c>. A computer that runs draws its parts' idle third
/// (CK9) while it has nothing to do, and their whole draw while a job runs (Framework 0.649.0, slice 7: <see cref="CompPhobosComputerJobs.Busy"/>),
/// so a busy machine warms its room and its heat stages come into play. Until slice 7 it was always idle [O, 12 Dec 2026, "Idle until jobs come"].
/// </remarks>
public class ComputerSystemWorker : MachineSystemWorker, IMachinePartKit
{
    public const string PartsWatts = "computerPartsWatts";
    public const string WallWatts = "computerWallWatts";
    public const string Cooler = "computerCooler";
    public const string Work = "computerWork";
    public const string Memory = "computerMemory";
    public const string Storage = "computerStorage";
    /// <summary>The most worn part's share of its life: the reading the stages stand on.</summary>
    public const string PartWear = "computerPartWear";
    /// <summary>A mind part's restraint (Framework 0.656.0; <see cref="ComputerMinds"/>): optional, whole on a machine with no mind.</summary>
    public const string MindRestraint = "computerMindRestraint";

    static readonly string[] Needed = { PartsWatts, WallWatts, Cooler, Work, Memory, Storage, PartWear };

    /// <summary>The share of the time it works while it runs: all of it while its queue has a job running, none otherwise (slice 7).</summary>
    public static double BusyShare(CompPhobosMachine machine) => ComputerJobRule.BusyShare(machine.parent.GetComp<CompPhobosComputerJobs>() is { Busy: true });

    /// <summary>A machine's parts summed, as its computer system sums them.</summary>
    public static ComputerSums SumsOf(CompPhobosMachine machine)
    {
        var fitted = new List<FittedPart>();
        foreach (MachinePart part in machine.Parts)
        {
            if (part.def?.GetModExtension<PhobosComputerPartExtension>() is { } figures) fitted.Add(new FittedPart(figures.Figures, part.working));
        }
        return ComputerPartsRule.Sum(fitted);
    }

    static readonly IReadOnlyList<string> AllRoles = Array.ConvertAll((PartRole[])Enum.GetValues(typeof(PartRole)), role => role.ToString());

    public override IEnumerable<string> ConfigErrors(PhobosMachineSystemDef spec)
    {
        foreach (string name in Needed)
        {
            if (spec.QuantityIndex(name) < 0) yield return "a computer system needs a reading called " + name;
        }
        int wear = spec.QuantityIndex(PartWear);
        if (wear >= 0 && spec.quantities[wear].wears != QuantityWear.Rises) yield return PartWear + " is wear that rises: give it wears Rises";
    }

    // ---- Its look ----

    public override void Advance(MachineContext context, double hours)
    {
        base.Advance(context, hours);
        if (context is not BuildingContext building || !Runs(building) || hours <= 0) return;
        MachineSystemState state = context.Machine;
        double room = context.Host.Ambient;
        (double partC, double slowsFromC)? heat = MachineHeatWorker.Of(context);
        bool mind = false;
        // Framework 0.688.4 (owner's card bh-heat-wear, "No wear while shut down"): a machine a stage has stopped (too hot, MH4) runs no
        // hours, so its parts do not wear. Only the wear stands still: its draw, and so its restart, are worked out as before.
        bool wears = !building.Comp.Stopped;
        foreach (MachinePart part in building.Comp.Parts)
        {
            if (part.def?.GetModExtension<PhobosComputerPartExtension>() is { role: PartRole.Mind } && part.working > 0f) mind = true;
            if (!wears || part.def?.GetModExtension<PhobosComputerPartExtension>() is not { lifeHours: > 0f } figures) continue;
            bool hot = ComputerWearRule.RunsHot(figures.role, room, heat?.partC ?? room, heat?.slowsFromC ?? double.PositiveInfinity);
            float worn = (float)ComputerWearRule.WornShare(hours, figures.lifeHours, hot);
            part.wear = UnityEngine.Mathf.Clamp01(part.wear + MachineWear.Scale(context, PartWear, worn));
        }
        // Framework 0.656.0: a running mind's restraint falls, where its mod gives minds unrest (MindRule.FallDays).
        int restraint = state.Spec.QuantityIndex(MindRestraint);
        if (mind && restraint >= 0 && ComputerMinds.Unrest()) state.values[restraint] = MindRule.Fall(state.values[restraint], hours);
        UpdateDerived(context);
    }

    public override void UpdateDerived(MachineContext context)
    {
        base.UpdateDerived(context);
        MachineSystemState state = context.Machine;
        PhobosMachineSystemDef spec = state.Spec;
        int wearIndex = spec.QuantityIndex(PartWear);
        if (context is not BuildingContext building || wearIndex < 0) return;
        double worst = 0;
        var fitted = new List<FittedPart>();
        foreach (MachinePart part in building.Comp.Parts)
        {
            if (part.def?.GetModExtension<PhobosComputerPartExtension>() is not { } figures) continue;
            part.working = building.Comp.FiguresOnly ? 1f : MachinePartStages.Working(spec.quantities[wearIndex], part.wear);
            if (figures.lifeHours > 0f) worst = Math.Max(worst, part.wear);
            fitted.Add(new FittedPart(figures.Figures, part.working));
        }
        ComputerSums sums = ComputerPartsRule.Sum(fitted);
        bool runs = Runs(building) && sums.Runs;
        double parts = runs ? ComputerPartsRule.DrawAt(sums, BusyShare(building.Comp)) : 0;
        Set(state, PartWear, worst);
        Set(state, PartsWatts, parts);
        Set(state, WallWatts, MachineHeatRule.WallWatts(parts, sums.SupplyEfficiency));
        Set(state, Cooler, sums.CoolerCPerWatt);
        Set(state, Work, sums.WorkPerHour);
        Set(state, Memory, sums.MemoryGb);
        Set(state, Storage, sums.StorageGb);
    }

    /// <summary>Whether it is meant to run: switched on, with power, not switched off to save its batteries.</summary>
    static bool Runs(BuildingContext building) => building.Comp.Running && !building.Comp.Shed;

    static void Set(MachineSystemState state, string name, double value)
    {
        int index = state.Spec.QuantityIndex(name);
        if (index >= 0) state.values[index] = SystemIntegrator.Clamp(value, state.min[index], state.max[index]);
    }

    public override string? Line(MachineContext context)
    {
        if (context is not BuildingContext building) return null;
        ComputerSums sums = SumsOf(building.Comp);
        string? fault = FaultWords(sums.Fault);
        // Framework 0.656.0: a mind's restraint, where minds have unrest; it wants a keeper below seven tenths.
        if (fault != null || !sums.HasMind || !ComputerMinds.Unrest()) return fault;
        int restraint = context.Machine.Spec.QuantityIndex(MindRestraint);
        if (restraint < 0) return null;
        double held = context.Machine.values[restraint];
        NamedArgument share = ((float)held).ToStringPercent().Named("SHARE");
        return (MindRule.WantsWatch(held) ? "PhobosComputing_MindWantsWatch" : "PhobosComputing_MindHeld").Translate(share).Resolve();
    }

    static string? FaultWords(ComputerFault fault) => fault switch
    {
        ComputerFault.NoSupply => "PhobosComputing_FaultNoSupply".Translate().Resolve(),
        ComputerFault.NoCooler => "PhobosComputing_FaultNoCooler".Translate().Resolve(),
        ComputerFault.NoProcessor => "PhobosComputing_FaultNoProcessor".Translate().Resolve(),
        ComputerFault.SupplyTooSmall => "PhobosComputing_FaultSupplyTooSmall".Translate().Resolve(),
        _ => null,
    };

    /// <summary>What its parts draw now of what its supply gives, then its most worn part (Framework 0.910.0).</summary>
    public override void Dials(MachineContext context, List<KitDial> into)
    {
        int watts = context.Machine.Spec.QuantityIndex(PartsWatts);
        if (context is BuildingContext building && watts >= 0) into.Add(SupplyDial(context.Machine.values[watts], SumsOf(building.Comp).SupplyWatts));
        base.Dials(context, into);
    }

    /// <summary>How near to its whole a supply is worked before its dial says so [A: a fifth to spare].</summary>
    const double SupplyNearlyFull = 0.8;

    static KitDial SupplyDial(double watts, double supply)
    {
        string label = "PhobosComputing_DialSupply".Translate().Resolve(), tip = "PhobosComputing_DialSupplyDesc".Translate().Resolve();
        if (supply <= 0) return new KitDial(label, "PhobosFramework_DialNoFigure".Translate().Resolve(), float.NaN) { Tip = tip };
        double share = watts / supply;
        return new KitDial(label, "PhobosFramework_MachineWatts".Translate(watts.ToString("0").Named("WATTS")).Resolve(), (float)share)
        {
            Note = "PhobosComputing_DialSupplyOf".Translate(supply.ToString("0").Named("WATTS")).Resolve(),
            Colour = share > 1 ? KitColours.Bad : share > SupplyNearlyFull ? KitColours.Caution : KitColours.Good,
            Tip = tip,
        };
    }

    // ---- The kit's answers (IMachinePartKit) ----

    static PhobosComputerChassisExtension? Chassis(ThingDef building) => building.GetModExtension<PhobosComputerChassisExtension>();

    public IReadOnlyList<string> Roles(ThingDef building) => AllRoles;

    public int SlotsFor(ThingDef building, string role) =>
        Chassis(building) is { } chassis && Enum.TryParse(role, out PartRole parsed) ? chassis.Slots.For(parsed) : 0;

    public string? RoleOf(ThingDef item) => item.GetModExtension<PhobosComputerPartExtension>()?.role.ToString();

    public string? Refusal(CompPhobosMachine machine, ThingDef item, IReadOnlyList<ThingDef> after)
    {
        if (Chassis(machine.parent.def) is not { } chassis || item.GetModExtension<PhobosComputerPartExtension>() is not { } part) return null;
        if (part.fitResearch is { IsFinished: false } research)
            return "PhobosComputing_RefuseResearch".Translate(item.label.Named("PART"), research.label.Named("RESEARCH")).Resolve();
        var figures = new List<PartFigures>();
        foreach (ThingDef def in after)
        {
            if (def.GetModExtension<PhobosComputerPartExtension>() is { } other) figures.Add(other.Figures);
        }
        return ComputerPartsRule.Fit(chassis.Slots, figures, part.Figures) switch
        {
            FitAnswer.NoFreeSlot => "PhobosComputing_RefuseNoSlot".Translate(RoleLabel(part.role.ToString()).Named("ROLE")).Resolve(),
            FitAnswer.SupplyTooSmall => "PhobosComputing_RefuseSupplyTooSmall".Translate(item.label.Named("PART")).Resolve(),
            FitAnswer.SupplyTooSmallForParts => "PhobosComputing_RefuseSupplyTooSmallForParts".Translate(item.label.Named("PART")).Resolve(),
            _ => null,
        };
    }

    public string Adds(ThingDef item)
    {
        if (item.GetModExtension<PhobosComputerPartExtension>() is not { } f) return "";
        string watts = ((double)f.watts).ToString("0");
        return f.role switch
        {
            PartRole.Processor => "PhobosComputing_AddsProcessor".Translate(f.workPerHour.ToString("0").Named("WORK"), watts.Named("WATTS")).Resolve(),
            PartRole.Graphics => "PhobosComputing_AddsGraphics".Translate(f.wideMultiplier.ToString("0.#").Named("TIMES"), watts.Named("WATTS")).Resolve(),
            PartRole.Memory => "PhobosComputing_AddsMemory".Translate(f.memoryGb.ToString("0").Named("GB"), watts.Named("WATTS")).Resolve(),
            PartRole.Storage => "PhobosComputing_AddsStorage".Translate(StorageSize(f.storageGb).Named("ROOM"), f.storageMbPerSecond.ToString("0").Named("SPEED"), watts.Named("WATTS")).Resolve(),
            PartRole.Network => "PhobosComputing_AddsNetwork".Translate(watts.Named("WATTS")).Resolve(),
            PartRole.Supply => "PhobosComputing_AddsSupply".Translate(f.supplyWatts.ToString("0").Named("MOST"), f.supplyEfficiency.ToStringPercent().Named("EFFICIENCY")).Resolve(),
            PartRole.Cooler => "PhobosComputing_AddsCooler".Translate(f.coolerCPerWatt.ToString("0.00").Named("FIGURE")).Resolve(),
            PartRole.Mind => "PhobosComputing_AddsMind".Translate(f.mindMultiplier.ToString("0.#").Named("TIMES"), watts.Named("WATTS")).Resolve(),
            _ => "",
        };
    }

    /// <summary>Gigabytes as a player reads them: terabytes from a thousand.</summary>
    public static string StorageSize(double gb) =>
        gb >= 1000 ? "PhobosComputing_Terabytes".Translate((gb / 1000).ToString("0.#").Named("TB")).Resolve() : "PhobosComputing_Gigabytes".Translate(gb.ToString("0").Named("GB")).Resolve();

    public string RoleLabel(string role) => ("PhobosComputing_Role" + role).Translate().Resolve();

    /// <summary>The sums of these parts, new.</summary>
    static ComputerSums SumsOf(IReadOnlyList<ThingDef> parts)
    {
        var fitted = new List<FittedPart>();
        foreach (ThingDef def in parts)
        {
            if (def.GetModExtension<PhobosComputerPartExtension>() is { } figures) fitted.Add(new FittedPart(figures.Figures));
        }
        return ComputerPartsRule.Sum(fitted);
    }

    /// <summary>
    /// How these parts would fare for heat at work, in the room as it is now: their temperature, their share of full speed, and the warmest room
    /// they would keep full speed in. Null where they have no cooler or draw nothing, and for a machine with no heat system.
    /// </summary>
    static (double PartC, double Speed, double FullSpeedToC, MachineHeatFigures Figures)? HeatAtWork(CompPhobosMachine machine, ComputerSums sums)
    {
        if (sums.CoolerCPerWatt <= 0 || sums.BusyWatts <= 0 || MachineHeatWorker.In(machine) is not { } heat) return null;
        MachineHeatFigures figures = MachineHeatWorker.FiguresOf(heat);
        double watts = ComputerPartsRule.DrawAt(sums, 1);
        double partC = MachineHeatRule.PartTemperature(machine.Ambient, watts, sums.CoolerCPerWatt);
        double speed = MachineHeatRule.SpeedShare(partC, figures, MachineHeatWorker.Slows);
        return (partC, speed, figures.SlowsFromC - watts * sums.CoolerCPerWatt, figures);
    }

    public (KitLampState State, string Words)? Verdict(CompPhobosMachine machine, IReadOnlyList<ThingDef> after)
    {
        ComputerSums sums = SumsOf(after);
        if (FaultWords(sums.Fault) is { } fault) return (KitLampState.Bad, fault);
        if (HeatAtWork(machine, sums) is not { } heat) return (KitLampState.Good, "PhobosComputing_VerdictRuns".Translate().Resolve());
        NamedArgument room = machine.Ambient.ToStringTemperature("F0").Named("ROOM"), parts = ((float)heat.PartC).ToStringTemperature("F0").Named("PARTS");
        if (heat.Speed <= 0) return (KitLampState.Bad, "PhobosComputing_VerdictTooHot".Translate(room, parts).Resolve());
        if (heat.Speed < 0.9999) return (KitLampState.Waiting, "PhobosComputing_VerdictSlowed".Translate(((float)heat.Speed).ToStringPercent().Named("SPEED"), room, parts).Resolve());
        // With machines that never slow for heat, there is no warmest room to name.
        return (KitLampState.Good, MachineHeatWorker.Slows
            ? "PhobosComputing_VerdictFullSpeed".Translate(((float)heat.FullSpeedToC).ToStringTemperature("F0").Named("ROOM")).Resolve()
            : "PhobosComputing_VerdictRuns".Translate().Resolve());
    }

    public void Checks(CompPhobosMachine machine, IReadOnlyList<ThingDef> after, List<KitLamp> into)
    {
        ComputerSums sums = SumsOf(after);
        bool processor = false, supply = sums.SupplyWatts > 0, cooler = sums.CoolerCPerWatt > 0;
        foreach (ThingDef def in after) processor |= RoleOf(def) == nameof(PartRole.Processor);
        // The three it cannot start without, by their roles' own names, then whether they suit the rest.
        into.Add(Has(PartRole.Supply, supply, ComputerFault.NoSupply));
        into.Add(Has(PartRole.Cooler, cooler, ComputerFault.NoCooler));
        into.Add(Has(PartRole.Processor, processor, ComputerFault.NoProcessor));
        into.Add(new KitLamp("PhobosComputing_CheckPower".Translate(),
            !supply ? KitLampState.NotModelled : sums.BusyWatts > sums.SupplyWatts ? KitLampState.Bad : KitLampState.Good,
            !supply ? FaultWords(ComputerFault.NoSupply) : sums.BusyWatts > sums.SupplyWatts ? FaultWords(ComputerFault.SupplyTooSmall) : null));
        double? speed = HeatAtWork(machine, sums)?.Speed;
        into.Add(new KitLamp("PhobosComputing_CheckHeat".Translate(),
            speed == null ? KitLampState.NotModelled : speed <= 0 ? KitLampState.Bad : speed < 0.9999 ? KitLampState.Waiting : KitLampState.Good,
            speed is { } share && share < 0.9999 ? "PhobosComputing_CheckHeatWhy".Translate(((float)share).ToStringPercent().Named("SPEED")).Resolve() : null));
    }

    KitLamp Has(PartRole role, bool fitted, ComputerFault without) =>
        new(RoleLabel(role.ToString()), fitted ? KitLampState.Good : KitLampState.Bad, fitted ? null : FaultWords(without));

    public void Dials(CompPhobosMachine machine, IReadOnlyList<ThingDef> after, List<KitDial> into)
    {
        ComputerSums sums = SumsOf(after);
        into.Add(SupplyDial(ComputerPartsRule.DrawAt(sums, 1), sums.SupplyWatts));
        if (MachineHeatWorker.In(machine) is not { } heat) return;
        (double PartC, double Speed, double, MachineHeatFigures)? at = HeatAtWork(machine, sums);
        MachineHeatWorker.Dials(heat, at?.PartC, sums.Runs ? at?.Speed : null, into);
    }

    /// <summary>The rest of its figures: what its supply carries, its chips' heat and its speed are its dials' (Framework 0.910.0).</summary>
    public void Totals(CompPhobosMachine machine, IReadOnlyList<ThingDef> after, List<(string label, string value)> into)
    {
        ComputerSums sums = SumsOf(after);
        double heatPerWatt = (MachineHeatWorker.In(machine) is { } context ? MachineHeatWorker.FiguresOf(context) : MachineHeatFigures.Computers).HeatPerWatt;
        double wall = MachineHeatRule.WallWatts(sums.BusyWatts, sums.SupplyEfficiency);
        double idle = MachineHeatRule.WallWatts(sums.IdleWatts, sums.SupplyEfficiency);
        into.Add(("PhobosComputing_TotalWork".Translate(), sums.WorkPerHour.ToString("0")));
        into.Add(("PhobosComputing_TotalWide".Translate(), "x" + sums.WideMultiplier.ToString("0.#")));
        if (Chassis(machine.parent.def) is { minds: > 0 }) into.Add(("PhobosComputing_TotalMind".Translate(), sums.HasMind ? "x" + sums.MindMultiplier.ToString("0.#") : "-"));
        into.Add(("PhobosComputing_TotalMemory".Translate(), "PhobosComputing_Gigabytes".Translate(sums.MemoryGb.ToString("0").Named("GB"))));
        into.Add(("PhobosComputing_TotalStorage".Translate(), StorageSize(sums.StorageGb)));
        into.Add(("PhobosComputing_TotalDraw".Translate(), "PhobosComputing_DrawBusyIdle".Translate(wall.ToString("0").Named("BUSY"), idle.ToString("0").Named("IDLE"))));
        into.Add(("PhobosComputing_TotalHeat".Translate(), MachineHeatRule.HeatPerSecond(MachineHeatRule.WallWatts(ComputerPartsRule.DrawAt(sums, 1), sums.SupplyEfficiency), heatPerWatt).ToString("0.0")));
    }
}

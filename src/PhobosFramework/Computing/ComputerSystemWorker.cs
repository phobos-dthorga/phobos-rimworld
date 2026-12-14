using System;
using System.Collections.Generic;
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
        string? fault = sums.Fault switch
        {
            ComputerFault.NoSupply => "PhobosComputing_FaultNoSupply".Translate().Resolve(),
            ComputerFault.NoCooler => "PhobosComputing_FaultNoCooler".Translate().Resolve(),
            ComputerFault.NoProcessor => "PhobosComputing_FaultNoProcessor".Translate().Resolve(),
            ComputerFault.SupplyTooSmall => "PhobosComputing_FaultSupplyTooSmall".Translate().Resolve(),
            _ => null,
        };
        // Framework 0.656.0: a mind's restraint, where minds have unrest; it wants a keeper below seven tenths.
        if (fault != null || !sums.HasMind || !ComputerMinds.Unrest()) return fault;
        int restraint = context.Machine.Spec.QuantityIndex(MindRestraint);
        if (restraint < 0) return null;
        double held = context.Machine.values[restraint];
        NamedArgument share = ((float)held).ToStringPercent().Named("SHARE");
        return (MindRule.WantsWatch(held) ? "PhobosComputing_MindWantsWatch" : "PhobosComputing_MindHeld").Translate(share).Resolve();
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

    public void Totals(CompPhobosMachine machine, IReadOnlyList<ThingDef> after, List<(string label, string value)> into)
    {
        var fitted = new List<FittedPart>();
        foreach (ThingDef def in after)
        {
            if (def.GetModExtension<PhobosComputerPartExtension>() is { } figures) fitted.Add(new FittedPart(figures.Figures));
        }
        ComputerSums sums = ComputerPartsRule.Sum(fitted);
        MachineHeatFigures heat = MachineHeatFigures.Computers;
        double wall = MachineHeatRule.WallWatts(sums.BusyWatts, sums.SupplyEfficiency);
        double idle = MachineHeatRule.WallWatts(sums.IdleWatts, sums.SupplyEfficiency);
        // Framework 0.649.0: at work, the most it reaches, now that jobs make computers busy.
        double partC = MachineHeatRule.PartTemperature(machine.Ambient, ComputerPartsRule.DrawAt(sums, 1), sums.CoolerCPerWatt);
        into.Add(("PhobosComputing_TotalWork".Translate(), sums.WorkPerHour.ToString("0")));
        into.Add(("PhobosComputing_TotalWide".Translate(), "x" + sums.WideMultiplier.ToString("0.#")));
        if (Chassis(machine.parent.def) is { minds: > 0 }) into.Add(("PhobosComputing_TotalMind".Translate(), sums.HasMind ? "x" + sums.MindMultiplier.ToString("0.#") : "-"));
        into.Add(("PhobosComputing_TotalMemory".Translate(), "PhobosComputing_Gigabytes".Translate(sums.MemoryGb.ToString("0").Named("GB"))));
        into.Add(("PhobosComputing_TotalStorage".Translate(), StorageSize(sums.StorageGb)));
        into.Add(("PhobosComputing_TotalDraw".Translate(), "PhobosComputing_DrawBusyIdle".Translate(wall.ToString("0").Named("BUSY"), idle.ToString("0").Named("IDLE"))));
        into.Add(("PhobosComputing_TotalSupply".Translate(), sums.SupplyWatts > 0 ? "PhobosFramework_MachineWatts".Translate(sums.SupplyWatts.ToString("0").Named("WATTS")).Resolve() : "-"));
        into.Add(("PhobosComputing_TotalHeat".Translate(), MachineHeatRule.HeatPerSecond(MachineHeatRule.WallWatts(ComputerPartsRule.DrawAt(sums, 1), sums.SupplyEfficiency), heat.HeatPerWatt).ToString("0.0")));
        into.Add(("PhobosComputing_TotalPartC".Translate(), sums.CoolerCPerWatt > 0 ? ((float)partC).ToStringTemperature("F0") : "-"));
        if (sums.Fault != ComputerFault.None)
        {
            into.Add(("PhobosComputing_TotalFault".Translate(), sums.Fault switch
            {
                ComputerFault.NoSupply => "PhobosComputing_FaultNoSupply".Translate().Resolve(),
                ComputerFault.NoCooler => "PhobosComputing_FaultNoCooler".Translate().Resolve(),
                ComputerFault.NoProcessor => "PhobosComputing_FaultNoProcessor".Translate().Resolve(),
                _ => "PhobosComputing_FaultSupplyTooSmall".Translate().Resolve(),
            }));
        }
    }
}

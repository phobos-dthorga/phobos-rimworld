using System;
using System.Collections.Generic;

namespace Phobos.Framework.Computing;

/// <summary>What a computer part does in its machine (CK2 to CK7 in docs/development/computers-kit.md). A chassis has slots by role.</summary>
public enum PartRole
{
    /// <summary>Work an hour (CK2).</summary>
    Processor,
    /// <summary>Multiplies work marked "wide": pictures, forecasts, models (CK3).</summary>
    Graphics,
    /// <summary>Memory a job needs free to run at speed (CK4).</summary>
    Memory,
    /// <summary>Room for files, and how fast they are read (CK5).</summary>
    Storage,
    /// <summary>Joins the machine to a network: cable, wireless or power line (CK6).</summary>
    Network,
    /// <summary>The most it can give, and its efficiency: the wall draws the parts ÷ its efficiency (CK7).</summary>
    Supply,
    /// <summary>How much hotter than the room the parts run, a degree for each watt (CK7, MH2).</summary>
    Cooler,
    /// <summary>A machine mind fitted as a part (Framework 0.653.0; docs/development/computers-kit.md, the persona core analyst): runs the jobs a mind helps
    /// <see cref="PartFigures.MindMultiplier"/> times as fast. A chassis takes none unless it says so.</summary>
    Mind,
}

/// <summary>
/// One part's figures (CK2 to CK7; every one [authored] in the record). Only the figures of its role count: a processor's
/// <see cref="WorkPerHour"/>, a graphics part's <see cref="WideMultiplier"/>, a supply's <see cref="SupplyWatts"/> and
/// <see cref="SupplyEfficiency"/>, a cooler's <see cref="CoolerCPerWatt"/>. <see cref="Watts"/> is its draw at full work; idle, it draws
/// <see cref="IdleShare"/> of that (CK9: a third).
/// </summary>
public readonly record struct PartFigures(
    PartRole Role,
    double Watts,
    double WorkPerHour = 0,
    double WideMultiplier = 0,
    double MemoryGb = 0,
    double StorageGb = 0,
    double StorageMbPerSecond = 0,
    double SupplyWatts = 0,
    double SupplyEfficiency = 0,
    double CoolerCPerWatt = 0,
    double IdleShare = ComputerPartsRule.DefaultIdleShare,
    double MindMultiplier = 0);

/// <summary>A part fitted in a machine, and how much of it still works (by its wear's stage, <see cref="Machines.MachinePartStages"/>): whole when sound, nought when failed.</summary>
public readonly record struct FittedPart(PartFigures Figures, double Working = 1);

/// <summary>
/// A chassis's slots by role (CK1). <see cref="Desktop"/> and <see cref="ServerRack"/> hold the record's [authored] counts; every chassis has
/// one supply and one cooler unless it says otherwise.
/// </summary>
public readonly record struct ChassisSlots(int Processors, int Graphics, int Memory, int Storage, int Network, int Supplies = 1, int Coolers = 1, int Minds = 0)
{
    /// <summary>A desktop: 1 processor, 1 graphics, 2 memory, 2 storage, 1 network (CK1).</summary>
    public static ChassisSlots Desktop => new(1, 1, 2, 2, 1);

    /// <summary>A server rack: 2 processors, 2 graphics, 8 memory, 8 storage, 2 network (CK1).</summary>
    public static ChassisSlots ServerRack => new(2, 2, 8, 8, 2);

    /// <summary>How many parts of a role this chassis takes.</summary>
    public int For(PartRole role) => role switch
    {
        PartRole.Processor => Processors,
        PartRole.Graphics => Graphics,
        PartRole.Memory => Memory,
        PartRole.Storage => Storage,
        PartRole.Network => Network,
        PartRole.Supply => Supplies,
        PartRole.Cooler => Coolers,
        PartRole.Mind => Minds,
        _ => 0,
    };
}

/// <summary>Whether a part may be fitted, and if not, the reason shown beside its button (CK7, CK9).</summary>
public enum FitAnswer
{
    /// <summary>It fits.</summary>
    Fits,
    /// <summary>Every slot of its role is taken (or the chassis has none).</summary>
    NoFreeSlot,
    /// <summary>The fitted supply cannot carry the parts with this one added.</summary>
    SupplyTooSmall,
    /// <summary>This supply cannot carry the parts already fitted.</summary>
    SupplyTooSmallForParts,
}

/// <summary>Why a fitted machine cannot run, in the order its pane names them; <see cref="None"/> when it can (heat aside: <see cref="Phobos.Framework.Rules.MachineHeatRule"/>).</summary>
public enum ComputerFault
{
    /// <summary>It can run.</summary>
    None,
    /// <summary>No working supply.</summary>
    NoSupply,
    /// <summary>No working cooler.</summary>
    NoCooler,
    /// <summary>No working processor.</summary>
    NoProcessor,
    /// <summary>The parts draw more than the supply gives.</summary>
    SupplyTooSmall,
}

/// <summary>A machine's figures, the sum of its working parts (CK1 to CK9).</summary>
/// <param name="WorkPerHour">Work units an hour from its processors (CK2).</param>
/// <param name="WideMultiplier">What "wide" work is multiplied by: its graphics parts' multipliers added, or whole with none (CK3).</param>
/// <param name="BusyWatts">What its parts draw at full work.</param>
/// <param name="IdleWatts">What its parts draw idle (CK9).</param>
/// <param name="MindMultiplier">What work a mind helps is multiplied by: its mind parts' multipliers added, or whole with none (the persona core analyst).</param>
/// <param name="MindWorking">How much mind it has working: the working shares of its mind parts added, nought with none.</param>
public readonly record struct ComputerSums(
    double WorkPerHour,
    double WideMultiplier,
    double MemoryGb,
    double StorageGb,
    double BusyWatts,
    double IdleWatts,
    double SupplyWatts,
    double SupplyEfficiency,
    double CoolerCPerWatt,
    ComputerFault Fault,
    double MindMultiplier = 1,
    double MindWorking = 0)
{
    /// <summary>Whether a mind part works in it.</summary>
    public bool HasMind => MindWorking > 0;

    /// <summary>Whether the machine can run (heat aside).</summary>
    public bool Runs => Fault == ComputerFault.None;

    /// <summary>Work an hour on a job marked "wide" (CK3).</summary>
    public double WideWorkPerHour => WorkPerHour * WideMultiplier;
}

/// <summary>
/// The computers kit's sums, game-free (Framework 0.624.0; docs/development/computers-kit.md, CK1 to CK9). A machine's figures are the sum
/// of its parts, worked out when a part is fitted, removed, wears or fails, never every tick. A part that wears gives its share of what it
/// gives; a failed one gives and draws nothing. A supply and a cooler have no work of their own: the supply's loss is counted through its
/// efficiency at the wall (<see cref="Phobos.Framework.Rules.MachineHeatRule.WallWatts"/>).
/// </summary>
/// <remarks>For the next game: nothing here knows of a game; a caller brings the slots and the parts.</remarks>
public static class ComputerPartsRule
{
    /// <summary>The share of its draw a part takes idle (CK9: a third) [authored].</summary>
    public const double DefaultIdleShare = 1.0 / 3.0;

    /// <summary>The machine's figures from its fitted parts.</summary>
    public static ComputerSums Sum(IReadOnlyList<FittedPart> parts)
    {
        double work = 0, wide = 0, memory = 0, storage = 0, busy = 0, idle = 0, supplyWatts = 0, efficiency = 0, cooler = 0, mind = 0, minds = 0;
        bool supply = false, cooled = false, processor = false;
        foreach (var part in parts)
        {
            var working = Math.Max(0, Math.Min(1, part.Working));
            if (working <= 0) continue;
            var f = part.Figures;
            busy += f.Watts;
            idle += f.Watts * Math.Max(0, Math.Min(1, f.IdleShare));
            switch (f.Role)
            {
                case PartRole.Processor:
                    work += f.WorkPerHour * working;
                    processor |= f.WorkPerHour > 0;
                    break;
                case PartRole.Graphics:
                    wide += f.WideMultiplier * working;
                    break;
                case PartRole.Memory:
                    memory += f.MemoryGb;
                    break;
                case PartRole.Storage:
                    storage += f.StorageGb;
                    break;
                case PartRole.Supply:
                    // One supply slot in every chassis the record names; were there two, the larger carries the machine.
                    if (f.SupplyWatts > supplyWatts) { supplyWatts = f.SupplyWatts; efficiency = f.SupplyEfficiency; }
                    supply = true;
                    break;
                case PartRole.Mind:
                    mind += f.MindMultiplier * working;
                    minds += working;
                    break;
                case PartRole.Cooler:
                    // The best cooler fitted sets how hot the parts run.
                    cooler = cooled ? Math.Min(cooler, f.CoolerCPerWatt) : f.CoolerCPerWatt;
                    cooled = true;
                    break;
            }
        }
        var fault = !supply ? ComputerFault.NoSupply
            : !cooled ? ComputerFault.NoCooler
            : !processor ? ComputerFault.NoProcessor
            : busy > supplyWatts + 1e-9 ? ComputerFault.SupplyTooSmall
            : ComputerFault.None;
        return new ComputerSums(work, wide > 0 ? wide : 1, memory, storage, busy, idle, supplyWatts, efficiency, cooler, fault, mind > 1 ? mind : 1, minds);
    }

    /// <summary>
    /// Whether <paramref name="part"/> may be fitted beside <paramref name="fitted"/> in a chassis of <paramref name="slots"/> (CK7: a supply too
    /// small refuses the last part fitted, with its reason, before it is fitted). With no supply fitted yet any part fits; the supply that comes
    /// last is refused if it cannot carry them.
    /// </summary>
    public static FitAnswer Fit(ChassisSlots slots, IReadOnlyList<PartFigures> fitted, PartFigures part)
    {
        var taken = 0;
        double draw = 0, supplyWatts = 0;
        var supply = false;
        foreach (var f in fitted)
        {
            if (f.Role == part.Role) taken++;
            if (f.Role == PartRole.Supply) { supply = true; supplyWatts = Math.Max(supplyWatts, f.SupplyWatts); }
            draw += f.Watts;
        }
        if (taken >= slots.For(part.Role)) return FitAnswer.NoFreeSlot;
        if (part.Role == PartRole.Supply)
            return draw + part.Watts > part.SupplyWatts + 1e-9 ? FitAnswer.SupplyTooSmallForParts : FitAnswer.Fits;
        return supply && draw + part.Watts > supplyWatts + 1e-9 ? FitAnswer.SupplyTooSmall : FitAnswer.Fits;
    }

    /// <summary>The draw of a machine that is working a share of the time (nought idle, whole busy), between its idle and busy draw.</summary>
    public static double DrawAt(ComputerSums sums, double busyShare)
    {
        var share = Math.Max(0, Math.Min(1, busyShare));
        return sums.IdleWatts + (sums.BusyWatts - sums.IdleWatts) * share;
    }
}

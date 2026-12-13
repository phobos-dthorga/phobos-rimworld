using System.Collections.Generic;

using RimWorld;
using Verse;

namespace Phobos.Framework.Computing;

/// <summary>
/// For modders (Framework 0.624.0; docs/development/computers-kit.md, CK2 to CK8): a computer part, on the item's <c>ThingDef</c>. Give its
/// <c>role</c> and the figures of that role; the rest are ignored. Watts are its draw at full work; idle it draws <c>idleShare</c> of them.
/// <c>lifeHours</c> is how long it runs before it fails (nought: it never wears out). The machine that carries parts comes with the next
/// slice of the kit: the computer system on the shared machine model (<see cref="ComputerSystemWorker"/>) reads them, through the kit's rules
/// (<see cref="ComputerPartsRule"/>, <see cref="ComputerWearRule"/>).
/// </summary>
public class PhobosComputerPartExtension : DefModExtension
{
    public PartRole role;
    public float watts;
    public float workPerHour;
    public float wideMultiplier;
    public float memoryGb;
    public float storageGb;
    public float storageMbPerSecond;
    public float supplyWatts;
    public float supplyEfficiency;
    public float coolerCPerWatt;
    public float idleShare = (float)ComputerPartsRule.DefaultIdleShare;
    public float lifeHours;
    /// <summary>A network card's way of joining (Framework 0.637.0, CK6): by data cable, the only one so far.</summary>
    public DataLinkKind networkKind = DataLinkKind.Cable;
    /// <summary>The fastest a network card runs, in megabits a second.</summary>
    public float networkMbitPerSecond = (float)DataNetFigures.Cable.CableMbitPerSecond;
    /// <summary>A mind's multiplier on the jobs a mind helps (Framework 0.653.0; <see cref="PhobosComputerJobDef.mind"/>).</summary>
    public float mindMultiplier;
    /// <summary>Research it waits for before it may be fitted (Framework 0.653.0): for a part that is not made at a bench, such as a mind found in the world.
    /// Until then the fitting window shows it greyed, with its reason.</summary>
    public ResearchProjectDef? fitResearch;

    /// <summary>The figures the kit's rules read.</summary>
    public PartFigures Figures => new(role, watts, workPerHour, wideMultiplier, memoryGb, storageGb, storageMbPerSecond, supplyWatts,
        supplyEfficiency, coolerCPerWatt, idleShare, mindMultiplier);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors()) yield return error;
        if (watts < 0) yield return "a computer part's watts cannot be below nought";
        if (idleShare < 0 || idleShare > 1) yield return "a computer part's idleShare is a share, from nought to one";
        if (lifeHours < 0) yield return "a computer part's lifeHours cannot be below nought";
        switch (role)
        {
            case PartRole.Processor when workPerHour <= 0:
                yield return "a processor needs workPerHour above nought";
                break;
            case PartRole.Graphics when wideMultiplier <= 0:
                yield return "a graphics part needs wideMultiplier above nought";
                break;
            case PartRole.Supply when supplyWatts <= 0 || supplyEfficiency <= 0 || supplyEfficiency > 1:
                yield return "a supply needs supplyWatts above nought and supplyEfficiency above nought and at most one";
                break;
            case PartRole.Network when networkMbitPerSecond <= 0:
                yield return "a network card needs networkMbitPerSecond above nought";
                break;
            case PartRole.Cooler when coolerCPerWatt < 0:
                yield return "a cooler's coolerCPerWatt cannot be below nought";
                break;
            case PartRole.Mind when mindMultiplier <= 1:
                yield return "a mind needs mindMultiplier above one";
                break;
        }
    }
}

/// <summary>
/// For modders (Framework 0.624.0; docs/development/computers-kit.md, CK1): a computer's chassis, on the building's (or carried thing's)
/// <c>ThingDef</c>: how many parts of each role it takes. Every chassis takes one supply and one cooler unless it says otherwise.
/// </summary>
public class PhobosComputerChassisExtension : DefModExtension
{
    public int processors;
    public int graphics;
    public int memory;
    public int storage;
    public int network;
    public int supplies = 1;
    public int coolers = 1;
    /// <summary>Mind parts it takes (Framework 0.653.0): none unless it says so.</summary>
    public int minds;
    /// <summary>It can be marked as its home's store (Framework 0.640.0; docs/development/computers-kit.md, CK15, the owner's card of 13 Dec 2026: "A mark on
    /// any rack"). Its room is its working disks'.</summary>
    public bool holdsStore;
    /// <summary>The research that lets its store's disks be joined into arrays (Framework 0.661.0; CK37, the owner's card of 13 Dec 2026, "One project,
    /// all three"); with none named, they may be joined from the start.</summary>
    public ResearchProjectDef? arraysResearch;

    /// <summary>The slots the kit's rules read.</summary>
    public ChassisSlots Slots => new(processors, graphics, memory, storage, network, supplies, coolers, minds);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors()) yield return error;
        if (processors < 1) yield return "a computer's chassis needs at least one processor slot";
        if (supplies < 1 || coolers < 1) yield return "a computer's chassis needs at least one supply slot and one cooler slot";
        if (graphics < 0 || memory < 0 || storage < 0 || network < 0 || minds < 0) yield return "a computer's chassis cannot have fewer than no slots of a role";
    }
}

/// <summary>The kit's kinds of notice (Framework 0.646.0; docs/development/notices.md): how loud each is, the player sets on the mailbox's Senders page.</summary>
[DefOf]
public static class ComputingNotices
{
    public static Notices.PhobosNoticeKindDef PhobosComputing_StoreFull = null!;
    public static Notices.PhobosNoticeKindDef PhobosComputing_PartWear = null!;
    public static Notices.PhobosNoticeKindDef PhobosComputing_Heat = null!;
    public static Notices.PhobosNoticeKindDef PhobosComputing_JobShort = null!;
    public static Notices.PhobosNoticeKindDef PhobosComputing_StoreDisk = null!;

    static ComputingNotices() => DefOfHelper.EnsureInitializedInCtor(typeof(ComputingNotices));
}

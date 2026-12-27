using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;

// Framework 0.631.0 (docs/development/machine-systems.md, slice 2b: building parts by role). A building's machine may carry parts that are
// items: each fills a role, keeps its own wear, and gives a share of its whole. The host's part questions (a role's health, its work, wear
// to a role) read them, as a vehicle's read Vehicle Framework's components. Which items fit, how many of a role and why one is refused is
// the kit's own (IMachinePartKit, a system worker's answer); the comp keeps the parts and the orders to change them.
namespace Phobos.Framework.Machines;

/// <summary>
/// A part fitted in a building's machine (Framework 0.631.0): the item it came from, the role it fills, and how much of its life is worn.
/// Saved with the machine under <c>PhobosMachine_Parts</c>.
/// </summary>
public sealed class MachinePart : IExposable
{
    public ThingDef? def;
    public string role = "";
    /// <summary>How much of its life is worn, 0 new to 1 spent: wear from use, which rises under "Parts of working machines wear".</summary>
    public float wear;
    /// <summary>What it still gives of its whole, 0 to 1, as its system last worked it out from the stages its wear is in. Not saved: the
    /// next look works it out again.</summary>
    public float working = 1f;

    public MachinePart() { }

    public MachinePart(ThingDef def, string role, float wear)
    {
        this.def = def;
        this.role = role;
        this.wear = Mathf.Clamp01(wear);
    }

    /// <summary>How sound it is: whole when new, nought when worn through.</summary>
    public float Health => 1f - Mathf.Clamp01(wear);

    public string Label => def?.label ?? role;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref def, "def");
        Scribe_Values.Look(ref role, "role", "");
        Scribe_Values.Look(ref wear, "wear");
    }
}

/// <summary>
/// A comp on a machine's building that wants to know when a part is fitted or taken out (Framework 0.637.0): the data network's port is the first,
/// since a network card joins or leaves with it. Told after the machine has caught up.
/// </summary>
public interface IMachinePartsWatcher
{
    void PartsChanged();
}

/// <summary>
/// What a kind of machine says about the parts it takes (Framework 0.631.0): a system's worker answers for its machine. The computers kit's
/// is the first; a kit of another mod's writes its own. Every answer is read, never stored: the Defs say it.
/// </summary>
public interface IMachinePartKit
{
    /// <summary>The roles this building takes parts for, in the order its window shows them.</summary>
    IReadOnlyList<string> Roles(ThingDef building);

    /// <summary>How many parts of the role this building takes.</summary>
    int SlotsFor(ThingDef building, string role);

    /// <summary>The role an item fills in this kind of machine, or null: it is not a part of it.</summary>
    string? RoleOf(ThingDef item);

    /// <summary>Why this item may not be fitted now, beside the parts fitted and those ordered in (with the orders to take parts out
    /// counted as done), or null when it may.</summary>
    string? Refusal(CompPhobosMachine machine, ThingDef item, IReadOnlyList<ThingDef> after);

    /// <summary>What a part adds to its machine, in a few words, for its tile and the window's list ("125 W, 250 work an hour").</summary>
    string Adds(ThingDef item);

    /// <summary>What a role is called, for its section ("processors").</summary>
    string RoleLabel(string role);

    /// <summary>The machine's totals with these parts (the parts after every order), a label and a figure each, for the fitting window.</summary>
    void Totals(CompPhobosMachine machine, IReadOnlyList<ThingDef> after, List<(string label, string value)> into);

    // Framework 0.910.0: what its parts window shows besides figures. Each default shows nothing, so a kit written before them still builds and
    // its window simply leaves the place out.

    /// <summary>How the machine would stand with these parts, in one sentence, or null to say nothing: what stops it, else what holds it back, else
    /// that it is ready.</summary>
    (KitLampState State, string Words)? Verdict(CompPhobosMachine machine, IReadOnlyList<ThingDef> after) => null;

    /// <summary>What it needs to run with these parts, a lamp each, in the order it asks them.</summary>
    void Checks(CompPhobosMachine machine, IReadOnlyList<ThingDef> after, List<KitLamp> into) { }

    /// <summary>Its few most telling figures with these parts, as dials: three at most. Always the same ones in the same order, unlit where there is
    /// no figure, so the window can show what a part would change.</summary>
    void Dials(CompPhobosMachine machine, IReadOnlyList<ThingDef> after, List<KitDial> into) { }
}

/// <summary>An order to change a machine's parts: an item to fit, or a fitted part to take out.</summary>
public sealed class MachinePartOrder : IExposable
{
    /// <summary>The item to fit; null for a part to take out.</summary>
    public ThingDef? fit;
    /// <summary>The part to take out, by what it is and its role (its place in the list moves as others come out).</summary>
    public ThingDef? takeOut;
    public string role = "";
    /// <summary>How worn the item brought for a fit was, 0 new: read from its hit points as it was brought.</summary>
    public float broughtWear;
    public bool brought;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref fit, "fit");
        Scribe_Defs.Look(ref takeOut, "takeOut");
        Scribe_Values.Look(ref role, "role", "");
        Scribe_Values.Look(ref broughtWear, "broughtWear");
        Scribe_Values.Look(ref brought, "brought");
    }
}

/// <summary>
/// A machine's part orders as the builders' jobs see them (Framework 0.631.0): the first order in the list is at work. A builder brings the
/// item to fit (any of that kind; its wear comes with it, from its hit points), then fits it; a part taken out is put down beside the
/// machine, its wear carried in its hit points, or thrown away once worn through. How many hands at once is the builders' jobs' rule, by
/// the building's size (<see cref="JobDriver_PhobosFitBuildingUpgrade.Workers"/>): a one-cell desktop is one pair of hands, as the
/// many-hands rule allows where only one person fits at the case.
/// </summary>
public sealed class MachinePartWork : IBuildingWork, IBuildingWorkReadsItem, IExposable
{
    /// <summary>The work of fitting or taking out one part [A: about as long as a small upgrade's fitting].</summary>
    public const float WorkPerPart = 400f;

    readonly CompPhobosMachine comp;
    public List<MachinePartOrder> orders = new();
    float workDone;

    public MachinePartWork(CompPhobosMachine comp) => this.comp = comp;

    MachinePartOrder? Current => orders.Count > 0 ? orders[0] : null;

    ThingWithComps IBuildingWork.Building => comp.parent;

    public int SkillNeeded => 0;

    public float Progress => Current == null ? 0f : Mathf.Clamp01(workDone / WorkPerPart);

    public bool ReadyForWork => Current is { } order && (order.fit == null || order.brought);

    public List<(ThingDef what, int count)> Missing()
    {
        var missing = new List<(ThingDef, int)>();
        if (Current is { fit: { } fit, brought: false }) missing.Add((fit, 1));
        return missing;
    }

    void IBuildingWorkReadsItem.Reading(Thing item)
    {
        if (Current is not { fit: { } fit, brought: false } order || item.def != fit) return;
        order.broughtWear = item.def.useHitPoints && item.MaxHitPoints > 0 ? 1f - (float)item.HitPoints / item.MaxHitPoints : 0f;
    }

    void IBuildingWork.Brought(ThingDef what, int count)
    {
        if (Current is { fit: { } fit, brought: false } order && what == fit && count > 0) order.brought = true;
    }

    bool IBuildingWork.Work(Pawn pawn, float amount)
    {
        if (!ReadyForWork || Current is not { } order) return false;
        workDone += amount;
        if (workDone < WorkPerPart) return false;
        workDone = 0f;
        orders.RemoveAt(0);
        if (order.fit != null) comp.FitPart(order.fit, order.role, order.broughtWear);
        else if (order.takeOut != null) comp.TakeOutPart(order.takeOut, order.role);
        return true;
    }

    /// <summary>Drops every order, putting down an item already brought.</summary>
    public void Cancel(int index, Map? map)
    {
        if (index < 0 || index >= orders.Count) return;
        MachinePartOrder order = orders[index];
        orders.RemoveAt(index);
        if (index == 0) workDone = 0f;
        if (order is { fit: { } fit, brought: true } && map != null) comp.PutDownItem(fit, order.broughtWear);
    }

    public void ExposeData()
    {
        Scribe_Collections.Look(ref orders, "orders", LookMode.Deep);
        Scribe_Values.Look(ref workDone, "workDone");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            orders ??= new List<MachinePartOrder>();
            orders.RemoveAll(order => order == null || (order.fit == null && order.takeOut == null));
        }
    }
}

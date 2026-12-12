using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.Framework.Buildings;

/// <summary>A comp that can hold a work table's bills back (Framework 0.619.0): water from the plumbing for the pulp vat.</summary>
public interface IPhobosBillGate
{
    /// <summary>Whether bills may be worked now; read often, so a kept answer.</summary>
    bool AllowsBills { get; }

    /// <summary>Whether this one bill may be worked now, where a table's bills differ (Framework 0.621.0: the typewriter desk types a stencil when no
    /// issue is due, GZ19); every bill the table allows, unless a gate says otherwise.</summary>
    bool AllowsBill(Bill bill) => true;
}

/// <summary>A comp told each tick a colonist works at its table (Framework 0.619.0): water drawn as it is used, a motor noted as it drives.</summary>
public interface IPhobosWorkUse
{
    void WorkUsed();
}

/// <summary>
/// The game's work table, with comps that may hold its bills back (<see cref="IPhobosBillGate"/>) and comps told as it is worked (<see cref="IPhobosWorkUse"/>)
/// (Framework 0.619.0; the pulp vat, docs/development/colony-gazette.md, GZ23). The game asks a table through <see cref="IBillGiver"/> whether its bills may run,
/// and those two members are not virtual, so the interface is implemented again here, as the wood chipper does, with no Harmony.
/// </summary>
public class Building_PhobosWorkTable : Building_WorkTable, IBillGiver
{
    List<IPhobosBillGate>? gates;
    List<IPhobosWorkUse>? users;

    List<IPhobosBillGate> Gates => gates ??= Of<IPhobosBillGate>();
    List<IPhobosWorkUse> Users => users ??= Of<IPhobosWorkUse>();

    List<T> Of<T>() where T : class
    {
        var found = new List<T>();
        foreach (ThingComp comp in AllComps)
        {
            if (comp is T wanted) found.Add(wanted);
        }
        return found;
    }

    bool Allowed()
    {
        foreach (IPhobosBillGate gate in Gates)
        {
            if (!gate.AllowsBills) return false;
        }
        return true;
    }

    /// <summary>Whether its gates let this bill be worked now (<see cref="BillGatePatch"/>).</summary>
    public bool AllowsBill(Bill bill)
    {
        foreach (IPhobosBillGate gate in Gates)
        {
            if (!gate.AllowsBill(bill)) return false;
        }
        return true;
    }

    bool IBillGiver.CurrentlyUsableForBills() => CurrentlyUsableForBills() && Allowed();

    bool IBillGiver.UsableForBillsAfterFueling() => UsableForBillsAfterFueling() && Allowed();

    public override void UsedThisTick()
    {
        base.UsedThisTick();
        foreach (IPhobosWorkUse user in Users) user.WorkUsed();
    }
}

/// <summary>
/// A bill at one of our tables waits while a gate holds that bill back (Framework 0.621.0; the typewriter desk, whose issue bills wait for an issue to be due
/// while its stencil bill does not). The game asks a bill whether to do it now before it looks for a colonist and ingredients, and has no part of its own
/// that a table answers per bill, so a postfix asks the table's gates. Cost: a type check a bill asked about; the gates' own answers are kept.
/// </summary>
[HarmonyPatch(typeof(Bill_Production), nameof(Bill_Production.ShouldDoNow))]
public static class BillGatePatch
{
    public static void Postfix(Bill_Production __instance, ref bool __result)
    {
        if (__result && __instance.billStack?.billGiver is Building_PhobosWorkTable table && !table.AllowsBill(__instance)) __result = false;
    }
}

using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Framework.Buildings;

/// <summary>A comp that can hold a work table's bills back (Framework 0.619.0): water from the plumbing for the pulp vat.</summary>
public interface IPhobosBillGate
{
    /// <summary>Whether bills may be worked now; read often, so a kept answer.</summary>
    bool AllowsBills { get; }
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

    bool IBillGiver.CurrentlyUsableForBills() => CurrentlyUsableForBills() && Allowed();

    bool IBillGiver.UsableForBillsAfterFueling() => UsableForBillsAfterFueling() && Allowed();

    public override void UsedThisTick()
    {
        base.UsedThisTick();
        foreach (IPhobosWorkUse user in Users) user.WorkUsed();
    }
}

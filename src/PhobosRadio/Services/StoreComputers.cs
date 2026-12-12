using System.Collections.Generic;
using Phobos.Framework.Computing;
using Phobos.Framework.Machines;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The computers where a home's files are used (Radio 0.427.0 for recon pictures, 0.429.0 for prints; the computers kit's CK15, the owner's card of
/// 13 Dec 2026: "Read anywhere"): one with a seat, on the network of its home's store. One place for the reading and the printing alike.
/// <para>Cost: a walk of the map's data ports, only when a researcher or a printer looks for work and something on the store waits.</para>
/// </summary>
public static class StoreComputers
{
    /// <summary>Whether a thing is a computer on the data network (not a station or a switch).</summary>
    public static bool Is(Thing thing) => thing.TryGetComp<CompPhobosDataPort>() is { Props.kind: DataDeviceKind.Machine };

    /// <summary>A computer that runs, and reaches its home's store.</summary>
    public static bool Works(Thing computer) =>
        computer.TryGetComp<CompPhobosMachine>() is { Running: true, Shed: false } && computer.Map?.GetComponent<MapComponent_PhobosDataStore>() is { } store && store.Reaches(computer);

    /// <summary>Every computer with a seat that reaches its home's store.</summary>
    public static IEnumerable<Thing> Reaching(Map map)
    {
        if (map.GetComponent<MapComponent_PhobosDataStore>() is not { Works: true } store) yield break;
        foreach (CompPhobosDataPort port in map.GetComponent<MapComponent_PhobosDataNet>().Ports)
            if (port.Props.kind == DataDeviceKind.Machine && port.parent.def.hasInteractionCell && store.Reaches(port.parent)) yield return port.parent;
    }
}

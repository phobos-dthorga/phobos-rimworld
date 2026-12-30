using System.Collections.Generic;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>The stores' buttons on an aircraft's bar: her load screen on the ground, and dropping what hangs outside in the air. Nothing on an
/// aircraft with no station. Presentation only.</summary>
public static class StoreGizmos
{
    static Texture2D Icon(string name) => SystemIcons.For("Phobos/VehicleSystems/Flight/" + name);

    public static IEnumerable<Gizmo> OnGround(CompPhobosFlight flight)
    {
        if (flight.Stores is not { HasStations: true } stores) yield break;
        var load = new Command_Action
        {
            defaultLabel = "PhobosStores_Button".Translate(),
            defaultDesc = "PhobosStores_ButtonDesc".Translate(flight.Vehicle.LabelShort.Named("VEHICLE")),
            icon = Icon("Stores"),
            action = () => StoresDesk.Toggle(flight, stores),
        };
        if (stores.PlanRefusal() is { } refused) load.Disable(refused);
        yield return load.In(BarFamilyDefOf.PhobosBar_AttackRuns, "stores.load");
    }

    public static IEnumerable<Gizmo> InAir(CompPhobosFlight flight)
    {
        if (flight.Stores is not { HasStations: true } stores) yield break;
        var drop = new Command_Action
        {
            defaultLabel = "PhobosStores_Drop".Translate(),
            defaultDesc = "PhobosStores_DropDesc".Translate(flight.Vehicle.LabelShort.Named("VEHICLE")),
            icon = Icon("DropStores"),
            action = () => Find.WindowStack.Add(new FloatMenu(Options(flight, stores))),
        };
        if (flight.DropStoresRefusal(carriersToo: true) is { } refused) drop.Disable(refused);
        yield return drop.In(BarFamilyDefOf.PhobosBar_AttackRuns, "stores.drop");
    }

    static List<FloatMenuOption> Options(CompPhobosFlight flight, CompPhobosStores stores)
    {
        FloatMenuOption Option(string key, bool carriersToo)
        {
            string label = key.Translate(Mathf.RoundToInt((float)stores.DropKilograms(carriersToo)).ToString("N0").Named("KILOGRAMS")).Resolve();
            return flight.DropStoresRefusal(carriersToo) is { } why
                ? new FloatMenuOption("PhobosFlight_OptionRefused".Translate(label.Named("OPTION"), why.Named("WHY")).Resolve(), null)
                : new FloatMenuOption(label, () => flight.DropStores(carriersToo));
        }
        return new List<FloatMenuOption> { Option("PhobosStores_DropStores", false), Option("PhobosStores_DropAll", true) };
    }
}

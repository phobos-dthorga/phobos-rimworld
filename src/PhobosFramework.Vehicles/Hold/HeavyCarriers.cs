using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Heavy parts on vehicles (docs/development/machines-and-chemistry/heavy-lifts.md, HM242): any vehicle of the player's with the weight to spare takes one in its
/// cargo, rolled up to it by a gang. The core names no vehicle, so this tie-in answers for them. A deck made for such loads is the low loader's.
/// </summary>
[StaticConstructorOnStartup]
public sealed class HeavyCarriers : IPhobosHeavyCarriers
{
    static HeavyCarriers() => HeavyLifters.Carriers = new HeavyCarriers();

    static float Room(VehiclePawn vehicle) => vehicle.GetStatValue(VehicleStatDefOf.CargoCapacity) - MassUtility.InventoryMass(vehicle);

    public bool IsCarrier(Thing thing) => thing is VehiclePawn { Spawned: true } vehicle && vehicle.Faction == Faction.OfPlayer;

    public AcceptanceReport Takes(Thing carrier, Thing part)
    {
        if (carrier is not VehiclePawn vehicle || !IsCarrier(carrier)) return false;
        NamedArgument name = vehicle.LabelShort.Named("CARRIER");
        if (!VehicleMotion.AtRest(vehicle)) return "PhobosHeavy_CarrierMoving".Translate(name).Resolve();
        float weighs = part.GetStatValue(StatDefOf.Mass), room = Room(vehicle);
        if (weighs <= room) return true;
        return "PhobosHeavy_CarrierFull".Translate(name, (room > 0f ? room : 0f).ToString("N0").Named("ROOM"), part.LabelShort.Named("PART"), weighs.ToString("N0").Named("KILOGRAMS")).Resolve();
    }

    public bool Load(Thing carrier, Thing part) => carrier is VehiclePawn vehicle && vehicle.AddOrTransfer(part, 1) > 0;

    public void Unloaded(Thing carrier)
    {
        if (carrier is VehiclePawn vehicle) vehicle.EventRegistry[VehicleEventDefOf.CargoRemoved].ExecuteEvents();
    }

    public IEnumerable<PhobosHeavyPart> Aboard(Thing carrier) =>
        carrier is VehiclePawn vehicle && IsCarrier(carrier) && VehicleMotion.AtRest(vehicle) ? vehicle.inventory.innerContainer.OfType<PhobosHeavyPart>() : Enumerable.Empty<PhobosHeavyPart>();
}

using Phobos.Framework.Interface;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The broken-glass alert (Framework 0.238.0; docs/development/vehicle-glass.md, VG11): names the player's vehicles on a map whose glass is
/// gone, so their cabs are open to the weather, before anyone drives them through cold or bad air. Presentation only: the glass's state is
/// the glass service's answer.
/// </summary>
public class Alert_PhobosGlassGone : Alert_PhobosNamed
{
    public Alert_PhobosGlassGone() : base("PhobosVehicleSystems_GlassGoneAlert".Translate()) { }

    protected override TaggedString Intro => "PhobosVehicleSystems_GlassGoneIntro".Translate();

    protected override void Collect()
    {
        if (!VehicleSystemsMod.Settings.vehicleGlass) return;
        foreach (Map map in Find.Maps)
        {
            foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
            {
                if (pawn is not VehiclePawn vehicle || !Glass.Gone(vehicle)) continue;
                Seen.Note("vehicles.glass-alert", vehicle);
                Name(vehicle, "PhobosVehicleSystems_GlassGoneLine".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve());
            }
        }
    }
}

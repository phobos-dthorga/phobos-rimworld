using Phobos.Framework.Interface;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The cold-start alert (Framework 0.187.0; docs/development/vehicle-emergent-play.md, EM27: the game's cold snap meets the vehicles). While
/// a cold snap holds a map, or it is bitterly cold there, it names the player's parked vehicles that would not start now and why, before
/// anyone needs one. Presentation only: whether a vehicle starts is its systems' own answer (CanDraft), asked only of vehicles not
/// already running, and only on a cold map.
/// </summary>
public class Alert_PhobosColdStart : Alert_PhobosNamed
{
    /// <summary>Outdoors this cold, the alert looks even without a cold snap (authored: where diesel gels and batteries sag).</summary>
    public const float BitterCelsius = -15f;

    public Alert_PhobosColdStart() : base("PhobosVehicleSystems_ColdStartAlert".Translate()) { }

    protected override TaggedString Intro => "PhobosVehicleSystems_ColdStartIntro".Translate();

    /// <summary>
    /// Rechecked once a rare tick, as the other vehicle alerts are (Framework 0.804.6): asking a vehicle whether it starts brings its systems
    /// up to date, which on a cold map, every report, cost about 190 ms a minute in the owner's recording of 20 Dec 2026. A vehicle's own
    /// readings move only at its rare tick anyway, so nothing is seen later than it was.
    /// </summary>
    protected override int RecheckTicks => GenTicks.TickRareInterval;

    protected override void Collect()
    {
        foreach (Map map in Find.Maps)
        {
            if (!Cold(map)) continue;
            foreach (VehiclePawn vehicle in MapVehicles.Players(map))
            {
                if (vehicle.Drafted) continue;
                if (vehicle.GetComp<CompPhobosVehicleSystems>() is not { Usable: true } comp) continue;
                AcceptanceReport starts = comp.CanDraft();
                if (starts.Accepted || starts.Reason.NullOrEmpty()) continue;
                Seen.Note("vehicles.cold-start-alert", vehicle);
                Name(vehicle, "PhobosVehicleSystems_ColdStartLine".Translate(vehicle.LabelShort.Named("VEHICLE"), starts.Reason.Named("REASON")).Resolve());
            }
        }
    }

    static bool Cold(Map map) =>
        map.gameConditionManager.ConditionIsActive(GameConditionDefOf.ColdSnap) || map.mapTemperature.OutdoorTemp <= BitterCelsius;
}

using System.Collections.Generic;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// The slow-scan console (Radio 0.149.0; docs/development/autonomous-vehicles.md, step 13; the owner's word of 3 Dec 2026): the slow-scan camera
/// kit fitted beside a passenger's seat. With it, a passenger drives a vehicle with nobody aboard from a convoy, and its camera counts as the kit
/// does for advice by radio and for pictures sent on a hand-held.
/// <para>Cost: a few fitting lookups, when the duty list or a call asks.</para>
/// </summary>
public static class SlowScan
{
    /// <summary>What the fitting grants (SlowScanConsole.xml).</summary>
    public const string Grant = "RadioSlowScan";

    /// <summary>How near a parked vehicle's camera is at hand, in cells: as a kit lying by.</summary>
    const float AtHandCells = 8f;

    /// <summary>Whether this vehicle's console can work another vehicle: fitted, with power, and a voice radio to bring the pictures in.</summary>
    public static bool Works(VehiclePawn vehicle) => Feeds.Works(vehicle, Grant) && VehicleVoice.Any(vehicle);

    /// <summary>The people riding in it, never whoever drives it or works a gun (the owner: "useable by a passenger, not the driver").</summary>
    public static IEnumerable<Pawn> Passengers(VehiclePawn vehicle)
    {
        foreach (VehicleRoleHandler handler in vehicle.handlers)
        {
            if (handler.role == null || handler.role.HandlingTypes != HandlingType.None) continue;
            foreach (Pawn pawn in handler.thingOwner) yield return pawn;
        }
    }

    /// <summary>The vehicle of this convoy whose working console this person rides beside, or null.</summary>
    public static VehiclePawn? ConsoleOf(Caravan caravan, Pawn pawn)
    {
        if (caravan is not VehicleCaravan convoy) return null;
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading)
        {
            if (!Works(vehicle)) continue;
            foreach (Pawn rider in Passengers(vehicle)) if (rider == pawn) return vehicle;
        }
        return null;
    }

    /// <summary>Whether a console's camera is at hand for someone, as the kit carried would be: in their convoy, in their vehicle, or parked close by. Since
    /// Radio 0.180.0 any camera in a convoy that has stopped serves too, while its moving picture comes home (<see cref="RoadCameras"/>).</summary>
    public static bool AtHand(Pawn pawn, ThingDef aid)
    {
        if (aid.defName != "PhobosRadio_SSTVKit") return false;
        if (pawn.GetCaravan() is { } caravan)
        {
            if (caravan is not VehicleCaravan convoy) return false;
            if (convoy.VehiclesListForReading.Exists(v => Feeds.Works(v, Grant))) return true;
            if (VehicleMotion.Moving(convoy) || !RoadCameras.SeenFromHome(convoy)) return false;
            if (Seen.Wants("radio.road-camera-aid", pawn)) Seen.Note("radio.road-camera-aid", pawn, convoy.LabelCap);
            return true;
        }
        if (!pawn.Spawned) return pawn.ParentHolder is VehicleRoleHandler { vehicle: { } aboard } && Feeds.Works(aboard, Grant);
        foreach (Pawn other in pawn.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
            if (other is VehiclePawn vehicle && vehicle.Position.InHorDistOf(pawn.Position, AtHandCells) && Feeds.Works(vehicle, Grant)) return true;
        return false;
    }
}

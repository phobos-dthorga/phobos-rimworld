using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// Other factions' flights as the aircraft there are (Radio 0.213.0; docs/development/living-region.md, LR6): of those a flight names, one the game has and the faction is advanced enough for, called by
/// its own name and seen as high and as large as its loadout says, with nothing hung on it, as no such aircraft is there to ask. None is made: it is a name and two figures. Cost: one pass over a short list as a flight sets out.
/// </summary>
public static class SkyAircraft
{
    public static SkyCraft? For(PhobosSkyTrafficDef flight, Faction faction)
    {
        List<VehicleDef> fit = flight.vehicles.Select(static name => DefDatabase<VehicleDef>.GetNamedSilentFail(name)).Where(def => def != null && def.techLevel <= faction.def.techLevel).ToList();
        if (fit.Count == 0) return null;
        VehicleDef picked = fit.RandomElement();
        AirTrackSpec? track = picked.GetCompProperties<CompProperties_PhobosVehicleSystems>()?.loadout?.avionics?.airTrack;
        return new SkyCraft(picked.label, track?.cruiseMetres ?? flight.metres, track?.RadarSquareMetres ?? flight.squareMetres);
    }
}

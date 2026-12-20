using Phobos.Framework.Mood;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;
using Vehicles;
using Verse;

namespace Phobos.Submarines;

/// <summary>
/// Her riders breathe her deck's air (Submarines 0.14.0; PE18 of docs/development/strategic-submarine-people.md). The game counts anyone who
/// is not on a map as under open sky, its fastest rise for the need for the outdoors (+8 a day [C: Need_Outdoors]), so people seated in her
/// as riders while she is under would come home refreshed from months below. Below the surface they get her deck's rate instead, the game's
/// own indoors under a thin roof (−0.32 a day, a fifth of it in bed, to a floor of 0.2 [C]); surfaced, they are left to the game's open sky,
/// as if her hatch stood open [A]. Only a boat that dives and has rooms counts. Behind the setting "Months below weigh on her crew".
/// </summary>
public static class HerDeck
{
    /// <summary>Hooks her riders' rate into the Framework's outdoors need, once at start-up.</summary>
    public static void Register() => OutdoorsRates.RegisterUnspawned(RiderRate);

    /// <summary>Her deck's rate a day for a rider of a boat of hers below the surface, or null to leave them to the game.</summary>
    static double? RiderRate(Pawn pawn)
    {
        if (!SubmarinesMod.Settings.monthsBelow) return null;
        if (pawn.GetVehicle() is not VehiclePawn vehicle || HullRooms.Of(vehicle) == null) return null;
        if (Submersibles.CompOf(vehicle) is not { } sub || sub.RungNow.DepthMetres <= 0) return null;
        if (Seen.Wants("submarines.deck-air", vehicle)) Seen.Note("submarines.deck-air", vehicle, pawn.LabelShort);
        return SettlingLineRule.OutdoorsUnderRoofPerDay;
    }
}

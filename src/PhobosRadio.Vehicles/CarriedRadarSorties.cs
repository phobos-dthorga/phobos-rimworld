using System.Collections.Generic;
using Phobos.Framework.Persistence;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// The aircraft a faction sends to look where it heard one of the colony's carried radars (Radio 0.259.0; RMV9 in
/// docs/development/radar-on-the-move.md, owed from slice 11): one for each time a site first hears a vehicle, flown by the sky's own flights
/// (<see cref="SkySorties"/>), so the colony's radars see it come. Over the spot, it finds the vehicle if it is still within
/// <see cref="FindTiles"/> of where it was heard, transmitting or not, and the faction's missile sites are ready for it for another
/// <see cref="CarriedRadarHearing.HeardHours"/> hours; one that has moved on is not found. It attacks nothing [A].
/// <para>Which vehicle a flight looks for is kept unsaved: after a load the flight still flies, and finds nobody [A].</para>
/// <para>Cost: one flight a hearing, and one look when it is over its spot.</para>
/// </summary>
public static class CarriedRadarSorties
{
    /// <summary>How near the spot the vehicle must still be to be found, in tiles (authored): what a pilot sees about him.</summary>
    public const float FindTiles = 2f;

    static readonly Dictionary<int, (VehiclePawn Vehicle, PlanetTile Spot)> sent = new();
    static readonly PerGame game = new(() => sent.Clear());

    /// <summary>Sends the site's faction's aircraft out to the vehicle's place now; false where none is sent.</summary>
    public static bool Send(SkySite site, Faction faction, VehiclePawn vehicle, DevicePlace place)
    {
        game.Check();
        if (!place.tile.Valid || SkySorties.Send(faction, site.Tile, site.Place, Find.WorldGrid.GetTileCenter(place.tile)) is not { } flight) return false;
        if (sent.Count > 32) sent.RemoveAll(pair => pair.Value.Vehicle.Destroyed);
        sent[flight.id] = (vehicle, place.tile);
        if (Seen.Wants("radio.carried-radar-sortie", vehicle, "Sent"))
            Seen.Note("radio.carried-radar-sortie", vehicle, flight.Label(places: true) + ", " + WorldPlaces.TilesApart(site.Tile, place.tile).ToString("0") + " tiles out", "Sent");
        return true;
    }

    /// <summary>Hung on <see cref="SkySorties.Looking"/>: the flight is over its spot.</summary>
    public static void Over(SkyFlight flight)
    {
        game.Check();
        if (!sent.TryGetValue(flight.id, out (VehiclePawn Vehicle, PlanetTile Spot) sought)) return;
        sent.Remove(flight.id);
        VehiclePawn vehicle = sought.Vehicle;
        if (vehicle.Destroyed || CarriedRadarFleet.PlaceOf(vehicle) is not { } there || WorldPlaces.TilesApart(there.Tile, sought.Spot) > FindTiles)
        {
            if (Seen.Wants("radio.carried-radar-sortie", vehicle, "Missed")) Seen.Note("radio.carried-radar-sortie", vehicle, flight.Label(places: true), "Missed");
            return;
        }
        if (WorldComponent_PhobosSkies.Current is { } skies) skies.NoteHeard(flight.faction, vehicle, CarriedRadarHearing.HeardHours * GenDate.TicksPerHour);
        Messages.Message("PhobosCarriedRadar_SortieFound".Translate(flight.faction.Name.Named("FACTION"), vehicle.LabelShort.Named("VEHICLE"),
            CarriedRadarHearing.HeardHours.Named("HOURS")).Resolve(), new LookTargets(there), MessageTypeDefOf.ThreatSmall);
        if (Seen.Wants("radio.carried-radar-sortie", vehicle, "Found")) Seen.Note("radio.carried-radar-sortie", vehicle, flight.Label(places: true), "Found");
    }
}

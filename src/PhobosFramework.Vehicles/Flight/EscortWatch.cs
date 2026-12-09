using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// An escort warns of threats near what it guards (UA16, Framework 0.567.0; docs/development/autonomous-aircraft.md): what its own sensors see,
/// read through the sensor seam (<see cref="AircraftSenses"/>, UA1), never what the game knows. A hostile or unidentified aircraft, missile or
/// moving convoy within <see cref="WarnTiles"/> of the charge is told once, in one message a look naming every new one and which way from the
/// charge it is. An escort with no radar, or with it switched off, sees nothing and so warns of nothing; without the Radio, the seam's null form
/// answers and nothing is warned.
/// <para>Cost: once each rare look (250 ticks) an escort: one read of its radar picture, whose own look throttle stands, and a distance for each
/// contact. The warned contacts are derived state, kept per escort while it flies and never saved: after a load, a contact still near is told
/// once more.</para>
/// </summary>
public static class EscortWatch
{
    /// <summary>How near its charge a contact must be to be worth a warning, in world tiles [authored]: a few hours' flight for a raider, a day's
    /// drive for a convoy.</summary>
    const float WarnTiles = 4f;

    static readonly List<SensedContact> seen = new();
    static readonly Dictionary<VehiclePawn, HashSet<object>> told = new();
    static readonly PerGame game = new(() => told.Clear());

    /// <summary>The escort's look: warns of what is new near its charge.</summary>
    public static void Look(AerialVehicleInFlight flight, VehiclePawn vehicle, ArrivalAction_PhobosHoldStation hold)
    {
        game.Check();
        if (!hold.Escorting || hold.Charge is not { Destroyed: false } charge || !AircraftSenses.Current.HasRadar(vehicle)) return;
        PlanetTile at = HoldStation.TileOf(charge);
        if (!at.Valid) return;
        AircraftSenses.Current.Contacts(vehicle, seen);
        if (seen.Count == 0) return;
        if (!told.TryGetValue(vehicle, out HashSet<object>? warned))
        {
            if (told.Count > 32) told.RemoveAll(each => each.Key.Destroyed);
            told[vehicle] = warned = new HashSet<object>();
        }
        var lines = new List<string>();
        foreach (SensedContact contact in seen)
        {
            if (!Threat(contact, charge) || !contact.Tile.Valid || warned.Contains(contact.Key)) continue;
            float tiles = WorldPlaces.TilesApart(at, contact.Tile);
            if (tiles > WarnTiles) continue;
            warned.Add(contact.Key);
            lines.Add(tiles < 0.5f
                ? "PhobosEscort_ThreatOver".Translate(contact.Label.Named("THREAT")).Resolve()
                : "PhobosEscort_ThreatToward".Translate(contact.Label.Named("THREAT"), WorldPlaces.Compass(Find.WorldGrid.GetHeadingFromTo(at, contact.Tile)).Named("DIRECTION"))
                    .Resolve());
            if (Seen.Wants("flight.escort-threat", vehicle, contact.Kind.ToString()))
                Seen.Note("flight.escort-threat", vehicle, contact.Label + ", " + tiles.ToString("0.#") + " tiles from " + charge.LabelCap, contact.Kind.ToString());
        }
        if (lines.Count == 0) return;
        Messages.Message("PhobosEscort_Threats".Translate(vehicle.LabelShort.Named("VEHICLE"), charge.LabelCap.Named("CHARGE"), lines.ToLineList("  - ").Named("LIST"))
            .Resolve(), new LookTargets(flight), MessageTypeDefOf.ThreatSmall, historical: true);
    }

    /// <summary>Forgets what an escort has told, as its escort ends.</summary>
    public static void Forget(VehiclePawn vehicle) => told.Remove(vehicle);

    /// <summary>A contact worth a warning: hostile or not yet identified, and an aircraft, a missile or a moving convoy, never the charge itself.</summary>
    static bool Threat(SensedContact contact, WorldObject charge) =>
        contact.Key != charge && (contact.Side is SensedSide.Hostile or SensedSide.Unknown)
        && contact.Kind is SensedKind.Aircraft or SensedKind.Missile or SensedKind.Ground;
}

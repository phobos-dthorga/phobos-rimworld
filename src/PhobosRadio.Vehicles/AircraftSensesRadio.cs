using System.Collections.Generic;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// The Radio's answer to flight code's sensor questions (UA1, Radio 0.329.0; docs/development/autonomous-aircraft.md): the aircraft's own radar
/// picture (<see cref="CarriedRadarPictures.Look"/>, throttled as it always is) and its direction-finding set. Registered with D'thorga
/// Framework's <see cref="AircraftSenses"/> at start.
/// <para>Cost: nothing until a mission asks; then one radar look at most every <c>radarLookTicks</c>, as the scope's.</para>
/// </summary>
public sealed class AircraftSensesRadio : IAircraftSenses
{
    /// <summary>A radar carried, or since Radio 0.568.0 a heat sensor and since Radio 0.570.0 a data link, and not tripped by a pulse (UA33, Radio 0.366.0).</summary>
    public bool HasRadar(VehiclePawn vehicle) => CarriedRadarPictures.Offered(vehicle) && !RadioPulse.Tripped(vehicle);

    public void Contacts(VehiclePawn vehicle, List<SensedContact> into)
    {
        into.Clear();
        if (CarriedRadarPictures.Look(vehicle) is not { } picture) return;
        foreach (RadarContact contact in picture.Contacts)
            into.Add(new SensedContact(contact.Key, Kind(contact.Kind), Side(contact.Identity), contact.Label, contact.BearingDegrees,
                contact.RangeMetres, contact.HeightMetres, contact.Tile, contact.Found == ContactSense.Link ? contact.By : null));
    }

    public bool FindsDirection(VehiclePawn vehicle) => VehicleDirectionFinding.Works(vehicle);

    /// <summary>Its way home by its voice radios (the aviation radio on military UHF, the dual-band on VHF) or HF, from cruise height and through
    /// relays: the flight's kept answer (UA4, Radio 0.333.0).</summary>
    public ConvoyReach? LinkHome(AerialVehicleInFlight flight) => FlightRadio.Of(flight);

    internal static SensedKind Kind(RadarContactKind kind) => kind switch
    {
        RadarContactKind.Aircraft => SensedKind.Aircraft,
        RadarContactKind.Missile => SensedKind.Missile,
        RadarContactKind.Shell => SensedKind.Shell,
        RadarContactKind.Ground => SensedKind.Ground,
        RadarContactKind.Vessel => SensedKind.Vessel,
        _ => SensedKind.Other,
    };

    internal static SensedSide Side(RadarIdentity identity) => identity switch
    {
        RadarIdentity.Friend => SensedSide.Friend,
        RadarIdentity.Neutral => SensedSide.Neutral,
        RadarIdentity.Hostile => SensedSide.Hostile,
        _ => SensedSide.Unknown,
    };
}

/// <summary>Registers the Radio's sensors with the flight code at start (UA1).</summary>
[StaticConstructorOnStartup]
public static class AircraftSensesStartup
{
    static AircraftSensesStartup() => AircraftSenses.Register(new AircraftSensesRadio());
}

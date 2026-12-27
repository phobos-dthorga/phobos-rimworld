using System.Collections.Generic;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;

namespace Phobos.VehicleSystems;

/// <summary>What kind of thing an aircraft's sensors report (UA1).</summary>
public enum SensedKind
{
    Aircraft,
    Missile,
    Shell,
    Ground,
    Vessel,
    Other,
}

/// <summary>Friend or foe, as the sensors can tell it: unknown until identified (UA1).</summary>
public enum SensedSide
{
    Unknown,
    Friend,
    Neutral,
    Hostile,
}

/// <summary>One contact on an aircraft's own sensors, or since Framework 0.941.0 on those of another it shares a data link with, which <paramref name="By"/> then
/// names (JS14): what, whose, which way from it, how far and how high (UA1).</summary>
public readonly record struct SensedContact(object Key, SensedKind Kind, SensedSide Side, string Label, float BearingDegrees, double RangeMetres,
    double HeightMetres, PlanetTile Tile, string? By = null);

/// <summary>
/// The sensors flight code may ask of an aircraft (UA1, Framework 0.540.0; docs/development/autonomous-aircraft.md). The sensors are D'thorga
/// Radio Framework's, the flight code is ours, so the Radio registers the real form at start (<see cref="AircraftSenses.Register"/>), as it does
/// <c>SkySight</c>'s sums. Without the Radio the null form answers: no radar, no direction finding, and missions fly on fuel, weather and known
/// sites only.
/// <para>Asked only when a mission asks; the radar's own look throttle stands, so asking adds no work each tick.</para>
/// </summary>
public interface IAircraftSenses
{
    /// <summary>Whether it carries a radar that can give a picture.</summary>
    bool HasRadar(VehiclePawn vehicle);

    /// <summary>Its contacts now, added to <paramref name="into"/> (cleared first): its own sensors', and what others tell it by data link, so what one sees
    /// another may act on (JS14); none without a sensor or a link, or with them off.</summary>
    void Contacts(VehiclePawn vehicle, List<SensedContact> into);

    /// <summary>Whether its direction-finding set works now.</summary>
    bool FindsDirection(VehiclePawn vehicle);

    /// <summary>
    /// Its radios' way home from where it flies, as a convoy's is answered (UA4, Framework 0.545.0): <see cref="ConvoyReach.CarriesOrders"/> says
    /// whether orders reach it. Kept by the source for a tenth of a game hour; null with no radio to ask with.
    /// </summary>
    ConvoyReach? LinkHome(AerialVehicleInFlight flight) => null;
}

/// <summary>The registered sensors, and the Framework's own answers that need no Radio (UA1).</summary>
public static class AircraftSenses
{
    sealed class None : IAircraftSenses
    {
        public bool HasRadar(VehiclePawn vehicle) => false;

        public void Contacts(VehiclePawn vehicle, List<SensedContact> into) => into.Clear();

        public bool FindsDirection(VehiclePawn vehicle) => false;
    }

    /// <summary>The form that answers when nothing is registered.</summary>
    public static readonly IAircraftSenses Nothing = new None();

    /// <summary>The sensors flight code asks.</summary>
    public static IAircraftSenses Current { get; private set; } = Nothing;

    /// <summary>Whether a mod has registered real sensors.</summary>
    public static bool Registered => Current != Nothing;

    /// <summary>Called once at start by the mod whose sensors these are.</summary>
    public static void Register(IAircraftSenses senses) => Current = senses ?? Nothing;

    /// <summary>Whether a hostile jamming field covers it now, without telling the player (the jam fields' own letter stays theirs).</summary>
    public static bool Jammed(VehiclePawn vehicle) => JamFields.Covering(vehicle) != null;
}

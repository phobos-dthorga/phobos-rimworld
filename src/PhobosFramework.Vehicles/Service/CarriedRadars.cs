using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>The kinds of radar a vehicle carries (RMV1, RMV2 in docs/development/radar-on-the-move.md).</summary>
public enum CarriedRadarKind
{
    /// <summary>A fighter's nose radar: aircraft in a sector ahead.</summary>
    Nose,
    /// <summary>A transport's or helicopter's weather and navigation radar: rain ahead, and aircraft only close.</summary>
    Weather,
}

/// <summary>
/// What a carried radar is, on the fitting that carries it (slice 11 of the 6 Dec 2026 round; RMV1, RMV2 and RMV6 in
/// docs/development/radar-on-the-move.md). The figures feed the same two-way radar sum as the colony's radars (<c>RadarRule</c>, D'thorga
/// Framework's core); every one of ours is [authored], sized against the colony's three radars, until a source is found.
/// </summary>
public class CarriedRadarExtension : DefModExtension
{
    public CarriedRadarKind kind;
    /// <summary>Where it works, in MHz.</summary>
    public float megahertz = 9400f;
    /// <summary>Its peak power, in watts.</summary>
    public float peakWatts = 5000f;
    /// <summary>Its antenna's gain, in dBi.</summary>
    public float gainDbi = 30f;
    /// <summary>Its receiver's noise figure, in dB, and bandwidth, in Hz: together its noise floor.</summary>
    public float noiseFigureDb = 5f;
    public float bandwidthHz = 1000000f;
    /// <summary>How wide it looks, in degrees, centred ahead of the vehicle; 360 all round.</summary>
    public float sectorDegrees = 120f;
    /// <summary>Its antenna's height above the ground with the vehicle standing, in metres.</summary>
    public float mountMetres = 2f;
    /// <summary>The farthest it shows an aircraft, in metres, whatever the sum allows: a weather radar has no processing to track one far
    /// off. 0: as far as the sum.</summary>
    public float aircraftMetres;
    /// <summary>Whether it shows the rain where it is (a weather radar).</summary>
    public bool showsRain;

    public override System.Collections.Generic.IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (megahertz <= 0f || peakWatts <= 0f || bandwidthHz <= 0f) yield return "a carried radar needs a frequency, a peak power and a bandwidth above 0";
        if (sectorDegrees <= 0f || sectorDegrees > 360f) yield return "a carried radar's sector must be above 0 and at most 360 degrees";
    }
}

/// <summary>
/// A radar carried by a vehicle (slice 11 of the 6 Dec 2026 round; RMV6 to RMV9 in docs/development/radar-on-the-move.md), a device on a
/// vehicle (<see cref="VehicleDevices"/>): its fitting grants <see cref="Grant"/>, carries a <see cref="CarriedRadarExtension"/>, and its
/// load is its on/standby switch. **The player's radars start on standby** [A]: on standby it is silent and sees nothing, so it is neither
/// heard nor worn, and the nose radar's help with aim through weather goes with it. Another faction's radar is always on.
/// <para>Cost: a look through the vehicle's fittings when asked; nothing ticks here.</para>
/// </summary>
public static class CarriedRadars
{
    /// <summary>What a carried radar's fitting grants.</summary>
    public const string Grant = "CarriedRadar";

    /// <summary>The carried radar on this vehicle, or null: the first fitting on a standing part that carries one.</summary>
    public static CarriedRadarExtension? Of(VehiclePawn? vehicle)
    {
        if (AirCombat.Systems(vehicle) is not { Usable: true } comp) return null;
        foreach (PhobosVehicleFittingDef def in comp.Fittings.FittedDefs())
            if (def.GetModExtension<CarriedRadarExtension>() is { } radar) return radar;
        return null;
    }

    /// <summary>Whether it transmits now: the player's switched on with power, another faction's whenever its part stands.</summary>
    public static bool Transmitting(VehiclePawn vehicle) =>
        Of(vehicle) != null && (vehicle.Faction != Faction.OfPlayer || Feeds.Works(vehicle, Grant));

    /// <summary>Whether it carries a radar that does not transmit now: on standby, without power, or its part down.</summary>
    public static bool OnStandby(VehiclePawn vehicle) => Of(vehicle) != null && !Transmitting(vehicle);

    /// <summary>Why it does not transmit, in the player's words, or null when it does.</summary>
    public static string? WhyNot(VehiclePawn vehicle) =>
        Transmitting(vehicle) ? null : VehicleDevices.WhyNot(vehicle, Grant, "PhobosCarriedRadar_What".Translate().Resolve())
            ?? "PhobosCarriedRadar_Standby".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();

    /// <summary>Where its antenna is now.</summary>
    public static DevicePlace Place(VehiclePawn vehicle, CarriedRadarExtension radar) => VehicleDevices.PlaceOf(vehicle, radar.mountMetres);
}

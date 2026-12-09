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
    /// <summary>A big transport's early-warning dome (RMV3, slice 21): aircraft all round and far, looking down past the ground's clutter.</summary>
    EarlyWarning,
    /// <summary>A truck's ground surveillance mast (RMV4, slice 21): raised at a halt, it sees aircraft low over the hills and convoys on the
    /// move.</summary>
    GroundSurveillance,
    /// <summary>A boat's marine radar (RMV5, slice 22): other vessels all round, still or moving, and aircraft low over the sea.</summary>
    Marine,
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
    /// <summary>A mast it raises at a halt, in metres above its mount (slice 21, RMV4). Above 0, it works only with the vehicle at rest, the mast
    /// up; on the move the mast is folded and it neither sees nor is heard. 0: no mast.</summary>
    public float mastMetres;
    /// <summary>Whether it tells a moving echo from the ground's (a pulse-Doppler or moving-target set, slice 21): looking down or at anything
    /// low costs it no clutter, but a target standing still is lost in the ground's echo.</summary>
    public bool tellsMoving;
    /// <summary>Whether it sees convoys and caravans on the move over the world map (slice 21, RMV4: the ground surveillance mast).</summary>
    public bool seesGround;
    /// <summary>Whether it sees other vessels over the world map, still or moving (slice 22, RMV5: the marine radar).</summary>
    public bool seesVessels;

    public override System.Collections.Generic.IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (megahertz <= 0f || peakWatts <= 0f || bandwidthHz <= 0f) yield return "a carried radar needs a frequency, a peak power and a bandwidth above 0";
        if (sectorDegrees <= 0f || sectorDegrees > 360f) yield return "a carried radar's sector must be above 0 and at most 360 degrees";
        if (mastMetres < 0f) yield return "a carried radar's mastMetres cannot be below 0";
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
        return BuiltIn(vehicle);
    }

    /// <summary>The radar built into its avionics, with figures for a picture (UA3, Framework 0.547.0), or null.</summary>
    public static CarriedRadarExtension? BuiltIn(VehiclePawn? vehicle) =>
        AirCombat.Systems(vehicle)?.Props.loadout?.avionics is { radar: true, radarSet: { } set } ? set : null;

    static bool IsBuiltIn(VehiclePawn vehicle, CarriedRadarExtension radar) => radar == BuiltIn(vehicle);

    /// <summary>The look a vehicle shows while its radar's mast is up (slice 21): a fitting picture's state look names it.</summary>
    public const string MastRaisedLook = "PhobosRadarMastRaised";

    /// <summary>Whether it transmits now: the player's switched on with power, another faction's whenever its part stands; one on a mast only
    /// with the vehicle at rest, the mast up.</summary>
    /// <param name="buildSystems">False from an emitter source (Framework 0.552.0): see AirCombat.RadarSetWorks.</param>
    public static bool Transmitting(VehiclePawn vehicle, bool buildSystems = true) =>
        Of(vehicle) is { } radar && !EmissionControl.Quiet(vehicle) && (IsBuiltIn(vehicle, radar) ? AirCombat.RadarSetWorks(vehicle, buildSystems)
            : (vehicle.Faction != Faction.OfPlayer || Feeds.Works(vehicle, Grant)) && (radar.mastMetres <= 0f || VehicleMotion.AtRest(vehicle)));

    /// <summary>Whether its mast is up now (slice 21, RMV4): a radar on a mast, transmitting. Drawn by the mast's raised picture.</summary>
    public static bool Raised(VehiclePawn vehicle) => Of(vehicle) is { mastMetres: > 0f } && Transmitting(vehicle);

    /// <summary>Whether it carries a radar that does not transmit now: on standby, without power, or its part down.</summary>
    public static bool OnStandby(VehiclePawn vehicle) => Of(vehicle) != null && !Transmitting(vehicle);

    /// <summary>Why it does not transmit, in the player's words, or null when it does.</summary>
    public static string? WhyNot(VehiclePawn vehicle) =>
        Transmitting(vehicle) ? null
            : EmissionControl.Quiet(vehicle) ? "PhobosEmissionControl_WhyNot".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve()
            : VehicleDevices.WhyNot(vehicle, Grant, "PhobosCarriedRadar_What".Translate().Resolve())
            ?? (Of(vehicle) is { mastMetres: > 0f } && Feeds.Works(vehicle, Grant)
                ? "PhobosCarriedRadar_MastDown".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve()
                : "PhobosCarriedRadar_Standby".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve());

    /// <summary>Where its antenna is now: on its mount, or at the top of its mast while that is up.</summary>
    public static DevicePlace Place(VehiclePawn vehicle, CarriedRadarExtension radar) =>
        VehicleDevices.PlaceOf(vehicle, radar.mountMetres + (radar.mastMetres > 0f && Raised(vehicle) ? radar.mastMetres : 0f));
}

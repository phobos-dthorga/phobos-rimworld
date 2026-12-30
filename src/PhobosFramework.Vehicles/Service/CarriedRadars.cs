using System.Collections.Generic;
using Phobos.Framework.Rules;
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
    /// <summary>A gunship's or a strike aircraft's radar that maps the ground (Framework 0.1009.0; GS14 in docs/development/aircraft/vehicle-ac130u.md): it sees
    /// a place on the map below through cloud, smoke and darkness, follows her own shells down, and finds convoys on the move over the world map.</summary>
    Strike,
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
    /// <summary>
    /// Its quiet mode (Framework 0.939.0; JS8 in docs/development/vehicle-f35b-signature-sensors.md): the watts it sends then, and how wide it looks. A
    /// hundredth of the power is heard a tenth as far and sees a third as far (<see cref="SensorRule"/>). 0 watts: it has no quiet mode. A quiet sector of 0:
    /// as wide as before.
    /// </summary>
    public float quietWatts;
    public float quietSectorDegrees;
    /// <summary>
    /// The watts it can send to jam one other radar near its own frequency (Framework 0.943.0; JS17, <see cref="AimedJamming"/>), in place of searching. 0: it cannot.
    /// </summary>
    public float jamWatts;

    /// <summary>Whether it can be turned down.</summary>
    public bool HasQuietMode => quietWatts > 0f && quietWatts < peakWatts;

    /// <summary>The watts it sends and how wide it looks, turned down or not.</summary>
    public float Watts(bool quiet) => quiet && HasQuietMode ? quietWatts : peakWatts;
    public float Sector(bool quiet) => quiet && HasQuietMode && quietSectorDegrees > 0f ? quietSectorDegrees : sectorDegrees;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (megahertz <= 0f || peakWatts <= 0f || bandwidthHz <= 0f) yield return "a carried radar needs a frequency, a peak power and a bandwidth above 0";
        if (sectorDegrees <= 0f || sectorDegrees > 360f) yield return "a carried radar's sector must be above 0 and at most 360 degrees";
        if (mastMetres < 0f) yield return "a carried radar's mastMetres cannot be below 0";
        if (quietWatts < 0f || quietWatts >= peakWatts && peakWatts > 0f) yield return "a carried radar's quietWatts must be 0 (no quiet mode) or below its peakWatts";
        if (jamWatts < 0f) yield return "a carried radar's jamWatts cannot be below 0";
        if (quietSectorDegrees < 0f || quietSectorDegrees > sectorDegrees) yield return "a carried radar's quietSectorDegrees must be 0 (as wide as before) or no wider than its sectorDegrees";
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

    static readonly List<AircraftSensorSpec> rows = new();

    /// <summary>
    /// Every radar she carries (Framework 0.939.0; JS7, which lifts the limit of one), added to <paramref name="into"/> (cleared first): each fitted one, or
    /// the one built into her avionics where none is fitted in its place, and those in her list of sensors.
    /// </summary>
    public static void All(VehiclePawn? vehicle, List<CarriedRadarExtension> into)
    {
        into.Clear();
        if (AirCombat.Systems(vehicle) is not { Usable: true } comp) return;
        foreach (PhobosVehicleFittingDef def in comp.Fittings.FittedDefs())
            if (def.GetModExtension<CarriedRadarExtension>() is { } radar) into.Add(radar);
        if (into.Count == 0 && BuiltIn(vehicle) is { } built) into.Add(built);
        AircraftSensors.Carried(vehicle, SensorKind.Radar, rows);
        foreach (AircraftSensorSpec row in rows)
            if (row.radar != null) into.Add(row.radar);
    }

    /// <summary>The row of her sensor list this radar is, or null for one of her avionics or a fitting.</summary>
    static AircraftSensorSpec? RowOf(VehiclePawn vehicle, CarriedRadarExtension radar)
    {
        AircraftSensors.Carried(vehicle, SensorKind.Radar, rows);
        foreach (AircraftSensorSpec row in rows)
            if (row.radar == radar) return row;
        return null;
    }

    /// <summary>The carried radar on this vehicle, or null: the first fitting on a standing part that carries one, else the one her avionics have, else the
    /// first in her list of sensors.</summary>
    public static CarriedRadarExtension? Of(VehiclePawn? vehicle)
    {
        if (AirCombat.Systems(vehicle) is not { Usable: true } comp) return null;
        foreach (PhobosVehicleFittingDef def in comp.Fittings.FittedDefs())
            if (def.GetModExtension<CarriedRadarExtension>() is { } radar) return radar;
        return BuiltIn(vehicle) ?? AircraftSensors.First(vehicle, SensorKind.Radar)?.radar;
    }

    /// <summary>The one of her radars a screen speaks of (Framework 0.1009.0): the first that sends, else <see cref="Of"/>'s.</summary>
    public static CarriedRadarExtension? Shown(VehiclePawn vehicle)
    {
        All(vehicle, asked);
        for (int i = 0; i < asked.Count; i++)
            if (Transmitting(vehicle, asked[i])) return asked[i];
        return Of(vehicle);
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
    public static bool Transmitting(VehiclePawn vehicle, bool buildSystems = true) => Of(vehicle) is { } radar && Transmitting(vehicle, radar, buildSystems);

    /// <summary>The same of one of her radars (Framework 0.939.0). One that jams does not search (<see cref="AimedJamming"/>), so it counts as not transmitting here;
    /// what it sends then is a jammer's.</summary>
    public static bool Transmitting(VehiclePawn vehicle, CarriedRadarExtension radar, bool buildSystems = true) =>
        !EmissionControl.Silent(vehicle) && !AimedJamming.Takes(vehicle, radar) && SetWorks(vehicle, radar, buildSystems);

    /// <summary>Whether one of her radars could send now, whatever she is told and whatever it is used for: its part standing, its power on.</summary>
    internal static bool SetWorks(VehiclePawn vehicle, CarriedRadarExtension radar, bool buildSystems = true)
    {
        if (IsBuiltIn(vehicle, radar)) return AirCombat.RadarSetWorks(vehicle, buildSystems);
        if (RowOf(vehicle, radar) is { } row) return AircraftSensors.Works(vehicle, row);
        return (vehicle.Faction != Faction.OfPlayer || Feeds.Works(vehicle, Grant)) && (radar.mastMetres <= 0f || VehicleMotion.AtRest(vehicle));
    }

    static readonly List<AircraftSensorSpec> mapping = new();

    /// <summary>The row of her sensor list of a radar that maps the ground and sends now (Framework 0.1009.0), or null.</summary>
    public static AircraftSensorSpec? Mapping(VehiclePawn vehicle)
    {
        AircraftSensors.Carried(vehicle, SensorKind.Radar, mapping);
        for (int i = 0; i < mapping.Count; i++)
        {
            AircraftSensorSpec row = mapping[i];
            if (row.radar is { kind: CarriedRadarKind.Strike } radar && Transmitting(vehicle, radar)) return row;
        }
        return null;
    }

    /// <summary>The first of her radars that sees convoys and people on the move over the world map and sends now (Framework 0.1009.0), or null.</summary>
    public static CarriedRadarExtension? SeeingGround(VehiclePawn vehicle)
    {
        All(vehicle, asked);
        for (int i = 0; i < asked.Count; i++)
            if (asked[i].seesGround && Transmitting(vehicle, asked[i])) return asked[i];
        return null;
    }

    static readonly List<CarriedRadarExtension> asked = new();

    /// <summary>Whether any of her radars transmits now (Framework 0.939.0).</summary>
    public static bool AnyTransmits(VehiclePawn vehicle)
    {
        if (Of(vehicle) == null) return false;
        All(vehicle, asked);
        foreach (CarriedRadarExtension radar in asked)
            if (Transmitting(vehicle, radar)) return true;
        return false;
    }

    /// <summary>The share of its full distance her loudest radar is heard at now: 0 with none transmitting, 1 at full power (<see cref="HeardShare"/>).</summary>
    public static double Loudest(VehiclePawn vehicle)
    {
        double loudest = 0.0;
        All(vehicle, asked);
        foreach (CarriedRadarExtension radar in asked)
            if (Transmitting(vehicle, radar)) loudest = System.Math.Max(loudest, HeardShare(vehicle, radar));
        return loudest;
    }

    /// <summary>What it sends and how wide it looks now: turned down while she keeps quiet (<see cref="EmissionControl"/>).</summary>
    public static float Watts(VehiclePawn vehicle, CarriedRadarExtension radar) => radar.Watts(EmissionControl.TurnedDown(vehicle));
    public static float Sector(VehiclePawn vehicle, CarriedRadarExtension radar) => radar.Sector(EmissionControl.TurnedDown(vehicle));

    /// <summary>The height of the fighter a radar's distance is given for, metres.</summary>
    const double FighterMetres = 9000.0;

    /// <summary>
    /// How far off it sees a fighter, and how far off a fighter's warning receiver hears it, both in kilometres, at full power or turned down (JS8: both
    /// shown side by side): the radar sums themselves, in clear air, from her height to one at 9,000 m, cut at the horizon.
    /// </summary>
    public static (double Sees, double Heard) Distances(CarriedRadarExtension radar, bool quiet, double metres)
    {
        PhobosAirCombatRulesDef rules = Phobos.Framework.Defs.PhobosRulesDef.Current<PhobosAirCombatRulesDef>();
        double dbm = RadarRule.Dbm(radar.Watts(quiet)), horizon = PathLossRule.RadioHorizonMetres(metres, FighterMetres);
        double floor = -174.0 + 10.0 * System.Math.Log10(radar.bandwidthHz) + radar.noiseFigureDb;
        double sees = RadarRule.DetectionRangeMetres(dbm, radar.gainDbi, radar.megahertz, SignatureRule.FighterSquareMetres, floor, RadarRule.FluctuatingTargetSnrDb);
        if (radar.aircraftMetres > 0f) sees = System.Math.Min(sees, radar.aircraftMetres);
        double heard = RadarRule.HeardRangeMetres(dbm, radar.gainDbi, radar.megahertz, rules.warningReceiverGainDbi, rules.warningReceiverFloorDbm);
        return (System.Math.Min(sees, horizon) / 1000.0, System.Math.Min(heard, horizon) / 1000.0);
    }

    /// <summary>The share of its full distance another side's stations hear it at now (<see cref="SensorRule.QuietHeard"/>).</summary>
    public static double HeardShare(VehiclePawn vehicle, CarriedRadarExtension radar) => SensorRule.QuietHeard(radar.peakWatts, Watts(vehicle, radar));

    /// <summary>Whether its mast is up now (slice 21, RMV4): a radar on a mast, transmitting. Drawn by the mast's raised picture.</summary>
    public static bool Raised(VehiclePawn vehicle) => Of(vehicle) is { mastMetres: > 0f } && Transmitting(vehicle);

    /// <summary>Whether it carries a radar that does not transmit now: on standby, without power, or its part down.</summary>
    public static bool OnStandby(VehiclePawn vehicle) => Of(vehicle) != null && !Transmitting(vehicle);

    /// <summary>Why none of her radars transmits, in the player's words, or null when one does.</summary>
    public static string? WhyNot(VehiclePawn vehicle) =>
        AnyTransmits(vehicle) ? null
            : EmissionControl.Silent(vehicle) ? "PhobosEmissionControl_WhyNot".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve()
            : AimedJamming.WhatFor(vehicle) is { } jamming ? jamming
            : VehicleDevices.WhyNot(vehicle, Grant, "PhobosCarriedRadar_What".Translate().Resolve())
            ?? (Of(vehicle) is { mastMetres: > 0f } && Feeds.Works(vehicle, Grant)
                ? "PhobosCarriedRadar_MastDown".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve()
                : "PhobosCarriedRadar_Standby".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve());

    /// <summary>Where its antenna is now: on its mount, or at the top of its mast while that is up.</summary>
    public static DevicePlace Place(VehiclePawn vehicle, CarriedRadarExtension radar) =>
        VehicleDevices.PlaceOf(vehicle, radar.mountMetres + (radar.mastMetres > 0f && Raised(vehicle) ? radar.mastMetres : 0f));
}

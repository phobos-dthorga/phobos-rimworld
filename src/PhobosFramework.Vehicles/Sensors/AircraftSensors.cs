using System;
using System.Collections.Generic;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>The kinds of sensor an aircraft's list holds (JS7 in docs/development/vehicle-f35b-signature-sensors.md).</summary>
public enum SensorKind
{
    /// <summary>A radar beside the one her avionics or a fitting carry: its figures are in <see cref="AircraftSensorSpec.radar"/>.</summary>
    Radar,
    /// <summary>Sees heat in every direction without sending: aircraft by their engines, missiles by their motors (JS10).</summary>
    HeatWarning,
    /// <summary>Sees a missile's motor light, whatever the missile homes on, and nothing else: an older aircraft's launch warner (JS24; Framework 0.947.0). It
    /// shows no aircraft and puts nothing on any picture.</summary>
    LaunchWarning,
    /// <summary>Hears radars and radios and tells which way they are, and where from two bearings (JS11), as a fitted direction-finding set does.</summary>
    Listening,
    /// <summary>A camera that looks at one place at a time, by day and by its heat at night (JS9).</summary>
    Camera,
    /// <summary>A data link in a beam, between aircraft near each other: what one sees the others see, and hardly anybody else hears it (JS14). Its figures
    /// are in <see cref="AircraftSensorSpec.link"/>.</summary>
    NarrowLink,
    /// <summary>A data link that sends every way, to other aircraft, vehicles and home, as far as the horizon: anybody listening hears it (JS14).</summary>
    WideLink,
    /// <summary>No sensor, but what shows them to the pilot: a display in the cockpit (JS16, JK15). With a working heat warning it shows the ground all round, as
    /// far as <see cref="AircraftSensorSpec.reachCells"/>; <see cref="PilotView"/> reads it.</summary>
    PilotView,
}

/// <summary>
/// One sensor an aircraft carries (Framework 0.939.0; JS7): what kind, which part it sits on, what it draws, which way it looks and how far. Listed in her
/// loadout's avionics (<see cref="AvionicsFit.sensors"/>) or on a fitting (<see cref="AircraftSensorExtension"/>). Every figure of ours is [authored].
/// </summary>
public class AircraftSensorSpec
{
    public SensorKind kind;
    /// <summary>The part it sits on, by role: below the avionics' working share it is out.</summary>
    public string role = "Avionics";
    /// <summary>The electrical load it runs from, by name; its amps, its switch and its place in the shedding order are the load's. Null: it needs none.</summary>
    public string? load;
    /// <summary>How wide it looks, degrees, centred ahead; 360 all round.</summary>
    public float sectorDegrees = 360f;
    /// <summary>A heat sensor's distance to an aircraft at full power in clear air, kilometres (<see cref="SensorRule.HeatMetres"/>).</summary>
    public float kilometres;
    /// <summary>Listening gear: how far a bearing may be off either way, degrees, and the weakest signal it reads.</summary>
    public float errorDegrees = 3f;
    public float floorDbm = -110f;
    /// <summary>A camera over a map: how far off it looks, how much of the ground its picture covers, cells round, and whether it lights a target for a
    /// laser-guided bomb where it looks. A pilot's display: reachCells is how far round the aircraft it shows the ground in clear air.</summary>
    public float reachCells, seesCells;
    public bool lightsTargets;
    /// <summary>A camera that needs some light (Framework 0.1009.0): how far off it looks in the dark, cells. 0: as far as by day.</summary>
    public float darkReachCells;
    /// <summary>A camera with a laser that measures how far off its target is, for her guns (Framework 0.1009.0; <see cref="GunSight"/>).</summary>
    public bool measuresDistance;
    /// <summary>What it is called, where its kind's name says too little (Framework 0.1009.0): two cameras aboard one aircraft.</summary>
    [MustTranslate] public string? label;
    /// <summary>The key of the seat somebody must sit in for it to work (Framework 0.1009.0), or at the vehicle's fire-control console where it has one
    /// (<see cref="PhobosFireControlExtension.consoleRole"/>, 0.1012.0). Null: it needs nobody.</summary>
    public string? operatorRole;
    /// <summary>It is carried only while this stat of the vehicle is above 0 (Framework 0.1009.0): one an upgrade node fits. Null: always.</summary>
    public VehicleStatDef? stat;
    /// <summary>While it works it sees her side guns' targets for them and lets them take one more at once (Framework 0.1009.0; <see cref="GunSight"/>, <see cref="PhobosFireControlExtension"/>).</summary>
    public bool guidesGuns;
    /// <summary>A radar's figures.</summary>
    public CarriedRadarExtension? radar;
    /// <summary>A data link's figures.</summary>
    public DataLinkSpec? link;

    /// <summary>How far off a camera looks over this map now, cells.</summary>
    public float ReachNow(Map? map) => darkReachCells > 0f && map != null && PilotView.Dark(map) ? darkReachCells : reachCells;

    public IEnumerable<string> ConfigErrors(Func<string, bool>? hasLoad = null, Func<string, bool>? hasRole = null)
    {
        if (role.NullOrEmpty()) yield return "a sensor (" + kind + ") sits on no part";
        else if (hasRole != null && !hasRole(role)) yield return "a sensor (" + kind + ") sits on the role " + role + ", which the loadout does not bind";
        if (load != null && hasLoad != null && !hasLoad(load)) yield return "a sensor (" + kind + ") runs from the load " + load + ", which the loadout does not have";
        if (sectorDegrees is <= 0f or > 360f) yield return "a sensor's sector must be above 0 and at most 360 degrees";
        if (kind == SensorKind.HeatWarning && kilometres <= 0f) yield return "a heat sensor needs how far it sees (kilometres)";
        if (kind == SensorKind.Listening && errorDegrees <= 0f) yield return "listening gear needs an error above 0 degrees";
        if (kind == SensorKind.Camera && (reachCells <= 0f || seesCells is <= 0f or > 25f)) yield return "a camera needs how far it looks (reachCells) and how much it shows (seesCells, 25 at most)";
        if (kind == SensorKind.PilotView && reachCells is <= 0f or > 55f) yield return "a pilot's display needs how far round it shows the ground (reachCells, 55 at most)";
        if (kind != SensorKind.Camera && (lightsTargets || measuresDistance || darkReachCells != 0f))
            yield return "only a camera lights targets, measures distances and sees less in the dark (lightsTargets, measuresDistance, darkReachCells)";
        if (radar?.kind == CarriedRadarKind.Strike && (reachCells <= 0f || seesCells is <= 0f or > 25f))
            yield return "a radar that maps the ground needs how far it looks over a map (reachCells) and how much it shows (seesCells, 25 at most)";
        if (kind == SensorKind.Radar && radar == null) yield return "a sensor of the kind Radar needs its figures (radar)";
        if (radar != null) foreach (string error in radar.ConfigErrors()) yield return error;
        if (kind is SensorKind.NarrowLink or SensorKind.WideLink && link == null) yield return "a sensor of the kind " + kind + " needs its figures (link)";
        if (link != null) foreach (string error in link.ConfigErrors()) yield return error;
    }
}

/// <summary>Sensors a fitting adds to the aircraft it is fitted to (JS7).</summary>
public class AircraftSensorExtension : DefModExtension
{
    public List<AircraftSensorSpec> sensors = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (sensors.Count == 0) yield return "an AircraftSensorExtension lists no sensor";
        foreach (AircraftSensorSpec sensor in sensors)
            foreach (string error in sensor.ConfigErrors()) yield return error;
    }
}

/// <summary>
/// The sensors an aircraft carries and which of them work now (Framework 0.939.0; JS7, JS10 and JS11). What each one finds is D'thorga Signals and
/// Society's to work out, beside her radar, in one picture; what a warning needs is answered here, so it works without it.
/// <para>Cost: nothing ticks. A list is walked when asked; an aircraft with no list answers at once.</para>
/// </summary>
public static class AircraftSensors
{
    const float WorkingFrom = AirCombat.WorkingFrom;

    static readonly List<AircraftSensorSpec> none = new();

    // ---- A set to try on any aircraft, from dev mode; kept in memory only, never saved ----

    static readonly HashSet<int> tested = new(), shown = new();
    /// <summary>A load or a new game takes the test set off (Framework 0.959.0). The sets go by a thing's number in its save, and were never
    /// emptied: after another save was loaded in the same run, whichever aircraft had that number carried sensors it never had, and its
    /// seen-in-play notes were written from them.</summary>
    static readonly PerGame game = new(static () => { tested.Clear(); shown.Clear(); });

    /// <summary>What dev mode gives: the F-35B's own figures, needing no load.</summary>
    static readonly List<AircraftSensorSpec> testSet = new()
    {
        new AircraftSensorSpec { kind = SensorKind.HeatWarning, kilometres = 40f },
        new AircraftSensorSpec { kind = SensorKind.Listening, errorDegrees = 1f, floorDbm = -120f },
        new AircraftSensorSpec { kind = SensorKind.Camera, reachCells = 120f, seesCells = 9f, lightsTargets = true },
        new AircraftSensorSpec
        {
            kind = SensorKind.Radar,
            radar = new CarriedRadarExtension
            {
                kind = CarriedRadarKind.Nose, megahertz = 9700f, peakWatts = 20000f, gainDbi = 36f, bandwidthHz = 30000f, noiseFigureDb = 4f, sectorDegrees = 120f, mountMetres = 1.8f,
                tellsMoving = true, seesGround = true, seesVessels = true, showsRain = true, quietWatts = 200f, quietSectorDegrees = 60f, jamWatts = 4000f,
            },
        },
        new AircraftSensorSpec
        {
            kind = SensorKind.NarrowLink,
            link = new DataLinkSpec { megahertz = 15000f, watts = 2f, gainDbi = 18f, asideDbi = -10f, bandwidthHz = 10000000f, noiseFigureDb = 5f, neededDb = 10f, bitsPerSecond = 1000000f },
        },
        new AircraftSensorSpec
        {
            kind = SensorKind.WideLink,
            link = new DataLinkSpec { megahertz = 1060f, watts = 200f, gainDbi = 3f, asideDbi = 3f, bandwidthHz = 3000000f, noiseFigureDb = 6f, neededDb = 8f, bitsPerSecond = 100000f },
        },
    };

    /// <summary>The same set with the pilot's display, which on a real one is a fitting (JK15).</summary>
    static readonly List<AircraftSensorSpec> testSetShown = new(testSet) { new AircraftSensorSpec { kind = SensorKind.PilotView, reachCells = 45f } };

    /// <summary>A dev action: gives this aircraft the test set in place of its own list, or takes it away with its display. Whether it has it now.</summary>
    internal static bool GiveOrTakeTest(VehiclePawn vehicle)
    {
        game.Check();
        shown.Remove(vehicle.thingIDNumber);
        if (tested.Remove(vehicle.thingIDNumber)) return false;
        return tested.Add(vehicle.thingIDNumber);
    }

    /// <summary>A dev action: gives an aircraft with the test set a pilot's display too, or takes it away. Whether it has it now; null without the test set.</summary>
    internal static bool? GiveOrTakeTestDisplay(VehiclePawn vehicle) =>
        !Testing(vehicle) ? null : !shown.Remove(vehicle.thingIDNumber) && shown.Add(vehicle.thingIDNumber);

    /// <summary>Whether she carries dev mode's test set.</summary>
    internal static bool Testing(VehiclePawn vehicle)
    {
        // Asked for every sensor read of every aircraft: with nothing on test, one comparison.
        if (tested.Count == 0) return false;
        game.Check();
        return tested.Contains(vehicle.thingIDNumber);
    }

    /// <summary>Her own list: her loadout's, or the test set.</summary>
    static List<AircraftSensorSpec> Own(CompPhobosVehicleSystems comp) =>
        Testing(comp.Vehicle) ? shown.Contains(comp.Vehicle.thingIDNumber) ? testSetShown : testSet : comp.Props.loadout?.avionics?.sensors ?? none;

    /// <summary>Whether it is aboard: always, or once the upgrade that fits it is there.</summary>
    static bool Has(CompPhobosVehicleSystems comp, AircraftSensorSpec sensor) => sensor.stat == null || comp.Vehicle.GetStatValue(sensor.stat) > 0f;

    /// <summary>Every sensor of this kind she carries, working or not, added to <paramref name="into"/> (cleared first).</summary>
    public static void Carried(VehiclePawn? vehicle, SensorKind kind, List<AircraftSensorSpec> into)
    {
        into.Clear();
        if (AirCombat.Systems(vehicle) is not { Usable: true } comp) return;
        foreach (AircraftSensorSpec sensor in Own(comp))
            if (sensor.kind == kind && Has(comp, sensor)) into.Add(sensor);
        foreach (PhobosVehicleFittingDef def in comp.Fittings.FittedDefs())
            if (def.GetModExtension<AircraftSensorExtension>() is { } added)
                foreach (AircraftSensorSpec sensor in added.sensors)
                    if (sensor.kind == kind) into.Add(sensor);
    }

    /// <summary>The first sensor of this kind she carries, or null.</summary>
    public static AircraftSensorSpec? First(VehiclePawn? vehicle, SensorKind kind, bool working = false)
    {
        if (AirCombat.Systems(vehicle) is not { Usable: true } comp) return null;
        List<AircraftSensorSpec> own = Own(comp);
        for (int i = 0; i < own.Count; i++)
            if (own[i].kind == kind && Has(comp, own[i]) && (!working || Works(comp, own[i]))) return own[i];
        foreach (PhobosVehicleFittingDef def in comp.Fittings.FittedDefs())
        {
            if (def.GetModExtension<AircraftSensorExtension>() is not { } added) continue;
            for (int i = 0; i < added.sensors.Count; i++)
                if (added.sensors[i].kind == kind && (!working || Works(comp, added.sensors[i]))) return added.sensors[i];
        }
        return null;
    }

    /// <summary>Whether a sensor works now: its part sound enough, and its load running (switched on, with power, and its own condition met: an engine that runs).</summary>
    public static bool Works(VehiclePawn vehicle, AircraftSensorSpec sensor) => AirCombat.Systems(vehicle) is { Usable: true } comp && Works(comp, sensor);

    static bool Works(CompPhobosVehicleSystems comp, AircraftSensorSpec sensor) =>
        comp.PartEfficiency(sensor.role, 1f) >= WorkingFrom
        && (sensor.load == null || comp.LoadPowers(sensor.load))
        && Operated(comp, sensor);

    /// <summary>Whether somebody works it: in its own seat, or at the console that works them all (GS23).</summary>
    static bool Operated(CompPhobosVehicleSystems comp, AircraftSensorSpec sensor)
    {
        if (sensor.operatorRole == null || SeatWork.Attended(comp.Vehicle, sensor.operatorRole)) return true;
        if (SideGuns.FireControl(comp.Vehicle) is not { } control || !control.ConsoleWorks(comp)) return false;
        string variant = sensor.operatorRole;
        if (Seen.Wants("aircraft.console-works", comp.Vehicle, variant))
            Seen.Note("aircraft.console-works", comp.Vehicle, sensor.label ?? sensor.kind.ToString(), variant, new[] { new KeyValuePair<string, double>("guiding", sensor.guidesGuns ? 1 : 0) });
        return true;
    }

    /// <summary>How many of her sensors guide her guns now (Framework 0.1009.0): each that works, a radar only while it sends.</summary>
    public static int GuidingGuns(VehiclePawn vehicle)
    {
        if (AirCombat.Systems(vehicle) is not { Usable: true } comp) return 0;
        int guiding = 0;
        foreach (AircraftSensorSpec sensor in Own(comp))
        {
            if (!sensor.guidesGuns || !Has(comp, sensor) || !Works(comp, sensor)) continue;
            if (sensor.radar == null || CarriedRadars.Transmitting(vehicle, sensor.radar)) guiding++;
        }
        return guiding;
    }

    /// <summary>The working sensor of this kind, or null.</summary>
    public static AircraftSensorSpec? Working(VehiclePawn? vehicle, SensorKind kind) => First(vehicle, kind, working: true);

    // ---- Heat (JS10) ----

    /// <summary>The share of a heat sensor's distance the air leaves on this map: the game's own figure for what the weather does to aim, so fog halves it.
    /// Between places she flies above the weather, and nothing is lost.</summary>
    public static double Air(Map? map) => map == null ? 1.0 : Math.Min(1.0, map.weatherManager.CurWeatherAccuracyMultiplier);

    /// <summary>
    /// Whether a launch at her is seen by its flare, whatever the missile homes on: her heat warning works, or her launch warner. It neither hears nor sends, so a jammer that deafens
    /// her warning receiver does nothing to it.
    /// </summary>
    public static bool SeesLaunch(VehiclePawn vehicle) =>
        Working(vehicle, SensorKind.HeatWarning) != null || Working(vehicle, SensorKind.LaunchWarning) != null;

    /// <summary>Whether her crew knows at once of a launch at her: by the warning receiver, or by the flare.</summary>
    internal static bool Warned(VehiclePawn vehicle, bool receiver, string where)
    {
        if (receiver) return true;
        if (!SeesLaunch(vehicle)) return false;
        if (Working(vehicle, SensorKind.HeatWarning) != null)
        {
            if (Seen.Wants("aircraft.launch-seen-by-heat", vehicle, where)) Seen.Note("aircraft.launch-seen-by-heat", vehicle, null, where);
        }
        else if (Seen.Wants("aircraft.launch-seen-by-warner", vehicle, where)) Seen.Note("aircraft.launch-seen-by-warner", vehicle, null, where);
        return true;
    }

    // ---- In words ----

    static readonly List<AircraftSensorSpec> listed = new();

    /// <summary>What she carries beside her radar and whether each works: "Sensors: heat warning on, listening gear off". Null with no list. Her data links
    /// have a line of their own, from D'thorga Signals and Society, which says who they reach.</summary>
    public static string? Inspect(VehiclePawn vehicle)
    {
        if (AirCombat.Systems(vehicle) is not { Usable: true } comp) return null;
        List<string>? says = null;
        for (SensorKind kind = SensorKind.Radar; kind <= SensorKind.Camera; kind++)
        {
            Carried(vehicle, kind, listed);
            // One with a name of its own has its own place in the line; the rest of a kind share one, and a radar without a name says nothing here, as ever.
            foreach (AircraftSensorSpec sensor in listed)
                if (sensor.label is { } own) (says ??= new List<string>()).Add(Says(own, Works(comp, sensor), comp, sensor));
            listed.RemoveAll(static sensor => sensor.label != null);
            if (listed.Count == 0 || kind == SensorKind.Radar) continue;
            (says ??= new List<string>()).Add(Says(("PhobosSensor_" + kind).Translate().Resolve(), listed.Exists(sensor => Works(comp, sensor)), comp, listed[0]));
        }
        return says == null ? null : "PhobosSensor_Line".Translate(says.ToCommaList().Named("SENSORS")).Resolve();
    }

    static string Says(string name, bool works, CompPhobosVehicleSystems comp, AircraftSensorSpec sensor) =>
        works ? name : "PhobosSensor_Out".Translate(name.Named("SENSOR"), Why(comp, sensor).Named("WHY")).Resolve();

    /// <summary>How plainly she shows (<see cref="AircraftSignature.Inspect"/>) and what she carries to see with, for the inspect pane; null for neither.</summary>
    public static string? WithSignature(VehiclePawn vehicle)
    {
        string? seen = AircraftSignature.Inspect(vehicle), sensors = Inspect(vehicle);
        return seen.NullOrEmpty() ? sensors : sensors == null ? seen : seen + "\n" + sensors;
    }

    /// <summary>Why the sensor of this kind she carries does not work; null where it does, or she carries none.</summary>
    public static string? WhyOut(VehiclePawn vehicle, SensorKind kind) =>
        AirCombat.Systems(vehicle) is { Usable: true } comp && First(vehicle, kind) is { } sensor && !Works(comp, sensor) ? Why(comp, sensor) : null;

    static string Why(CompPhobosVehicleSystems comp, AircraftSensorSpec sensor) =>
        (comp.PartEfficiency(sensor.role, 1f) < WorkingFrom ? "PhobosSensor_WhyDamaged"
            : (sensor.load == null || comp.LoadNamed(sensor.load) == null || comp.LoadActive(sensor.load)) && sensor.operatorRole != null ? "PhobosSensor_WhyNobody"
            : (sensor.load != null && comp.LoadNamed(sensor.load) is { } load ? comp.Switches.StateOf(load) : LoadState.NoPower) switch
            {
                LoadState.SwitchedOff => "PhobosSensor_WhyOff",
                LoadState.Idle => "PhobosSensor_WhyIdle",
                _ => "PhobosSensor_WhyPower",
            }).Translate().Resolve();
}

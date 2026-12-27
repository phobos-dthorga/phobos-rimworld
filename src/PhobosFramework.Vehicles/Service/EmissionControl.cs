using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What a vehicle lets out (JS18 in docs/development/vehicle-f35b-signature-sensors.md).</summary>
public enum EmissionLevel
{
    /// <summary>It sends as its switches say.</summary>
    Open,
    /// <summary>Its radar is turned down (<see cref="CarriedRadarExtension.quietWatts"/>): it sees less far, and is heard much less far.</summary>
    Quiet,
    /// <summary>It sends nothing.</summary>
    Silent,
}

/// <summary>
/// Emission control (UA9, Framework 0.570.0; docs/development/autonomous-aircraft.md): a vehicle of the player's told to keep silent keeps its radar
/// from transmitting, so enemy sites no longer hear it (<see cref="CarriedRadars.Transmitting"/>, the one place every reader asks), while what
/// only listens (direction finding, the warning receiver) carries on. A crewless aircraft goes silent by itself when a hostile radar tracks it
/// [A]; once the player has switched it back on by hand, it keeps radiating until told to go silent again. Since the Radio's UA26 a crewless
/// aircraft's control link is heard too while it answers home; silent, it only listens for orders, so it keeps its link and is not heard.
/// <para>Framework 0.939.0 (JS8): one whose radar can be turned down has a level between, <see cref="EmissionLevel.Quiet"/>.</para>
/// <para>Framework 0.941.0 (JS14): silent, its data links send nothing either; it still hears what others send on the wide one.</para>
/// <para>Cost: one or two looks in a table, empty until the player uses it.</para>
/// </summary>
public static class EmissionControl
{
    /// <summary>What it lets out now.</summary>
    public static EmissionLevel Level(VehiclePawn? vehicle) => Silent(vehicle) ? EmissionLevel.Silent : TurnedDown(vehicle) ? EmissionLevel.Quiet : EmissionLevel.Open;

    /// <summary>Whether it sends nothing now.</summary>
    public static bool Silent(VehiclePawn? vehicle) =>
        vehicle != null && GameComponent_PhobosEmissionControl.Current is { } store && store.Says(vehicle) == true;

    /// <summary>Whether its radar is turned down now.</summary>
    public static bool TurnedDown(VehiclePawn? vehicle) =>
        vehicle != null && GameComponent_PhobosEmissionControl.Current is { } store && store.Low(vehicle) && store.Says(vehicle) != true;

    /// <summary>Whether the player switched its radar back on after it went quiet, so it no longer goes quiet by itself.</summary>
    public static bool KeptOn(VehiclePawn vehicle) =>
        GameComponent_PhobosEmissionControl.Current is { } store && store.Says(vehicle) == false;

    /// <summary>The player's switch: silent, or radiating again (and then kept so).</summary>
    public static void Set(VehiclePawn vehicle, bool silent)
    {
        if (GameComponent_PhobosEmissionControl.Current is not { } store) return;
        store.Set(vehicle, silent);
        if (Seen.On) Seen.Note("aircraft.emission-control", vehicle, variant: silent ? "quiet" : "on");
    }

    /// <summary>The player's choice of the three, for one whose radar can be turned down.</summary>
    public static void Set(VehiclePawn vehicle, EmissionLevel level)
    {
        if (GameComponent_PhobosEmissionControl.Current is not { } store) return;
        store.SetLow(vehicle, level == EmissionLevel.Quiet);
        Set(vehicle, level == EmissionLevel.Silent);
        if (level == EmissionLevel.Quiet && Seen.Wants("aircraft.radar-turned-down", vehicle) && QuietRadar(vehicle) is { } radar)
        {
            (double sees, double heard) = CarriedRadars.Distances(radar, false, AircraftSignature.Height(vehicle));
            (double quietSees, double quietHeard) = CarriedRadars.Distances(radar, true, AircraftSignature.Height(vehicle));
            Seen.Note("aircraft.radar-turned-down", vehicle, values: new List<KeyValuePair<string, double>>
            {
                new("sees", sees), new("heard", heard), new("quietSees", quietSees), new("quietHeard", quietHeard),
            });
        }
    }

    static readonly List<CarriedRadarExtension> radars = new();

    /// <summary>The first of its radars that can be turned down, or null.</summary>
    public static CarriedRadarExtension? QuietRadar(VehiclePawn vehicle)
    {
        CarriedRadars.All(vehicle, radars);
        return radars.Find(static radar => radar.HasQuietMode);
    }

    /// <summary>
    /// A hostile radar tracks it (<see cref="AirCombat.Heard"/>): a crewless aircraft of the player's whose radar transmits goes quiet, unless the
    /// player kept it on, and the player is told.
    /// </summary>
    public static void Tracked(AerialVehicleInFlight flight, VehiclePawn vehicle)
    {
        if (vehicle.Faction != Faction.OfPlayer || RemoteControl.CrewDrives(vehicle) || Silent(vehicle) || KeptOn(vehicle)) return;
        if (!CarriedRadars.Transmitting(vehicle)) return;
        GameComponent_PhobosEmissionControl.Current?.Set(vehicle, true);
        if (Seen.On) Seen.Note("aircraft.emission-control", vehicle, variant: "by itself");
        Messages.Message("PhobosEmissionControl_WentQuiet".Translate(vehicle.LabelShort.Named("VEHICLE")), new GlobalTargetInfo(flight),
            MessageTypeDefOf.CautionInput, historical: false);
    }

    /// <summary>The switch, for a vehicle of the player's that carries a radar (on the vehicle and on its flight): on and off, or the three levels where its
    /// radar can be turned down.</summary>
    public static IEnumerable<Gizmo> Buttons(VehiclePawn vehicle)
    {
        if (vehicle.Faction != Faction.OfPlayer || CarriedRadars.Of(vehicle) == null) yield break;
        if (QuietRadar(vehicle) is { } radar)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosEmissionControl_LevelLabel".Translate(Name(Level(vehicle)).Named("LEVEL")),
                defaultDesc = "PhobosEmissionControl_LevelDesc".Translate(vehicle.LabelShort.Named("VEHICLE")) + "\n\n" + Says(vehicle, radar, Level(vehicle)),
                icon = SystemIcons.EmissionControl,
                action = () => Find.WindowStack.Add(new FloatMenu(Choices(vehicle, radar))),
            };
            yield break;
        }
        bool quiet = Silent(vehicle);
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosEmissionControl_Label".Translate(),
            defaultDesc = (RemoteControl.CrewDrives(vehicle) ? "PhobosEmissionControl_Desc" : "PhobosEmissionControl_DescCrewless")
                .Translate(vehicle.LabelShort.Named("VEHICLE")),
            icon = SystemIcons.EmissionControl,
            isActive = () => quiet,
            toggleAction = () => Set(vehicle, !quiet),
        };
    }

    static string Name(EmissionLevel level) => ("PhobosEmissionControl_" + level).Translate().Resolve();

    /// <summary>One level in words: what it sees then, and how far off it is heard (JS8 and JS18: what each costs, beside it).</summary>
    static string Says(VehiclePawn vehicle, CarriedRadarExtension radar, EmissionLevel level)
    {
        if (level == EmissionLevel.Silent) return "PhobosEmissionControl_SaysSilent".Translate().Resolve();
        (double sees, double heard) = CarriedRadars.Distances(radar, level == EmissionLevel.Quiet, AircraftSignature.Height(vehicle));
        return "PhobosEmissionControl_Says".Translate(Name(level).Named("LEVEL"), sees.ToString("N0").Named("SEES"), heard.ToString("N0").Named("HEARD"),
            radar.Sector(level == EmissionLevel.Quiet).ToString("0").Named("DEGREES")).Resolve();
    }

    static List<FloatMenuOption> Choices(VehiclePawn vehicle, CarriedRadarExtension radar)
    {
        var choices = new List<FloatMenuOption>();
        for (EmissionLevel level = EmissionLevel.Open; level <= EmissionLevel.Silent; level++)
        {
            EmissionLevel picked = level;
            choices.Add(new FloatMenuOption(Says(vehicle, radar, level), () => Set(vehicle, picked)));
        }
        return choices;
    }
}

/// <summary>What each vehicle's switch says: true silent, false kept on by the player; none, the default (radiating, crewless ones going
/// silent by themselves); and which have their radar turned down (Framework 0.939.0). Saved by vehicle ID.</summary>
public sealed class GameComponent_PhobosEmissionControl : GameComponent
{
    Dictionary<int, bool> says = new();
    HashSet<int> low = new();

    /// <summary>The current game's, set as the game makes it, so the radar's every look costs no search.</summary>
    public static GameComponent_PhobosEmissionControl? Current { get; private set; }

    public GameComponent_PhobosEmissionControl(Game game) => Current = this;

    public bool? Says(VehiclePawn vehicle) => says.Count > 0 && says.TryGetValue(vehicle.thingIDNumber, out bool quiet) ? quiet : null;

    public void Set(VehiclePawn vehicle, bool silent) => says[vehicle.thingIDNumber] = silent;

    public bool Low(VehiclePawn vehicle) => low.Count > 0 && low.Contains(vehicle.thingIDNumber);

    public void SetLow(VehiclePawn vehicle, bool turnedDown)
    {
        if (turnedDown) low.Add(vehicle.thingIDNumber);
        else low.Remove(vehicle.thingIDNumber);
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref says, "PhobosEmissionControl_Says", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref low, "PhobosEmissionControl_Low", LookMode.Value);
        says ??= new Dictionary<int, bool>();
        low ??= new HashSet<int>();
    }
}

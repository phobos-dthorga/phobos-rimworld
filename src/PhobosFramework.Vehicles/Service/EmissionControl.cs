using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Emission control (UA9, Framework 0.570.0; docs/development/autonomous-aircraft.md): a vehicle of the player's told to go quiet keeps its radar
/// from transmitting, so enemy sites no longer hear it (<see cref="CarriedRadars.Transmitting"/>, the one place every reader asks), while what
/// only listens (direction finding, the warning receiver) carries on. A crewless aircraft goes quiet by itself when a hostile radar tracks it
/// [A]; once the player has switched it back on by hand, it keeps radiating until told to go quiet again. Since the Radio's UA26 a crewless
/// aircraft's control link is heard too while it answers home; quiet, it only listens for orders, so it keeps its link and is not heard.
/// <para>Cost: one dictionary look in <see cref="Quiet"/>, empty until the player uses it.</para>
/// </summary>
public static class EmissionControl
{
    /// <summary>Whether it is quiet now.</summary>
    public static bool Quiet(VehiclePawn? vehicle) =>
        vehicle != null && GameComponent_PhobosEmissionControl.Current is { } store && store.Says(vehicle) == true;

    /// <summary>Whether the player switched its radar back on after it went quiet, so it no longer goes quiet by itself.</summary>
    public static bool KeptOn(VehiclePawn vehicle) =>
        GameComponent_PhobosEmissionControl.Current is { } store && store.Says(vehicle) == false;

    /// <summary>The player's switch: quiet, or radiating again (and then kept so).</summary>
    public static void Set(VehiclePawn vehicle, bool quiet)
    {
        if (GameComponent_PhobosEmissionControl.Current is not { } store) return;
        store.Set(vehicle, quiet);
        if (Seen.On) Seen.Note("aircraft.emission-control", vehicle, variant: quiet ? "quiet" : "on");
    }

    /// <summary>
    /// A hostile radar tracks it (<see cref="AirCombat.Heard"/>): a crewless aircraft of the player's whose radar transmits goes quiet, unless the
    /// player kept it on, and the player is told.
    /// </summary>
    public static void Tracked(AerialVehicleInFlight flight, VehiclePawn vehicle)
    {
        if (vehicle.Faction != Faction.OfPlayer || RemoteControl.CrewDrives(vehicle) || Quiet(vehicle) || KeptOn(vehicle)) return;
        if (!CarriedRadars.Transmitting(vehicle)) return;
        GameComponent_PhobosEmissionControl.Current?.Set(vehicle, true);
        if (Seen.On) Seen.Note("aircraft.emission-control", vehicle, variant: "by itself");
        Messages.Message("PhobosEmissionControl_WentQuiet".Translate(vehicle.LabelShort.Named("VEHICLE")), new GlobalTargetInfo(flight),
            MessageTypeDefOf.CautionInput, historical: false);
    }

    /// <summary>The quiet switch, for a vehicle of the player's that carries a radar (on the vehicle and on its flight).</summary>
    public static IEnumerable<Gizmo> Buttons(VehiclePawn vehicle)
    {
        if (vehicle.Faction != Faction.OfPlayer || CarriedRadars.Of(vehicle) == null) yield break;
        bool quiet = Quiet(vehicle);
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
}

/// <summary>What each vehicle's quiet switch says: true quiet, false kept on by the player; none, the default (radiating, crewless ones going
/// quiet by themselves). Saved by vehicle ID.</summary>
public sealed class GameComponent_PhobosEmissionControl : GameComponent
{
    Dictionary<int, bool> says = new();

    /// <summary>The current game's, set as the game makes it, so the radar's every look costs no search.</summary>
    public static GameComponent_PhobosEmissionControl? Current { get; private set; }

    public GameComponent_PhobosEmissionControl(Game game) => Current = this;

    public bool? Says(VehiclePawn vehicle) => says.Count > 0 && says.TryGetValue(vehicle.thingIDNumber, out bool quiet) ? quiet : null;

    public void Set(VehiclePawn vehicle, bool quiet) => says[vehicle.thingIDNumber] = quiet;

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref says, "PhobosEmissionControl_Says", LookMode.Value, LookMode.Value);
        says ??= new Dictionary<int, bool>();
    }
}

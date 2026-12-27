using Phobos.Framework.Defs;
using Phobos.Framework.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What an aircraft's pilot is shown of what her sensors see (Framework 0.942.0; JS16 in docs/development/vehicle-f35b-signature-sensors.md, JK15 in
/// docs/development/vehicle-f35b-keeping.md): by a display in her cockpit, a fitting (<see cref="SensorKind.PilotView"/>), and her heat warning, the ground
/// all round, through dark and cloud; and, on an aircraft made to be flown by one (<see cref="AvionicsFit.needsPilotView"/>), attack runs in the dark.
/// <see cref="PilotViewRule"/> decides; <see cref="CompPhobosFlight"/> lifts the fog.
/// </summary>
public static class PilotView
{
    const string Icon = "Phobos/VehicleSystems/Flight/HelmetDisplay";

    /// <summary>Whether she was made to be flown by a display, so that without one those two are refused, with the reason.</summary>
    public static bool Needed(VehiclePawn vehicle) =>
        AircraftSensors.Testing(vehicle) || AirCombat.Systems(vehicle) is { Usable: true } comp && comp.Props.loadout?.avionics?.needsPilotView == true;

    static PilotViewState State(VehiclePawn vehicle)
    {
        bool fitted = AircraftSensors.First(vehicle, SensorKind.PilotView) != null;
        return new PilotViewState
        {
            needed = Needed(vehicle), fitted = fitted, works = fitted && AircraftSensors.Working(vehicle, SensorKind.PilotView) != null,
            heatWarning = AircraftSensors.Working(vehicle, SensorKind.HeatWarning) != null, camera = AircraftSensors.Working(vehicle, SensorKind.Camera) != null,
            pilot = StrikeSight.SomeoneSees(vehicle),
        };
    }

    /// <summary>Whether it is dark here for a pilot's eyes: as dark as blunts an aircraft's aim (A10 in docs/development/vehicle-avionics.md).</summary>
    public static bool Dark(Map map) => map.skyManager.CurSkyGlow < PhobosRulesDef.Current<PhobosAirCombatRulesDef>().aimDarkBelowGlow;

    /// <summary>How far round her the ground is shown now, cells; 0 while it is not.</summary>
    public static double ReachCells(VehiclePawn vehicle) =>
        AircraftSensors.Working(vehicle, SensorKind.PilotView) is { } display && PilotViewRule.AllRound(State(vehicle)) == PilotViewWhy.None
            ? PilotViewRule.ReachCells(display.reachCells, AircraftSensors.Air(vehicle.Map)) : 0.0;

    /// <summary>Why she may not make an attack run in the dark that is over her now, in a few words, or null.</summary>
    internal static string? WhyNoNightRun(VehiclePawn vehicle)
    {
        if (!vehicle.Spawned || !Needed(vehicle)) return null;
        PilotViewWhy why = PilotViewRule.NightRun(State(vehicle), Dark(vehicle.Map));
        return why == PilotViewWhy.None ? null : Words(vehicle, why, "PhobosPilotView_WhyNoPicture");
    }

    /// <summary>The same as a whole sentence, for a greyed button; null where she may.</summary>
    public static string? NightRunRefusal(VehiclePawn vehicle)
    {
        if (WhyNoNightRun(vehicle) is not { } why) return null;
        if (Seen.Wants("aircraft.night-run-refused", vehicle)) Seen.Note("aircraft.night-run-refused", vehicle, why);
        return "PhobosPilotView_RefuseNightRun".Translate(vehicle.LabelShort.Named("VEHICLE"), why.Named("WHY")).Resolve();
    }

    /// <summary>Her line while she is up: how far round she sees, or why not. Null on an aircraft that neither has a display nor was made for one.</summary>
    public static string? Inspect(VehiclePawn vehicle)
    {
        PilotViewState state = State(vehicle);
        if (!state.fitted && !state.needed) return null;
        PilotViewWhy why = PilotViewRule.AllRound(state);
        return why == PilotViewWhy.None ? "PhobosPilotView_Inspect".Translate(((int)ReachCells(vehicle)).Named("CELLS")).Resolve()
            : "PhobosPilotView_InspectOut".Translate(Words(vehicle, why, "PhobosPilotView_WhyNoHeat").Named("WHY")).Resolve();
    }

    /// <summary>In place of the display's switch, while an aircraft made for one has none: the view it would give, greyed, with the reason. Null otherwise.</summary>
    public static Gizmo? MissingButton(VehiclePawn vehicle)
    {
        if (!Needed(vehicle) || AircraftSensors.First(vehicle, SensorKind.PilotView) != null) return null;
        var button = new Command_Action
        {
            defaultLabel = "PhobosPilotView_Button".Translate(),
            defaultDesc = "PhobosPilotView_ButtonDesc".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            icon = SystemIcons.For(Icon),
            action = static () => { },
        };
        button.Disable("PhobosPilotView_FitOne".Translate(Words(vehicle, PilotViewWhy.NoDisplay, "").Named("WHY")).Resolve());
        return button;
    }

    static string Words(VehiclePawn vehicle, PilotViewWhy why, string noPicture) => (why switch
    {
        PilotViewWhy.NoDisplay => "PhobosPilotView_WhyNoDisplay".Translate(),
        PilotViewWhy.DisplayOut => "PhobosPilotView_WhyDisplayOut".Translate((AircraftSensors.WhyOut(vehicle, SensorKind.PilotView) ?? "").Named("WHY")),
        PilotViewWhy.Nobody => "PhobosPilotView_WhyNobody".Translate(),
        _ => noPicture.Translate(),
    }).Resolve();
}

using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The turn button (Framework 0.891.0, AO4): a left click or its key turns clockwise, a right click or its key with Shift the other way. The game
/// hands a right click on a button with no menu of its own to the button itself, with the click that made it.
/// </summary>
public sealed class Command_PhobosTurnOnSpot : Command
{
    public Action<bool>? turn;

    public override void ProcessInput(Event ev)
    {
        base.ProcessInput(ev);
        turn?.Invoke(!(ev.button == 1 || ev.shift));
    }
}

/// <summary>The buttons of the aircraft orders (Framework 0.891.0; docs/development/aircraft-orders.md). Presentation only: each hands one order to the
/// aircraft or its stands, which say what they did or why not.</summary>
public static class AircraftOrderGizmos
{
    static Texture2D Icon(string name) => SystemIcons.For("Phobos/VehicleSystems/Flight/" + name);

    static KeyBindingDef? turnKey;
    static KeyBindingDef? TurnKey => turnKey ??= DefDatabase<KeyBindingDef>.GetNamedSilentFail("PhobosAircraft_TurnOnSpot");

    public static IEnumerable<Gizmo> OnGround(CompPhobosFlight flight)
    {
        VehiclePawn vehicle = flight.Vehicle;
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE");
        var turn = new Command_PhobosTurnOnSpot
        {
            defaultLabel = "PhobosAircraftOrders_Turn".Translate(),
            defaultDesc = "PhobosAircraftOrders_TurnDesc".Translate(who),
            icon = Icon("TurnOnSpot"),
            hotKey = TurnKey,
            turn = flight.TurnOnSpot,
        };
        // Greyed only when neither way will do; the order says why one way will not.
        if (flight.TurnRefusal(clockwise: true) is { } refused && flight.TurnRefusal(clockwise: false) != null) turn.Disable(refused);
        yield return turn;
        yield return Stand(flight, who);
        if (HomeDry(flight, who) is { } dry) yield return dry;
    }

    public static IEnumerable<Gizmo> InAir(CompPhobosFlight flight)
    {
        NamedArgument who = flight.Vehicle.LabelShort.Named("VEHICLE");
        var home = new Command_Action
        {
            defaultLabel = "PhobosAircraftOrders_Home".Translate(),
            defaultDesc = "PhobosAircraftOrders_HomeDesc".Translate(who),
            icon = Icon("ComeHome"),
            action = flight.CallHome,
        };
        if (flight.ComeHomeRefusal() is { } refused) home.Disable(refused);
        yield return home;
        if (HomeDry(flight, who) is { } dry) yield return dry;
    }

    /// <summary>The come home dry switch, on an aircraft that carries a weapon that can run dry.</summary>
    static Gizmo? HomeDry(CompPhobosFlight flight, NamedArgument who) => !AircraftWeapons.Armed(flight) ? null : new Command_Toggle
    {
        defaultLabel = "PhobosAircraftOrders_Dry".Translate(),
        defaultDesc = "PhobosAircraftOrders_DryDesc".Translate(who),
        icon = Icon("ComeHomeDry"),
        isActive = () => flight.ComesHomeDry,
        toggleAction = () => flight.SetComesHomeDry(!flight.ComesHomeDry),
    };

    /// <summary>The aircraft's side of its stand: taxi to it, or choose one.</summary>
    static Gizmo Stand(CompPhobosFlight flight, NamedArgument who)
    {
        VehiclePawn vehicle = flight.Vehicle;
        var command = new Command_Action
        {
            defaultLabel = "PhobosAircraftOrders_Stand".Translate(),
            defaultDesc = "PhobosAircraftOrders_StandDesc".Translate(who),
            icon = SystemIcons.For("Phobos/VehicleSystems/Stations/BayGoTo"),
            action = () => Find.WindowStack.Add(new FloatMenu(StandOptions(flight))),
        };
        if (!AircraftStands.On(vehicle.Map).Any()) command.Disable("PhobosAircraftOrders_NoStands".Translate().Resolve());
        return command;
    }

    static List<FloatMenuOption> StandOptions(CompPhobosFlight flight)
    {
        VehiclePawn vehicle = flight.Vehicle;
        var options = new List<FloatMenuOption>();
        CompPhobosAircraftStand? own = AircraftStands.Of(vehicle, vehicle.Map);
        if (own != null)
        {
            string go = "PhobosAircraftOrders_StandGo".Translate().Resolve();
            options.Add(flight.TaxiToStandRefusal(own) is { } why
                ? new FloatMenuOption("PhobosFlight_OptionRefused".Translate(go.Named("OPTION"), why.Named("WHY")).Resolve(), null)
                : new FloatMenuOption(go, () => Say(vehicle, flight.TaxiToStand(own))));
        }
        foreach (CompPhobosAircraftStand stand in AircraftStands.On(vehicle.Map).OrderBy(s => s.Cell.DistanceToSquared(vehicle.Position)))
        {
            if (stand == own) continue;
            CompPhobosAircraftStand captured = stand;
            string label = "PhobosAircraftOrders_StandChoice".Translate(Mathf.RoundToInt(stand.Cell.DistanceTo(vehicle.Position)).Named("CELLS"),
                (stand.Assigned?.LabelShort ?? "PhobosAircraftOrders_StandFree".Translate().Resolve()).Named("KEPT")).Resolve();
            options.Add(new FloatMenuOption(label, () => AircraftStands.Assign(captured, vehicle), MenuOptionPriority.Default,
                _ => TargetHighlighter.Highlight(captured.parent)));
        }
        if (own != null) options.Add(new FloatMenuOption("PhobosAircraftOrders_StandGiveUp".Translate().Resolve(), () => AircraftStands.Assign(own, null)));
        return options;
    }

    static void Say(VehiclePawn vehicle, string? refused)
    {
        if (refused != null) Messages.Message(refused, vehicle, MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>The stand's own button: which aircraft it is kept for.</summary>
    public static Gizmo StandAssign(CompPhobosAircraftStand stand) => new Command_Action
    {
        defaultLabel = "PhobosAircraftOrders_StandAssign".Translate(),
        defaultDesc = "PhobosAircraftOrders_StandAssignDesc".Translate(),
        icon = SystemIcons.For("Phobos/VehicleSystems/Stations/BayAssign"),
        action = () =>
        {
            var options = new List<FloatMenuOption>();
            foreach (VehiclePawn aircraft in AircraftStands.Candidates(stand.parent.Map))
            {
                VehiclePawn captured = aircraft;
                options.Add(new FloatMenuOption(captured.LabelShortCap, () => AircraftStands.Assign(stand, captured)));
            }
            if (stand.Assigned != null) options.Add(new FloatMenuOption("PhobosAircraftOrders_StandNobody".Translate().Resolve(), () => AircraftStands.Assign(stand, null)));
            if (options.Count == 0) options.Add(new FloatMenuOption("PhobosAircraftOrders_StandNoAircraft".Translate().Resolve(), null));
            Find.WindowStack.Add(new FloatMenu(options));
        },
    };
}

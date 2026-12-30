using System.Collections.Generic;
using System.Text;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Take off, and the ways it may be done (Framework 0.918.0; docs/development/vehicle-f35b.md, JT6). Pressed, the aircraft takes its usual way; a
/// right-click lists every way it has, each with its strip, about what fuel it burns, or why it will not do. Hovering over the button says the
/// same. Presentation only.
/// </summary>
public class Command_PhobosTakeOff : Command_Action
{
    readonly CompPhobosFlight flight;

    public Command_PhobosTakeOff(CompPhobosFlight flight) => this.flight = flight;

    static readonly StringBuilder text = new();

    /// <summary>Asked for only while the mouse is over the button, so the ways are not put into words every frame.</summary>
    public override string Desc
    {
        get
        {
            NamedArgument who = flight.Vehicle.LabelShort.Named("VEHICLE");
            string key = !flight.Props.canHover ? "PhobosFlight_TakeOffDescAeroplane"
                : flight.Props.prefersRoll ? "PhobosFlight_TakeOffDescRolls" : "PhobosFlight_TakeOffDesc";
            text.Clear();
            text.Append(key.Translate(who).Resolve());
            int ways = 0;
            foreach (TakeoffPlan plan in flight.WaysItHas())
            {
                text.Append(ways++ == 0 ? "\n\n" : "\n").Append(Line(flight, plan));
            }
            if (ways > 1) text.Append("\n\n").Append("PhobosFlight_TakeOffChoose".Translate().Resolve());
            Vehicles.VehiclePawn vehicle = flight.Vehicle;
            if (vehicle.Spawned && flight.PlanOf(TakeoffWay.StraightUp).Ready && HotExhaust.WarningAt(vehicle, vehicle.Map, vehicle.Position, vehicle.Rotation) is { } scorch)
                text.Append("\n\n").Append(scorch);
            return text.ToString();
        }
    }

    public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
    {
        get
        {
            foreach (TakeoffPlan plan in flight.WaysItHas())
            {
                TakeoffWay way = plan.Way;
                string label = Line(flight, plan);
                // The ways' own reasons are in the line; crew, fuel or a roof bar them all alike.
                string? refused = plan.Ready ? flight.TakeOffRefusal(way) : null;
                if (refused != null) label = "PhobosFlight_OptionRefused".Translate(label.Named("OPTION"), refused.Named("WHY")).Resolve();
                yield return new FloatMenuOption(label, plan.Ready && refused == null ? () => flight.TakeOff(way) : null);
            }
        }
    }

    static string Name(TakeoffWay way) => way switch
    {
        TakeoffWay.StraightUp => "PhobosFlight_WayStraightUp".Translate().Resolve(),
        TakeoffWay.ShortRoll => "PhobosFlight_WayShortRoll".Translate().Resolve(),
        _ => "PhobosFlight_WayRunwayRoll".Translate().Resolve(),
    };

    /// <summary>One way in one line: "Short roll: 16 cells, about 12 fuel", or what stands in its way.</summary>
    static string Line(CompPhobosFlight flight, in TakeoffPlan plan)
    {
        NamedArgument name = Name(plan.Way).Named("OPTION");
        if (flight.Bar(plan) is { } bar)
        {
            return plan.Answer.Can
                ? "PhobosFlight_WayStripBlocked".Translate(name, plan.Cells.Named("CELLS"), bar.Named("WHY")).Resolve()
                : "PhobosFlight_WayBarred".Translate(name, bar.Named("WHY")).Resolve();
        }
        NamedArgument fuel = flight.FuelToLeave(plan).ToString("0.#").Named("FUEL");
        if (plan.Way == TakeoffWay.StraightUp) return "PhobosFlight_WayUpReady".Translate(name, fuel).Resolve();
        return (plan.Afterburner ? "PhobosFlight_WayRollReadyBurning" : "PhobosFlight_WayRollReady").Translate(name, plan.Cells.Named("CELLS"), fuel).Resolve();
    }
}

/// <summary>The afterburner's two buttons (JT10), on the ground, over a map and between tiles; none on an aircraft without one.</summary>
public static class BurnerGizmos
{
    static Texture2D Icon(string name) => SystemIcons.For("Phobos/VehicleSystems/Flight/" + name);

    public static IEnumerable<Gizmo> For(CompPhobosFlight flight)
    {
        if (!flight.HasAfterburner) yield break;
        NamedArgument who = flight.Vehicle.LabelShort.Named("VEHICLE");
        yield return new Command_Toggle
        {
            defaultLabel = (flight.AfterburnerNever ? "PhobosFlight_AfterburnerNever" : "PhobosFlight_AfterburnerNeeded").Translate(),
            defaultDesc = "PhobosFlight_AfterburnerDesc".Translate(who),
            icon = Icon("Afterburner"),
            isActive = () => !flight.AfterburnerNever,
            toggleAction = flight.SwitchAfterburner,
        }.In(BarFamilyDefOf.PhobosBar_Switches, "flight.burner");
        if (!flight.CanDash) yield break;
        (float speed, float fuel) = flight.DashFigures();
        var dash = new Command_Toggle
        {
            defaultLabel = "PhobosFlight_Dash".Translate(),
            defaultDesc = "PhobosFlight_DashDesc".Translate(who, speed.ToString("0.0#").Named("SPEED"), fuel.ToString("0.0#").Named("FUEL")),
            icon = Icon("Dash"),
            isActive = () => flight.Dashing,
            toggleAction = () => flight.SetDash(!flight.Dashing),
        };
        if (flight.DashRefusal() is { } refused) dash.Disable(refused);
        yield return dash.In(BarFamilyDefOf.PhobosBar_Switches, "flight.dash");
    }
}

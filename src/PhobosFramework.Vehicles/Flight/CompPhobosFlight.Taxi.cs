using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using SmashTools;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>
/// Taxi to the start (Framework 0.893.0; docs/development/aircraft-orders.md, AO2): one that must roll to take off goes to the start of the nearest
/// clear strip long enough for it at its weight now, and stands facing down it. The whole map is looked over for a strip only when the button is
/// pressed; a look that found none is remembered for a while, so the button can say so.
/// </summary>
public partial class CompPhobosFlight
{
    /// <summary>How long a look that found no strip is believed, ticks: ground is cleared, and it may be lighter by then (authored).</summary>
    const int NoStripTicks = 1200;
    /// <summary>Strips tried for a way there before it gives up (authored): each is a path test.</summary>
    const int StripWaysTried = 12;

    // When a look last found no strip; a guide for the button, not saved.
    [Unsaved] int noStripTick = -NoStripTicks;

    /// <summary>Why it cannot taxi to the start of a strip now, or null. Cheap: the map is not looked over for it.</summary>
    public string? TaxiToStartRefusal() => StartRefusal(evenIfThere: false);

    /// <summary>The same; with <paramref name="evenIfThere"/>, standing lined up already is no bar.</summary>
    string? StartRefusal(bool evenIfThere)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (!v.Spawned || Airborne) return "PhobosFlight_RefuseNotOnGround".Translate(who).Resolve();
        if (GroundBusy) return "PhobosAircraftOrders_RefuseTurnBusy".Translate(who).Resolve();
        if (VehicleAutoDrive.CannotDrive(v) is { } cannot) return cannot;
        TakeoffPlan plan = LikedPlan;
        if (!plan.Answer.Can) return Refusal(plan.Answer);
        if (plan.Way == TakeoffWay.StraightUp) return "PhobosAircraftOrders_RefuseStartStraight".Translate(who).Resolve();
        if (plan.StripWhy == null) return evenIfThere ? null : "PhobosAircraftOrders_RefuseStartThere".Translate(who).Resolve();
        return NoStripLately ? NoStrip(plan.Cells) : null;
    }

    /// <summary>Whether a look over the map lately found no strip for it.</summary>
    bool NoStripLately => Find.TickManager.TicksGame - noStripTick < NoStripTicks;

    string NoStrip(int cells) => "PhobosAircraftOrders_RefuseStartNone".Translate(Vehicle.LabelShort.Named("VEHICLE"), cells.Named("CELLS")).Resolve();

    /// <summary>The player's Taxi to the start.</summary>
    public void TaxiToStart()
    {
        if ((TaxiToStartRefusal() ?? BeginTaxiToStart()) is { } why) Messages.Message(why, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>Looks the map over for the nearest strip and sets off for its start. Returns why not, or null when it is on its way.</summary>
    string? BeginTaxiToStart()
    {
        TakeoffAnswer answer = LikedPlan.Answer;
        // Framework 0.918.0 (JT10): a strip long enough without the afterburner first, then one that asks it.
        (IntVec3 Cell, Rot4 Rot)? found = NearestStart(answer.Cells);
        if (found == null && answer.AfterburnerCells > 0) found = NearestStart(answer.AfterburnerCells);
        if (found is { } start) return BeginTaxi(TaxiFor.Start, start.Cell, start.Rot);
        noStripTick = Find.TickManager.TicksGame;
        return NoStrip(answer.AfterburnerCells > 0 ? answer.AfterburnerCells : answer.Cells);
    }

    /// <summary>The start of the nearest clear strip it can drive to and stand at, its own heading first between two as near; null when there is none.</summary>
    (IntVec3 Cell, Rot4 Rot)? NearestStart(int cells)
    {
        VehiclePawn v = Vehicle;
        int tried = 0;
        foreach ((IntVec3 start, Rot4 rot) in FlightRules.StripsNear(v, v.Position, cells, Props.needsBuiltFloor, byEnd: false, v.Rotation))
        {
            if (start == v.Position || v.CanReachVehicle(start, PathEndMode.OnCell, Danger.Deadly)) return (start, rot);
            if (++tried >= StripWaysTried) return null;
        }
        return null;
    }

    /// <summary>At the start and square to it: it says whether the strip still lies clear ahead, or sets out on the mission it taxied for.</summary>
    void LinedUp(VehiclePawn v)
    {
        TakeoffPlan plan = LikedPlan;
        bool clear = plan.Ready;
        int cells = plan.Cells;
        if (!MissionWaits) Messages.Message((clear ? "PhobosAircraftOrders_MsgLinedUp" : "PhobosAircraftOrders_MsgLinedUpBlocked").Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v,
            clear ? MessageTypeDefOf.SilentInput : MessageTypeDefOf.CautionInput, historical: false);
        string variant = clear ? "clear" : "blocked";
        if (Seen.Wants("aircraft.taxi-start", v, variant))
            Seen.Note("aircraft.taxi-start", v, variant: variant, values: new List<KeyValuePair<string, double>> { new("cells", cells) });
        SetOutFromStart(v);
    }
}

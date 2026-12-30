using System;
using System.Text;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Guided things let go from wherever she flies, as the placer lays them (Framework 0.1013.0; GS37): a press on each target and nothing to point. Presentation
/// only: it hands its targets to one order of the flight.
/// </summary>
public sealed class PlacedCircleRelease : PlacedPass
{
    readonly string weaponKey;

    public PlacedCircleRelease(CompPhobosFlight flight, string weaponKey) : base(flight) => this.weaponKey = weaponKey;

    RunStore? Weapon => AttackRunWeapons.Find(Flight, weaponKey) as RunStore;

    public override bool Ready => Weapon is { } weapon && Flight.CircleRefusal(weapon) == null;
    public override int TargetsMost => Weapon is { } weapon ? Math.Max(1, Flight.CircleRoom(weapon)) : 0;

    public override double SoonestHeading(IntVec3 cell, RunAims aims) => Flight.Pose.Heading;

    public override PassLayout? Lay(IntVec3 cell, double heading, RunAims aims)
    {
        if (Weapon is not { } weapon) return null;
        if (aims.Targets.Count > 0) return RunLayout.LayFromCircle(Flight, weapon, aims);
        // What lies under the mouse, before anything is marked.
        RunAims marked = aims.Copy();
        marked.Targets.Add(PassTargeter.TargetAt(Flight.Vehicle.Map, cell) is { } thing ? new LocalTargetInfo(thing) : new LocalTargetInfo(cell));
        return RunLayout.LayFromCircle(Flight, weapon, marked);
    }

    public override void Draw(PassLayout layout, Map map) => AttackRunDrawing.FromHere((RunLayout)layout, Flight, map);

    public override void Word(PassLayout layout)
    {
    }

    public override double WayTo(PassLayout layout) => 0;

    public override bool Order(PassLayout layout, RunAims aims, VehiclePawn? ahead)
    {
        if (Weapon is not { } weapon) return false;
        if (aims.Targets.Count == 0)
        {
            aims = aims.Copy();
            foreach (StoreLanding landing in ((RunLayout)layout).Landings) aims.Targets.Add(landing.Target);
        }
        return aims.Targets.Count > 0 && Flight.OrderFromCircle(weapon, aims);
    }

    public override string Label(PassLayout layout, RunAims aims, int aircraft)
    {
        if (Weapon is not { } weapon) return "";
        var now = (RunLayout)layout;
        NamedArgument units = now.Kind.unitsLabel.Named("UNITS");
        var text = new StringBuilder();
        text.AppendLine("PhobosCircle_PlacerTitle".Translate(weapon.Label.CapitalizeFirst().Named("WEAPON")).Resolve());
        text.AppendLine("PhobosCircle_PlacerParts".Translate(now.Kind.circleReachCells.ToString("0").Named("REACH")).Resolve());
        if (now.Walls.Count + now.Roofs.Count > 0)
            text.AppendLine("PhobosAttackRun_PlacerStoppedStores".Translate(now.Walls.Count.Named("WALLS"), now.Roofs.Count.Named("ROOFS")).Resolve());
        text.AppendLine("PhobosAttackRun_PlacerTargets".Translate(Math.Max(1, aims.Targets.Count).Named("COUNT"), TargetsMost.Named("MOST")).Resolve());
        if (now.Friends.Count > 0) text.AppendLine("PhobosAttackRun_PlacerFriends".Translate(now.Friends.Count.Named("COUNT")).Resolve());
        if (now.Notice != null) text.AppendLine(now.Notice);
        if (now.Warning != null) text.AppendLine(now.Warning);
        if (now.Refusal != null) text.AppendLine("PhobosAttackRun_PlacerRefused".Translate(now.Refusal.Named("WHY")).Resolve());
        else if (now.Landings.Count > 0)
        {
            FlightPose from = Flight.Pose, to = now.Landings[0].At;
            double cells = Math.Sqrt((to.X - from.X) * (to.X - from.X) + (to.Z - from.Z) * (to.Z - from.Z));
            text.AppendLine("PhobosCircle_PlacerWhole".Translate(now.Landings.Count.Named("COUNT"), units, now.Friends.Count.Named("FRIENDS"), Mathf.RoundToInt((float)cells).Named("CELLS"),
                Mathf.CeilToInt((float)Flight.FlySeconds(now.Kind, cells)).Named("SECONDS")).Resolve());
        }
        text.Append("PhobosCircle_PlacerKeys".Translate().Resolve());
        return text.ToString();
    }
}

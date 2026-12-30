using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>The buttons of an aircraft whose radar can jam another (Framework 0.943.0; JS17): which one, and stop. <see cref="AimedJamming"/> decides.</summary>
public static class RadarJamButtons
{
    const string JamIcon = "Phobos/VehicleSystems/Flight/RadarJam", StopIcon = "Phobos/VehicleSystems/Flight/RadarJamStop";

    public static IEnumerable<Gizmo> For(VehiclePawn vehicle)
    {
        if (!AimedJamming.Offered(vehicle)) yield break;
        string? jamming = AimedJamming.WhatFor(vehicle);
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadarJam_Label".Translate(),
            defaultDesc = "PhobosRadarJam_Desc".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve() + (jamming == null ? "" : "\n\n" + jamming),
            icon = SystemIcons.For(JamIcon),
            action = () => Find.WindowStack.Add(new FloatMenu(Choices(vehicle))),
        }.In(BarFamilyDefOf.PhobosBar_Radio, "radar.jam");
        if (jamming == null) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadarJam_StopLabel".Translate(),
            defaultDesc = "PhobosRadarJam_StopDesc".Translate(vehicle.LabelShort.Named("VEHICLE")),
            icon = SystemIcons.For(StopIcon),
            action = () => AimedJamming.Stop(vehicle),
        };
    }

    /// <summary>Every radar the player knows of, those it can jam first with what that does, the rest greyed with why not.</summary>
    static List<FloatMenuOption> Choices(VehiclePawn vehicle)
    {
        var can = new List<FloatMenuOption>();
        var cannot = new List<FloatMenuOption>();
        foreach (RadarJamTarget target in AimedJamming.Known(vehicle))
        {
            RadarJamTarget picked = target;
            if (AimedJamming.WhyNot(vehicle, target) is { } why)
                cannot.Add(new FloatMenuOption("PhobosRadarJam_Cannot".Translate(target.Says.Named("WHAT"), why.Named("WHY")).Resolve(), null));
            else
                can.Add(new FloatMenuOption("PhobosRadarJam_Can".Translate(target.Says.Named("WHAT"), AimedJamming.Does(vehicle, target).Named("DOES")).Resolve(), () => AimedJamming.Start(vehicle, picked)));
        }
        List<FloatMenuOption> choices = can.Concat(cannot).ToList();
        if (choices.Count == 0) choices.Add(new FloatMenuOption("PhobosRadarJam_NoneKnown".Translate().Resolve(), null));
        return choices;
    }
}

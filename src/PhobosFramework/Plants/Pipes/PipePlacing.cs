using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// What is drawn while pipes are placed: the pipes under floors. A machine shows nothing of where it joins (Framework 0.760.0, the owner's direction of
/// 17 Dec 2026): its whole underside is laid with its pipe, so a pipe beside it anywhere joins it, as the game's own conduits do.
/// </summary>
public static class PipeMarks
{
    /// <summary>A pipe under the floor, drawn over it.</summary>
    public static void DrawHidden(Building_PhobosGasPipe pipe) =>
        Graphics.DrawMesh(MeshPool.plane10, pipe.Position.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays), Quaternion.identity, pipe.Graphic.MatSingleFor(pipe), 0);
}

/// <summary>
/// Where a pipe may go, gas, liquid or heated by its class: not on another of its kind, never where it would join two goods, and never where it would bring a holder a
/// good its plant cannot hold. A pipe of the other kind may lie on the same cell: the two never join.
/// </summary>
public class PlaceWorker_PhobosGasPipe : PlaceWorker
{
    static PipeKind KindOf(BuildableDef def)
    {
        Type? type = (def as ThingDef)?.thingClass;
        return typeof(Building_PhobosHeatedPipe).IsAssignableFrom(type) ? PipeKind.Heated : typeof(Building_PhobosLiquidPipe).IsAssignableFrom(type) ? PipeKind.Liquid : PipeKind.Gas;
    }

    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        MapComponent_PhobosPipes pipes = MapComponent_PhobosPipes.For(map, KindOf(checkingDef));
        bool valve = typeof(Building_PhobosGasValve).IsAssignableFrom((checkingDef as ThingDef)?.thingClass);
        return pipes.HasPipe(loc) ? false : pipes.MayLay(loc, valve ? rot : null);
    }

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null) =>
        MapComponent_PhobosPipes.For(Find.CurrentMap, KindOf(def)).DrawWhilePlacing();
}

/// <summary>On a machine with ports: shows the hidden pipes while it is placed, and refuses a place where its edges would meet a pipe with another good.</summary>
public class PlaceWorker_PhobosPlantPorts : PlaceWorker
{
    static PhobosPlantDef? PlantOf(BuildableDef def) => (def as ThingDef)?.GetCompProperties<CompProperties_PhobosPlant>()?.plant;

    static IEnumerable<PipeKind> KindsOf(PhobosPlantDef plant) => plant.ports.Select(port => port.Kind).Distinct();

    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        if (PlantOf(checkingDef) is not { } plant) return AcceptanceReport.WasAccepted;
        foreach (PipeKind kind in KindsOf(plant))
        {
            AcceptanceReport report = MapComponent_PhobosPipes.For(map, kind).MayPlace((ThingDef)checkingDef, plant, loc, rot);
            if (!report.Accepted) return report;
        }
        return AcceptanceReport.WasAccepted;
    }

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        if (PlantOf(def) is not { } plant) return;
        foreach (PipeKind kind in KindsOf(plant)) MapComponent_PhobosPipes.For(Find.CurrentMap, kind).DrawWhilePlacing();
    }
}

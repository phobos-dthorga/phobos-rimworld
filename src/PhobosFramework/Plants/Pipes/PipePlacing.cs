using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>The marks that show a machine's ports, in their gas's colour, with an arrow the way the gas goes.</summary>
[StaticConstructorOnStartup]
public static class PipeMarks
{
    const float Size = 0.62f;

    static readonly Texture2D Arrow = ContentFinder<Texture2D>.Get("Phobos/Plants/Port", reportFailure: false) ?? BaseContent.BadTex;

    public static void Draw(PlantPort port, IntVec3 middle, Rot4 rotation)
    {
        Rot4 side = port.Side(rotation);
        Vector3 at = (port.At(middle, rotation) + side.FacingCell).ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays);
        // Towards the machine where it takes, away where it gives.
        float turn = side.AsAngle + (port.role == PortRole.Takes ? 180f : 0f);
        Material material = MaterialPool.MatFrom(Arrow, ShaderDatabase.MetaOverlay, port.gas?.colour ?? Color.white);
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, Quaternion.AngleAxis(turn, Vector3.up), new Vector3(Size, 1f, Size)), material, 0);
    }

    /// <summary>A pipe under the floor, drawn over it.</summary>
    public static void DrawHidden(Building_PhobosGasPipe pipe) =>
        Graphics.DrawMesh(MeshPool.plane10, pipe.Position.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays), Quaternion.identity, pipe.Graphic.MatSingleFor(pipe), 0);

    internal static AcceptanceReport Report((PhobosGasDef one, PhobosGasDef other)? clash) =>
        clash is { } found ? new AcceptanceReport("PhobosPipe_WouldJoin".Translate(found.one.label.Named("ONE"), found.other.label.Named("OTHER"))) : AcceptanceReport.WasAccepted;
}

/// <summary>Where a gas pipe may go: not on another, and never where it would join two gases.</summary>
public class PlaceWorker_PhobosGasPipe : PlaceWorker
{
    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        MapComponent_PhobosGasPipes pipes = map.GetComponent<MapComponent_PhobosGasPipes>();
        return pipes.HasPipe(loc) ? false : PipeMarks.Report(pipes.ClashAt(loc));
    }

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null) =>
        Find.CurrentMap.GetComponent<MapComponent_PhobosGasPipes>().DrawWhilePlacing();
}

/// <summary>On a machine with ports: shows them while it is placed, and refuses a place where one would meet a pipe with another gas.</summary>
public class PlaceWorker_PhobosPlantPorts : PlaceWorker
{
    static IReadOnlyList<PlantPort> PortsOf(BuildableDef def) =>
        (def as ThingDef)?.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.ports ?? (IReadOnlyList<PlantPort>)System.Array.Empty<PlantPort>();

    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null) =>
        PipeMarks.Report(map.GetComponent<MapComponent_PhobosGasPipes>().ClashAt(PortsOf(checkingDef), loc, rot));

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        Find.CurrentMap.GetComponent<MapComponent_PhobosGasPipes>().DrawWhilePlacing();
        foreach (PlantPort port in PortsOf(def)) PipeMarks.Draw(port, center, rot);
    }
}

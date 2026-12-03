using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>The marks that show a machine's ports, in their gas's colour, with an arrow the way the gas goes.</summary>
[StaticConstructorOnStartup]
public static class PipeMarks
{
    const float Size = 0.62f;

    static readonly Texture2D Arrow = ContentFinder<Texture2D>.Get("Phobos/Plants/Port", reportFailure: false) ?? BaseContent.BadTex;

    public static void Draw(PlantPort port, IntVec3 middle, Rot4 rotation, PhobosGasDef? gas)
    {
        Rot4 side = port.Side(rotation);
        Vector3 at = (port.At(middle, rotation) + side.FacingCell).ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays);
        // Towards the machine where it takes, away where it gives.
        float turn = side.AsAngle + (port.role == PortRole.Takes ? 180f : 0f);
        Material material = MaterialPool.MatFrom(Arrow, ShaderDatabase.MetaOverlay, gas?.colour ?? Color.white);
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, Quaternion.AngleAxis(turn, Vector3.up), new Vector3(Size, 1f, Size)), material, 0);
    }

    // ---- The leg from a painted flange to the pipe ----

    /// <summary>How wide the leg's pictures are, cells: the pipe's own width on the ground, with its outline.</summary>
    const float LegWidth = 28f / 96f, JointWidth = 34f / 96f;
    static readonly Texture2D Leg = ContentFinder<Texture2D>.Get("Phobos/Plants/PipeLeg", reportFailure: false) ?? BaseContent.BadTex;
    static readonly Texture2D Joint = ContentFinder<Texture2D>.Get("Phobos/Plants/PipeJoint", reportFailure: false) ?? BaseContent.BadTex;

    /// <summary>Prints the pipe from a machine's painted flange to the middle of the pipe's cell: straight out, then along. A pipe under the floor is met by one that goes down.</summary>
    public static void PrintLeg(SectionLayer layer, PlantPort port, Thing machine, Building_PhobosGasPipe pipe)
    {
        float turn = machine.Rotation.AsAngle;
        Vector3 from = machine.TrueCenter() + Quaternion.AngleAxis(turn, Vector3.up) * new Vector3(port.flange.x, 0f, port.flange.y), to = pipe.TrueCenter();
        // Under the pipe's own joint, so that it lies over the leg's end.
        from.y = to.y = AltitudeLayer.Conduits.AltitudeFor() - 0.01f;
        Vector3 corner = port.Side(machine.Rotation).IsHorizontal ? new Vector3(to.x, to.y, from.z) : new Vector3(from.x, to.y, to.z);
        Color colour = pipe.Gas?.colour ?? port.gas?.colour ?? Color.white;
        Material leg = MaterialPool.MatFrom(Leg, ShaderDatabase.Transparent, colour), joint = MaterialPool.MatFrom(Joint, ShaderDatabase.Transparent, colour);
        Length(layer, leg, from, corner);
        if (!pipe.UnderFloor) Length(layer, leg, corner, to);
        Printer_Plane.PrintPlane(layer, corner + new Vector3(0f, 0.004f, 0f), new Vector2(JointWidth, JointWidth), joint);
    }

    static void Length(SectionLayer layer, Material material, Vector3 from, Vector3 to)
    {
        Vector3 along = to - from;
        if (along.sqrMagnitude < 0.0004f) return;
        bool across = Mathf.Abs(along.x) > Mathf.Abs(along.z);
        Printer_Plane.PrintPlane(layer, (from + to) / 2f, new Vector2(along.magnitude, LegWidth), material, across ? 0f : -90f);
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
        bool valve = typeof(Building_PhobosGasValve).IsAssignableFrom((checkingDef as ThingDef)?.thingClass);
        return pipes.HasPipe(loc) ? false : PipeMarks.Report(pipes.ClashAt(loc, valve ? rot : null));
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
        foreach (PlantPort port in PortsOf(def)) PipeMarks.Draw(port, center, rot, port.gas);
    }
}

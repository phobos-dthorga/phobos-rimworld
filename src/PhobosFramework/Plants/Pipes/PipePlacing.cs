using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>The marks that show a machine's ports, in their good's colour, with an arrow the way the good goes.</summary>
[StaticConstructorOnStartup]
public static class PipeMarks
{
    const float Size = 0.62f;

    static readonly Texture2D Arrow = KitIcons.Get("Phobos/Plants/Port");

    public static void Draw(PlantPort port, IntVec3 middle, Rot4 rotation, PhobosPipedDef? good)
    {
        Rot4 side = port.Side(rotation);
        Vector3 at = (port.At(middle, rotation) + side.FacingCell).ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays);
        // Towards the machine where it takes, away where it gives.
        float turn = side.AsAngle + (port.role == PortRole.Takes ? 180f : 0f);
        Material material = MaterialPool.MatFrom(Arrow, ShaderDatabase.MetaOverlay, good?.colour ?? Color.white);
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, Quaternion.AngleAxis(turn, Vector3.up), new Vector3(Size, 1f, Size)), material, 0);
    }

    // ---- The leg from a painted flange to the pipe ----

    /// <summary>How wide the leg's pictures are, cells: each pipe's own width on the ground, with its outline (scripts/art/draw_gas_pipe.py).</summary>
    const float GasLegWidth = 28f / 96f, GasJointWidth = 34f / 96f, LiquidLegWidth = 38f / 96f, LiquidJointWidth = 46f / 96f;
    static readonly Texture2D GasLeg = KitIcons.Get("Phobos/Plants/PipeLeg");
    static readonly Texture2D GasJoint = KitIcons.Get("Phobos/Plants/PipeJoint");
    static readonly Texture2D LiquidLeg = KitIcons.Get("Phobos/Plants/LiquidPipeLeg");
    static readonly Texture2D LiquidJoint = KitIcons.Get("Phobos/Plants/LiquidPipeJoint");
    /// <summary>The heated pipe's (Framework 0.758.0, TF8): as wide as the liquid pipe, in its lagging.</summary>
    static readonly Texture2D HeatedLeg = KitIcons.Get("Phobos/Plants/HeatedPipeLeg");
    static readonly Texture2D HeatedJoint = KitIcons.Get("Phobos/Plants/HeatedPipeJoint");

    /// <summary>Prints the pipe from a machine's painted flange to the middle of the pipe's cell: straight out, then along. A pipe under the floor is met by one that goes down.</summary>
    public static void PrintLeg(SectionLayer layer, PlantPort port, Thing machine, Building_PhobosGasPipe pipe)
    {
        bool liquid = pipe.Kind != PipeKind.Gas;
        float legWidth = liquid ? LiquidLegWidth : GasLegWidth, jointWidth = liquid ? LiquidJointWidth : GasJointWidth;
        (Texture2D legPicture, Texture2D jointPicture) = pipe.Kind switch
        {
            PipeKind.Heated => (HeatedLeg, HeatedJoint),
            PipeKind.Liquid => (LiquidLeg, LiquidJoint),
            _ => (GasLeg, GasJoint),
        };
        float turn = machine.Rotation.AsAngle;
        Vector3 from = machine.TrueCenter() + Quaternion.AngleAxis(turn, Vector3.up) * new Vector3(port.flange.x, 0f, port.flange.y), to = pipe.TrueCenter();
        // Under the pipe's own joint, so that it lies over the leg's end.
        from.y = to.y = AltitudeLayer.Conduits.AltitudeFor() - 0.01f;
        Vector3 corner = port.Side(machine.Rotation).IsHorizontal ? new Vector3(to.x, to.y, from.z) : new Vector3(from.x, to.y, to.z);
        Color colour = pipe.Carried?.colour ?? port.Good?.colour ?? Color.white;
        Material leg = MaterialPool.MatFrom(legPicture, ShaderDatabase.Transparent, colour), joint = MaterialPool.MatFrom(jointPicture, ShaderDatabase.Transparent, colour);
        Length(layer, leg, from, corner, legWidth);
        if (!pipe.UnderFloor) Length(layer, leg, corner, to, legWidth);
        Printer_Plane.PrintPlane(layer, corner + new Vector3(0f, 0.004f, 0f), new Vector2(jointWidth, jointWidth), joint);
    }

    static void Length(SectionLayer layer, Material material, Vector3 from, Vector3 to, float width)
    {
        Vector3 along = to - from;
        if (along.sqrMagnitude < 0.0004f) return;
        bool across = Mathf.Abs(along.x) > Mathf.Abs(along.z);
        Printer_Plane.PrintPlane(layer, (from + to) / 2f, new Vector2(along.magnitude, width), material, across ? 0f : -90f);
    }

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

/// <summary>On a machine with ports: shows them while it is placed, and refuses a place where one would meet a pipe with another good.</summary>
public class PlaceWorker_PhobosPlantPorts : PlaceWorker
{
    static PhobosPlantDef? PlantOf(BuildableDef def) => (def as ThingDef)?.GetCompProperties<CompProperties_PhobosPlant>()?.plant;

    static IEnumerable<PipeKind> KindsOf(PhobosPlantDef plant) => plant.ports.Select(port => port.Kind).Distinct();

    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        if (PlantOf(checkingDef) is not { } plant) return AcceptanceReport.WasAccepted;
        foreach (PipeKind kind in KindsOf(plant))
        {
            AcceptanceReport report = MapComponent_PhobosPipes.For(map, kind).MayPlace(plant, loc, rot);
            if (!report.Accepted) return report;
        }
        return AcceptanceReport.WasAccepted;
    }

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        if (PlantOf(def) is not { } plant) return;
        foreach (PipeKind kind in KindsOf(plant)) MapComponent_PhobosPipes.For(Find.CurrentMap, kind).DrawWhilePlacing();
        foreach (PlantPort port in plant.ports) PipeMarks.Draw(port, center, rot, port.Good);
    }
}

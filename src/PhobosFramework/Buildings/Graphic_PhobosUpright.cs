using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Buildings;

/// <summary>
/// A picture drawn standing up, seen from the front (a chalkboard in its case, a sign), for a building that turns (Framework 0.661.2, the owner's
/// answer "Make all fifteen turn" of 13 Dec 2026). Facing east or west it is turned a quarter, lying on its side with its top to the side it faces;
/// facing south it is drawn as facing north, upright, so it is never upside down (agent's choice, as the QSL wall since Radio Framework 0.113.1).
/// Its <c>drawOffset</c> is written for north and turns with it. Use it as a <c>graphicClass</c> in place of <c>Graphic_Single</c> until the thing
/// has a picture drawn from the side, then move to <c>Graphic_Multi</c>; an upgrade look with <c>turns</c> follows it through
/// <see cref="ShownFor"/>.
/// </summary>
public class Graphic_PhobosUpright : Graphic_Single
{
    /// <summary>The way the picture is drawn for a facing: south is drawn as north.</summary>
    public static Rot4 Shown(Rot4 rot) => rot == Rot4.South ? Rot4.North : rot;

    /// <summary>The way a thing's picture is drawn: its own facing, or for an upright picture the way <see cref="Shown"/> gives.</summary>
    public static Rot4 ShownFor(Thing thing) => thing.Graphic is Graphic_PhobosUpright ? Shown(thing.Rotation) : thing.Rotation;

    Vector3 Offset(Rot4 shown) => (data?.drawOffset ?? Vector3.zero).RotatedBy(shown.AsAngle);

    public override void Print(SectionLayer layer, Thing thing, float extraRotation)
    {
        Rot4 shown = Shown(thing.Rotation);
        Printer_Plane.PrintPlane(layer, thing.TrueCenter() + Offset(shown), drawSize, MatAt(shown, thing), shown.AsAngle + extraRotation);
    }

    public override void DrawWorker(Vector3 loc, Rot4 rot, ThingDef thingDef, Thing thing, float extraRotation)
    {
        Rot4 shown = Shown(rot);
        Quaternion quat = QuatFromRot(shown);
        if (extraRotation != 0f) quat *= Quaternion.Euler(Vector3.up * extraRotation);
        DrawMeshInt(MeshAt(shown), loc + Offset(shown), quat, MatAt(shown, thing));
    }

    /// <summary>Stays upright when coloured (a blueprint, a ghost, a stuff colour): the game's single picture would come back as a plain one.</summary>
    public override Graphic GetColoredVersion(Shader newShader, Color newColor, Color newColorTwo) =>
        GraphicDatabase.Get<Graphic_PhobosUpright>(path, newShader, drawSize, newColor, newColorTwo, data);
}

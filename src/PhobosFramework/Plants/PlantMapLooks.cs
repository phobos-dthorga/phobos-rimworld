using System;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// Draws what a plant shows on the map (Framework 0.432.0; docs/development/building-systems.md, BS11), from its <see cref="PlantMapSpec"/> and what its vessels hold now.
/// Looks only: nothing in play reads it and nothing is saved. Drawn with the building, so a machine nobody is looking at costs nothing.
/// </summary>
public sealed class PlantMapLooks
{
    /// <summary>How far under the building's own picture a thing seen through its window lies.</summary>
    const float Behind = -0.02f;
    static readonly Color EmptyGauge = new(0.09f, 0.1f, 0.11f);

    readonly CompPhobosPlant comp;
    readonly PlantMapSpec spec;
    /// <summary>A pixel of the picture in cells, and where the picture's middle lies from the building's.</summary>
    readonly Vector2 pixel;
    readonly Vector3 off;

    public PlantMapLooks(CompPhobosPlant comp, PlantMapSpec spec)
    {
        this.comp = comp;
        this.spec = spec;
        GraphicData drawn = comp.parent.def.graphicData;
        pixel = new Vector2(drawn.drawSize.x / (float)spec.width, drawn.drawSize.y / (float)spec.height);
        off = drawn.drawOffset;
    }

    public void Draw(PlantRun run)
    {
        foreach (MapLook look in spec.looks)
        {
            switch (look.kind)
            {
                case MapLookKind.Gauge:
                    Gauge(look, run.VesselOf(look.vessel));
                    break;
            }
        }
    }

    void Gauge(MapLook look, ProcessVessel vessel)
    {
        Vector3 at = Middle(look.box, Behind);
        var size = new Vector2((float)look.box.w * pixel.x, (float)look.box.h * pixel.y);
        Bar(at, size, EmptyGauge);
        float full = Math.Clamp((float)PlantReading.Full(vessel), 0f, 1f);
        if (full <= 0f || PhobosGasDef.Of(vessel) is not { } gas) return;
        at += new Vector3((full - 1f) * size.x / 2f, 0.005f, 0f);
        Bar(at, new Vector2(size.x * full, size.y), gas.colour);
    }

    static void Bar(Vector3 at, Vector2 size, Color colour) =>
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, Quaternion.identity, new Vector3(size.x, 1f, size.y)), SolidColorMaterials.SimpleSolidColorMaterial(colour), 0);

    /// <summary>Where the middle of a box of the picture lies on the map.</summary>
    Vector3 Middle(ViewBox box, float above) => comp.parent.DrawPos + off + new Vector3(
        (float)(box.x + box.w / 2 - spec.width / 2) * pixel.x, above, (float)(spec.height / 2 - box.y - box.h / 2) * pixel.y);
}

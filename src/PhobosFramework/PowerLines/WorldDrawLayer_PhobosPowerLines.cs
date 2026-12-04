using System.Collections;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>Power lines' pictures (Framework 0.455.0), each with a plain one of the game's behind it.</summary>
[StaticConstructorOnStartup]
public static class LineTextures
{
    public static readonly Texture2D Window = Get("PowerLines") ?? BaseContent.WhiteTex;
    public static readonly Texture2D Plan = Get("PlanPowerLine") ?? Window;
    public static readonly Texture2D Lay = Get("LayPowerLine") ?? Window;
    public static readonly Texture2D Mend = Get("MendPowerLine") ?? Window;
    public static readonly Texture2D Tend = Get("TendPowerLine") ?? Window;
    public static readonly Texture2D TakeDown = Get("TakeDownPowerLine") ?? Window;
    public static readonly Texture2D Stop = Get("StopPowerLine") ?? Window;
    public static readonly Texture2D Contract = Get("PowerContract") ?? Window;
    public static readonly Texture2D Collect = Get("PowerSilver") ?? Contract;
    public static readonly Texture2D Mode = Get("TransformerMode") ?? Window;
    public static readonly Texture2D Amount = Get("TransformerWatts") ?? Window;
    public static readonly Texture2D HomeFirst = Get("TransformerHomeFirst") ?? Window;

    public static readonly Texture2D Found = Get("FoundPowerStation") ?? Window;
    public static readonly Texture2D HandOver = Get("PowerStationHandOver") ?? Lay;
    public static readonly Texture2D Service = Get("PowerStationService") ?? Tend;
    public static readonly Texture2D GiveUp = Get("PowerStationGiveUp") ?? Stop;

    const string Wire = "Phobos/Framework/World/PowerLine", WirePlanned = "Phobos/Framework/World/PowerLinePlanned";

    public static readonly Material Standing = Make(Wire, new Color(0.93f, 0.90f, 0.78f, 0.95f));
    public static readonly Material Fallen = Make(Wire, new Color(1f, 0.36f, 0.30f, 1f));
    public static readonly Material Leaving = Make(Wire, new Color(0.98f, 0.66f, 0.25f, 0.95f));
    public static readonly Material Planned = Make(WirePlanned, new Color(0.55f, 0.82f, 1f, 0.9f));
    /// <summary>The route under the mouse while a line is being planned.</summary>
    public static readonly Material Choosing = MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, new Color(0.55f, 0.82f, 1f, 0.9f), WorldMaterials.DynamicObjectRenderQueue);

    static Texture2D? Get(string name) => ContentFinder<Texture2D>.Get("Phobos/Framework/UI/PowerLines/" + name, reportFailure: false);

    static Material Make(string path, Color colour) => MaterialPool.MatFrom(path, ShaderDatabase.WorldOverlayTransparent, colour, WorldMaterials.WorldObjectRenderQueue - 10);

    /// <summary>How a stretch is drawn.</summary>
    public static Material For(PowerSpan span) => !span.built ? Planned : span.down ? Fallen : span.takeDown ? Leaving : Standing;
}

/// <summary>
/// The lines on the world map (Framework 0.455.0; RP12): a wire with three poles from each tile to the next, in one mesh. Planned ones are dashed and blue, fallen ones red, and those asked to be taken down
/// orange.
/// <para>Cost: the mesh is made again only when a stretch changes; after that one draw for each colour in use.</para>
/// </summary>
public class WorldDrawLayer_PhobosPowerLines : WorldDrawLayer
{
    /// <summary>How wide the strip is beside its length, and how high above the ground it lies, over the roads.</summary>
    const float WideAs = 0.25f, Lift = 0.04f;

    public override bool VisibleWhenLayerNotSelected => false;

    public override bool VisibleInBackground => false;

    public override IEnumerable Regenerate()
    {
        foreach (object item in base.Regenerate()) yield return item;
        if (WorldComponent_PhobosPowerLines.Current is not { } lines) yield break;
        foreach (PowerSpan span in lines.Spans)
            if (span.a.Layer == planetLayer) Strip(GetSubMesh(LineTextures.For(span)), planetLayer.GetTileCenter(span.a), planetLayer.GetTileCenter(span.b));
        FinalizeMesh(MeshParts.All);
    }

    static void Strip(LayerSubMesh mesh, Vector3 from, Vector3 to)
    {
        Vector3 up = (from + to).normalized, along = to - from, side = Vector3.Cross(up, along).normalized * (along.magnitude * WideAs * 0.5f), lift = up * Lift;
        int first = mesh.verts.Count;
        mesh.verts.Add(from - side + lift);
        mesh.verts.Add(from + side + lift);
        mesh.verts.Add(to + side + lift);
        mesh.verts.Add(to - side + lift);
        mesh.uvs.Add(new Vector3(0f, 0f));
        mesh.uvs.Add(new Vector3(0f, 1f));
        mesh.uvs.Add(new Vector3(1f, 1f));
        mesh.uvs.Add(new Vector3(1f, 0f));
        // Seen from either side: which way round the corners go depends on the line's direction, and it costs nothing.
        foreach (int corner in new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 }) mesh.tris.Add(first + corner);
    }
}

/// <summary>Draws the lines on every kind of ground, and puts the buttons on caravans and homes. Once, at start-up.</summary>
[StaticConstructorOnStartup]
public static class PowerLineStartup
{
    static PowerLineStartup()
    {
        foreach (PlanetLayerDef layer in DefDatabase<PlanetLayerDef>.AllDefsListForReading)
            if (!layer.isSpace && layer.worldDrawLayers != null && !layer.worldDrawLayers.Contains(typeof(WorldDrawLayer_PhobosPowerLines))) layer.worldDrawLayers.Add(typeof(WorldDrawLayer_PhobosPowerLines));
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
            if (def.worldObjectClass != null && (typeof(Caravan).IsAssignableFrom(def.worldObjectClass) || typeof(Settlement).IsAssignableFrom(def.worldObjectClass))
                && !def.comps.Exists(static comp => comp is WorldObjectCompProperties_PhobosPowerLines))
                def.comps.Add(new WorldObjectCompProperties_PhobosPowerLines());
    }
}

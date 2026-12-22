using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>
/// Every line on the world map (Framework 0.455.0 for power lines, 0.853.0 for any): a strip from each tile to the next, in one mesh, as its kind looks (<see cref="WorldLineLook"/>). Planned ones, fallen ones and
/// those asked to be taken down have a colour each.
/// <para>Cost: the mesh is made again only when a stretch changes; after that one draw for each picture and colour in use.</para>
/// </summary>
public class WorldDrawLayer_PhobosWorldLines : WorldDrawLayer
{
    /// <summary>How high above the ground it lies, over the roads.</summary>
    const float Lift = 0.04f;

    public override bool VisibleWhenLayerNotSelected => false;

    public override bool VisibleInBackground => false;

    public override IEnumerable Regenerate()
    {
        foreach (object item in base.Regenerate()) yield return item;
        foreach (IWorldLineNet net in WorldLineNets.All)
        {
            WorldLineLook look = net.Kind.look;
            foreach (WorldStretch stretch in net.AllStretches)
                if (stretch.a.Layer == planetLayer) Strip(GetSubMesh(look.For(stretch)), planetLayer.GetTileCenter(stretch.a), planetLayer.GetTileCenter(stretch.b), look.width);
        }
        FinalizeMesh(MeshParts.All);
    }

    static void Strip(LayerSubMesh mesh, Vector3 from, Vector3 to, float wideAs)
    {
        Vector3 up = (from + to).normalized, along = to - from, side = Vector3.Cross(up, along).normalized * (along.magnitude * wideAs * 0.5f), lift = up * Lift;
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

    /// <summary>A stretch among these changed, or was taken from them: all is drawn again.</summary>
    internal static void Redraw(IEnumerable<WorldStretch> stretches)
    {
        foreach (PlanetLayer layer in stretches.Select(static stretch => stretch.a.Layer).Append(Find.WorldGrid.Surface).Distinct()) Find.World.renderer.SetDirty<WorldDrawLayer_PhobosWorldLines>(layer);
    }
}

/// <summary>Draws the lines on every kind of ground, and puts the buttons of those written in XML on caravans and homes. Once, at start-up.</summary>
[StaticConstructorOnStartup]
public static class WorldLineStartup
{
    static WorldLineStartup()
    {
        foreach (PlanetLayerDef layer in DefDatabase<PlanetLayerDef>.AllDefsListForReading)
            if (!layer.isSpace && layer.worldDrawLayers != null && !layer.worldDrawLayers.Contains(typeof(WorldDrawLayer_PhobosWorldLines))) layer.worldDrawLayers.Add(typeof(WorldDrawLayer_PhobosWorldLines));
        if (WorldComponent_PhobosWorldLines.Kinds.Any()) GiveComp(static () => new WorldObjectCompProperties_PhobosWorldLines());
    }

    /// <summary>Puts a comp on every caravan and settlement, once: for a line's buttons.</summary>
    public static void GiveComp<T>(Func<T> comp) where T : WorldObjectCompProperties
    {
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
            if (def.worldObjectClass != null && (typeof(Caravan).IsAssignableFrom(def.worldObjectClass) || typeof(Settlement).IsAssignableFrom(def.worldObjectClass))
                && !def.comps.Exists(static one => one is T))
                def.comps.Add(comp());
    }
}

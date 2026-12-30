using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>How a good looks heaped: its lumps, and the colour of most and of the rest of them.</summary>
public readonly record struct HeapLook(HeapGrain Grain, Color First, Color Second);

/// <summary>
/// The heaps of one stockyard, printed into the map's mesh with it, so they cost nothing a frame (HM252). It keeps only which heap each bay shows, and has the mesh made
/// again when that changes. Derived, never saved. Presentation only.
/// </summary>
public sealed class StockyardPicture
{
    const string Folder = "Phobos/Chemistry/Things/Stockyard/";
    /// <summary>How far over the floor a shadow and a heap lie; a printed plane rises 0.01 from its foot to its top.</summary>
    const float ShadowOver = 0.011f, HeapOver = 0.023f;
    /// <summary>The shadow's reach past the heap's foot, and how far it falls to the right and down, in cells.</summary>
    const float ShadowReach = 0.5f, ShadowRight = 0.10f, ShadowDown = 0.22f;
    /// <summary>A stone that says no colour of its own, and how much darker the rest of a stone's lumps are.</summary>
    static readonly Color Plain = new(0.57f, 0.55f, 0.52f);
    const float SecondStone = 0.88f;

    readonly ThingWithComps yard;
    BayHeap[] shown = new BayHeap[HeapRule.Bays];
    readonly HeapLook[] looks = new HeapLook[HeapRule.Bays];

    public StockyardPicture(ThingWithComps yard) => this.yard = yard;

    /// <summary>Works out the heaps from what each place holds. While the yard is being set down the game makes the mesh by itself.</summary>
    public void Look(IReadOnlyList<double> tonnes, IReadOnlyList<HeapLook> goods, double bayTonnes, bool redraw)
    {
        BayHeap[] next = HeapPictureRule.Fill(tonnes, bayTonnes, shown);
        bool changed = !next.SequenceEqual(shown);
        for (int bay = 0; bay < next.Length; bay++)
        {
            if (next[bay].Size == 0) continue;
            HeapLook look = goods[next[bay].Good];
            changed |= look != looks[bay];
            looks[bay] = look;
        }
        shown = next;
        if (changed && redraw && yard.Spawned) yard.DirtyMapMesh(yard.Map);
    }

    public static Vector3 MiddleOf(Thing yard, int bay) =>
        yard.DrawPos + new Vector3(HeapPictureRule.BayEast[bay], 0f, HeapPictureRule.BayNorth[bay]).RotatedBy(yard.Rotation);

    public void Print(SectionLayer layer)
    {
        bool lying = yard.Rotation.IsHorizontal;
        for (int bay = 0; bay < shown.Length; bay++)
        {
            int size = shown[bay].Size;
            if (size == 0) continue;
            Vector3 middle = MiddleOf(yard, bay);
            var foot = new Vector2(HeapPictureRule.FootWide * HeapPictureRule.Wide[size - 1] + ShadowReach, HeapPictureRule.FootLong * HeapPictureRule.Long[size - 1] + ShadowReach);
            Printer_Plane.PrintPlane(layer, middle + new Vector3(ShadowRight, ShadowOver, -ShadowDown), Along(foot, lying), MaterialPool.MatFrom(Folder + "StockyardShadow", ShaderDatabase.Transparent));

            HeapLook look = looks[bay];
            // The game finds the mask beside the sheet by its name, with _m after it.
            Material heap = GraphicDatabase.Get<Graphic_Single>(Folder + (lying ? "StockyardHeaps_Lying" : "StockyardHeaps_Upright"), ShaderDatabase.CutoutComplex, Vector2.one, look.First, look.Second).MatSingle;
            (float left, float low, float wide, float high) = HeapPictureRule.Region(size, (int)look.Grain, lying);
            var uvs = new Vector2[4];
            Printer_Plane.GetUVs(new Rect(left, low, wide, high), out uvs[0], out uvs[1], out uvs[2], out uvs[3], false);
            Vector2 cells = new Vector2(HeapPictureRule.RegionWide, HeapPictureRule.RegionLong) / HeapPictureRule.PixelsACell;
            Printer_Plane.PrintPlane(layer, middle + new Vector3(0f, HeapOver, 0f), Along(cells, lying), heap, 0f, false, uvs);
        }
    }

    static Vector2 Along(Vector2 upright, bool lying) => lying ? new Vector2(upright.y, upright.x) : upright;

    /// <summary>What its row says, else, for a stone, the colour the game gives its chunk or the blocks cut from it.</summary>
    public static HeapLook LookOf(ThingDef good, PhobosHeapGoodsDef? row)
    {
        Color one = row?.colour ?? OwnColour(good);
        return new HeapLook(row?.grain ?? HeapGrain.Coarse, one, row?.colourTwo ?? new Color(one.r * SecondStone, one.g * SecondStone, one.b * SecondStone));
    }

    static Color OwnColour(ThingDef good)
    {
        if (good.graphicData is { } picture && picture.color != Color.white) return picture.color;
        if (good.butcherProducts != null)
            foreach (ThingDefCountClass cut in good.butcherProducts)
                if (cut.thingDef?.stuffProps is { } stuff) return stuff.color;
        return Plain;
    }
}

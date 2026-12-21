using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// The gallery's sample of the flat map (Framework 0.844.0; LC44 in docs/development/launch-control.md): the colony's own corner of the planet with a
/// mark, an arc and a ring, the ground in the biomes' colours or in stripes, and the slow box shown on demand. Uses only the kit's public calls, so a
/// modder can copy it. Its picture is kept while the game runs, one small one, and made afresh for another world.
/// </summary>
static class KitGalleryMap
{
    public const float Height = 220f;
    const int PaintedWidth = 520;
    const float RingDegrees = 4f, ArcTiles = 12f;

    static KitMap? map;
    static World? world;
    static readonly List<KitGlobeMark> marks = new();
    static readonly List<KitGlobeLine> lines = new();
    static bool stripes, slow;

    public static void Draw(Rect rect)
    {
        if (Current.Game == null || Find.World?.grid?.Surface == null)
        {
            KitText.Empty(rect, "PhobosKit_SampleMapNoWorld".Translate());
            return;
        }
        if (map == null || world != Find.World) Make(rect);
        map!.Colours(stripes ? Stripe : null);
        map.Draw(rect, Over, Legend);
    }

    static void Make(Rect rect)
    {
        map?.Free();
        world = Find.World;
        map = new KitMap(rect.width / (rect.height - KitMap.FootHigh), PaintedWidth);
        PlanetTile home = Find.AnyPlayerHomeMap?.Tile ?? PlanetTile.Invalid;
        if (!home.Valid || home.Layer != Find.WorldGrid.Surface) home = new PlanetTile(0, Find.WorldGrid.Surface);
        Vector3 here = Find.WorldGrid.GetTileCenter(home);
        // A point some tiles off, the same way each time, for the arc to run to.
        float degrees = ArcTiles * Find.WorldGrid.AverageTileSize / here.magnitude * Mathf.Rad2Deg;
        Vector3 there = Quaternion.AngleAxis(degrees, Vector3.Cross(here, Mathf.Abs(here.normalized.y) < 0.9f ? Vector3.up : Vector3.right).normalized) * here;
        marks.Clear();
        marks.Add(new KitGlobeMark("PhobosKit_SampleMapHome", here, home)
        {
            Colour = KitColours.Good, Label = "PhobosKit_SampleMapHome".Translate(), LabelShow = KitLabelShow.Always, Hover = () => "PhobosKit_SampleMapHover".Translate(),
        });
        marks.Add(new KitGlobeMark("PhobosKit_SampleMapOther", there, PlanetTile.Invalid)
        {
            Shape = KitMarkShape.Patch, Tiles = 3f, Colour = KitColours.Caution, Label = "PhobosKit_SampleMapOther".Translate(),
        });
        lines.Clear();
        lines.Add(KitGlobeLine.Ring(here, RingDegrees, KitColours.Quiet));
        lines.Add(KitGlobeLine.Arc(here, there, KitColours.Caution));
        map.Show(new[] { home });
    }

    static bool Over(Rect inside, Vector2? click)
    {
        map!.Lines(lines, inside);
        KitGlobeMark? clicked = map.Marks(marks, inside, click);
        if (slow) KitSlowBox.Draw(inside, 0.4f);
        return clicked != null;
    }

    static void Legend(Rect foot)
    {
        if (KitRows.Switch(new Rect(foot.x + 2f, foot.y + 2f, 120f, foot.height - 4f), "PhobosKit_SampleMapStripes".Translate(), stripes, "PhobosKit_SampleMapStripesTip".Translate())) stripes = !stripes;
        if (KitRows.Switch(new Rect(foot.x + 126f, foot.y + 2f, 90f, foot.height - 4f), "PhobosKit_SampleMapSlow".Translate(), slow, "PhobosKit_SampleMapSlowTip".Translate())) slow = !slow;
    }

    /// <summary>A colour of the sample's own: bands by how far north a tile lies, with the water left as it is.</summary>
    static Color? Stripe(PlanetTile tile)
    {
        if (tile.Tile.WaterCovered) return null;
        return Mathf.FloorToInt(Find.WorldGrid.LongLatOf(tile).y) % 2 == 0 ? new Color(0.20f, 0.34f, 0.40f) : new Color(0.36f, 0.28f, 0.16f);
    }
}

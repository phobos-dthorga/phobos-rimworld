using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Launch;

/// <summary>The sounds of a launch heard from somewhere else.</summary>
[DefOf]
public static class LaunchSoundDefOf
{
    public static SoundDef PhobosFramework_LaunchFromBelow = null!;
    public static SoundDef PhobosFramework_LaunchFarOff = null!;

    static LaunchSoundDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(LaunchSoundDefOf));
}

/// <summary>
/// A launch heard by whoever is looking at another map (Framework 0.1071.0; slice sfx-s2, docs/development/art-and-sound/sound-catalogue.md, S349 and S350): from a
/// room or a cave beneath it, through the ground; or from another place a few tiles away, like thunder. On the launch's own map it has its own sounds. Only the
/// player's own launchers ask (<see cref="LaunchKit.PlayFrom"/>, and a boat at sea), whose order or board says on screen that one has gone.
/// <para>Presentation only, nothing saved. Cost: one look at the map on screen for each launch.</para>
/// </summary>
public static class LaunchHeard
{
    /// <summary>How many tiles away a launch is still heard [authored: a simplification; what carries so far in life is a rumble long after].</summary>
    public const float FarTiles = 5f;

    /// <summary>A launch has lit on this map: heard from a map beneath it, or from one close by.</summary>
    internal static void From(Map map)
    {
        if (Find.CurrentMap is not { } here || here == map) return;
        if (here.Parent is PocketMapParent beneath)
        {
            if (beneath.sourceMap == map) Beneath(here);
            return;
        }
        From(map.Tile);
    }

    /// <summary>A launch from a place on the world map: heard from a map close by, if that is the one on screen.</summary>
    public static void From(PlanetTile tile)
    {
        if (Find.CurrentMap is not { } here || here.Parent is PocketMapParent) return;
        float tiles = WorldPlaces.TilesApart(tile, here.Tile);
        if (tiles > FarTiles) return;
        LaunchSoundDefOf.PhobosFramework_LaunchFarOff.PlayOneShotOnCamera(here);
        if (Seen.Wants("framework.launch-heard", null, "far off"))
            Seen.Note("framework.launch-heard", null, here.Parent.LabelCap, "far off", new[] { new KeyValuePair<string, double>("tiles", tiles) });
    }

    /// <summary>Heard in this map, which lies beneath the launch (a boat's own rooms, as her tube fires).</summary>
    public static void Beneath(Map here)
    {
        LaunchSoundDefOf.PhobosFramework_LaunchFromBelow.PlayOneShotOnCamera(here);
        if (Seen.Wants("framework.launch-heard", null, "from below")) Seen.Note("framework.launch-heard", null, here.Parent.LabelCap, "from below");
    }
}

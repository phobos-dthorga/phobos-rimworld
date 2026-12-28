using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Rooms;

/// <summary>
/// A pocket map with no map beneath it (Framework 0.713.0; the owner's card rooms-source-under-way, "No map, with guards";
/// docs/development/rooms-that-close.md, "A pocket map with no map beneath it"). A walk-in cabin whose vehicle is in the air between places has
/// no source map. The game's threat points put a pocket map's source in its place with no check for none, and would throw for any mod that
/// asks about such a map. This prefix puts the player's richest home in its place instead (threat points are about the colony's wealth), or
/// the world with no home. It skips nothing, and changes nothing for a pocket map that has a source.
/// </summary>
[HarmonyPatch(typeof(StorytellerUtility), nameof(StorytellerUtility.DefaultThreatPointsNow))]
public static class PocketSourceGuard
{
    public static void Prefix(ref IIncidentTarget target)
    {
        if (target is not Map { IsPocketMap: true } map || map.PocketMapParent is not { sourceMap: null }) return;
        target = Find.Maps.Where(static home => home.IsPlayerHome).OrderByDescending(static home => home.wealthWatcher.WealthTotal).FirstOrDefault()
            ?? (IIncidentTarget)Find.World;
    }
}

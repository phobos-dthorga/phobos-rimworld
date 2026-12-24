using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Framework.Space;

/// <summary>
/// A payload still being fitted out is not loaded for launch (D'thorga Framework 0.885.0; docs/development/upgrade-queues.md, UQ10). A launcher takes its
/// payload as fuel, and the game's search takes the nearest item the fuel filter allows, half fitted or not. The item's comps say whether it is ready
/// (<see cref="IPhobosFittedParts.NotReady"/>); a mod that searches again for one kind asks <see cref="MayLoad"/> too.
/// </summary>
public static class LauncherLoading
{
    /// <summary>Why an item is not to be loaded yet, in words, or null when it may be.</summary>
    public static string? NotReady(Thing item)
    {
        if (item is not ThingWithComps withComps) return null;
        List<ThingComp> comps = withComps.AllComps;
        for (int i = 0; i < comps.Count; i++)
            if (comps[i] is IPhobosFittedParts { NotReady: { } why }) return why;
        return null;
    }

    public static bool MayLoad(Thing item) => NotReady(item) == null;

    /// <summary>Why no item of this kind on the map may be loaded though one is there, or null: what a launcher left empty says.</summary>
    public static string? HeldBack(Map? map, ThingDef? kind)
    {
        if (map == null || kind == null) return null;
        List<Thing> things = map.listerThings.ThingsOfDef(kind);
        string? why = null;
        for (int i = 0; i < things.Count; i++)
        {
            if (things[i].IsForbidden(Faction.OfPlayer)) continue;
            if (NotReady(things[i]) is not { } held) return null;
            why ??= held;
        }
        return why;
    }

    /// <summary>The launcher the last search left empty because what it could take is not ready, and the words, for the patches in Upgrades/LauncherReadyPatches.cs.</summary>
    internal static (Thing launcher, string why)? Held;
}

using Phobos.Framework.Persistence;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Which towns are ports (the living economy's ST1, Framework 0.609.0; docs/development/living-economy-next.md, "Coastal trade by sea"). A port is
/// a town with water beside its tile, the sea or a lake shore, by the game's own grid: the same test ships that call (WB48) choose their home
/// towns by, so a port and a caller's home never disagree. With Odyssey a coastal landform on the tile (a bay, an archipelago, a fjord: any of
/// the game's coast features whose parent gives it coast sides) makes it <b>a sheltered harbour</b>, read for the coasters to come (ST4).
/// <para>Worked out from the tile, so it is derived and never saved: kept for the session by town ID, emptied when a game starts or loads.
/// Cost: one tile test a town, once a session.</para>
/// </summary>
public static class Ports
{
    /// <summary>The category the game's coast features share, the plain coast among them.</summary>
    public const string CoastCategory = "Coast";

    static readonly TickCache<int, (bool Port, bool Sheltered)> kept = new(int.MaxValue, 8192);

    /// <summary>Whether a town lies on a coast or a lake shore, so ships can come and go from it.</summary>
    public static bool Is(Settlement town) => Of(town).Port;

    /// <summary>Whether a port's tile is a sheltered harbour: a coastal landform (Odyssey's bay, archipelago, fjord and the like). False for a town
    /// that is no port.</summary>
    public static bool Sheltered(Settlement town) => Of(town).Sheltered;

    static (bool Port, bool Sheltered) Of(Settlement town) => kept.Get(town.ID, _ => WorkOut(town.Tile));

    static (bool Port, bool Sheltered) WorkOut(PlanetTile tile)
    {
        if (!TileSea.WaterFor(tile).Valid) return (false, false);
        if (Find.WorldGrid?[tile] is not { } ground) return (true, false);
        foreach (TileMutatorDef feature in ground.Mutators)
            if (IsLandform(feature)) return (true, true);
        return (true, false);
    }

    /// <summary>
    /// A coastal landform: of the coast's category, with coast sides set. The game's plain coast sets none; Odyssey's parent of every coastal
    /// landform (BaseCoastMut) sets them, so its children, and another mod's children of it, count without a list of names.
    /// </summary>
    public static bool IsLandform(TileMutatorDef feature) => feature.categories.Contains(CoastCategory) && feature.coastSidesRange != IntRange.Invalid;
}

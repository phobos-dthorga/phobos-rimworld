namespace Phobos.Framework.Rules;

/// <summary>
/// A RimWorld world tile as territory's ground (Framework 0.698.0; docs/development/territories.md, TE11): what kind of ground it is and what a step
/// onto it costs, from the facts a tile holds. Game-free, so the war replay (tools/WarReplay) bakes a save's world exactly as the game does.
/// Hilliness is the game's own numbering (Hilliness: 0 undefined, 1 flat, 2 small hills, 3 large hills, 4 mountainous, 5 impassable).
/// </summary>
public static class WorldTileGroundRule
{
    /// <summary>The game's Hilliness.Impassable.</summary>
    public const int ImpassableHills = 5;

    /// <summary>What kind of ground a tile is: water if the game counts it water-covered, else impassable for an impassable biome or hills, else land.</summary>
    public static TerritoryGround Ground(bool waterCovered, bool impassableBiome, int hilliness) =>
        waterCovered ? TerritoryGround.Water : impassableBiome || hilliness == ImpassableHills ? TerritoryGround.Impassable : TerritoryGround.Land;

    /// <summary>
    /// How much a tile's hills add to its movement difficulty: the game's own figures (WorldPathGrid's, which it keeps private), so land is costed as a
    /// caravan would find it, without the season.
    /// </summary>
    public static float HillCost(int hilliness) => hilliness switch
    {
        2 => 0.5f,
        3 => 1.5f,
        4 => 3f,
        _ => 0f,
    };

    /// <summary>A step onto the tile: its biome's movement difficulty (1 where it has none) and its hills.</summary>
    public static float Cost(float? biomeDifficulty, int hilliness) => (biomeDifficulty ?? 1f) + HillCost(hilliness);
}

namespace Phobos.Framework.Rules;

/// <summary>What a cell beside a moored boat is, read off the map as it is now: never by which mods are installed.</summary>
public readonly record struct QuaysideCell(bool Walkable, bool Water, bool Deep, bool Bridged);

/// <summary>
/// Where goods and people from a boat are put down (working boats, WB45; docs/development/working-boats.md). Game-free.
/// <para>Vehicle Framework puts a vehicle's cargo on any cell beside it that can be walked on. Deep water cannot be, in the game as it comes, so a boat's cargo lands in the shallows or
/// ashore. A mod that lets people swim makes deep water walkable (RimWorld: Waves does), and the cargo may then land in the sea, where light goods drift and heavy ones stay out of
/// easy reach. So ours asks what the cell is and takes the best: it holds for any mod that changes water, and for what those mods become.</para>
/// </summary>
public static class QuaysideRule
{
    /// <summary>How good a cell is to put goods or a person down on: 0 best, higher is worse, -1 never. A jetty or a bridge counts as dry: it is why it was built.</summary>
    public static int Rank(QuaysideCell cell)
    {
        if (!cell.Walkable) return -1;
        if (cell.Bridged || !cell.Water) return 0;
        // Water one can stand in: goods there get wet, and another mod's current may take them.
        return cell.Deep ? -1 : 1;
    }

    /// <summary>The better of two cells for the same goods: the better rank, then the nearer (its distance from the boat, in cells squared).</summary>
    public static bool Better(int rank, int distanceSquared, int thanRank, int thanDistanceSquared)
    {
        if (rank < 0) return false;
        if (thanRank < 0 || rank < thanRank) return true;
        return rank == thanRank && distanceSquared < thanDistanceSquared;
    }

    /// <summary>
    /// Whether a moored boat must be put back on her berth: something other than her crew has moved her. Nothing known does so now; the check is cheap and a mooring is a promise.
    /// </summary>
    public static bool PutBack(bool moored, bool underWay, bool onHerBerth, bool berthClear) => moored && !underWay && !onHerBerth && berthClear;
}

namespace Phobos.Framework.Rules;

/// <summary>
/// The bridges between rooms (Framework 0.733.0; docs/development/rooms-that-close.md, RL12, RL13 and RL15, and the hub's SB20): how much a
/// room shut away from the map can hold of what is sent in, and how much a feeder pours into a tank from a host's stores. Game-free.
/// </summary>
public static class BridgeRule
{
    /// <summary>
    /// How many stacks a room may hold while shut, by its stores racks [A]: each rack's cell holds as many stacks as the game's own shelf
    /// does on a cell (three, <c>maxItemsInCell</c>). A room with no rack holds nothing while shut, so goods sent in wait outside.
    /// </summary>
    public static int StowLimit(int rackCells, int stacksPerCell) => rackCells <= 0 || stacksPerCell <= 0 ? 0 : rackCells * stacksPerCell;

    /// <summary>How many more stacks a shut room can take, never below none.</summary>
    public static int StacksFree(int rackCells, int stacksPerCell, int stowed) => System.Math.Max(0, StowLimit(rackCells, stacksPerCell) - stowed);

    /// <summary>
    /// Whether one more thing can go into a shut room: there is a free stack, or the thing joins a stack already held that has room for all
    /// of it (as the game's shelves merge a delivery into a stack of the same thing).
    /// </summary>
    public static bool MayStow(int rackCells, int stacksPerCell, int stowed, bool mergesWhole) =>
        mergesWhole ? StowLimit(rackCells, stacksPerCell) > 0 : StacksFree(rackCells, stacksPerCell, stowed) > 0;

    /// <summary>
    /// How many units of fuel a feeder pours into a tank at one look [A]: what the tank wants to be full, no more than the stores hold, and
    /// none where the tank is full or the stores are empty. A whole tank's worth at once, as a hauler's delivery is.
    /// </summary>
    public static int FeedCount(int wanted, int held) => wanted <= 0 || held <= 0 ? 0 : System.Math.Min(wanted, held);

    /// <summary>
    /// Whether a feeder should pour at all now [A]: only into a tank that lets itself be filled (the player's "refuel automatically" left
    /// on, as the game's haulers obey it) and is below its target level.
    /// </summary>
    public static bool ShouldFeed(bool allowsAutoRefuel, bool full) => allowsAutoRefuel && !full;
}

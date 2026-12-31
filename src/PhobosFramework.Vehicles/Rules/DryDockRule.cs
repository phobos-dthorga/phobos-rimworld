using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>Why a dry dock will not flood or drain now, in the order the player should fix them; <see cref="None"/> when it may.</summary>
public enum DockRefusal
{
    None,
    /// <summary>The gate is below half its strength: it cannot hold the sea back, so it neither lets water in safely nor keeps it out.</summary>
    GateBroken,
    /// <summary>No pumps are fitted to the gate.</summary>
    NoPumps,
    /// <summary>The pumps have no power.</summary>
    NoPower,
    /// <summary>Some of the basin's cells have no dock floor yet.</summary>
    FloorMissing,
    /// <summary>Some cells along the basin's sides or head hold no wall, so the water would run out.</summary>
    WallGaps,
    /// <summary>The cells beyond the gate are not water: there is no sea to let in.</summary>
    NoSea,
    /// <summary>Someone is on the dock floor.</summary>
    PersonBelow,
    /// <summary>Something that would sink is on the dock floor.</summary>
    SinkingThing,
    /// <summary>Flooding asked of a dock already full, or draining of one already dry.</summary>
    AlreadyDone,
    /// <summary>The gate's hydraulics cannot work now (Framework 0.784.0): their fluid is too low, their oil too hot, or their filter blocked.
    /// Asked only once the pumps run: an order is never refused for it, and the work holds until they can.</summary>
    HydraulicsResting,
    /// <summary>A hull lies in the dock with stages of her build still to be worked (Framework 0.933.0; the owner's card yd-flood-before-machinery).</summary>
    HullUnbuilt,
}

/// <summary>What the game side read of a dock at one look, for <see cref="DryDockRule"/> to decide on.</summary>
public readonly record struct DockFacts(
    int GateHitPoints,
    int GateMaxHitPoints,
    bool PumpsFitted,
    bool Powered,
    int FloorMissing,
    int WallGaps,
    bool SeaBeyond,
    bool PersonBelow,
    bool SinkingThing,
    int FloodedCells,
    int BasinCells,
    bool HullUnbuilt = false);

/// <summary>
/// The dry dock (Part L of the strategic submarine, YD1 and YD8; docs/development/strategic-submarine-yard.md): a basin the gate's width and the
/// dock's length, walled along both sides and at its head, that its pumps flood from the sea and drain again. Game-free: the game side reads the
/// map into <see cref="DockFacts"/> and the basin's cells in local rows, and this decides what may happen and how fast. Every figure is authored
/// [A]; nothing here is measured.
/// <para>Rows run from the gate's seaward edge (row 0) to the head (row length - 1). The dock floods from the gate inward, as the sea comes in
/// through it, and drains from the head toward the gate, where the pumps are.</para>
/// </summary>
public static class DryDockRule
{
    /// <summary>Below this share of its hit points the gate is broken [A]: half, as a door is still a door when scratched.</summary>
    public const float BrokenShare = 0.5f;

    /// <summary>The game's ticks in an hour (2,500), so a rate per hour turns into cells per look without the game.</summary>
    public const int TicksPerHour = 2500;

    public static bool GateBroken(int hitPoints, int maxHitPoints) => maxHitPoints > 0 && hitPoints < maxHitPoints * BrokenShare;

    /// <summary>
    /// Why the dock may not flood now, or <see cref="DockRefusal.None"/>. The gate and pumps come first (they are the dock's own), then the basin
    /// (floor, walls, the sea outside), then who and what is below, so the player reads the fault to fix first.
    /// </summary>
    public static DockRefusal Flood(in DockFacts f)
    {
        if (f.BasinCells > 0 && f.FloodedCells >= f.BasinCells) return DockRefusal.AlreadyDone;
        if (GateBroken(f.GateHitPoints, f.GateMaxHitPoints)) return DockRefusal.GateBroken;
        if (!f.PumpsFitted) return DockRefusal.NoPumps;
        if (!f.Powered) return DockRefusal.NoPower;
        if (f.FloorMissing > 0) return DockRefusal.FloorMissing;
        if (f.WallGaps > 0) return DockRefusal.WallGaps;
        if (!f.SeaBeyond) return DockRefusal.NoSea;
        // Before who is below: her builders always are, and it is she they are building.
        if (f.HullUnbuilt) return DockRefusal.HullUnbuilt;
        if (f.PersonBelow) return DockRefusal.PersonBelow;
        if (f.SinkingThing) return DockRefusal.SinkingThing;
        return DockRefusal.None;
    }

    /// <summary>
    /// Why the dock may not drain now. A boat lying in the dock is no reason: she settles on the floor (YD6). Nobody can be below a flooded floor,
    /// and the walls and the sea do not matter to pumping the water out, so only the gate, the pumps and their power can stop it.
    /// </summary>
    public static DockRefusal Drain(in DockFacts f)
    {
        if (f.FloodedCells <= 0) return DockRefusal.AlreadyDone;
        if (GateBroken(f.GateHitPoints, f.GateMaxHitPoints)) return DockRefusal.GateBroken;
        if (!f.PumpsFitted) return DockRefusal.NoPumps;
        if (!f.Powered) return DockRefusal.NoPower;
        return DockRefusal.None;
    }

    /// <summary>
    /// How many whole cells to flood or drain after this many ticks at this rate, carrying the part of a cell left over to the next look, so a slow
    /// rate still moves and the total over time is exact.
    /// </summary>
    public static int Step(float cellsPerHour, int ticks, ref float carry)
    {
        if (cellsPerHour <= 0f || ticks <= 0) return 0;
        carry += cellsPerHour * ticks / TicksPerHour;
        int whole = (int)Math.Floor(carry);
        carry -= whole;
        return whole;
    }

    /// <summary>The longest or broadest hull a dock takes (Framework 0.945.0): what its Def says, and never more than the basin has room for; all of it where
    /// the Def says nothing (0).</summary>
    public static int LargestHull(int said, int room) => said > 0 ? Math.Min(said, room) : room;

    /// <summary>Whether a dock takes a hull of this beam and length.</summary>
    public static bool Takes(int beam, int length, int broadest, int longest) => beam > 0 && length > 0 && beam <= broadest && length <= longest;

    /// <summary>Hours left to fill or empty this many cells at this rate; 0 when nothing is left, infinity when nothing moves.</summary>
    public static float HoursLeft(int cellsLeft, float cellsPerHour) =>
        cellsLeft <= 0 ? 0f : cellsPerHour <= 0f ? float.PositiveInfinity : cellsLeft / cellsPerHour;

    /// <summary>
    /// The basin's cells in the order the water reaches them while flooding, as (row, column): the gate's rows first, then inward to the head, and each
    /// row from its middle outward (Framework 0.1051.0; from one side to the other until then), as water runs ahead down the middle of a channel.
    /// Draining takes them in the reverse order. Both only ever pass over cells already done, so a save made half way through goes on from where it is.
    /// </summary>
    public static IEnumerable<(int row, int column)> FloodOrder(int width, int length)
    {
        int[] columns = FromTheMiddle(width);
        for (int row = 0; row < length; row++)
            foreach (int column in columns) yield return (row, column);
    }

    /// <summary>The columns of a row, the middle one first and then outward by turns.</summary>
    public static int[] FromTheMiddle(int width) =>
        Enumerable.Range(0, Math.Max(0, width)).OrderBy(column => Math.Abs(2 * column - (width - 1))).ThenBy(static column => column).ToArray();

    /// <summary>The same cells in the order they dry while draining: from the head toward the gate.</summary>
    public static IEnumerable<(int row, int column)> DrainOrder(int width, int length)
    {
        int[] columns = FromTheMiddle(width);
        for (int row = length - 1; row >= 0; row--)
            for (int i = columns.Length - 1; i >= 0; i--) yield return (row, columns[i]);
    }
}

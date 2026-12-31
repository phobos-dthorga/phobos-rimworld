using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Whether an electric arc may be struck, game-free (docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM306). An arc shorts the line for a moment
/// as it bites, so it asks its power line for more than it goes on to draw, and never starts on a line it would black out.
/// </summary>
public static class ArcStrikeRule
{
    /// <summary>
    /// The kilowatts a power line has to spare: what its sources give beyond what is drawn, and what its batteries could give over the hours of the work without
    /// falling to where machines begin to turn themselves down.
    /// </summary>
    /// <param name="supply">Kilowatts its sources give now.</param>
    /// <param name="draw">Kilowatts drawn now, the asker's own among them.</param>
    /// <param name="own">Kilowatts the asker itself draws now.</param>
    /// <param name="stored">Kilowatt-hours in its batteries.</param>
    /// <param name="holds">Kilowatt-hours they hold when full.</param>
    /// <param name="hours">How long the work goes on.</param>
    public static double Spare(double supply, double draw, double own, double stored, double holds, double hours)
    {
        double kept = holds * (ChargeReserveRule.MachineFloorShare + ChargeReserveRule.Headroom);
        return Math.Max(0, supply - draw + own + Math.Max(0, stored - kept) / Math.Max(0.1, hours));
    }

    public static bool May(double spare, double needs) => spare >= needs;
}

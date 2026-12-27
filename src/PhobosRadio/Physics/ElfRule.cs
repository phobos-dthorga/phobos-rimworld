using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>
/// The ELF line's sums (Radio 0.508.0; docs/development/submarine-signals.md, VL14 to VL16). Game-free.
/// <para><b>The rock decides its depth</b> (VL15) [S for the reason: a line over rock that conducts badly is a bigger antenna, as the earth currents run
/// deeper; A for the figures]: each tile the line crosses scores the mean of its rocks' weights, the line scores the mean of its tiles, and that share of
/// the full budget is what it has to spare. Sea water's loss a metre at its frequency (VL5's rule) turns the budget into metres, so a line over all-granite
/// rock is heard to its full depth [O, by card: "About 300 m"].</para>
/// <para><b>It is slow</b> [S: reportedly 15 minutes for three letters; A for using it]: a code group takes its minutes; a slow letter its letters at so many an hour.</para>
/// </summary>
public static class ElfRule
{
    /// <summary>A tile's score: the mean of its rocks' weights, each held to 0 to 1; nought for a tile with none.</summary>
    public static double TileShare(IEnumerable<double> rockWeights)
    {
        double sum = 0.0;
        int count = 0;
        foreach (double weight in rockWeights)
        {
            sum += Math.Clamp(weight, 0.0, 1.0);
            count++;
        }
        return count == 0 ? 0.0 : sum / count;
    }

    /// <summary>A line's score: the mean of the scores of the tiles it crosses, both ends among them; nought for none.</summary>
    public static double LineShare(IReadOnlyList<double> tileShares)
    {
        if (tileShares.Count == 0) return 0.0;
        double sum = 0.0;
        foreach (double share in tileShares) sum += Math.Clamp(share, 0.0, 1.0);
        return sum / tileShares.Count;
    }

    /// <summary>What a line with this share has to spare below the surface, in dB: its share of the budget a line over the best rock has.</summary>
    public static double BudgetDb(double share, double fullDepthMetres, double lossDbPerMetre) =>
        Math.Clamp(share, 0.0, 1.0) * Math.Max(0.0, fullDepthMetres) * Math.Max(0.0, lossDbPerMetre);

    /// <summary>What a line has to spare when it sends at a share of its full power (Radio 0.559.0): 6 dB less at a quarter.</summary>
    public static double BudgetAtPower(double budgetDb, double powerShare) =>
        powerShare <= 0 ? 0.0 : Math.Max(0.0, budgetDb + 10.0 * Math.Log10(powerShare));

    /// <summary>How deep that budget reaches, in metres, at the sea's loss a metre.</summary>
    public static double ReachMetres(double budgetDb, double lossDbPerMetre) =>
        lossDbPerMetre <= 0 ? double.PositiveInfinity : Math.Max(0.0, budgetDb) / lossDbPerMetre;

    /// <summary>Whether an aerial this deep hears a line that reaches so far.</summary>
    public static bool Hears(double aerialDepthMetres, double reachMetres) => aerialDepthMetres <= reachMetres + 1e-9;

    /// <summary>The game minutes a slow letter of so many letters takes on the line, at so many letters an hour; whole minutes, at least one.</summary>
    public static int LetterMinutes(int letters, double lettersPerHour) =>
        letters <= 0 ? 0 : lettersPerHour <= 0 ? int.MaxValue : Math.Max(1, (int)Math.Ceiling(letters * 60.0 / lettersPerHour));

    /// <summary>How many letters a slow letter holds: its letters and figures, not its spaces or marks.</summary>
    public static int Letters(string text)
    {
        int count = 0;
        foreach (char c in text)
            if (char.IsLetterOrDigit(c)) count++;
        return count;
    }

    /// <summary>
    /// Whether a boat has heard nothing from home for so long that home is silent (VL16's heartbeat): it last heard at <paramref name="lastHeardTick"/>
    /// (below nought for never, which counts from when it began listening, <paramref name="sinceTick"/>) and <paramref name="hours"/> have passed.
    /// </summary>
    public static bool Silent(long lastHeardTick, long sinceTick, long nowTick, double hours, long ticksPerHour) =>
        hours > 0 && nowTick - Math.Max(lastHeardTick, sinceTick) >= (long)(hours * ticksPerHour);
}

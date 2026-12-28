using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The two-way radar sum (Radio 0.74.0; docs/development/radar-and-air-defence.md, row RD1; in the Framework core since GAT6 of
/// docs/development/frameworks-to-gather-2026-12-06.md, so the vehicles' radars can use it too). A radar is a radio whose signal goes out and
/// comes back: the echo crosses the radio's one-way free-space loss twice, with the target's radar size in between as a "gain" of its own.
/// In the US Navy's Electronic Warfare and Radar Systems Engineering Handbook form (NAWCWD TP 8347, sections 4-3 and 4-4):
/// <c>Pr = Pt + Gt + Gr − 2α + Gσ</c>, with α the one-way loss (<see cref="PathLossRule.FreeSpaceDb"/>) and
/// <c>Gσ = 10 log σ + 20 log f(MHz) − 38.54</c>. So the echo falls with the fourth power of distance: doubling the range costs 12 dB.
/// <para>Game-free arithmetic, so a next game could take it as it stands; it needs only its own targets' sizes and its own scale.</para>
/// </summary>
public static class RadarRule
{
    /// <summary>10 log10(4π / c²) for frequency in MHz and size in m²: −38.54 dB (NAWCWD TP 8347, section 4-4).</summary>
    public const double TargetGainConstantDb = -38.54;

    /// <summary>
    /// The echo needed above the noise for a 90 % chance of seeing a steady target on one look, with one false alarm in a million: 13.1 dB
    /// (MathWorks, "Swerling 1 target models", the non-fluctuating case).
    /// </summary>
    public const double SteadyTargetSnrDb = 13.1;

    /// <summary>
    /// The same for a target whose echo flickers from look to look, as a real aircraft's does (Swerling 1): 21.1 dB (MathWorks). This is
    /// the figure our radars use; the often-quoted 13 dB is for the steady case.
    /// </summary>
    public const double FluctuatingTargetSnrDb = 21.1;

    /// <summary>A target's radar size as a gain in dB: <c>10 log σ(m²) + 20 log f(MHz) − 38.54</c>.</summary>
    public static double TargetGainDb(double squareMetres, double megahertz)
    {
        if (squareMetres <= 0) throw new ArgumentOutOfRangeException(nameof(squareMetres), "A radar size must be positive.");
        if (megahertz <= 0) throw new ArgumentOutOfRangeException(nameof(megahertz), "Frequency must be positive.");
        return 10.0 * Math.Log10(squareMetres) + 20.0 * Math.Log10(megahertz) + TargetGainConstantDb;
    }

    /// <summary>
    /// The echo a radar hears from a target, in dBm: peak power, the antenna's gain out and back (one antenna sends and hears), the one-way
    /// loss twice, and the target's gain.
    /// </summary>
    public static double EchoDbm(double peakDbm, double gainDbi, double megahertz, double squareMetres, double metres) =>
        peakDbm + 2.0 * gainDbi - 2.0 * PathLossRule.FreeSpaceDb(metres, megahertz) + TargetGainDb(squareMetres, megahertz);

    /// <summary>
    /// How far the sum sees a target, in metres: the range at which its echo stands <paramref name="neededSnrDb"/> above
    /// <paramref name="floorDbm"/>. The sum alone, before the horizon or the ground has a say (<see cref="SeenRangeMetres"/>).
    /// </summary>
    public static double DetectionRangeMetres(double peakDbm, double gainDbi, double megahertz, double squareMetres, double floorDbm, double neededSnrDb)
    {
        // peak + 2G + Gσ − 2(20 log km + 20 log f + 32.45) = floor + needed, solved for km.
        var budget = peakDbm + 2.0 * gainDbi + TargetGainDb(squareMetres, megahertz) - 2.0 * (20.0 * Math.Log10(megahertz) + PathLossRule.FreeSpaceConstantDb)
            - floorDbm - neededSnrDb;
        return 1000.0 * Math.Pow(10.0, budget / 40.0);
    }

    /// <summary>
    /// How far a radar actually sees a target, in metres: the sum's range, cut at the radio horizon between the radar's height and the
    /// target's (the four-thirds Earth rule, <see cref="PathLossRule.RadioHorizonMetres"/>).
    /// </summary>
    public static double SeenRangeMetres(double sumRangeMetres, double radarHeightMetres, double targetHeightMetres) =>
        Math.Min(sumRangeMetres, PathLossRule.RadioHorizonMetres(radarHeightMetres, targetHeightMetres));

    /// <summary>
    /// How far a warning receiver hears a radar, in metres (slice 23 of the 6 Dec 2026 round; FDP3 and RD16 in
    /// docs/development/radar-and-air-defence.md): the radar's pulse crosses the one-way loss once, from its peak power and gain to the
    /// receiver's own gain, down to the receiver's floor. The echo crosses it twice, so a receiver hears a radar well beyond where that radar
    /// sees it. The sum alone, before the horizon (<see cref="PathLossRule.RadioHorizonMetres"/>).
    /// </summary>
    public static double HeardRangeMetres(double peakDbm, double gainDbi, double megahertz, double listenerGainDbi, double listenerFloorDbm)
    {
        // peak + G + Gl − (20 log km + 20 log f + 32.45) = floor, solved for km.
        var budget = peakDbm + gainDbi + listenerGainDbi - 20.0 * Math.Log10(megahertz) - PathLossRule.FreeSpaceConstantDb - listenerFloorDbm;
        return 1000.0 * Math.Pow(10.0, budget / 20.0);
    }

    /// <summary>Watts as dBm.</summary>
    public static double Dbm(double watts) => 10.0 * Math.Log10(Math.Max(1e-9, watts) * 1000.0);

    /// <summary>The needed echo above noise for a target: <see cref="FluctuatingTargetSnrDb"/> unless it is steady.</summary>
    public static double NeededSnrDb(bool fluctuating) => fluctuating ? FluctuatingTargetSnrDb : SteadyTargetSnrDb;

    /// <summary>
    /// ITU-R Recommendation P.838-3, Table 5: the coefficients k and α for horizontal polarisation, by frequency in GHz, for the specific
    /// attenuation of rain γ = k R^α dB/km at a rain rate R in mm/h (Radio 0.79.0, row RD4). Between rows, log k and α go with log f, as the
    /// Recommendation interpolates; below 1 GHz the 1 GHz row (rain barely matters there).
    /// Radio 0.151.0: the 24 GHz row, for a microwave band of ours; the rows between 10 and 24 GHz are left out, as nothing of ours is there.
    /// </summary>
    private static readonly double[,] RainTable =
    {
        { 1.0, 0.0000259, 0.9691 }, { 1.5, 0.0000443, 1.0185 }, { 2.0, 0.0000847, 1.0664 }, { 2.5, 0.0001321, 1.1209 },
        { 3.0, 0.0001390, 1.2322 }, { 3.5, 0.0001155, 1.4189 }, { 4.0, 0.0001071, 1.6009 }, { 4.5, 0.0001340, 1.6948 },
        { 5.0, 0.0002162, 1.6969 }, { 5.5, 0.0003909, 1.6499 }, { 6.0, 0.0007056, 1.5900 }, { 7.0, 0.001915, 1.4810 },
        { 8.0, 0.004115, 1.3905 }, { 9.0, 0.007535, 1.3155 }, { 10.0, 0.01217, 1.2571 }, { 24.0, 0.1425, 1.0101 },
    };

    /// <summary>Rain's specific attenuation, in dB a kilometre, one way: ITU-R P.838-3 at this frequency and rain rate.</summary>
    public static double RainDbPerKm(double megahertz, double mmPerHour)
    {
        if (mmPerHour <= 0) return 0.0;
        double ghz = Math.Clamp(megahertz / 1000.0, RainTable[0, 0], RainTable[RainTable.GetLength(0) - 1, 0]);
        int row = 0;
        while (row < RainTable.GetLength(0) - 2 && ghz > RainTable[row + 1, 0]) row++;
        double f0 = RainTable[row, 0], f1 = RainTable[row + 1, 0];
        double t = (Math.Log10(ghz) - Math.Log10(f0)) / (Math.Log10(f1) - Math.Log10(f0));
        double logK = Math.Log10(RainTable[row, 1]) + t * (Math.Log10(RainTable[row + 1, 1]) - Math.Log10(RainTable[row, 1]));
        double alpha = RainTable[row, 2] + t * (RainTable[row + 1, 2] - RainTable[row, 2]);
        return Math.Pow(10.0, logK) * Math.Pow(mmPerHour, alpha);
    }

    /// <summary>A range shortened by an extra two-way loss in dB: the echo falls as the fourth power, so the range by its fortieth in dB.</summary>
    public static double RangeAfterLossMetres(double metres, double extraLossDb) => metres * Math.Pow(10.0, -Math.Max(0.0, extraLossDb) / 40.0);

    /// <summary>
    /// How far a radar sees once rain is counted: rain over the first <paramref name="rainCellMetres"/> of the way, out and back, at the
    /// rain's specific attenuation. Solved by looking again with the shorter range, three times, which settles to well under a metre.
    /// </summary>
    public static double RangeInRainMetres(double clearMetres, double megahertz, double mmPerHour, double rainCellMetres)
    {
        double gamma = RainDbPerKm(megahertz, mmPerHour);
        if (gamma <= 0 || clearMetres <= 0) return clearMetres;
        double range = clearMetres;
        for (int i = 0; i < 3; i++)
            range = RangeAfterLossMetres(clearMetres, 2.0 * gamma * Math.Min(range, rainCellMetres) / 1000.0);
        return range;
    }

    /// <summary>
    /// How much farther a radar sees through jamming when the jammer must spread its power over a wider band (Radio 0.192.0, RU27): what reaches the radar's
    /// own channel falls by <paramref name="spreadDb"/>, and an echo falls with the fourth power of the range.
    /// </summary>
    public static double SeesThroughFactor(double spreadDb) => Math.Pow(10.0, spreadDb / 40.0);
}

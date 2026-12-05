using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>One microwave hop between two places, by number, and what it is worth: the decibels it has to spare, or its speed.</summary>
public readonly record struct BackboneHop(int A, int B, double Worth);

/// <summary>The best way from one place to another along the hops: its weakest hop's worth, and the places on it, both ends included.</summary>
public sealed record BackboneWay(double Worth, IReadOnlyList<int> Path)
{
    public int Hops => Path.Count - 1;
}

/// <summary>
/// Microwave links between places (Radio 0.151.0; docs/development/radio-data-links.md, DL22 to DL28). Game-free: a dish's gain, what rain costs a
/// hop, the rain over a place no map shows, and the best way along hops somebody has built.
/// </summary>
public static class BackboneRule
{
    /// <summary>The share of a dish's face that works, the usual figure for a dish [the usual aperture formula; no source read].</summary>
    const double Efficiency = 0.55;
    const double LightMetresPerMicrosecond = 299.792458;

    /// <summary>A dish's gain along its beam, in dBi: efficiency × (π × its width ÷ the wavelength)².</summary>
    public static double DishGainDbi(double diameterMetres, double megahertz)
    {
        if (diameterMetres <= 0 || megahertz <= 0) return 0.0;
        double turns = Math.PI * diameterMetres * megahertz / LightMetresPerMicrosecond;
        return 10.0 * Math.Log10(Efficiency * turns * turns);
    }

    /// <summary>What rain costs a hop, in dB: ITU-R P.838's loss a kilometre (<see cref="RadarRule.RainDbPerKm"/>) over as much of the hop as one shower covers.</summary>
    public static double RainFadeDb(double megahertz, double mmPerHour, double hopMetres, double showerMetres) =>
        mmPerHour <= 0 || hopMetres <= 0 ? 0.0 : RadarRule.RainDbPerKm(megahertz, mmPerHour) * Math.Min(hopMetres, showerMetres) / 1000.0;

    /// <summary>Light rain, steady rain and a downpour, in mm an hour, and the most of the time it rains anywhere [authored].</summary>
    public const double LightRain = 10.0, SteadyRain = 25.0, Downpour = 50.0, MostRain = 0.35;
    const double RainfallForAllTheTime = 8000.0;

    /// <summary>The rain over a place no map shows, in mm an hour, from its yearly rainfall and a roll from 0 to 1 [authored]: the wetter the place, the
    /// more often; half of it light and about one shower in seven a downpour.</summary>
    public static double RainElsewhere(double rainfallMmPerYear, double roll)
    {
        double chance = Math.Clamp(rainfallMmPerYear / RainfallForAllTheTime, 0.0, MostRain);
        if (chance <= 0 || roll >= chance) return 0.0;
        double how = roll / chance;
        return how < 0.5 ? LightRain : how < 0.85 ? SteadyRain : Downpour;
    }

    /// <summary>
    /// The best way from <paramref name="start"/> to every other place in at most <paramref name="maxHops"/> hops: the one whose weakest hop is worth the
    /// most, and between equals the shortest. Null where nothing leads. Each place passes everything on afresh, so nothing but the weakest hop counts.
    /// </summary>
    public static BackboneWay?[] From(int places, IReadOnlyList<BackboneHop> hops, int start, int maxHops)
    {
        var ways = new BackboneWay?[Math.Max(0, places)];
        if (start < 0 || start >= places || maxHops <= 0 || hops.Count == 0) return ways;
        // One layer a hop count, as RelayRule's: a way read back from layer k is exactly k hops.
        var worth = new double[maxHops + 1][];
        var came = new int[maxHops + 1][];
        for (int k = 0; k <= maxHops; k++)
        {
            worth[k] = new double[places];
            came[k] = new int[places];
            Array.Fill(worth[k], double.NegativeInfinity);
            Array.Fill(came[k], -1);
        }
        worth[0][start] = double.PositiveInfinity;
        var best = new double[places];
        Array.Fill(best, double.NegativeInfinity);
        var bestHops = new int[places];
        for (int k = 1; k <= maxHops; k++)
        {
            bool any = false;
            void Step(int from, int to, double hop)
            {
                if (to == start || double.IsNegativeInfinity(worth[k - 1][from])) return;
                double way = Math.Min(worth[k - 1][from], hop);
                // A longer way that is no better than a shorter one leads nowhere new, and never back round a ring.
                if (way <= worth[k][to] || way <= best[to]) return;
                worth[k][to] = way;
                came[k][to] = from;
                any = true;
            }
            foreach (BackboneHop hop in hops)
            {
                Step(hop.A, hop.B, hop.Worth);
                Step(hop.B, hop.A, hop.Worth);
            }
            if (!any) break;
            for (int i = 0; i < places; i++)
                if (worth[k][i] > best[i]) (best[i], bestHops[i]) = (worth[k][i], k);
        }
        for (int i = 0; i < places; i++)
        {
            if (double.IsNegativeInfinity(best[i])) continue;
            var path = new int[bestHops[i] + 1];
            for (int k = bestHops[i], at = i; k >= 0; at = came[k][at], k--) path[k] = at;
            ways[i] = new BackboneWay(best[i], path);
        }
        return ways;
    }
}

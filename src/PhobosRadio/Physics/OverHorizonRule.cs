using System;

namespace Phobos.Radio.Physics;

/// <summary>What an over-the-horizon radar is, for the sum: powers and gains in dB, and how long it looks at one patch.</summary>
public readonly record struct OverHorizonFigures(double PowerDbw, double SendDbi, double ReceiveDbi, double DwellSeconds, double LossDb, double WantedDb);

/// <summary>One patch of sky as the radar has it: how far over what is wanted one square metre's echo stands, and on which band; no band where nothing comes back.</summary>
public readonly record struct OverHorizonPatch(double MarginDb, int KHz)
{
    public static readonly OverHorizonPatch Shut = new(double.NegativeInfinity, 0);

    /// <summary>How far over what is wanted a target of this size stands here.</summary>
    public double MarginFor(double squareMetres) => MarginDb + 10.0 * Math.Log10(Math.Max(1e-6, squareMetres));

    public bool Follows(double squareMetres) => KHz > 0 && MarginFor(squareMetres) >= 0.0;
}

/// <summary>
/// The over-the-horizon radar's sum (Radio 0.200.0; docs/development/radio-over-the-horizon.md, OH1): a beam that bounces off the sky, comes down hundreds of
/// kilometres away, and is heard again by the same bounce. It is the HF radar equation of J. M. Headrick (chapter 24 of Skolnik's Radar Handbook, 2nd edition, 1990),
/// with the sky's loss one way, the share of days a band is open and the noise all from our own HF tables (VOACAP's): the loss is counted twice.
/// <para>A band counts as open where it is so on at least half the days, so what the radar sees changes with the hour and the season and not by the roll of a day.
/// What moves is told from the ground by its speed, which is not worked out here: the caller asks only about things that fly.</para>
/// <para>Game-free arithmetic: a next game needs its own distances, its own sun and its own targets.</para>
/// </summary>
public static class OverHorizonRule
{
    /// <summary>The share of days a band must be open on a path to be used.</summary>
    public const double LeastOpenShare = 0.5;
    /// <summary>The lowest band it sends on, in kHz: no radar of this kind works as low as 1.8 MHz.</summary>
    public const int LowestKHz = 3500;
    const double MetresAtOneMHz = 299.792458;

    /// <summary>A target's size as a gain over a plain antenna, in dB for one square metre: 4π ÷ wavelength².</summary>
    public static double SquareMetreDb(double megahertz)
    {
        double wavelength = MetresAtOneMHz / megahertz;
        return 10.0 * Math.Log10(4.0 * Math.PI / (wavelength * wavelength));
    }

    /// <summary>How far one square metre's echo stands over what is wanted, in dB, on one band.</summary>
    public static double MarginDb(OverHorizonFigures set, double megahertz, double oneWayLossDb, double noiseDbwPerHz) =>
        set.PowerDbw + set.SendDbi + set.ReceiveDbi + 10.0 * Math.Log10(set.DwellSeconds) + SquareMetreDb(megahertz) - 2.0 * oneWayLossDb - set.LossDb - noiseDbwPerHz - set.WantedDb;

    /// <summary>
    /// The median man-made noise of a residential place, Fam = c − d log f (f in MHz), in dB above kT₀ (slice 35 of the 6 Dec 2026 round, GAT12):
    /// Recommendation ITU-R P.372-18 (09/2026), §6.1.1, eq. (17), Table 1, residential c = 72.5, d = 27.7. Our HF tables were made for a quiet
    /// rural site (c = 53.6, d = 28.6), about 20 dB lower across HF.
    /// </summary>
    public const double ResidentialC = 72.5, ResidentialD = 27.7;

    /// <summary>kT₀ at the reference 290 K, in dBW/Hz: 10 log(1.380649 × 10⁻²³ × 290) = −203.98, as P.372 rounds it.</summary>
    public const double ReferenceNoiseDbwPerHz = -204.0;

    /// <summary>A residential place's man-made noise, dBW/Hz, at this frequency.</summary>
    public static double ResidentialNoiseDbwPerHz(double megahertz) => ResidentialC - ResidentialD * Math.Log10(Math.Max(0.01, megahertz)) + ReferenceNoiseDbwPerHz;

    /// <summary>Two noises together, in dB: their powers summed, so the louder rules and two equal ones stand 3 dB above either.</summary>
    public static double PowerSumDb(double a, double b) => 10.0 * Math.Log10(Math.Pow(10.0, a / 10.0) + Math.Pow(10.0, b / 10.0));

    /// <summary>
    /// The best band for a patch so far away, with the hour and the latitude of the place half-way there, where the sky is met. A receiver beside a town
    /// (<paramref name="residential"/>, GAT12) hears the town's noise power-summed with the sky's: it counts most where the sky is quiet.
    /// </summary>
    /// <remarks>An array with the sea in front (<paramref name="seaFronts"/>: 0, 1 or both halves; GAT13) gains <see cref="SeaFrontRule.GainDb"/> for each
    /// half at the look's takeoff angle.</remarks>
    public static OverHorizonPatch Look(HfTable table, OverHorizonFigures set, double yearFraction, double sunspots, double midLatitude, double km, double localHour,
        bool residential = false, int seaFronts = 0)
    {
        double takeoff = seaFronts > 0 ? Skywave.TakeoffDegrees(km) : 0.0;
        OverHorizonPatch best = OverHorizonPatch.Shut;
        for (int band = 0; band < table.BandsKHz.Count; band++)
        {
            int kHz = table.BandsKHz[band];
            if (kHz < LowestKHz) continue;
            HfConditions sky = table.Look(band, yearFraction, sunspots, midLatitude, km, localHour);
            if (sky.LossDb is not { } loss || sky.OpenShare < LeastOpenShare) continue;
            double noise = residential ? PowerSumDb(sky.NoiseDbwPerHz, ResidentialNoiseDbwPerHz(kHz / 1000.0)) : sky.NoiseDbwPerHz;
            double margin = MarginDb(set, kHz / 1000.0, loss, noise) + (seaFronts > 0 ? seaFronts * SeaFrontRule.GainDb(kHz / 1000.0, takeoff) : 0.0);
            if (margin > best.MarginDb) best = new OverHorizonPatch(margin, kHz);
        }
        return best;
    }

    /// <summary>Whether a place so far off, on this bearing, lies in the part of the planet it looks at.</summary>
    public static bool InView(double km, double bearingDegrees, double facingDegrees, double quarterDegrees, double nearestKm, double farthestKm) =>
        km >= nearestKm && km <= farthestKm && Math.Abs(Off(bearingDegrees, facingDegrees)) <= quarterDegrees / 2.0;

    /// <summary>A bearing in whole degrees clockwise from north, always three figures as radar people write it: "045°"; north is "000°".</summary>
    public static string BearingWords(double degrees) => (((int)Math.Round(degrees) % 360 + 360) % 360).ToString("000") + "°";

    /// <summary>One bearing from another, -180 to 180.</summary>
    public static double Off(double bearingDegrees, double fromDegrees)
    {
        double off = (bearingDegrees - fromDegrees) % 360.0;
        return off > 180.0 ? off - 360.0 : off < -180.0 ? off + 360.0 : off;
    }

    /// <summary>
    /// What less electricity costs, in dB, or null where it is too little to work at all: the power it sends goes with what it is given, up to its full share. A receiver sends
    /// nothing, so it works or it does not.
    /// </summary>
    public static double? PowerLossDb(double watts, double leastWatts, double fullWatts) =>
        watts < leastWatts ? null : watts >= fullWatts ? 0.0 : 10.0 * Math.Log10(fullWatts / Math.Max(1.0, watts));

    /// <summary>
    /// When a thing flying in is first followed, in hours before it lands, and for how many of the hours from then on it is out of sight.
    /// <paramref name="seen"/> is asked about each whole hour before its landing, 0 for the landing itself.
    /// </summary>
    public static OverHorizonWatch Follow(int mostHours, Func<int, bool> seen)
    {
        int first = -1, last = 0, unseen = 0;
        for (int hour = mostHours; hour >= 0; hour--)
        {
            bool now = seen(hour);
            if (now && first < 0) first = hour;
            if (first < 0) continue;
            if (now) last = hour;
            else unseen++;
        }
        return new OverHorizonWatch(first, last, unseen);
    }
}

/// <summary>When a raid on its way in is first and last followed, in hours before it lands, and how many hours between its first sight and its landing it is not. Never: first is below 0.</summary>
public readonly record struct OverHorizonWatch(int FirstHour, int LastHour, int UnseenHours)
{
    public bool Ever => FirstHour > 0;
}

using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// The very low frequencies, 3 to 30 kHz, along the Earth (Radio 0.496.0; docs/development/submarine-signals.md, VL1 to VL4). Game-free.
/// <para><b>The signal</b> [I: the agent's simplification of the textbook waveguide picture, which ITU-R P.684-8 treats fully and which was not opened]:
/// the wave travels in the duct between the ground and the ionosphere's D layer, so its power spreads through a ring round the planet, as wide as the
/// duct is high, whose length is 2πR·sin(d/R). It falls as 1/sin(d/R), not as the square of distance, and gathers again towards the far side, as
/// real VLF does. Along the way it loses so many dB per 1,000 km [S: 2 to 3 dB, Wikipedia's Very low frequency].</para>
/// <para><b>The noise</b>: the sky's, from lightning far away, far above any receiver's own [S]. It is ITU-R P.372's noise field for a short vertical
/// aerial, En = Fa + 20·log f(MHz) + 10·log b(Hz) − 95.5 dB(µV/m) [S: the formula; the figure Fa itself is authored, as P.372's figure for it was
/// not read]. With the sky's noise the limit, a small loop and a large one hear alike: signal and noise both come through the aerial, so the sum is
/// worked in field strengths and the receiver's aerial never enters it.</para>
/// <para><b>The speed</b>: a VLF aerial is electrically tiny and tuned very sharp [S: 50 to 100 Hz wide], and a station sends no faster than its
/// aerial's width allows [I: about a bit a second per hertz, an approximation].</para>
/// </summary>
public static class VlfRule
{
    /// <summary>The impedance of free space, ohms: field strength from power flux, E² = S·η.</summary>
    const double FreeSpaceOhms = 376.73;

    /// <summary>
    /// The field strength a station gives at a distance, in dB(µV/m). <paramref name="radiatedWatts"/> is what its aerial radiates; the distance is
    /// along the surface, on a planet of radius <paramref name="earthRadiusKm"/>. Closer than one duct height the ring is taken at that width, so the
    /// figure stays finite beside the station [A: a simplification; there the ground wave rules].
    /// </summary>
    public static double FieldDbuv(double radiatedWatts, double distanceKm, double earthRadiusKm, double ductHeightKm, double lossDbPer1000Km)
    {
        if (radiatedWatts <= 0 || earthRadiusKm <= 0 || ductHeightKm <= 0) return double.NegativeInfinity;
        double d = Math.Max(distanceKm, 0.0);
        double ringKm = 2.0 * Math.PI * earthRadiusKm * Math.Sin(Math.Min(d, Math.PI * earthRadiusKm) / earthRadiusKm);
        // Near the station and near its far point the ring is no narrower than the duct is high, as the wave cannot gather to a point.
        ringKm = Math.Max(ringKm, ductHeightKm);
        double fluxWattsPerSquareMetre = radiatedWatts / (ringKm * 1000.0 * ductHeightKm * 1000.0);
        double fieldDbuv = 10.0 * Math.Log10(fluxWattsPerSquareMetre * FreeSpaceOhms) + 120.0;
        return fieldDbuv - lossDbPer1000Km * d / 1000.0;
    }

    /// <summary>The sky's noise field in a receiver's width, dB(µV/m), by ITU-R P.372's formula for a short vertical aerial.</summary>
    public static double NoiseDbuv(double faDb, double frequencyKHz, double bandwidthHz) =>
        faDb + 20.0 * Math.Log10(frequencyKHz / 1000.0) + 10.0 * Math.Log10(Math.Max(bandwidthHz, 1e-3)) - 95.5;

    /// <summary>What a link has to spare at the surface, in dB: the signal over the sky's noise in the mode's width, less what the mode needs.</summary>
    public static double MarginDb(in VlfLink link, double distanceKm) =>
        FieldDbuv(link.RadiatedWatts, distanceKm, link.EarthRadiusKm, link.DuctHeightKm, link.LossDbPer1000Km)
        - NoiseDbuv(link.FaDb, link.FrequencyKHz, link.ModeBandwidthHz) - link.RequiredSnrDb;

    /// <summary>
    /// How far a station is heard, in km along the surface: the nearest distance at which its margin falls below nought, or half the planet's
    /// circumference where it is heard everywhere. The margin is not steady with distance (the wave gathers again towards the far side), so it is
    /// looked at in <paramref name="steps"/> steps out to the far point; a station heard at its far point but not before is reach-limited still.
    /// Worked once a station changes, never by the tick.
    /// </summary>
    public static double ReachKm(in VlfLink link, int steps = 200)
    {
        double far = Math.PI * link.EarthRadiusKm;
        if (MarginDb(link, 0.0) < 0.0) return 0.0;
        double last = 0.0;
        for (int i = 1; i <= steps; i++)
        {
            double d = far * i / steps;
            if (MarginDb(link, d) < 0.0)
            {
                // Halve the last step to a kilometre.
                double lo = last, hi = d;
                while (hi - lo > 1.0)
                {
                    double mid = (lo + hi) / 2.0;
                    if (MarginDb(link, mid) >= 0.0) lo = mid;
                    else hi = mid;
                }
                return lo;
            }
            last = d;
        }
        return far;
    }

    /// <summary>Whether a station whose reach is <paramref name="reachKm"/> is heard everywhere on its planet.</summary>
    public static bool Everywhere(double reachKm, double earthRadiusKm) => reachKm >= Math.PI * earthRadiusKm - 1.0;

    /// <summary>Whether a mode fits a station's aerial: its width no wider than the aerial's (the antenna sets the speed).</summary>
    public static bool Fits(double modeBandwidthHz, double antennaBandwidthHz) => modeBandwidthHz <= antennaBandwidthHz + 1e-6;

    /// <summary>How long a message takes on the air, in seconds, at a mode's rate in bits a second.</summary>
    public static double AirSeconds(double bytes, double bitsPerSecond) => bitsPerSecond <= 0 ? double.PositiveInfinity : bytes * 8.0 / bitsPerSecond;

    /// <summary>
    /// Morse's rate in bits a second for <paramref name="wordsPerMinute"/>: the standard word PARIS is 50 dot lengths, and a character carries about a
    /// byte [A: an approximation, so a letter's size in bytes gives its time on the key]. 18 words a minute is 90 characters a minute.
    /// </summary>
    public static double MorseBitsPerSecond(double wordsPerMinute) => wordsPerMinute * 5.0 * 8.0 / 60.0;

    // ---- Sea water ----

    /// <summary>The permeability of free space, H/m.</summary>
    const double Mu0 = 4e-7 * Math.PI;

    /// <summary>Skin depth in metres, δ = 1/√(π f μ₀ σ) [textbook form]: where a wave's field falls to 1/e.</summary>
    public static double SkinDepthMetres(double frequencyHz, double siemensPerMetre) =>
        1.0 / Math.Sqrt(Math.PI * frequencyHz * Mu0 * siemensPerMetre);

    /// <summary>The loss in dB for each metre of sea water: 8.69 dB a skin depth (20·log e).</summary>
    public static double LossDbPerMetre(double frequencyHz, double siemensPerMetre) =>
        20.0 * Math.Log10(Math.E) / SkinDepthMetres(frequencyHz, siemensPerMetre);
}

/// <summary>A VLF station's figures as one link uses them: the station's, the mode's and the planet's.</summary>
public readonly record struct VlfLink(
    double RadiatedWatts, double FrequencyKHz, double ModeBandwidthHz, double RequiredSnrDb,
    double FaDb, double EarthRadiusKm, double DuctHeightKm, double LossDbPer1000Km);

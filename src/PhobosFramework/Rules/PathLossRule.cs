using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A radio wave's loss on its way, in the plainest forms every radio and radar sum of ours starts from (GAT6 in
/// docs/development/frameworks-to-gather-2026-12-06.md: moved from the Radio Framework's <c>Propagation</c>, which now forwards here, so the
/// radar sum in <see cref="RadarRule"/> can sit in the Framework core where the vehicles reach it). Game-free arithmetic.
/// </summary>
public static class PathLossRule
{
    /// <summary>
    /// 20 log10(4π × 10⁹ / c) for distance in km and frequency in MHz: 32.45 dB. The radio design quotes 32.44; both are in common use
    /// (radio-reference-checks.md).
    /// </summary>
    public const double FreeSpaceConstantDb = 32.45;

    /// <summary>
    /// Below this distance the far-field formula is meaningless; the loss is clamped to the 1 m value so two radios on neighbouring cells
    /// never show a negative path loss.
    /// </summary>
    public const double MinimumDistanceMetres = 1.0;

    /// <summary>Free-space path loss in dB: 20 log10 d(km) + 20 log10 f(MHz) + 32.45.</summary>
    public static double FreeSpaceDb(double metres, double megahertz)
    {
        if (megahertz <= 0) throw new ArgumentOutOfRangeException(nameof(megahertz), "Frequency must be positive.");
        var km = Math.Max(metres, MinimumDistanceMetres) / 1000.0;
        return 20.0 * Math.Log10(km) + 20.0 * Math.Log10(megahertz) + FreeSpaceConstantDb;
    }

    /// <summary>
    /// The radio horizon between two antennas over smooth ground, in metres: 4.12 (sqrt h1 + sqrt h2) km with the heights in metres, the
    /// line of sight under the usual four-thirds Earth radius for VHF and UHF (ITU-R P.526 treats the same smooth Earth). Diffraction
    /// beyond the horizon is left out, a labelled simplification.
    /// </summary>
    public static double RadioHorizonMetres(double heightAMetres, double heightBMetres) =>
        4120.0 * (Math.Sqrt(Math.Max(0.0, heightAMetres)) + Math.Sqrt(Math.Max(0.0, heightBMetres)));
}

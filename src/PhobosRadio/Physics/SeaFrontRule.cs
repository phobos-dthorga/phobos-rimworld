using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// The sea in front of an over-the-horizon array (slice 36 of the 6 Dec 2026 round; GAT13 in docs/development/frameworks-to-gather-2026-12-06.md). For
/// upright elements on the ground, the far field at a low elevation is the direct wave plus its reflection off the ground in front, many
/// wavelengths out, which no wire mat under the array reaches: the power factor is |1 + Γv|², where Γv is the Fresnel reflection coefficient for
/// vertical polarisation over a ground of relative permittivity εr and conductivity σ:
/// Γv = (εc sin ψ − √(εc − cos² ψ)) ÷ (εc sin ψ + √(εc − cos² ψ)), with εc = εr − j 60 λ σ (λ in metres).
/// Sea water conducts so well that the low angles keep nearly the 6 dB of a perfect ground; dry land cancels them. The grounds are those of
/// ITU-R P.527-6, Figure 24, as our HF record reads them: sea water εr 70, σ 5 S/m; medium dry ground εr 15, σ 0.001 S/m.
/// <para>A two-ray sum over flat, smooth ground [A]: it leaves out the Earth's curve, which weakens the reflection only below about a degree,
/// where the radar never looks, and the sea's roughness, small at HF. Game-free and tested.</para>
/// </summary>
public static class SeaFrontRule
{
    public const double SeaPermittivity = 70, SeaConductivity = 5;
    public const double LandPermittivity = 15, LandConductivity = 0.001;
    const double MetresAtOneMHz = 299.792458;

    /// <summary>What a ground adds toward this elevation for an upright element standing on it, in dB (6 over a perfect ground).</summary>
    public static double GroundDb(double permittivity, double conductivity, double megahertz, double elevationDegrees)
    {
        double lambda = MetresAtOneMHz / Math.Max(0.01, megahertz);
        double er = permittivity, ei = -60.0 * lambda * conductivity;
        double psi = Math.Max(0.01, elevationDegrees) * Math.PI / 180.0, s = Math.Sin(psi), c = Math.Cos(psi);
        (double rr, double ri) = Sqrt(er - c * c, ei);
        double ar = er * s, ai = ei * s;
        (double gr, double gi) = Divide(ar - rr, ai - ri, ar + rr, ai + ri);
        double power = (1 + gr) * (1 + gr) + gi * gi;
        return 10.0 * Math.Log10(Math.Max(1e-12, power));
    }

    /// <summary>What the sea in front gains over inland ground toward this elevation, in dB: never below 0, as an inland array keeps today's gain.</summary>
    public static double GainDb(double megahertz, double elevationDegrees) =>
        Math.Max(0.0, GroundDb(SeaPermittivity, SeaConductivity, megahertz, elevationDegrees) - GroundDb(LandPermittivity, LandConductivity, megahertz, elevationDegrees));

    static (double, double) Sqrt(double re, double im)
    {
        double modulus = Math.Sqrt(re * re + im * im);
        double r = Math.Sqrt((modulus + re) / 2.0), i = Math.Sqrt(Math.Max(0.0, (modulus - re) / 2.0));
        return (r, im < 0 ? -i : i);
    }

    static (double, double) Divide(double ar, double ai, double br, double bi)
    {
        double d = br * br + bi * bi;
        return ((ar * br + ai * bi) / d, (ai * br - ar * bi) / d);
    }
}

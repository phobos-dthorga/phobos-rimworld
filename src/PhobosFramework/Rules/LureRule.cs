using System;

namespace Phobos.Framework.Rules;

/// <summary>What a guided weapon homes on (ACM10 in docs/development/aircraft-countermeasures.md).</summary>
public enum SeekerKind
{
    /// <summary>Nothing a decoy fools: unguided, or guided from the launcher (command, laser).</summary>
    None,
    /// <summary>Heat: flares lure it.</summary>
    Heat,
    /// <summary>A radar's echo: chaff lures it.</summary>
    Radar,
    /// <summary>A transmitter's own signal, a radar's or a jammer's (Framework 0.919.0): nothing dropped fools it.</summary>
    Emitter,
}

/// <summary>
/// Whether a salvo of flares and chaff lures what comes for an aircraft (slice 12 of the 6 Dec 2026 round; ACM11 to ACM13 in
/// docs/development/aircraft-countermeasures.md): one rule for a map and the world map alike. A guided weapon gets one roll a salvo: each
/// flare (against heat) or chaff bundle (against radar) in it may lure it on its own, so a longer programme lures more surely; fired late,
/// by eye, without a warning receiver's cue, it lures less. An unguided rocket may go for a flare instead, less often. Every figure is
/// [authored] and lives on the air combat rules; Potemkin Villager's own flares lure at 0.8 a salvo of twelve, a yardstick, not a source.
/// A flare must outshine the engine it covers, so an open afterburner makes each of them worth less (Framework 0.931.0, <see cref="SignatureRule.FlareWorth"/>),
/// and shields that hide part of the engine's heat make each worth more (Framework 0.1000.0).
/// </summary>
public static class LureRule
{
    /// <summary>The chance one salvo lures a guided weapon of this seeker: 1 − (1 − each)^bundles of the kind that fools it, by the late factor without a cue.</summary>
    /// <param name="heat">How hot its engines are from behind now, against full power without an afterburner.</param>
    /// <param name="hidden">The share of that heat which shields hide.</param>
    public static double Chance(SeekerKind seeker, int flares, int chaff, bool cued, double perFlare, double perChaff, double lateFactor, double heat = 1, double hidden = 0)
    {
        int bundles = seeker switch
        {
            SeekerKind.Heat => flares,
            SeekerKind.Radar => chaff,
            _ => 0,
        };
        double each = seeker == SeekerKind.Heat ? perFlare * SignatureRule.FlareWorth(heat, hidden) : perChaff;
        double chance = Each(bundles, each);
        return cued ? chance : chance * Clamp01(lateFactor);
    }

    /// <summary>The chance an unguided rocket goes for one of this many flares instead (ACM12).</summary>
    public static double RocketChance(int flares, double perFlare) => Each(flares, perFlare);

    /// <summary>What is left of a hit chance once a salvo has had its roll: as an expected value, for a sum that multiplies factors.</summary>
    public static double HitFactor(double lureChance) => 1.0 - Clamp01(lureChance);

    static double Each(int count, double each) => count <= 0 ? 0.0 : 1.0 - Math.Pow(1.0 - Clamp01(each), count);

    static double Clamp01(double value) => value < 0.0 ? 0.0 : value > 1.0 ? 1.0 : value;
}

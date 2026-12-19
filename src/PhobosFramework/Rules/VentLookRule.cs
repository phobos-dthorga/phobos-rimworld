using System;

namespace Phobos.Framework.Rules;

/// <summary>What gas let out to the open air is seen as (Framework 0.810.0, FX3 of docs/development/more-effects.md).</summary>
public enum VentLook
{
    /// <summary>Colder than the air: the air's own water condenses into a white fog that drifts downwind.</summary>
    Fog,
    /// <summary>Hotter than the air: it rises as shimmer.</summary>
    Shimmer,
    /// <summary>At about the air's heat: a short jet of shimmer only, so there is always something to see (a simplification).</summary>
    Jet,
}

/// <summary>
/// How gas let out or leaking looks, game-free (Framework 0.810.0, slice fx-s1, the owner's card fx-vent-look: "Honest, and always something").
/// Most gases we hold (hydrogen, nitrogen, oxygen, carbon dioxide) cannot be seen: what is seen is the air's own water, fogging where cold gas
/// chills it, and the shimmer of hot gas rising [C]. The figures are authored looks [A], tuned by eye.
/// </summary>
public static class VentLookRule
{
    /// <summary>How far from the air's heat a gas must be to fog or shimmer, kelvin [A]: closer than this it shows only the jet.</summary>
    public const double SeenBeyondKelvin = 5;

    /// <summary>The fewest and most puffs a holder let out at once makes [A].</summary>
    public const int FewestPuffs = 4, MostPuffs = 24;

    /// <summary>What gas at <paramref name="gasKelvin"/> let out into air at <paramref name="airKelvin"/> looks like.</summary>
    public static VentLook Look(double gasKelvin, double airKelvin)
    {
        double difference = gasKelvin - airKelvin;
        if (difference <= -SeenBeyondKelvin) return VentLook.Fog;
        if (difference >= SeenBeyondKelvin) return VentLook.Shimmer;
        return VentLook.Jet;
    }

    /// <summary>
    /// The puffs for <paramref name="moles"/> let out at once: more for more gas, by its logarithm, since a small holder's few moles and a
    /// big one's thousands must both read on screen; none for none.
    /// </summary>
    public static int Puffs(double moles)
    {
        if (moles <= 0 || double.IsNaN(moles)) return 0;
        double puffs = FewestPuffs + 4 * Math.Log10(1 + moles);
        return (int)Math.Clamp(Math.Round(puffs), FewestPuffs, MostPuffs);
    }

    /// <summary>
    /// How much of a leak's white wisp shows, 0 to 1, by the air's wetness 0 to 1 (rain, fog, damp ground): a little in dry air, most in wet
    /// [A]. Ammonia let out into moist air makes a visible cloud [C]; a leak seen only as shimmer passes no wetness here.
    /// </summary>
    public static double Wisp(double wetness) => 0.25 + 0.75 * Math.Clamp(wetness, 0, 1);
}

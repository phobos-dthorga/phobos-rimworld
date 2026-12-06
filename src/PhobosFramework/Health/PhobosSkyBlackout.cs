using System;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// What a large nuclear burst does to the sky over it (Framework 0.510.0; docs/development/nuclear-pulse-and-radio.md, PU8; the owner's cards of
/// 7 Dec 2026): it ionises the low layer of the ionosphere, which soaks up HF passing through it, worst on the low bands, then fades over hours
/// (Glasstone and Dolan 1977, §10.78, §10.102 to §10.104). A weapon carries this on its Def; the radio reads it through <see cref="SkyBlackouts"/>.
/// <para>A small burst carries none: near the ground its ionisation is "both localized and short-lived" (§10.24), and the owner chose the honest
/// strength (card 3). Every figure is authored after the sources' ranges.</para>
/// </summary>
public class PhobosSkyBlackout : DefModExtension
{
    /// <summary>How far from the burst the sky soaks up HF at all, in kilometres on the radio's HF scale.</summary>
    public float radiusKm = 400f;
    /// <summary>The added loss straight over the burst at its start, in dB, for a 10 MHz signal; a signal of f MHz takes this times (10/f)².</summary>
    public float peakDbAt10MHz = 12f;
    /// <summary>The hours in which the added loss falls to about a third (an e-fold): lower bands, starting higher, take longer to come back.</summary>
    public float fadeHours = 2f;
    /// <summary>For a weapon whose yield the player sets (Dubs Rimatomics): the yield these figures are written for. Another yield scales the loss
    /// by the yield's ratio squared, standing for the threshold a burst's debris must rise past to reach the layer [authored], and the radius by
    /// its cube root, as blast radii scale. 0: as written.</summary>
    public float referenceYield;

    /// <summary>Below this many dB over the burst at 10 MHz a blackout is not worth keeping.</summary>
    public const float LeastDb = 1f;

    public PhobosSkyBlackout ForYield(float yield)
    {
        if (referenceYield <= 0f || yield <= 0f || yield == referenceYield) return this;
        float ratio = yield / referenceYield;
        var scaled = (PhobosSkyBlackout)MemberwiseClone();
        scaled.peakDbAt10MHz = peakDbAt10MHz * ratio * ratio;
        scaled.radiusKm = radiusKm * Mathf.Pow(ratio, 1f / 3f);
        scaled.referenceYield = 0f;
        return scaled;
    }

    /// <summary>Whether it is strong enough to matter.</summary>
    public bool Matters => peakDbAt10MHz >= LeastDb && radiusKm > 0f && fadeHours > 0f;

    public static PhobosSkyBlackout? Of(Def? def) => def?.modExtensions == null ? null : def.GetModExtension<PhobosSkyBlackout>();
}

/// <summary>
/// Where a large burst tells the radio its sky went dark (Framework 0.510.0, PU8): the strike's own code calls <see cref="Tell"/>, and the radio,
/// when it is loaded, listens on <see cref="Happened"/>. Nothing is kept here.
/// </summary>
public static class SkyBlackouts
{
    /// <summary>A burst at a world tile darkened the sky: its figures, and words naming what it was, for the log.</summary>
    public static event Action<PlanetTile, PhobosSkyBlackout, string>? Happened;

    /// <summary>Tells whoever listens. Never throws: a fault is logged, and the strike carries on.</summary>
    public static void Tell(PlanetTile tile, PhobosSkyBlackout? sky, string source)
    {
        if (!tile.Valid || sky is not { Matters: true } || Happened == null) return;
        try
        {
            Happened(tile, sky, source);
        }
        catch (Exception error)
        {
            FrameworkMod.Logger.Error("A burst's sky blackout (" + source + ") failed; the strike carries on. " + error);
        }
    }
}

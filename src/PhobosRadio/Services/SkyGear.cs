using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>An antenna that is pointed at what stands above, as one end of a link has it: its gain, whether its waves are round, and the noise figure of a
/// receiving amplifier of its own, or null for its radio's. One that is not turned hears <paramref name="EdgeLossDb"/> less at the horizon than overhead.</summary>
public readonly record struct SkyGear(float GainDbi, bool Circular, float? NoiseFigureDb = null, float EdgeLossDb = 0f)
{
    /// <summary>How it hears by height: alike where it is pointed, less low down where it lies flat.</summary>
    public Physics.SkyShape Shape => EdgeLossDb > 0f ? Physics.SkyShape.Flat : Physics.SkyShape.Even;
}

/// <summary>
/// An antenna that is pointed at the sky, put on whatever carries it (Radio 0.169.0; docs/development/radio-orbit-gear.md, SG7 and SG8): the hand-pointed
/// beam, an item beside a hand-held, and a vehicle's satellite dome, a fitting beside its dual-band radio. The satellite manpack has its own, in its radio
/// (<see cref="CompProperties_Radio.skyAtRest"/>).
/// </summary>
public class SkyGearExtension : DefModExtension
{
    public float gainDbi;
    /// <summary>Whether it sends and hears round waves, as satellites do. A straight one loses 3 dB to them.</summary>
    public bool circular;
    /// <summary>The noise figure of a receiving amplifier at the antenna, in dB; left out, the radio's own counts.</summary>
    public float? noiseFigureDb;
    /// <summary>For one that lies flat and is never turned (Radio 0.183.0): how much less it hears at the horizon than overhead, in dB. 0: it is kept pointed.</summary>
    public float edgeLossDb;

    public SkyGear Gear => new(gainDbi, circular, noiseFigureDb, edgeLossDb);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (gainDbi <= 0) yield return "SkyGearExtension needs a gain above 0 dBi: less than that points nowhere";
        if (noiseFigureDb is <= 0) yield return "SkyGearExtension: noiseFigureDb must be above 0";
        if (edgeLossDb < 0) yield return "SkyGearExtension: edgeLossDb must not be below 0";
    }
}

/// <summary>What a person on foot can point at the sky (Radio 0.169.0, SG6 and SG8): a satellite manpack's own antenna, or a hand-pointed beam beside a
/// hand-held. Both only at rest; whoever asks says whether they are.</summary>
public static class HandSkyGear
{
    /// <summary>The antenna this radio brings itself and sets up at rest (the satellite manpack), or null.</summary>
    public static SkyGear? Own(CompProperties_Radio props) =>
        props is { skyAtRest: true, skyGainDbi: { } gain } ? new SkyGear(gain, Circular: true) : null;

    /// <summary>The antenna this item is, to point by hand, or null.</summary>
    public static SkyGear? Beam(Thing item) => item.def.category == ThingCategory.Item ? item.def.GetModExtension<SkyGearExtension>()?.Gear : null;

    /// <summary>Whether a hand-pointed beam can be plugged into this radio: a hand-held on VHF or UHF with no antenna of its own for the sky.</summary>
    public static bool TakesBeam(CompProperties_Radio props) =>
        !props.isStation && props.skyGainDbi == null && props.bands.Exists(band => band.path != BandPath.Hf);

    /// <summary>The best hand-pointed beam a person carries in their inventory, or null.</summary>
    public static SkyGear? BeamOn(Pawn pawn)
    {
        SkyGear? best = null;
        if (pawn.inventory?.innerContainer is not { } carried) return null;
        for (int i = 0; i < carried.Count; i++)
            if (Beam(carried[i]) is { } beam && (best == null || beam.GainDbi > best.Value.GainDbi)) best = beam;
        return best;
    }
}

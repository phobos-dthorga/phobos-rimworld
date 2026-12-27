using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The colony's noise at a place in words (Radio 0.158.0; docs/development/radio-machine-noise.md, row MN12): how far it lifts the noise an antenna
/// there hears anyway, on the band it is for, and which machine makes the most of it. Presentation only: the figures are the net's own.
/// </summary>
public static class NoiseText
{
    /// <summary>Under this many dB of lift a place is quiet, under the next a little noisy, then noisy, then very noisy. Authored.</summary>
    private const double Quiet = 3.0, LittleNoisy = 10.0, Noisy = 20.0;
    /// <summary>A receiver's own noise figure for the comparison, in dB: a usual station's, with no preamplifier. Authored.</summary>
    private const double UsualNoiseFigureDb = 6.0;

    /// <summary>How far the colony lifts what an antenna of this type hears at a cell, in dB, and the noise there in dBm in a voice channel.</summary>
    public static (double LiftDb, double NoiseDbm) At(Map map, IntVec3 cell, ThingDef def)
    {
        BandDef? band = BandOf(def);
        LocalNoise local = RadioNet.For(map).LocalNoiseAt(cell);
        double noise = local.HeardDbm(NoiseService.Slopes, MHzOf(band), def.GetCompProperties<CompProperties_Antenna>()?.noiseExtraDb ?? 0f);
        if (double.IsNegativeInfinity(noise)) return (0.0, noise);
        double width = NoiseFloor.ReferenceBandwidthHz, quiet = NoiseFloor.ThermalDbm(width, UsualNoiseFigureDb), lifted = NoiseFloor.TotalDbm(width, UsualNoiseFigureDb, noise);
        if (band is { path: BandPath.Hf })
        {
            // On HF the air itself is noisy, so a colony has to be louder to matter.
            quiet = HfService.FloorWithAtmosphereDbm(quiet, band, map.Tile, width);
            lifted = HfService.FloorWithAtmosphereDbm(lifted, band, map.Tile, width);
        }
        return (lifted - quiet, noise);
    }

    private static double MHzOf(BandDef? band) => band?.centreMHz ?? 146.0;

    private static BandDef? BandOf(ThingDef def)
    {
        if (def.GetCompProperties<CompProperties_Antenna>() is { bands.Count: > 0 } antenna) return antenna.bands[0];
        return def.GetCompProperties<CompProperties_Radio>() is { bands.Count: > 0 } radio ? radio.bands[0] : null;
    }

    /// <summary>One line on the noise at a place: in words, with the figures in the Operator and Engineer display modes.</summary>
    public static string Line(double liftDb, double noiseDbm)
    {
        string words = (liftDb < Quiet ? "PhobosRadio_NoiseQuiet" : liftDb < LittleNoisy ? "PhobosRadio_NoiseLittle" : liftDb < Noisy ? "PhobosRadio_NoiseNoisy"
            : "PhobosRadio_NoiseVery").Translate();
        return RadioMod.Settings.displayMode == DisplayMode.Plain || double.IsNegativeInfinity(noiseDbm) ? words
            : words + " " + "PhobosRadio_NoiseFigures".Translate(noiseDbm.ToString("0").Named("NOISE"), liftDb.ToString("0").Named("LIFT"));
    }

    public static Color Colour(double liftDb) => liftDb < LittleNoisy ? Color.white : liftDb < Noisy ? Color.yellow : new Color(1f, 0.5f, 0.35f);

    /// <summary>Which machine makes the most of the noise an antenna of this type would hear at a place, on the band it is for, and how far off it
    /// stands, or null where it is quiet.</summary>
    public static string? Loudest(Map map, IntVec3 cell, ThingDef def, double liftDb)
    {
        if (liftDb < Quiet || RadioNet.For(map).Noise.LoudestAt(cell, RadioMod.Settings.metresPerCell, MHzOf(BandOf(def))) is not { } loudest) return null;
        if (Seen.Wants("radio.noise-culprit", loudest.Machine))
            Seen.Note("radio.noise-culprit", loudest.Machine, loudest.Machine.def.label + " at " + cell.DistanceTo(loudest.Machine.Position).ToString("0") + " cells");
        return (loudest.Share > 0.5 ? "PhobosRadio_NoiseMostlyFrom" : "PhobosRadio_NoiseLoudest").Translate(loudest.Machine.LabelShort.Named("MACHINE"),
            cell.DistanceTo(loudest.Machine.Position).ToString("0").Named("CELLS"));
    }

    /// <summary>Both lines for a standing antenna, for its inspect pane.</summary>
    public static string Inspect(Thing antenna)
    {
        (double lift, double noise) = At(antenna.Map, antenna.Position, antenna.def);
        string line = Line(lift, noise);
        if (Loudest(antenna.Map, antenna.Position, antenna.def, lift) is { } loudest) line += " " + loudest;
        return HfStorms.Line(BandOf(antenna.def), antenna.Map.Tile) is { } storm ? line + "\n" + storm : line;
    }
}

using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What a hop with an end above the planet is, for its antennas: how high the other end stands at each end on the ground (NaN for an end that is up
/// there itself, which aims at the planet), and which ends are satellites, whose waves are round.</summary>
public readonly record struct SkyHop(double ElevationARadians, double ElevationBRadians, bool SatelliteA, bool SatelliteB)
{
    /// <summary>A hop nothing is said about: every antenna hears it by its gain alone.</summary>
    public static readonly SkyHop None = new(double.NaN, double.NaN, true, true);

    public bool AnyOnGround => !double.IsNaN(ElevationARadians) || !double.IsNaN(ElevationBRadians);
}

/// <summary>
/// Antennas toward the sky (Radio 0.155.0; docs/development/radio-orbit-gear.md, SG1 to SG4): the one place a link to or from orbit reads an antenna's
/// gain by height, its polarisation, the quiet sky and a preamplifier at the antenna. Links along the ground never come here.
/// <para>On the setting "How fast a data link runs" at "One speed", every antenna hears alike at any height, as before (the owner, on the Decisions page, 3 Dec
/// 2026). So too while no Def gives the player an antenna that looks up: the rule and what answers it come together.</para>
/// <para>Cost: a few logarithms for each end of each band of a link to orbit, when such a link is worked out.</para>
/// </summary>
public static class SkyAntennas
{
    static bool? answered;

    /// <summary>Whether any building is an antenna that looks up. The Defs never change in play.</summary>
    static bool Answered
    {
        get
        {
            if (answered is { } known) return known;
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
                if (def.GetCompProperties<CompProperties_Antenna>() is { LooksUp: true }) return (answered = true).Value;
            return (answered = false).Value;
        }
    }

    /// <summary>Whether antennas hear by height now.</summary>
    public static bool Real => RadioMod.Settings.dataSpeed != DataSpeedChoice.Fixed && Answered;

    /// <summary>An end's gain toward something this high, in dBi; NaN for an end that is up there itself.</summary>
    public static double GainDbi(RadioEndpoint end, BandDef band, double elevationRadians)
    {
        SkyPattern pattern = end.PatternOn(band);
        return Real && !double.IsNaN(elevationRadians) ? pattern.GainAt(elevationRadians * 180.0 / System.Math.PI)
            : System.Math.Max(end.GainOn(band), pattern.GainDbi);
    }

    /// <summary>What a straight antenna at one end and a round one at the other lose, in dB: on VHF and up, where an end stands on the ground.</summary>
    public static double PolarisationDb(RadioEndpoint a, RadioEndpoint b, BandDef band, in SkyHop hop) =>
        Real && hop.AnyOnGround && band.path != BandPath.Hf && (hop.SatelliteA || a.Circular) != (hop.SatelliteB || b.Circular) ? SkyAntennaRule.PolarisationLossDb : 0.0;

    /// <summary>An end's side of a hop to or from orbit, and the noise figure its floor is worked out by.</summary>
    public static (EndSide Side, double NoiseFigureDb) Toward(RadioEndpoint end, BandDef band, in EndSide side, double elevationRadians, RadioRulesDef rules)
    {
        EndSide toward = side with { AntennaGainDbi = GainDbi(end, band, elevationRadians) };
        double kelvin = Real && end.LooksUp && band.path != BandPath.Hf && !double.IsNaN(elevationRadians)
            ? SkyAntennaRule.SkyKelvin(band.centreMHz, rules.skyKelvinAt408MHz, rules.skyGroundLeakKelvin) : SkyAntennaRule.GroundKelvin;
        if (!end.PreampOn(band) && kelvin == SkyAntennaRule.GroundKelvin) return (toward, end.NoiseFigureTowardSkyDb);
        // With a preamplifier at the antenna the desk's own adds nothing, so its radio's figure as built is taken.
        // The side of an end with a preamplifier at its antenna already leaves the cable out, so the cable is counted from its parts.
        double cable = side.FeedLossDb + end.ReceiveThroughAmplifiersDb, receiver = end.AntennaPreampDb > 0 ? end.Radio.Props.noiseFigureDb : end.NoiseFigureTowardSkyDb;
        double figure = SkyAntennaRule.NoiseFigureDb(receiver, cable, kelvin, end.AntennaPreampDb, rules.antennaPreampNoiseFigureDb);
        // The figure is then stated at the antenna: what arrives is not weakened by the cable as well. Sending is.
        return (end.AntennaPreampDb > 0 ? toward with { ReceiveOnlyLossDb = -side.FeedLossDb } : toward, figure);
    }

    /// <summary>What an end's antenna loses by looking along the ground rather than at something this high, in dB; 0 for one that looks up or is pointed.</summary>
    public static double OverheadLossDb(RadioEndpoint end, BandDef band, double elevationRadians) =>
        !Real || double.IsNaN(elevationRadians) || band.path == BandPath.Hf || end.SkyShape != SkyShape.Upright ? 0.0
            : System.Math.Max(0.0, end.GainOn(band) - GainDbi(end, band, elevationRadians));
}

using System;

namespace Phobos.Framework.Rules;

/// <summary>Why one aircraft's radar cannot jam another radar now, or that it can.</summary>
public enum RadarJamWhy
{
    None,
    /// <summary>It is told to be quiet or silent.</summary>
    NotOpen,
    /// <summary>Its own radar does not work.</summary>
    RadarOut,
    /// <summary>The other works on a frequency its own radar cannot send on.</summary>
    OutOfBand,
    BehindHorizon,
    BehindGround,
    /// <summary>The other is not where its radar looks.</summary>
    NotAhead,
}

/// <summary>What decides it: how it stands with the one that jams, both frequencies, and what lies between.</summary>
public readonly record struct RadarJamLook(bool Open, bool RadarWorks, double OwnMegahertz, double TheirMegahertz, double Metres, double HorizonMetres, bool GroundBetween, bool Ahead);

/// <summary>
/// An aircraft's own radar used to jam one other radar (JS17 in docs/development/vehicle-f35b-signature-sensors.md). Game-free, no roll.
/// <para>The physics is the one-way sum the radio and the radar already use: what leaves the jammer, its antenna's gain and the jammed radar's own toward it, less the
/// free-space loss (<see cref="PathLossRule.FreeSpaceDb"/>), spread over the band the jammed radar hops about in. What of it lies in each hertz stands so far
/// over the radar's own noise, and an echo falls with the fourth power of the distance, so the radar sees shorter by a fortieth of that in decades
/// (<see cref="RadarRule.RangeAfterLossMetres"/>).</para>
/// <para>A radar's antenna gathers most from where it points. It points at what it looks at, so whatever flies in line with the jammer is hidden best, and the
/// rest is hidden by what comes in from the side.</para>
/// </summary>
public static class RadarJamRule
{
    /// <summary>How far from its own frequency a radar can send, as a share of it [authored: 9,700 MHz covers about 8,500 to 10,900].</summary>
    public const double BandShare = 0.12;

    /// <summary>The band a radar hops about in, which a jammer that cannot tell where it is next must fill, in Hz [authored].</summary>
    public const double HopHertz = 200e6;

    /// <summary>A missile site's own antenna and receiver [authored], where the site's Def gives only how far it sees.</summary>
    public const double SiteGainDbi = 34.0, SiteNoiseFigureDb = 4.0;

    /// <summary>How much less an antenna gathers from the side than from where it points, in dB [authored].</summary>
    public const double AsideDb = 30.0;

    /// <summary>How near in line two things are, seen from the radar, for one beam to hold both, in degrees to either side [authored].</summary>
    public const double InLineDegrees = 5.0;

    /// <summary>No nearer than this, in metres: the sum is one of distance.</summary>
    const double NearestMetres = 50.0;

    /// <summary>Whether it can be jammed now, and if not why: the first thing that stands in the way.</summary>
    public static RadarJamWhy Judge(RadarJamLook look) =>
        !look.Open ? RadarJamWhy.NotOpen
        : !look.RadarWorks ? RadarJamWhy.RadarOut
        : !InBand(look.OwnMegahertz, look.TheirMegahertz) ? RadarJamWhy.OutOfBand
        : look.Metres > look.HorizonMetres ? RadarJamWhy.BehindHorizon
        : look.GroundBetween ? RadarJamWhy.BehindGround
        : !look.Ahead ? RadarJamWhy.NotAhead
        : RadarJamWhy.None;

    public static bool InBand(double ownMegahertz, double theirMegahertz) => Math.Abs(theirMegahertz - ownMegahertz) <= BandShare * ownMegahertz;

    /// <summary>Whether a radar that points at one of two bearings holds the other in its beam too.</summary>
    public static bool InLine(double bearingDegrees, double otherDegrees) => SensorRule.Covers(bearingDegrees, InLineDegrees * 2.0, otherDegrees);

    /// <summary>How far the jamming stands over the jammed radar's own noise, in dB; 0 where it is lost in it.</summary>
    /// <param name="inLine">Whether what the radar looks at lies in line with the jammer.</param>
    public static double RaiseDb(double watts, double gainDbi, double megahertz, double metres, bool inLine, double theirGainDbi = SiteGainDbi, double theirNoiseFigureDb = SiteNoiseFigureDb)
    {
        double here = RadarRule.Dbm(watts) + gainDbi + theirGainDbi - (inLine ? 0.0 : AsideDb) - PathLossRule.FreeSpaceDb(Math.Max(NearestMetres, metres), megahertz)
            - 10.0 * Math.Log10(HopHertz);
        double over = Math.Pow(10.0, (here - (-174.0 + theirNoiseFigureDb)) / 10.0);
        return 10.0 * Math.Log10(1.0 + over);
    }

    /// <summary>The share of its distance a radar still sees at under a noise raised so far.</summary>
    public static double SeesShare(double raiseDb) => RadarRule.RangeAfterLossMetres(1.0, raiseDb);
}

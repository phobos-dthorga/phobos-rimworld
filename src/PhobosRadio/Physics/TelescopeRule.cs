using System;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>
/// The sums of the huge radio telescopes (Radio 0.193.0; docs/development/radio-huge-telescopes.md). Game-free: the same sums the design's mock-up ran on.
/// <para>
/// <b>The physics</b> is the textbook's (Condon and Ransom, "Essential Radio Astronomy"): a dish of so much area and such noise hears down to 2kT ÷ A, less with the root of time and
/// width; the smallest thing it can tell apart is 70 times the wavelength over what it has lit, in degrees; a radar's echo falls with the fourth power of distance.
/// </para>
/// <para><b>Authored</b>: 65% of the perfect area; a receiver of 25 K; what a rock throws back (13%) and how fast it closes (10 km/s).</para>
/// </summary>
public static class TelescopeRule
{
    public const double Efficiency = 0.65, ReceiverK = 25, Boltzmann = 1.380649e-23, LightKms = 299792.458;
    /// <summary>What the net's noise figures are given for: their band's frequency, in MHz, and their width, in Hz.</summary>
    public const double HomeMHz = 145, HomeHz = 12500;
    /// <summary>How man-made noise falls with frequency (ITU-R P.372, 27.7 dB a decade), carried on past the 250 MHz it is given for [simplification].</summary>
    const double HomeFall = 2.77;
    /// <summary>The radar's own frequency, in MHz, the width it listens in, in Hz, and how long it adds an echo up, in seconds.</summary>
    public const double RadarMHz = 2380, RadarHz = 0.5, RadarSeconds = 100;
    /// <summary>The part of what falls on a rock that it throws back, how fast one closes, in km/s, and how many times over the noise it must stand.</summary>
    public const double RockAlbedo = 0.13, ClosingKms = 10, RadarSure = 6;

    public static double AreaM2(double litMetres) => Efficiency * Math.PI * litMetres * litMetres / 4;

    /// <summary>A colony's own noise as warmth at a frequency: <paramref name="homeDbm"/> is what the net hears in 12.5 kHz on 2 m.</summary>
    public static double HomeK(double homeDbm, double mhz) =>
        Math.Pow(10, (homeDbm + 174 - 10 * Math.Log10(HomeHz)) / 10) * 290 * Math.Pow(mhz / HomeMHz, -HomeFall);

    /// <summary>All of a telescope's noise, in kelvin: its receiver's and the home's, less what its pit keeps out. No home is −∞.</summary>
    public static double SystemK(double homeDbm, double mhz, double shieldDb) =>
        ReceiverK + (double.IsNegativeInfinity(homeDbm) ? 0 : HomeK(homeDbm, mhz) * Math.Pow(10, -shieldDb / 10));

    /// <summary>The strength that doubles its noise, in jansky.</summary>
    public static double SefdJy(double litMetres, double systemK) => 2 * Boltzmann * systemK / AreaM2(litMetres) * 1e26;

    public static double BeamDegrees(double litMetres, double mhz) => Math.Min(180, 70 * (LightKms / 1000 / mhz) / litMetres);

    public static double Gain(double litMetres, double mhz) => Efficiency * Math.Pow(Math.PI * litMetres * mhz / (LightKms / 1000), 2);
    public static double GainDbi(double litMetres, double mhz) => 10 * Math.Log10(Gain(litMetres, mhz));

    // ---- Radar ----

    /// <summary>What a rock so wide shows a radar, in square metres.</summary>
    public static double RockM2(double acrossMetres) => Math.PI * acrossMetres * acrossMetres / 4 * RockAlbedo;

    /// <summary>How far off a radar first sees something that shows it so many square metres, in km.</summary>
    public static double RadarKm(double litMetres, double watts, double systemK, double targetM2)
    {
        if (watts <= 0 || targetM2 <= 0) return 0;
        double gain = Gain(litMetres, RadarMHz), wave = LightKms / 1000 / RadarMHz, noise = Boltzmann * systemK * RadarHz, needed = RadarSure / Math.Sqrt(RadarHz * RadarSeconds);
        return Math.Pow(watts * gain * gain * wave * wave * targetM2 / (Math.Pow(4 * Math.PI, 3) * noise * needed), 0.25) / 1000;
    }

    /// <summary>How long that gives before it lands, in hours.</summary>
    public static double WarningHours(double km) => km / ClosingKms / 3600;

    /// <summary>How many times over the noise an echo stands from <paramref name="km"/> off, when it is just seen from <paramref name="reachKm"/>.</summary>
    public static double EchoStands(double reachKm, double km) => km <= 0 ? double.PositiveInfinity : RadarSure * Math.Pow(reachKm / km, 4);

    // ---- Something that sends, on the ground ----

    /// <summary>How close a telescope places something that sends on the planet, in tiles: an authored figure, finer by the root of its width. 12 tiles at 13 m, 10 at 20 m, 3 at 200 m.</summary>
    public static int PatchTiles(double litMetres) => Math.Max(2, (int)Math.Round(12 * Math.Sqrt(13 / Math.Max(1, litMetres))));

    // ---- Where it looks ----

    /// <summary>How far the sky has turned over a place, in radians: a sidereal day is one sixtieth shorter than the game's, as its year has sixty days, so each season has its own night sky.</summary>
    public static double SkyAngle(long ticksAbs, double longitudeDegrees)
    {
        double turns = ticksAbs / 60000.0 * (61.0 / 60.0) + longitudeDegrees / 360;
        return 2 * Math.PI * (turns - Math.Floor(turns));
    }

    /// <summary>What stands straight overhead, in the sky map's own frame (<see cref="SkySurveyRule.Direction"/>): Y is the sky's north pole.</summary>
    public static Vec3 Overhead(double latitudeDegrees, double skyAngle)
    {
        double up = latitudeDegrees * Math.PI / 180;
        return new Vec3(Math.Cos(up) * Math.Cos(skyAngle), Math.Sin(up), Math.Cos(up) * Math.Sin(skyAngle));
    }

    /// <summary>North and east on the horizon, for what stands overhead. The sky's angle grows towards the east, where things rise.</summary>
    static (Vec3 North, Vec3 East) Ground(Vec3 overhead)
    {
        Vec3 north = new Vec3(0, 1, 0) + overhead * -overhead.Y;
        north = north.Length < 1e-6 ? new Vec3(1, 0, 0) : north.Normalized;
        return (north, overhead.Cross(north));
    }

    /// <summary>Where a direction of the sky stands from a place: its bearing clockwise from north and its height, in degrees.</summary>
    public static (double Bearing, double Elevation) Stands(Vec3 overhead, Vec3 target)
    {
        (Vec3 north, Vec3 east) = Ground(overhead);
        double bearing = Math.Atan2(target.Dot(east), target.Dot(north)) * 180 / Math.PI;
        return (bearing < 0 ? bearing + 360 : bearing, Math.Asin(Math.Clamp(target.Dot(overhead), -1, 1)) * 180 / Math.PI);
    }

    /// <summary>The direction of the sky at a bearing and a height: <see cref="Stands"/> the other way round.</summary>
    public static Vec3 At(Vec3 overhead, double bearingDegrees, double elevationDegrees)
    {
        (Vec3 north, Vec3 east) = Ground(overhead);
        double b = bearingDegrees * Math.PI / 180, e = elevationDegrees * Math.PI / 180;
        return (overhead * Math.Sin(e) + north * (Math.Cos(e) * Math.Cos(b)) + east * (Math.Cos(e) * Math.Sin(b))).Normalized;
    }

    public static bool InReach(Vec3 overhead, Vec3 target, double reachDegrees) => overhead.Dot(target) >= Math.Cos(reachDegrees * Math.PI / 180);

    /// <summary>The part of a day something so far north of the sky's equator stands within a telescope's circle.</summary>
    public static double ShareOfDay(double latitudeDegrees, double declinationDegrees, double reachDegrees)
    {
        double p = latitudeDegrees * Math.PI / 180, d = declinationDegrees * Math.PI / 180, across = Math.Cos(p) * Math.Cos(d);
        double least = Math.Cos(reachDegrees * Math.PI / 180) - Math.Sin(p) * Math.Sin(d);
        if (across < 1e-9) return least <= 0 ? 1 : 0;
        return Math.Acos(Math.Clamp(least / across, -1, 1)) / Math.PI;
    }

    /// <summary>The part of the whole sky that ever comes within a telescope's circle.</summary>
    public static double ShareOfSky(double latitudeDegrees, double reachDegrees)
    {
        double high = Math.Min(90, latitudeDegrees + reachDegrees), low = Math.Max(-90, latitudeDegrees - reachDegrees);
        return (Math.Sin(high * Math.PI / 180) - Math.Sin(low * Math.PI / 180)) / 2;
    }

    public static double DeclinationDegrees(Vec3 direction) => Math.Asin(Math.Clamp(direction.Y, -1, 1)) * 180 / Math.PI;

    // ---- The survey ----

    /// <summary>How long a telescope dwells on one place of a strip in a tape, in seconds: the strip's places share the time.</summary>
    public static double Dwell(double hours) => hours * 3600 / SkySurveyRule.Columns;

    /// <summary>What a strip is worth to the search for pulsars: seconds ÷ jansky². Like the hydrogen's, weights of different telescopes add.</summary>
    public static double PulsarWeight(double litMetres, double systemK, double hours) => Dwell(hours) / Math.Pow(SefdJy(litMetres, systemK), 2);
}

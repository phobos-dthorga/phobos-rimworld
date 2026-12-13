using System;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;

namespace Phobos.Radio.Physics;

/// <summary>The way to a meteor's trail over the middle of a path: how far each end is from it, and how high it stands above each end's horizon.</summary>
public readonly record struct MeteorPath(double SlantMetres, double ElevationRadians);

/// <summary>
/// Meteor scatter (Radio 0.455.0; docs/development/radio-meteor-scatter.md, MS1; the owner's card of 13 Dec 2026, "Meteor scatter radio"), game-free.
/// A meteor burning up about 100 km high leaves a trail of ionised air that reflects VHF for a moment; two ends both see a trail over the middle
/// of their path. The loss is the orbit bounce's bistatic sum (<see cref="EmeRule"/>) with a trail of an equivalent radar size, and the useful
/// pings an hour rise with the square root of the power to spare. A contact takes as long as its pings, at the expected rate, so no dice are
/// rolled: the same station, hour and shower always give the same answer.
/// </summary>
public static class MeteorScatterRule
{
    /// <summary>The height of a trail, metres: they form between about 80 and 120 km [textbook].</summary>
    public const double TrailHeightMetres = 100_000.0;

    /// <summary>The nearest two ends work by it, metres: closer, the trail is too high overhead for forward scatter [authored, near amateur reports].</summary>
    public const double NearestMetres = 400_000.0;

    /// <summary>
    /// A good trail's equivalent radar size at <see cref="TrailReferenceMHz"/>, m² [authored]: so 100 W and a 13 dBi beam at each end work a
    /// good ping at 1,500 km against weak-signal digital's threshold, as amateurs do on 2 metres with MSK144.
    /// </summary>
    public const double TrailSquareMetres = 10_000.0;

    public const double TrailReferenceMHz = 144.0;

    /// <summary>Useful pings an hour with no power to spare, at the dawn peak and the dusk low [authored]: about four times as many at dawn,
    /// as the side of the planet turning into the meteors' path sweeps up more [textbook].</summary>
    public const double DawnPingsPerHour = 10.0, DuskPingsPerHour = 2.5;

    /// <summary>The pings a contact needs: calls, reports and both confirmations, as an MSK144 exchange does [authored].</summary>
    public const int PingsForContact = 4;

    /// <summary>The shortest and longest a contact is worked for, in game minutes; one that would take longer is not open now [authored].</summary>
    public const double LeastMinutes = 15.0, MostMinutes = 60.0;

    /// <summary>The world's showers: how many a year, and how many times the usual rate at a peak; half of that a day either side [authored].</summary>
    public const int ShowersAYear = 3;
    public const double ShowerPeakFactor = 10.0;

    /// <summary>The farthest two ends work by it, metres: where a trail sits on both horizons, twice the ground distance to a height's horizon.</summary>
    public static double FarthestMetres(double planetRadiusMetres) =>
        2.0 * planetRadiusMetres * SpaceSightRule.HorizonAngleRadians(planetRadiusMetres, TrailHeightMetres);

    /// <summary>The way from either end to a trail over the middle of a path this long along the ground, or null where it does not work.</summary>
    public static MeteorPath? Path(double groundMetres, double planetRadiusMetres)
    {
        if (planetRadiusMetres <= 0 || groundMetres < NearestMetres || groundMetres > FarthestMetres(planetRadiusMetres)) return null;
        double angle = groundMetres / 2.0 / planetRadiusMetres;
        return new MeteorPath(SpaceSightRule.SlantMetres(angle, planetRadiusMetres, TrailHeightMetres),
            SpaceSightRule.ElevationRadians(angle, planetRadiusMetres, TrailHeightMetres));
    }

    /// <summary>A trail's equivalent radar size at a frequency: an underdense trail echoes with the cube of the wavelength, one power more than
    /// the bistatic sum's square, so the size falls as the frequency rises.</summary>
    public static double TrailSquareMetresAt(double mhz) => mhz <= 0 ? 0.0 : TrailSquareMetres * TrailReferenceMHz / mhz;

    /// <summary>The usual useful pings an hour at a local hour (0 to 24), with no power to spare: the dawn peak at 06:00, the low at 18:00, a cosine between.</summary>
    public static double HourRate(double localHour)
    {
        double middle = (DawnPingsPerHour + DuskPingsPerHour) / 2.0, half = (DawnPingsPerHour - DuskPingsPerHour) / 2.0;
        return middle + half * Math.Cos((localHour - 6.0) / 24.0 * 2.0 * Math.PI);
    }

    /// <summary>A shower's factor on the rate, by days from its peak around a year of <paramref name="yearDays"/>: <see cref="ShowerPeakFactor"/> at the
    /// peak, half of it a day off, and near 1 a few days away.</summary>
    public static double ShowerFactor(double dayOfYear, double peakDay, double yearDays)
    {
        if (yearDays <= 0) return 1.0;
        double apart = Math.Abs(dayOfYear - peakDay) % yearDays;
        apart = Math.Min(apart, yearDays - apart);
        return 1.0 + (ShowerPeakFactor - 1.0) * Math.Exp(-Math.Log(2.0) * apart * apart);
    }

    /// <summary>The strongest shower's factor on this day, of all the world's.</summary>
    public static double ShowersFactor(double dayOfYear, int[] peakDays, double yearDays)
    {
        double most = 1.0;
        foreach (int peak in peakDays) most = Math.Max(most, ShowerFactor(dayOfYear, peak, yearDays));
        return most;
    }

    /// <summary>The world's shower peaks, days of the year, from its seed: one in each third of the year, at a day of its own.</summary>
    public static int[] ShowerDays(int seed, int yearDays)
    {
        var days = new int[ShowersAYear];
        int third = Math.Max(1, yearDays / ShowersAYear);
        for (int i = 0; i < ShowersAYear; i++) days[i] = (i * third + SeededPickRule.One(seed, 7300 + i, third)) % Math.Max(1, yearDays);
        return days;
    }

    /// <summary>Useful pings an hour with this much power to spare over a good ping's threshold (dB): the number of trails strong enough falls as
    /// the square root of the power they must give [textbook, the usual meteor-burst result; approximate].</summary>
    public static double PingsPerHour(double baseRate, double marginDb) => Math.Max(0.0, baseRate) * Math.Pow(10.0, marginDb / 20.0);

    /// <summary>The game minutes a contact takes at this rate; infinite with none.</summary>
    public static double MinutesForContact(double pingsPerHour) => pingsPerHour <= 0 ? double.PositiveInfinity : 60.0 * PingsForContact / pingsPerHour;

    /// <summary>Whether a contact can be worked at this rate now: within the hour.</summary>
    public static bool Open(double minutes) => minutes <= MostMinutes;

    /// <summary>How long a colonist works it, in game minutes: what it takes, held to the least and the most.</summary>
    public static double WorkMinutes(double minutes) => Math.Min(MostMinutes, Math.Max(LeastMinutes, minutes));
}

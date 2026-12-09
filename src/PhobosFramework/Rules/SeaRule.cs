using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>The sea by the height of its waves, in the World Meteorological Organization's steps (its code table 3700). Never saved.</summary>
public enum SeaState
{
    Glassy,
    Rippled,
    Smooth,
    Slight,
    Moderate,
    Rough,
    VeryRough,
    High,
    VeryHigh,
    Phenomenal,
}

/// <summary>The wind at a place and an hour: its speed in metres a second, 10 m above the water, and where it blows from, in degrees clockwise from north.</summary>
public readonly record struct SeaWind(double Speed, double From);

/// <summary>
/// The wind over the whole globe at every hour, worked out from the world's seed and never saved (working boats, WB1; docs/development/working-boats.md).
/// The same seed, place and hour always give the same wind, so the hours ahead are as real as the hour now, and nothing runs while nobody asks.
/// Game-free. The pattern is a sum of waves running through the globe, each with its own length, direction and pace, which the whole globe
/// carries eastwards: so a storm has a middle and an edge, travels, changes and passes. Real weather is not a sum of cosines, and the tropics' weather
/// moves west, not east: both are simplifications. Every figure is authored, set so that a fair share of the sea's hours fall in each step.
/// </summary>
public sealed class SeaWindPattern
{
    /// <summary>The waves summed. More give a smoother spread of wind and cost more for each asking.</summary>
    const int Waves = 14;

    /// <summary>The shortest and longest wave, in radians of the globe: on an Earth-sized world about 1,900 and 5,100 km from one storm to the next.</summary>
    const double ShortestRadians = 0.3, LongestRadians = 0.8;

    /// <summary>The days in which one wave goes round by itself: how soon a storm builds and fades.</summary>
    const double QuickestDays = 4, SlowestDays = 10;

    /// <summary>The days in which the whole pattern goes round the globe, eastwards: some 13 degrees of longitude a day.</summary>
    const double DaysRound = 28;

    /// <summary>The steady part of the wind near the equator and in the middle latitudes, and how far it swings either side, in metres a second.</summary>
    const double CalmLatitudesWind = 6.6, StormLatitudesWind = 9.2, CalmLatitudesSwing = 3.0, StormLatitudesSwing = 4.6;

    /// <summary>The middle of the stormy latitudes, and how wide their belt is (both in degrees).</summary>
    const double StormLatitude = 50, StormBelt = 20;

    /// <summary>What the deep of winter adds to the stormy latitudes' wind, and high summer takes away, as a share.</summary>
    const double WinterShare = 0.2;

    /// <summary>Wind never blows harder than this, in metres a second (about force 11).</summary>
    public const double Strongest = 32;

    /// <summary>How far the wind swings either side of its latitude's own direction, in degrees.</summary>
    const double Swing = 60;

    readonly (double X, double Y, double Z, double PerHour, double Phase)[] speed, direction;

    public SeaWindPattern(int seed)
    {
        speed = Make(seed);
        direction = Make(unchecked(seed * 31 + 7919));
    }

    /// <summary>The wind at a place: its latitude and longitude in degrees, the hours since the world began, and the season there, from -1 in high summer
    /// to 1 in the deep of winter.</summary>
    public SeaWind At(double latitude, double longitude, double hours, double winter)
    {
        double belt = (Math.Abs(latitude) - StormLatitude) / StormBelt;
        double stormy = Math.Exp(-belt * belt);
        double steady = CalmLatitudesWind + (StormLatitudesWind - CalmLatitudesWind) * stormy;
        steady *= 1 + WinterShare * Math.Clamp(winter, -1, 1) * stormy;
        double swing = CalmLatitudesSwing + (StormLatitudesSwing - CalmLatitudesSwing) * stormy;

        double turned = (longitude - 360 * hours / (24 * DaysRound)) * Math.PI / 180;
        double lat = latitude * Math.PI / 180;
        double x = Math.Cos(lat) * Math.Cos(turned), y = Math.Cos(lat) * Math.Sin(turned), z = Math.Sin(lat);
        double blow = steady + swing * Sum(speed, x, y, z, hours);

        // The trade winds blow from the east near the equator, the westerlies from the west in the middle latitudes, the polar winds from the east again.
        double usual = Math.Abs(latitude) is > 30 and < 62 ? 270 : 90;
        double from = (usual + Swing * Sum(direction, x, y, z, hours)) % 360;
        return new SeaWind(Math.Clamp(blow, 0, Strongest), from < 0 ? from + 360 : from);
    }

    /// <summary>The waves' sum: about a bell curve round nothing, with a spread of one.</summary>
    static double Sum((double X, double Y, double Z, double PerHour, double Phase)[] waves, double x, double y, double z, double hours)
    {
        double sum = 0;
        foreach ((double kx, double ky, double kz, double perHour, double phase) in waves) sum += Math.Cos(kx * x + ky * y + kz * z + perHour * hours + phase);
        return sum * Math.Sqrt(2.0 / waves.Length);
    }

    static (double, double, double, double, double)[] Make(int seed)
    {
        uint state = unchecked((uint)seed + 0x9E3779B9u);
        var waves = new (double, double, double, double, double)[Waves];
        for (int i = 0; i < Waves; i++)
        {
            double up = Next(ref state) * 2 - 1, round = Next(ref state) * 2 * Math.PI, flat = Math.Sqrt(1 - up * up);
            double length = 2 * Math.PI / (ShortestRadians + (LongestRadians - ShortestRadians) * Next(ref state));
            double days = QuickestDays + (SlowestDays - QuickestDays) * Next(ref state);
            double perHour = 2 * Math.PI / (24 * days) * (Next(ref state) < 0.5 ? -1 : 1);
            waves[i] = (length * flat * Math.Cos(round), length * flat * Math.Sin(round), length * up, perHour, Next(ref state) * 2 * Math.PI);
        }
        return waves;
    }

    /// <summary>The next number from 0 to 1 (splitmix32), the same on every machine.</summary>
    static double Next(ref uint state)
    {
        unchecked
        {
            state += 0x9E3779B9u;
            uint h = state;
            h = (h ^ (h >> 16)) * 0x21F0AAADu;
            h = (h ^ (h >> 15)) * 0x735A2D97u;
            h ^= h >> 15;
            return h / 4294967296.0;
        }
    }
}

/// <summary>
/// The waves a wind raises, and what sailors call them (working boats, WB1). Game-free.
/// <para>The height is Pierson and Moskowitz's for a sea the wind has blown on long enough to raise all it can (Journal of Geophysical Research, 1964), as given by
/// R. H. Stewart, Introduction to Physical Oceanography, section 16.4: 0.22 x wind squared / gravity, with the wind 10 m up. It is the significant height, the mean
/// of the highest third; single waves are higher. Real waves need a long stretch of water and a day or more of wind: ours follow the wind of the last 12 hours
/// instead, an authored simplification, and swell from a far storm is left out.</para>
/// </summary>
public static class SeaRule
{
    const double HeightPerWind = 0.22, Gravity = 9.81;

    /// <summary>How much the wind now, 6 hours ago and 12 hours ago counts: the sea gets up late and goes down late (authored).</summary>
    public const double NowShare = 0.4, SixHoursShare = 0.35, TwelveHoursShare = 0.25;

    /// <summary>The hours back the sea asks the wind for, beside now.</summary>
    public const int FirstLookBack = 6, SecondLookBack = 12;

    /// <summary>What land to windward leaves of the waves, and the highest any lake's go (both authored).</summary>
    public const double ShelteredShare = 0.5, LakeHighest = 1.25;

    /// <summary>Land shelters when it lies within this of where the wind comes from, in degrees: half the angle between two of a tile's neighbours.</summary>
    public const double ShelterDegrees = 30;

    /// <summary>The height of the waves in metres, from the wind now, 6 hours ago and 12 hours ago, in metres a second.</summary>
    public static double WaveHeight(double now, double sixHoursAgo, double twelveHoursAgo, bool sheltered, bool lake)
    {
        double wind = NowShare * Math.Max(0, now) + SixHoursShare * Math.Max(0, sixHoursAgo) + TwelveHoursShare * Math.Max(0, twelveHoursAgo);
        double height = HeightPerWind * wind * wind / Gravity * (sheltered ? ShelteredShare : 1);
        return lake ? Math.Min(LakeHighest, height) : height;
    }

    /// <summary>Whether land lies to windward: any of these bearings to land, in degrees, is near enough to where the wind comes from.</summary>
    public static bool Sheltered(double windFrom, IReadOnlyList<double> landBearings)
    {
        for (int i = 0; i < landBearings.Count; i++)
        {
            if (Math.Abs(Math.IEEERemainder(landBearings[i] - windFrom, 360)) <= ShelterDegrees) return true;
        }
        return false;
    }

    /// <summary>The sailor's word for waves of this height, in metres. A height on the line between two belongs to the lower, as the code table has it.</summary>
    public static SeaState State(double metres) => metres switch
    {
        <= 0.01 => SeaState.Glassy,
        <= 0.1 => SeaState.Rippled,
        <= 0.5 => SeaState.Smooth,
        <= 1.25 => SeaState.Slight,
        <= 2.5 => SeaState.Moderate,
        <= 4 => SeaState.Rough,
        <= 6 => SeaState.VeryRough,
        <= 9 => SeaState.High,
        <= 14 => SeaState.VeryHigh,
        _ => SeaState.Phenomenal,
    };

    /// <summary>The wind's force on the Beaufort scale, 0 to 12, from its speed in metres a second: the scale's own formula, speed = 0.836 x force to the power 1.5.</summary>
    public static int Beaufort(double speed) => (int)Math.Clamp(Math.Round(Math.Pow(Math.Max(0, speed) / 0.836, 2.0 / 3)), 0, 12);

    /// <summary>The Beaufort force from which a gale is said (force 8), and from which small craft are warned (force 6), as the National Weather Service names them.</summary>
    public const int GaleForce = 8, SmallCraftForce = 6;

    /// <summary>The wind and the sea at one place and hour (Framework 0.580.0, for the harbour board): the wind of that hour, and the waves its last 12 hours raised.</summary>
    public static SeaHour At(SeaWindPattern pattern, SeaPlace place, double hour)
    {
        SeaWind now = pattern.At(place.Latitude, place.Longitude, hour, place.Winter);
        double six = pattern.At(place.Latitude, place.Longitude, hour - FirstLookBack, place.Winter).Speed;
        double twelve = pattern.At(place.Latitude, place.Longitude, hour - SecondLookBack, place.Winter).Speed;
        return new SeaHour(hour, now, WaveHeight(now.Speed, six, twelve, Sheltered(now.From, place.LandBearings), place.Lake));
    }

    /// <summary>
    /// The roughest hour from <paramref name="fromHour"/> to <paramref name="hours"/> ahead, looked at every <paramref name="step"/> hours with the last hour
    /// always included: the harbour board's "worst ahead". The season is held as it is at the start, an authored simplification over two days.
    /// </summary>
    public static SeaHour Worst(SeaWindPattern pattern, SeaPlace place, double fromHour, int hours, int step)
    {
        SeaHour worst = At(pattern, place, fromHour);
        if (hours <= 0) return worst;
        step = Math.Max(1, step);
        for (int ahead = step; ; ahead += step)
        {
            int at = Math.Min(ahead, hours);
            SeaHour then = At(pattern, place, fromHour + at);
            if (then.Waves > worst.Waves) worst = then;
            if (at == hours) return worst;
        }
    }
}

/// <summary>
/// A place at sea, as the waves need it (Framework 0.580.0): its latitude and longitude in degrees, its season from -1 in high summer to 1 in the deep of winter, the
/// bearings to land around it in degrees, and whether it is a lake. Game-free; the game's side fills it from the world map.
/// </summary>
public sealed record SeaPlace(double Latitude, double Longitude, double Winter, IReadOnlyList<double> LandBearings, bool Lake);

/// <summary>The sea at one hour (Framework 0.580.0): the hour since the world began, the wind then, and the waves in metres.</summary>
public readonly record struct SeaHour(double Hour, SeaWind Wind, double Waves)
{
    public SeaState State => SeaRule.State(Waves);
    public int Force => SeaRule.Beaufort(Wind.Speed);
}

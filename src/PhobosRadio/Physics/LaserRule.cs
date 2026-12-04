using System;

namespace Phobos.Radio.Physics;

/// <summary>What the air holds over one place, as a beam of light meets it: rain or snow in mm an hour as water, and how far one sees, in km.</summary>
public readonly record struct LaserSky(double MmPerHour, bool Freezing, double VisibilityKm)
{
    public static readonly LaserSky Clear = new(0.0, false, LaserRule.ClearKm);
}

/// <summary>What sends and hears the light (<see cref="RadioRulesDef"/>'s figures): its power, the width of its glass, how it spreads, and all it loses besides.</summary>
public readonly record struct LaserSet(double Watts, double GlassMetres, double SpreadMilliradians, double OtherLossDb);

/// <summary>
/// A link by laser between two dishes (Radio 0.194.0; docs/development/radio-upgrades-review.md, RU14). Game-free.
/// <para>
/// The sums are Recommendation ITU-R P.1814-1's (2025): the margin is the light sent, less its spreading, the air's loss and the rest, over what the receiver
/// needs. Its methods are stated for paths up to 5 km; a longer one by the same sums is ours. The multiple scattering it lets heavy rain win back is left out.
/// </para>
/// </summary>
public static class LaserRule
{
    /// <summary>1,550 nm, where eyes are safest and the air is clear.</summary>
    public const double Micrometres = 1.55;
    /// <summary>How far one sees on an ordinary clear day, in fog and in blown sand, in km [authored, within the recommendation's ranges].</summary>
    public const double ClearKm = 23.0, FogKm = 0.4, SandKm = 0.5;
    const double SnowLeastKm = 0.3, SnowMostKm = 3.0, SnowKmByMm = 20.0;

    /// <summary>What each speed needs at the receiver, in dBm, fastest first: ordinary optical line rates; the levels are authored, 6 dB a step.</summary>
    static readonly (double Dbm, double Bps)[] Steps = { (-24.0, 10e9), (-30.0, 2.5e9), (-36.0, 622e6) };

    /// <summary>The fastest it ever runs, in bits a second.</summary>
    public static double TopBps => Steps[0].Bps;

    /// <summary>The loss in what hangs in the air, in dB a km: the recommendation's equations 8 and 9, by how far one sees.</summary>
    public static double SuspendedDbPerKm(double visibilityKm)
    {
        double v = Math.Max(0.01, visibilityKm);
        double q = v > 50 ? 1.6 : v > 6 ? 1.3 : v >= 1 ? 0.16 * v + 0.34 : v >= 0.5 ? v - 0.5 : 0.0;
        return 17.0 / v * Math.Pow(Micrometres / 0.55, -q);
    }

    /// <summary>Rain's loss, in dB a km: its equation 11 with the middle row of its table 4.</summary>
    public static double RainDbPerKm(double mmPerHour) => mmPerHour <= 0 ? 0.0 : 1.2924 * Math.Pow(mmPerHour, 0.6436);

    /// <summary>Snow's: by how far one sees in it, as its flakes are large beside the light's wave; 0.3 to 3 km is the recommendation's range, where in it is authored.</summary>
    public static double SnowDbPerKm(double mmPerHour) => mmPerHour <= 0 ? 0.0 : 17.0 / Math.Clamp(SnowKmByMm / mmPerHour, SnowLeastKm, SnowMostKm);

    /// <summary>What the air over one end takes from the whole path, in dB: what hangs in it all the way, what falls for as much of it as one shower covers.</summary>
    public static double AirDb(in LaserSky sky, double metres, double showerMetres) =>
        SuspendedDbPerKm(sky.VisibilityKm) * metres / 1000.0
        + (sky.Freezing ? SnowDbPerKm(sky.MmPerHour) : RainDbPerKm(sky.MmPerHour)) * Math.Min(metres, showerMetres) / 1000.0;

    /// <summary>What the beam loses by having spread wider than the glass that catches it, in dB: its equation 2.</summary>
    public static double SpreadDb(in LaserSet set, double metres)
    {
        double wide = metres * set.SpreadMilliradians / 1000.0;
        return Math.Max(0.0, 20.0 * Math.Log10(Math.Max(wide, 1e-9) / Math.Max(set.GlassMetres, 1e-9)));
    }

    /// <summary>What reaches the far receiver through clear air, in dBm, but for what the air takes.</summary>
    public static double ArrivesDbm(in LaserSet set, double metres, double airDb) => Decibels.FromWatts(set.Watts) - SpreadDb(set, metres) - airDb - set.OtherLossDb;

    /// <summary>The speed at that level, in bits a second; 0 for none. <paramref name="fixedSpeed"/>: the one speed that needs the least, where the player's rule is one speed.</summary>
    public static double Bps(double arrivesDbm, bool fixedSpeed = false)
    {
        if (fixedSpeed) return arrivesDbm >= Steps[^1].Dbm ? Steps[^1].Bps : 0.0;
        foreach ((double dbm, double bps) in Steps)
            if (arrivesDbm >= dbm) return bps;
        return 0.0;
    }

    /// <summary>How far one sees by what the game says of a weather [authored]: blown sand; fog where it halves every shot's aim; between the two, so much less
    /// as aim is worse. Rain and snow are counted by themselves, so in them only fog's own thickness counts.</summary>
    public static double VisibilityKm(double accuracy, bool falling, bool sand)
    {
        if (sand) return SandKm;
        if (accuracy >= 1.0 || falling && accuracy >= 0.65) return ClearKm;
        double share = Math.Clamp((1.0 - accuracy) / 0.5, 0.0, 1.0);
        return ClearKm * Math.Pow(FogKm / ClearKm, share);
    }

    /// <summary>The most of the time there is fog anywhere, and the yearly rainfall that would mean it always [authored].</summary>
    const double MostFog = 0.1, RainfallForAllTheTime = 20000.0;

    /// <summary>Whether a place no map shows lies in fog, by its yearly rainfall and a roll from 0 to 1 [authored].</summary>
    public static bool FogElsewhere(double rainfallMmPerYear, double roll) => roll < Math.Clamp(rainfallMmPerYear / RainfallForAllTheTime, 0.0, MostFog);
}

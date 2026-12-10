using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>Another galaxy of a world's sky: where it stands, how wide it looks, in degrees, how it is tipped and turned, how fast it goes round and away, and how far off it is.</summary>
public sealed record FarGalaxy(int Number, Vec3 Direction, double AcrossDegrees, double TiltDegrees, double TurnedDegrees, double SpinKms, double AwayKms, int Arms, double Wound, double MillionLightYears);

/// <summary>
/// Other galaxies, speed by speed (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HT9). Game-free. Four a world, from its seed, off the plane of its own galaxy. Their gas turns
/// as fast far out as near in, as real ones do: more is there than stars.
/// </summary>
public static class FarGalaxyRule
{
    public const int Count = 4;
    /// <summary>How many spots of a telescope's sharpness must lie across one for its arms to be seen.</summary>
    public const double ArmSpots = 12;
    /// <summary>The fastest gas shown, either way, beside the galaxy's own going, in km/s, and how many speeds are told apart.</summary>
    public const double MostKms = 260;
    public const int Speeds = 36;

    public static IReadOnlyList<FarGalaxy> Of(int seed, Galaxy galaxy)
    {
        var made = new List<FarGalaxy>(Count);
        for (int i = 0; i < Count; i++)
        {
            var dice = new SkyDice(seed, 4000 + i);
            // One in each quarter round the plane, north and south of it in turn: every home has one that passes near it.
            double longitude = Math.PI / 2 * (i + dice.Between(0.15, 0.85)), latitude = dice.Between(18, 52) * (i % 2 == 0 ? 1 : -1) * Math.PI / 180;
            double across = new[] { 3.4, 2.1, 1.5, 1.1 }[i] * dice.Between(0.9, 1.15), spin = dice.Between(140, 225);
            // Its disc taken as some 100,000 light-years across: the smaller it looks, the farther it is.
            made.Add(new FarGalaxy(i, galaxy.Toward(longitude, latitude), across, dice.Between(38, 68), dice.Between(0, 180), spin, Math.Round(dice.Between(180, 900)), 2 + dice.Below(3),
                dice.Between(1.9, 3.4) * (dice.Between(0, 1) < 0.5 ? 1 : -1), Math.Round(0.1 / (across * Math.PI / 180) * dice.Between(0.8, 1.3), 1)));
        }
        return made;
    }

    /// <summary>Whether a telescope so sharp, in degrees, sees its arms.</summary>
    public static bool ArmsSeen(FarGalaxy galaxy, double beamDegrees) => beamDegrees > 0 && galaxy.AcrossDegrees / beamDegrees >= ArmSpots;

    /// <summary>The speed in the middle of one of the speeds told apart.</summary>
    public static double SpeedOf(int speed) => -MostKms + (speed + 0.5) / Speeds * 2 * MostKms;

    /// <summary>How fast its gas goes round, from the middle (0) to the edge (1).</summary>
    public static double SpinAt(FarGalaxy galaxy, double share) => galaxy.SpinKms * (1 - Math.Exp(-share / 0.12));

    /// <summary>How fast it would go round if the stars were all there is.</summary>
    public static double StarsOnlyAt(FarGalaxy galaxy, double share) => SpinAt(galaxy, share) * (share < 0.24 ? 1 : Math.Sqrt(0.24 / share));

    /// <summary>
    /// Its gas as it truly is: for each speed, a square picture <paramref name="side"/> places wide holding 1.22 times its width. The one heavy sum of the telescopes (a few million steps):
    /// made once when its page is opened, off the main thread, and thrown away when it closes.
    /// </summary>
    public static float[] Cube(int seed, FarGalaxy galaxy, int side)
    {
        var cube = new float[side * side * Speeds];
        var dice = new SkyDice(seed, 4500 + galaxy.Number);
        var knots = new (double X, double Y, double Wide, double Bright)[70];
        for (int i = 0; i < knots.Length; i++)
        {
            double out_ = dice.Between(0.15, 0.95), round = dice.Between(0, 2 * Math.PI);
            knots[i] = (Math.Cos(round) * out_, Math.Sin(round) * out_, dice.Between(0.02, 0.07), dice.Between(0.5, 1.9));
        }
        double tilt = galaxy.TiltDegrees * Math.PI / 180, turned = galaxy.TurnedDegrees * Math.PI / 180, cos = Math.Cos(turned), sin = Math.Sin(turned), flat = Math.Cos(tilt), lean = Math.Sin(tilt);
        for (int j = 0; j < side; j++)
            for (int i = 0; i < side; i++)
            {
                double x = (i + 0.5) / side * 2 - 1, y = 1 - (j + 0.5) / side * 2;
                double gx = (x * cos + y * sin) / 0.82, gy = (-x * sin + y * cos) / 0.82 / flat, r = Math.Sqrt(gx * gx + gy * gy);
                if (r > 1.25) continue;
                double round = Math.Atan2(gy, gx), arm = Math.Pow(0.5 + 0.5 * Math.Cos(galaxy.Arms * (round - Math.Log(r + 0.05) * galaxy.Wound)), 3);
                double gas = (1 - Math.Exp(-r * r * 22)) * Math.Exp(-Math.Pow(r / 0.78, 3)) * (0.16 + 1.5 * arm);
                double more = 0;
                foreach ((double kx, double ky, double wide, double bright) in knots)
                {
                    double off = ((gx - kx) * (gx - kx) + (gy - ky) * (gy - ky)) / (wide * wide);
                    if (off < 8) more += bright * Math.Exp(-off);
                }
                gas *= 1 + more;
                double speed = SpinAt(galaxy, r) * Math.Cos(round) * lean;
                for (int s = 0; s < Speeds; s++)
                {
                    double off = (SpeedOf(s) - speed) / 13;
                    if (off * off < 24) cube[(s * side + j) * side + i] = (float)(gas * Math.Exp(-off * off / 2));
                }
            }
        return cube;
    }

    /// <summary>The same as a telescope sees it: each speed blurred to the telescope's sharpness. <paramref name="blur"/> is its beam in places of the picture.</summary>
    public static float[] Seen(float[] cube, int side, double blur)
    {
        double wide = blur / 2.355;
        if (wide < 0.3) return cube;
        int reach = Math.Min(side, (int)Math.Ceiling(wide * 3));
        var kernel = new float[reach * 2 + 1];
        float all = 0;
        for (int i = -reach; i <= reach; i++) all += kernel[i + reach] = (float)Math.Exp(-i * i / (2 * wide * wide));
        var seen = new float[cube.Length];
        var row = new float[side * side];
        for (int s = 0; s < Speeds; s++)
        {
            int start = s * side * side;
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float sum = 0;
                    for (int i = Math.Max(-reach, -x); i <= reach && x + i < side; i++) sum += cube[start + y * side + x + i] * kernel[i + reach];
                    row[y * side + x] = sum / all;
                }
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float sum = 0;
                    for (int i = Math.Max(-reach, -y); i <= reach && y + i < side; i++) sum += row[(y + i) * side + x] * kernel[i + reach];
                    seen[start + y * side + x] = sum / all;
                }
        }
        return seen;
    }
}

using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>A cloud of gas that belongs to no arm, moving as nothing near it does: where it stands on the sky, how wide, how fast along the line of sight and how warm its line is.</summary>
public readonly record struct GalaxyCloud(Vec3 Direction, double RadiusDegrees, double SpeedKms, double PeakK);

/// <summary>What one direction of the sky says in hydrogen: the whole line's strength, and the speed at which half of it lies on either side.</summary>
public readonly record struct SkyPoint(double StrengthKKms, double SpeedKms);

/// <summary>
/// A world's own galaxy, as its hydrogen is heard from this planet (Radio 0.185.0; docs/development/radio-hydrogen-line.md, HL5 to HL7). Game-free, made from
/// one number and never saved: the same number makes the same galaxy. Distances are in kiloparsecs, speeds in km/s.
/// <para>
/// <b>The physics</b> is the textbook's (Condon and Ransom, "Essential Radio Astronomy", chapter 7; the record's sources): gas at distance R from the centre, turning at V(R), comes
/// towards us or goes away at (V(R) · R0 / R − V(R0)) · sin l · cos b; its line adds an optical depth of N ÷ (1.823 × 10^18 · Ts) over the speeds it has; and the
/// line is Ts · (1 − e^−τ) warm. A gas of one atom in a cubic centimetre is a column of 3.086 × 10^21 for each kiloparsec.
/// </para>
/// <para>
/// <b>The galaxy</b> is authored: a layer of gas, thin in the middle, flat and then fading, wound into spiral arms, warped at its edge. Its numbers are drawn from ranges round
/// those of real spiral galaxies, and clumps and wisps are sprinkled through it by a smooth noise. The turning curve is flat far out, as real ones are, which is one of the findings.
/// </para>
/// </summary>
public sealed class Galaxy
{
    /// <summary>The fastest gas shown, either way, and how wide one channel is, in km/s.</summary>
    public const double MostKms = 320, ChannelKms = 4;
    public const int Channels = (int)(2 * MostKms / ChannelKms);
    /// <summary>How warm the gas is taken to be, in kelvin: the usual single figure for a whole galaxy.</summary>
    public const double SpinK = 125;
    /// <summary>The spread of speeds inside any one patch of gas, in km/s.</summary>
    const double SpreadKms = 7;
    const double StepKpc = 0.1, FarthestKpc = 32;
    /// <summary>The optical depth, times speed in km/s, of one kiloparsec of one atom in a cubic centimetre.</summary>
    const double DepthPerKpc = 3.086e21 / (1.823e18 * SpinK);

    /// <summary>The number of arms, how tightly they are wound, and which way they turn (1 or −1).</summary>
    public int Arms { get; }
    public double PitchDegrees { get; }
    public int Turns { get; }
    /// <summary>How far from the middle this planet's star stands, and how fast it goes round.</summary>
    public double OurKpc { get; }
    public double OurSpeedKms { get; }
    /// <summary>Where the gas begins to thin out.</summary>
    public double EdgeKpc { get; }
    public IReadOnlyList<GalaxyCloud> Clouds { get; }

    readonly uint salt;
    readonly double core, armPhase, warp, warpPhase, hollow, armDepth;
    /// <summary>The sky's axes: towards the middle, a quarter turn on in the plane, and the plane's pole.</summary>
    readonly Vec3 toMiddle, ahead, pole;
    static readonly double[] Smoothing = Kernel();

    public Galaxy(int seed, int clouds = 9)
    {
        var dice = new Dice(seed);
        salt = (uint)(dice.Between(0, 1) * uint.MaxValue);
        Arms = 2 + (int)dice.Between(0, 3.999);
        PitchDegrees = dice.Between(10, 20);
        Turns = dice.Between(0, 1) < 0.5 ? 1 : -1;
        OurKpc = dice.Between(6, 10);
        OurSpeedKms = dice.Between(175, 250);
        EdgeKpc = OurKpc + dice.Between(2, 5);
        core = dice.Between(0.6, 1.5);
        hollow = dice.Between(1.5, 3.5);
        armPhase = dice.Between(0, 2 * Math.PI);
        armDepth = dice.Between(0.7, 0.85);
        warp = dice.Between(0.04, 0.12);
        warpPhase = dice.Between(0, 2 * Math.PI);
        // The plane stands at a slant to the planet's own axis, as the Milky Way's does to ours: the band then crosses the map as a wave.
        double lean = dice.Between(35, 70) * Math.PI / 180, round = dice.Between(0, 2 * Math.PI), along = dice.Between(0, 2 * Math.PI);
        pole = new Vec3(Math.Sin(lean) * Math.Cos(round), Math.Cos(lean), Math.Sin(lean) * Math.Sin(round));
        Vec3 one = new Vec3(0, 1, 0).Cross(pole).Normalized, two = pole.Cross(one).Normalized;
        toMiddle = (one * Math.Cos(along) + two * Math.Sin(along)).Normalized;
        ahead = pole.Cross(toMiddle).Normalized;
        var made = new List<GalaxyCloud>();
        for (int i = 0; i < clouds; i++)
        {
            // Off the plane, where nothing bright hides them, and faster than any gas there. Each is fainter than the one before.
            double b = dice.Between(18, 75) * Math.PI / 180 * (dice.Between(0, 1) < 0.5 ? 1 : -1), l = dice.Between(0, 2 * Math.PI);
            Vec3 at = toMiddle * (Math.Cos(b) * Math.Cos(l)) + ahead * (Math.Cos(b) * Math.Sin(l)) + pole * Math.Sin(b);
            made.Add(new GalaxyCloud(at.Normalized, dice.Between(2.5, 7), dice.Between(120, 250) * (dice.Between(0, 1) < 0.6 ? -1 : 1), 1.6 * Math.Pow(0.67, i) * dice.Between(0.85, 1.15)));
        }
        Clouds = made;
    }

    /// <summary>How long this planet's star takes to go once round, in millions of years: one kiloparsec at one km/s takes 977.8.</summary>
    public double TurnMillionYears => 2 * Math.PI * OurKpc * 977.8 / OurSpeedKms;

    /// <summary>How fast gas goes round at a distance from the middle: rising near it, then flat as far as anything is heard.</summary>
    public double SpeedAt(double kpc) => OurSpeedKms * (1 - Math.Exp(-kpc / core)) / (1 - Math.Exp(-OurKpc / core));

    /// <summary>How much gas there is in the middle of the layer, in atoms in a cubic centimetre: <paramref name="angle"/> is measured round the middle from our own direction.</summary>
    public double GasAt(double kpc, double angle)
    {
        if (kpc <= 0.01) return 0;
        double smooth = (1 - Math.Exp(-kpc * kpc / (hollow * hollow))) * (kpc < EdgeKpc ? 1 : Math.Exp(-(kpc - EdgeKpc) / 2.6));
        double wind = Math.Log(kpc / OurKpc) / Math.Tan(PitchDegrees * Math.PI / 180);
        double arm = Math.Exp(3.2 * (Math.Cos(Arms * (angle * Turns + wind) + armPhase) - 1));
        return 0.75 * smooth * (1 - armDepth + 2.4 * armDepth * arm);
    }

    /// <summary>The same with its clumps, for the galaxy seen from above.</summary>
    public double ClumpyGasAt(double kpc, double angle) =>
        GasAt(kpc, angle) * Clumps(kpc * Math.Cos(angle), kpc * Math.Sin(angle), 0);

    /// <summary>How much more or less gas a place holds than is even, about 0.3 to 2.5 times: clumps of a kiloparsec and smaller.</summary>
    double Clumps(double x, double y, double z) => Math.Exp(1.5 * (Noise(x * 1.3, y * 1.3, z * 3) + 0.6 * Noise(x * 3.1, y * 3.1, z * 7) - 0.8));

    /// <summary>The wisps of the gas close by, which lies in every direction: the same for a direction however far one looks.</summary>
    double Wisps(Vec3 d) => Math.Exp(1.7 * (Noise(d.X * 2.6, d.Y * 2.6, d.Z * 2.6) + 0.6 * Noise(d.X * 6.5, d.Y * 6.5, d.Z * 6.5) + 0.35 * Noise(d.X * 15, d.Y * 15, d.Z * 15) - 0.975));

    /// <summary>A smooth noise in space, 0 to 1: dice at whole places, eased between.</summary>
    double Noise(double x, double y, double z)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y), iz = (int)Math.Floor(z);
        double fx = Ease(x - ix), fy = Ease(y - iy), fz = Ease(z - iz);
        return Mix(Mix(Mix(At(ix, iy, iz), At(ix + 1, iy, iz), fx), Mix(At(ix, iy + 1, iz), At(ix + 1, iy + 1, iz), fx), fy),
            Mix(Mix(At(ix, iy, iz + 1), At(ix + 1, iy, iz + 1), fx), Mix(At(ix, iy + 1, iz + 1), At(ix + 1, iy + 1, iz + 1), fx), fy), fz);
    }

    static double Ease(double t) => t * t * (3 - 2 * t);
    static double Mix(double a, double b, double t) => a + (b - a) * t;

    double At(int x, int y, int z)
    {
        unchecked
        {
            uint h = salt ^ (uint)x * 374761393u ^ (uint)y * 668265263u ^ (uint)z * 2147483647u;
            h = (h ^ h >> 13) * 1274126177u;
            h = (h ^ h >> 16) * 2246822519u;
            return (h ^ h >> 13) / (double)uint.MaxValue;
        }
    }

    /// <summary>Where a direction of the sky lies in the galaxy: its longitude from the middle and its latitude from the plane, in radians.</summary>
    public (double Longitude, double Latitude) Place(Vec3 direction)
    {
        Vec3 d = direction.Normalized;
        return (Math.Atan2(d.Dot(ahead), d.Dot(toMiddle)), Math.Asin(Math.Clamp(d.Dot(pole), -1, 1)));
    }

    /// <summary>The direction of a place in the galaxy's plane, by its longitude in radians.</summary>
    public Vec3 OnPlane(double longitude) => toMiddle * Math.Cos(longitude) + ahead * Math.Sin(longitude);

    /// <summary>The line heard in a direction, in kelvin for each channel (<see cref="SpeedOf"/>), with nothing but the gas itself in it. The caller's array of <see cref="Channels"/> is filled.</summary>
    public void Line(Vec3 direction, double[] kelvin, double[] scratch)
    {
        Array.Clear(scratch, 0, Channels);
        (double l, double b) = Place(direction);
        double wisps = Wisps(direction.Normalized);
        double sinL = Math.Sin(l), cosL = Math.Cos(l), cosB = Math.Cos(b), sinB = Math.Sin(b);
        for (double s = StepKpc / 2; s < FarthestKpc; s += StepKpc)
        {
            double flat = s * cosB, x = OurKpc - flat * cosL, y = flat * sinL, z = s * sinB;
            double kpc = Math.Sqrt(x * x + y * y);
            double thick = 0.14 + 0.03 * Math.Max(0, kpc - OurKpc), angle = Math.Atan2(y, x);
            double off = (z - warp * Math.Max(0, kpc - OurKpc) * Math.Sin(angle - warpPhase)) / thick;
            if (Math.Abs(off) > 4)
            {
                if (Math.Abs(z) > 6) break;
                continue;
            }
            double gas = GasAt(kpc, angle) * Math.Exp(-0.5 * off * off);
            if (gas < 1e-4) continue;
            // Close by, the wisps; beyond, the clumps of wherever the line has come to.
            double near = Math.Exp(-s / 0.8);
            gas *= near * wisps + (near > 0.98 ? 0 : (1 - near) * Clumps(x, y, z));
            double speed = (SpeedAt(kpc) * OurKpc / Math.Max(kpc, 0.05) - OurSpeedKms) * sinL * cosB;
            double at = (speed + MostKms) / ChannelKms - 0.5;
            int low = (int)Math.Floor(at);
            if (low < 0 || low + 1 >= Channels) continue;
            double part = at - low, depth = gas * StepKpc * DepthPerKpc / ChannelKms;
            scratch[low] += depth * (1 - part);
            scratch[low + 1] += depth * part;
        }
        for (int i = 0; i < Channels; i++)
        {
            double depth = 0;
            for (int k = -Reach; k <= Reach; k++)
                if (i + k >= 0 && i + k < Channels) depth += scratch[i + k] * Smoothing[k + Reach];
            kelvin[i] = depth <= 0 ? 0 : SpinK * (1 - Math.Exp(-depth));
        }
        Vec3 look = direction.Normalized;
        foreach (GalaxyCloud cloud in Clouds)
        {
            double cosine = look.Dot(cloud.Direction), wide = cloud.RadiusDegrees * Math.PI / 180;
            if (cosine < Math.Cos(Math.Min(Math.PI, 3 * wide))) continue;
            double away = Math.Acos(Math.Clamp(cosine, -1, 1)) / wide, warm = cloud.PeakK * Math.Exp(-0.5 * away * away);
            for (int i = 0; i < Channels; i++)
            {
                double fast = (SpeedOf(i) - cloud.SpeedKms) / 11;
                if (Math.Abs(fast) < 4) kelvin[i] += warm * Math.Exp(-0.5 * fast * fast);
            }
        }
    }

    /// <summary>The whole of a line and the speed in its middle.</summary>
    public static SkyPoint Sum(double[] kelvin)
    {
        double all = 0, half = 0;
        for (int i = 0; i < Channels; i++) all += kelvin[i];
        if (all <= 0) return default;
        for (int i = 0; i < Channels; i++)
        {
            half += kelvin[i];
            if (half >= all / 2) return new SkyPoint(all * ChannelKms, SpeedOf(i));
        }
        return new SkyPoint(all * ChannelKms, 0);
    }

    public static double SpeedOf(int channel) => -MostKms + (channel + 0.5) * ChannelKms;

    const int Reach = 6;

    static double[] Kernel()
    {
        var made = new double[2 * Reach + 1];
        double all = 0;
        for (int k = -Reach; k <= Reach; k++) all += made[k + Reach] = Math.Exp(-0.5 * Math.Pow(k * ChannelKms / SpreadKms, 2));
        for (int i = 0; i < made.Length; i++) made[i] /= all;
        return made;
    }

    /// <summary>A small dice of our own (SplitMix64), so a world's galaxy never changes with the .NET it runs on.</summary>
    struct Dice(int seed)
    {
        ulong state = unchecked((ulong)seed * 0x9E3779B97F4A7C15UL + 0x1420405751UL);

        public double Between(double least, double most)
        {
            ulong z = state += 0x9E3779B97F4A7C15UL;
            z = (z ^ z >> 30) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ z >> 27) * 0x94D049BB133111EBUL;
            z ^= z >> 31;
            return least + (most - least) * ((z >> 11) / (double)(1UL << 53));
        }
    }
}

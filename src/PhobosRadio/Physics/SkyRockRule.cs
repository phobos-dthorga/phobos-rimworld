using System;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>One place of a rock's skin: where it is, and which way it faces, the rock about 1 in radius.</summary>
public readonly record struct RockPoint(float X, float Y, float Z, float NormalX, float NormalY, float NormalZ);

/// <summary>
/// A rock on its way, as a radar draws it (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HT10). Game-free. Its shape comes from its own number: a lumpy ball with dents, or one
/// with a waist. What comes back first is its near side; what turns towards the radar comes back higher.
/// </summary>
public static class SkyRockRule
{
    /// <summary>How tall the radar's line of sight stands over the rock's own middle, as a sine and a cosine.</summary>
    const float Over = 0.34f, Along = 0.94f;

    /// <summary>How wide one is, in metres: mostly small, seldom large.</summary>
    public static double AcrossMetres(SkyDice dice) => Math.Round(Math.Exp(dice.Between(Math.Log(1.5), Math.Log(9))), 1);

    public static RockPoint[] Shape(int number, int points = 9000)
    {
        var dice = new SkyDice(number, 5000);
        var lumps = new (Vec3 At, double High, double Sharp)[7];
        var dents = new (Vec3 At, double Wide)[6];
        for (int i = 0; i < lumps.Length; i++) lumps[i] = (Way(ref dice), dice.Between(0.12, 0.38), dice.Between(2, 7));
        for (int i = 0; i < dents.Length; i++) dents[i] = (Way(ref dice), dice.Between(0.16, 0.41));
        bool waist = dice.Below(2) == 1;
        var made = new RockPoint[points];
        for (int i = 0; i < points; i++)
        {
            double z = 1 - 2 * (i + 0.5) / points, round = i * 2.399963, flat = Math.Sqrt(1 - z * z), cos = Math.Cos(round), sin = Math.Sin(round);
            var n = new Vec3(cos * flat, sin * flat, z);
            Vec3 u = new(-sin, cos, 0), w = new(-z * cos, -z * sin, flat);
            double high = High(n), du = (High((n + u * 0.02).Normalized) - High((n + u * -0.02).Normalized)) / 0.04 / high, dw = (High((n + w * 0.02).Normalized) - High((n + w * -0.02).Normalized)) / 0.04 / high;
            Vec3 faces = (n + u * -du + w * -dw).Normalized;
            made[i] = new RockPoint((float)(n.X * high), (float)(n.Y * high), (float)(n.Z * high), (float)faces.X, (float)faces.Y, (float)faces.Z);
        }
        return made;

        double High(Vec3 n)
        {
            double high = 0.78;
            foreach ((Vec3 at, double more, double sharp) in lumps) high += more * Math.Exp(sharp * (n.Dot(at) - 1));
            foreach ((Vec3 at, double wide) in dents)
            {
                double off = Math.Acos(Math.Clamp(n.Dot(at), -1, 1)) / wide;
                if (off < 1.25) high -= off < 1 ? 0.1 * (1 - off * off) : -0.02;
            }
            return waist ? high * (0.62 + 0.75 * n.X * n.X) : high;
        }

        static Vec3 Way(ref SkyDice dice) => new Vec3(dice.Bell(), dice.Bell(), dice.Bell() + 1e-6).Normalized;
    }

    /// <summary>
    /// The radar's picture of it, turned so far round: how much comes back, by how late it is (down) and how much higher or lower (across), its strongest 1. The caller's square of
    /// <paramref name="side"/> places is filled.
    /// </summary>
    public static void Echo(RockPoint[] rock, double turned, int side, float[] picture)
    {
        Array.Clear(picture, 0, side * side);
        float cos = (float)Math.Cos(turned), sin = (float)Math.Sin(turned), most = 0;
        foreach (RockPoint p in rock)
        {
            float x = p.X * cos - p.Y * sin, y = p.X * sin + p.Y * cos, ny = p.NormalX * sin + p.NormalY * cos, lit = -ny * Along + p.NormalZ * Over;
            if (lit <= 0) continue;
            int across = (int)((x / 3 + 0.5f) * side), late = (int)(((y * Along - p.Z * Over) / 3 + 0.5f) * side);
            if (across < 0 || late < 0 || across >= side || late >= side) continue;
            float here = picture[late * side + across] += lit * lit * lit;
            if (here > most) most = here;
        }
        if (most <= 0) return;
        for (int i = 0; i < side * side; i++) picture[i] /= most;
    }
}

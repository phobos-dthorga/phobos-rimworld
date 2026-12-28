using System;

namespace Phobos.Radio.Physics;

/// <summary>How a joint paper's figure is drawn (Radio 0.161.0).</summary>
public enum JointFigure { Curve, Bars, Scatter }

/// <summary>What a paper's measurements did, which its words say as well. <see cref="NoRule"/>, since Radio 0.586.0, only of real ones (<see cref="FigureFitRule"/>): nothing that is more than chance.</summary>
public enum JointShape { Climbs, Levels, Peaks, Falls, Dips, NoRule }

/// <summary>
/// The figure in a joint paper whose field the game holds no figures for (Radio 0.161.0; docs/development/radio-data-links.md, DL68), from its seed alone: what the measurements did, and the measurements
/// themselves, so the figure and the words agree and the same paper always draws the same figure. Game-free; heights are fractions of the figure, from its foot.
/// Invented measurements: they stand for nothing in the game, and since Radio 0.586.0 the paper says that it is a sketch.
/// </summary>
public static class JointFigureRule
{
    public static JointShape Shape(int seed) => (JointShape)(Mix((uint)seed ^ 0x51ED270Bu) % 5u);

    /// <summary>The line the measurements lie about, from 0 at the figure's left to 1 at its right.</summary>
    public static float Line(JointShape shape, int seed, float along)
    {
        float bend = 0.35f + 0.3f * Part(seed, 1001), t = Math.Clamp(along, 0f, 1f);
        // How far from the turn, so that both ends of the figure are well away from it wherever it falls.
        float off = t < bend ? (bend - t) / bend : (t - bend) / (1f - bend);
        return shape switch
        {
            JointShape.Climbs => 0.12f + 0.74f * t,
            JointShape.Levels => 0.12f + 0.72f * (1f - (float)Math.Exp(-4.5 * t)),
            JointShape.Peaks => 0.86f - 0.62f * off * off,
            JointShape.Falls => 0.12f + 0.76f * (float)Math.Exp(-3.0 * t),
            JointShape.NoRule => 0.5f,
            _ => 0.18f + 0.62f * off * off,
        };
    }

    /// <summary>The measurements: how far along each was taken, and how high it came.</summary>
    public static (float Along, float Height)[] Points(JointFigure figure, int seed)
    {
        JointShape shape = Shape(seed);
        int count = figure switch { JointFigure.Bars => 6, JointFigure.Curve => 9, _ => 22 };
        float scatter = figure switch { JointFigure.Bars => 0.05f, JointFigure.Curve => 0.03f, _ => 0.09f };
        var points = new (float, float)[count];
        for (int i = 0; i < count; i++)
        {
            float along = (i + 0.5f) / count;
            if (figure == JointFigure.Scatter) along = Math.Clamp(along + (Part(seed, i * 2) - 0.5f) / count, 0.02f, 0.98f);
            points[i] = (along, Math.Clamp(Line(shape, seed, along) + (Part(seed, i * 2 + 1) - 0.5f) * 2f * scatter, 0.03f, 0.97f));
        }
        return points;
    }

    static float Part(int seed, int at) => Mix((uint)seed + (uint)at * 0x9E3779B9u) % 10000u / 10000f;

    static uint Mix(uint x)
    {
        x ^= x >> 16;
        x *= 0x85EBCA6Bu;
        x ^= x >> 13;
        x *= 0xC2B2AE35u;
        x ^= x >> 16;
        return x;
    }
}

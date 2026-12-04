using System.Diagnostics;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;

namespace Phobos.Radio.UI;

/// <summary>
/// The map of the sky as pictures (Radio 0.185.0; docs/development/radio-hydrogen-line.md, HL5): its strength, its speeds, and the galaxy from above. Worked out from the galaxy a strip at a
/// time while the window is open, a few thousandths of a second a frame, and kept for the session.
/// <para>Cost: nothing while the window is shut. After a load, a whole map takes about a second to fill in; after that, one strip when one is worked out.</para>
/// </summary>
public static class SkyMapPicture
{
    const int Columns = SkySurveyRule.Columns, Rows = SkySurveyRule.Rows;
    public const int AboveSize = 200;
    /// <summary>The most time a frame may spend on it, in milliseconds.</summary>
    const double MostMs = 3;

    static Texture2D? strength, speed, above;
    static readonly SkyPoint[] points = new SkyPoint[Columns * Rows];
    static readonly bool[] heard = new bool[Rows];
    static readonly float[] drawn = new float[Rows];
    static int aboveRow;
    static int seed;
    static readonly double[] line = new double[Galaxy.Channels], scratch = new double[Galaxy.Channels];

    static readonly Color Unknown = new(0.07f, 0.07f, 0.085f);

    public static Texture2D Strength => strength!;
    public static Texture2D Speed => speed!;
    public static Texture2D Above => above!;

    static Texture2D Make(int width, int height)
    {
        var made = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "PhobosRadioSkyMap" };
        var blank = new Color[width * height];
        for (int i = 0; i < blank.Length; i++) blank[i] = Unknown;
        made.SetPixels(blank);
        made.Apply(false);
        return made;
    }

    /// <summary>Brings the pictures up to what is known now, within a frame's share of time. <paramref name="fromAbove"/>: the galaxy from above is looked at.</summary>
    public static void Update(bool fromAbove)
    {
        if (strength == null || speed == null || above == null || seed != SkySurvey.GalaxySeed) Begin();
        var clock = Stopwatch.StartNew();
        bool changed = false;
        for (int row = 0; row < Rows && clock.Elapsed.TotalMilliseconds < MostMs; row++)
        {
            float weight = SkySurvey.Weights[row];
            if (weight == drawn[row]) continue;
            Row(row, weight);
            changed = true;
        }
        if (changed)
        {
            strength!.Apply(false);
            speed!.Apply(false);
        }
        if (!fromAbove || aboveRow >= AboveSize) return;
        Galaxy galaxy = SkySurvey.Galaxy;
        while (aboveRow < AboveSize && clock.Elapsed.TotalMilliseconds < MostMs)
        {
            for (int x = 0; x < AboveSize; x++)
            {
                (float r, float g, float b) = SkyMapArt.Above(galaxy, 2.0 * (x + 0.5) / AboveSize - 1, 2.0 * (aboveRow + 0.5) / AboveSize - 1);
                above!.SetPixel(x, aboveRow, new Color(r, g, b));
            }
            aboveRow++;
        }
        above!.Apply(false);
    }

    static void Begin()
    {
        foreach (Texture2D? old in new[] { strength, speed, above })
            if (old != null) Object.Destroy(old);
        (strength, speed, above) = (Make(Columns, Rows), Make(Columns, Rows), Make(AboveSize, AboveSize));
        System.Array.Clear(heard, 0, Rows);
        System.Array.Clear(drawn, 0, Rows);
        (aboveRow, seed) = (0, SkySurvey.GalaxySeed);
    }

    static void Row(int row, float weight)
    {
        drawn[row] = weight;
        // The noise left in the whole of a line: each channel's, added as noise adds.
        double grain = weight > 0 ? SkySurveyRule.NoiseOf(weight) * Galaxy.ChannelKms * System.Math.Sqrt(Galaxy.Channels) : 0;
        for (int column = 0; column < Columns; column++)
        {
            // A picture's first row is its lowest, the map's is its highest.
            int y = Rows - 1 - row;
            if (weight <= 0)
            {
                strength!.SetPixel(column, y, Unknown);
                speed!.SetPixel(column, y, Unknown);
                continue;
            }
            if (!heard[row])
            {
                SkySurvey.Galaxy.Line(SkySurveyRule.Direction(column, row), line, scratch);
                points[row * Columns + column] = Galaxy.Sum(line);
            }
            SkyPoint point = points[row * Columns + column];
            double bright = SkyMapArt.Brightness(point.StrengthKKms + grain * SkySurveyRule.Grain(column, row, -1));
            (float r, float g, float b) = SkyMapArt.Glow(bright);
            strength!.SetPixel(column, y, new Color(r, g, b));
            (r, g, b) = SkyMapArt.Shift(point.SpeedKms, bright);
            speed!.SetPixel(column, y, new Color(r, g, b));
        }
        if (weight > 0) heard[row] = true;
    }

    /// <summary>The line at a place of the map with the noise left in it, into the caller's array of <see cref="Galaxy.Channels"/>. False where nothing is known.</summary>
    public static bool Line(int column, int row, double[] kelvin)
    {
        float weight = SkySurvey.Weights[row];
        if (weight <= 0) return false;
        SkySurvey.Galaxy.Line(SkySurveyRule.Direction(column, row), kelvin, scratch);
        double noise = SkySurveyRule.NoiseOf(weight);
        for (int i = 0; i < kelvin.Length; i++) kelvin[i] += noise * SkySurveyRule.Grain(column, row, i);
        return true;
    }
}

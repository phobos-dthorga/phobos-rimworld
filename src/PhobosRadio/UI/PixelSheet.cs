using Phobos.Radio.Physics;
using UnityEngine;

namespace Phobos.Radio.UI;

/// <summary>
/// A small picture drawn point by point and shown as one texture (Radio 0.193.0): what the telescopes' screens and their prints are painted on. Its first row is the lowest.
/// <para>Cost: one array and one texture for as long as it is kept; <see cref="Show"/> hands the whole of it to the graphics card, so a moving one is drawn 10 to 15 times a second, not each
/// frame.</para>
/// </summary>
public sealed class PixelSheet
{
    public readonly int Width, Height;
    public readonly Color32[] Points;
    Texture2D? texture;

    public PixelSheet(int width, int height)
    {
        (Width, Height, Points) = (width, height, new Color32[width * height]);
    }

    public void Clear(Color32 colour) => System.Array.Fill(Points, colour);

    public void Set(int x, int y, Color32 colour)
    {
        if (x >= 0 && y >= 0 && x < Width && y < Height) Points[y * Width + x] = colour;
    }

    /// <summary>Lays a colour over a point by a share, 0 to 1.</summary>
    public void Blend(int x, int y, Color32 colour, float share)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height || share <= 0f) return;
        Points[y * Width + x] = Color32.Lerp(Points[y * Width + x], colour, share);
    }

    public void Box(int x, int y, int width, int height, Color32 colour)
    {
        for (int j = Mathf.Max(0, y); j < Mathf.Min(Height, y + height); j++)
            for (int i = Mathf.Max(0, x); i < Mathf.Min(Width, x + width); i++) Points[j * Width + i] = colour;
    }

    /// <summary>A soft line, so wide.</summary>
    public void Line(float x0, float y0, float x1, float y1, Color32 colour, float wide = 1f)
    {
        float dx = x1 - x0, dy = y1 - y0, length = Mathf.Max(0.001f, Mathf.Sqrt(dx * dx + dy * dy)), half = wide / 2f;
        int left = Mathf.FloorToInt(Mathf.Min(x0, x1) - half - 1f), right = Mathf.CeilToInt(Mathf.Max(x0, x1) + half + 1f);
        int low = Mathf.FloorToInt(Mathf.Min(y0, y1) - half - 1f), high = Mathf.CeilToInt(Mathf.Max(y0, y1) + half + 1f);
        for (int y = Mathf.Max(0, low); y <= Mathf.Min(Height - 1, high); y++)
            for (int x = Mathf.Max(0, left); x <= Mathf.Min(Width - 1, right); x++)
            {
                float along = Mathf.Clamp(((x - x0) * dx + (y - y0) * dy) / (length * length), 0f, 1f);
                float ex = x - x0 - along * dx, ey = y - y0 - along * dy;
                Blend(x, y, colour, Mathf.Clamp01(half + 0.5f - Mathf.Sqrt(ex * ex + ey * ey)));
            }
    }

    /// <summary>A shaded ball, lit from above on the left.</summary>
    public void Ball(float cx, float cy, float radius, Color colour, float share = 1f)
    {
        for (int y = Mathf.Max(0, Mathf.FloorToInt(cy - radius - 1f)); y <= Mathf.Min(Height - 1, Mathf.CeilToInt(cy + radius + 1f)); y++)
            for (int x = Mathf.Max(0, Mathf.FloorToInt(cx - radius - 1f)); x <= Mathf.Min(Width - 1, Mathf.CeilToInt(cx + radius + 1f)); x++)
            {
                float u = (x - cx) / radius, v = (y - cy) / radius, r = Mathf.Sqrt(u * u + v * v), edge = Mathf.Clamp01((1f - r) * radius + 0.5f);
                if (edge <= 0f) continue;
                float out2 = Mathf.Sqrt(Mathf.Max(0f, 1f - r * r)), light = Mathf.Max(0f, -0.48f * u + 0.56f * v + 0.67f * out2), shine = Mathf.Pow(light, 18f) * 0.75f;
                Color lit = colour * (0.22f + 0.95f * light) + new Color(shine, shine, shine);
                lit.a = 1f;
                Blend(x, y, lit, edge * share);
            }
    }

    /// <summary>A glow that fades to its edge.</summary>
    public void Glow(float cx, float cy, float radius, Color colour, float share)
    {
        for (int y = Mathf.Max(0, (int)(cy - radius)); y <= Mathf.Min(Height - 1, (int)(cy + radius)); y++)
            for (int x = Mathf.Max(0, (int)(cx - radius)); x <= Mathf.Min(Width - 1, (int)(cx + radius)); x++)
            {
                float r = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / radius;
                if (r < 1f) Blend(x, y, colour, (1f - r) * (1f - r) * share);
            }
    }

    /// <summary>The picture as it is now.</summary>
    public Texture2D Show()
    {
        Texture2D shown = Texture;
        shown.SetPixels32(Points);
        shown.Apply(false);
        return shown;
    }

    /// <summary>The picture as it was last shown: plain night until then.</summary>
    public Texture2D Texture
    {
        get
        {
            if (texture != null) return texture;
            texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "PhobosRadioTelescope" };
            var night = new Color32[Width * Height];
            System.Array.Fill(night, new Color32(6, 8, 16, 255));
            texture.SetPixels32(night);
            texture.Apply(false);
            return texture;
        }
    }

    public void Drop()
    {
        if (texture != null) Object.Destroy(texture);
        texture = null;
    }

    // ---- Colours ----

    static readonly (float At, Color Colour)[] ramp =
    {
        (0f, new Color32(28, 23, 64, 255)), (0.25f, new Color32(84, 33, 122, 255)), (0.5f, new Color32(176, 51, 112, 255)), (0.72f, new Color32(240, 115, 59, 255)),
        (0.88f, new Color32(250, 199, 89, 255)), (1f, new Color32(255, 245, 209, 255)),
    };
    static readonly Color32[] steps = MakeSteps();

    static Color32[] MakeSteps()
    {
        var made = new Color32[256];
        for (int i = 0; i < made.Length; i++)
        {
            float at = i / 255f;
            int place = 1;
            while (place < ramp.Length - 1 && ramp[place].At < at) place++;
            (float from, Color low) = ramp[place - 1];
            (float to, Color high) = ramp[place];
            made[i] = Color.Lerp(low, high, (at - from) / (to - from));
        }
        return made;
    }

    /// <summary>From night through violet and orange to near white, for a strength from 0 to 1.</summary>
    public static Color32 Heat(double strength) => steps[Mathf.Clamp((int)(strength * 255), 0, 255)];

    /// <summary>The colour of a speed from −1 (toward, blue) to 1 (away, red), and how bright.</summary>
    public static Color32 Speed(double speed, double bright)
    {
        float a = Mathf.Pow(Mathf.Clamp01((float)System.Math.Abs(speed)), 0.8f), light = Mathf.Clamp01((float)bright);
        Color end = speed < 0 ? new Color(0.23f, 0.52f, 1f) : new Color(1f, 0.33f, 0.24f);
        Color colour = Color.Lerp(new Color(0.81f, 0.81f, 0.83f), end, a) * light + new Color(0.016f, 0.024f, 0.055f);
        colour.a = 1f;
        return colour;
    }

    /// <summary>A number that is the same each time it is asked for, of a bell: mean 0, spread 1.</summary>
    public static float Grain(int a, int b, int c) => (float)SkySurveyRule.Grain(a, b, c);
}

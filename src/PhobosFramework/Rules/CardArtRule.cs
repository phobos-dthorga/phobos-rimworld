using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a card is printed on, by its faction's tech level (Radio 0.59.0; agent's choices).</summary>
public enum CardStock
{
    Hide,
    Parchment,
    Card,
    Glossy,
}

/// <summary>The ground of a card's picture, by the place's biome (Radio 0.59.0).</summary>
public enum CardGround
{
    Grass,
    Trees,
    Dunes,
    Snow,
    Swamp,
}

/// <summary>
/// A card's drawn picture, game-free: ridgelines from the tile's hills, the sky from the hour, the stock from the faction's tech level and a
/// signature, each from a seed, so the same card always draws the same picture. Heights and positions are fractions of the picture (0 at the
/// bottom, 1 at the top). Made for the radio's QSL cards (Radio 0.59.0; docs/development/radio-qsl-cards.md, part B); in the Framework since
/// 0.472.0 (docs/development/identity-cards.md, ID15), so the Identity cards, and other modders' cards, can draw a place without the radio.
/// </summary>
public static class CardArtRule
{
    /// <summary>
    /// One ridgeline across the picture: <paramref name="width"/> heights. Hills from 0 (flat) to 5 (impassable) set how high and how rough;
    /// <paramref name="layer"/> 0 is the farthest and highest, each nearer layer lower. Authored figures (agent's).
    /// </summary>
    public static float[] Ridge(int seed, int hills, int width, int layer)
    {
        hills = Math.Max(0, Math.Min(5, hills));
        float baseHeight = new[] { 0.30f, 0.34f, 0.40f, 0.50f, 0.62f, 0.72f }[hills] - layer * 0.12f;
        float rough = new[] { 0.02f, 0.03f, 0.06f, 0.12f, 0.20f, 0.24f }[hills] * (1f - layer * 0.25f);
        var heights = new float[width];
        // Three octaves of seeded sine waves: smooth, and the same for the same seed.
        uint s = Mix((uint)seed * 31u + (uint)layer);
        double p1 = s % 1000 / 1000.0 * Math.PI * 2, p2 = Mix(s) % 1000 / 1000.0 * Math.PI * 2, p3 = Mix(s + 7) % 1000 / 1000.0 * Math.PI * 2;
        for (int x = 0; x < width; x++)
        {
            double t = (double)x / Math.Max(1, width - 1);
            double wave = Math.Sin(t * Math.PI * 2 * 1.3 + p1) * 0.55 + Math.Sin(t * Math.PI * 2 * 3.1 + p2) * 0.3 + Math.Sin(t * Math.PI * 2 * 7.7 + p3) * 0.15;
            heights[x] = Clamp01(baseHeight + (float)wave * rough);
        }
        return heights;
    }

    /// <summary>The sky's colour at the top and at the horizon (RGB, 0 to 1) for the local hour: night, dawn and dusk, day.</summary>
    public static (float[] Top, float[] Horizon) Sky(double localHour)
    {
        double h = ((localHour % 24) + 24) % 24;
        float[] nightTop = { 0.04f, 0.05f, 0.12f }, nightLow = { 0.10f, 0.12f, 0.25f };
        float[] dayTop = { 0.25f, 0.50f, 0.85f }, dayLow = { 0.70f, 0.84f, 0.95f };
        float[] glowTop = { 0.30f, 0.25f, 0.50f }, glowLow = { 0.98f, 0.60f, 0.35f };
        // Dawn round 6, dusk round 18, an hour and a half either side (authored).
        double fromGlow = Math.Min(Math.Abs(h - 6), Math.Abs(h - 18));
        if (fromGlow < 1.5)
        {
            float g = (float)(1 - fromGlow / 1.5);
            bool day = h > 6 && h < 18;
            return (Mix3(day ? dayTop : nightTop, glowTop, g), Mix3(day ? dayLow : nightLow, glowLow, g));
        }
        return h > 6 && h < 18 ? (dayTop, dayLow) : (nightTop, nightLow);
    }

    /// <summary>Where the sun or moon sits (x, y as fractions), by the hour: up from the left at dawn, highest at noon or midnight.</summary>
    public static (float X, float Y) Light(double localHour)
    {
        double h = ((localHour % 24) + 24) % 24;
        double t = (h >= 6 && h < 18 ? h - 6 : (h + 6) % 24) / 12.0;
        return ((float)(0.1 + 0.8 * t), (float)(0.45 + 0.4 * Math.Sin(t * Math.PI)));
    }

    /// <summary>The stock for a tech level, as the game numbers them (Neolithic 2, Medieval 3, Industrial 4, Spacer 5, Ultra 6, Archotech 7).</summary>
    public static CardStock Stock(int techLevel) => techLevel <= 2 ? CardStock.Hide : techLevel == 3 ? CardStock.Parchment : techLevel == 4 ? CardStock.Card : CardStock.Glossy;

    /// <summary>The ground for a biome, by its name's words (mod biomes too); grass for anything else.</summary>
    public static CardGround Ground(string biomeName)
    {
        string n = biomeName.ToLowerInvariant();
        if (Has(n, "desert", "arid", "dune", "badland")) return CardGround.Dunes;
        if (Has(n, "ice", "tundra", "glacial", "snow", "frozen")) return CardGround.Snow;
        if (Has(n, "swamp", "marsh", "bog", "wetland")) return CardGround.Swamp;
        if (Has(n, "forest", "jungle", "taiga", "boreal", "wood")) return CardGround.Trees;
        return CardGround.Grass;
    }

    /// <summary>
    /// A signature: a pen squiggle as points across a box (x, y as fractions), seeded by the name, so each operator signs the same way.
    /// </summary>
    public static List<(float X, float Y)> Signature(string name, int points = 24)
    {
        uint s = 2166136261u;
        foreach (char c in name) s = (s ^ c) * 16777619u;
        var line = new List<(float, float)>(points);
        double phase = Mix(s) % 1000 / 1000.0 * Math.PI * 2, loops = 2 + Mix(s + 1) % 3;
        for (int i = 0; i < points; i++)
        {
            double t = (double)i / (points - 1);
            double y = 0.5 + 0.35 * Math.Sin(t * Math.PI * 2 * loops + phase) * (0.6 + 0.4 * Math.Sin(t * Math.PI));
            line.Add(((float)(0.05 + 0.9 * t), Clamp01((float)y)));
        }
        return line;
    }

    /// <summary>Which of <paramref name="count"/> things a seed picks: the same for the same seed, spread across them. The QSL cards' own pick,
    /// so their trees stand where they stood before the move.</summary>
    public static int Pick(int seed, int count) => count <= 0 ? 0 : (int)(Mix((uint)seed ^ 0x85EBCA6Bu) % (uint)count);

    /// <summary>
    /// Whether a pixel of a stamp's picture is cut away by its perforations (Framework 0.472.0, ID10): round holes
    /// <paramref name="hole"/> pixels across, along every edge, one each two holes' width.
    /// </summary>
    public static bool Perforated(int x, int y, int width, int height, int hole)
    {
        if (hole <= 1 || x < 0 || y < 0 || x >= width || y >= height) return false;
        int r = hole / 2, step = hole * 2;
        int fromSide = Math.Min(x, width - 1 - x), fromEnd = Math.Min(y, height - 1 - y);
        if (fromSide > r && fromEnd > r) return false;
        // Along a top or bottom edge the holes go by x; along a side, by y.
        bool endEdge = fromEnd <= fromSide;
        int along = (endEdge ? x : y) % step - r;
        int across = endEdge ? fromEnd : fromSide;
        return along * along + across * across <= r * r;
    }

    /// <summary>
    /// Fine cracks across a card's picture (Framework 0.473.0; docs/development/identity-keepsakes-and-duplicates.md, DU3): the pixels of a few thin
    /// lines that wander in from the edges, seeded, so the same card cracks the same way. None at <paramref name="amount"/> 0; more and longer
    /// cracks as it grows to 1. Every point lies on the picture.
    /// </summary>
    public static List<(int X, int Y)> Cracks(int seed, double amount, int width, int height)
    {
        var points = new List<(int X, int Y)>();
        if (!(amount > 0) || width <= 0 || height <= 0) return points;
        amount = Math.Min(1.0, amount);
        int cracks = 1 + (int)(amount * 4);
        int steps = (int)(Math.Max(width, height) * (0.15 + 0.5 * amount));
        uint s = Mix((uint)seed ^ 0x2545F491u);
        for (int c = 0; c < cracks; c++)
        {
            // Each crack starts on an edge and heads inward, turning a little at each step.
            s = Mix(s + (uint)c + 1u);
            double x, y, heading;
            switch (s % 4)
            {
                case 0: (x, y, heading) = (s / 7 % (uint)width, 0, Math.PI / 2); break;
                case 1: (x, y, heading) = (s / 7 % (uint)width, height - 1, -Math.PI / 2); break;
                case 2: (x, y, heading) = (0, s / 7 % (uint)height, 0); break;
                default: (x, y, heading) = (width - 1, s / 7 % (uint)height, Math.PI); break;
            }
            for (int i = 0; i < steps; i++)
            {
                s = Mix(s);
                heading += (s % 1000 / 1000.0 - 0.5) * 0.9;
                x += Math.Cos(heading);
                y += Math.Sin(heading);
                if (x < 0 || y < 0 || x >= width || y >= height) break;
                points.Add(((int)x, (int)y));
            }
        }
        return points;
    }

    static bool Has(string text, params string[] words)
    {
        foreach (string w in words)
            if (text.Contains(w)) return true;
        return false;
    }

    static float[] Mix3(float[] a, float[] b, float t) => new[] { a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t };

    static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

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

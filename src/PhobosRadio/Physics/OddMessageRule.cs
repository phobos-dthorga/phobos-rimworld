using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>A message from somebody: so many pulses, which make a picture only when laid out <see cref="Width"/> across.</summary>
public sealed record OddMessage(int Width, int Height, bool[] Pulses, int Planets, int TheirPlanet, int Legs)
{
    public bool At(int column, int row) => Pulses[row * Width + column];
}

/// <summary>
/// The signal that is not natural (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HT14). Game-free. Each world's is composed afresh from its seed, after the real one sent from
/// Arecibo in 1974: so many pulses that only two numbers multiply to them, so there are only two ways to lay them out and one is a picture. Ours shows their star and its planets, with their own
/// raised; one of them; how many they are; and the dish that sent it.
/// </summary>
public static class OddMessageRule
{
    /// <summary>Two prime numbers each, so no other width makes a rectangle.</summary>
    static readonly (int Width, int Height)[] Sizes = { (29, 41), (31, 43), (29, 43), (31, 41) };

    /// <summary>The middle row of each being, drawn as half of it: the left half is its mirror image. A dragon among them, on purpose.</summary>
    static readonly string[][] Whole =
    {
        new[]
        {
            "....................##......", "...................####.##..", "..................#######...", "..........#.......####......", ".........###.....####.......", "........#####...####........",
            ".......#######.####.........", "......#############.........", ".....#########.####.........", "....####..##########........", "...####....########.........", "...###....##########........",
            "..###.....####..######......", "..##......###....#####......", "..##......##......##.##.....", "...##....##......##..##.....", "....###.###.....###.###.....",
        },
        new[]
        {
            "............................", "##........................##", ".####..................####.", "...#####............#####...", ".....######..##..######.....", ".......##############.......",
            ".........##########.........", "...........######...........", "...........######...........", "............####............", "............####............", ".............##.............",
            "............####............", "...........##..##...........", "............................", "............................", "............................",
        },
    };

    public static OddMessage Of(int seed)
    {
        var dice = new SkyDice(seed, 6000);
        (int width, int height) = Sizes[dice.Below(Sizes.Length)];
        var pulses = new bool[width * height];
        int middle = width / 2, row = 1;
        // Their star and its planets, their own one row higher.
        int planets = 3 + dice.Below(5), theirs = dice.Below(planets), room = (width - 8) / planets;
        for (int y = 0; y < 5; y++)
            for (int x = 0; x < 5; x++)
                if (Math.Abs(x - 2) + Math.Abs(y - 2) <= 2) Set(x + 1, row + y);
        for (int i = 0; i < planets; i++)
        {
            int at = 8 + i * room, big = dice.Below(2);
            Set(at, row + 2 - (i == theirs ? 2 : 0));
            if (big == 1) Set(at + 1, row + 2 - (i == theirs ? 2 : 0));
            if (i == theirs)
                for (int y = 2; y < 5; y++) Set(at, row + y);
        }
        row = 7;
        Line(row);
        row += 2;
        int legs = Being(ref dice, middle, row, width);
        row += 19;
        Line(row);
        // How many they are, in twos, the point that says where it starts under it.
        row += 2;
        for (int x = 2; x < width - 2; x++)
            if (x % 3 != 1 && (x == 2 || dice.Between(0, 1) < 0.55)) Set(x, row);
        Set(2, row + 1);
        row += 3;
        // The dish that sent it, and what it stands on.
        for (int x = -7; x <= 7; x++) Set(middle + x, row + 5 - (int)Math.Round(x * x / 10.0));
        for (int y = 0; y < 3; y++) Set(middle, row + y + 1);
        for (int y = 6; y < 9 && row + y < height; y++)
            for (int x = -(y - 5); x <= y - 5; x++) Set(middle + x, row + y);
        return new OddMessage(width, height, pulses, planets, theirs, legs);

        void Set(int x, int y)
        {
            if (x >= 0 && y >= 0 && x < width && y < height) pulses[y * width + x] = true;
        }

        void Line(int y)
        {
            for (int x = 0; x < width; x++) Set(x, y);
        }

        int Being(ref SkyDice dice, int middle, int top, int width)
        {
            double which = dice.Between(0, 1);
            if (which < 0.4)
            {
                string[] drawn = Whole[which < 0.28 ? 0 : 1];
                bool mirrored = dice.Below(2) == 1;
                for (int y = 0; y < drawn.Length; y++)
                    for (int x = 0; x < drawn[y].Length; x++)
                        if (drawn[y][x] == '#') Set(middle - drawn[y].Length / 2 + (mirrored ? drawn[y].Length - 1 - x : x), top + y);
                return which < 0.28 ? 4 : 2;
            }
            // Grown: a body that swells and narrows, a head, arms and legs, the same on both sides.
            int pairs = 1 + dice.Below(4), head = 1 + dice.Below(3), eyes = dice.Below(2);
            double wide = dice.Between(1.5, 4.2), waist = dice.Between(0.3, 0.9);
            for (int y = 0; y < 17; y++)
            {
                double half;
                if (y < head * 2) half = head * Math.Sqrt(Math.Max(0, 1 - Math.Pow((y - head + 0.5) / head, 2))) + 0.6;
                else if (y < 12) half = wide * (1 - waist * Math.Sin(Math.PI * (y - head * 2) / (12.0 - head * 2)) * 0.6);
                else half = 0;
                for (int x = 0; x <= (int)half; x++)
                {
                    if (eyes == 1 && y == head && x == 1 && head > 1) continue;
                    Both(x, top + y);
                }
            }
            for (int p = 0; p < pairs; p++)
            {
                // Each limb leaves the body, bends once, and ends in so many toes.
                int from = head * 2 + 1 + p * (10 - head * 2) / pairs, reach = 4 + dice.Below(Math.Max(1, width / 2 - 8)), bend = dice.Below(3) - 1, falls = 16 - from;
                for (int i = 0; i < reach; i++) Both((int)wide + i, top + from + bend * i / 3);
                int knee = (int)wide + reach, at = from + bend * reach / 3;
                for (int y = 0; y < Math.Min(falls, 3 + dice.Below(6)); y++) Both(knee, top + at + y);
                if (p == pairs - 1)
                    for (int y = 12; y < 17; y++) Both(1 + (y - 12) / 2, top + y);
            }
            return pairs * 2 + 2;

            void Both(int off, int y)
            {
                Set(middle + off, y);
                Set(middle - off, y);
            }
        }
    }

    /// <summary>How many rows so many pulses fill when laid out <paramref name="width"/> across.</summary>
    public static int Rows(OddMessage message, int width) => (message.Pulses.Length + width - 1) / width;

    /// <summary>Whether a whole number above 1 divides it only by itself.</summary>
    public static bool Prime(int number)
    {
        for (int i = 2; i * i <= number; i++)
            if (number % i == 0) return false;
        return number > 1;
    }
}

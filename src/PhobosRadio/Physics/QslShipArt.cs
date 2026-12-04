using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// The front of a ship's QSL card (Radio 0.182.0; docs/development/radio-orbit-gear.md, SG14), game-free and painted in code: the stars, the planet's edge with its
/// air, and a ship put together from a seed, so each ship has her own and the same card is always the same picture. Colours are red, green and blue from 0 to 1.
/// </summary>
public static class QslShipArt
{
    /// <summary>Paints the picture, its bottom row first: <paramref name="width"/> times <paramref name="height"/> colours, three figures each.</summary>
    public static float[] Paint(int seed, int width, int height)
    {
        var picture = new Canvas(width, height);
        var dice = new Dice(seed);
        Sky(picture, dice);
        Planet(picture, dice);
        Ship(picture, dice);
        return picture.Pixels;
    }

    static void Sky(Canvas picture, Dice dice)
    {
        for (int y = 0; y < picture.Height; y++)
            for (int x = 0; x < picture.Width; x++)
                picture.Set(x, y, 0.015f, 0.02f, 0.05f);
        for (int i = 0; i < picture.Width * picture.Height / 260; i++)
        {
            int x = dice.Next(picture.Width), y = dice.Next(picture.Height);
            float bright = 0.25f + 0.75f * (float)Math.Pow(dice.Share(), 3), warm = dice.Share() * 0.2f;
            picture.Set(x, y, bright, bright * (1f - warm * 0.5f), bright * (1f - warm));
            if (bright < 0.85f) continue;
            picture.Blend(x - 1, y, 0.7f, 0.75f, 0.9f, 0.35f);
            picture.Blend(x + 1, y, 0.7f, 0.75f, 0.9f, 0.35f);
            picture.Blend(x, y - 1, 0.7f, 0.75f, 0.9f, 0.35f);
            picture.Blend(x, y + 1, 0.7f, 0.75f, 0.9f, 0.35f);
        }
    }

    /// <summary>The planet from a low orbit: a wide curve across the foot of the picture, lit from one side, with clouds, and its air a thin blue line.</summary>
    static void Planet(Canvas picture, Dice dice)
    {
        double radius = picture.Width * (1.5 + dice.Share() * 0.8), top = picture.Height * (0.24 + dice.Share() * 0.1);
        double middleX = picture.Width * (0.3 + dice.Share() * 0.4), middleY = top - radius;
        double lit = dice.Share() < 0.5f ? -1 : 1, p1 = dice.Share() * 6.28, p2 = dice.Share() * 6.28;
        bool land = dice.Share() < 0.6f;
        for (int y = 0; y < picture.Height; y++)
            for (int x = 0; x < picture.Width; x++)
            {
                double dx = x - middleX, dy = y - middleY, out_ = Math.Sqrt(dx * dx + dy * dy) - radius;
                float light = (float)Clamp(0.62 + 0.5 * lit * (x - picture.Width / 2.0) / picture.Width, 0.15, 1);
                if (out_ > 0)
                {
                    float glow = (float)Math.Exp(-out_ / 4.5) * 0.85f * light;
                    if (glow > 0.01f) picture.Blend(x, y, 0.42f, 0.70f, 1f, glow);
                    continue;
                }
                // How the ground and the clouds lie: slow waves, squeezed toward the edge as a ball's are.
                double depth = Math.Sqrt(-out_ + 1) * 2.2;
                double ground = Math.Sin(dx * 0.028 + p1 + depth * 0.21) + 0.6 * Math.Sin(dx * 0.071 + p2 - depth * 0.33);
                double cloud = Math.Sin(dx * 0.052 - p2 + depth * 0.62 + Math.Sin(dx * 0.019 + p1) * 2.0) + 0.5 * Math.Sin(dx * 0.13 + depth * 0.9 + p1);
                (float r, float g, float b) = land && ground > 0.45 ? (0.24f, 0.36f, 0.18f) : (0.07f, 0.22f, 0.44f);
                float white = (float)Clamp((cloud - 0.35) * 0.9, 0, 0.85), haze = (float)Math.Exp(out_ / 7.0) * 0.6f;
                r += (0.93f - r) * white; g += (0.95f - g) * white; b += (0.98f - b) * white;
                r += (0.55f - r) * haze; g += (0.76f - g) * haze; b += (1f - b) * haze;
                picture.Set(x, y, r * light, g * light, b * light);
            }
    }

    /// <summary>The ship, side on: a hull of a few sections along one line, her bridge, her holds, fins or sails of panels, windows lit, and her engines at one end.</summary>
    static void Ship(Canvas picture, Dice dice)
    {
        int length = (int)(picture.Width * (0.42 + dice.Share() * 0.18)), left = (picture.Width - length) / 2 + dice.Next(17) - 8;
        int middle = (int)(picture.Height * (0.60 + dice.Share() * 0.08)), most = (int)(picture.Height * (0.065 + dice.Share() * 0.035));
        float[] hull = Hull(dice.Seed, length);
        float tint = dice.Share() * 0.12f;
        (float r, float g, float b) paint = (0.62f + tint, 0.64f, 0.68f - tint * 0.5f), stripe = Stripe(dice.Next(6));

        // Sails of panels stand behind the hull.
        int sails = 1 + dice.Next(3), reach = most + (int)(picture.Height * (0.07 + dice.Share() * 0.07));
        for (int i = 0; i < sails; i++)
        {
            int at = left + (int)(length * (0.22 + 0.5 * (i + 0.5) / sails)), wide = 5 + dice.Next(7);
            for (int y = -reach; y <= reach; y++)
                for (int x = -wide; x <= wide; x++)
                {
                    bool seam = Math.Abs(x) == wide || (y + reach) % 6 == 0 || x == 0;
                    if (seam) picture.Set(at + x, middle + y, 0.45f, 0.47f, 0.52f);
                    else picture.Set(at + x, middle + y, 0.12f, 0.16f, 0.34f);
                }
        }

        // Her engines' light trails away behind her.
        int flame = (int)(length * 0.16);
        for (int x = 1; x <= flame; x++)
        {
            float fade = 1f - x / (float)flame;
            int half = Math.Max(1, (int)(most * 0.45f * fade));
            for (int y = -half; y <= half; y++)
                picture.Blend(left - x, middle + y, 0.55f, 0.82f, 1f, fade * fade * (1f - Math.Abs(y) / (half + 1f)));
        }

        for (int x = 0; x < length; x++)
        {
            int half = Math.Max(1, (int)(hull[x] * most));
            bool joint = x > 0 && Math.Abs(hull[x] - hull[x - 1]) > 0.12f;
            for (int y = -half; y <= half; y++)
            {
                // Lit from above: bright along her back, dark along her belly.
                float round = 0.42f + 0.58f * (y + half) / (2f * half + 1f);
                if (joint) round *= 0.6f;
                bool band = y == half / 3 || y == half / 3 + 1;
                (float r, float g, float b) c = band ? stripe : paint;
                picture.Set(left + x, middle + y, c.r * round, c.g * round, c.b * round);
            }
            // A row of windows, some of them dark.
            if (half >= 4 && x % 5 == 2 && x > length * 0.12 && dice.Share() < 0.7f) picture.Set(left + x, middle - half / 4, 1f, 0.88f, 0.55f);
        }

        // Her mast, with the antenna this card was worked on.
        int mast = left + (int)(length * (0.62 + dice.Share() * 0.2)), foot = middle + Math.Max(1, (int)(hull[Math.Min(length - 1, mast - left)] * most)), tall = 8 + dice.Next(7);
        for (int y = 0; y <= tall; y++) picture.Set(mast, foot + y, 0.75f, 0.77f, 0.8f);
        for (int arm = 0; arm < 3; arm++)
            for (int x = -3 + arm; x <= 3 - arm; x++) picture.Set(mast + x, foot + tall - 5 + arm * 2, 0.75f, 0.77f, 0.8f);
        picture.Set(mast, foot + tall + 1, 1f, 0.25f, 0.2f);
    }

    /// <summary>Half her height at each step from her engines to her nose, from 0 to 1: three to six sections, the first her engines', the last drawn to a nose.</summary>
    public static float[] Hull(int seed, int length)
    {
        var dice = new Dice(seed ^ 0x5F3759DF);
        int sections = 3 + dice.Next(4);
        var ends = new double[sections];
        double whole = 0;
        for (int i = 0; i < sections; i++) ends[i] = whole += 0.6 + dice.Share();
        var high = new float[sections];
        for (int i = 0; i < sections; i++) high[i] = 0.35f + 0.65f * dice.Share();
        // One of them is always her full height.
        high[dice.Next(sections)] = 1f;
        var hull = new float[length];
        for (int x = 0; x < length; x++)
        {
            double at = (x + 0.5) / length * whole;
            int section = 0;
            while (section < sections - 1 && at > ends[section]) section++;
            hull[x] = high[section];
            double nose = (length - x) / (length * 0.14);
            if (nose < 1) hull[x] *= (float)Math.Sqrt(nose);
        }
        return hull;
    }

    static (float, float, float) Stripe(int which) => which switch
    {
        0 => (0.78f, 0.22f, 0.18f),
        1 => (0.85f, 0.60f, 0.15f),
        2 => (0.20f, 0.50f, 0.75f),
        3 => (0.25f, 0.58f, 0.35f),
        4 => (0.55f, 0.35f, 0.70f),
        _ => (0.25f, 0.27f, 0.32f),
    };

    static double Clamp(double value, double least, double most) => Math.Max(least, Math.Min(most, value));

    sealed class Canvas(int width, int height)
    {
        public readonly int Width = width, Height = height;
        public readonly float[] Pixels = new float[width * height * 3];

        public void Set(int x, int y, float r, float g, float b) => Blend(x, y, r, g, b, 1f);

        public void Blend(int x, int y, float r, float g, float b, float share)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            int at = (y * Width + x) * 3;
            Pixels[at] += (r - Pixels[at]) * share;
            Pixels[at + 1] += (g - Pixels[at + 1]) * share;
            Pixels[at + 2] += (b - Pixels[at + 2]) * share;
        }
    }

    /// <summary>Numbers that come out the same for the same seed on every machine (xorshift).</summary>
    sealed class Dice
    {
        uint state;
        public readonly int Seed;

        public Dice(int seed)
        {
            Seed = seed;
            state = (uint)seed * 2654435761u ^ 0x9E3779B9u;
            if (state == 0) state = 1;
            for (int i = 0; i < 4; i++) Next(2);
        }

        public int Next(int below)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (int)(state % (uint)below);
        }

        public float Share() => Next(10000) / 10000f;
    }
}

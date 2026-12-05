using Phobos.Framework.Rules;
using System;

namespace Phobos.Radio.Physics;

/// <summary>What a vehicle drives on, as its camera sees it.</summary>
public enum RoadSurface
{
    /// <summary>Open country, with no road.</summary>
    None,
    Dirt,
    Stone,
    /// <summary>Asphalt, with a broken line down its middle.</summary>
    Paved,
    /// <summary>A railway: two rails on sleepers.</summary>
    Rails,
    /// <summary>A boat's: open water.</summary>
    Water,
}

/// <summary>
/// What a vehicle's camera has in front of it. Only what the world map already says about the place: its hills, its biome, its road, its light and its
/// weather, and whether a town is the next thing on the way.
/// </summary>
public readonly record struct RoadScene(int Seed, int Hills, CardGround Ground, RoadSurface Surface, double Daylight, double Hour)
{
    /// <summary>Rain in mm an hour, and whether it falls as snow.</summary>
    public double RainMm { get; init; }
    public bool Freezing { get; init; }
    /// <summary>Whether snow lies on the ground.</summary>
    public bool Snowed { get; init; }
    /// <summary>How far the way to a town ahead is done, 0 to 1, or below 0 with none.</summary>
    public double TownNear { get; init; }
    /// <summary>The vehicle's own paint, red, green and blue, 0 to 1: the edge of its bonnet is in the picture.</summary>
    public (float R, float G, float B) Paint { get; init; }
}

/// <summary>
/// The picture a vehicle's camera sends home from the world map, painted (Radio 0.180.0; docs/development/radio-data-links.md, slice 6 part 2). Game-free, so
/// it can be tested and looked at without the game. There is no map out there to film, so the view is made up from the place, the same for the same place
/// and the same metre of road [simplification]. Every figure of the look is authored.
/// <para>Cost: one pass over the pixels (about 32,000 at the sharpest) and at most about 170 trees and stones, a frame; nothing is made anew between frames.</para>
/// </summary>
public sealed class RoadView
{
    /// <summary>How high the camera stands, how far it sees things by the road, and how far its lamps reach, in metres.</summary>
    const double EyeMetres = 2.1, SeesMetres = 210, LampMetres = 60;
    const double SlotMetres = 7.5, RoadHalf = 2.9;
    const int Slots = (int)(SeesMetres / SlotMetres), Rows = 3;

    public int Width { get; }
    public int Height { get; }
    /// <summary>Red, green, blue and full for each pixel, the bottom row first.</summary>
    public byte[] Pixels { get; }

    readonly RoadScene scene;
    readonly double focal, horizon;
    readonly float[][] ridges = new float[3][];
    readonly int margin;
    readonly Rgb skyTop, skyLow, ground, groundDark, rock, road, roadMark;
    readonly double ambient, sight, dark;

    readonly record struct Rgb(double R, double G, double B)
    {
        public static Rgb operator *(Rgb c, double by) => new(c.R * by, c.G * by, c.B * by);
        public static Rgb Mix(Rgb a, Rgb b, double t) => new(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
    }

    static readonly Rgb Moonlit = new(0.55, 0.68, 1.0), LampLight = new(1.0, 0.95, 0.80), White = new(0.93, 0.95, 0.98);

    /// <summary>A view of a scene. <paramref name="pixels"/>: another view's, which is done with, to paint on.</summary>
    public RoadView(RoadScene scene, int width, int height, byte[]? pixels = null)
    {
        this.scene = scene;
        Width = width;
        Height = height;
        Pixels = pixels?.Length == width * height * 4 ? pixels : new byte[width * height * 4];
        focal = width * 0.82;
        horizon = height * 0.55;
        margin = width / 4;
        for (int layer = 0; layer < 3; layer++) ridges[layer] = CardArtRule.Ridge(scene.Seed, scene.Hills, width + margin * 2, layer);

        double day = Math.Clamp(scene.Daylight, 0, 1);
        double wet = Math.Clamp(scene.RainMm / 12.0, 0, 1);
        Rgb nightTop = new(0.02, 0.03, 0.08), nightLow = new(0.07, 0.09, 0.18), dayTop = new(0.25, 0.48, 0.82), dayLow = new(0.72, 0.84, 0.93);
        Rgb glowTop = new(0.27, 0.25, 0.46), glowLow = new(0.97, 0.58, 0.33);
        // Through the glow between night and day: at a third of full light the low sky burns.
        double burn = Math.Clamp(1 - Math.Abs(day - 0.3) / 0.3, 0, 1) * (1 - wet);
        skyTop = Rgb.Mix(Rgb.Mix(nightTop, dayTop, day), glowTop, burn * 0.8);
        skyLow = Rgb.Mix(Rgb.Mix(nightLow, dayLow, day), glowLow, burn * 0.85);
        Rgb cloud = new Rgb(0.56, 0.60, 0.65) * (0.12 + 0.88 * day);
        skyTop = Rgb.Mix(skyTop, cloud, wet * 0.9);
        skyLow = Rgb.Mix(skyLow, cloud * 1.08, wet * 0.9);

        ground = scene.Ground switch
        {
            CardGround.Trees => new Rgb(0.22, 0.34, 0.16),
            CardGround.Dunes => new Rgb(0.76, 0.62, 0.40),
            CardGround.Snow => new Rgb(0.80, 0.84, 0.89),
            CardGround.Swamp => new Rgb(0.26, 0.31, 0.19),
            _ => new Rgb(0.40, 0.49, 0.24),
        };
        rock = new Rgb(0.38, 0.39, 0.43);
        road = scene.Surface switch
        {
            RoadSurface.Paved => new Rgb(0.25, 0.25, 0.27),
            RoadSurface.Stone or RoadSurface.Rails => new Rgb(0.52, 0.50, 0.47),
            _ => Rgb.Mix(new Rgb(0.47, 0.37, 0.25), ground, 0.25),
        };
        roadMark = new Rgb(0.82, 0.78, 0.60);
        if (scene.Snowed)
        {
            ground = Rgb.Mix(ground, White, 0.82);
            road = Rgb.Mix(road, White, 0.45);
        }
        if (scene.Surface == RoadSurface.Water) ground = Rgb.Mix(new Rgb(0.08, 0.22, 0.34), skyLow, 0.25);
        groundDark = ground * 0.82;
        dark = 1 - day;
        ambient = 0.16 + 0.84 * day * (1 - wet * 0.25);
        sight = scene.RainMm <= 0 ? 620 : scene.Freezing ? Math.Max(45, 190 - scene.RainMm * 9) : Math.Max(70, 420 - scene.RainMm * 14);
    }

    /// <summary>What a road is made of, by its name's words (mods' roads too); dirt for anything else.</summary>
    public static RoadSurface SurfaceOf(string roadName)
    {
        string name = roadName.ToLowerInvariant();
        return name.Contains("rail") ? RoadSurface.Rails
            : name.Contains("asphalt") || name.Contains("highway") || name.Contains("glitter") || name.Contains("concrete") ? RoadSurface.Paved
            : name.Contains("stone") ? RoadSurface.Stone : RoadSurface.Dirt;
    }

    /// <summary>A screen with no picture on it: grey specks, others each time.</summary>
    public static void NoPicture(byte[] pixels, int frame)
    {
        for (int i = 0; i + 3 < pixels.Length; i += 4)
        {
            byte grey = (byte)(18 + 70 * Noise(i, frame) * Noise(i / 4 + 31, frame));
            pixels[i] = pixels[i + 1] = grey;
            pixels[i + 2] = (byte)(grey + 6);
            pixels[i + 3] = 255;
        }
    }

    /// <summary>How far the road's middle is to the right of a straight line, in metres, so far along.</summary>
    double Bend(double metres) => scene.Surface == RoadSurface.Water ? 0
        : 9.0 * Math.Sin(metres / 97.0 + scene.Seed % 7) + 5.0 * Math.Sin(metres / 41.0 + scene.Seed % 13);

    /// <summary>Paints the view so many metres along, and so many seconds in (for what moves though the vehicle stands).</summary>
    public void Paint(double metres, double seconds, bool moving)
    {
        double heading = (Bend(metres + 4) - Bend(metres)) / 4;
        bool water = scene.Surface == RoadSurface.Water;
        double bob = water ? Math.Sin(seconds * 1.1) * Height * 0.012 : moving ? (Noise((int)(metres * 1.7), 3) - 0.5) * Height * 0.010 : 0;
        double line = horizon + bob;
        int shift = (int)Math.Clamp(heading * focal, -margin, margin);
        Sky(line, shift);
        Ground(metres, seconds, line, heading);
        if (!water) ThingsByTheRoad(metres, line, heading);
        Town(metres, line, heading);
        Falling(seconds, moving);
        Bonnet();
    }

    // ---- The sky and what stands against it ----

    void Sky(double line, int shift)
    {
        int from = Math.Max(0, (int)line - 1);
        bool clear = scene.RainMm <= 0;
        (float lightX, float lightY) = CardArtRule.Light(scene.Hour);
        // The sun or moon is off to one side of the way, and seen only while it is near the way.
        double lx = lightX * Width - shift, ly = line + lightY * (Height - line) * 0.85, r = Height * 0.045;
        Rgb disc = scene.Daylight > 0.1 ? new Rgb(1.0, 0.93, 0.70) : new Rgb(0.86, 0.88, 0.93);
        for (int y = from; y < Height; y++)
        {
            double t = Math.Clamp((y - line) / (Height - line), 0, 1);
            Rgb row = Rgb.Mix(skyLow, skyTop, Math.Sqrt(t));
            for (int x = 0; x < Width; x++)
            {
                Rgb c = row;
                if (clear)
                {
                    double d = Math.Sqrt((x - lx) * (x - lx) + (y - ly) * (y - ly)) / r;
                    if (d < 1) c = disc;
                    else if (d < 4) c = Rgb.Mix(c, disc, (1 - d / 4) * (1 - d / 4) * 0.45);
                    if (dark > 0.6 && d > 1 && Noise(x + shift + 4096, y * 7) > 0.9965) c = Rgb.Mix(c, White, (dark - 0.6) * 2.2 * Noise(x, y));
                }
                Put(x, y, c);
            }
        }
        for (int layer = 0; layer < 3; layer++)
        {
            Rgb far = layer switch { 0 => Rgb.Mix(rock, ground, 0.2), 1 => Rgb.Mix(rock, ground, 0.55), _ => Rgb.Mix(rock, ground, 0.85) };
            double hide = 1 - Math.Exp(-(1500.0 - layer * 450.0) / (sight * 2.2));
            bool cap = layer == 0 && scene.Hills >= 4 || scene.Snowed || scene.Ground == CardGround.Snow;
            for (int x = 0; x < Width; x++)
            {
                double top = line + (ridges[layer][x + margin + shift] - 0.27) * Height * 0.55;
                for (int y = Math.Max(0, (int)line - 1); y < top && y < Height; y++)
                {
                    Rgb c = cap && y > line + (top - line) * 0.72 ? White : far;
                    c = Lit(c * (0.82 + 0.18 * Noise(x / 2 + shift, y / 2 + layer * 99)), 0);
                    Put(x, y, Rgb.Mix(c, skyLow, hide));
                }
            }
        }
    }

    // ---- The ground ----

    void Ground(double metres, double seconds, double line, double heading)
    {
        bool water = scene.Surface == RoadSurface.Water, onRoad = scene.Surface != RoadSurface.None && !water;
        double here = Bend(metres);
        for (int y = 0; y < Math.Min(Height, line); y++)
        {
            double below = line - y, z = EyeMetres * focal / Math.Max(below, 0.35);
            double at = metres + z, middle = Bend(at) - here - heading * z, haze = 1 - Math.Exp(-z / sight);
            double wide = z / focal, fine = Math.Clamp(1 - wide / 0.5, 0, 1);
            for (int x = 0; x < Width; x++)
            {
                double side = (x + 0.5 - Width / 2.0) * wide;
                Rgb c;
                double lamp = Lamp(z, side - middle);
                if (water)
                {
                    double wave = Math.Sin(at * 0.9 + seconds * 2.0 + Math.Sin(side * 0.35 + seconds * 0.7) * 1.6) * 0.5
                        + Math.Sin(at * 0.31 - seconds * 0.9 + side * 0.12) * 0.5;
                    c = Rgb.Mix(ground, skyLow, 0.18 + 0.16 * wave * Math.Exp(-z / 160));
                    if (wave > 0.78 && Noise((int)(side * 2) + 900, (int)(at * 2)) > 0.6) c = Rgb.Mix(c, White, 0.45 * Math.Exp(-z / 60));
                    Put(x, y, Rgb.Mix(Lit(c, lamp * 0.35), skyLow, haze));
                    continue;
                }
                double off = side - middle, across = Math.Abs(off);
                // The ground's own grain: clods and tufts near by, broad patches farther off.
                double grain = (Noise((int)Math.Floor(side * 3) + 5000, (int)Math.Floor(at * 2)) - 0.5) * 0.28 * fine
                    + (Smooth(side / 4 + 700, at / 5) - 0.5) * 0.30;
                if (onRoad && across < RoadHalf)
                {
                    c = road * (1 + grain * (scene.Surface == RoadSurface.Paved ? 0.45 : 0.9));
                    if (scene.Surface == RoadSurface.Rails)
                    {
                        // The rails 1.435 m apart, shining where the wheels run; the sleepers run together farther off.
                        if (Math.Abs(across - 0.72) < 0.05 + wide * 0.4) c = Rgb.Mix(new Rgb(0.62, 0.64, 0.68), skyLow, 0.35);
                        else if (across < 1.25) c = Rgb.Mix(c, new Rgb(0.30, 0.22, 0.16), z > 30 ? 0.45 : at / 0.65 - Math.Floor(at / 0.65) < 0.42 ? 0.85 : 0.05);
                    }
                    else if (scene.Surface == RoadSurface.Paved)
                    {
                        if (across < 0.10 + wide * 0.4 && Math.Floor(at / 4) % 2 == 0) c = Rgb.Mix(c, roadMark, 0.85);
                        else if (Noise((int)Math.Floor(off * 1.2) + 40, (int)Math.Floor(at * 0.7)) > 0.93) c = c * 0.72;
                    }
                    // Two ruts, where the wheels go.
                    else if (Math.Abs(across - 0.95) < 0.28) c = c * 0.80;
                }
                else
                {
                    c = Rgb.Mix(groundDark, ground, 0.5 + grain * 2.2);
                    if (onRoad && across < RoadHalf + 0.7) c = Rgb.Mix(road, c, 0.35 + 0.65 * (across - RoadHalf) / 0.7);
                    else if (!onRoad && Math.Abs(across - 0.95) < 0.22 && fine > 0.2) c = c * 0.90;
                    // Standing water, with a soft edge.
                    if (scene.Ground == CardGround.Swamp && !scene.Snowed)
                        c = Rgb.Mix(c, skyLow, 0.55 * Math.Clamp((Smooth(side / 5 + 60, at / 7) - 0.66) / 0.05, 0, 1));
                }
                if (scene.RainMm > 0 && !scene.Freezing && onRoad && across < RoadHalf) c = Rgb.Mix(c, skyLow, 0.16);
                Put(x, y, Rgb.Mix(Lit(c, lamp), skyLow, haze));
            }
        }
    }

    /// <summary>How much of the lamps' light falls there, 0 to 1: two beams ahead, weaker the farther.</summary>
    double Lamp(double z, double off)
    {
        if (dark < 0.35 || z > LampMetres) return 0;
        double reach = 1 - z / LampMetres, spread = 1.6 + z * 0.22, aside = off / spread;
        return Math.Min(1, (dark - 0.35) * 2) * reach * Math.Exp(-aside * aside);
    }

    Rgb Lit(Rgb c, double lamp)
    {
        double night = dark * 0.55;
        Rgb by = new(ambient * (1 - night + night * Moonlit.R), ambient * (1 - night + night * Moonlit.G), ambient * (1 - night + night * Moonlit.B));
        return new Rgb(c.R * Math.Min(1, by.R + lamp * LampLight.R), c.G * Math.Min(1, by.G + lamp * LampLight.G), c.B * Math.Min(1, by.B + lamp * LampLight.B));
    }

    // ---- Trees, bushes and stones ----

    void ThingsByTheRoad(double metres, double line, double heading)
    {
        double here = Bend(metres);
        (double trees, double bushes, double stones) = scene.Ground switch
        {
            CardGround.Trees => (0.62, 0.16, 0.05),
            CardGround.Swamp => (0.38, 0.30, 0.02),
            CardGround.Dunes => (0.05, 0.10, 0.12),
            CardGround.Snow => (0.07, 0.02, 0.14),
            _ => (0.12, 0.20, 0.06),
        };
        stones *= 0.6 + scene.Hills * 0.35;
        int first = (int)Math.Floor(metres / SlotMetres);
        for (int slot = first + Slots; slot > first; slot--)
        {
            for (int row = Rows - 1; row >= 0; row--)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int key = slot * 8 + row * 2 + (side > 0 ? 1 : 0);
                    double what = Noise(key, scene.Seed);
                    if (what > trees + bushes + stones) continue;
                    double at = (slot + Noise(key, scene.Seed + 1) * 0.8) * SlotMetres, z = at - metres;
                    if (z < 2.5) continue;
                    double off = side * (RoadHalf + 2.0 + row * 9.0 + Noise(key, scene.Seed + 2) * 8.0);
                    double foot = line - EyeMetres * focal / z, size = focal / z;
                    double x = Width / 2.0 + (Bend(at) - here - heading * z + off) * size;
                    double haze = 1 - Math.Exp(-z / sight), lamp = Lamp(z, off);
                    double grow = 0.7 + 0.6 * Noise(key, scene.Seed + 3);
                    if (what < trees) Tree(x, foot, size, grow, key, haze, lamp);
                    else if (what < trees + bushes) Bush(x, foot, size * grow, key, haze, lamp);
                    else Stone(x, foot, size * grow, key, haze, lamp);
                }
            }
        }
    }

    void Tree(double x, double foot, double size, double grow, int key, double haze, double lamp)
    {
        Rgb trunk = new(0.30, 0.22, 0.15);
        if (scene.Ground == CardGround.Dunes)
        {
            // A tall cactus with an arm or two.
            Rgb green = new(0.30, 0.43, 0.24);
            double tall = 3.2 * grow * size, thick = 0.20 * size;
            Pillar(x, foot, thick, tall, green, haze, lamp);
            double arm = foot + tall * 0.45, reach = 0.75 * size, way = key % 2 == 0 ? 1 : -1;
            Box(x + way * reach / 2, arm, reach / 2, thick * 0.9, green, haze, lamp);
            Pillar(x + way * reach, arm, thick * 0.85, tall * 0.33, green, haze, lamp);
            return;
        }
        bool conifer = scene.Ground == CardGround.Snow || scene.Snowed || scene.Ground == CardGround.Trees && Noise(scene.Seed, 77) > 0.5;
        Rgb leaf = conifer ? new Rgb(0.13, 0.26, 0.16) : scene.Ground == CardGround.Swamp ? new Rgb(0.22, 0.30, 0.16) : new Rgb(0.22, 0.38, 0.15);
        leaf = leaf * (0.8 + 0.4 * Noise(key, 11));
        if (conifer)
        {
            double tall = 9.5 * grow * size, half = 1.9 * grow * size;
            Pillar(x, foot, 0.16 * size, tall * 0.2, trunk, haze, lamp);
            int from = (int)Math.Floor(foot + tall * 0.12), to = (int)Math.Ceiling(foot + tall);
            for (int y = Math.Max(0, from); y < Math.Min(Height, to); y++)
            {
                double t = (y - from) / Math.Max(1.0, to - from);
                // Three skirts, each wider at its foot.
                double skirt = (t * 3.2) % 1.0, wide = half * (1 - t) * (1.15 - 0.45 * skirt);
                Rgb c = scene.Snowed && skirt > 0.72 ? Rgb.Mix(leaf, White, 0.8) : leaf;
                Span(x - wide, x + wide, y, c, key, haze, lamp);
            }
            return;
        }
        double height = 6.5 * grow * size, crown = 2.3 * grow * size;
        Pillar(x, foot, 0.22 * size, height * 0.6, trunk, haze, lamp);
        for (int blob = 0; blob < 4; blob++)
        {
            double bx = x + (Noise(key, 20 + blob) - 0.5) * crown * 1.3, by = foot + height * (0.62 + 0.28 * Noise(key, 30 + blob));
            Round(bx, by, crown * (0.55 + 0.35 * Noise(key, 40 + blob)), 0.8, leaf * (0.82 + 0.10 * blob), key + blob, haze, lamp);
        }
    }

    void Bush(double x, double foot, double size, int key, double haze, double lamp)
    {
        Rgb leaf = scene.Ground switch
        {
            CardGround.Dunes => new Rgb(0.52, 0.47, 0.28),
            CardGround.Swamp => new Rgb(0.33, 0.40, 0.20),
            _ => new Rgb(0.29, 0.40, 0.18),
        };
        if (scene.Snowed) leaf = Rgb.Mix(leaf, White, 0.55);
        Round(x - 0.3 * size, foot + 0.30 * size, 0.60 * size, 0.75, leaf * 0.85, key, haze, lamp);
        Round(x + 0.35 * size, foot + 0.38 * size, 0.70 * size, 0.75, leaf, key + 1, haze, lamp);
    }

    void Stone(double x, double foot, double size, int key, double haze, double lamp)
    {
        double wide = (0.5 + 1.1 * Noise(key, 50)) * size;
        Rgb c = rock * (0.95 + 0.35 * Noise(key, 51));
        Round(x, foot, wide, 0.7, c, key, haze, lamp, half: true);
        if (scene.Snowed || scene.Ground == CardGround.Snow) Round(x, foot + wide * 0.35, wide * 0.72, 0.5, White, key, haze, lamp, half: true);
    }

    // ---- A town ahead ----

    void Town(double metres, double line, double heading)
    {
        if (scene.TownNear < 0) return;
        double z = 900 - 620 * Math.Clamp(scene.TownNear, 0, 1), size = focal / z, foot = line - EyeMetres * size;
        double middle = Width / 2.0 - Math.Clamp(heading * focal, -margin, margin) + 18 * size, haze = (1 - Math.Exp(-z / (sight * 1.6))) * 0.9;
        for (int i = 0; i < 13; i++)
        {
            double x = middle + (i - 6) * 15 * size + (Noise(i, scene.Seed + 60) - 0.5) * 10 * size, half = (4 + 5 * Noise(i, scene.Seed + 61)) * size;
            double tall = (5 + 7 * Noise(i, scene.Seed + 62)) * size;
            Rgb wall = Rgb.Mix(new Rgb(0.48, 0.40, 0.33), new Rgb(0.36, 0.37, 0.40), Noise(i, scene.Seed + 63));
            Box(x, foot + tall / 2, half, tall / 2, wall, haze, 0);
            for (int y = Math.Max(0, (int)(foot + tall)); y < Math.Min(Height, foot + tall * 1.5); y++)
            {
                double wide = half * 1.15 * (1 - (y - foot - tall) / (tall * 0.5));
                Span(x - wide, x + wide, y, wall * 0.62, 0, haze, 0);
            }
            if (dark < 0.4) continue;
            // Lamps in the windows, a little through any haze.
            Rgb lamp = new(1.0, 0.78, 0.38);
            for (int w = 0; w < 3; w++)
                if (Noise(i * 3 + w, scene.Seed + 64) > 0.45)
                    Dot(x + (w - 1) * half * 0.6, foot + tall * 0.5, Math.Max(0.6, size * 0.8), lamp, 0.95 - haze * 0.5);
        }
    }

    // ---- Rain, snow and the bonnet ----

    void Falling(double seconds, bool moving)
    {
        if (scene.RainMm <= 0) return;
        int count = (int)(Width * Height / 420.0 * Math.Min(3.0, 0.4 + scene.RainMm / 6.0));
        double frame = Math.Floor(seconds * 30), slant = moving ? 0.35 : 0.08;
        for (int i = 0; i < count; i++)
        {
            double near = Noise(i, 70);
            if (scene.Freezing)
            {
                double drop = (Noise(i, 71) - seconds * (0.22 + 0.5 * near)) % 1.0, across = Noise(i, 72) + Math.Sin(seconds * 1.3 + i) * 0.015;
                if (drop < 0) drop += 1;
                Dot(across * Width, drop * Height, (0.35 + near * 1.1) * Height / 135.0, Lit(White, dark * 0.5), 0.75);
                continue;
            }
            double x = Noise(i, 73 + (int)frame) * Width, y = Noise(i, 173 + (int)frame) * Height, length = (3 + near * 9) * Height / 135.0;
            double lean = (x / Width - 0.5) * slant * 2;
            Rgb c = Rgb.Mix(skyLow, White, 0.35) * (0.55 + 0.45 * (1 - dark));
            for (int step = 0; step < length; step++) Blend((int)(x - lean * step), (int)(y + step), c, 0.20 + 0.16 * near);
        }
    }

    void Bonnet()
    {
        var paint = new Rgb(scene.Paint.R, scene.Paint.G, scene.Paint.B);
        double top = Height * 0.085;
        for (int x = 0; x < Width; x++)
        {
            double t = (x + 0.5) / Width * 2 - 1, edge = top * (1 - 0.55 * t * t * t * t);
            for (int y = 0; y < edge; y++)
            {
                double up = y / edge;
                Rgb c = paint * (0.45 + 0.45 * up);
                if (up > 0.86) c = Rgb.Mix(c, skyLow, 0.35);
                // The seams of the bonnet.
                if (Math.Abs(Math.Abs(t) - 0.62 + up * 0.04) < 0.008) c = c * 0.5;
                Put(x, y, Lit(c, 0));
            }
        }
    }

    // ---- Shapes ----

    void Pillar(double x, double foot, double half, double tall, Rgb c, double haze, double lamp) => Box(x, foot + tall / 2, Math.Max(half, 0.35), tall / 2, c, haze, lamp);

    void Box(double x, double y, double halfWide, double halfTall, Rgb c, double haze, double lamp)
    {
        int to = (int)Math.Min(Height, Math.Round(y + halfTall));
        for (int row = Math.Max(0, (int)Math.Round(y - halfTall)); row < to; row++) Span(x - halfWide, x + halfWide, row, c, 0, haze, lamp, round: true);
    }

    void Round(double x, double y, double radius, double flat, Rgb c, int key, double haze, double lamp, bool half = false)
    {
        double tall = radius * flat;
        int to = (int)Math.Min(Height, Math.Ceiling(y + tall));
        for (int row = Math.Max(0, (int)Math.Floor(half ? y : y - tall)); row < to; row++)
        {
            double t = (row + 0.5 - y) / tall;
            if (t * t >= 1) continue;
            double wide = radius * Math.Sqrt(1 - t * t);
            Span(x - wide, x + wide, row, c * (0.86 + 0.2 * t), key, haze, lamp);
        }
    }

    /// <summary>One row of a thing, its left side lit a little more than its right.</summary>
    void Span(double from, double to, int y, Rgb c, int key, double haze, double lamp, bool round = false)
    {
        if (y < 0 || y >= Height || to < 0 || from >= Width) return;
        int a = Math.Max(0, (int)Math.Round(from)), b = Math.Min(Width, Math.Max((int)Math.Round(to), (int)Math.Round(from) + (round ? 1 : 0)));
        Rgb lit = Rgb.Mix(Lit(c, lamp), skyLow, haze);
        double wide = Math.Max(1, to - from);
        for (int x = a; x < b; x++)
        {
            double shade = 1.10 - 0.24 * (x - from) / wide;
            if (key != 0) shade *= 0.90 + 0.2 * Noise(x + key, y);
            Put(x, y, lit * shade);
        }
    }

    void Dot(double x, double y, double radius, Rgb c, double cover)
    {
        int r = (int)Math.Ceiling(radius);
        for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
                if (dx * dx + dy * dy <= radius * radius + 0.3) Blend((int)x + dx, (int)y + dy, c, cover);
    }

    void Put(int x, int y, Rgb c)
    {
        int i = (y * Width + x) * 4;
        Pixels[i] = Byte(c.R);
        Pixels[i + 1] = Byte(c.G);
        Pixels[i + 2] = Byte(c.B);
        Pixels[i + 3] = 255;
    }

    void Blend(int x, int y, Rgb c, double cover)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return;
        int i = (y * Width + x) * 4;
        Pixels[i] = Byte(Pixels[i] / 255.0 * (1 - cover) + c.R * cover);
        Pixels[i + 1] = Byte(Pixels[i + 1] / 255.0 * (1 - cover) + c.G * cover);
        Pixels[i + 2] = Byte(Pixels[i + 2] / 255.0 * (1 - cover) + c.B * cover);
    }

    /// <summary>
    /// What a weak signal does to the picture, for the part of it that gets through, 0 to 1: blocks that did not arrive show what was beside them, or
    /// nothing. Which blocks changes with <paramref name="frame"/>.
    /// </summary>
    public void Spoil(double share, int frame)
    {
        double lost = Math.Clamp(1 - share, 0, 1) * 0.16;
        if (lost <= 0) return;
        const int block = 8;
        for (int by = 0; by < Height; by += block)
        {
            // Losses come in runs along a row.
            bool run = false;
            for (int bx = 0; bx < Width; bx += block)
            {
                int key = by / block * 97 + bx / block;
                run = Noise(key, 400 + frame) < (run ? 0.55 : lost * 0.5);
                if (!run) continue;
                bool gone = Noise(key, 900 + frame) < 0.3;
                for (int y = by; y < Math.Min(Height, by + block); y++)
                    for (int x = bx; x < Math.Min(Width, bx + block); x++)
                    {
                        int to = (y * Width + x) * 4, from = (by * Width + Math.Max(0, bx - 1)) * 4;
                        for (int c = 0; c < 3; c++) Pixels[to + c] = gone ? (byte)(Pixels[to + c] / 5) : Pixels[from + c];
                    }
            }
        }
    }

    /// <summary>Broad patches with soft edges, 0 to 1: the same noise, blended between the corners of each square.</summary>
    static double Smooth(double a, double b)
    {
        int x = (int)Math.Floor(a), y = (int)Math.Floor(b);
        double u = a - x, v = b - y;
        u = u * u * (3 - 2 * u);
        v = v * v * (3 - 2 * v);
        double low = Noise(x, y) + (Noise(x + 1, y) - Noise(x, y)) * u, high = Noise(x, y + 1) + (Noise(x + 1, y + 1) - Noise(x, y + 1)) * u;
        return low + (high - low) * v;
    }

    static byte Byte(double v) => v <= 0 ? (byte)0 : v >= 1 ? (byte)255 : (byte)(v * 255);

    /// <summary>A number from 0 to 1 for a place and a purpose, always the same.</summary>
    static double Noise(int a, int b)
    {
        uint x = (uint)a * 374761393u + (uint)b * 668265263u;
        x = (x ^ x >> 13) * 1274126177u;
        return (x ^ x >> 16) / 4294967296.0;
    }
}

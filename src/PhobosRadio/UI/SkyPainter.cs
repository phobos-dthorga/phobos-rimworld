using System;
using System.Collections.Generic;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The pictures of what a telescope hears, drawn from the same numbers the finds are judged by (Radio 0.193.0; docs/development/radio-huge-telescopes.md, "How it looks"): for the telescopes'
/// screens and for the framed prints. Nothing is painted beforehand, and nothing is kept as a picture in a save.
/// </summary>
public static class SkyPainter
{
    public static readonly Color32 Night = new(4, 6, 14, 255), Panel = new(11, 17, 48, 255), Gold = new(236, 181, 76, 255), Pale = new(255, 217, 138, 255), Blue = new(159, 180, 255, 255),
        Ice = new(143, 227, 255, 255), Dim = new(140, 150, 189, 255);

    public const int Slices = 34, Places = 160;

    /// <summary>How strong a slice's own noise is beside the pulse's peak, for a pulsar that stands so many times over the noise in all of them together.</summary>
    static double SliceNoise(Pulsar pulsar, double stands)
    {
        double mean = 0;
        for (int i = 0; i < 200; i++) mean += PulsarRule.Pulse(pulsar, i / 200.0) / 200;
        return mean * Math.Sqrt(Slices * Places) / (Math.Max(0.5, stands) * Math.Sqrt(pulsar.Width));
    }

    /// <summary>
    /// A pulsar's ridge: each slice of the listening under the last, laid at a beat. <paramref name="lean"/> is how far the ridge leans from the first slice to the last, in turns;
    /// <paramref name="smear"/> how long the pulse is drawn out, in turns. All slices added go into <paramref name="sum"/> (<see cref="Places"/> long).
    /// </summary>
    public static void Ridge(PixelSheet sheet, Pulsar pulsar, double stands, double lean, double smear, float[]? sum = null)
    {
        sheet.Clear(Night);
        double noise = SliceNoise(pulsar, stands), most = Math.Max(1, noise * 4.2);
        if (sum != null) Array.Clear(sum, 0, sum.Length);
        var pulse = new double[Places];
        for (int i = 0; i < Places; i++) pulse[i] = Smeared(pulsar, i / (double)Places, smear);
        float top = sheet.Height * 0.84f, step = (top - sheet.Height * 0.05f) / (Slices - 1), tall = step * 7f;
        var heights = new float[Places];
        for (int slice = 0; slice < Slices; slice++)
        {
            float foot = top - slice * step, depth = slice / (Slices - 1f);
            double shift = lean * (depth - 0.5) * Places;
            for (int i = 0; i < Places; i++)
            {
                double at = i - shift, whole = Math.Floor(at), part = at - whole;
                int a = (int)(((long)whole % Places + Places) % Places), b = (a + 1) % Places;
                double value = (pulse[a] * (1 - part) + pulse[b] * part + noise * PixelSheet.Grain(pulsar.Number * 97 + slice, i, 11)) / most;
                heights[i] = foot + Mathf.Max(-0.12f, (float)value) * tall;
                if (sum != null) sum[i] += (float)value;
            }
            Color32 ink = new((byte)Mathf.Lerp(150, 255, depth), (byte)Mathf.Lerp(176, 250, depth), (byte)Mathf.Lerp(235, 236, depth), 255);
            Profile(sheet, heights, 0, sheet.Width, foot - step, Night, ink);
        }
    }

    static double Smeared(Pulsar pulsar, double at, double smear)
    {
        if (Math.Abs(smear) < 0.004) return PulsarRule.Pulse(pulsar, at);
        double sum = 0;
        for (int k = 0; k < 9; k++) sum += PulsarRule.Pulse(pulsar, at + (k / 8.0 - 0.5) * smear);
        return sum / 9;
    }

    /// <summary>One line across a part of the sheet from its heights, hiding what is behind it down to a foot.</summary>
    static void Profile(PixelSheet sheet, float[] heights, int left, int wide, float foot, Color32 under, Color32 ink)
    {
        float before = float.NaN;
        for (int x = 0; x < wide; x++)
        {
            float at = x / (float)(wide - 1) * (heights.Length - 1);
            int a = Mathf.Min((int)at, heights.Length - 2);
            float y = Mathf.Lerp(heights[a], heights[a + 1], at - a);
            for (int j = Mathf.Max(0, (int)foot); j < Mathf.Min(sheet.Height, (int)y); j++) sheet.Points[j * sheet.Width + left + x] = under;
            float from = float.IsNaN(before) ? y : Mathf.Min(before, y), to = float.IsNaN(before) ? y : Mathf.Max(before, y);
            for (int j = Mathf.FloorToInt(from); j <= Mathf.CeilToInt(to); j++)
                sheet.Blend(left + x, j, ink, Mathf.Clamp01(1f - Mathf.Max(0f, Mathf.Max(from - j, j - to))));
            before = y;
        }
    }

    /// <summary>All the slices added, as a line; or any other row of heights, its highest filling the sheet.</summary>
    public static void Added(PixelSheet sheet, float[] values, Color32 ink, float leastMost)
    {
        sheet.Clear(Night);
        float mean = 0f, most = 0f;
        foreach (float value in values)
        {
            mean += value / values.Length;
            most = Mathf.Max(most, value);
        }
        var heights = new float[values.Length];
        for (int i = 0; i < values.Length; i++) heights[i] = 4f + Mathf.Clamp01((values[i] - mean) / Mathf.Max(most - mean, leastMost)) * (sheet.Height - 10f);
        Profile(sheet, heights, 0, sheet.Width, 0f, new Color32(44, 34, 20, 255), ink);
    }

    /// <summary>The smear: every note's own pulse, the highest at the top; <paramref name="left"/> is how much of the pulsar's dispersion is not taken out.</summary>
    public static void Sweep(PixelSheet sheet, Pulsar pulsar, double stands, double left)
    {
        double noise = SliceNoise(pulsar, stands) * Math.Sqrt(sheet.Width * sheet.Height / (double)Slices / Places), most = Math.Max(1, noise * 3);
        for (int y = 0; y < sheet.Height; y++)
        {
            double mhz = PulsarRule.LowMHz + (PulsarRule.HighMHz - PulsarRule.LowMHz) * (y + 0.5) / sheet.Height;
            double late = PulsarRule.SmearMs(left, mhz, PulsarRule.HighMHz) / pulsar.PeriodMs;
            for (int x = 0; x < sheet.Width; x++)
                sheet.Points[y * sheet.Width + x] = PixelSheet.Heat(0.14 + 0.86 * (PulsarRule.Pulse(pulsar, (x + 0.5) / sheet.Width - late) + noise * PixelSheet.Grain(x, y, pulsar.Number + 500)) / most);
        }
    }

    // ---- Molecules ----

    static readonly Dictionary<string, (Color Colour, float Radius)> atoms = new()
    {
        ["H"] = (new Color(0.93f, 0.94f, 0.96f), 0.3f), ["C"] = (new Color(0.32f, 0.36f, 0.42f), 0.46f), ["O"] = (new Color(0.89f, 0.29f, 0.27f), 0.44f),
        ["N"] = (new Color(0.31f, 0.47f, 0.93f), 0.45f), ["S"] = (new Color(0.93f, 0.8f, 0.25f), 0.55f), ["Si"] = (new Color(0.8f, 0.66f, 0.5f), 0.6f),
    };

    /// <summary>A molecule as balls and sticks, turned so far; its other hand when <paramref name="mirrored"/>.</summary>
    public static void Molecule(PixelSheet sheet, SkyMoleculeDef molecule, float cx, float cy, float size, float turned, float share, bool mirrored = false)
    {
        int count = molecule.atoms.Count;
        if (count == 0) return;
        float far = 0.6f;
        foreach (SkyAtom atom in molecule.atoms) far = Mathf.Max(far, atom.at.magnitude + 0.45f);
        float scale = size / far, cos = Mathf.Cos(turned), sin = Mathf.Sin(turned), tipCos = Mathf.Cos(0.38f), tipSin = Mathf.Sin(0.38f);
        var places = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            Vector3 p = molecule.atoms[i].at;
            if (mirrored) p.x = -p.x;
            float x = p.x * cos - p.z * sin, z = p.x * sin + p.z * cos;
            places[i] = new Vector3(cx + x * scale, cy + (p.y * tipCos - z * tipSin) * scale, p.y * tipSin + z * tipCos);
        }
        // The far ones first, each bond just behind the nearer of what it holds.
        var order = new List<(float Near, int Atom, int Bond)>();
        for (int i = 0; i < count; i++) order.Add((places[i].z, i, -1));
        for (int i = 0; i < molecule.bonds.Count; i++) order.Add(((places[molecule.bonds[i].x].z + places[molecule.bonds[i].z].z) / 2f - 0.05f, -1, i));
        order.Sort(static (a, b) => a.Near.CompareTo(b.Near));
        foreach ((float near, int atom, int bond) in order)
        {
            if (atom >= 0)
            {
                (Color colour, float radius) = atoms.TryGetValue(molecule.atoms[atom].element, out var known) ? known : (new Color(0.7f, 0.5f, 0.8f), 0.5f);
                sheet.Ball(places[atom].x, places[atom].y, radius * scale * (1f + near * 0.05f), colour, share);
                continue;
            }
            Vector3 a = places[molecule.bonds[bond].x], b = places[molecule.bonds[bond].z];
            sheet.Line(a.x, a.y, b.x, b.y, new Color32(57, 65, 90, 255), 0.22f * scale);
            sheet.Line(a.x, a.y, b.x, b.y, Color32.Lerp(Night, new Color32(174, 183, 207, 255), share), 0.13f * scale);
        }
    }

    public const int Speeds = 226;
    public const double MostKms = 90;

    /// <summary>
    /// What was heard about one note, by speed, across a whole sheet: with the molecule's own shape in it when the cloud holds it. <paramref name="noiseK"/> is the noise in one channel.
    /// <paramref name="comb"/> is where the comb lies, in km/s.
    /// </summary>
    public static void Note(PixelSheet sheet, MoleculeCloud cloud, SkyMoleculeDef molecule, int note, double noiseK, bool holds, double? comb, bool matched)
    {
        sheet.Clear(Panel);
        double kelvin = molecule.notes[note].kelvin * cloud.Strength, most = Math.Max(Math.Abs(kelvin), noiseK * 5);
        float foot = sheet.Height * (kelvin < 0 ? 0.74f : 0.16f), tall = sheet.Height * 0.64f;
        var heights = new float[Speeds];
        for (int i = 0; i < Speeds; i++)
        {
            double speed = -MostKms + (i + 0.5) / Speeds * 2 * MostKms;
            double signal = (holds ? SkyChemistryRule.Line(speed, cloud.SpeedKms, molecule.needles, molecule.five && note == 0) * kelvin : 0)
                + noiseK * PixelSheet.Grain(cloud.Number * 311 + note, i, (int)molecule.notes[note].mhz);
            heights[i] = Mathf.Clamp(foot + (float)(signal / most) * tall, 1f, sheet.Height - 2f);
        }
        Profile(sheet, heights, 0, sheet.Width, kelvin < 0 ? 0f : foot, matched ? new Color32(70, 56, 46, 255) : new Color32(27, 34, 78, 255), matched ? Pale : Blue);
        if (comb is not { } at) return;
        int x = Mathf.RoundToInt((float)((at + MostKms) / (2 * MostKms)) * (sheet.Width - 1));
        for (int y = 0; y < sheet.Height; y++)
            if (matched || y % 9 < 5) sheet.Box(x, y, matched ? 2 : 1, 1, matched ? Gold : new Color32(220, 224, 240, 255));
    }

    // ---- Rocks ----

    static readonly float[] echo = new float[96 * 96];
    const int EchoSide = 96;

    /// <summary>What comes back from a rock: near side at the top, what turns toward us on the right. <paramref name="stands"/> is how many times it stands over the noise.</summary>
    public static void Echo(PixelSheet sheet, RockPoint[] rock, double turned, double stands, int frame)
    {
        SkyRockRule.Echo(rock, turned, EchoSide, echo);
        float gain = Mathf.Clamp((float)stands / 5f, 0f, 1.1f), grain = 0.13f * Mathf.Clamp(2.2f / Mathf.Sqrt(1f + (float)stands * 0.35f), 0.12f, 1f);
        for (int y = 0; y < sheet.Height; y++)
            for (int x = 0; x < sheet.Width; x++)
            {
                int late = EchoSide - 1 - y * EchoSide / sheet.Height, across = x * EchoSide / sheet.Width;
                sheet.Points[y * sheet.Width + x] = PixelSheet.Heat(0.1 + Mathf.Pow(echo[(EchoSide - 1 - late) * EchoSide + across], 0.55f) * gain + PixelSheet.Grain(x, y, frame) * grain);
            }
    }

    /// <summary>The rock's own shape in sunlight, as far as it is known (0 to 1).</summary>
    public static void Rock(PixelSheet sheet, RockPoint[] rock, double turned, float known, float cx, float cy, float size)
    {
        float cos = Mathf.Cos((float)turned), sin = Mathf.Sin((float)turned);
        int dot = Mathf.Max(1, Mathf.RoundToInt(size * 0.035f));
        foreach (RockPoint p in rock)
        {
            float ny = p.NormalX * sin + p.NormalY * cos;
            if (ny >= 0f) continue;
            float nx = p.NormalX * cos - p.NormalY * sin, light = 0.1f + Mathf.Clamp01(nx * -0.62f - ny * 0.45f + p.NormalZ * 0.64f) * 0.95f;
            Color32 colour = new((byte)(178 * light), (byte)(164 * light), (byte)(148 * light), 255);
            int x = Mathf.RoundToInt(cx + (p.X * cos - p.Y * sin) * size), y = Mathf.RoundToInt(cy + p.Z * size);
            for (int j = -dot; j <= dot; j++)
                for (int i = -dot; i <= dot; i++) sheet.Blend(x + i, y + j, colour, known);
        }
    }

    // ---- Another galaxy ----

    public enum GalaxyView { OneSpeed, TowardAndAway, All }

    /// <summary>A galaxy's gas from its speeds (<see cref="FarGalaxyRule.Seen"/>): one speed alone, where it comes and goes, or all of it.</summary>
    public static void Galaxy(PixelSheet sheet, GalaxySeen seen, GalaxyView view, int speed)
    {
        int side = seen.Side;
        double own = FarGalaxyRule.SpeedOf(speed) / 200;
        for (int y = 0; y < sheet.Height; y++)
            for (int x = 0; x < sheet.Width; x++)
            {
                float fx = Mathf.Clamp((x + 0.5f) / sheet.Width * side - 0.5f, 0f, side - 1.001f), fy = Mathf.Clamp((1f - (y + 0.5f) / sheet.Height) * side - 0.5f, 0f, side - 1.001f);
                int ix = (int)fx, iy = (int)fy;
                float tx = fx - ix, ty = fy - iy;
                float Of(float[] map, int start) => Mathf.Lerp(Mathf.Lerp(map[start + iy * side + ix], map[start + iy * side + ix + 1], tx),
                    Mathf.Lerp(map[start + (iy + 1) * side + ix], map[start + (iy + 1) * side + ix + 1], tx), ty);
                sheet.Points[y * sheet.Width + x] = view switch
                {
                    GalaxyView.OneSpeed => PixelSheet.Speed(Math.Clamp(own, -1, 1), Math.Pow(Math.Clamp(Of(seen.Cube, speed * side * side) / seen.MostOne, 0, 1), 0.6) * 1.2),
                    GalaxyView.TowardAndAway => PixelSheet.Speed(Math.Clamp(Of(seen.Speed, 0) / 165, -1, 1), Math.Pow(Math.Clamp(Of(seen.Sum, 0) / seen.MostSum * 1.5, 0, 1), 0.42)),
                    _ => Color32.Lerp(Night, PixelSheet.Heat(Math.Pow(Of(seen.Sum, 0) / seen.MostSum, 0.55)), Mathf.Clamp01(Of(seen.Sum, 0) / seen.MostSum * 9f + 0.02f)),
                };
            }
    }

    // ---- The message ----

    /// <summary>The pulses laid out so wide. Lit when that is the width they were meant for.</summary>
    public static void Message(PixelSheet sheet, OddMessage message, int width, double clock)
    {
        sheet.Clear(Night);
        int rows = OddMessageRule.Rows(message, width);
        int size = Mathf.Max(1, Mathf.Min((sheet.Width - 4) / width, (sheet.Height - 4) / rows)), left = (sheet.Width - size * width) / 2, top = sheet.Height - (sheet.Height - size * rows) / 2 - 1;
        bool right = width == message.Width;
        int gap = size > 3 ? 1 : 0;
        for (int i = 0; i < message.Pulses.Length; i++)
        {
            Color32 colour = !message.Pulses[i] ? new Color32(12, 18, 50, 255) : right ? PixelSheet.Heat(0.74 + 0.24 * Math.Sin(clock * 1.6 - i / width * 0.18)) : new Color32(143, 155, 208, 255);
            sheet.Box(left + i % width * size, top - (i / width + 1) * size + 1, size - gap, size - gap, colour);
        }
    }

    // ---- Prints ----

    /// <summary>A find as a picture to frame, <paramref name="width"/> by <paramref name="height"/>: the same each time, from its numbers alone.</summary>
    public static Color32[] Print(TelescopeFindKind kind, int number, string what, int width, int height)
    {
        var sheet = new PixelSheet(width, height);
        sheet.Clear(Night);
        SkyMoleculeDef? molecule = DefDatabase<SkyMoleculeDef>.GetNamedSilentFail(what);
        switch (kind)
        {
            case TelescopeFindKind.Pulsar when number >= 0 && number < TelescopeSky.Pulsars.Count:
                Ridge(sheet, TelescopeSky.Pulsars[number], 60, 0, 0);
                break;
            case TelescopeFindKind.Clock:
                Clock(sheet);
                break;
            case TelescopeFindKind.Molecule or TelescopeFindKind.Warmth when molecule != null && number >= 0 && number < TelescopeSky.Clouds.Count:
                sheet.Glow(width * 0.5f, height * 0.6f, height * 0.6f, Gold, 0.34f);
                Molecule(sheet, molecule, width * 0.5f, height * 0.62f, height * 0.32f, 0.7f + number, 1f);
                var line = new PixelSheet(width - 16, height / 4);
                Note(line, TelescopeSky.Clouds[number], molecule, 0, Math.Abs(molecule.notes[0].kelvin) / 25, true, null, true);
                for (int y = 0; y < line.Height; y++) Array.Copy(line.Points, y * line.Width, sheet.Points, (y + 8) * width + 8, line.Width);
                break;
            case TelescopeFindKind.Galaxy or TelescopeFindKind.Arms when number >= 0 && number < TelescopeSky.Galaxies.Count:
                FarGalaxy galaxy = TelescopeSky.Galaxies[number];
                var seen = GalaxySeen.Make(SkySurvey.GalaxySeed, galaxy, 72, kind == TelescopeFindKind.Arms ? 0.5 : 72 / 7.0);
                var square = new PixelSheet(height, height);
                Galaxy(square, seen, kind == TelescopeFindKind.Arms ? GalaxyView.All : GalaxyView.TowardAndAway, 0);
                for (int y = 0; y < height; y++) Array.Copy(square.Points, y * height, sheet.Points, y * width + (width - height) / 2, height);
                break;
            case TelescopeFindKind.Rock:
                RockPoint[] rock = SkyRockRule.Shape(number);
                var back = new PixelSheet(height, height);
                Echo(back, rock, 0.8, 40, 1);
                for (int y = 0; y < height; y++) Array.Copy(back.Points, y * height, sheet.Points, y * width, height);
                Rock(sheet, rock, 0.8, 1f, height + (width - height) * 0.5f, height * 0.5f, (width - height) * 0.36f);
                break;
            case TelescopeFindKind.Odd:
                Message(sheet, TelescopeSky.Message, TelescopeSky.Message.Width, 0.4);
                break;
        }
        return sheet.Points;
    }

    /// <summary>The colony's clock: the pulses of the pulsars that were timed, one under another.</summary>
    static void Clock(PixelSheet sheet)
    {
        var timed = new List<Pulsar>();
        foreach (Pulsar pulsar in TelescopeSky.Pulsars)
            if (TelescopeFinds.Timed(pulsar.Number) >= 0.999f) timed.Add(pulsar);
        for (int i = 0; i < timed.Count; i++)
        {
            float foot = sheet.Height * (1f - (i + 0.85f) / timed.Count);
            var heights = new float[256];
            int beats = 2 + i * 2;
            for (int x = 0; x < heights.Length; x++) heights[x] = foot + (float)PulsarRule.Pulse(timed[i], x / 256.0 * beats % 1) * sheet.Height / timed.Count * 0.7f;
            Profile(sheet, heights, 0, sheet.Width, foot, new Color32(16, 22, 50, 255), i % 2 == 0 ? Ice : Pale);
        }
    }
}

/// <summary>A galaxy as a telescope sees it, with its sums: made off the main thread when its page opens.</summary>
public sealed class GalaxySeen
{
    public int Side;
    public float[] Cube = Array.Empty<float>(), Sum = Array.Empty<float>(), Speed = Array.Empty<float>();
    /// <summary>All the gas at each speed.</summary>
    public float[] BySpeed = Array.Empty<float>();
    public float MostOne = 1f, MostSum = 1f;

    /// <param name="spots">The telescope's beam in places of the picture.</param>
    public static GalaxySeen Make(int seed, FarGalaxy galaxy, int side, double spots)
    {
        float[] cube = FarGalaxyRule.Seen(FarGalaxyRule.Cube(seed, galaxy, side), side, spots);
        var made = new GalaxySeen { Side = side, Cube = cube, Sum = new float[side * side], Speed = new float[side * side], BySpeed = new float[FarGalaxyRule.Speeds], MostOne = 1e-6f, MostSum = 1e-6f };
        for (int s = 0; s < FarGalaxyRule.Speeds; s++)
        {
            float kms = (float)FarGalaxyRule.SpeedOf(s);
            for (int i = 0; i < side * side; i++)
            {
                float here = cube[s * side * side + i];
                made.Sum[i] += here;
                made.Speed[i] += here * kms;
                made.BySpeed[s] += here;
                if (here > made.MostOne) made.MostOne = here;
            }
        }
        for (int i = 0; i < side * side; i++)
        {
            if (made.Sum[i] > made.MostSum) made.MostSum = made.Sum[i];
            made.Speed[i] = made.Sum[i] > 1e-6f ? made.Speed[i] / made.Sum[i] : 0f;
        }
        return made;
    }
}

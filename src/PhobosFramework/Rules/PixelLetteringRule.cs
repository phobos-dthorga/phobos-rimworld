using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Phobos.Framework.Rules;

/// <summary>
/// Lettering laid out in pixels, for words painted onto a picture by code (Framework 0.590.0; first a boat's name and port on her stern, working
/// boats WB58, docs/development/working-boats.md). Words on art are always laid on by script, never generated (the art rules), so this is the
/// one place that turns text into pixels. Game-free: a five-by-seven capital font of our own [A], each line centred, and a one-pixel halo round
/// the ink so the words read on any paint beneath. Letters with accents lose them; a character the font has no shape for is left out, and a line
/// with nothing left is dropped.
/// </summary>
public static class PixelLetteringRule
{
    public const int GlyphWidth = 5, GlyphHeight = 7;
    /// <summary>Pixels between letters, between lines, and of clear border round the whole, which the halo takes [A].</summary>
    public const int LetterGap = 1, LineGap = 2, Border = 1;
    /// <summary>The most letters a line keeps: a longer one is cut, so a long name stays legible at a stern's size [A].</summary>
    public const int MaxLetters = 24;

    /// <summary>Each glyph, top row first, '#' for ink: drawn for this font, not copied from any other.</summary>
    static readonly Dictionary<char, string> Glyphs = new()
    {
        ['A'] = ".###.|#...#|#...#|#####|#...#|#...#|#...#",
        ['B'] = "####.|#...#|#...#|####.|#...#|#...#|####.",
        ['C'] = ".###.|#...#|#....|#....|#....|#...#|.###.",
        ['D'] = "####.|#...#|#...#|#...#|#...#|#...#|####.",
        ['E'] = "#####|#....|#....|####.|#....|#....|#####",
        ['F'] = "#####|#....|#....|####.|#....|#....|#....",
        ['G'] = ".###.|#...#|#....|#.###|#...#|#...#|.####",
        ['H'] = "#...#|#...#|#...#|#####|#...#|#...#|#...#",
        ['I'] = ".###.|..#..|..#..|..#..|..#..|..#..|.###.",
        ['J'] = "..###|...#.|...#.|...#.|...#.|#..#.|.##..",
        ['K'] = "#...#|#..#.|#.#..|##...|#.#..|#..#.|#...#",
        ['L'] = "#....|#....|#....|#....|#....|#....|#####",
        ['M'] = "#...#|##.##|#.#.#|#.#.#|#...#|#...#|#...#",
        ['N'] = "#...#|#...#|##..#|#.#.#|#..##|#...#|#...#",
        ['O'] = ".###.|#...#|#...#|#...#|#...#|#...#|.###.",
        ['P'] = "####.|#...#|#...#|####.|#....|#....|#....",
        ['Q'] = ".###.|#...#|#...#|#...#|#.#.#|#..#.|.##.#",
        ['R'] = "####.|#...#|#...#|####.|#.#..|#..#.|#...#",
        ['S'] = ".####|#....|#....|.###.|....#|....#|####.",
        ['T'] = "#####|..#..|..#..|..#..|..#..|..#..|..#..",
        ['U'] = "#...#|#...#|#...#|#...#|#...#|#...#|.###.",
        ['V'] = "#...#|#...#|#...#|#...#|#...#|.#.#.|..#..",
        ['W'] = "#...#|#...#|#...#|#.#.#|#.#.#|#.#.#|.#.#.",
        ['X'] = "#...#|#...#|.#.#.|..#..|.#.#.|#...#|#...#",
        ['Y'] = "#...#|#...#|.#.#.|..#..|..#..|..#..|..#..",
        ['Z'] = "#####|....#|...#.|..#..|.#...|#....|#####",
        ['0'] = ".###.|#...#|#..##|#.#.#|##..#|#...#|.###.",
        ['1'] = "..#..|.##..|..#..|..#..|..#..|..#..|.###.",
        ['2'] = ".###.|#...#|....#|...#.|..#..|.#...|#####",
        ['3'] = "####.|....#|....#|.###.|....#|....#|####.",
        ['4'] = "...#.|..##.|.#.#.|#..#.|#####|...#.|...#.",
        ['5'] = "#####|#....|####.|....#|....#|#...#|.###.",
        ['6'] = ".###.|#....|#....|####.|#...#|#...#|.###.",
        ['7'] = "#####|....#|...#.|..#..|.#...|.#...|.#...",
        ['8'] = ".###.|#...#|#...#|.###.|#...#|#...#|.###.",
        ['9'] = ".###.|#...#|#...#|.####|....#|....#|.###.",
        [' '] = ".....|.....|.....|.....|.....|.....|.....",
        ['\''] = "..#..|..#..|.#...|.....|.....|.....|.....",
        ['-'] = ".....|.....|.....|.###.|.....|.....|.....",
        ['.'] = ".....|.....|.....|.....|.....|.##..|.##..",
        [','] = ".....|.....|.....|.....|.##..|..#..|.#...",
        ['&'] = ".##..|#..#.|#.#..|.#...|#.#.#|#..#.|.##.#",
        ['!'] = "..#..|..#..|..#..|..#..|..#..|.....|..#..",
        ['?'] = ".###.|#...#|....#|...#.|..#..|.....|..#..",
        ['/'] = "....#|....#|...#.|..#..|.#...|#....|#....",
    };

    /// <summary>Whether the font has a shape for this character, once made a capital without its accent.</summary>
    public static bool Has(char c) => Glyphs.ContainsKey(c);

    /// <summary>
    /// A line as the font will letter it: in capitals, accents taken off, characters it has no shape for left out, runs of spaces made one, cut to
    /// <see cref="MaxLetters"/>. Empty where nothing in it can be lettered.
    /// </summary>
    public static string Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        string bare = text!.Normalize(NormalizationForm.FormD);
        var kept = new StringBuilder(bare.Length);
        foreach (char raw in bare)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(raw) == UnicodeCategory.NonSpacingMark) continue;
            char c = char.IsWhiteSpace(raw) ? ' ' : char.ToUpperInvariant(raw);
            if (!Glyphs.ContainsKey(c)) continue;
            if (c == ' ' && (kept.Length == 0 || kept[kept.Length - 1] == ' ')) continue;
            kept.Append(c);
        }
        string line = kept.ToString().Trim();
        if (line.Length > MaxLetters) line = line.Substring(0, MaxLetters).TrimEnd();
        // A line of spaces and marks alone letters nothing a reader could use.
        foreach (char c in line) if (char.IsLetterOrDigit(c)) return line;
        return "";
    }

    /// <summary>How wide a cleaned line is, in pixels, without the border.</summary>
    public static int LineWidth(string line) => line.Length == 0 ? 0 : line.Length * GlyphWidth + (line.Length - 1) * LetterGap;

    /// <summary>
    /// The lines laid out: <paramref name="ink"/> is true where a letter is, <paramref name="halo"/> where a pixel touches a letter (all eight ways)
    /// and is not one. Rows run bottom first, as a texture's do. Each line is cleaned and centred; lines with nothing left are dropped. Returns
    /// false, with a zero size, where no line has anything to letter.
    /// </summary>
    public static bool Layout(IReadOnlyList<string?> lines, out int width, out int height, out bool[] ink, out bool[] halo)
    {
        var kept = new List<string>(lines.Count);
        foreach (string? line in lines)
        {
            string clean = Clean(line);
            if (clean.Length > 0) kept.Add(clean);
        }
        width = height = 0;
        ink = halo = Array.Empty<bool>();
        if (kept.Count == 0) return false;

        int widest = 0;
        foreach (string line in kept) widest = Math.Max(widest, LineWidth(line));
        width = widest + 2 * Border;
        height = kept.Count * GlyphHeight + (kept.Count - 1) * LineGap + 2 * Border;
        ink = new bool[width * height];

        for (int l = 0; l < kept.Count; l++)
        {
            string line = kept[l];
            int left = Border + (widest - LineWidth(line)) / 2;
            // The first line is the top one; rows are counted from the bottom.
            int top = height - 1 - Border - l * (GlyphHeight + LineGap);
            for (int i = 0; i < line.Length; i++)
            {
                string[] rows = Glyphs[line[i]].Split('|');
                int x0 = left + i * (GlyphWidth + LetterGap);
                for (int r = 0; r < GlyphHeight; r++)
                {
                    for (int c = 0; c < GlyphWidth; c++)
                    {
                        if (rows[r][c] == '#') ink[(top - r) * width + x0 + c] = true;
                    }
                }
            }
        }

        halo = new bool[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (ink[y * width + x]) continue;
                for (int dy = -1; dy <= 1 && !halo[y * width + x]; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= width || ny >= height || !ink[ny * width + nx]) continue;
                        halo[y * width + x] = true;
                        break;
                    }
                }
            }
        }
        return true;
    }

    /// <summary>How light a colour reads, 0 to 1 (Rec. 709 weights on the channels as given).</summary>
    public static double Lightness(double r, double g, double b) => 0.2126 * r + 0.7152 * g + 0.0722 * b;

    /// <summary>Whether ink of this lightness is ringed in dark (else in light), so it stands off whatever it is painted over [A].</summary>
    public static bool DarkHalo(double inkLightness) => inkLightness >= 0.5;
}

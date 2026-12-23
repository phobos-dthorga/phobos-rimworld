using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>The outline of a kind's mark. Five that differ in outline, never in detail, so they are told apart at a glance.</summary>
public enum KindShape { Round, Square, Diamond, Triangle, Hexagon }

/// <summary>What a kind asks its mark to be, any part of it left out: its shape, whether a bar stands under the shape, and its letter.</summary>
/// <param name="Name">The kind's name, which a letter is taken from where it names none.</param>
public readonly record struct KindMarkWish(string Name, KindShape? Shape = null, bool Bar = false, string? Letter = null);

/// <summary>A kind's mark as settled: its shape, whether a bar stands under it, and the letter inside it ("" where none was left).</summary>
public readonly record struct KindMarkFace(KindShape Shape, bool Bar, string Letter);

/// <summary>
/// The mark of a kind (Framework 0.873.0; LC76 in docs/development/launch-control.md), game-free, with tests: a shape with a capital letter inside, so
/// that a kind is never told by its colour alone (the owner, 23 Dec 2026: "Maybe both a letter for each kind and additionally a shape to further help
/// those who are dyslexic?"). What each kind asks for is kept; a kind that asks for nothing takes the next free shape and the first letter of its name that
/// nobody could mistake for one in use. Also the shapes themselves, as sums, so the game and a picture of the marks draw the same ones.
/// </summary>
public static class KindMarkRule
{
    /// <summary>
    /// Capitals that are mistaken for one another, by mirroring or by likeness [authored; the pairs M and W, N and Z, O and Q, I and L are the design
    /// record's]: at most one of each set is given out. A letter in no set is like no other.
    /// </summary>
    public static readonly IReadOnlyList<string> Alike = new[] { "MW", "NZ", "DOQ", "ILJ", "CG", "EF", "UV", "BPR" };

    static readonly KindShape[] Shapes = { KindShape.Round, KindShape.Square, KindShape.Diamond, KindShape.Triangle, KindShape.Hexagon };

    /// <summary>Whether two letters may be mistaken for each other: the same one, or two of one set of <see cref="Alike"/>.</summary>
    public static bool Confusable(string one, string other)
    {
        if (one.Length == 0 || other.Length == 0) return false;
        if (string.Equals(one, other, StringComparison.OrdinalIgnoreCase)) return true;
        foreach (string set in Alike)
            if (set.Contains(char.ToUpperInvariant(one[0])) && set.Contains(char.ToUpperInvariant(other[0]))) return true;
        return false;
    }

    /// <summary>
    /// The marks of all the kinds, in their order. A letter or shape asked for is given as asked, as its author knows it (a translator may choose a letter of
    /// their own language). The kinds that ask for none come after, so none takes what another asked for; two that ask for the very same mark
    /// are told apart by giving the later the next free shape.
    /// </summary>
    public static List<KindMarkFace> Settle(IReadOnlyList<KindMarkWish> wishes)
    {
        var faces = new KindMarkFace[wishes.Count];
        var letters = new List<string>();
        var outlines = new HashSet<(KindShape, bool)>();
        foreach (KindMarkWish wish in wishes)
        {
            if (Asked(wish) is { } letter) letters.Add(letter);
            if (wish.Shape is { } shape) outlines.Add((shape, wish.Bar));
        }
        var given = new HashSet<KindMarkFace>();
        for (int i = 0; i < wishes.Count; i++)
        {
            KindMarkWish wish = wishes[i];
            string letter = Asked(wish) ?? Free(wish.Name, letters);
            if (Asked(wish) == null && letter.Length > 0) letters.Add(letter);
            (KindShape Shape, bool Bar) outline = wish.Shape is { } shape ? (shape, wish.Bar) : Next(outlines, i);
            if (given.Contains(new KindMarkFace(outline.Shape, outline.Bar, letter))) outline = Next(outlines, i);
            outlines.Add(outline);
            faces[i] = new KindMarkFace(outline.Shape, outline.Bar, letter);
            given.Add(faces[i]);
        }
        return new List<KindMarkFace>(faces);
    }

    static string? Asked(KindMarkWish wish) => string.IsNullOrWhiteSpace(wish.Letter) ? null : wish.Letter!.Trim().Substring(0, char.IsSurrogate(wish.Letter.Trim()[0]) ? 2 : 1).ToUpperInvariant();

    /// <summary>The first letter of a name that is like none in use; with none, the first such capital of the alphabet; with none, "".</summary>
    static string Free(string name, List<string> used)
    {
        foreach (char one in name)
            if (char.IsLetter(one) && !char.IsSurrogate(one) && Fits(char.ToUpperInvariant(one).ToString(), used)) return char.ToUpperInvariant(one).ToString();
        for (char one = 'A'; one <= 'Z'; one++)
            if (Fits(one.ToString(), used)) return one.ToString();
        return "";
    }

    static bool Fits(string letter, List<string> used)
    {
        foreach (string other in used)
            if (Confusable(letter, other)) return false;
        return true;
    }

    /// <summary>The next outline nobody has: the five plain, then the five with a bar; with all ten taken, they come round again.</summary>
    static (KindShape Shape, bool Bar) Next(HashSet<(KindShape, bool)> taken, int at)
    {
        foreach (bool bar in new[] { false, true })
            foreach (KindShape shape in Shapes)
                if (!taken.Contains((shape, bar))) return (shape, bar);
        return (Shapes[at % Shapes.Length], at / Shapes.Length % 2 == 1);
    }

    // ===== The shapes, as sums =====

    /// <summary>How high the bar under a shape is and the gap over it, as shares of the mark's side [authored]: at 18 px, a bar of 3 px close under it.</summary>
    const double BarHigh = 0.17, BarGap = 0.02;

    /// <summary>
    /// How far a point is outside a mark's shape, as a share of the mark's side (negative inside it): 0 to 1 across and down from its top left corner. A bar
    /// takes the foot of the square, and the shape over it is a little smaller.
    /// </summary>
    public static double Outside(KindShape shape, bool bar, double x, double y)
    {
        double high = bar ? 1.0 - BarHigh - BarGap : 1.0;
        double over = Shape(shape, bar, (x - 0.5) / high * 2.0, y / high * 2.0 - 1.0) * high / 2.0;
        if (!bar) return over;
        double under = Math.Max(Math.Abs(x - 0.5) - 0.44, Math.Abs(y - (1.0 - BarHigh / 2.0)) - BarHigh / 2.0);
        return Math.Min(over, under);
    }

    /// <summary>The same for a shape alone, in a square from -1 to 1. The square is a little in from the edges, so all five look one size.</summary>
    static double Shape(KindShape shape, bool bar, double x, double y)
    {
        double ax = Math.Abs(x), ay = Math.Abs(y);
        switch (shape)
        {
            case KindShape.Square: return Math.Max(ax, ay) - 0.86;
            case KindShape.Diamond: return (ax + ay - 1.0) / Math.Sqrt(2.0);
            // Point up, its foot as wide as the square.
            case KindShape.Triangle: return Math.Max(y - 0.92, (2.0 * ax - (y + 1.0) * 1.04) / Math.Sqrt(4.0 + 1.04 * 1.04));
            // Points at the left and right, and flatter than the round one, or the two look alike at a small size; over a bar, which tells them apart by itself, it
            // is taller, so its letter has room.
            case KindShape.Hexagon: return Math.Max(ay - (bar ? 0.84 : 0.68), (1.7 * ax + ay - 1.7) / Math.Sqrt(1.7 * 1.7 + 1.0));
            default: return Math.Sqrt(x * x + y * y) - 0.98;
        }
    }

    /// <summary>Where the middle of a letter stands down a mark, from 0 to 1: lower in a triangle, which is widest at its foot.</summary>
    public static double LetterMiddle(KindShape shape, bool bar) => (shape == KindShape.Triangle ? 0.66 : 0.5) * (bar ? 1.0 - BarHigh - BarGap : 1.0);
}

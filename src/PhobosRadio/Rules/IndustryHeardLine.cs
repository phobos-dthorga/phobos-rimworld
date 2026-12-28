using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a colony last heard of one town's goods, as one line of a save and back (Framework 0.803.0; the owner's answer to the mid-work review's card
/// rv-heard-saved, "Save it"; docs/development/world-industry.md, IN47). Game-free. Figures are written by family key, never by position, so a save
/// reads rightly after the families change: a family no longer there is dropped, and a new one reads as nothing made or needed. Only what a page
/// shows is kept (made, needed, share met, change from usual, price as heard); the rest of a pass's sums are worked out again at the next pass.
/// </summary>
public static class IndustryHeardLine
{
    static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

    /// <summary>The line: "quadrum;buys;sells;learnt" and then, for each family the town made or needed, "|key=made,needed,met,change" with ",price" when prices were heard.</summary>
    public static string Line(int quadrum, int buys, int sells, IndustryTownSums sums, double[]? prices, IReadOnlyList<GoodsFamilyFigures> families)
    {
        var parts = new List<string> { string.Join(";", quadrum.ToString(Plain), buys.ToString(Plain), sells.ToString(Plain), sums.Learnt ? "1" : "0") };
        for (int i = 0; i < Math.Min(families.Count, sums.Makes.Length); i++)
        {
            double needs = At(sums.Needs, i, 0.0);
            bool priced = prices != null && i < prices.Length;
            if (sums.Makes[i] <= 0.0 && needs <= 0.0 && !priced) continue;
            string line = families[i].Key + "=" + Text(sums.Makes[i]) + "," + Text(needs) + "," + Text(At(sums.Met, i, 1.0)) + "," + Text(At(sums.Change, i, 0.0));
            parts.Add(priced ? line + "," + Text(prices![i]) : line);
        }
        return string.Join("|", parts);
    }

    /// <summary>Reads a line back in the families' order of now; false for a line that is not one of ours.</summary>
    public static bool Read(string? line, IReadOnlyList<GoodsFamilyFigures> families, out int quadrum, out int buys, out int sells, out IndustryTownSums sums,
        out double[]? prices)
    {
        (quadrum, buys, sells, prices) = (0, 0, 0, null);
        int count = families.Count;
        sums = new IndustryTownSums { Makes = new double[count], Needs = new double[count], Met = Enumerable.Repeat(1.0, count).ToArray(), Change = new double[count] };
        string[] parts = (line ?? "").Split('|');
        string[] head = parts[0].Split(';');
        if (head.Length != 4 || !int.TryParse(head[0], NumberStyles.Integer, Plain, out quadrum) || !int.TryParse(head[1], NumberStyles.Integer, Plain, out buys)
            || !int.TryParse(head[2], NumberStyles.Integer, Plain, out sells)) return false;
        sums.Learnt = head[3] == "1";
        var places = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < count; i++) places[families[i].Key] = i;
        foreach (string part in parts.Skip(1))
        {
            int at = part.IndexOf('=');
            if (at <= 0 || !places.TryGetValue(part.Substring(0, at), out int i)) continue;
            string[] figures = part.Substring(at + 1).Split(',');
            if (figures.Length < 4 || !Number(figures[0], out sums.Makes[i]) || !Number(figures[1], out sums.Needs[i]) || !Number(figures[2], out sums.Met[i])
                || !Number(figures[3], out sums.Change[i]))
            {
                (sums.Makes[i], sums.Needs[i], sums.Met[i], sums.Change[i]) = (0.0, 0.0, 1.0, 0.0);
                continue;
            }
            if (figures.Length < 5 || !Number(figures[4], out double price) || price <= 0.0) continue;
            // Prices were heard: a family with none in the line reads as the game's own price, 1.
            prices ??= Enumerable.Repeat(1.0, count).ToArray();
            prices[i] = price;
        }
        return true;
    }

    static double At(double[] values, int i, double otherwise) => i < values.Length ? values[i] : otherwise;

    static string Text(double value) => value.ToString("0.####", Plain);

    static bool Number(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, Plain, out value) && !double.IsNaN(value) && !double.IsInfinity(value);
}
